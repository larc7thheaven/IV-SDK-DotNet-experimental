using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Numerics;
using System.Reflection;

using IVSDKDotNet;
using IVSDKDotNet.Attributes;
using IVSDKDotNet.Enums;

using Manager.Classes.Scripts;

namespace Manager.UI
{
    /// <summary>
    /// Draws an ImGui editor for a public field of a script (the "Public Fields" window). The supported types and their
    /// editors live in one table, so supporting a new type is one entry.
    /// </summary>
    internal static class ScriptFieldEditor
    {

        /// <summary>Draws the editor widget for <paramref name="info"/> on <paramref name="script"/>, writing the field when it changes.</summary>
        private delegate void Editor(object script, FieldInfo info, string id, float speed, float min, float max);

        #region Variables
        private static readonly Dictionary<Type, Editor> editors = new Dictionary<Type, Editor>()
        {
            { typeof(byte),         DrawInteger },
            { typeof(sbyte),        DrawInteger },
            { typeof(short),        DrawInteger },
            { typeof(ushort),       DrawInteger },
            { typeof(int),          DrawInteger },
            { typeof(uint),         DrawInteger },
            { typeof(long),         DrawInteger },
            { typeof(ulong),        DrawInteger },

            { typeof(float),        DrawReal },
            { typeof(double),       DrawReal },
            { typeof(decimal),      DrawReal },

            { typeof(bool), (script, info, id, speed, min, max) =>
                {
                    bool value = (bool)info.GetValue(script);
                    if (ImGuiIV.CheckBox(id, ref value))
                        info.SetValue(script, value);
                }
            },
            { typeof(string), (script, info, id, speed, min, max) =>
                {
                    string value = (string)info.GetValue(script) ?? string.Empty;
                    if (ImGuiIV.InputText(id, ref value))
                        info.SetValue(script, value);
                }
            },
            { typeof(Vector2), (script, info, id, speed, min, max) =>
                {
                    Vector2 value = (Vector2)info.GetValue(script);
                    float[] arr = { value.X, value.Y };
                    if (ImGuiIV.DragFloat2(id, ref arr, speed))
                        info.SetValue(script, new Vector2(arr[0], arr[1]));
                }
            },
            { typeof(Vector3), (script, info, id, speed, min, max) =>
                {
                    Vector3 value = (Vector3)info.GetValue(script);
                    float[] arr = { value.X, value.Y, value.Z };
                    if (ImGuiIV.DragFloat3(id, ref arr, speed))
                        info.SetValue(script, new Vector3(arr[0], arr[1], arr[2]));
                }
            },
            { typeof(Vector4), (script, info, id, speed, min, max) =>
                {
                    Vector4 value = (Vector4)info.GetValue(script);
                    float[] arr = { value.X, value.Y, value.Z, value.W };
                    if (ImGuiIV.DragFloat4(id, ref arr, speed))
                        info.SetValue(script, new Vector4(arr[0], arr[1], arr[2], arr[3]));
                }
            },
            { typeof(Quaternion), (script, info, id, speed, min, max) =>
                {
                    Quaternion value = (Quaternion)info.GetValue(script);
                    float[] arr = { value.X, value.Y, value.Z, value.W };
                    if (ImGuiIV.DragFloat4(id, ref arr, speed))
                        info.SetValue(script, new Quaternion(arr[0], arr[1], arr[2], arr[3]));
                }
            },
            { typeof(Color), (script, info, id, speed, min, max) =>
                {
                    Vector4 value = ImGuiIV.ColorToFloatRGB((Color)info.GetValue(script));
                    if (ImGuiIV.ColorEdit4(id, ref value, eImGuiColorEditFlags.InputRGB))
                        info.SetValue(script, ImGuiIV.FloatRGBToColor(value));
                }
            },
            { typeof(Size), (script, info, id, speed, min, max) =>
                {
                    Size value = (Size)info.GetValue(script);
                    int[] arr = { value.Width, value.Height };
                    if (ImGuiIV.DragInt2(id, ref arr, speed))
                        info.SetValue(script, new Size(arr[0], arr[1]));
                }
            },
            { typeof(SizeF), (script, info, id, speed, min, max) =>
                {
                    SizeF value = (SizeF)info.GetValue(script);
                    float[] arr = { value.Width, value.Height };
                    if (ImGuiIV.DragFloat2(id, ref arr, speed))
                        info.SetValue(script, new SizeF(arr[0], arr[1]));
                }
            },
            { typeof(Point), (script, info, id, speed, min, max) =>
                {
                    Point value = (Point)info.GetValue(script);
                    int[] arr = { value.X, value.Y };
                    if (ImGuiIV.DragInt2(id, ref arr, speed))
                        info.SetValue(script, new Point(arr[0], arr[1]));
                }
            },
            { typeof(PointF), (script, info, id, speed, min, max) =>
                {
                    PointF value = (PointF)info.GetValue(script);
                    float[] arr = { value.X, value.Y };
                    if (ImGuiIV.DragFloat2(id, ref arr, speed))
                        info.SetValue(script, new PointF(arr[0], arr[1]));
                }
            },
        };

        /// <summary>Fields whose editor already failed once; the window is drawn every frame, so each failure is logged only once.</summary>
        private static readonly HashSet<FieldInfo> loggedFailures = new HashSet<FieldInfo>();
        #endregion

        #region Functions
        /// <summary>Whether the Public Fields window can show fields of type <paramref name="t"/>.</summary>
        public static bool IsSupported(Type t)
        {
            return GetEditor(t) != null;
        }
        private static Editor GetEditor(Type t)
        {
            if (editors.TryGetValue(t, out Editor editor))
                return editor;

            if (t.IsGenericType)
            {
                Type definition = t.GetGenericTypeDefinition();

                if (definition == typeof(List<>))
                    return (script, info, id, speed, min, max) => DrawItems(info, id, info.GetValue(script) as ICollection, "list");
                if (definition == typeof(Dictionary<,>))
                    return (script, info, id, speed, min, max) => DrawItems(info, id, info.GetValue(script) as ICollection, "collection");
            }

            return null;
        }
        private static bool GetAttribute<T>(FieldInfo field, out T attribute) where T : Attribute
        {
            attribute = field.GetCustomAttribute<T>();
            return attribute != null;
        }

        /// <summary>
        /// Clamps <paramref name="value"/> into the range of the numeric <paramref name="type"/> and converts it, so a drag past
        /// the type's range (for example 300 on a byte) stores the limit instead of throwing <see cref="OverflowException"/>.
        /// </summary>
        private static object ConvertClamped(decimal value, Type type)
        {
            decimal lowest, highest;

            if (type == typeof(float) || type == typeof(double))
            {
                // Every decimal fits into float/double
                return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
            }
            else if (type == typeof(decimal))
            {
                return value;
            }
            else
            {
                lowest = Convert.ToDecimal(type.GetField("MinValue").GetValue(null), CultureInfo.InvariantCulture);
                highest = Convert.ToDecimal(type.GetField("MaxValue").GetValue(null), CultureInfo.InvariantCulture);
            }

            return Convert.ChangeType(Math.Max(lowest, Math.Min(highest, Math.Round(value))), type, CultureInfo.InvariantCulture);
        }
        private static decimal ToDecimalClamped(float value)
        {
            if (float.IsNaN(value))
                return 0m;
            if (value >= (float)decimal.MaxValue)
                return decimal.MaxValue;
            if (value <= (float)decimal.MinValue)
                return decimal.MinValue;
            return (decimal)value;
        }
        #endregion

        #region Editors
        /// <summary>All integer types share an int slider; values outside the int range are shown at the int limit.</summary>
        private static void DrawInteger(object script, FieldInfo info, string id, float speed, float min, float max)
        {
            decimal current = Convert.ToDecimal(info.GetValue(script), CultureInfo.InvariantCulture);
            int value = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, current));

            if (ImGuiIV.DragInt(id, ref value, speed, (int)min, (int)max))
                info.SetValue(script, ConvertClamped(value, info.FieldType));
        }
        /// <summary>float, double and decimal share a float slider.</summary>
        private static void DrawReal(object script, FieldInfo info, string id, float speed, float min, float max)
        {
            float value = Convert.ToSingle(info.GetValue(script), CultureInfo.InvariantCulture);

            if (!ImGuiIV.DragFloat(id, ref value, speed, min, max))
                return;

            if (info.FieldType == typeof(float))
                info.SetValue(script, value);
            else
                info.SetValue(script, ConvertClamped(ToDecimalClamped(value), info.FieldType));
        }
        private static void DrawItems(FieldInfo info, string id, ICollection items, string kind)
        {
            if (items == null)
            {
                ImGuiIV.TextColored(Color.Yellow, "This {0} is not initialized yet.", kind);
                return;
            }

            ImGuiIV.TextColored(Color.Yellow, "There are {0} element(s) in this {1}.", items.Count, kind);

            if (ImGuiIV.TreeNode(string.Format("Click to show content of {0}.", info.Name)))
            {
                ImGuiIV.SetNextItemWidth(ImGuiIV.GetContentRegionAvail().X);
                if (ImGuiIV.BeginListBox(id))
                {
                    try
                    {
                        // "##index" keeps the ids unique: equal items (or empty strings) would otherwise share one
                        int index = 0;
                        foreach (object item in items)
                            ImGuiIV.Selectable(string.Format("{0}##{1}", item?.ToString() ?? "null", index++));
                    }
                    catch (InvalidOperationException)
                    {
                        // The script thread changed the collection while it was drawn: show it again next frame
                        ImGuiIV.TextDisabled("The content changed while it was drawn.");
                    }
                    finally
                    {
                        ImGuiIV.EndListBox();
                    }
                }
                ImGuiIV.TreePop();
            }
        }
        #endregion

        /// <summary>
        /// Draws one public field of <paramref name="foundScript"/>: its name and an editor for its value, honouring the
        /// inspector attributes (HideInInspector, Separator, Space, ReadOnlyInInspector, Speed, Range, HelpMarker).
        /// Fields of unsupported types are skipped.
        /// </summary>
        public static void Draw(FoundScript foundScript, FieldInfo info)
        {
            if (GetAttribute(info, out HideInInspectorAttribute hideAttribute))
                return;

            if (GetAttribute(info, out SeparatorAttribute separatorAttribute))
            {
                if (string.IsNullOrWhiteSpace(separatorAttribute.Text))
                    ImGuiIV.Separator();
                else
                    ImGuiIV.SeparatorText(separatorAttribute.Text);
            }
            if (GetAttribute(info, out SpaceAttribute spaceAttribute))
                ImGuiIV.Dummy(new Vector2(0f, spaceAttribute.Height));

            Editor editor = GetEditor(info.FieldType);
            if (editor == null)
                return;

            ImGuiIV.Text(ImText.ForFormatted(info.Name));

            // A const field cannot be written (SetValue throws), so it is always shown read-only
            bool readOnly = info.IsLiteral || GetAttribute(info, out ReadOnlyInInspectorAttribute readOnlyAttribute);
            if (readOnly)
                ImGuiIV.BeginDisabled();

            float speed = GetAttribute(info, out SpeedAttribute speedAttribute) ? speedAttribute.Speed : 1f;
            float min = 0f;
            float max = 0f;
            if (GetAttribute(info, out RangeAttribute rangeAttribute))
            {
                min = rangeAttribute.Minimum;
                max = rangeAttribute.Maximum;
            }

            ImGuiIV.SameLine(0f, 30f);
            try
            {
                editor(foundScript.GetTheScriptObject(), info, "##" + info.Name, speed, min, max);
            }
            catch (Exception ex)
            {
                // Reading or writing the field failed (for example a static field whose type initializer threw).
                // It must not escape: the window and the disabled block would be left open for the rest of the frame.
                ImGuiIV.TextDisabled("(could not be read or written)");
                if (loggedFailures.Add(info))
                    Logger.LogErrorEx("[ScriptFieldEditor] The field {0} of script {1} could not be shown. Details: {2}", info.Name, foundScript.GetEntryPointName(), ex);
            }
            finally
            {
                if (readOnly)
                    ImGuiIV.EndDisabled();
            }

            ImGuiIV.SetItemTooltip(string.Format("This field is a {0}.", info.FieldType.Name));

            // Lets the script author document the field in the manager
            if (GetAttribute(info, out HelpMarkerAttribute helpMarker))
            {
                ImGuiIV.SameLine();
                ImGuiIV.HelpMarker(helpMarker.Text);
            }

#if DEBUG
            ImGuiIV.SameLine();
            ImGuiIV.TextDisabled(ImText.ForFormatted(info.FieldType.FullName));
#endif
        }

    }
}

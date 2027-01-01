using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Reflection;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Classes.Scripts;

namespace Manager.UI
{
    /// <summary>A window for each script whose public fields the user wants to see and edit.</summary>
    internal static class PublicFieldsWindow
    {

        // Used as a set. The console command can run on the thread of a script.
        private static readonly ConcurrentDictionary<FoundScript, bool> openFor = new ConcurrentDictionary<FoundScript, bool>();

        public static bool IsOpen(FoundScript script)
        {
            return openFor.ContainsKey(script);
        }
        public static void SetOpen(FoundScript script, bool open)
        {
            if (open)
                openFor.TryAdd(script, true);
            else
                openFor.TryRemove(script, out _);
        }

        public static void DrawAll()
        {
            foreach (FoundScript script in openFor.Keys)
            {
                // Aborts run on other threads and null EntryPoint, so read it once
                Type entryPoint = script.EntryPoint;

                if (entryPoint == null || script.WasAbortStarted() || !Draw(script, entryPoint))
                    SetOpen(script, false);
            }
        }
        /// <returns>False if the user closed the window.</returns>
        private static bool Draw(FoundScript script, Type entryPoint)
        {
            bool open = true;

            if (ImGuiIV.Begin(string.Format("Public fields of script {0}", entryPoint.FullName), ref open))
            {
                ImGuiIV.SetWindowSize(new Vector2(550f, 600f), eImGuiCond.FirstUseEver);

                DrawFields(script, entryPoint, script.EntryPointPublicFields);

                if (script.OtherPublicFields != null)
                {
                    foreach (FieldInfo[] fields in script.OtherPublicFields)
                        DrawFields(script, fields[0].DeclaringType, fields);
                }
            }
            ImGuiIV.End();

            return open;
        }
        private static void DrawFields(FoundScript script, Type type, FieldInfo[] fields)
        {
            if (!ImGuiIV.CollapsingHeader(string.Format("{0}##{1}", type.Name, script.ID)))
                return;

            if (fields == null || fields.Length == 0)
            {
                ImGuiIV.TextDisabled("There are no public fields within this type.");
                return;
            }

            foreach (FieldInfo field in fields)
                ScriptFieldEditor.Draw(script, field);
        }

    }
}

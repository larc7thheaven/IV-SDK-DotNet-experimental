using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Classes;
using Manager.Managers;
using Manager.UI.ConsoleCommands;

namespace Manager.UI
{
    public static class ConsoleUI
    {

        #region Variables
        /// <summary>The commands of the Manager itself. Empty after the shutdown, which a script can still outlive for a moment.</summary>
        internal static LocalConsoleCommand[] LocalCommands { get; private set; } = Array.Empty<LocalConsoleCommand>();

        private static string[] localCommandNames = Array.Empty<string>();
        private static string lastConsoleCommand;

        // Suggestions Popup
        private static bool popupOpen;
        private static bool isHoveringPopup;

        private static int selectionIndex;

        // Input
        private static string input;
        private static bool clearSelection;

        // Other
        public static bool IsConsoleOpen;
        private static bool wasOpened;
        private static bool canScrollToEnd;
        #endregion

        #region Delegates and Events
        // Delegates
        public delegate void ConsoleCommandDelegate(string command, string[] args);

        // Events
        public static event ConsoleCommandDelegate OnConsoleCommand;
        #endregion

        #region Methods
        public static void Init()
        {
            input = string.Empty;

            LocalCommands = LocalConsoleCommand.FindIn(typeof(DefaultCommands));
            localCommandNames = LocalCommands.SelectMany(x => x.Names).ToArray();
        }
        public static void Shutdown()
        {
            Close();

            LocalCommands = Array.Empty<LocalConsoleCommand>();
            localCommandNames = Array.Empty<string>();
        }

        public static void ToggleConsole()
        {
            if (IsConsoleOpen)
                Close();
            else
                Open();
        }
        public static void Open()
        {
            IsConsoleOpen = true;
            wasOpened = true;
        }
        public static void Close()
        {
            IsConsoleOpen = false;
            input = string.Empty;
            selectionIndex = 0;
        }
        public static void Clear()
        {
            Logger.ClearLogItems();
        }

        public static void ResetLastConsoleCommand()
        {
            lastConsoleCommand = null;
        }

        private static void DoSuggestionsPopup(Vector2 popupPos)
        {
            if (!ImGuiIV.BeginPopup("ivsdkdotnetConsoleSuggestionsPopup", eImGuiWindowFlags.NoFocusOnAppearing))
                return;

            // Set position of the popup menu
            ImGuiIV.SetWindowPos(popupPos);

            // Set focus to popup menu only when hovering over it with the mouse
            Vector2 windowPos = ImGuiIV.GetWindowPos();
            Vector2 windowSize = ImGuiIV.GetWindowSize();
            if (ImGuiIV.IsMouseHoveringRect(new RectangleF(windowPos.X, windowPos.Y, windowSize.X, windowSize.Y), false))
            {
                ImGuiIV.SetWindowFocus("ivsdkdotnetConsoleSuggestionsPopup");
                isHoveringPopup = true;
            }
            else
            {
                isHoveringPopup = false;
                if (ImGuiIV.IsWindowFocused(eImGuiFocusedFlags.ChildWindows))
                    ImGuiIV.SetWindowFocus(null);
            }

            // Parse input
            string[] args = Regex.Split(input, @"\s+");
            string command = args[0].ToLowerInvariant();

            bool shouldClosePopup = true;

            if (args.Length < 3)
            {
                if (args.Length == 1)
                    shouldClosePopup = ShowSuggestedCommands(command);
                else
                    shouldClosePopup = ShowSuggestedCommandsOfCommand(command, args[1]);
            }

            if (shouldClosePopup || !popupOpen)
                ImGuiIV.CloseCurrentPopup();

            ImGuiIV.EndPopup();
        }
        private static bool ShowSuggestedCommands(string command) // Returns true if the popup should be closed
        {
            string[] names = localCommandNames.Where(x => x.Contains(command)).ToArray();

            if (names.Length == 0)
                return true;

            if (NavigateSuggestions(names.Length))
                input = names[selectionIndex];

            // Add filtered commands to suggestions list
            for (int i = 0; i < names.Length; i++)
            {
                if (ImGuiIV.Selectable(names[i], selectionIndex == i))
                    input = names[i];

                // Show the description of the command when hovering over this item
                if (ImGuiIV.IsItemHovered())
                    ImGuiIV.SetTooltip(ImText.ForFormatted(GetLocalConsoleCommand(names[i]).Description));

            }

            return false; // Dont close popup
        }
        private static bool ShowSuggestedCommandsOfCommand(string command, string arg0) // Returns true if the popup should be closed
        {
            LocalConsoleCommand localConsoleCommand = GetLocalConsoleCommand(command);

            if (localConsoleCommand == null)
                return true;
            if (!localConsoleCommand.HasSuggestions)
                return true;

            // Get suggestions
            string[] suggestions = null;

            switch (localConsoleCommand.DynamicSuggestions)
            {
                case DynamicConsoleCommandSuggestions.ActiveScripts:
                    suggestions = ScriptManager.GetEntryPointNameOfActiveScripts();
                    break;
                case DynamicConsoleCommandSuggestions.ConsoleCommands:
                    suggestions = localCommandNames;
                    break;
                default:
                    suggestions = localConsoleCommand.Suggestions;
                    break;
            }

            if (suggestions == null || suggestions.Length == 0)
                return true;

            if (NavigateSuggestions(suggestions.Length))
                input = CompleteArgument(command, arg0, suggestions[selectionIndex]);

            // Add suggestions to suggestions list
            for (int i = 0; i < suggestions.Length; i++)
            {
                if (ImGuiIV.Selectable(suggestions[i], selectionIndex == i))
                    input = CompleteArgument(command, arg0, suggestions[i]);
            }

            return false; // Dont close popup
        }
        #endregion

        #region Functions
        /// <summary>
        /// The input can change without the selection being reset (Delete, Insert, clicking a suggestion) and the active
        /// scripts list can shrink, so the selection may point past the list.
        /// </summary>
        private static void ClampSelectionIndex(int count)
        {
            if (selectionIndex < 0 || selectionIndex >= count)
                selectionIndex = 0;
        }
        /// <summary>Moves the selection with the arrow keys.</summary>
        /// <returns>True if the selected suggestion was accepted with Tab.</returns>
        private static bool NavigateSuggestions(int count)
        {
            ClampSelectionIndex(count);

            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_UpArrow, false))
                selectionIndex = (selectionIndex + count - 1) % count;
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_DownArrow, false))
                selectionIndex = (selectionIndex + 1) % count;

            if (!ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_Tab))
                return false;

            ImGuiIV.SetActiveID(0, ImGuiIV.GetCurrentWindow());
            wasOpened = true;
            clearSelection = true;
            return true;
        }
        /// <summary>
        /// Replaces the argument being typed (the last word of the input) with <paramref name="suggestion"/>.
        /// </summary>
        private static string CompleteArgument(string command, string arg0, string suggestion)
        {
            if (string.IsNullOrEmpty(arg0))
                return input.TrimEnd() + " " + suggestion;

            int argStart = input.LastIndexOf(arg0, StringComparison.Ordinal);
            if (argStart < 0)
                return command + " " + suggestion;

            return input.Substring(0, argStart) + suggestion;
        }

        public static bool ExecuteCommand(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Trimmed, because leading spaces would make the command name empty
            string[] args = Regex.Split(input.Trim(), @"\s+");
            string command = args[0].ToLowerInvariant();

            lastConsoleCommand = command;

            // Skip first console command argument (which is the command name and we do not care about that we want the actual arguments)
            args = args.Skip(1).ToArray();

            // Raise event and let subscribers know. Commands run inside the console's ImGui window (or from a script):
            // an exception must not escape from here, it would leave the ImGui frame half built.
            try
            {
                OnConsoleCommand?.Invoke(command, args);
            }
            catch (Exception ex)
            {
                Logger.LogErrorEx("[ConsoleUI] A handler of the console command '{0}' threw an exception. Details: {1}", command, ex);
            }

            // Check if this is a local command
            LocalConsoleCommand localCommand = GetLocalConsoleCommand(command);

            if (localCommand != null)
            {
                // Check if command can be executed
                if (localCommand.RequiresInGame && IVPlayerInfo.FindThePlayerPed() == UIntPtr.Zero)
                {
                    Logger.LogWarning("Cannot execute this command when not in-game yet.");
                    return false;
                }
                if (args.Length < localCommand.RequiredArgumentsCount)
                {
                    Logger.LogWarningEx("Cannot execute this command because it requires {0} argument(s) and you only passed in {1}.", localCommand.RequiredArgumentsCount, args.Length);
                    return false;
                }

                // Execute local command
                try
                {
                    localCommand.Invoke(args);
                }
                catch (Exception ex)
                {
                    Logger.LogErrorEx("[ConsoleUI] The console command '{0}' failed. Details: {1}", command, ex);
                }
                return true;
            }

            if (ScriptManager.ExecuteConsoleCommand(command, args))
                return true;

            Logger.LogDebugEx("There is no command with the name '{0}'.", command);
            return false;
        }
        public static string GetLastConsoleCommand()
        {
            return lastConsoleCommand;
        }

        internal static LocalConsoleCommand GetLocalConsoleCommand(string command)
        {
            return LocalCommands.FirstOrDefault(x => x.Names.Contains(command));
        }
        private static Color GetColorFromConsoleLogStyle(int alpha, eConsoleLogStyle style)
        {
            switch (style)
            {
                case eConsoleLogStyle.Default:
                    {
                        if (string.Equals(Config.ImGuiStyle, "light", StringComparison.OrdinalIgnoreCase) && !Config.UseCustomThemeForManagerAndConsole)
                            return Color.FromArgb(alpha, 0, 0, 0);
                        else
                            return Color.FromArgb(alpha, 255, 255, 255);
                    }
                case eConsoleLogStyle.Debug: return Color.FromArgb(alpha, 134, 56, 255);
                case eConsoleLogStyle.Warning: return Color.FromArgb(alpha, 214, 207, 0);
                case eConsoleLogStyle.Error: return Color.FromArgb(alpha, 205, 0, 0);
            }
            return Color.FromArgb(alpha, 255, 255, 255);
        }
        #endregion

        public static void DoUI()
        {
            if (!IsConsoleOpen)
                return;

            // Get the main ImGui Viewport
            ImGuiIV_Viewport vp = ImGuiIV.MainViewport;

            // Begin the IV-SDK .NET Console Window
            ImGuiIV.Begin("IV-SDK .NET Console", ref IsConsoleOpen, eImGuiWindowFlags.NoCollapse);
            
            if (vp.IsValid)
            {
                ImGuiIV.SetWindowPos(new Vector2(5f, 5f), eImGuiCond.FirstUseEver);
                ImGuiIV.SetWindowSize(new Vector2(vp.Size.X - 10f, vp.Size.Y / 2.5f), eImGuiCond.FirstUseEver);
            }

            // Console log
            if (ImGuiIV.BeginListBox("##IVSDKDotNetConsoleLogLB", new Vector2(ImGuiIV.FloatMin, 2f * -ImGuiIV.GetTextLineHeightWithSpacing())))
            {
                // Get logged items
                List<Logger.tLogItem> items = Logger.GetLogItems();

                for (int i = 0; i < items.Count; i++)
                {
                    Logger.tLogItem item = items[i];

                    if (!item.AddInConsole) // Only meant for the log file
                        continue;

                    // Add item to ListBox with the right color
                    ImGuiIV.PushStyleColor(eImGuiCol.Text, GetColorFromConsoleLogStyle(255, item.Style));
                    ImGuiIV.TextUnformatted(ImText.ForUnformatted(item.ToString()));
                    ImGuiIV.PopStyleColor();
                }

                // Auto-scroll
                if (canScrollToEnd)
                    ImGuiIV.SetScrollHereY(1f);

                ImGuiIV.EndListBox();
            }

            // Check if mouse is hovering over the listbox for auto-scroll
            Vector2 listBoxItemRectMin = ImGuiIV.GetItemRectMin();
            Vector2 listBoxSize = ImGuiIV.GetItemRectSize();

            canScrollToEnd = !ImGuiIV.IsMouseHoveringRect(new RectangleF(listBoxItemRectMin.X, listBoxItemRectMin.Y, listBoxSize.X, listBoxSize.Y), false);
            
            // Send command button
            ImGuiIV.Spacing(2);
            bool isEnterReleased = ImGuiIV.IsKeyReleased(eImGuiKey.ImGuiKey_Enter) || ImGuiIV.IsKeyReleased(eImGuiKey.ImGuiKey_KeypadEnter);
            if (ImGuiIV.Button("Send", new Vector2(80f, 0f)) || isEnterReleased)
            {
                if (!string.IsNullOrWhiteSpace(input))
                {
                    Logger.Log(input, true);
                    ExecuteCommand(input);
                }

                input = string.Empty;
            }
            ImGuiIV.SameLine();
            ImGuiIV.SetNextItemWidth(-1f);

            if (wasOpened)
            {
                ImGuiIV.SetKeyboardFocusHere();
                wasOpened = false;
            }

            // Input field
            if (ImGuiIV.InputText("##inputTextBox", ref input))
                selectionIndex = 0; // Reset selected index for suggestions popup
            Vector2 textboxRectMin = ImGuiIV.GetItemRectMin();
            Vector2 textboxRectSize = ImGuiIV.GetItemRectSize();

            if (clearSelection)
            {
                ImGuiIV.GetInputTextState("##inputTextBox").ClearSelection();
                clearSelection = false;
            }

            // Delete all current text entered in the console text field
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_Delete, false))
            {
                ImGuiIV.SetActiveID(0, ImGuiIV.GetCurrentWindow());
                ImGuiIV.SetKeyboardFocusHere(-1);

                input = string.Empty;

                ImGuiIV.GetInputTextState("##inputTextBox").ClearSelection();
            }

            // Insert the text that is currently saved in clipboard into the text field
            if (ImGuiIV.IsKeyPressed(eImGuiKey.ImGuiKey_Insert, false))
            {
                string clipboardText = null;
                try
                {
                    clipboardText = ClipboardText.Get();
                }
                catch (Exception ex)
                {
                    Logger.LogWarningEx("Could not paste from the clipboard: {0}", ex.Message);
                }

                if (!string.IsNullOrWhiteSpace(clipboardText))
                {
                    ImGuiIV.SetActiveID(0, ImGuiIV.GetCurrentWindow());
                    ImGuiIV.SetKeyboardFocusHere(-1);

                    input = clipboardText;

                    ImGuiIV.GetInputTextState("##inputTextBox").ClearSelection();
                }
            }

            // Check if popup can be opened or not
            if (ImGuiIV.WantsTextInput() && !string.IsNullOrWhiteSpace(input))
            {
                popupOpen = true;

                if (!ImGuiIV.IsPopupOpen("ivsdkdotnetConsoleSuggestionsPopup"))
                    selectionIndex = 0;
            }
            else
            {
                if (!isHoveringPopup)
                    popupOpen = false;
            }

            if (popupOpen)
                ImGuiIV.OpenPopup("ivsdkdotnetConsoleSuggestionsPopup");

            // Suggestions popup
            Vector2 popupPos = textboxRectMin + new Vector2(0f, textboxRectSize.Y) + new Vector2(0f, 15f);
            DoSuggestionsPopup(popupPos);

            ImGuiIV.End();
        }

    }
}

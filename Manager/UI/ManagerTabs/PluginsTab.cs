using System;
using System.Numerics;

using IVSDKDotNet;
using IVSDKDotNet.Enums;

using Manager.Common;
using Manager.Plugins;
using Manager.Threading;

namespace Manager.UI.ManagerTabs
{
    /// <summary>Shows all active plugins and lets the user unload and reload them.</summary>
    internal static class PluginsTab
    {

        public static void Draw(IntPtr devicePtr)
        {
            if (!ImGuiIV.BeginTabItem("Plugins"))
                return;

            ImGuiIV.SeparatorText("Details");

            ImGuiIV.TextUnformatted(string.Format("Active Plugins: {0}", PluginManager.GetActivePluginsCount()));

            ImGuiIV.TextUnformatted(LoadTimeText.Format("Plugin", PluginManager.LastPluginLoadTime, DateTime.Now));

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorText("Control");

            if (ImGuiIV.Button("Reload all plugins", new Vector2(150f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(PluginManager.ReloadPlugins);
            }

            ImGuiIV.SameLine(0, 3 * ImGuiIV.GetStyle().ItemSpacing.X);

            if (ImGuiIV.Button("Unload all plugins", new Vector2(150f, 0f)))
            {
                MainThreadQueues.QueueScriptControl(() => PluginManager.UnloadPlugins(AbortReason.Manual, true));
            }

            ImGuiIV.Spacing(3);
            ImGuiIV.SeparatorText("Active plugins");

            if (PluginManager.GetActivePluginsCount() == 0)
            {
                ImGuiIV.TextDisabled("There are currently no active plugins.");
            }
            else
            {
                ImGuiIV.TextDisabled("Tip: Right-click on a Plugin to open up a popup which gives you some control over the Plugin.");

                ImGuiIV.Spacing(2);

                FoundPlugin[] pluginsToShow = PluginManager.GetActivePluginsSnapshot();
                for (int i = 0; i < pluginsToShow.Length; i++)
                {
                    FoundPlugin plugin = pluginsToShow[i];

                    // An unload (also from another thread) clears ThePluginInstance, so read it once
                    IVSDKDotNet.Manager.ManagerPlugin instance = plugin.ThePluginInstance;
                    if (!plugin.IsReady() || instance == null)
                        continue;

                    if (ImGuiIV.CollapsingHeader(string.Format("{0} by {1}##IVSDKDotNetManagerPlugin", instance.DisplayName, instance.Author)))
                    {
                        // Allow plugin to draw their own stuff within this CollapsingHeader
                        PluginManager.RaiseOnImGuiManagerRendering(plugin, devicePtr);
                    }

                    // The plugin threw while drawing and got unloaded
                    if (!plugin.IsReady())
                        continue;

                    DrawPluginPopup(plugin);
                }
            }

            ImGuiIV.EndTabItem();
        }
        /// <summary>The popup that appears when the header of a plugin is right-clicked.</summary>
        private static void DrawPluginPopup(FoundPlugin plugin)
        {
            if (!ImGuiIV.BeginPopupContextItem(string.Format("##PluginContextItem{0}", plugin.ID), eImGuiPopupFlags.MouseButtonRight))
                return;

            if (ImGuiIV.Selectable("Unload this Plugin"))
                MainThreadQueues.QueueScriptControl(() => TryUnload(plugin));
            if (ImGuiIV.Selectable("Reload this Plugin"))
                MainThreadQueues.QueueScriptControl(() => Reload(plugin));
            if (ImGuiIV.Selectable("Close popup"))
                ImGuiIV.CloseCurrentPopup();

            ImGuiIV.EndPopup();
        }
        private static bool TryUnload(FoundPlugin plugin)
        {
            if (!plugin.IsReady()) // clicked twice, or it was unloaded meanwhile
                return false;

            if (!plugin.CanBeUnloaded(forceUnload: false))
            {
                UserNotices.Notify(NotificationType.Info, 5d, string.Format("Plugin {0} cannot be unloaded.", plugin.GetEntryPointName()), "The Plugin is set to only allow unloads if it creates an error, or when all plugins are reloaded.", "PLUGIN_CANNOT_BE_UNLOADED");
                return false;
            }

            return PluginManager.UnloadPlugin(plugin, AbortReason.Manual, true);
        }
        private static void Reload(FoundPlugin plugin)
        {
            if (TryUnload(plugin) && !PluginManager.LoadAssembly(plugin.FullPath))
                Logger.LogWarningEx("Failed to reload Plugin '{0}'!", plugin.GetEntryPointName());
        }

    }
}

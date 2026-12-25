using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;

namespace UltrawideMainMenuUI
{
    /// <summary>Tag read by BepInEx.ConfigurationManager (matched by field name, so no reference needed).</summary>
    internal sealed class ConfigurationManagerAttributes
    {
        public bool? IsAdvanced;
        public int? Order;
    }

    [BepInPlugin("com.vrdoktor.ultrawidemainmenuui", "VRDoktor-UltrawideMainMenuUI", "1.0.0")]
    [BepInDependency("com.sptushonka.core")]
    public class Plugin : BasePlugin
    {
        internal static ManualLogSource LogSource;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> EdgePadding;
        internal static ConfigEntry<bool> HideVersionText;
        internal static ConfigEntry<bool> DumpHierarchy;

        public override void Load()
        {
            LogSource = Log;

            Enabled = Config.Bind("General", "Enabled", true,
                "Pin the main menu bottom bar to the left and right screen edges.");

            EdgePadding = Config.Bind("General", "Edge Padding", 0,
                new ConfigDescription("Distance in pixels between the bar and the screen edges.",
                    new AcceptableValueRange<int>(0, 500)));

            HideVersionText = Config.Bind("General", "Hide Version Text", false,
                "Hide the game/SPT version text in the bottom left corner of the main menu.");

            // IsAdvanced hides it in the BepInEx Configuration Manager unless "Show advanced settings" is ticked.
            // The manager reads this tag by field name via reflection, so the class below is enough.
            DumpHierarchy = Config.Bind("Advanced", "Dump UI Hierarchy", false,
                new ConfigDescription(
                    "Debug tool. Writes the UI tree to BepInEx/UltrawideMainMenuUI_dump_roots.txt once the main menu is up, " +
                    "then switches itself off. Off by default; nothing is written unless you enable it.",
                    null,
                    new ConfigurationManagerAttributes { IsAdvanced = true, Order = -100 }));

            ClassInjector.RegisterTypeInIl2Cpp<MenuUiWatcher>();
            AddComponent<MenuUiWatcher>();
        }
    }
}

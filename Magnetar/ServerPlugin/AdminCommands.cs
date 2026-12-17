using PluginSdk.Commands;
using VRage.Game.ModAPI;

namespace GridSplitNameKeeper.Magnetar
{
    [CommandRoot("gsnk", "Grid Split Name Keeper", "Local split handling controls")]
    public sealed class AdminCommands : CommandModule
    {
        [Command("status", "Show current settings and runtime status")]
        [Permission(MyPromoteLevel.Admin)]
        public string Status() => Plugin.Instance == null ? "Plugin unavailable." : Plugin.Instance.Status;

        [Command("enable", "Resume or pause processing for this server session")]
        [Permission(MyPromoteLevel.Admin)]
        public string Enable(bool enable = true)
        {
            var plugin = Plugin.Instance;
            if (plugin == null) return "Plugin unavailable.";
            plugin.Paused = !enable;
            if (!enable) { plugin.InvalidatePendingCleanup(); SplitPatch.Clear(); }
            return plugin.Status + ". Persistent settings are managed in Quasar (or XML for standalone).";
        }
    }
}

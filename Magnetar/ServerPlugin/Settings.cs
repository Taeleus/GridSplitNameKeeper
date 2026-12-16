using System.Collections.Generic;
using PluginSdk.Config;

namespace GridSplitNameKeeper.Magnetar
{
    public sealed class Settings : PluginConfig
    {
        private bool enabled = true, keepName = true, clean, dryRun = true;
        private int threshold, renameMin;
        private List<string> ignore = new List<string>();

        [BoolOption("Enable split processing")]
        public bool Enable { get => enabled; set => SetField(ref enabled, value); }

        [BoolOption("Inherit the parent grid name with a numeric suffix")]
        public bool KeepSplitName { get => keepName; set => SetField(ref keepName, value); }

        [BoolOption("Consider small detached fragments for cleanup")]
        public bool CleanSplits { get => clean; set => SetField(ref clean, value); }

        [BoolOption("Log eligible debris instead of deleting it")]
        public bool DryRun { get => dryRun; set => SetField(ref dryRun, value); }

        [IntOption(0, 100000, "Maximum block count for a cleanup candidate; zero disables deletion")]
        public int SplitThreshold { get => threshold; set => SetField(ref threshold, value); }

        [IntOption(0, 100000, "Rename only newly split grids with more than this many blocks")]
        public int RenameGridBlockMin { get => renameMin; set => SetField(ref renameMin, value); }

        [ListOption(description: "Protected block subtype IDs or object-builder type names (case-insensitive)")]
        public List<string> IgnoreBlockList { get => ignore; set => SetField(ref ignore, value ?? new List<string>()); }
    }
}

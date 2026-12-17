using System.Collections.Generic;
using PluginSdk.Config;

namespace GridSplitNameKeeper.Magnetar
{
    public sealed class Settings : PluginConfig
    {
        private bool enabled = true, keepName = true, clean, dryRun = true;
        private int threshold, renameMin;
        private bool protectCockpits = true, protectRemoteControls = true, protectLandingGearAttachments = true;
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

        [BoolOption("Protect newly detached fragments containing any cockpit or passenger seat, even damaged or unpowered")]
        public bool ProtectCockpits { get => protectCockpits; set => SetField(ref protectCockpits, value); }

        [BoolOption("Protect newly detached fragments containing any remote control block")]
        public bool ProtectRemoteControls { get => protectRemoteControls; set => SetField(ref protectRemoteControls, value); }

        [BoolOption("Protect fragments connected by landing gear or magnetic plates, including gear locked to voxels")]
        public bool ProtectLandingGearAttachments { get => protectLandingGearAttachments; set => SetField(ref protectLandingGearAttachments, value); }

        [ListOption(description: "Protected block subtype IDs or object-builder type names (case-insensitive)")]
        public List<string> IgnoreBlockList { get => ignore; set => SetField(ref ignore, value ?? new List<string>()); }
    }
}

using System;
using System.IO;
using System.ComponentModel;
using System.Threading;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using PluginSdk.Commands;
using PluginSdk.Config;
using PluginSdk.Logging;
using Sandbox.Game.Entities;
using VRage.FileSystem;
using VRage.Plugins;

namespace GridSplitNameKeeper.Magnetar
{
    public sealed class Plugin : IPlugin
    {
        internal const string PatchId = "Taeleus.GridSplitNameKeeper.Magnetar";
        internal static readonly Logger Log = Logger.Create("GridSplitNameKeeper");
        internal static Plugin Instance { get; private set; }
        public Settings PluginConfig { get; private set; }
        private ConfigPersistence persistence;
        private long policyRevision;
        internal long PolicyRevision => Interlocked.Read(ref policyRevision);
        private void OnPolicyChanged(object sender, PropertyChangedEventArgs args) => Interlocked.Increment(ref policyRevision);
        internal void InvalidatePendingCleanup() => Interlocked.Increment(ref policyRevision);
        internal volatile bool Paused;
        private bool ready;
        private string configPath;
        private Harmony harmony;
        private MethodInfo target;
        private MethodInfo prefix;
        private MethodInfo postfix;

        public void Init(object gameInstance)
        {
            try
            {
                configPath = Path.Combine(MyFileSystem.UserDataPath, "Storage", "GridSplitNameKeeper.Magnetar.xml");
                PluginConfig = ConfigStorage.LoadXml<Settings>(configPath);
                PluginConfig.PropertyChanged += OnPolicyChanged;
                persistence = new ConfigPersistence(PluginConfig, configPath);
                // Match the game method by name AND leading parameter types/names.
                // A missing or ambiguous target is a hard compatibility failure.
                var matches = typeof(MyCubeGrid).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                    .Where(m => m.Name == "MoveBlocks" && m.ReturnType == typeof(void))
                    .Where(m =>
                    {
                        var p = m.GetParameters();
                        return p.Length >= 2 && p[0].ParameterType == typeof(MyCubeGrid)
                            && p[1].ParameterType == typeof(MyCubeGrid)
                            && p[0].Name == "from" && p[1].Name == "to";
                    }).ToArray();
                if (matches.Length != 1)
                    throw new InvalidOperationException("Expected exactly one compatible MyCubeGrid.MoveBlocks method; found " + matches.Length);
                target = matches[0];
                prefix = typeof(SplitPatch).GetMethod(nameof(SplitPatch.Before), BindingFlags.Static | BindingFlags.NonPublic);
                postfix = typeof(SplitPatch).GetMethod(nameof(SplitPatch.After), BindingFlags.Static | BindingFlags.NonPublic);
                harmony = new Harmony(PatchId);
                Instance = this;
                harmony.Patch(target, prefix: new HarmonyMethod(prefix), postfix: new HarmonyMethod(postfix));
                ServerCommands.Register(typeof(Plugin).Assembly, typeof(AdminCommands));
                ready = true;
                Log.Info("Loaded; patched " + target + ". Cleanup=" + PluginConfig.CleanSplits + ", dry-run=" + PluginConfig.DryRun);
            }
            catch (Exception ex)
            {
                ready = false;
                Paused = true;
                RemovePatch();
                Instance = null;
                Log.Error("Initialization failed; split handling is disabled.", ex);
            }
        }

        public void Update()
        {
            if (!ready) return;
            try { SplitPatch.Update(this); }
            catch (Exception ex)
            {
                Paused = true;
                SplitPatch.Clear();
                Log.Error("Update failed; split handling paused until admin resume.", ex);
            }
        }

        internal bool Active => ready && !Paused && PluginConfig != null && PluginConfig.Enable;
        internal string Status => "Enabled=" + Active + ", config enabled=" + PluginConfig.Enable
            + ", paused=" + Paused + ", cleanup=" + PluginConfig.CleanSplits
            + ", dry-run=" + PluginConfig.DryRun + ", threshold=" + PluginConfig.SplitThreshold
            + ", detached-only=true, protect cockpits=" + PluginConfig.ProtectCockpits
            + ", protect remote controls=" + PluginConfig.ProtectRemoteControls
            + ", protect landing gear=" + PluginConfig.ProtectLandingGearAttachments;

        public void Dispose()
        {
            if (PluginConfig != null) PluginConfig.PropertyChanged -= OnPolicyChanged;
            InvalidatePendingCleanup();
            persistence?.Dispose();
            persistence = null;
            ready = false;
            Paused = true;
            Instance = null;
            SplitPatch.Clear();
            RemovePatch();
        }

        private void RemovePatch()
        {
            if (harmony == null || target == null) return;
            try
            {
                if (prefix != null) harmony.Unpatch(target, prefix);
                if (postfix != null) harmony.Unpatch(target, postfix);
            }
            catch (Exception ex) { Log.Error("Could not remove own patches.", ex); }
        }
    }
}

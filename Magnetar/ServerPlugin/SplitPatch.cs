using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Network;

namespace GridSplitNameKeeper.Magnetar
{
    // Port of N1Ran's split handling. Only newly created targets of MoveBlocks
    // are considered; never scan the world or delete arbitrary pre-existing grids.
    internal static class SplitPatch
    {
        private const int DelayFrames = 120;
        private const int MaxPending = 4096;
        private const int MaxPerUpdate = 64;
        private static readonly object Gate = new object();
        private static readonly Queue<Work> Pending = new Queue<Work>();
        private static MySession session;
        private static long tick;
        private static bool overflowLogged;

        internal sealed class SplitState
        {
            internal MySession Session;
            internal string ParentName;
            internal long PolicyRevision;
        }

        private sealed class Work
        {
            internal MySession Session;
            internal long Due, PolicyRevision;
            internal MyCubeGrid From, To, Candidate, Survivor;
            internal string ParentName, InitialName;
            internal HashSet<MySlimBlock> CandidateBlocks;
        }

        internal static void Before(MyCubeGrid __0, MyCubeGrid __1, out SplitState __state)
        {
            __state = null;
            try
            {
                var plugin = Plugin.Instance;
                var world = MySession.Static;
                if (plugin == null || !plugin.Active || !Sync.IsServer || world == null
                    || !Open(__0) || !Open(__1) || ReferenceEquals(__0, __1)
                    || __1.BlocksCount != 0) return;
                __state = new SplitState { Session = world, ParentName = __0.DisplayName, PolicyRevision = plugin.PolicyRevision };
            }
            catch (Exception ex) { Plugin.Log.Error("Split prefix ignored after error.", ex); }
        }

        internal static void After(MyCubeGrid __0, MyCubeGrid __1, SplitState __state)
        {
            if (__state == null) return;
            try
            {
                var plugin = Plugin.Instance;
                if (plugin == null || !plugin.Active || !ReferenceEquals(MySession.Static, __state.Session)
                    || !Open(__0) || !Open(__1) || __1.BlocksCount == 0) return;
                var cfg = plugin.PluginConfig;
                var work = new Work
                {
                    Session = __state.Session, From = __0, To = __1,
                    ParentName = __state.ParentName, InitialName = __1.DisplayName, PolicyRevision = __state.PolicyRevision
                };
                // Never queue the original grid for deletion, even when smaller.
                // Only the empty-before-MoveBlocks target can be a candidate.
                if (cfg.CleanSplits && work.PolicyRevision == plugin.PolicyRevision
                    && CleanupPolicy.IsDetachedCandidate(__0.BlocksCount, __1.BlocksCount, cfg.SplitThreshold))
                {
                    work.Candidate = __1;
                    work.Survivor = __0;
                    work.CandidateBlocks = new HashSet<MySlimBlock>(__1.GetBlocks());
                }
                if (work.Candidate == null && (!cfg.KeepSplitName || __1.BlocksCount <= cfg.RenameGridBlockMin)) return;
                lock (Gate)
                {
                    if (!ReferenceEquals(session, work.Session))
                    {
                        Pending.Clear(); session = work.Session; tick = 0; overflowLogged = false;
                    }
                    if (Pending.Count >= MaxPending)
                    {
                        if (!overflowLogged) Plugin.Log.Warning("Split queue full; new actions skipped.");
                        overflowLogged = true;
                        return;
                    }
                    work.Due = tick + DelayFrames;
                    Pending.Enqueue(work);
                }
            }
            catch (Exception ex) { Plugin.Log.Error("Split ignored after error.", ex); }
        }

        internal static void Clear()
        {
            lock (Gate) { Pending.Clear(); session = null; tick = 0; overflowLogged = false; }
        }

        internal static void Update(Plugin plugin)
        {
            if (!plugin.Active || !Sync.IsServer || MySession.Static == null) { Clear(); return; }
            lock (Gate)
            {
                if (!ReferenceEquals(session, MySession.Static))
                {
                    Pending.Clear(); session = MySession.Static; tick = 0; overflowLogged = false;
                }
                tick++;
            }
            for (int i = 0; i < MaxPerUpdate; i++)
            {
                Work work;
                lock (Gate)
                {
                    if (Pending.Count == 0 || Pending.Peek().Due > tick) break;
                    work = Pending.Dequeue();
                    if (Pending.Count < MaxPending) overflowLogged = false;
                }
                if (!plugin.Active || !ReferenceEquals(MySession.Static, work.Session)) continue;
                try { Apply(plugin, work); }
                catch (Exception ex) { Plugin.Log.Error("Deferred split action skipped after error.", ex); }
            }
        }

        private static void Apply(Plugin plugin, Work work)
        {
            var cfg = plugin.PluginConfig;
            bool deletedTarget = false;
            if (cfg.CleanSplits && work.PolicyRevision == plugin.PolicyRevision && Eligible(work, cfg))
            {
                if (cfg.DryRun)
                    Plugin.Log.Info("DRY RUN: would close " + work.Candidate.DisplayName + " (" + work.Candidate.BlocksCount + " blocks, ID " + work.Candidate.EntityId + ")");
                else
                {
                    // Revalidate immediately before issuing the close request.
                    if (!plugin.Active || !cfg.CleanSplits || cfg.DryRun
                        || work.PolicyRevision != plugin.PolicyRevision || !Eligible(work, cfg)) return;
                    work.Candidate.SendGridCloseRequest();
                    deletedTarget = ReferenceEquals(work.Candidate, work.To);
                    Plugin.Log.Info("Requested close of split debris ID " + work.Candidate.EntityId);
                }
            }
            if (deletedTarget || !plugin.Active || !cfg.KeepSplitName || !Live(work.To)
                || work.To.BlocksCount <= cfg.RenameGridBlockMin || string.IsNullOrWhiteSpace(work.ParentName)) return;
            // Do not overwrite a new name set by a player or another plugin during the delay.
            if (!string.Equals(work.To.DisplayName, work.InitialName, StringComparison.Ordinal)) return;
            string next = NextName(work.ParentName);
            if (string.Equals(next, work.To.DisplayName, StringComparison.Ordinal)) return;
            work.To.ChangeDisplayNameRequest(next);
            Plugin.Log.Info("Renamed split grid ID " + work.To.EntityId + " to " + next);
        }

        private static bool Eligible(Work work, Settings cfg)
        {
            var grid = work.Candidate;
            if (!ReferenceEquals(grid, work.To) || ReferenceEquals(grid, work.From)
                || !ReferenceEquals(work.Survivor, work.From)
                || !Live(grid) || !Live(work.Survivor) || work.CandidateBlocks == null
                || !CleanupPolicy.IsDetachedCandidate(work.Survivor.BlocksCount, grid.BlocksCount, cfg.SplitThreshold)
                || grid.BlocksCount != work.CandidateBlocks.Count
                || !work.CandidateBlocks.SetEquals(grid.GetBlocks())) return false;
            // A detached fragment must not be connected to any other physical
            // grid (e.g. a mechanical joint or a locked connector).
            var groups = MyAPIGateway.GridGroups;
            if (groups == null) return false;
            var linked = new List<IMyCubeGrid>();
            groups.GetGroup(grid, GridLinkTypeEnum.Physical, linked);
            if (linked.Count != 1 || !ReferenceEquals(linked[0], grid)) return false;
            if (cfg.ProtectLandingGearAttachments)
            {
                // NoContactDamage includes landing gear links in either direction,
                // including a different grid's gear locked to this fragment.
                linked.Clear();
                groups.GetGroup(grid, GridLinkTypeEnum.NoContactDamage, linked);
                if (linked.Count != 1 || !ReferenceEquals(linked[0], grid)) return false;
            }
            var protectedIds = new HashSet<string>(cfg.IgnoreBlockList ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var block in grid.GetBlocks())
            {
                if (block.FatBlock is MyShipController controller && controller.Pilot != null) return false;
                // Protect even damaged/unpowered control blocks: function can be restored.
                if (cfg.ProtectCockpits && block.FatBlock is Sandbox.ModAPI.IMyCockpit) return false;
                if (cfg.ProtectRemoteControls && block.FatBlock is Sandbox.ModAPI.IMyRemoteControl) return false;
                // Covers own gear locked to voxels as well as grid attachments.
                if (cfg.ProtectLandingGearAttachments && block.FatBlock is SpaceEngineers.Game.ModAPI.Ingame.IMyLandingGear gear && gear.IsLocked) return false;
                var id = block.BlockDefinition.Id;
                var type = id.TypeId.ToString();
                const string prefix = "MyObjectBuilder_";
                if (protectedIds.Contains(id.SubtypeId.ToString()) || protectedIds.Contains(type)
                    || (type.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        && protectedIds.Contains(type.Substring(prefix.Length)))) return false;
            }
            return true;
        }

        private static bool Open(MyCubeGrid grid) => grid != null && !grid.Closed && !grid.MarkedForClose;
        private static bool Live(MyCubeGrid grid) => Open(grid)
            && MyEntities.TryGetEntityById(grid.EntityId, out var entity) && ReferenceEquals(entity, grid);

        internal static string NextName(string name)
        {
            int split = name.LastIndexOf(' ');
            if (split >= 0 && int.TryParse(name.Substring(split + 1), NumberStyles.None,
                CultureInfo.InvariantCulture, out int suffix) && suffix < int.MaxValue)
                return name.Substring(0, split) + " " + (suffix + 1).ToString(CultureInfo.InvariantCulture);
            return name + " 1";
        }
    }
}

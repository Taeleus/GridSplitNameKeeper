namespace GridSplitNameKeeper.Magnetar
{
    internal static class CleanupPolicy
    {
        internal static bool IsDetachedCandidate(int originalBlocks, int detachedBlocks, int threshold)
            => threshold > 0 && detachedBlocks > 0 && detachedBlocks <= threshold && detachedBlocks < originalBlocks;
    }
}

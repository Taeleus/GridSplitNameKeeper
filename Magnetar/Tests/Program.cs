using System;
using GridSplitNameKeeper.Magnetar;
static void Check(bool value) { if (!value) throw new Exception("Cleanup policy assertion failed"); }
Check(CleanupPolicy.IsDetachedCandidate(100, 20, 20));
Check(CleanupPolicy.IsDetachedCandidate(21, 20, 20));
Check(!CleanupPolicy.IsDetachedCandidate(20, 100, 20));
Check(!CleanupPolicy.IsDetachedCandidate(20, 20, 20));
Check(!CleanupPolicy.IsDetachedCandidate(100, 21, 20));
Check(!CleanupPolicy.IsDetachedCandidate(100, 0, 20));
Check(!CleanupPolicy.IsDetachedCandidate(100, 1, 0));
Check(!CleanupPolicy.IsDetachedCandidate(0, 1, 20));
Console.WriteLine("PASS: 8 detached-only cleanup policy checks");

using System;

namespace Fdp.Testing
{
    /// <summary>
    /// ⭐ <c>CE-5023</c> (terrain) — the ONE way a rail measures "0 B a steady frame" (R-2084): the bytes the CURRENT thread allocates over a steady window, as the
    /// SMALLEST of <paramref name="tries"/> runs of that window. ⭐ A real per-frame allocation shows in every run; ⛔ a one-off the runtime books to the thread does not.
    /// 📐 Measured on <c>MineTriggerTests</c>: 13 of 36 000 frames booked 584 / 5 256 / 5 664 / 7 400 B — always one of those sizes, in a different section of the system
    /// each time (field refresh, bodies, clearing), with no work done and no gen-0 collection, tiered compilation on or off ⇒ not the code under test.
    /// Run the window once unmeasured first (the caller's warm-up), so first-time paths and buffer growth land outside it.
    /// </summary>
    public static class SteadyAllocation
    {
        public static long Bytes(Action window, int tries = 3)
        {
            long best = long.MaxValue;
            for (int i = 0; i < tries && best > 0; i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                window();
                best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            return best;
        }
    }
}

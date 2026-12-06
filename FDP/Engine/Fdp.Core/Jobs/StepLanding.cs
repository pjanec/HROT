using System.Threading.Tasks;

namespace Fdp.Core.Jobs
{
    /// <summary>
    /// ⭐ CE-4794 (R-3035 extended past the kernel modules, R-4308 ④; DESIGN_Time_Architecture.md §17.y.1) — the ONE rule for WHEN a result made off the frame
    /// (a background bake, a service call) may land in the simulation. In Deterministic mode (<see cref="SimulationModeSelector"/>, R-4218), a result
    /// submitted at frame F lands on a PAUSED frame as soon as it is complete (no step runs there; a load before step 1 needs it, R-243 / R-244), and
    /// on the FIRST ADVANCING frame after F at the latest, waited for there. In Throughput mode it lands as soon as it is complete.
    /// ⇒ which step reads it is the sim's, never the wall clock's. 0 B per call.
    /// </summary>
    public static class StepLanding
    {
        /// <summary>The frame to stamp a submission with: the world's <see cref="GlobalTime.FrameNumber"/>, or -1 with no world / no clock.</summary>
        public static long FrameOf(EntityRepository? world)
            => world != null && world.HasSingletonUnmanaged<GlobalTime>() ? world.GetSingletonUnmanagedRO<GlobalTime>().FrameNumber : -1;

        /// <summary>
        /// May <paramref name="task"/> land on this frame? True ⇒ the caller harvests it now (it is complete; a fault is the caller's to read). In Deterministic
        /// mode on the first advancing frame after <paramref name="submittedFrame"/> this WAITS for the task. No world / no clock ⇒ as soon as it is complete.
        /// </summary>
        public static bool MayLand(Task task, long submittedFrame, EntityRepository? world)
        {
            if (task.IsCompleted) return true;
            if (ParallelEntities.Mode != SimulationMode.Deterministic) return false;
            if (world == null || !world.HasSingletonUnmanaged<GlobalTime>()) return false;
            ref readonly var now = ref world.GetSingletonUnmanagedRO<GlobalTime>();
            if (!now.IsAdvancing || now.FrameNumber <= submittedFrame) return false;
            try { task.Wait(); } catch { /* a faulted / cancelled task lands as such: the caller reads it */ }
            return true;
        }
    }
}

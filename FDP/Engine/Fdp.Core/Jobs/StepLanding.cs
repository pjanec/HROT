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
        /// <summary>
        /// ⭐ <c>CE-3564</c> — start off-frame work whose result lands through <see cref="MayLand"/>: <paramref name="work"/> runs on a worker with the
        /// progress bound to <paramref name="world"/> (<see cref="LoadProgress.Of"/>) as its ambient progress, so its <see cref="LoadProgress.Report"/> calls keep the
        /// node's heartbeat alive while a Deterministic step waits for it. No binding ⇒ a plain <see cref="Task.Run{TResult}(System.Func{TResult})"/>.
        /// </summary>
        public static Task<T> Start<T>(EntityRepository? world, System.Func<T> work)
        {
            var progress = LoadProgress.Of(world);
            if (progress == null) return Task.Run(work);
            var previous = LoadProgress.Current;
            LoadProgress.Current = progress;   // captured by Task.Run (the execution context flows the AsyncLocal)
            try { return Task.Run(work); }
            finally { LoadProgress.Current = previous; }
        }

        public static bool MayLand(Task task, long submittedFrame, EntityRepository? world)
        {
            if (task.IsCompleted) return true;
            if (ParallelEntities.Mode != SimulationMode.Deterministic) return false;
            if (world == null || !world.HasSingletonUnmanaged<GlobalTime>()) return false;
            ref readonly var now = ref world.GetSingletonUnmanagedRO<GlobalTime>();
            if (!now.IsAdvancing || now.FrameNumber <= submittedFrame) return false;
            // ⭐ CE-3564 — the wait holds the frame, so the frame's heartbeat stops: while it waits, the node's progress is ACTIVE, and the heartbeat pump
            //   (CE-2417) beats as long as the awaited work reports progress (StepLanding.Start flows it in). No progress ⇒ no beat ⇒ a hung job still ejects.
            var progress = LoadProgress.Of(world);
            if (progress != null)
            {
                using (progress.Active("step landing"))
                    try { task.Wait(); } catch { /* a faulted / cancelled task lands as such: the caller reads it */ }
            }
            else
                try { task.Wait(); } catch { /* a faulted / cancelled task lands as such: the caller reads it */ }
            return true;
        }
    }
}

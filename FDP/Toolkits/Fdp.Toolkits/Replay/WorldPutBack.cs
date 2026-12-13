using System;
using Fdp.Core;
using Fdp.Toolkit.Orchestration.Preview;

namespace Fdp.Toolkit.Replay
{
    /// <summary>
    /// ⭐⭐ <c>CE-3565</c> (restore design §1n) — <b>what a node hands EVERY restore of its world</b>, composed ONCE per node (<c>EcsHostClusterHandlers</c>)
    /// and given to the dry run, the checkpoint restore and the review alike — so a new piece of state outside the ECS is added once and every restore
    /// resets it. 🔒 User: <i>"pls share the same code, no duplication"</i>.
    /// </summary>
    /// <param name="Accumulator">The step-event history <see cref="AfterRestore"/> restarts (D4).</param>
    /// <param name="WorldReplaced">The lifecycle module's world replacement (<c>EntityLifecycleModule.OnWorldReplaced</c>): clear, and re-derive the protocols
    /// the restored world implies.</param>
    /// <param name="ResumeSchedule">The kernel's <c>ResumeAfterRestore(events, slotsRan, owed)</c>: the held events are published at the clock's snap, after the
    /// history restarts, and every slow module either counts as having run the restored slot (a checkpoint mid-run) or runs on the first step (a dry run's
    /// start, as after a load).</param>
    public sealed record RestoreParticipants(
        EventAccumulator? Accumulator = null,
        Action<bool>? WorldReplaced = null,
        Action<FdpEventBus, bool, EventAccumulator.OwedEvents?>? ResumeSchedule = null)
    {
        /// <summary>Nothing outside the world (a host with no kernel, no lifecycle module — and the rails).</summary>
        public static readonly RestoreParticipants None = new();
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3565</c> (restore design §1n) — <b>THE put-back: the one sequence every restore of a world runs</b> (a dry run's exit, a checkpoint restore,
    /// a review's return, R1's restore). Was <c>ReferenceCheckpointHandler.PutBack</c> (checkpoints only) beside the dry run's own steps, which dropped the
    /// events the load had left for the first step (D2) — 📐 measured: after Stop the second Play's brains never started.
    /// <list type="number">
    /// <item>the keyframe in place (D8: versions only grow), keeping its UNCONSUMED events (CE-3316: published in its frame, seen by nobody — to the bus at the snap);</item>
    /// <item>the captured state that has a capture moment (<paramref name="captured"/>: the id pool, the entity map — a dry run's);</item>
    /// <item><see cref="AfterRestore.Run"/> (the entity map re-derived, <c>WorldEpoch.Restored</c>, the step window restarted, the republish) — then <paramref name="owed"/>,
    /// what the history's readers were still owed at the restored moment (a dry run's, <see cref="EventAccumulator.TakeOwed"/> at Play), back into the history:
    /// to those readers only, never the bus (a paused reader had them already);</item>
    /// <item>the lifecycle module's world replacement;</item>
    /// <item>the kernel told: publish the events at the clock's snap, and how the slow modules resume (<paramref name="slotsRan"/>).</item>
    /// </list>
    /// ⚠ The clock is not moved here: the caller snaps it to the restored moment afterwards (D5) — the events and the slot reset land at that snap.
    /// </summary>
    public static class WorldPutBack
    {
        public static void Run(EntityRepository world, WorldKeyframe keyframe, RestoreParticipants participants,
                               PreviewStateBracket? captured = null, EventAccumulator.OwedEvents? owed = null, bool slotsRan = true)
        {
            if (world is null) throw new ArgumentNullException(nameof(world));
            if (keyframe is null) throw new ArgumentNullException(nameof(keyframe));
            participants ??= RestoreParticipants.None;

            var unconsumed = WorldKeyframes.ApplyKeepingUnconsumedEvents(world, keyframe);
            captured?.Restore();                               // AFTER the apply — the map describes entities the apply just put back
            AfterRestore.Run(world, participants.Accumulator); // entity map · WorldEpoch.Restored · the step window (D4) · the republish
            participants.WorldReplaced?.Invoke(true);          // the ELM: clear, and re-derive the protocols the restored world implies
            // the keyframe's never-seen events (to the bus) and the history's owed ones (to the history) at the clock's snap, after its restart — whichever
            //   of the snap and this restore comes first — and the slow modules' schedule. ⚠ No kernel (an undo): the owed go straight back.
            if (participants.ResumeSchedule is { } resume) resume(unconsumed, slotsRan, owed);
            else if (owed != null) participants.Accumulator?.RestoreOwed(owed);
        }
    }
}

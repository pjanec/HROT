using Fdp.Core;

namespace Fdp.Toolkit.Time.Domain
{
    public struct AdvanceFrameIntent
    {
        public long   FrameID;
        public float  FixedDelta;
        public double TargetSimTime;   // 0 = use FixedDelta; >0 = snap sim time to this value
    }

    public struct FrameStepCompletedEvent
    {
        public long FrameID;
        public NodeId NodeID;
    }

    // Bus-driven time control intents (HEXAG2-S010/S011).
    /// <summary>
    /// A pause request. ⭐⭐ <c>CE-3547</c> — <see cref="ByOperator"/> is set ONLY by an operator's pause (the UI's ⏸, a remote node's
    /// <c>PauseTime</c> op — the API, a scenario's <c>do: pause</c>): such a pause of a LIVE cluster runs every node on to the Future Barrier
    /// (<c>MasterSyncController.FutureBarrierNow</c>). ⛔ Every other pause — a seek, a review, a checkpoint restore, a stop, a replay's end —
    /// leaves it false and freezes at once, as before: the world is about to be replaced and nothing may run under it.
    /// </summary>
    public struct PauseTimeIntent    { public bool ByOperator; }
    public struct ResumeTimeIntent   { }
    public struct StepTimeIntent     { public float DeltaSeconds; }
    public struct SetTimeScaleIntent { public float TimeScale; }

    /// <summary>
    /// ⭐ Q86 §4-C (R-215) — the ONE time discontinuity, as a request: the master jumps to <see cref="Position"/> and
    /// pauses (<c>MasterSyncController.SnapAndPause</c>, slave roster kept). Read BEFORE pause/resume in the same frame,
    /// so "snap, then resume" (a load that runs) lands in that order.
    /// </summary>
    public struct SnapTimeIntent     { public Fdp.Core.GlobalTime Position; }

    /// <summary>
    /// ⭐⭐ <c>CE-3329</c> P1 (R4 as amended, F14) — a NON-PAUSING jump of a running clock to <see cref="TotalTime"/>: the replay's sim
    /// axis skips a paused stretch with it. ⛔ Not <see cref="SnapTimeIntent"/>: a snap pauses and moves the timeline epoch, so the
    /// kernel resets every slot (<c>ModuleHostKernel.cs:570-592</c>) — at every jump. Ignored unless the clock is running.
    /// </summary>
    public struct JumpTimeIntent     { public double TotalTime; }

    /// <summary>
    /// Published by ClusterMaster when the participating slave node set changes.
    /// MasterSyncController drains this to keep _expectedSlaves current without a direct
    /// coupling between ClusterMaster and MasterSyncController (HEXAG2-S011).
    /// </summary>
    public struct SlaveNodeSetUpdatedEvent
    {
        public System.Collections.Generic.IReadOnlySet<int> SlaveNodeIds;
    }
}

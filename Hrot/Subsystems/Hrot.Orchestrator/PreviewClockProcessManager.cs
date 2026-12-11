// PreviewClockProcessManager.cs
// ⭐ CE-3299 B2 / D5 — a cluster dry run puts the CLOCK back with the world.

using System;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Time;
using Fdp.ModuleHost.Time;

namespace Hrot.Orchestrator;

/// <summary>
/// ⭐⭐ <c>CE-3299</c> B2 / <c>D5</c> (restore design §5) — <b>the clock goes back with the world when a CLUSTER dry run ends.</b>
/// Every node's <c>ReferencePreviewHandler</c> rewinds its world at <c>UnloadingPreview</c>; the time it rewinds to is the master's, so
/// the master snaps its clock — the one time discontinuity (<see cref="ITimeCommands.SnapTo"/>, Time Architecture §12a) — to the
/// position it held when the dry run started, and every node follows the master's clock.
/// <para>The editor's own Play/Stop already does this locally (<c>EditorPreviewController</c>, <c>CE-3156</c>); this closes the same gap
/// on the path the cluster master drives (<c>LoadingPreview</c> → … → <c>UnloadingPreview</c> → <c>OperatingEdit</c>), which had none.</para>
/// </summary>
public sealed class PreviewClockProcessManager
{
    private readonly FdpEventBus     _bus;
    private readonly ITimeController _reads;
    private readonly ITimeCommands   _time;

    private ClusterState _last;
    private GlobalTime?  _enteredAt;
    private GlobalTime   _editClock;     // ⭐ CE-3565 — the clock while the cluster EDITS (paused there): where a dry run started
    private bool         _haveEditClock;

    public PreviewClockProcessManager(FdpEventBus bus, ITimeController reads, ITimeCommands time)
    {
        _bus   = bus   ?? throw new ArgumentNullException(nameof(bus));
        _reads = reads ?? throw new ArgumentNullException(nameof(reads));
        _time  = time  ?? throw new ArgumentNullException(nameof(time));
    }

    /// <summary>The position the running dry run will be put back to (null when none runs). Exposed for rails.</summary>
    public GlobalTime? EnteredAt => _enteredAt;

    public void Tick()
    {
        foreach (var ev in _bus.ReadManaged<ClusterStateTransitionedEvent>())
        {
            var now = ev.NewStateId;
            if (now == ClusterState.LoadingPreview && _enteredAt == null)
            {
                _enteredAt = _reads.GetCurrentState();   // the position the world snapshot belongs to — taken before time runs
            }
            // ⭐⭐ CE-3565 — the master announces a dry run's END STATES only (Edit → OperatingPreview → OperatingEdit: 📐 measured, no LoadingPreview /
            //   UnloadingPreview reaches this bus), so the entry is the clock the cluster held while it EDITED and the exit is Preview → Edit.
            //   ⛔ Before, both keyed on the intermediate states: the world was rewound and the clock was not (user, 2026-12-11).
            else if (now == ClusterState.OperatingPreview && _enteredAt == null && _last == ClusterState.OperatingEdit && _haveEditClock)
            {
                _enteredAt = _editClock;
            }
            // ⭐⭐ CE-3565 (restore design §1n) — the exit: back in Edit FROM the dry run, every node has put its world back (the master announces the
            //   end state when the round completes) — the clock snaps NOW, after the restore, as after a checkpoint restore: the kernel publishes the
            //   events the dry run held for the first step at this snap, and every slow module runs on the first step (as after a load).
            //   ⛔ HISTORY: armed on UnloadingPreview, which the master never announces (the clock never went back); then snapped at the exit's
            //   ACCEPT, before the restore (6376dfe67f) — which left the held events nowhere to land.
            else if (now == ClusterState.OperatingEdit && _last is ClusterState.OperatingPreview or ClusterState.UnloadingPreview && _enteredAt is { } at)
            {
                _time.SnapTo(at);
                _enteredAt = null;
            }
            else if (now is not (ClusterState.LoadingPreview or ClusterState.OperatingPreview or ClusterState.UnloadingPreview))
                _enteredAt = null;   // the dry run ended some other way (abort, a load) — nothing to put back
            _last = now;
        }
        if (_last == ClusterState.OperatingEdit)
        {
            _editClock = _reads.GetCurrentState();   // 0 B: a struct
            _haveEditClock = true;
        }
    }
}

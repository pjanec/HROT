using Fdp.Toolkit.Replication;
using Hrot.Core.Mission;

namespace Hrot.UI.Common.Facades;

/// <summary>
/// Port interface for asynchronous map-interaction picking operations.
/// Provides a clean async/await API over user-driven location, entity, and area picks,
/// independent of the underlying transport or IG communication mechanism.
/// </summary>
public interface IMapPickService
{
    /// <summary>
    /// Requests a map-side location pick from the operator.
    /// Returns a <see cref="Task{GeoPoint}"/> that resolves when the operator clicks the map.
    /// </summary>
    /// <param name="ct">
    /// Optional cancellation token. When cancelled the returned task transitions
    /// to a <see cref="TaskCanceledException"/> fault.
    /// </param>
    /// <summary>⭐ <c>CE-4206</c> R3 (F8) — this service can centre the map (a host with a canvas). Default false.</summary>
    bool CanShowOnMap => false;

    /// <summary>⭐ <c>CE-4206</c> R3 (F8) — centres the map on a network-id entity. Default: nothing.</summary>
    void ShowOnMap(Fdp.Toolkit.Replication.EntityRef entity) { }

    /// <summary>⭐ <c>CE-4206</c> R3 (F8) — centres the map on a local-metres point. Default: nothing.</summary>
    void ShowOnMap(Fdp.Core.WorldPoint point) { }

    /// <summary>⭐ N-5 (DESIGN_Struct_Editor §5) — where the operator's PRIMARY selection stands (the entity picker's distance column). Default: none.</summary>
    bool TryGetSelectionPosition(out Fdp.Core.WorldPoint position) { position = default; return false; }

    /// <summary>⭐ CE-4973 (LC-47) — the network id of the operator's PRIMARY selection (the entity picker leaves it out: a unit is never its own target). Default: none.</summary>
    bool TryGetSelectionId(out int networkId) { networkId = 0; return false; }

    /// <summary>
    /// ⭐ <c>CE-4206</c> R2 (DESIGN_Map_Picking_Unification §6.3 F6) — edits an <see cref="Fdp.Toolkit.Replication.AreaLink"/> SHAPE (circle / rectangle) on the map with
    /// handles, starting from <paramref name="start"/> (a non-shape start = place a new circle with the first click). Completes with the edited shape on Enter / right-click;
    /// the task is CANCELLED on Esc. The DEFAULT answers <paramref name="start"/> unchanged at once — a service that cannot edit on a map.
    /// </summary>
    Task<Fdp.Toolkit.Replication.AreaLink> EditAreaAsync(Fdp.Toolkit.Replication.AreaLink start, CancellationToken ct = default)
        => Task.FromResult(start);

    /// <summary>
    /// ⭐ <c>CE-4206</c> R1 — the live reference scope over the repository this service picks in (names, GUIDs, keys for the reference leaves);
    /// <see langword="null"/> for a service with no repository. <c>MapPickBroker.References</c> reads it.
    /// </summary>
    Fdp.Toolkit.Scenario.LiveRefScope? References => null;

    /// <summary>⭐ U-10 (DESIGN_Show_On_Map §2) — the preview service of this service's map (one per map, a canvas resource); null without one.</summary>
    Fdp.Presentation.Editing.MapPreview? Preview => null;

    Task<Hrot.Core.Mission.GeoPoint> PickLocationAsync(CancellationToken ct = default);

    /// <summary>
    /// ⭐ <c>S0</c> item 5 (<c>DESIGN_Scenario_Rules</c> §9.8.0, SR-135) — the same pick answered in LOCAL METRES (the engine's only frame; a
    /// params field's <c>PointLink</c> is written from it, with no geodetic round trip). A map host overrides it with the clicked world point;
    /// the DEFAULT derives it from <see cref="PickLocationAsync"/> exactly as that adapter's no-transform fallback does (X = longitude field,
    /// Y = latitude field), so a service that only knows geodetic picks keeps working.
    /// </summary>
    Task<Fdp.Core.WorldPoint> PickLocalAsync(CancellationToken ct = default)
    {
        // ⛔ not an `async` method: a poller reads IsCompleted the moment the pick completes, and an `await` continuation only runs
        //   inline when no SynchronizationContext is current (a test host installs one) — ExecuteSynchronously always does.
        var result = new TaskCompletionSource<Fdp.Core.WorldPoint>();
        PickLocationAsync(ct).ContinueWith(t =>
        {
            if (t.IsCanceled) result.TrySetCanceled();
            else if (t.IsFaulted) result.TrySetException(t.Exception!.InnerExceptions);
            else result.TrySetResult(new Fdp.Core.WorldPoint((float)t.Result.Longitude, (float)t.Result.Latitude, 0f));
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return result.Task;
    }

    /// <summary>
    /// ⭐ CE-6500 (DESIGN_Bridge_Laying §13) — TWO points in one gesture: click A, then B, with a line from A to the cursor and, when <paramref name="hint"/> is given, its
    /// live label (the words and whether they are good news) for (A, cursor). Cancelled on Esc / right-click. The DEFAULT asks two location picks in turn (no line):
    /// a service with no map still answers.
    /// </summary>
    Task<(Fdp.Core.WorldPoint A, Fdp.Core.WorldPoint B)> PickSegmentAsync(string? firstPrompt, string? secondPrompt,
        Func<System.Numerics.Vector2, System.Numerics.Vector2, Fdp.Toolkit.Vis2D.Gizmos.SegmentHint>? hint = null, CancellationToken ct = default)
    {
        var result = new TaskCompletionSource<(Fdp.Core.WorldPoint, Fdp.Core.WorldPoint)>();
        PickLocalAsync(firstPrompt, ct).ContinueWith(first =>
        {
            if (first.IsCanceled) { result.TrySetCanceled(); return; }
            if (first.IsFaulted) { result.TrySetException(first.Exception!.InnerExceptions); return; }
            PickLocalAsync(secondPrompt, ct).ContinueWith(second =>
            {
                if (second.IsCanceled) result.TrySetCanceled();
                else if (second.IsFaulted) result.TrySetException(second.Exception!.InnerExceptions);
                else result.TrySetResult((first.Result, second.Result));
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return result.Task;
    }

    /// <summary>
    /// ⭐ CE-4979 (walk 6 S-1) — a SECTOR around <paramref name="apex"/> in one gesture: click the left edge, then the right edge (compass bearings from the apex), and with
    /// <paramref name="withRange"/> the outer range — the sector drawn live (<see cref="Fdp.Toolkit.Vis2D.Gizmos.SectorPickerGizmo"/>). Cancelled on Esc / right-click.
    /// The DEFAULT asks the clicks as location picks in turn (no live arc): a service with no map still answers.
    /// </summary>
    Task<Fdp.Toolkit.Vis2D.Gizmos.PickedSector> PickSectorAsync(Fdp.Core.WorldPoint apex, bool withRange, CancellationToken ct = default)
    {
        var a = new System.Numerics.Vector2(apex.X, apex.Y);
        var result = new TaskCompletionSource<Fdp.Toolkit.Vis2D.Gizmos.PickedSector>();
        PickLocalAsync(Hrot.ScenarioEditor.Tools.PickPrompts.Sector(1), ct).ContinueWith(first =>
        {
            if (!first.IsCompletedSuccessfully) { result.TrySetCanceled(); return; }
            PickLocalAsync(Hrot.ScenarioEditor.Tools.PickPrompts.Sector(2), ct).ContinueWith(second =>
            {
                if (!second.IsCompletedSuccessfully) { result.TrySetCanceled(); return; }
                float left = Fdp.Toolkit.Vis2D.Gizmos.SectorArc.BearingTo(a, new System.Numerics.Vector2(first.Result.X, first.Result.Y));
                float right = Fdp.Toolkit.Vis2D.Gizmos.SectorArc.BearingTo(a, new System.Numerics.Vector2(second.Result.X, second.Result.Y));
                if (!withRange) { result.TrySetResult(new(left, right, 0f)); return; }
                PickLocalAsync(Hrot.ScenarioEditor.Tools.PickPrompts.Sector(3), ct).ContinueWith(third =>
                {
                    if (!third.IsCompletedSuccessfully) { result.TrySetCanceled(); return; }
                    result.TrySetResult(new(left, right, System.Numerics.Vector2.Distance(a, new System.Numerics.Vector2(third.Result.X, third.Result.Y))));
                }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return result.Task;
    }

    /// <summary>
    /// Requests a single entity pick from the operator, optionally filtered by layer preset names.
    /// Returns a <see cref="Task{Int32}"/> that resolves with the network entity ID when the
    /// operator clicks a valid entity on the map.
    /// </summary>
    /// <param name="filterPresets">
    /// Domain-specific layer preset names (e.g. <c>["road_graphs"]</c>).
    /// <c>null</c> is treated as empty (match all visible entities).
    /// </param>
    /// <param name="ct">Optional cancellation token.</param>
    Task<int> PickEntityAsync(string[]? filterPresets = null, CancellationToken ct = default);

    /// <summary>⭐ B-17 P4 — <see cref="PickLocalAsync(CancellationToken)"/> with the banner's words (<c>"Pick a point for Move to"</c>, <see cref="Hrot.ScenarioEditor.Tools.PickPrompts"/>). A service with no banner ignores it.</summary>
    Task<Fdp.Core.WorldPoint> PickLocalAsync(string? prompt, CancellationToken ct = default) => PickLocalAsync(ct);

    /// <summary>⭐ B-17 P4 — <see cref="PickEntityAsync(string[], CancellationToken)"/> with the banner's words. A service with no banner ignores it.</summary>
    Task<int> PickEntityAsync(string[]? filterPresets, string? prompt, CancellationToken ct = default) => PickEntityAsync(filterPresets, ct);

    /// <summary>
    /// Requests an area entity pick from the operator, returning all entities within the
    /// operator-drawn selection rectangle, optionally filtered by layer preset names.
    /// </summary>
    /// <param name="filterPresets">
    /// Domain-specific layer preset names. <c>null</c> matches all visible entities.
    /// </param>
    /// <param name="ct">Optional cancellation token.</param>
    Task<IReadOnlyList<int>> PickAreaEntitiesAsync(string[]? filterPresets = null, CancellationToken ct = default);

    /// <summary>
    /// ⭐ <c>CE-3171</c> (DESIGN_Entity_Control §8a) — the network id of the topmost entity drawn at world point
    /// <paramref name="worldXY"/> NOW, with no pick session: the hit test a click-driven tool (the RTS command tool) needs.
    /// -1 when nothing is there, or when this service has no map to test against (the default).
    /// </summary>
    int EntityAt(System.Numerics.Vector2 worldXY) => -1;

    /// <summary>⭐ U-25 / S4 (DESIGN_Initial_State §3) — the network id of a named <b>Point</b> (8816) under <paramref name="worldXY"/>, or -1: a location pick
    /// that lands on one stores the point's reference (<c>PointLink</c> with its GUID — resolved once, SR-130), not bare coordinates.</summary>
    int NamedPointAt(System.Numerics.Vector2 worldXY) => -1;
}

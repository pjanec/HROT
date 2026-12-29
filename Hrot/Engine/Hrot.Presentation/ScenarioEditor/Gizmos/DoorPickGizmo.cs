using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Components;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ <c>CE-6641</c> (📄 docs/DESIGN_Building_Interiors.md §3j "5f"; mockup docs/UX/door-state-visual.svg A) — a DOOR is clickable on the 2-D map: its leaf (as
/// <see cref="DoorLeafGizmo"/> draws it — along the wall, or swung open) is a pick segment of the door entity, so a click selects it (the Details Door tab) and a
/// right-click opens its menu (Open · Close · Lock · Unlock · Break). A selected door's leaf is drawn again in the selection blue. In 3-D the leaf box is picked
/// already (<c>EntityBodyLayer3D</c>, CE-1068).
/// <para>⭐ Per door entity (the framework iterates and culls by view); nothing at a far zoom (<see cref="DoorLeafGizmo.MaxMetresPerPixel"/>, the same band the leaf
/// lines are drawn in — a door you cannot see is not clickable). ⛔ Hot path: two reused points, no allocation per frame.</para>
/// </summary>
[GizmoProjector(typeof(DoorState), MaxMetresPerPixel = DoorLeafGizmo.MaxMetresPerPixel)]
public sealed class DoorPickGizmo : IStatelessGizmo
{
    /// <summary>The selected door's leaf (the selection blue of the map).</summary>
    public static readonly Rgba32 SelectedColour = new(86, 166, 250, 255);

    private readonly List<Vector2> _leaf = new(2) { default, default };

    public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository repo || !repo.HasManagedComponent<TerrainObjectKey>(entity) || !repo.HasSingletonManaged<TerrainWorld>()) return;
        var terrain = repo.GetSingletonManaged<TerrainWorld>();
        if (terrain == null) return;
        int i = terrain.DoorIndexOf(repo.GetComponent<TerrainObjectKey>(entity).Key);
        if (i < 0 || i >= terrain.DoorLeaves.Count) return;
        var fp = terrain.DoorLeaves[i].Footprint;
        if (fp.Length < 4) return;
        var state = view.GetComponentRO<DoorState>(entity).State;
        Span<(Vector2 From, Vector2 To)> segments = stackalloc (Vector2, Vector2)[DoorLeafGizmo.MaxSegments];
        int count = DoorLeafGizmo.Segments(fp, terrain.Doors[i].Kind, state, segments);   // ⭐ CE-13291 D-10 — what is drawn is what is picked
        float z = terrain.DoorLeaves[i].BaseZ;
        bool selected = view.HasComponent<SelectionState>(entity) && view.GetComponentRO<SelectionState>(entity).IsSelected;
        for (int s = 0; s < count; s++)
        {
            _leaf[0] = segments[s].From; _leaf[1] = segments[s].To;
            if (selected) draw.DrawLine(new Vector3(_leaf[0], z), new Vector3(_leaf[1], z), SelectedColour, 4.5f, layer: DebugTraceLayers.Doors);
            EntityPresentationGizmoShared.EmitPickSegments(draw, view, entity, _leaf, Vector2.Zero, isClosed: false, layer: DebugTraceLayers.Doors);
        }
    }
}

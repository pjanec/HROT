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
        var (hinge, closedTip) = DoorLeafGizmo.Leaf(fp);
        float z = terrain.DoorLeaves[i].BaseZ;
        bool selected = view.HasComponent<SelectionState>(entity) && view.GetComponentRO<SelectionState>(entity).IsSelected;
        var kind = terrain.DoorKindOf(i);
        // ⭐ CE-13291 — the drawn lines are the pick lines: a shut door's doorway, an open one's leaves (a Double's two, a Garage's jamb ticks plus the doorway, so it stays clickable)
        bool open = state == TerrainDoorState.Open;
        int lines = open ? DoorLeafGizmo.OpenLineCount(kind) : 1;
        for (int part = 0; part < lines; part++)
        {
            var (from, to) = open ? DoorLeafGizmo.OpenLine(hinge, closedTip, kind, part) : (hinge, closedTip);
            Pick(view, entity, draw, from, to, z, selected);
        }
        if (open && kind == TerrainDoorKind.Garage) Pick(view, entity, draw, hinge, closedTip, z, selected);
    }

    private void Pick(ISimulationView view, Entity entity, IDebugDrawBuilder draw, Vector2 from, Vector2 to, float z, bool selected)
    {
        _leaf[0] = from; _leaf[1] = to;
        if (selected) draw.DrawLine(new Vector3(from, z), new Vector3(to, z), SelectedColour, 4.5f, layer: DebugTraceLayers.Doors);
        EntityPresentationGizmoShared.EmitPickSegments(draw, view, entity, _leaf, Vector2.Zero, isClosed: false, layer: DebugTraceLayers.Doors);
    }
}

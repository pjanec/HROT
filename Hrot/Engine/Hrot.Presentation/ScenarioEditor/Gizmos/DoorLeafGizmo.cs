using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Terrain;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ <c>CE-3117</c> — the <b>doors</b> debug layer (📄 docs/DESIGN_Terrain_Combat_Tuning.md §5a): each door's leaf as a short line
/// from its hinge — along the wall when closed or locked, swung 90° when open — coloured by its live state (grey closed, green open,
/// purple locked, red ✕ destroyed). ⭐ CE-13291 D-10 — drawn by the door's KIND (<see cref="Segments"/>). The leaf geometry is the terrain's (<see cref="TerrainWorld.DoorLeaves"/>, index-aligned with
/// <see cref="TerrainWorld.Doors"/>); the state is <see cref="DoorStates.Of(ISimulationView, TerrainWorld)"/>, i.e. the recorded
/// <c>DoorState</c> of each door entity, so replay shows it too wherever the terrain is loaded (the Replay Browser: <c>CE-3118</c>).
/// Toggled by the <c>Doors</c> bit of the layer control.
/// <para>⭐ CE-1068/CE-1069 — THE 2-D door picture (the door entity has no symbol). In 3-D the map draws the real leaf
/// (<c>DoorLeaf3D</c>, a locked one tinted with <see cref="ColorOf"/>'s locked purple); these lines still lie at its foot there —
/// the 3-D pass draws <c>Map2D</c> primitives too (DESIGN_Map_3D_Mode.md §7), and the Doors toggle hides both.</para>
/// </summary>
[GizmoProjector]
public sealed class DoorLeafGizmo : IGlobalStatelessGizmo
{
    private static readonly Rgba32 ClosedColor    = new(110, 110, 110, 255);
    private static readonly Rgba32 OpenColor      = new(40, 180, 60, 255);
    private static readonly Rgba32 LockedColor    = new(150, 60, 200, 255);
    private static readonly Rgba32 DestroyedColor = new(220, 40, 40, 255);

    /// <summary>⭐ <c>CE-3133</c> — a door state's colour, shared with the Navmesh layer's doorway polygons (one table).</summary>
    public static Rgba32 ColorOf(TerrainDoorState state) => state switch
    {
        TerrainDoorState.Open      => OpenColor,
        TerrainDoorState.Locked    => LockedColor,
        TerrainDoorState.Destroyed => DestroyedColor,
        _                          => ClosedColor,
    };

    /// <summary>
    /// ⭐ CE-4388 (docs/DESIGN_Map_View_Filter.md D-3 / D-6, R-1049) — the coarsest map scale the door lines are drawn at (m per pixel): a door leaf is ≈ 1 m, so
    /// coarser than this it is under 4 px. 📐 Measured on Windows (scale-1, 6 911 doors): this gizmo emitted 6 911 primitives EVERY frame at EVERY zoom — 64 % of
    /// the map's buffer in a 3-D view, 93 % close in. 🔒 User, 2026-11-10: <i>"they are small and only visible at very high zoom, they dont need to be rendered at
    /// all at smaller zooms"</i>. In 3-D the door entity's own leaf (DoorLeaf3D) still draws.
    /// </summary>
    public const float MaxMetresPerPixel = 0.25f;

    public void Draw(ISimulationView view, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return;
        var world = repo.GetSingletonManaged<TerrainWorld>();
        if (world == null || world.Doors.Count == 0) return;
        // ⭐ CE-4388 (D-6) — the map's view: nothing at a far zoom, else only the doors in view (a host with no map view draws them all, as before)
        var mapView = draw is DebugPrimitiveBuffer buffer ? Hrot.ScenarioEditor.Map.MapInteractionPack.ViewOf(buffer) : null;
        if (mapView is { Active: true } && mapView.MetresPerPixel > MaxMetresPerPixel) return;
        var states = DoorStates.Of(repo, world);
        var leaves = world.DoorLeaves;
        Span<(Vector2 From, Vector2 To)> segments = stackalloc (Vector2, Vector2)[MaxSegments];
        for (int i = 0; i < world.Doors.Count && i < leaves.Count; i++)
        {
            var fp = leaves[i].Footprint;
            if (fp.Length < 4) continue;
            var (hinge, closedTip) = Leaf(fp);
            float z = leaves[i].BaseZ;
            var h3 = new Vector3(hinge, z);
            if (mapView != null && !mapView.Contains(h3)) continue;
            if (states[i] == TerrainDoorState.Destroyed)
            {
                var mid = new Vector3((hinge + closedTip) * 0.5f, z);
                draw.DrawLine(mid + new Vector3(-0.4f, -0.4f, 0), mid + new Vector3(0.4f, 0.4f, 0), DestroyedColor, 2.5f, layer: DebugTraceLayers.Doors);
                draw.DrawLine(mid + new Vector3(-0.4f, 0.4f, 0), mid + new Vector3(0.4f, -0.4f, 0), DestroyedColor, 2.5f, layer: DebugTraceLayers.Doors);
                continue;
            }
            int count = Segments(fp, world.Doors[i].Kind, states[i], segments);
            for (int s = 0; s < count; s++)
                draw.DrawLine(new Vector3(segments[s].From, z), new Vector3(segments[s].To, z), ColorOf(states[i]), 3f, layer: DebugTraceLayers.Doors);
        }
    }

    /// <summary>The most lines <see cref="Segments"/> writes.</summary>
    public const int MaxSegments = 2;

    /// <summary>How far inside an open Garage door's line is drawn (m).</summary>
    public const float GarageOpenInset = 1f;

    /// <summary>
    /// ⭐ CE-13291 D-10 (📄 docs/DESIGN_Building_Interiors.md §3m.6) — the lines of a standing door by kind and state, written into <paramref name="into"/>
    /// (at least <see cref="MaxSegments"/>); returns the count. The one shape both <see cref="Draw"/> and <see cref="DoorPickGizmo"/> use. Single: the leaf,
    /// along the wall or swung open. Double: two half leaves from the two jambs. Garage: the whole opening, moved <see cref="GarageOpenInset"/> to +n when
    /// open. Locked: the whole opening, every kind. ⛔ Hot path: no allocation.
    /// </summary>
    public static int Segments(Vector2[] fp, TerrainDoorKind kind, TerrainDoorState state, Span<(Vector2 From, Vector2 To)> into)
    {
        var (hinge, closedTip) = Leaf(fp);
        bool open = state == TerrainDoorState.Open;
        if (kind == TerrainDoorKind.Double && state != TerrainDoorState.Locked)
        {
            var mid = (hinge + closedTip) * 0.5f;
            var swung = OpenTip(hinge, mid) - hinge;   // half the width, toward +n
            into[0] = (hinge, open ? hinge + swung : mid);
            into[1] = (closedTip, open ? closedTip + swung : mid);
            return 2;
        }
        if (kind == TerrainDoorKind.Garage && open)
        {
            var inward = OpenTip(hinge, closedTip) - hinge;
            inward *= GarageOpenInset / inward.Length();
            into[0] = (hinge + inward, closedTip + inward);
            return 1;
        }
        into[0] = (hinge, open ? OpenTip(hinge, closedTip) : closedTip);
        return 1;
    }

    /// <summary>The hinge and the closed tip of a leaf footprint built as <c>{ p0−n, p1−n, p1+n, p0+n }</c> (<c>BuildDoorLeaves</c>).</summary>
    public static (Vector2 Hinge, Vector2 ClosedTip) Leaf(Vector2[] fp) => ((fp[0] + fp[3]) * 0.5f, (fp[1] + fp[2]) * 0.5f);

    /// <summary>The tip of the leaf swung 90° on its hinge (to the footprint's +n side).</summary>
    public static Vector2 OpenTip(Vector2 hinge, Vector2 closedTip)
    {
        var d = closedTip - hinge;
        return hinge + new Vector2(-d.Y, d.X);
    }
}

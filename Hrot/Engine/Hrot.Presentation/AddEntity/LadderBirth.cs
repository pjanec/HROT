using System.Numerics;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D.Gizmos;
using Hrot.Map.Common;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-3723</c> ui half (docs/designs/motion-models/DESIGN_Link_Traversal.md §5d; NOTE_Backend_To_Ui_Placed_Ladders ①) — where a PLACED LADDER (TKB 8827) lands: on the WALL LINE nearest the click, heading toward the wall.
/// ⛔ Left where it was clicked, a ladder 0.5 m off the wall or 180° round finds no top and gives no link — and nothing says why. So the point commit (<c>ScenarioSpawnAdapter.ArmPlacement</c>, the one every host passes) calls
/// <see cref="BornAt"/>: the position moves to the closest point of the nearest house wall within <see cref="ReachM"/> (<see cref="TerrainSnap"/>'s walls — template footprints and building prisms, the one wall index of the editor),
/// the heading to the climber's: toward the wall from the side the click was on (a click on the line itself: from outside — the footprints are counter-clockwise, so the interior is on the left of a wall's direction).
/// A click near no wall leaves the ladder where it is (its drawing then shows the missing top, in red). Pure but for the command.
/// </summary>
public static class LadderBirth
{
    /// <summary>How far (m) from a wall a click still snaps to it.</summary>
    public const float ReachM = 3f;

    /// <summary>The snapped place and the climber's heading (rad, counter-clockwise from +X) for a click at <paramref name="click"/>; false when no wall lies within <see cref="ReachM"/>.</summary>
    public static bool Snap(TerrainSnap snap, Vector2 click, out Vector2 onWall, out float yaw) => Snap(snap, click, false, out onWall, out yaw);

    /// <summary>⭐ CE-6596 — as <see cref="Snap(TerrainSnap, Vector2, out Vector2, out float)"/>; <paramref name="fromOutside"/> = the click was aimed at the wall from ABOVE (its 3-D pick hit a roof
    /// or an upper floor — <see cref="FromAbove"/>), so the ladder stands outside whatever side of the line the hit fell on.</summary>
    public static bool Snap(TerrainSnap snap, Vector2 click, bool fromOutside, out Vector2 onWall, out float yaw)
    {
        onWall = click; yaw = 0f;
        var hit = snap.Snap(click, ReachM);
        if (hit.Kind != SnapKind.Wall) return false;
        onWall = hit.Point;
        var toWall = hit.Point - click;
        if (fromOutside || toWall.LengthSquared() < 0.05f * 0.05f)   // on the line (or aimed from above): from outside, toward the interior (counter-clockwise footprint ⇒ left of A→B)
        {
            var d = hit.B - hit.A;
            toWall = new Vector2(-d.Y, d.X);
        }
        yaw = MathF.Atan2(toWall.Y, toWall.X);
        return true;
    }

    /// <summary>⭐ <c>CE-6565</c> — the SAME rule as the click's, asked by the placement ghost every cursor move: where a ladder placed at <paramref name="cursor"/> would stand and face, or null
    /// when no wall lies within <see cref="ReachM"/>. The index re-prepares only when the terrain changed (0 B steady).</summary>
    public static (Vector2 At, float Yaw)? Ghost(TerrainSnap snap, TerrainWorld? baseWorld, Vector2 cursor)
    {
        if (baseWorld is null) return null;
        snap.Prepare(baseWorld, (IReadOnlyList<RoadCorridor>?)null);
        return Snap(snap, cursor, out var at, out float yaw) ? (at, yaw) : null;
    }

    /// <summary>⭐ CE-6596 — the ghost from a 3-D cursor: the same rule as the click's, a cursor above the ground (a roof) included (<see cref="FromAbove"/>).</summary>
    public static (Vector2 At, float Yaw)? Ghost(TerrainSnap snap, TerrainWorld? baseWorld, Vector3 cursor)
    {
        if (baseWorld is null) return null;
        snap.Prepare(baseWorld, (IReadOnlyList<RoadCorridor>?)null);
        var xy = new Vector2(cursor.X, cursor.Y);
        return Snap(snap, xy, FromAbove(baseWorld, cursor), out var at, out float yaw) ? (at, yaw) : null;
    }

    /// <summary>⭐ CE-6596 — was the 3-D pick ABOVE the ground there (more than 1.5 m over the ground, <c>TerrainWorld.GroundHeightAt</c>: a roof, an upper floor) — the GHOST's test (its cursor is the 3-D hit); the click's own is its level (<see cref="BornAt"/>)? A 2-D click (z 0) never is.
    /// 📐 Measured walking T9: a click on a house's east wall from above hit its roof, inside the footprint ⇒ the ladder stood INSIDE the house, facing out.</summary>
    public static bool FromAbove(TerrainWorld world, Vector3 pick)
        => pick.Z != 0f && pick.Z - world.GroundHeightAt(pick.X, pick.Y) > 1.5f;

    /// <summary>Snaps the ladder <paramref name="cmd"/> places (a Ladder type; any other is untouched) to the wall nearest its click in <paramref name="baseWorld"/>.</summary>
    public static void BornAt(TerrainSnap snap, TerrainWorld? baseWorld, ref SpawnEntityCommand cmd)
    {
        if (cmd.TkbType != (Fdp.Core.TkbTypeId)TkbEntityTypes.Obstacle_Ladder || cmd.InitialTransform is not { } t || baseWorld is null) return;
        snap.Prepare(baseWorld, (IReadOnlyList<RoadCorridor>?)null);
        // aimed from above: the click asks for an upper level (a 3-D click on a roof / an upper floor rides as OnLevel n > 0 — its z is 0, PlacementSession.Resolve)
        bool fromAbove = cmd.SpawnHeight is { Mode: Fdp.Toolkit.NetworkSpawning.SpawnHeightMode.OnLevel, Level: > 0 } || FromAbove(baseWorld, t.Position);
        if (!Snap(snap, new Vector2(t.Position.X, t.Position.Y), fromAbove, out var onWall, out float yaw)) return;
        t.Position = new Vector3(onWall.X, onWall.Y, t.Position.Z);
        t.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
        cmd.InitialTransform = t;
        // ⭐ CE-6596 (found walking tutorial T9) — a ladder snapped to a wall STANDS ON THE GROUND at its foot: the 3-D click that found the wall often hit the ROOF
        //   (its level ⇒ the ladder was born on the roof, z 8, with nothing to climb). Level 0 = the ground, inside a footprint too (SpawnHeight)
        cmd.SpawnHeight = Fdp.Toolkit.NetworkSpawning.SpawnHeight.OnGround;
    }

    /// <summary>⭐ CE-6596 — the walls a ladder snaps to: the LIVE terrain (<paramref name="live"/>'s <see cref="TerrainWorld"/> — the base merged with the scenario's own houses), else
    /// <paramref name="baseWorld"/>. 📐 Measured walking T9: against the base alone a ladder found no wall on a house placed in the editor (the tutorial's, and <c>lt-placed-ladder</c>'s, case).</summary>
    public static TerrainWorld? WallsOf(Fdp.Core.EntityRepository? live, TerrainWorld? baseWorld)
        => live is not null && live.HasSingletonManaged<TerrainWorld>() && live.GetSingletonManaged<TerrainWorld>() is { } merged ? merged : baseWorld;
}

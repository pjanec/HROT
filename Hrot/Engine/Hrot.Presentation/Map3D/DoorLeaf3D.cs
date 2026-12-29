using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-1068 (docs/DESIGN_Map_3D_Mode.md §6k) — a door as it really is in the 3-D map: its LEAF, a wooden slab the size of the
/// doorway (the terrain's <see cref="TerrainWorld.DoorLeaves"/>: hinge → closed tip, sill → head, 5 cm thick), turned about its
/// HINGE by the door's live state — closed and locked in the wall, open swung 90° to the side <c>DoorLeafGizmo</c> opens it to,
/// destroyed gone. The door ENTITY (<see cref="TerrainObjectKey"/> + <see cref="DoorState"/>, DESIGN_Building_Interiors.md §3j) is
/// what the map draws, picks and selects; its key finds the leaf.
/// </summary>
public static class DoorLeaf3D
{
    /// <summary>How far an open door stands from its wall (radians).</summary>
    public const float OpenAngle = MathF.PI / 2f;

    /// <summary>How long a door takes to swing fully open or shut (s, sim time).</summary>
    public const float SwingSeconds = 0.8f;

    /// <summary>⭐ CE-1069 — the leaf's wood.</summary>
    public static readonly Raylib_cs.Color Wood = new(124, 86, 52, 255);

    /// <summary>
    /// ⭐ CE-1069 (🔒 user, 2026-10-14: "Maybe we can indicate locked unlocked by color in 3d?") — the leaf's colour by state: wood,
    /// and a LOCKED door's wood tinted half-way to the 2-D door layer's locked purple (<c>DoorLeafGizmo.ColorOf</c>) — one colour
    /// language on both maps. Closed and open are plain wood (the swing shows which).
    /// </summary>
    public static Raylib_cs.Color ColourOf(TerrainDoorState state)
    {
        if (state != TerrainDoorState.Locked) return Wood;
        var tint = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.ColorOf(TerrainDoorState.Locked);
        return new Raylib_cs.Color((byte)((Wood.R + tint.R) / 2), (byte)((Wood.G + tint.G) / 2), (byte)((Wood.B + tint.B) / 2), (byte)255);
    }

    /// <summary>The swing angle a state asks for; null for a destroyed door (nothing is drawn).</summary>
    public static float? TargetAngle(TerrainDoorState state) => state switch
    {
        TerrainDoorState.Open => OpenAngle,
        TerrainDoorState.Destroyed => null,
        _ => 0f,
    };

    /// <summary>
    /// The leaf of door entity <paramref name="e"/> and its live state: false when <paramref name="e"/> is not a door, or this host
    /// has no terrain that defines it (then there is nothing to draw — never an unknown box).
    /// </summary>
    public static bool TryLeaf(EntityRepository world, Entity e, out TerrainPrism leaf, out TerrainDoorState state, out TerrainDoorKind kind)
    {
        leaf = null!; state = TerrainDoorState.Closed; kind = TerrainDoorKind.Single;
        if (!IsDoor(world, e) || !world.HasSingletonManaged<TerrainWorld>()) return false;
        var terrain = world.GetSingletonManaged<TerrainWorld>();
        if (terrain == null) return false;
        int i = terrain.DoorIndexOf(world.GetComponent<TerrainObjectKey>(e).Key);
        if (i < 0 || i >= terrain.DoorLeaves.Count) return false;
        leaf = terrain.DoorLeaves[i];
        kind = terrain.DoorKindOf(i);
        state = world.GetComponentRO<DoorState>(e).State;
        return leaf.Footprint.Length >= 4;
    }

    /// <summary>True for a door entity: a terrain object with a door state (its body is the leaf, never a shape kit).</summary>
    public static bool IsDoor(EntityRepository world, Entity e)
        => world.IsComponentTypeRegistered<DoorState>() && world.HasComponent<DoorState>(e)
        && world.HasManagedComponent<TerrainObjectKey>(e);

    /// <summary>The height (m) of the rolled-up strip an open Garage door leaves under its head.</summary>
    public const float RolledHeight = 0.15f;

    /// <summary>⭐ CE-13291 — how many boxes a door of <paramref name="kind"/> draws (a Double door has two half leaves).</summary>
    public static int PartCount(TerrainDoorKind kind) => kind == TerrainDoorKind.Double ? 2 : 1;

    /// <summary>
    /// Part <paramref name="part"/> of the leaf's oriented box at swing <paramref name="angle"/> (radians, 0 = shut in the wall, <see cref="OpenAngle"/> = open): centre, rotation (about Z)
    /// and half-extents (along the leaf, across it, up). ⭐ CE-13291 (docs/DESIGN_Building_Interiors.md §3m): a Single leaf turns about the hinge's vertical axis toward the footprint's +n side;
    /// a Double door is two half leaves, each hinged at its own jamb and swinging to the same side; a Garage door is one panel that rolls UP into its head (0 = fills the doorway,
    /// open = a <see cref="RolledHeight"/> strip under the head). Allocates nothing.
    /// </summary>
    public static (Vector3 Centre, Quaternion Rotation, Vector3 Half) Box(TerrainPrism leaf, float angle, TerrainDoorKind kind, int part = 0)
    {
        var fp = leaf.Footprint;
        var hinge = (fp[0] + fp[3]) * 0.5f;
        var along = (fp[1] + fp[2]) * 0.5f - hinge;
        float width = along.Length();
        float thickness = (fp[3] - fp[0]).Length();
        float baseZ = leaf.BaseZ, topZ = leaf.TopZ;
        float wallYaw = MathF.Atan2(along.Y, along.X);
        float yaw = wallYaw + angle;
        if (kind == TerrainDoorKind.Double)
        {
            width *= 0.5f;
            if (part == 1) { hinge += along; yaw = wallYaw + MathF.PI - angle; }   // the far jamb's leaf points back and swings to the same side
        }
        else if (kind == TerrainDoorKind.Garage)
        {
            float t = Math.Clamp(angle / OpenAngle, 0f, 1f);
            float stub = MathF.Min(RolledHeight, topZ - baseZ);
            baseZ += (topZ - stub - baseZ) * t;
            yaw = wallYaw;
        }
        var dir = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
        var centre = hinge + dir * (width * 0.5f);
        return (new Vector3(centre, (baseZ + topZ) * 0.5f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw),
                new Vector3(width * 0.5f, thickness * 0.5f, (topZ - baseZ) * 0.5f));
    }

    /// <summary>⭐ CE-13291 — ONE box round every part of the leaf, in the wall's own frame (what a click picks: a Double door's two leaves are one door). Allocates nothing.</summary>
    public static (Vector3 Centre, Quaternion Rotation, Vector3 Half) Enclosing(TerrainPrism leaf, float angle, TerrainDoorKind kind)
    {
        if (PartCount(kind) == 1) return Box(leaf, angle, kind);
        var fp = leaf.Footprint;
        var along = (fp[1] + fp[2]) * 0.5f - (fp[0] + fp[3]) * 0.5f;
        var wall = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(along.Y, along.X));
        var inverse = Quaternion.Conjugate(wall);
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (int p = 0; p < PartCount(kind); p++)
        {
            var (centre, rotation, half) = Box(leaf, angle, kind, p);
            for (int c = 0; c < 8; c++)
            {
                var corner = new Vector3((c & 1) != 0 ? half.X : -half.X, (c & 2) != 0 ? half.Y : -half.Y, (c & 4) != 0 ? half.Z : -half.Z);
                var v = Vector3.Transform(centre + Vector3.Transform(corner, rotation), inverse);
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }
        }
        return (Vector3.Transform((min + max) * 0.5f, wall), wall, (max - min) * 0.5f);
    }
}

/// <summary>
/// ⭐ CE-1068 — the picture's own timing of a door's swing, on SIMULATION time (a pause freezes it, every host shows the same): the
/// leaf turns toward its state's angle at a constant speed (<see cref="DoorLeaf3D.SwingSeconds"/> for a full quarter turn). The state
/// is the door's replicated <see cref="DoorState"/>; nothing here is sent — like <c>PostureBlend</c>, a door first seen (a load, a
/// late host, a replay jump) simply stands in its state, and a clock that goes back snaps. ⭐ CE-6641 — a state set while the clock stands still (the
/// author's Open in a paused Edit session) stands in it at once; a pause in the MIDDLE of a swing still holds the leaf where it was.
/// </summary>
public sealed class DoorSwing
{
    private struct State { public float Angle; public double At; public float Target; }

    private readonly Dictionary<(Entity Owner, int Door), State> _states = new();
    private readonly List<(Entity Owner, int Door)> _gone = new();

    /// <summary>The angle <paramref name="e"/>'s leaf is drawn at this frame, moving toward <paramref name="target"/>. <paramref name="door"/> distinguishes the leaves of
    /// one owner (⭐ CE-6571 — a vehicle's own doors; a door entity is its own leaf, 0).</summary>
    public float Angle(Entity e, float target, double simTime, int door = 0)
    {
        if (!_states.TryGetValue((e, door), out var st) || simTime < st.At || simTime - st.At > 5.0
            || (target != st.Target && simTime == st.At))   // ⭐ CE-6641 — a state set while the clock STANDS (the author's edit, paused): no time moved it, it just is
            st = new State { Angle = target, At = simTime, Target = target };   // first seen, a clock jump or a long gap: no swing
        else
        {
            float step = (float)(simTime - st.At) * DoorLeaf3D.OpenAngle / DoorLeaf3D.SwingSeconds;
            float d = target - st.Angle;
            st.Angle = MathF.Abs(d) <= step ? target : st.Angle + MathF.Sign(d) * step;
            st.At = simTime;
            st.Target = target;
        }
        _states[(e, door)] = st;
        return st.Angle;
    }

    /// <summary>The angle last drawn for <paramref name="e"/>, or <paramref name="fallback"/> when it has not been drawn.</summary>
    public float Current(Entity e, float fallback) => _states.TryGetValue((e, 0), out var st) ? st.Angle : fallback;

    /// <summary>Forgets everyone not drawn this frame.</summary>
    public void EndFrame(HashSet<Entity> drawn)
    {
        _gone.Clear();
        foreach (var k in _states.Keys) if (!drawn.Contains(k.Owner)) _gone.Add(k);
        foreach (var k in _gone) _states.Remove(k);
    }
}

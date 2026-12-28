using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>What an opening in a wall panel is. 📄 docs/DESIGN_Building_Interiors.md §3a.</summary>
    public enum TerrainOpeningKind : byte { Door = 0, Window = 1, Gap = 2 }

    /// <summary>⭐ <c>CE-13291</c> (Living City S1, D-5; 📄 docs/DESIGN_Building_Interiors.md §3m) — what kind of DOOR an opening is: a one-leaf door
    /// (the default), a two-leaf door, or a garage door a vehicle passes (CE-13292). The template key is <c>doorKind</c>.</summary>
    public enum TerrainDoorKind : byte { Single = 0, Double = 1, Garage = 2 }

    /// <summary>
    /// A door's state — the terrain's INITIAL value (template → instance override → scenario, §3a/§3b). The replicated
    /// runtime state (<c>DoorState</c>, Stage 5) uses the same values.
    /// </summary>
    /// <remarks>⭐ <c>CE-3290</c> (R-3033; 🔒 user, <c>2026-10-21</c>: <i>"building doors are usually closed so 'closed' that is better default"</i>) —
    /// <see cref="Closed"/> is 0, so a door whose state was never set (a zeroed table, an unapplied component) reads CLOSED. ⛔ It was
    /// <c>Open = 0</c>. Files name the state (<c>"closed"</c>), so they are unaffected; ⚠ a replay recorded before this build reads its
    /// doors' Open and Closed swapped.</remarks>
    public enum TerrainDoorState : byte { Closed = 0, Open = 1, Locked = 2, Destroyed = 3 }

    /// <summary>An opening on a wall panel, in WORLD units: <see cref="At"/> metres along the panel from <c>A</c>, sill and
    /// head as absolute Z.</summary>
    public sealed class TerrainOpening
    {
        public TerrainOpeningKind Kind { get; init; }
        public float At { get; init; }
        public float Width { get; init; }
        public float SillZ { get; init; }
        public float HeadZ { get; init; }
        /// <summary>The door's terrain-object key (§3b K2, <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>); null = a plain opening.</summary>
        public string? DoorKey { get; init; }
        /// <summary>⭐ <c>CE-5032</c> GW-1 (📄 docs/DESIGN_Glass_Windows.md D-1) — a WINDOW with glass: the world puts a thin pane across it (<see cref="TerrainWorld.PaneLeaves"/>),
        /// seen by the sight / fire / sound queries only. True by default for a window (a template says <c>"glazed": false</c> for a broken-out one); never a door or a gap.</summary>
        public bool Glazed { get; init; }
        /// <summary>⭐ <c>CE-13291</c> — a DOOR's kind (<c>doorKind</c>, D-5); <see cref="TerrainDoorKind.Single"/> for every other opening.</summary>
        public TerrainDoorKind DoorKind { get; init; }
    }

    /// <summary>
    /// ⭐ THE ONE NEW PRIMITIVE (§2 B2): a wall segment <see cref="A"/>→<see cref="B"/> with thickness, a Z span and
    /// openings, made of a <see cref="Material"/>. ⭐ At parse it is also EXPANDED into thin <see cref="TerrainPrism"/>s
    /// (the solid pieces between and around its openings), so every existing consumer — <c>SurfaceZ</c>,
    /// <c>SegmentBlocked</c>, the navmesh, cover — sees doorways and windows as gaps with no change of its own.
    /// </summary>
    public sealed class TerrainWallPanel
    {
        public Vector2 A { get; init; }
        public Vector2 B { get; init; }
        public float Thickness { get; init; }
        public float BaseZ { get; init; }
        public float TopZ { get; init; }
        public TerrainMaterial Material { get; init; } = null!;
        public IReadOnlyList<TerrainOpening> Openings { get; init; } = Array.Empty<TerrainOpening>();
        /// <summary>The building it belongs to (index into <see cref="TerrainWorld.Buildings"/>), −1 for a free wall/fence.</summary>
        public int Building { get; init; } = -1;
        /// <summary>The storey within that building (0 = ground storey), −1 for a free wall/fence.</summary>
        public int Storey { get; init; } = -1;
        public string? Label { get; init; }
        public float Length => Vector2.Distance(A, B);
        /// <summary>⭐ CE-11133 — a moving building's wall that IS the vehicle's hull (the template's <c>"merged": true</c>): the vehicle's model draws it, a client must not.
        /// Set once by the expander; the simulation treats it as any wall.</summary>
        public bool Merged { get; internal set; }
    }

    /// <summary>⭐ <c>CE-5030</c> — a base building a merge removed (<see cref="TerrainWorld.Removed"/>): its label, footprint, floor height and how many doors went with it.</summary>
    public sealed record TerrainRemovedBuilding(string Label, Vector2[] Footprint, float FloorZ, int Doors);

    /// <summary>A door the terrain defines (its static definition); one door ENTITY per key arrives with Stage 5.</summary>
    public sealed class TerrainDoorDef
    {
        /// <summary>§3b K2 — <c>"&lt;terrain&gt;/&lt;building&gt;/&lt;doorId&gt;"</c>, a string, never a network id.</summary>
        public string Key { get; init; } = "";
        public int Panel { get; init; }
        public int Opening { get; init; }
        public TerrainDoorState Initial { get; init; }
        public Vector2 Center { get; init; }
        public float SillZ { get; init; }
        /// <summary>⭐ <c>CE-3757</c> — this door IS the carrying vehicle's opening of this id (<c>"opening": id</c> on a template door): its state is read from
        /// <c>VehicleOpenings</c>, never from a door entity. −1 = none (an ordinary door).</summary>
        public int VehicleOpening { get; init; } = -1;
        /// <summary>⭐ <c>CE-13291</c> — the door's kind (<c>doorKind</c>, D-5): a vehicle passes only a <see cref="TerrainDoorKind.Garage"/> (CE-13292).</summary>
        public TerrainDoorKind Kind { get; init; }
    }

    /// <summary>
    /// ⭐ A placed building at runtime (§3a): the template's name, where it stands and its storey floors — kept so room /
    /// portal queries (sound v2, room entry) can work per building; its walls/floors/stairs live in the world's flat
    /// lists like every other primitive.
    /// </summary>
    public sealed class TerrainBuilding
    {
        public string Label { get; init; } = "";
        /// <summary>⭐ O-4 — the DISPLAY name (the map's text): the feature's <c>"name"</c> property; absent ⇒ the <see cref="Label"/> (so every existing terrain draws as before); <c>""</c> ⇒ no text.
        /// ⛔ <see cref="Label"/> is an identity (an overlay building's stable key <c>&lt;guid&gt;/&lt;i&gt;</c>), never display text.</summary>
        public string? Name { get => _name ?? Label; init => _name = value; }
        private readonly string? _name;
        /// <summary>The template's name, or null for an inline building.</summary>
        public string? Template { get; init; }
        public Vector2 Position { get; init; }
        public float RotationDegrees { get; init; }
        public float BaseZ { get; init; }
        /// <summary>Floor Z of each storey (index 0 = the ground storey), plus the roof Z as the last entry.</summary>
        public IReadOnlyList<float> StoreyZ { get; init; } = Array.Empty<float>();
        /// <summary>World footprint (counter-clockwise).</summary>
        public Vector2[] Footprint { get; init; } = Array.Empty<Vector2>();
        public bool Solid { get; init; }
        /// <summary>⭐ <c>CE-4694</c> — a STRUCTURE (O-2, CE-4416): parts grouped by <c>"structure": "&lt;key&gt;"</c> into one collapsible building with no panels — an authored
        /// BRIDGE (its deck and ramps). Its walkables are a bridge deck (<see cref="TerrainWorld.IsDeck"/>).</summary>
        public bool Structure { get; init; }
        /// <summary>⭐ <c>CE-4597</c> (P-3; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4 G-5) — the house stands on a PAD (its feature carries <c>"pad"</c>): where an
        /// overlay merges onto its base, the base's ground under it is cut to its <see cref="BaseZ"/> (<see cref="TerrainWorldMerge"/>). A bridge, an imported house
        /// (its pad is already in the store, P-1) and a solid block carry none.</summary>
        public bool Pad { get; init; }
        /// <summary>⭐ <c>CE-3593</c> — a BURIED building (an explicit base under the ground, no pad): its storeys that reach under the ground are <see cref="BuriedVolume"/>s of the world.</summary>
        public bool Buried { get; init; }
        /// <summary>⭐ <c>CE-3721</c> (DESIGN_Link_Traversal LT-12 A) — the building's own LADDERS (its template's <c>ladders</c> rows), in world coordinates: each becomes one off-mesh
        /// ladder link (<see cref="Fdp.Toolkit.Navigation.LadderLinks"/>). On the record, so every merge carries it with the building.</summary>
        public IReadOnlyList<TerrainLadder> Ladders { get; init; } = Array.Empty<TerrainLadder>();
        public int Storeys => Math.Max(0, StoreyZ.Count - 1);
    }

    /// <summary>
    /// ⭐ <c>CE-3721</c> (DESIGN_Link_Traversal LT-12 A, §4a) — a ladder of a building: where a man stands at its FOOT (0.6 m out in front of the wall, on the floor it
    /// starts from) and where he steps off at its TOP (0.6 m in over the roof edge / the floor beyond); the heights are the floors' (the link builder asks the surface there).
    /// </summary>
    public sealed record TerrainLadder(Vector3 Bottom, Vector3 Top);

    /// <summary>
    /// ⭐ <c>CE-3723</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-12 B) — a PLACED ladder: a scenario entity (<see cref="ObstacleKind.Ladder"/>) leaning on a wall. <paramref name="At"/> = where it
    /// meets the wall line on the ground, <paramref name="Yaw"/> = the way the climber faces (rad, about +Z from +X), <paramref name="Reach"/> = how high it reaches over its foot (m),
    /// <paramref name="Entity"/> = the ladder entity. Its TOP is FOUND at bake time (<see cref="Fdp.Toolkit.Navigation.LadderLinks"/>): the highest surface within its reach 0.6 m beyond the wall —
    /// so the same ladder works against any wall, and against a wall too tall for it there is no link.
    /// </summary>
    /// <para>⭐ <c>CE-3615</c> (underground D3, §7.6a TR-1) — and a placed LIFT CAR (<paramref name="Lift"/>): <paramref name="At"/> = where the car was placed (its foot, its track's origin),
    /// <paramref name="Yaw"/> = the way its door faces; its links are <see cref="Fdp.Toolkit.Navigation.LiftLinks"/>' (between its stops), never a ladder's. ONE list of placed link
    /// sources: the bake's dirty regions, the residency and the derived world carry both.</para>
    public sealed record TerrainPlacedLadder(Vector3 At, float Yaw, float Reach, Fdp.Core.Entity Entity, bool Lift = false);
}

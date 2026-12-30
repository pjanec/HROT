using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3906</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §10; R-3135 supersedes §7c B-1 / B-4) — what a building's FIRE is: one spot per burning ROOM
    /// (its centre a metre over its floor, half its corner diagonal), burning the room's assumed CONTENTS (<see cref="ContentsSeconds"/>) + the shell's own time when its
    /// walls burn — ANY house burns. ONE rule, read by every igniter (the flame jet, napalm, the spread), so they cannot light a building differently.
    /// </summary>
    public static class BuildingFires
    {
        /// <summary>How long <paramref name="building"/> burns (s): its most burnable wall's time; 0 when no wall of it burns.</summary>
        public static float BurnSecondsOf(TerrainWorld world, int building)
        {
            float best = 0f;
            var panels = world.Panels;
            for (int i = 0; i < panels.Count; i++)
                if (panels[i].Building == building && panels[i].Material is { } m && m.BurnSeconds > best) best = m.BurnSeconds;
            return best;
        }

        /// <summary>The footprint's centre and the radius to its farthest corner (world metres).</summary>
        public static (Vector2 Centre, float Radius) Extent(TerrainBuilding b)
        {
            var f = b.Footprint;
            if (f.Length == 0) return (b.Position, 1f);
            var c = Vector2.Zero;
            for (int i = 0; i < f.Length; i++) c += f[i];
            c /= f.Length;
            float r = 0f;
            for (int i = 0; i < f.Length; i++) r = MathF.Max(r, Vector2.Distance(c, f[i]));
            return (c, r);
        }

        /// <summary>⭐ <c>CE-3906</c> (flame §10 W-11; R-3135) — how long a room's ASSUMED CONTENTS burn (s): a dwelling room's fully developed fire, whatever its walls.</summary>
        public const float ContentsSeconds = 900f;

        /// <summary>⭐ <c>CE-3906</c> (W-11) — how long a room of <paramref name="building"/> burns: its contents, + its shell's own time when its walls burn (timber +600).</summary>
        public static float RoomSeconds(TerrainWorld world, int building) => ContentsSeconds + BurnSecondsOf(world, building);

        /// <summary>
        /// ⭐⭐ <c>CE-3906</c> (§10 W-11, W-15; R-3135 supersedes §7c B-1) — the fire of the ROOM of <paramref name="building"/> nearest <paramref name="at"/> (its level by
        /// the height; no point = the ground floor's room nearest the footprint's centre); false when the building has no indoor room (a solid prism, a wall).
        /// </summary>
        public static bool TryOf(TerrainWorld world, int building, double now, float intensity, out BuildingFireEvent fire, Vector3? at = null)
        {
            fire = default;
            if ((uint)building >= (uint)world.Buildings.Count) return false;
            var layout = BuildingLayoutCache.Of(world, building);
            var b = world.Buildings[building];
            var p = at ?? new Vector3(Extent(b).Centre, b.BaseZ + 1f);
            int room = RoomOf(layout, p);
            return room >= 0 && TryOfRoom(world, building, layout, room, now, intensity, out fire);
        }

        /// <summary>⭐ <c>CE-3906</c> — the room of <paramref name="layout"/> at <paramref name="p"/>: the indoor room on its level (by the height, a man's middle a metre up), else the
        /// nearest indoor room of that level within 3 m, else the nearest on the ground floor; −1 for none.</summary>
        public static int RoomOf(BuildingLayout layout, Vector3 p)
        {
            if (layout.Solid || layout.Rooms.Count == 0) return -1;
            int level = Math.Max(0, layout.LevelAt(p.Z - 1f));
            int r = layout.RoomNear(new Vector2(p.X, p.Y), level, 3f);
            if (r >= 0 && layout.Rooms[r].Indoors) return r;
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < layout.Rooms.Count; i++)
            {
                var room = layout.Rooms[i];
                if (!room.Indoors || room.Level != level) continue;
                float d = Vector2.DistanceSquared(room.Centre, new Vector2(p.X, p.Y));
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>⭐ <c>CE-3906</c> (W-11) — room <paramref name="room"/>'s fire: its centre a metre over its floor, a radius of half its corner diagonal, the contents' (+ shell's) time.</summary>
        public static bool TryOfRoom(TerrainWorld world, int building, BuildingLayout layout, int room, double now, float intensity, out BuildingFireEvent fire)
        {
            fire = default;
            if ((uint)room >= (uint)layout.Rooms.Count || !layout.Rooms[room].Indoors) return false;
            var r = layout.Rooms[room];
            fire = new BuildingFireEvent
            {
                Building = building, X = r.Centre.X, Y = r.Centre.Y, Z = r.FloorZ + 1f, Radius = MathF.Max(1f, 0.5f * Vector2.Distance(r.C0, r.C2)),
                Since = (SimInstant)now, Seconds = RoomSeconds(world, building), Intensity = intensity > 0f ? MathF.Min(intensity, 1f) : 1f,
            };
            return true;
        }

        /// <summary>⭐ <c>CE-13311</c> — a room's assumed height (m) where the building has no floor above it (the volume a burst's reach is measured to).</summary>
        public const float RoomHeightM = 3f;

        /// <summary>
        /// ⭐⭐ <c>CE-13311</c> (Urban Incident §20.4, IR-6) — a burst at <paramref name="at"/> sets alight every BURNABLE room whose volume (its corner quad, floor to
        /// ceiling) lies within <paramref name="reach"/> m of it, each through <see cref="TryOfRoom"/> and the one <see cref="BuildingFireEvent"/>; walls do not shield
        /// (a warhead's reach is a starter value). Returns the rooms asked alight (a room already holding a fire is dropped by the record's writer). 0 B per call.
        /// </summary>
        public static int IgniteWithin(TerrainWorld world, Vector3 at, float reach, double now, FdpEventBus bus)
        {
            if (reach <= 0f) return 0;
            int lit = 0;
            var burnable = Burnable(world);
            var p = new Vector2(at.X, at.Y);
            for (int k = 0; k < burnable.Count; k++)
            {
                int building = burnable[k];
                var (c, r) = Extent(world.Buildings[building]);
                if (Vector2.Distance(c, p) - r > reach) continue;
                var layout = BuildingLayoutCache.Of(world, building);
                for (int i = 0; i < layout.Rooms.Count; i++)
                {
                    var room = layout.Rooms[i];
                    if (!room.Indoors || DistanceToRoom(layout, in room, at) > reach) continue;
                    if (TryOfRoom(world, building, layout, i, now, 1f, out var fire)) { bus.Publish(fire); lit++; }
                }
            }
            return lit;
        }

        /// <summary>The distance from <paramref name="at"/> to a room's volume: in plan to its corner quad (0 inside), in height to floor … ceiling.</summary>
        public static float DistanceToRoom(BuildingLayout layout, in BuildingRoom room, Vector3 at)
        {
            var p = new Vector2(at.X, at.Y);
            float plan;
            Span<Vector2> quad = stackalloc Vector2[4] { room.C0, room.C1, room.C2, room.C3 };
            bool inside = false;
            plan = float.MaxValue;
            for (int i = 0, j = 3; i < 4; j = i++)
            {
                var a = quad[j];
                var b = quad[i];
                if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                var ab = b - a;
                float len2 = ab.LengthSquared();
                float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
                plan = MathF.Min(plan, Vector2.Distance(p, a + ab * t));
            }
            if (inside) plan = 0f;
            float ceiling = room.FloorZ + RoomHeightM;
            if (room.Level + 1 < layout.Levels.Count) ceiling = layout.Levels[room.Level + 1];
            float rise = at.Z < room.FloorZ ? room.FloorZ - at.Z : at.Z > ceiling ? at.Z - ceiling : 0f;
            return MathF.Sqrt(plan * plan + rise * rise);
        }

        /// <summary>The buildings of <paramref name="world"/> any of whose walls burns (built once per world — a few in any terrain).</summary>
        public static IReadOnlyList<int> Burnable(TerrainWorld world)
        {
            if (ReferenceEquals(world, t_world) && t_burnable != null) return t_burnable;
            // ⭐ CE-3906 (R-3135) — ANY house burns (its rooms' contents): every building with an indoor room, whatever its walls
            var list = new List<int>();
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                var layout = BuildingLayoutCache.Of(world, i);
                if (layout.Solid) continue;
                for (int r = 0; r < layout.Rooms.Count; r++) if (layout.Rooms[r].Indoors) { list.Add(i); break; }
            }
            t_burnable = list;
            t_world = world;
            return t_burnable;
        }

        /// <summary>The burnable PANELS of <paramref name="world"/> (indices), built once per world.</summary>
        public static IReadOnlyList<int> BurnablePanels(TerrainWorld world)
        {
            if (ReferenceEquals(world, t_panelWorld) && t_panels != null) return t_panels;
            var list = new List<int>();
            var panels = world.Panels;
            for (int i = 0; i < panels.Count; i++)
                if (panels[i].Building >= 0 && panels[i].Material is { BurnSeconds: > 0f }) list.Add(i);
            t_panels = list;
            t_panelWorld = world;
            return t_panels;
        }

        /// <summary>
        /// ⭐ <c>CE-3490</c> (DESIGN_Breath_Attack BA-4, BA-5) — the BURNABLE building at <paramref name="p"/>: the one whose footprint contains it, else the
        /// nearest whose footprint circle (<see cref="Extent"/>) comes within <paramref name="within"/> m of it; −1 when none (or it does not burn). 0 B per call.
        /// </summary>
        public static int BurnableAt(TerrainWorld world, Vector2 p, float within)
        {
            var burnable = Burnable(world);
            int best = -1;
            float bestGap = within;
            for (int k = 0; k < burnable.Count; k++)
            {
                var b = world.Buildings[burnable[k]];
                if (b.Footprint.Length >= 3 && PolygonMath.Contains(b.Footprint, p)) return burnable[k];
                var (c, r) = Extent(b);
                float gap = Vector2.Distance(c, p) - r;
                if (gap <= bestGap) { bestGap = gap; best = burnable[k]; }
            }
            return best;
        }

        /// <summary>
        /// ⭐ <c>CE-3490</c> (BA-4) — the point of <paramref name="building"/>'s burnable walls nearest <paramref name="from"/> (flat), the wall's OUTWARD normal there
        /// (away from the footprint's centre) and the wall's middle height; false when it has no burnable wall. 0 B per call.
        /// </summary>
        public static bool NearestBurnableWall(TerrainWorld world, int building, Vector2 from, out Vector2 point, out Vector2 outward, out float midZ)
        {
            point = outward = default;
            midZ = 0f;
            if ((uint)building >= (uint)world.Buildings.Count) return false;
            var panels = BurnablePanels(world);
            float best = float.MaxValue;
            for (int k = 0; k < panels.Count; k++)
            {
                var w = world.Panels[panels[k]];
                if (w.Building != building) continue;
                var ab = w.B - w.A;
                float len2 = ab.LengthSquared();
                float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(from - w.A, ab) / len2, 0f, 1f) : 0f;
                var q = w.A + ab * t;
                float d = Vector2.DistanceSquared(q, from);
                if (d >= best) continue;
                best = d;
                point = q;
                outward = WallGroups.OutwardNormal(world, panels[k], q);   // ⭐ CE-11054 — the one outward-normal rule (the side decided at the nearest point, as before)
                midZ = 0.5f * (w.BaseZ + w.TopZ);
            }
            return best < float.MaxValue;
        }

        // ⭐ per thread (BEHAVIOUR CODE RUNS IN PARALLEL: no shared static scratch) — a world's burnable set, built once
        [ThreadStatic] private static TerrainWorld? t_world, t_panelWorld;
        [ThreadStatic] private static List<int>? t_burnable, t_panels;
    }
}

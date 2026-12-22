using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13076</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9, DW-14 / DW-16; R-4422) — a FLYER's way INTO a building and
    /// room to room: the MOTION node (the drone's position owner — R-2037: only it reads the walls) plans through the building's room / portal graph
    /// (<see cref="BuildingLayout"/>, the survey's own) with THE room search (<see cref="PortalGraph"/>, shared with hearing), passing only an OPEN way —
    /// an open (or destroyed) door, a gap, a window with no pane or a broken one, a stair, a breach. ⛔ A closed door, an intact pane, a wall: never a
    /// way (flown into, the drone meets it — <c>DroneImpactSystem</c>).
    /// <para>The route: for each opening a point <see cref="StandOffM"/> before it, its middle, a point <see cref="StandOffM"/> beyond it (square to
    /// its wall, so a 0.9 m door is threaded, not clipped); a stair is flown over its middle; then the asked point. Flown at <see cref="SpeedMps"/>.</para>
    /// <para>⛔ No allocation in the steady state: per-thread scratch; the caller's list is filled (R-2084).</para>
    /// </summary>
    public static class IndoorFlight
    {
        /// <summary>The indoor speed (m/s) — "at walking pace" (DW-16: ~2–3 m/s).</summary>
        public const float SpeedMps = 2.5f;
        /// <summary>How far before and beyond an opening the route lines up with it (m).</summary>
        public const float StandOffM = 0.8f;
        /// <summary>Outside, the first opening is approached from this far out, at its height (m) — a drone coming down from its cruise height
        /// meets the facade square, not over the roof's edge.</summary>
        public const float ApproachM = 4f;
        /// <summary>Coming from outside, the drone crosses over the building this high above its roof (m) before it comes down to the way in.</summary>
        public const float RoofClearM = 2f;
        /// <summary>Over a stair's middle the route flies this much above the ramp (m) — inside the stairwell.</summary>
        public const float StairClearM = 1.2f;
        /// <summary>A route point counts as reached within this distance (m).</summary>
        public const float ReachM = 0.3f;
        /// <summary>The height above a room's floor a drone looks into it from (m) — the brain's look point.</summary>
        public const float LookHeightM = 1.5f;

        [ThreadStatic] private static List<PortalNode>? t_nodes;
        [ThreadStatic] private static List<BuildingPortal>? t_portals;
        [ThreadStatic] private static List<BuildingPortal>? t_breaches;
        [ThreadStatic] private static List<int>? t_chain;

        /// <summary>Can a flyer pass <paramref name="p"/> now? An open or destroyed door, a gap, a stair, a breach, a window without a pane or with a
        /// broken one (the caller's view, <paramref name="doors"/>: live door and window states; null ⇒ the authored ones).</summary>
        public static bool Passable(TerrainWorld world, DoorStates? doors, in BuildingPortal p)
        {
            if (p.Door >= 0 && p.Door < world.Doors.Count)
                return (doors != null ? doors[p.Door] : world.Doors[p.Door].Initial) is TerrainDoorState.Open or TerrainDoorState.Destroyed;
            if (p.Kind == BuildingPortalKind.Window && p.Glazed)
                return doors?.Windows?.PaneBroken(p.Panel, p.Opening) ?? false;
            return true;
        }

        /// <summary>
        /// The route from <paramref name="from"/> to <paramref name="to"/> into <paramref name="into"/> (cleared; it ends at <paramref name="to"/>).
        /// False when no open way leads there (the list is then empty). Both in one room (or both outside): the straight line.
        /// </summary>
        public static bool Plan(TerrainWorld world, DoorStates? doors, Vector3 from, Vector3 to, List<Vector3> into)
        {
            into.Clear();
            int bf = BuildingLayoutCache.BuildingAt(world, new Vector2(from.X, from.Y), from.Z);
            int bt = BuildingLayoutCache.BuildingAt(world, new Vector2(to.X, to.Y), to.Z);
            var lf = PortalGraph.Locate(world, bf, from);
            var lt = PortalGraph.Locate(world, bt, to);
            if (lf == lt) { into.Add(to); return true; }

            var nodes = t_nodes ??= new List<PortalNode>();
            var portals = t_portals ??= new List<BuildingPortal>();
            nodes.Clear(); portals.Clear();
            Collect(world, doors, bf, nodes, portals);
            if (bt != bf) Collect(world, doors, bt, nodes, portals);
            var chain = t_chain ??= new List<int>();
            if (!PortalGraph.Search(nodes, lf, lt, from, to, 0f, 1f, chain, out _)) return false;

            var prev = from;
            int room = lf.Room;   // where the drone is, as the route goes (Outside = −1)
            bool afterStair = false; BuildingPortal stair = default;   // ⭐ CE-3779 — the stair just flown: the next leg goes ROUND it, never under it
            for (int k = 0; k < chain.Count; k++)
            {
                var p = portals[chain[k]];
                int enter = room == PortalGraph.Outside ? p.RoomA : p.RoomA == room ? p.RoomB : p.RoomA;
                int leave = room;
                room = enter;
                var c = p.Centre;
                if (p.Kind == BuildingPortalKind.Stair)
                {
                    prev = Stair(in p, up: enter == p.RoomB, prev, into);
                    afterStair = true; stair = p;
                    continue;
                }
                var n = Across(world, nodes[chain[k]].Building, in p, enter, leave);
                if (afterStair) { prev = AroundStair(in stair, prev, c - n * StandOffM, into); afterStair = false; }
                if (k == 0 && lf.Building == PortalGraph.Outside)
                {
                    // from outside: over the roof (never through the house to a door on its far side), then down, square to the facade
                    var app = c - n * ApproachM;
                    var lay = BuildingLayoutCache.Of(world, nodes[chain[k]].Building);
                    float safe = MathF.Max(from.Z, lay.Levels[lay.Levels.Count - 1] + RoofClearM);
                    into.Add(new Vector3(from.X, from.Y, safe));
                    into.Add(new Vector3(app.X, app.Y, safe));
                    into.Add(app);
                }
                into.Add(c - n * StandOffM);
                into.Add(c);
                prev = c + n * StandOffM;
                into.Add(prev);
            }
            if (afterStair) AroundStair(in stair, prev, to, into);
            into.Add(to);
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-3779</c> (behaviors' NOTE Indoor_Flight_Stair_And_Landing ①) — the leg LEAVING a stair, from <paramref name="prev"/> (a step off its end) to
        /// <paramref name="next"/>: when it would cross the stair's footprint (under the ramp — the solid under its high end), it goes round, beside the stair on
        /// the side of <paramref name="next"/>, level — the way <see cref="Stair"/> comes to it. 📐 Before, from the foot back toward the house's door it flew
        /// UNDER the ramp at 1.1 m and met the steps (front-drone-house-look: down at (107.8, 103.0, 1.17)). Returns the last point added (or prev).
        /// </summary>
        private static Vector3 AroundStair(in BuildingPortal st, Vector3 prev, Vector3 next, List<Vector3> into)
        {
            var foot = new Vector2(st.Foot.X, st.Foot.Y);
            var along = new Vector2(st.Head.X - st.Foot.X, st.Head.Y - st.Foot.Y);
            float len = along.Length();
            if (len < 1e-3f) return prev;
            along /= len;
            var side = new Vector2(-along.Y, along.X);
            float half = st.Width / 2f + StairSideM;
            Vector2 Local(Vector3 v) { var r = new Vector2(v.X, v.Y) - foot; return new Vector2(Vector2.Dot(r, along), Vector2.Dot(r, side)); }
            var a = Local(prev); var b = Local(next);
            // does the segment a→b pass through the footprint [−lead, len + lead] × [−half, half]? (sampled: a few metres at most)
            bool crosses = false;
            for (int k = 1; k < 16 && !crosses; k++)
            {
                var q = Vector2.Lerp(a, b, k / 16f);
                crosses = q.X > -StairLeadM && q.X < len + StairLeadM && MathF.Abs(q.Y) < half;
            }
            if (!crosses) return prev;
            float sgn = MathF.Abs(b.Y) > 1e-3f ? MathF.Sign(b.Y) : (MathF.Abs(a.Y) > 1e-3f ? MathF.Sign(a.Y) : 1f);
            Vector3 World(float lon, float z) { var w = foot + along * lon + side * (sgn * half); return new Vector3(w.X, w.Y, z); }
            var p1 = World(Math.Clamp(a.X, -StairLeadM, len + StairLeadM), prev.Z);
            var p2 = World(Math.Clamp(b.X, -StairLeadM, len + StairLeadM), prev.Z);
            into.Add(p1);
            into.Add(p2);
            return p2;
        }

        /// <summary>
        /// A STAIR flown along its length: it comes to the end it enters by — round the stair, never under it (the solid under a stair's high end, and the
        /// wall it may stand against, are both in the way) — then <see cref="StairClearM"/> over the ramp to the other end, and a step beyond it.
        /// </summary>
        private static Vector3 Stair(in BuildingPortal p, bool up, Vector3 prev, List<Vector3> into)
        {
            var from = up ? p.Foot : p.Head;
            var to = up ? p.Head : p.Foot;
            var along = new Vector2(to.X - from.X, to.Y - from.Y);
            if (along.LengthSquared() < 1e-6f) { var over = new Vector3(p.Centre.X, p.Centre.Y, p.Centre.Z + StairClearM); into.Add(over); return over; }
            along = Vector2.Normalize(along);
            var side = new Vector2(-along.Y, along.X);
            var start2 = new Vector2(from.X, from.Y) - along * StairLeadM;       // a step before the end it enters by
            var prev2 = new Vector2(prev.X, prev.Y);
            float half = p.Width / 2f;
            // the leg from where it is to that point would cross the stair's footprint ⇒ first beside the stair, on the drone's side, level with that point
            var rel = prev2 - new Vector2(from.X, from.Y);
            float lat = Vector2.Dot(rel, side), lon = Vector2.Dot(rel, along);
            if (lon > -StairLeadM && MathF.Abs(lat) < half + StairSideM)
            {
                float s = lat >= 0f ? 1f : -1f;
                var beside = start2 + side * (s * (half + StairSideM));
                into.Add(new Vector3(beside.X, beside.Y, MathF.Max(prev.Z, from.Z + StairClearM)));
            }
            into.Add(new Vector3(start2.X, start2.Y, from.Z + StairClearM));
            var end2 = new Vector2(to.X, to.Y) + along * StairLeadM;
            into.Add(new Vector3(to.X, to.Y, to.Z + StairClearM));
            var off = new Vector3(end2.X, end2.Y, to.Z + StairClearM);
            into.Add(off);
            return off;
        }

        /// <summary>How far before and beyond a stair's end the route lines up with it (m).</summary>
        public const float StairLeadM = 0.5f;
        /// <summary>How far beside a stair the route goes round it to its foot (m, from its edge).</summary>
        public const float StairSideM = 0.6f;

        /// <summary>The look point of room <paramref name="room"/> of building <paramref name="building"/>: its centre, <see cref="LookHeightM"/> above its floor.</summary>
        public static Vector3 LookPoint(TerrainWorld world, int building, int room)
        {
            var r = BuildingLayoutCache.Of(world, building).Rooms[room];
            return new Vector3(r.Centre.X, r.Centre.Y, r.FloorZ + LookHeightM);
        }

        private static void Collect(TerrainWorld world, DoorStates? doors, int b, List<PortalNode> nodes, List<BuildingPortal> portals)
        {
            if (b < 0) return;
            var layout = BuildingLayoutCache.Of(world, b);
            var all = layout.Portals;
            for (int i = 0; i < all.Count; i++) { var p = all[i]; Add(world, doors, b, in p, nodes, portals); }   // ⛔ R-2084 — an index loop (a foreach over the interface boxes its enumerator)
            var breaches = t_breaches ??= new List<BuildingPortal>();
            breaches.Clear();
            layout.AppendBreachPortals(world, doors?.Damage, breaches);
            for (int i = 0; i < breaches.Count; i++) { var p = breaches[i]; Add(world, doors, b, in p, nodes, portals); }
        }

        private static void Add(TerrainWorld world, DoorStates? doors, int b, in BuildingPortal p, List<PortalNode> nodes, List<BuildingPortal> portals)
        {
            nodes.Add(new PortalNode(p.Centre, b, p.RoomA, p.RoomB, Passable(world, doors, in p) ? 0f : float.PositiveInfinity, portals.Count));
            portals.Add(p);
        }

        // the horizontal direction ACROSS an opening, pointing INTO the room entered (out of the room left when the way leads outside): square to its wall
        // (its panel, else its outside face), else from the room left to the room entered. ⛔ Never "away from the drone": a door on the far side of the
        // house would then point out of it (the first rail's red, `2026-12-21`)
        private static Vector3 Across(TerrainWorld world, int building, in BuildingPortal p, int enter, int leave)
        {
            var layout = BuildingLayoutCache.Of(world, building);
            Vector2 n = default;
            if (p.Panel >= 0 && p.Panel < world.Panels.Count)
            {
                var w = world.Panels[p.Panel];
                var d = w.B - w.A;
                if (d.LengthSquared() > 1e-6f) n = Vector2.Normalize(new Vector2(-d.Y, d.X));
            }
            else if (p.Face >= 0 && p.Face < layout.Faces.Count) n = layout.Faces[p.Face].Outward;
            var c = new Vector2(p.Centre.X, p.Centre.Y);
            Vector2 inward = enter >= 0 ? layout.Rooms[enter].Centre - c
                           : leave >= 0 ? c - layout.Rooms[leave].Centre : Vector2.UnitX;
            if (n.LengthSquared() < 1e-6f) n = inward.LengthSquared() > 1e-6f ? Vector2.Normalize(inward) : Vector2.UnitX;
            if (Vector2.Dot(n, inward) < 0f) n = -n;
            return new Vector3(n.X, n.Y, 0f);
        }
    }
}

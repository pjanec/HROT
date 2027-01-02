using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Road;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>One route to plan: the ends, how much the actor wants the roads, an optional forced backend and the navmesh layer.</summary>
    public readonly struct RouteQuery
    {
        public readonly Vector3 Start;
        public readonly Vector3 End;
        public readonly RoadUse RoadUse;
        public readonly NavigationBackend Force;
        public readonly uint LayerMask;

        public RouteQuery(Vector3 start, Vector3 end, RoadUse roadUse, NavigationBackend force = NavigationBackend.Auto, uint layerMask = 0xFFFFFFFFu)
        {
            Start = start; End = end; RoadUse = roadUse; Force = force; LayerMask = layerMask == 0 ? 0xFFFFFFFFu : layerMask;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3128</c> (§5.2a D2/D3) — the ONE route planner of the ground: the path solver and the danger-along-route sensor
    /// both plan here, so the sensor watches the route the unit will drive.
    /// <para>⭐ The road is taken on COST (R-230), not geometry: walking direct (<see cref="INavmeshProvider.PathCost"/>) against
    /// navmesh → road → navmesh, the road metres weighted by the actor's <see cref="RoadUse"/>. The comparison uses costs only;
    /// the winning route alone is materialised. <see cref="RoadUse.Never"/> never looks at the roads.</para>
    /// <para>⭐ One instance per caller thread: the waypoint list and the router's search arrays are reused (R-220).</para>
    /// 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §5.2a.
    /// </summary>
    [Fdp.Core.WorldDerived("reusable scratch point/traversal lists; planner config")]
    public sealed class RoutePlanner
    {
        /// <summary>
        /// ⭐ CE-1034 H3 (<c>DESIGN_Terrain_Height.md</c> TH-E/TH-F, R-248) — the world the plan is over, for the HEIGHT of points that
        /// arrive 2-D: road nodes, road entry/exit. ⚠ A production caller that has a world MUST set it before <see cref="Plan"/>
        /// (CLAUDE.md "the silent-default pattern"); null = no world (the point's own Z / the navmesh search at 0, as before).
        /// </summary>
        public Fdp.Toolkit.World.IWorldQuery? World { get; set; }

        /// <summary>⭐ CE-3845 (VW-13) — the terrain whose water the road graph's segments cross (<see cref="RoadWater"/>); null = no water rule on the roads.</summary>
        public Fdp.Toolkit.Terrain.TerrainWorld? Terrain { get; set; }

        /// <summary>The farthest a route leaves or joins the road network (m).</summary>
        public const float MaxAccessMeters = 500f;

        /// <summary>A move or leg shorter than this (m) is the two points as asked, costing 0: a real navmesh reports no path
        /// between coincident points.</summary>
        public const float ShortMoveMeters = 0.5f;

        /// <summary>⭐ CE-13007 (VG-5) — how far from a destination it cannot stand on a vehicle looks for the nearest point it can (m).</summary>
        public const float NearestReachableMeters = 25f;

        /// <summary>⭐ CE-13007 — a request planned on the vehicle layer and not the infantry one (a vehicle's mask, not a man's).</summary>
        private static bool IsVehicleLayer(uint mask)
            => (mask & (uint)NavLayerMask.Vehicle) != 0 && (mask & (uint)NavLayerMask.Infantry) == 0;

        /// <summary>Waypoints a single navmesh leg may produce.</summary>
        public const int MaxNavWaypoints = 1024;   // ⭐ CE-5097 — a route joined through a ring portal is two or three legs (was 128)
        private readonly NavWaypoint[] _leg = new NavWaypoint[MaxNavWaypoints];

        private readonly RoadGraphRouter _router = new();
        private readonly List<Vector3> _points = new();
        private readonly List<Vector3> _road = new();   // ⭐ CE-18136 — the road leg, found before the legs that join it
        private readonly List<byte> _traversals = new();
        private bool _anyTraversal;

        /// <summary>The weight of a road metre for <paramref name="use"/>; <see cref="float.PositiveInfinity"/> for Never.</summary>
        public static float RoadFactor(RoadUse use) => use switch
        {
            RoadUse.Never          => float.PositiveInfinity,
            RoadUse.Prefer         => 0.5f,
            RoadUse.StronglyPrefer => 0.25f,
            RoadUse.InTrafficPriority => 0.25f,   // ⭐ CE-3918 — a priority drive on our own path (its traffic leg ended) takes the roads as the escort does
            _                      => 1f,   // Neutral, and Unspecified when nobody resolved it
        };

        /// <summary>The planned route's waypoints (valid until the next <see cref="Plan"/>).</summary>
        public IReadOnlyList<Vector3> Points => _points;

        /// <summary>Per-waypoint traversal marks (door crossings from the navmesh legs), or null when there are none.</summary>
        public byte[]? TraversalsOrNull() => _anyTraversal ? _traversals.ToArray() : null;

        /// <summary>
        /// Plans <paramref name="q"/>. Returns the backend that produced it — <see cref="NavigationBackend.Navmesh"/> (direct),
        /// <see cref="NavigationBackend.Hybrid"/> (spliced through the roads), <see cref="NavigationBackend.NavRoadGraph"/> (forced
        /// onto the roads, or a road-only map) — or null when no route exists. <paramref name="distance"/> is the arc length.
        /// </summary>
        public NavigationBackend? Plan(in RouteQuery q, in RoadNetworkBlob roads, INavmeshProvider? navmesh,
            Fdp.Toolkit.Terrain.DoorStates? doors, out float distance)
        {
            _points.Clear(); _traversals.Clear(); _anyTraversal = false;
            distance = 0f;
            bool hasRoads = RoadGraphRouter.HasRoads(roads);
            bool forceRoad = q.Force == NavigationBackend.NavRoadGraph;
            bool forceNavmesh = q.Force == NavigationBackend.Navmesh;
            float factor = RoadFactor(q.RoadUse);

            // ⭐ R-11018 — NavmeshFirst: the navmesh's own path when it has one; the roads are priced only when it has none (then as Neutral)
            if (q.RoadUse == RoadUse.NavmeshFirst && navmesh != null && !forceRoad)
            {
                if (Vector2.Distance(Xy(q.Start), Xy(q.End)) < ShortMoveMeters && Fdp.Toolkit.World.Levels.Same(World, q.Start, q.End))
                {
                    _points.Add(q.Start);
                    _points.Add(q.End);
                    return Finish(out distance, NavigationBackend.Navmesh);
                }
                if (navmesh.PathCost(q.Start, q.End, q.LayerMask, doors) < float.MaxValue && AppendNavmesh(navmesh, q.Start, q.End, q.LayerMask, doors))
                    return Finish(out distance, NavigationBackend.Navmesh);
                _points.Clear();
            }

            // ── The road candidate, if the actor would consider one ─────────────────────────────────────────
            bool roadOk = false;
            RoadAccess entry = RoadAccess.None, exit = RoadAccess.None;
            float roadMetres = 0f;
            if (hasRoads && !forceNavmesh && (forceRoad || !float.IsPositiveInfinity(factor) || navmesh == null))
            {
                entry = RoadGraphRouter.NearestAccess(roads, Xy(q.Start), forceRoad || navmesh == null ? float.MaxValue : MaxAccessMeters);
                exit = RoadGraphRouter.NearestAccess(roads, Xy(q.End), forceRoad || navmesh == null ? float.MaxValue : MaxAccessMeters);
                // ⭐⭐ CE-3845 (VW-13, V-6) — a VEHICLE's road route never runs through water its band and order do not open (a person's road legs: no water rule — he walks the navmesh's own water)
                bool vehicle = (q.LayerMask & (uint)NavLayerMask.Vehicle) != 0 && !NavLayerSelection.IsPerson(q.LayerMask) && q.LayerMask != 0xFFFFFFFFu;
                var water = vehicle && Terrain != null ? RoadWater.For(roads, Terrain) : null;
                roadOk = entry.IsValid && exit.IsValid && _router.Route(roads, entry, exit, out roadMetres, doors?.UnderFireSight, NavLayerSelection.SidePlus1Of(q.LayerMask),
                                                                        water, NavLayerSelection.BandOf(q.LayerMask), NavLayerSelection.MaySwim(q.LayerMask));   // ⭐ CE-2468 K12 — road legs priced too
            }

            // ── A move shorter than half a metre: the two points as asked, on any map ───────────────────────
            // ⚠ Measured live (ua-danger-crossing): a unit standing at the handle it is sent to. A real navmesh answers
            // coincident points with no path, and Append would merge them into one point — either way the move FAILED and
            // the behaviour re-issued it every tick. The pre-CE-3128 navmesh solve returned this two-point path.
            // ⭐ AQ104 I (R-2079) — only on ONE level: a man under the point, a floor below, needs the stairs (the navmesh plans them)
            if (!forceRoad && Vector2.Distance(Xy(q.Start), Xy(q.End)) < ShortMoveMeters && Fdp.Toolkit.World.Levels.Same(World, q.Start, q.End))
            {
                _points.Add(q.Start);
                _points.Add(q.End);
                return Finish(out distance, navmesh != null ? NavigationBackend.Navmesh : NavigationBackend.NavRoadGraph);
            }

            // ── No navmesh: the road graph is the only planner (a road-only map) ─────────────────────────────
            if (navmesh == null)
            {
                if (!roadOk || float.IsPositiveInfinity(factor) && !forceRoad) return null;
                return EmitRoadRoute(q, roads, null, doors, entry, exit, out distance, NavigationBackend.NavRoadGraph);
            }

            if (forceRoad)
                return roadOk ? EmitRoadRoute(q, roads, navmesh, doors, entry, exit, out distance, NavigationBackend.NavRoadGraph) : null;

            // ── Cost: direct against access + f·road + egress ──────────────────────────────────────────────
            float direct = navmesh.PathCost(q.Start, q.End, q.LayerMask, doors);
            if (roadOk && !float.IsPositiveInfinity(factor))
            {
                // ⭐ CE-1034 H5c (TH-L) — the road's own height where it is joined, not the unit's level
                var entry3 = new Vector3(entry.Point, RoadHeights.At(roads, entry.Segment, entry.Along, entry.Point, World));
                var exit3 = new Vector3(exit.Point, RoadHeights.At(roads, exit.Segment, exit.Along, exit.Point, World));
                float access = LegCost(navmesh, q.Start, entry3, q.LayerMask, doors);
                float egress = LegCost(navmesh, exit3, q.End, q.LayerMask, doors);
                if (access < float.MaxValue && egress < float.MaxValue)
                {
                    float viaRoad = access + factor * roadMetres + egress;
                    if (viaRoad < direct)
                        return EmitRoadRoute(q, roads, navmesh, doors, entry, exit, out distance, NavigationBackend.Hybrid);
                }
            }

            if (direct >= float.MaxValue)
            {
                // ⭐⭐ CE-13007 (MF-1 B-2 VG-5; 📄 docs/DESIGN_Terrain_Height.md §10.1) — a VEHICLE sent where the GROUND keeps it out (a ditch floor off its mesh, a berm's
                //   crest that is a mesh island no hull climbs to) drives as near as it can get, as a driver does: the corridor toward the goal — the nearest point
                //   within NearestReachableMeters for a goal off the mesh — ending at the reachable polygon nearest it (Detour's partial path). ⚠ Not for a closed
                //   DOOR (the same goal is reachable with the doors ignored — Stage 5c keeps that unreachable), and not for people (an unreachable order is an answer
                //   their behaviours read). 📐 PROBES_Trench_Slope Q3: such orders moved 0 m in 60 s; the berm's crest measured as an island (walkable y 18–22, flanks not).
                if (!IsVehicleLayer(q.LayerMask)) return null;
                var goal = q.End;
                if (!navmesh.ProjectToNavmesh(q.End, out _, q.LayerMask))
                {
                    if (!navmesh.ProjectNear(q.End, NearestReachableMeters, out goal, q.LayerMask)) return null;
                }
                else if (doors != null && navmesh.PathCost(q.Start, q.End, q.LayerMask, null) < float.MaxValue) return null;   // a door, not the ground
                if (!AppendNavmesh(navmesh, q.Start, goal, q.LayerMask, doors)) return null;
                // ⚠ "as near as it can" is for a goal it cannot STAND on, not for a whole region cut off: the corridor must end within NearestReachableMeters of the
                //   goal. 📐 va-dozer-breach-wall: a SUMO car whose road a wall closes drove off-road round the wall's end to the river bank, 125 m short of its goal,
                //   instead of waiting at the roadblock as it did before.
                // ⚠ and only a corridor that really STOPS SHORT of the goal's PLACE (x, y — an authored height is not a place: 📐 va-dozer-breach-wall's car was sent to
                //   z 0 over ground at z 10, so the snap found the same spot 10 m up): one that reaches it while PathCost called it incomplete is the planner's own
                //   disagreement (CE-3578) — today's answer stands (unreachable), never a new off-road route; that car drove round a roadblock, broke the sandbags
                //   and reopened the road for SUMO.
                float endToGoal = Vector2.Distance(Xy(_points[^1]), Xy(q.End));
                if (endToGoal < 1f || endToGoal > NearestReachableMeters) { _points.Clear(); _traversals.Clear(); return null; }
                return Finish(out distance, NavigationBackend.Navmesh);
            }
            return AppendNavmesh(navmesh, q.Start, q.End, q.LayerMask, doors) ? Finish(out distance, NavigationBackend.Navmesh) : null;
        }

        /// <summary>⭐ <c>CE-13461</c> — how far along the road (m) from the point beside it a vehicle joins it, and leaves it.</summary>
        public const float MergeM = 12f;

        /// <summary>
        /// ⭐⭐ <c>CE-13461</c> — a vehicle joins the road AHEAD of where it stands, on a slant, and leaves it the same way. ⛔ It joined at the point beside it: a right angle into the lane, which the corner rounding opened outward —
        /// 📐 <c>lc-showcase-armed-response</c>: a car in the next lane, facing its way, got a path that began 0.6 m BACKWARDS and ran 1.7 m past its lane; one facing away was led the long way round (260°). At most a third of the road
        /// leg, and never past the road's first bend (the slant would cut the corner). 0 B.
        /// </summary>
        internal static void MergeAhead(List<Vector3> road, bool atEnd)
        {
            int n = road.Count;
            if (n < 2) return;
            Vector3 P(int i) => road[atEnd ? n - 1 - i : i];
            float total = 0f;
            for (int i = 1; i < n; i++) total += Vector2.Distance(Xy(road[i - 1]), Xy(road[i]));
            float left = MathF.Min(MergeM, total / 3f);
            var first = Xy(P(1)) - Xy(P(0));
            if (left < 1f || first.LengthSquared() < 1e-6f) return;
            first = Vector2.Normalize(first);
            int drop = 0; var at = P(0);
            for (int i = 1; i < n && left > 0f; i++)
            {
                var step = Xy(P(i)) - Xy(P(i - 1));
                float length = step.Length();
                if (length < 1e-4f) { drop = i; continue; }
                if (Vector2.Dot(step / length, first) < 0.985f) break;   // ~10°: the road bends here
                if (length >= left) { at = Vector3.Lerp(P(i - 1), P(i), left / length); drop = i - 1; left = 0f; }
                else { left -= length; at = P(i); drop = i; }
            }
            if (atEnd) { road.RemoveRange(n - drop, drop); road[^1] = at; }
            else { road.RemoveRange(0, drop); road[0] = at; }
        }

        private NavigationBackend? EmitRoadRoute(in RouteQuery q, in RoadNetworkBlob roads, INavmeshProvider? navmesh,
            Fdp.Toolkit.Terrain.DoorStates? doors, RoadAccess entry, RoadAccess exit, out float distance, NavigationBackend backend)
        {
            distance = 0f;
            // ⭐ CE-1034 H5c (TH-L) — the road's access points stand at the ROAD's height there (its nodes' above-ground heights,
            //   snapped to the surface), not at the level of the unit that joins it: a unit under a bridge sent along the road over
            //   it walks up to the deck. ⛔ SUPERSEDED (H3): the surface at the level of the end they serve.
            // ⭐ CE-1034 H5c (TH-J, TH-L) — every road point at the road's own height, by the rule the car drives by; no navmesh
            var world = World;
            var roadsCopy = roads;
            _router.KeepLane = q.RoadUse is RoadUse.StronglyPrefer or RoadUse.InTrafficPriority;   // ⭐ CE-9003 (C-7) — a convoy drives its lane
            _road.Clear();
            _router.EmitLeg(roads, _road, (seg, along, p) => RoadHeights.At(roadsCopy, seg, along, p, world));
            // ⭐⭐ CE-18136 / CE-15053 (found twice the same day) — it joins and leaves the road IN ITS LANE. 📐 lc-showcase-square: joined at the centre line, the route ran 4 m to the middle of the street and back to the lane: a hairpin
            if (IsVehicleLayer(q.LayerMask)) { MergeAhead(_road, atEnd: false); MergeAhead(_road, atEnd: true); }
            var entry3 = _road[0];
            var exit3 = _road[^1];
            // access leg
            if (navmesh != null) { if (!AppendNavmesh(navmesh, q.Start, entry3, q.LayerMask, doors)) Straight(q.Start, entry3); }
            else Straight(q.Start, entry3);
            // road leg
            for (int i = 0; i < _road.Count; i++) RoadGraphRouter.Append(_points, _road[i]);
            PadTraversals();
            // egress leg
            if (navmesh != null) { if (!AppendNavmesh(navmesh, exit3, q.End, q.LayerMask, doors)) Straight(exit3, q.End); }
            else Straight(exit3, q.End);
            return Finish(out distance, backend);
        }

        private bool AppendNavmesh(INavmeshProvider navmesh, Vector3 from, Vector3 to, uint layerMask, Fdp.Toolkit.Terrain.DoorStates? doors)
        {
            var span = _leg.AsSpan();
            int count = navmesh.PlanPath(from, to, span, layerMask, doors);
            if (count < 2) return false;
            for (int k = 0; k < count; k++)
            {
                // ⭐ CE-3914 — a point merged into the last one (< 10 cm) still carries its mark onto it: a climb link starting 1 cm from the man's own
                //   start (front-trench-exit e=3) lost its Climb mark here and the man never climbed. A Walk point never clears a mark already there.
                RoadGraphRouter.Append(_points, span[k].Position);
                PadTraversals();
                if (span[k].Traversal != TraversalKind.Walk) { _traversals[^1] = (byte)span[k].Traversal; _anyTraversal = true; }
            }
            return true;
        }

        private void Straight(Vector3 from, Vector3 to)
        {
            RoadGraphRouter.Append(_points, from);
            RoadGraphRouter.Append(_points, to);
            PadTraversals();
        }

        private void PadTraversals() { while (_traversals.Count < _points.Count) _traversals.Add(0); }

        private NavigationBackend? Finish(out float distance, NavigationBackend backend)
        {
            PadTraversals();
            distance = 0f;
            for (int i = 1; i < _points.Count; i++) distance += Vector2.Distance(Xy(_points[i - 1]), Xy(_points[i]));
            return _points.Count >= 2 ? backend : null;
        }

        /// <summary>A leg's navmesh cost; ⚠ a leg shorter than half a metre costs 0 (a real navmesh reports no path between
        /// coincident points, which would wrongly rule out a unit already standing on the road).</summary>
        private static float LegCost(INavmeshProvider navmesh, Vector3 from, Vector3 to, uint layerMask, Fdp.Toolkit.Terrain.DoorStates? doors)
            => Vector2.Distance(Xy(from), Xy(to)) < ShortMoveMeters ? 0f : navmesh.PathCost(from, to, layerMask, doors);

        private static Vector2 Xy(Vector3 v) => new(v.X, v.Y);
    }
}

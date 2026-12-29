using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;

namespace Fdp.Toolkit.Spatial.Eqs
{
    // ⭐⭐ CE-13321 (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §9.1, PLAN_Living_City SP-1…SP-5, R-4456) — the scene plan's NEW
    //   pieces. Every rule that already exists is CALLED, not copied: the body loop (BodiesNear, SpotClearTest's), the hull check (VehicleFootprint), the fire
    //   circles (FireZones), the wind (WeatherField), the road graph (RoadNetworkHolder, leased). No allocation per solve, no LINQ (CLAUDE.md "hot path").

    /// <summary>⭐ The bodies of the collider grid round a point — the ONE loop behind <see cref="SpotClearTest"/> (any body) and
    /// <see cref="PeopleClearTest"/> (a person, standing or lying: <see cref="People.IsPersonBody"/>).</summary>
    public static class BodiesNear
    {
        /// <summary>True when a body (only a person when <paramref name="peopleOnly"/>) stands within <paramref name="metres"/> of <paramref name="at"/>,
        /// not more than <paramref name="overheadMetres"/> over it. The asker (<paramref name="self"/>, <paramref name="observer"/>) is not in its own way.</summary>
        public static bool Any(EntityRepository repo, in SpatialGridData grid, Vector3 at, float metres, float overheadMetres, Entity self, Entity observer, bool peopleOnly)
        {
            Span<(Entity entity, Vector2 pos)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.Grid.QueryNeighbors(new Vector2(at.X, at.Y), metres, near);
            for (int k = 0; k < n; k++)
            {
                var e = near[k].entity;
                if (e == self || e == observer || !repo.HasComponent<SimTransform>(e)) continue;
                if (peopleOnly && !People.IsPersonBody(repo, e)) continue;
                var body = repo.GetComponentRO<SimTransform>(e).Position;
                if (body.Z > at.Z + overheadMetres) continue;
                float dx = body.X - at.X, dy = body.Y - at.Y;
                if (dx * dx + dy * dy > metres * metres) continue;
                return true;
            }
            return false;
        }
    }

    /// <summary>⭐⭐ SP-2 — a place nobody stands or lies on: rejects a candidate with a person within <see cref="ClearMetres"/> (with
    /// <see cref="CoverHull"/> and a vehicle asker, within half its hull's length + 1 m when that is more — the whole vehicle must not be over a man).</summary>
    public sealed class PeopleClearTest : IEqsTest
    {
        public float ClearMetres { get; set; } = 3f;
        /// <summary>The radius grows to the asking vehicle's hull.</summary>
        public bool CoverHull { get; set; }
        /// <summary>A body this far above the spot is on another floor / flies over it.</summary>
        public float OverheadMetres { get; set; } = 2.5f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonUnmanaged<SpatialGridData>()) return;
            var self = EqsContext.Self(view, observer, sensor);
            float metres = ClearMetres;
            if (CoverHull && !self.IsNull && VehicleFootprint.Hull(view, self, out float length, out _, out _)) metres = MathF.Max(metres, 0.5f * length + 1f);
            ref readonly var grid = ref repo.GetSingletonUnmanagedRO<SpatialGridData>();
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                if (BodiesNear.Any(repo, grid, new Vector3(c.PositionX, c.PositionY, c.PositionZ), metres, OverheadMetres, self, observer, peopleOnly: true)) c.EntityId = -1;
            }
        }
    }

    /// <summary>⭐ The road graph walked at a spacing — shared by <see cref="RoadPointsGenerator"/> and <see cref="RoadNearTest"/>.</summary>
    public static class RoadWalk
    {
        /// <summary>How many steps a segment of <paramref name="length"/> m gets at <paramref name="spacing"/>.</summary>
        public static int Steps(float length, float spacing) => Math.Max(1, (int)MathF.Ceiling(length / spacing));

        /// <summary>The point at parameter <paramref name="t"/> of a segment.</summary>
        public static Vector2 At(in global::CarKinem.Road.RoadSegment seg, float t)
            => global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite(t, seg.P0, seg.T0, seg.P1, seg.T1);

        /// <summary>The segment's Bézier hull box — a Hermite curve never leaves it.</summary>
        public static void Box(in global::CarKinem.Road.RoadSegment seg, out Vector2 min, out Vector2 max)
        {
            var b1 = seg.P0 + seg.T0 / 3f;
            var b2 = seg.P1 - seg.T1 / 3f;
            min = Vector2.Min(Vector2.Min(seg.P0, seg.P1), Vector2.Min(b1, b2));
            max = Vector2.Max(Vector2.Max(seg.P0, seg.P1), Vector2.Max(b1, b2));
        }

        /// <summary>The holder of <paramref name="view"/>'s road graph, or null.</summary>
        public static global::CarKinem.Road.RoadNetworkHolder? HolderOf(ISimulationView view)
            => view is EntityRepository repo && repo.HasSingletonManaged<global::CarKinem.Road.RoadNetworkHolder>()
                ? repo.GetSingletonManaged<global::CarKinem.Road.RoadNetworkHolder>() : null;
    }

    /// <summary>
    /// ⭐⭐ SP-2 — POINTS ON THE ROADS round the scene (context slot 1, or the ask's point): every <see cref="SpacingMetres"/> along each segment, kept in a band —
    /// inside the ring (<see cref="EqsSensor.SearchRadius"/>) or, with <see cref="BeyondMetres"/>, in <c>[R + Beyond, R + Beyond + Depth]</c> outside it — nearest the
    /// preferred place (slot 2) first, else nearest the scene. With <see cref="HullLengths"/> and a vehicle asker, only where that many hull lengths stand ALONG the
    /// road clear of every solid (<see cref="VehicleFootprint.FitsArriving"/>).
    /// </summary>
    public sealed class RoadPointsGenerator : IEqsGenerator
    {
        public byte AnchorSlot { get; set; } = 1;
        /// <summary>The preferred place (slot) the answers are ordered by, when it names one.</summary>
        public byte NearSlot { get; set; } = 2;
        public float SpacingMetres { get; set; } = 10f;
        /// <summary>&gt; 0: the band is OUTSIDE the ring, this far beyond it.</summary>
        public float BeyondMetres { get; set; }
        public float DepthMetres { get; set; } = 150f;
        /// <summary>How many of the asker's hull lengths must fit along the road there (0 = not judged).</summary>
        public float HullLengths { get; set; }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchorPos)) return -1;
            float ring = sensor.SearchRadius;
            if (ring <= 0f) return 0;
            var holder = RoadWalk.HolderOf(view);
            if (holder == null) return 0;

            var anchor = new Vector2(anchorPos.X, anchorPos.Y);
            var order = EqsContext.AnchorPosition(view, observer, sensor, NearSlot, out var near) ? new Vector2(near.X, near.Y) : anchor;
            float lo = BeyondMetres > 0f ? ring + BeyondMetres : 0f;
            float hi = BeyondMetres > 0f ? ring + BeyondMetres + DepthMetres : ring;

            var terrain = HullLengths > 0f ? EqsTerrainSight.World(view) : null;
            float length = 0f, width = 0f, height = 0f;
            if (terrain != null)
            {
                var self = EqsContext.Self(view, observer, sensor);
                if (self.IsNull || !VehicleFootprint.Hull(view, self, out length, out width, out height)) terrain = null;
                else length = length * HullLengths + (HullLengths - 1f);   // a metre between vehicles
            }

            var world = Fdp.Toolkit.World.WorldQuery.Of(view);
            using var lease = holder.Borrow();
            var roads = lease.Value;
            if (!roads.Segments.IsCreated || roads.Segments.Length == 0) return 0;

            Span<float> d2s = stackalloc float[candidates.Length];
            float sep2 = SpacingMetres * SpacingMetres * 0.25f;
            int count = 0;
            for (int s = 0; s < roads.Segments.Length; s++)
            {
                ref readonly var seg = ref roads.Segments[s];
                RoadWalk.Box(in seg, out var min, out var max);
                if (Vector2.DistanceSquared(Vector2.Clamp(anchor, min, max), anchor) > hi * hi) continue;
                int steps = RoadWalk.Steps(seg.Length, SpacingMetres);
                for (int k = 0; k <= steps; k++)
                {
                    float t = (float)k / steps;
                    var p = RoadWalk.At(in seg, t);
                    float d = Vector2.Distance(p, anchor);
                    if (d < lo || d > hi) continue;
                    float d2 = Vector2.DistanceSquared(p, order);
                    if (count == candidates.Length && d2 >= d2s[count - 1]) continue;
                    bool dup = false;
                    for (int i = 0; i < count && !dup; i++)
                        dup = Vector2.DistanceSquared(new Vector2(candidates[i].PositionX, candidates[i].PositionY), p) < sep2;
                    if (dup || !EqsTerrainSight.TryPlace(world, p, anchorPos.Z, out var placed)) continue;
                    if (terrain != null)
                    {
                        var along = RoadWalk.At(in seg, MathF.Min(1f, t + 0.05f)) - RoadWalk.At(in seg, MathF.Max(0f, t - 0.05f));
                        if (!VehicleFootprint.FitsArriving(terrain, placed, along, length, width, height)) continue;
                    }
                    int at = count < candidates.Length ? count++ : count - 1;
                    while (at > 0 && d2s[at - 1] > d2) { d2s[at] = d2s[at - 1]; candidates[at] = candidates[at - 1]; at--; }
                    d2s[at] = d2;
                    candidates[at] = new EqsResult { EntityId = 0, PositionX = placed.X, PositionY = placed.Y, PositionZ = placed.Z };
                }
            }
            return count;
        }
    }

    /// <summary>⭐ SP-3 — a place a vehicle can reach on foot: a road within <see cref="WithinMetres"/>. No road graph ⇒ every candidate is rejected.</summary>
    public sealed class RoadNearTest : IEqsTest
    {
        public float WithinMetres { get; set; } = 30f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            Span<bool> near = candidates.Length <= EqsFilters.MaxKeptOnStack ? stackalloc bool[candidates.Length] : new bool[candidates.Length];
            var holder = RoadWalk.HolderOf(view);
            if (holder != null)
            {
                using var lease = holder.Borrow();
                var roads = lease.Value;
                for (int s = 0; roads.Segments.IsCreated && s < roads.Segments.Length; s++)
                {
                    ref readonly var seg = ref roads.Segments[s];
                    RoadWalk.Box(in seg, out var min, out var max);
                    var pad = new Vector2(WithinMetres);
                    min -= pad; max += pad;
                    int steps = 0;
                    for (int i = 0; i < candidates.Length; i++)
                    {
                        ref readonly var c = ref candidates[i];
                        if (near[i] || c.EntityId == -1L || c.PositionX < min.X || c.PositionX > max.X || c.PositionY < min.Y || c.PositionY > max.Y) continue;
                        if (steps == 0) steps = RoadWalk.Steps(seg.Length, 5f);
                        var p = new Vector2(c.PositionX, c.PositionY);
                        var prev = RoadWalk.At(in seg, 0f);
                        for (int k = 1; k <= steps && !near[i]; k++)
                        {
                            var at = RoadWalk.At(in seg, (float)k / steps);
                            near[i] = OffLaneTest.DistanceSquared(p, prev, at) <= WithinMetres * WithinMetres;
                            prev = at;
                        }
                    }
                }
            }
            for (int i = 0; i < candidates.Length; i++)
                if (!near[i] && candidates[i].EntityId != -1L) candidates[i].EntityId = -1;
        }
    }

    /// <summary>⭐⭐ SP-2 — never on the casualty lane (access → CCS → exit): the lane is the sensor's <see cref="EqsContextPoints"/> polyline, and a candidate
    /// within <see cref="LaneMetres"/> of it is rejected. No lane carried ⇒ nothing rejected.</summary>
    public sealed class OffLaneTest : IEqsTest
    {
        public float LaneMetres { get; set; } = 4f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<EqsContextPoints>() || !repo.HasComponent<EqsContextPoints>(observer)) return;
            ref readonly var lane = ref repo.GetComponentRO<EqsContextPoints>(observer);
            int n = Math.Min(lane.Count, EqsContextPoints.Capacity);
            if (n == 0) return;
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                var p = new Vector2(c.PositionX, c.PositionY);
                for (int k = 0; k < Math.Max(1, n - 1); k++)
                {
                    var a = new Vector2(lane[k].X, lane[k].Y);
                    var b = n > 1 ? new Vector2(lane[k + 1].X, lane[k + 1].Y) : a;
                    if (DistanceSquared(p, a, b) <= LaneMetres * LaneMetres) { c.EntityId = -1; break; }
                }
            }
        }

        /// <summary>The squared distance from <paramref name="p"/> to the segment a→b.</summary>
        public static float DistanceSquared(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f);
            return Vector2.DistanceSquared(p, a + ab * t);
        }
    }

    /// <summary>⭐⭐ SP-4 — outside the HAZARD: farther than <see cref="EqsSensor.KeepOutRadius"/> from the scene (context slot 1, or the ask's point) and
    /// <see cref="FireMarginMetres"/> clear of every fire (<see cref="FireZones"/>).</summary>
    public sealed class HazardTest : IEqsTest
    {
        public byte AnchorSlot { get; set; } = 1;
        public float FireMarginMetres { get; set; } = 15f;

        [ThreadStatic] private static List<Vector3>? _fires;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterCheap;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var fires = _fires ??= new List<Vector3>();
            fires.Clear();
            FireZones.Collect(view, FireZones.NowOf(view), fires);
            float keep = sensor.KeepOutRadius;
            Vector3 anchor = default;
            bool ring = keep > 0f && EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out anchor);
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                if (ring)
                {
                    float dx = c.PositionX - anchor.X, dy = c.PositionY - anchor.Y;
                    if (dx * dx + dy * dy <= keep * keep) { c.EntityId = -1; continue; }
                }
                if (FireZones.Inside(fires, c.PositionX, c.PositionY, FireMarginMetres)) c.EntityId = -1;
            }
        }
    }

    /// <summary>⭐ SP-5 — UPWIND of the scene scores (out of its smoke): the side the weather's wind comes from. No wind ⇒ nothing added, never a guess.</summary>
    public sealed class UpwindScoreTest : IEqsTest
    {
        public byte AnchorSlot { get; set; } = 1;
        public float Weight { get; set; } = 0.5f;
        /// <summary>Below this wind (m/s) there is no upwind side.</summary>
        public const float CalmMps = 0.5f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.ScoreCheap;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || !EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return;
            var wind = Fdp.Toolkit.Weather.WeatherField.WindAt(repo, anchor + new Vector3(0f, 0f, 3f), anchor.Z);
            if (wind.LengthSquared() < CalmMps * CalmMps) return;
            var from = -Vector2.Normalize(wind);
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                var d = new Vector2(c.PositionX - anchor.X, c.PositionY - anchor.Y);
                if (d.LengthSquared() < 1e-4f) continue;
                c.Score += Weight * 0.5f * (1f + Vector2.Dot(Vector2.Normalize(d), from));
            }
        }
    }

    /// <summary>⭐ SP-3 — near the CASUALTIES: the centre of the people down (incapacitated or dead) within the ring; with none, the scene itself. Linear over the
    /// ring's radius.</summary>
    public sealed class NearCasualtiesScoreTest : IEqsTest
    {
        public byte AnchorSlot { get; set; } = 1;
        public float Weight { get; set; } = 1f;

        private struct PeopleTag { }
        private static EntityQuery PeopleOn(ISimulationView view)
            => Fdp.Toolkit.World.PerThreadQuery<PeopleTag>.On(view, static v => v.Query().With<SimTransform>().With<Hrot.MuscleCharacter.Animation.Components.StanceIntent>().Build());

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.ScoreCheap;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            float radius = sensor.SearchRadius;
            if (radius <= 0f || view is not EntityRepository repo || !EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return;
            var sum = Vector2.Zero;
            int n = 0;
            if (repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceIntent>())
                foreach (var e in PeopleOn(view))
                {
                    if (!People.IsPersonBody(repo, e) || Injury.IsInTheFight(view, e)) continue;
                    var at = view.GetComponentRO<SimTransform>(e).Position;
                    if (Vector2.DistanceSquared(new Vector2(at.X, at.Y), new Vector2(anchor.X, anchor.Y)) > radius * radius) continue;
                    sum += new Vector2(at.X, at.Y);
                    n++;
                }
            var centre = n > 0 ? sum / n : new Vector2(anchor.X, anchor.Y);
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                c.Score += Weight * (1f - Math.Clamp(Vector2.Distance(new Vector2(c.PositionX, c.PositionY), centre) / radius, 0f, 1f));
            }
        }
    }
}

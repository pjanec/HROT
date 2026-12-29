using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1, PLAN_Living_City PD-4) — WHERE THE ROADS CROSS THE CORDON'S
    /// OUTER RING: every point at which the road graph meets the circle of <see cref="EqsSensor.SearchRadius"/> round the anchor (slot
    /// <see cref="AnchorSlot"/> — the scene), as positional candidates, nearest the self first.
    ///
    /// <para>⭐⭐ <b>Why it is an EQS answer and not a brain's own read.</b> A brain never reads terrain (<c>R-3151</c>): the road graph lives on the SimHost and
    /// the solver answers from it. The police commander asks ONCE — when it plans the cordon — never per frame.</para>
    ///
    /// <para>⭐ <b>Nothing about standing on the post is here.</b> A post is held by the existing <c>HoldTheLineBehavior</c> facing out, and a gap wider than the
    /// SOP's is filled by the existing <see cref="CoveragePosts"/> — this generator answers only <i>where a road enters the ring</i>.</para>
    ///
    /// <para>⚠ A road segment is a cubic Hermite spline (<see cref="global::CarKinem.Road.RoadSegment"/>), so a crossing is found by sampling along it and taking
    /// each sign change of (distance − radius). A segment entirely inside or entirely outside the ring is rejected by its Bézier hull's bounding box first, so a
    /// 19 000-segment graph costs one cheap test per segment.</para>
    ///
    /// <para>⛔ No allocation, no LINQ: the blob's native arrays are read in place, the ordering list is a <c>stackalloc</c>, and the graph is LEASED for the walk
    /// (a terrain commit may publish a new one meanwhile — the <see cref="global::CarKinem.Road.RoadNetworkHolder"/> rule).</para>
    /// </summary>
    public sealed class RoadCrossingsGenerator : IEqsGenerator
    {
        /// <summary>The context slot the ring is centred on. Default 1 — the SCENE (an entity in slot 1, or the ask's <see cref="EqsSensor.ContextPoint1"/>).</summary>
        public byte AnchorSlot { get; set; } = 1;

        /// <summary>Two crossings nearer than this to each other are ONE road in (m): a dual carriageway, or a road that re-crosses the ring within a few metres.</summary>
        public float MinSeparationMetres { get; set; } = 10f;

        /// <summary>The widest spacing of the samples along a segment (m) — the same 5 m <see cref="Fdp.Toolkit.Navigation.CrossingLinks.SampleM"/> walks roads at.</summary>
        public const float SampleMetres = 5f;

        /// <summary>At least this many samples per segment, so a short segment is not missed.</summary>
        public const int MinSamples = 8;

        /// <summary>At most this many samples per segment, so one long motorway link cannot dominate the solve.</summary>
        public const int MaxSamples = 64;

        /// <summary>⭐ §4.2 flag bit 10 <c>NoRoadGraph</c>: the node has NO road graph at all, so "no crossing" is IGNORANCE, not open ground.
        /// The single answer carrying it stands at the anchor; a reader plans nothing from it. ⛔ Never set beside a real crossing.</summary>
        public const short FlagNoRoadGraph = 1 << 10;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchorPos)) return -1;
            float ring = sensor.SearchRadius;
            if (ring <= 0f) return 0;
            var anchor = new Vector2(anchorPos.X, anchorPos.Y);
            // the self orders the answer (the sequence's "nearest first"); with no placed self the ring centre does
            var order = EqsContext.SelfPosition(repo, observer, sensor, out var selfPos) ? new Vector2(selfPos.X, selfPos.Y) : anchor;
            var world = Fdp.Toolkit.World.WorldQuery.Of(view);

            // ⭐⭐ THE SOURCE IS `ZoneEnvironmentData`, the ECS singleton — what `CarKinematicsSystem`, `PathfindingSolverSystem` and
            //   `GroundSurfaces` all read. 📌 Measured by ir-police-cordon: reading the `RoadNetworkHolder` FIRST answered ZERO crossings
            //   in a live editor run (the cordon then ringed the whole circle geometrically, 6 posts, no road posted). The holder is the
            //   holder's own words a "thread-safe PROJECTION ... for consumers that cannot reach the ZoneEnvironmentData ECS singleton",
            //   published for BACKGROUND readers; the solver's view carries the unmanaged singleton, not necessarily the managed one.
            //   ⇒ the singleton first, the holder (leased, because a terrain commit may replace it) as the fallback.
            var roads = repo.HasSingleton<global::CarKinem.Road.ZoneEnvironmentData>()
                ? repo.GetSingleton<global::CarKinem.Road.ZoneEnvironmentData>().RoadNetwork
                : default;
            using var lease = roads.Segments.IsCreated || !repo.HasSingletonManaged<global::CarKinem.Road.RoadNetworkHolder>()
                ? default(global::CarKinem.Road.RoadNetworkHolder.Lease?)
                : repo.GetSingletonManaged<global::CarKinem.Road.RoadNetworkHolder>()!.Borrow();
            if (lease is { } held) roads = held.Value;
            // ⭐ "this node has NO road graph" and "no road crosses the ring" are different answers, and a cordon must not treat them alike:
            //   the first is a node that cannot know the roads, the second is open ground. The flag rides on the answer (§22.1e).
            if (!roads.Segments.IsCreated || roads.Segments.Length == 0)
            {
                if (candidates.Length > 0)
                {
                    candidates[0] = new EqsResult { EntityId = 0, PositionX = anchorPos.X, PositionY = anchorPos.Y, PositionZ = anchorPos.Z,
                                                    Flags = FlagNoRoadGraph, FlagsMeaningful = FlagNoRoadGraph };
                    return 1;
                }
                return 0;
            }

            Span<float> d2s = stackalloc float[candidates.Length];
            float sep2 = MinSeparationMetres * MinSeparationMetres;
            int count = 0;

            for (int s = 0; s < roads.Segments.Length; s++)
            {
                ref readonly var seg = ref roads.Segments[s];
                if (!Meets(in seg, anchor, ring)) continue;

                int steps = Steps(seg.Length);
                var prev = global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite(0f, seg.P0, seg.T0, seg.P1, seg.T1);
                float prevGap = Vector2.Distance(prev, anchor) - ring;
                for (int k = 1; k <= steps; k++)
                {
                    float t = (float)k / steps;
                    var at = global::CarKinem.Road.RoadGraphNavigator.EvaluateHermite(t, seg.P0, seg.T0, seg.P1, seg.T1);
                    float gap = Vector2.Distance(at, anchor) - ring;
                    // ⭐ INSIDE is gap ≤ 0, on both sides of the step. 📌 Measured: with "exactly on the ring" counted as neither, a sample that LANDS on the
                    //   ring (a 200 m arm sampled every 5 m, crossed at 50 m) emitted the same crossing TWICE — once leaving "inside", once leaving "on" —
                    //   and only the separation dedupe hid it. Two posts on one road is a realism defect, so the test is written so it cannot happen.
                    if ((prevGap <= 0f) != (gap <= 0f))
                    {
                        // where the sampled chord meets the ring, by the two gaps (0 at the crossing)
                        float f = MathF.Abs(gap - prevGap) < 1e-6f ? 0f : prevGap / (prevGap - gap);
                        var cross = Vector2.Lerp(prev, at, Math.Clamp(f, 0f, 1f));
                        Place(cross, anchorPos.Z, order, world, sep2, candidates, d2s, ref count);
                    }
                    prev = at;
                    prevGap = gap;
                }
            }
            return count;
        }

        /// <summary>How many samples a segment of <paramref name="length"/> metres gets.</summary>
        private static int Steps(float length)
            => Math.Clamp((int)MathF.Ceiling(length / SampleMetres), MinSamples, MaxSamples);

        /// <summary>
        /// ⭐ The cheap reject: the segment's Bézier hull box (<c>P0, P0 + T0/3, P1 − T1/3, P1</c> — a Hermite curve never leaves it) must straddle the ring —
        /// its nearest corner inside and its farthest outside. A segment wholly within the cordon, or wholly beyond it, cannot cross.
        /// </summary>
        private static bool Meets(in global::CarKinem.Road.RoadSegment seg, Vector2 anchor, float ring)
        {
            var b1 = seg.P0 + seg.T0 / 3f;
            var b2 = seg.P1 - seg.T1 / 3f;
            float minX = MathF.Min(MathF.Min(seg.P0.X, seg.P1.X), MathF.Min(b1.X, b2.X));
            float maxX = MathF.Max(MathF.Max(seg.P0.X, seg.P1.X), MathF.Max(b1.X, b2.X));
            float minY = MathF.Min(MathF.Min(seg.P0.Y, seg.P1.Y), MathF.Min(b1.Y, b2.Y));
            float maxY = MathF.Max(MathF.Max(seg.P0.Y, seg.P1.Y), MathF.Max(b1.Y, b2.Y));

            // nearest point of the box to the anchor
            float nx = Math.Clamp(anchor.X, minX, maxX), ny = Math.Clamp(anchor.Y, minY, maxY);
            if (Vector2.DistanceSquared(new Vector2(nx, ny), anchor) > ring * ring) return false;   // the whole box is outside
            // farthest corner of the box from the anchor
            float fx = MathF.Abs(maxX - anchor.X) > MathF.Abs(anchor.X - minX) ? maxX : minX;
            float fy = MathF.Abs(maxY - anchor.Y) > MathF.Abs(anchor.Y - minY) ? maxY : minY;
            return Vector2.DistanceSquared(new Vector2(fx, fy), anchor) >= ring * ring;              // the whole box is inside
        }

        /// <summary>Puts a crossing on the ground and inserts it nearest-<paramref name="order"/>-first, dropping a duplicate within the separation.</summary>
        private static void Place(Vector2 cross, float zHint, Vector2 order, Fdp.Toolkit.World.IWorldQuery? world, float sep2,
                                  Span<EqsResult> candidates, Span<float> d2s, ref int count)
        {
            if (!EqsTerrainSight.TryPlace(world, cross, zHint, out var placed)) return;
            for (int i = 0; i < count; i++)
                if (Vector2.DistanceSquared(new Vector2(candidates[i].PositionX, candidates[i].PositionY), cross) < sep2) return;

            float d2 = Vector2.DistanceSquared(cross, order);
            if (count == candidates.Length && d2 >= d2s[count - 1]) return;
            int at = count < candidates.Length ? count++ : count - 1;
            while (at > 0 && d2s[at - 1] > d2) { d2s[at] = d2s[at - 1]; candidates[at] = candidates[at - 1]; at--; }
            d2s[at] = d2;
            candidates[at] = new EqsResult { EntityId = 0, PositionX = placed.X, PositionY = placed.Y, PositionZ = placed.Z };
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13319</c> — THE CORDON'S ROADS IN: where the road graph crosses the outer ring round the scene (context slot 1, or the ask's point),
    /// <see cref="EqsSensor.SearchRadius"/> = the outer ring's radius. One post is held on each, facing out.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindRoadCrossings
    {
        public const string AssetId = "7c3b9a1e-5d42-4e18-9b07-3a1c6e133190";
        public const uint BlueprintId = 0x47A4D52Bu;   // EqsTemplateRegistry.BlueprintIdOf(AssetId)

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new RoadCrossingsGenerator { AnchorSlot = 1 },
            MaxCandidates = 32,
        };
    }
}

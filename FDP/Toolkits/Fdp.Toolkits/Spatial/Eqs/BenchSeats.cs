using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13406</c> (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11, PB-2) — how a bench seat travels in an EQS answer: TWO ADJACENT results, the seat
    /// place (<see cref="Seat"/>) then the point in front of it (<see cref="Front"/>). The brain reads one through <see cref="TryReadSeat"/>: a pair a filter split is
    /// no seat.
    /// </summary>
    public static class EqsBench
    {
        public const short Seat = 1 << 13, Front = 1 << 14;

        /// <summary>The seat at <paramref name="i"/> and <paramref name="i"/> + 1 of an answer; false when these two are not one.</summary>
        public static bool TryReadSeat(ReadOnlySpan<EqsResult> answer, int i, out Vector3 seat, out Vector3 front)
        {
            seat = front = default;
            if (i < 0 || i + 1 >= answer.Length) return false;
            ref readonly var p = ref answer[i]; ref readonly var q = ref answer[i + 1];
            if (p.EntityId == -1L || q.EntityId == -1L || !EqsRunway.Has(p, Seat) || !EqsRunway.Has(q, Front)) return false;
            var a = new Vector3(p.PositionX, p.PositionY, p.PositionZ);
            var b = new Vector3(q.PositionX, q.PositionY, q.PositionZ);
            var step = new Vector2(b.X - a.X, b.Y - a.Y);
            if (MathF.Abs(step.Length() - BenchSeats.FrontM) > 0.05f) return false;   // the halves of two different seats
            seat = a; front = b;
            return true;
        }
    }

    /// <summary>⭐ <c>CE-13406</c> — every seat place of the terrain's benches within the search radius of the anchor, nearest first, each as its pair (<see cref="EqsBench"/>). No terrain, no bench ⇒ empty. No allocation.</summary>
    public sealed class BenchSeatsGenerator : IEqsGenerator
    {
        public byte AnchorSlot { get; set; }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return -1;
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return 0;
            var world = repo.GetSingletonManaged<TerrainWorld>()!;
            var pois = world.Pois;
            var from = new Vector2(anchor.X, anchor.Y);
            float radius2 = sensor.SearchRadius * sensor.SearchRadius;
            const short Meaningful = EqsBench.Seat | EqsBench.Front;
            int n = 0;
            float lastD = -1f; int lastPoi = -1, lastSeat = -1;
            while (n + 2 <= candidates.Length)
            {
                float bestD = float.MaxValue; int bestPoi = -1, bestSeat = -1;
                for (int i = 0; i < pois.Count; i++)
                {
                    int places = BenchSeats.Count(pois[i]);
                    for (int k = 0; k < places; k++)
                    {
                        float d = Vector2.DistanceSquared(BenchSeats.Place(pois[i], k), from);
                        if (d > radius2 || d >= bestD) continue;
                        if (d < lastD || (d == lastD && (i < lastPoi || (i == lastPoi && k <= lastSeat)))) continue;   // already answered
                        bestD = d; bestPoi = i; bestSeat = k;
                    }
                }
                if (bestPoi < 0) break;
                var place = BenchSeats.Place(pois[bestPoi], bestSeat);
                var front = BenchSeats.Front(pois[bestPoi], bestSeat);
                candidates[n] = EqsRunway.Result(new Vector3(place, world.GroundHeightAt(place.X, place.Y)), EqsBench.Seat, Meaningful, -n);
                candidates[n + 1] = EqsRunway.Result(new Vector3(front, world.GroundHeightAt(front.X, front.Y)), EqsBench.Front, Meaningful, -(n + 1));
                n += 2;
                lastD = bestD; lastPoi = bestPoi; lastSeat = bestSeat;
            }
            return n;
        }
    }

    /// <summary>⭐ <c>CE-13406</c> — WHERE CAN I SIT: the reachable bench seats near the asker, nearest first, each as its pair (<see cref="EqsBench.TryReadSeat"/>); at most 12. ⛔ No distance SCORE: it would sort the two halves apart.</summary>
    [EqsTemplate(AssetId)]
    public static class FindBenchSeats
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e13f0b1";
        public const uint BlueprintId = 0xAD3966A5u;   // EqsTemplateRegistry.BlueprintIdOf(AssetId), pinned by BenchSeatsGeneratorTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new BenchSeatsGenerator(),
            FilterExpensive = new IEqsTest[] { new NavmeshReachableTest() },
            MaxCandidates   = 24,
        };
    }
}

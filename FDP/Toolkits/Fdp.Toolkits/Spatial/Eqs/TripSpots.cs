using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>⭐ <c>CE-13444</c> S-1 — what kinds of place a trip may end at (a set).</summary>
    [Flags]
    public enum TripSpotKinds : byte
    {
        None = 0,
        /// <summary>A place people go to: a café, a shop, a cinema (<see cref="SpotKind.Venue"/>).</summary>
        Venue = 1,
        /// <summary>The front door of a building people can enter (<see cref="SpotKind.BuildingEntrance"/>; every map has them, its points of interest need not).</summary>
        Entrance = 2,
        /// <summary>A point on a road: the last resort, answered only when no spot of the other kinds asked for is there.</summary>
        Road = 4,
    }

    /// <summary>⭐ <c>CE-13444</c> S-1 — one place a trip may end at: <see cref="At"/> where the person goes, <see cref="Kerb"/> the road point nearest to it, where a car stops for it, in the lanes of its own side of the street.</summary>
    public readonly record struct TripSpot(TripSpotKinds Kind, Vector2 At, Vector2 Kerb);

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> S-1 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md T-5, §8; DESIGN_City_Pattern_Of_Life.md PL-1: spots are FOUND from the map, never authored) — <b>where to go</b>: places of
    /// the asked kinds whose distance from a point is in a band, each with the road point a car stops at. THE one search: a brain asks it through EQS (<see cref="FindTripSpots"/>), the node that owns the
    /// terrain calls <see cref="Find"/> itself (the household trips' generator).
    /// <para>⭐ The order is a draw by <c>seed</c>, not by distance: two askers at one corner go different ways, and the same seed gives the same answer on every node and at any thread count. ⛔ A place with no
    /// road within <see cref="KerbMetres"/> is left out: no car reaches it.</para>
    /// </summary>
    public static class TripSpots
    {
        /// <summary>How far from a road a place may be (m), and how finely a road is walked for its nearest point (m).</summary>
        public const float KerbMetres = 60f, RoadSpacing = 5f;
        /// <summary>How far before a front door a person stands (m).</summary>
        public const float DoorstepMetres = 1f;

        /// <summary>Up to <paramref name="into"/>'s length of them; returns how many. Allocation-free.</summary>
        public static int Find(TerrainWorld? world, in global::CarKinem.Road.RoadNetworkBlob roads, Vector2 from, float nearest, float farthest, TripSpotKinds kinds, uint seed, Span<TripSpot> into)
        {
            if (into.Length == 0 || farthest <= 0f || !roads.Segments.IsCreated || roads.Segments.Length == 0) return 0;
            Span<uint> order = stackalloc uint[into.Length];
            int n = 0;
            if (world != null && (kinds & TripSpotKinds.Venue) != 0)
                for (int i = 0; i < world.Pois.Count; i++)
                    if (ActivitySpots.KindOf(world.Pois[i]) == SpotKind.Venue)
                        Offer(in roads, TripSpotKinds.Venue, world.Pois[i].Entrance ?? world.Pois[i].At, from, nearest, farthest, Draw(seed, (uint)i), into, order, ref n);
            if (world != null && (kinds & TripSpotKinds.Entrance) != 0)
                for (int i = 0; i < world.Doors.Count; i++)
                {
                    var door = world.Doors[i];
                    float d = Vector2.Distance(door.Center, from);
                    if (d < nearest - DoorstepMetres || d > farthest + DoorstepMetres || world.DoorKindOf(i) == TerrainDoorKind.Garage) continue;   // ⭐ cheap first
                    if (!EnterableDoorGenerator.TryInside(world, door, DoorstepMetres, out var inside)) continue;   // an inner door, an upper storey, a solid block
                    Offer(in roads, TripSpotKinds.Entrance, door.Center * 2f - inside, from, nearest, farthest, Draw(seed, 0x10000u + (uint)i), into, order, ref n);
                }
            if (n == 0 && (kinds & TripSpotKinds.Road) != 0)
                for (int s = 0; s < roads.Segments.Length; s++)
                {
                    ref readonly var seg = ref roads.Segments[s];
                    int steps = RoadWalk.Steps(seg.Length, 25f);
                    for (int k = 0; k <= steps; k++)
                    {
                        var p = RoadWalk.At(in seg, (float)k / steps);
                        float d = Vector2.Distance(p, from);
                        if (d >= nearest && d <= farthest) Insert(new TripSpot(TripSpotKinds.Road, p, p), Draw(seed, 0x1000000u + (uint)(s * 64 + k)), into, order, ref n);
                    }
                }
            return n;
        }

        /// <summary>The point of the road graph nearest to <paramref name="at"/> within <paramref name="within"/> metres.</summary>
        public static bool TryKerb(in global::CarKinem.Road.RoadNetworkBlob roads, Vector2 at, float within, out Vector2 kerb) => TryKerb(in roads, at, within, out kerb, out _);

        /// <summary>How far beyond the edge of the road a person waits for a car (m).</summary>
        public const float BesideRoadMetres = 1.2f;

        /// <summary>⭐ Where he waits for a car: beside the road at <paramref name="kerb"/>, on his own side of it, clear of its lanes. 📐 A fixed distance from the middle line stood people IN the outer lane of a four-lane street
        /// (<c>lc-showcase-taxi</c>): the cars queued behind them and the whole town went round another way.</summary>
        public static Vector2 WaitingPlace(Vector2 at, Vector2 kerb, float halfWidth)
        {
            var away = at - kerb;
            away = away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : Vector2.UnitY;
            return kerb + away * (halfWidth + BesideRoadMetres);
        }

        /// <summary>⭐ The point of the road where a car stops for somebody at <paramref name="at"/>: at HIS kerb, so it comes up that side of the street and he crosses nothing. 📐 From a point on the middle line it stopped on the
        /// quicker side, and a fare walked over four lanes of traffic to his taxi (<c>lc-showcase-taxi</c>).</summary>
        public static Vector2 KerbSide(Vector2 at, Vector2 kerb, float halfWidth)
        {
            var away = at - kerb;
            return away.LengthSquared() > 0.01f ? kerb + Vector2.Normalize(away) * (halfWidth * 0.75f) : kerb;
        }

        /// <summary>As <see cref="TryKerb(in global::CarKinem.Road.RoadNetworkBlob, Vector2, float, out Vector2)"/>, and half the width of the road there (all its lanes; m).</summary>
        public static bool TryKerb(in global::CarKinem.Road.RoadNetworkBlob roads, Vector2 at, float within, out Vector2 kerb, out float halfWidth)
        {
            kerb = default; halfWidth = 0f;
            float best = within * within;
            bool found = false;
            for (int s = 0; roads.Segments.IsCreated && s < roads.Segments.Length; s++)
            {
                ref readonly var seg = ref roads.Segments[s];
                RoadWalk.Box(in seg, out var min, out var max);
                if (Vector2.DistanceSquared(Vector2.Clamp(at, min, max), at) > best) continue;
                int steps = RoadWalk.Steps(seg.Length, RoadSpacing);
                for (int k = 0; k <= steps; k++)
                {
                    var p = RoadWalk.At(in seg, (float)k / steps);
                    float d2 = Vector2.DistanceSquared(p, at);
                    if (d2 > best || found && d2 == best) continue;
                    best = d2; kerb = p; found = true;
                    halfWidth = seg.LaneWidth * System.Math.Max(1, seg.LaneCount) * 0.5f;
                }
            }
            return found;
        }

        private static void Offer(in global::CarKinem.Road.RoadNetworkBlob roads, TripSpotKinds kind, Vector2 at, Vector2 from, float nearest, float farthest, uint draw, Span<TripSpot> into, Span<uint> order, ref int n)
        {
            float d = Vector2.Distance(at, from);
            if (d < nearest || d > farthest || n == into.Length && draw >= order[n - 1]) return;   // ⭐ the road is looked up only for one that would be kept
            if (TryKerb(in roads, at, KerbMetres, out var kerb, out float half)) Insert(new TripSpot(kind, at, KerbSide(at, kerb, half)), draw, into, order, ref n);
        }

        private static void Insert(TripSpot spot, uint draw, Span<TripSpot> into, Span<uint> order, ref int n)
        {
            if (n == into.Length && draw >= order[n - 1]) return;
            int at = n < into.Length ? n++ : n - 1;
            while (at > 0 && order[at - 1] > draw) { order[at] = order[at - 1]; into[at] = into[at - 1]; at--; }
            order[at] = draw; into[at] = spot;
        }

        /// <summary>A place's number in the draw: a mix of the seed and the place's own index.</summary>
        private static uint Draw(uint seed, uint index)
        {
            uint h = seed * 0x9E3779B1u ^ (index + 1u) * 0x85EBCA77u;
            h ^= h >> 15; h *= 0xC2B2AE3Du; h ^= h >> 13; h *= 0x27D4EB2Fu;
            return h ^ h >> 16;
        }
    }

    /// <summary>⭐ <c>CE-13444</c> S-1 — how a <see cref="TripSpot"/> travels in an EQS answer: TWO ADJACENT results, the place (its kind in the flags) then its kerb (as <see cref="EqsBench"/>'s pairs).</summary>
    public static class EqsTripSpot
    {
        public const short Venue = 1 << 9, Entrance = 1 << 10, Road = 1 << 11, Kerb = 1 << 12, Start = 1 << 13, Wait = 1 << 14;
        private const short Meaningful = Venue | Entrance | Road | Kerb | Start | Wait;

        /// <summary>⭐ The road point where the trip STARTS (where a car picks the asker up): the answer's last two results, with the place beside the road where he waits for it. False when no road is within <see cref="TripSpots.KerbMetres"/> of him.</summary>
        public static bool TryStart(ReadOnlySpan<EqsResult> answer, out Vector3 kerb, out Vector3 wait)
        {
            kerb = wait = default;
            for (int i = answer.Length - 2; i >= 0; i--)
            {
                ref readonly var r = ref answer[i];
                ref readonly var w = ref answer[i + 1];
                if (r.EntityId == -1L || !EqsRunway.Has(r, Start) || w.EntityId == -1L || !EqsRunway.Has(w, Wait)) continue;
                kerb = new Vector3(r.PositionX, r.PositionY, r.PositionZ); wait = new Vector3(w.PositionX, w.PositionY, w.PositionZ);
                return true;
            }
            return false;
        }

        /// <summary>The spot at <paramref name="i"/> and <paramref name="i"/> + 1 of an answer; false when these two are not one.</summary>
        public static bool TryRead(ReadOnlySpan<EqsResult> answer, int i, out TripSpotKinds kind, out Vector3 at, out Vector3 kerb)
        {
            kind = default; at = kerb = default;
            if (i < 0 || i + 1 >= answer.Length) return false;
            ref readonly var p = ref answer[i]; ref readonly var q = ref answer[i + 1];
            if (p.EntityId == -1L || q.EntityId == -1L || !EqsRunway.Has(q, Kerb) || p.Score - q.Score != 1f) return false;
            kind = EqsRunway.Has(p, Venue) ? TripSpotKinds.Venue : EqsRunway.Has(p, Entrance) ? TripSpotKinds.Entrance : EqsRunway.Has(p, Road) ? TripSpotKinds.Road : TripSpotKinds.None;
            if (kind == TripSpotKinds.None) return false;
            at = new Vector3(p.PositionX, p.PositionY, p.PositionZ); kerb = new Vector3(q.PositionX, q.PositionY, q.PositionZ);
            return true;
        }

        internal static void WriteStart(Vector2 kerb, Vector2 wait, TerrainWorld? world, int n, Span<EqsResult> into)
        {
            into[n] = EqsRunway.Result(new Vector3(kerb, world?.GroundHeightAt(kerb.X, kerb.Y) ?? 0f), Start, Meaningful, -n);
            into[n + 1] = EqsRunway.Result(new Vector3(wait, world?.GroundHeightAt(wait.X, wait.Y) ?? 0f), Wait, Meaningful, -(n + 1));
        }

        internal static void Write(in TripSpot spot, TerrainWorld? world, int n, Span<EqsResult> into)
        {
            float Z(Vector2 p) => world?.GroundHeightAt(p.X, p.Y) ?? 0f;
            short flag = spot.Kind == TripSpotKinds.Venue ? Venue : spot.Kind == TripSpotKinds.Entrance ? Entrance : Road;
            into[n] = EqsRunway.Result(new Vector3(spot.At, Z(spot.At)), flag, Meaningful, -n);
            into[n + 1] = EqsRunway.Result(new Vector3(spot.Kerb, Z(spot.Kerb)), Kerb, Meaningful, -(n + 1));
        }
    }

    /// <summary>⭐ <c>CE-13444</c> S-1 — <see cref="TripSpots.Find"/> as an EQS answer. Slot <see cref="AnchorSlot"/> (or the ask's point) = where the trip starts; <see cref="EqsSensor.SearchRadius"/> the far end of
    /// the band, <see cref="EqsSensor.KeepOutRadius"/> the near one. The draw is seeded by who asks and when.</summary>
    public sealed class TripSpotsGenerator : IEqsGenerator
    {
        public byte AnchorSlot { get; set; } = 1;
        public TripSpotKinds Kinds { get; set; } = TripSpotKinds.Venue | TripSpotKinds.Entrance | TripSpotKinds.Road;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length < 4) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return -1;
            var holder = RoadWalk.HolderOf(view);
            if (holder == null) return 0;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            var asker = EqsContext.Self(view, observer, sensor);
            uint seed = unchecked((uint)(asker.IsNull ? observer.Index : asker.Index) * 2654435761u ^ (uint)(int)view.Time);
            Span<TripSpot> spots = stackalloc TripSpot[candidates.Length / 2 - 1];   // ⭐ the last pair is the start's own
            using var lease = holder.Borrow();
            int n = TripSpots.Find(world, lease.Value, new Vector2(anchor.X, anchor.Y), sensor.KeepOutRadius, sensor.SearchRadius, Kinds, seed, spots);
            for (int i = 0; i < n; i++) EqsTripSpot.Write(in spots[i], world, i * 2, candidates);
            n *= 2;
            var at = new Vector2(anchor.X, anchor.Y);
            if (TripSpots.TryKerb(lease.Value, at, TripSpots.KerbMetres, out var start, out float half)) { EqsTripSpot.WriteStart(TripSpots.KerbSide(at, start, half), TripSpots.WaitingPlace(at, start, half), world, n, candidates); n += 2; }
            return n;
        }
    }

    /// <summary>⭐⭐ <c>CE-13444</c> S-1 — WHERE SHALL I GO: up to 7 places (a café, a front door; a road point when there is none) in the band round the trip's start, in a drawn order, each as its pair
    /// (<see cref="EqsTripSpot.TryRead"/>), then the road point where the trip starts and where he waits beside it (<see cref="EqsTripSpot.TryStart"/>). ⛔ No distance score: the draw IS the order.</summary>
    [EqsTemplate(AssetId)]
    public static class FindTripSpots
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e134441";
        public const uint BlueprintId = 0xD6A6E3E9u;   // EqsTemplateRegistry.BlueprintIdOf(AssetId), pinned by TripSpotsTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new TripSpotsGenerator(),
            MaxCandidates = 16,
        };
    }
}

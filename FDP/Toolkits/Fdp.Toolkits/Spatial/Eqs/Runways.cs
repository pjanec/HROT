using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13134</c> (AF-17; 📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16b) — how a runway travels in an EQS answer. A runway is TWO ADJACENT results, its thresholds in canonical order
    /// (<see cref="First"/>, then <see cref="Second"/>): the pair names it (AF-18) and its length is their distance. A parking spot says whose end's pad it stands on (<see cref="SpotOfFirst"/> / <see cref="SpotOfSecond"/>).
    /// The brain reads an answer through <see cref="TryReadPair"/>: a pair a filter split is no runway.
    /// </summary>
    public static class EqsRunway
    {
        public const short First = 1 << 9, Second = 1 << 10, SpotOfFirst = 1 << 11, SpotOfSecond = 1 << 12;

        /// <summary>The runway at <paramref name="i"/> and <paramref name="i"/> + 1 of an answer; false when these two are not one.</summary>
        public static bool TryReadPair(ReadOnlySpan<EqsResult> answer, int i, out Vector3 a, out Vector3 b)
        {
            a = b = default;
            if (i < 0 || i + 1 >= answer.Length) return false;
            ref readonly var p = ref answer[i]; ref readonly var q = ref answer[i + 1];
            if (p.EntityId == -1L || q.EntityId == -1L || !Has(p, First) || !Has(q, Second)) return false;
            if (p.Score - q.Score != 1f) return false;   // the two halves of two different runways
            a = new Vector3(p.PositionX, p.PositionY, p.PositionZ); b = new Vector3(q.PositionX, q.PositionY, q.PositionZ);
            return true;
        }

        public static bool Has(in EqsResult r, short flag) => (r.FlagsMeaningful & flag) != 0 && (r.Flags & flag) != 0;

        internal static EqsResult Result(Vector3 p, short flag, short meaningful, float score)
            => new() { EntityId = 0, PositionX = p.X, PositionY = p.Y, PositionZ = p.Z, Flags = flag, FlagsMeaningful = meaningful, Score = score };

        /// <summary>The runways' table of the solving node (null = no terrain).</summary>
        /// <summary>The runways of the solving node (null = no terrain). ⭐⭐ <c>CE-14008</c> (§21) — the terrain's PLUS this view's FRAMED ones (a carrier's deck), posed where their ships are now, so <c>FindRunways</c> and the claim find a deck with no change of their own.</summary>
        internal static IReadOnlyList<TerrainRunway>? Table(ISimulationView view)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return null;
            var world = repo.GetSingletonManaged<TerrainWorld>()!;
            return DoorStates.Of(view, world).Frames is { } frames ? frames.RunwaysWith(world.Runways) : world.Runways;
        }

        internal static Vector2 Flat(Vector3 v) => new(v.X, v.Y);

        /// <summary>The <paramref name="rank"/>-th nearest runway to <paramref name="from"/> (by its nearer threshold; the table's order breaks a tie), −1 when none is left in <paramref name="radius"/>. A map has a handful.</summary>
        internal static int Nearest(IReadOnlyList<TerrainRunway> table, Vector2 from, float radius, int rank)
        {
            for (int i = 0; i < table.Count; i++)
            {
                float d = Distance2(table[i], from);
                if (d > radius * radius) continue;
                int before = 0;
                for (int k = 0; k < table.Count; k++) { float o = Distance2(table[k], from); if (o < d || (o == d && k < i)) before++; }
                if (before == rank) return i;
            }
            return -1;
        }

        private static float Distance2(TerrainRunway r, Vector2 p) => MathF.Min(Vector2.DistanceSquared(Flat(r.A), p), Vector2.DistanceSquared(Flat(r.B), p));
    }

    /// <summary>⭐ <c>CE-13134</c> (AF-17) — the RUNWAY-ENDS generator: every runway of the terrain's table with a threshold in the search radius of the anchor, nearest first, each as its pair (<see cref="EqsRunway"/>).</summary>
    public sealed class RunwayEndsGenerator : IEqsGenerator
    {
        public byte AnchorSlot { get; set; }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return -1;
            var table = EqsRunway.Table(view);
            if (table == null) return 0;
            const short Meaningful = EqsRunway.First | EqsRunway.Second;
            int n = 0;
            for (int rank = 0; n + 2 <= candidates.Length; rank++)
            {
                int i = EqsRunway.Nearest(table, EqsRunway.Flat(anchor), sensor.SearchRadius, rank);
                if (i < 0) break;
                candidates[n] = EqsRunway.Result(table[i].A, EqsRunway.First, Meaningful, -n);
                candidates[n + 1] = EqsRunway.Result(table[i].B, EqsRunway.Second, Meaningful, -(n + 1));
                n += 2;
            }
            return n;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13134</c> (AF-17) — keeps a runway only when it can be used: nothing SOLID (a building, a wall, a tree) stands on its strip. Both thresholds of a closed runway go. ⏳ A cratered strip closes here too once
    /// Structure_Damage S4 records craters on it (CE-13134's stub).
    /// </summary>
    public sealed class RunwayUsableTest : IEqsTest
    {
        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterCheap;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return;
            var world = repo.GetSingletonManaged<TerrainWorld>()!;
            // ⭐⭐ CE-14016 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §22) — the SAME table the generator answered from, so a FRAMED
            //   runway (a carrier's deck) is checked too. ⛔ Before, this looped `world.Runways` — the TERRAIN's list — so a framed runway was
            //   never examined at all and a CLOSED deck strip would still have been answered.
            var table = EqsRunway.Table(view) ?? world.Runways;
            for (int k = 0; k < table.Count; k++)
            {
                var r = table[k];
                bool named = false;
                for (int i = 0; i < candidates.Length && !named; i++) named = candidates[i].EntityId != -1L && IsEndOf(r, candidates[i]);
                if (!named || Usable(world, r)) continue;
                for (int i = 0; i < candidates.Length; i++)
                    if (candidates[i].EntityId != -1L && IsEndOf(r, candidates[i])) candidates[i].EntityId = -1;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14014</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §27) — within <see cref="TerrainRunway.MatchDistance"/>, never by
        /// EXACT FLOAT EQUALITY. ⚠ Equality held only because the generator and this filter read the SAME posed object in the SAME solve; a world
        /// position computed twice from a pose is not a key, and when it failed a CLOSED runway would have read as usable — silently.
        /// ⭐ The same rule its sibling <see cref="TerrainRunway.Matches"/> has always used.
        /// </summary>
        private static bool IsEndOf(TerrainRunway r, in EqsResult c)
        {
            const float d2 = TerrainRunway.MatchDistance * TerrainRunway.MatchDistance;
            var p = new Vector2(c.PositionX, c.PositionY);
            return Vector2.DistanceSquared(p, EqsRunway.Flat(r.A)) <= d2 || Vector2.DistanceSquared(p, EqsRunway.Flat(r.B)) <= d2;
        }

        /// <summary>True when no solid of <paramref name="world"/> that rises above the strip stands on it.</summary>
        public static bool Usable(TerrainWorld world, TerrainRunway r)
        {
            for (int i = 0; i < world.Prisms.Count; i++)
            {
                var p = world.Prisms[i];
                var c = (p.Min + p.Max) * 0.5f; var half = (p.Max - p.Min) * 0.5f;
                var l = r.ToLocal(c);
                // the box's reach along the runway's axes (a separating-axis test on those two axes)
                float x = MathF.Abs(half.X * r.Along.X) + MathF.Abs(half.Y * r.Along.Y), y = MathF.Abs(half.X * r.PadSide.X) + MathF.Abs(half.Y * r.PadSide.Y);
                if (l.X + x < 0f || l.X - x > r.Length || MathF.Abs(l.Y) - y > r.HalfWidth) continue;
                if (p.TopZ > r.HeightAt(c) + 0.3f) return false;
            }
            return true;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13134</c> (AF-17) — the PARKING-SPOTS generator: the spots of the runway named by the context point in slot 1 (one of its thresholds, within 5 m), first end's pad then the second's, outward from the threshold;
    /// with no such point, of every runway in the search radius, nearest first. <see cref="SpotClearTest"/> drops the taken ones.
    /// </summary>
    public sealed class ParkingSpotsGenerator : IEqsGenerator
    {
        public byte AnchorSlot { get; set; }
        public byte RunwaySlot { get; set; } = 1;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (!EqsContext.AnchorPosition(view, observer, sensor, AnchorSlot, out var anchor)) return -1;
            var table = EqsRunway.Table(view);
            if (table == null) return 0;
            int n = 0;
            if (EqsContext.AnchorPosition(view, observer, sensor, RunwaySlot, out var named))
            {
                const float d2 = TerrainRunway.MatchDistance * TerrainRunway.MatchDistance;
                var q = EqsRunway.Flat(named);
                for (int i = 0; i < table.Count; i++)
                {
                    // ⭐⭐ CE-14023 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §23) — a runway with NO SPOTS may not SWALLOW the match.
                    //   A framed runway has none by design (CE-14021: a deck's land-sized pads would hang over her side), and this loop used to
                    //   Emit-then-break on the first threshold within MatchDistance — so a deck lying near a field's threshold would answer
                    //   nothing AND stop the field being considered.
                    if (!HasSpots(table[i])) continue;
                    if (Vector2.DistanceSquared(EqsRunway.Flat(table[i].A), q) <= d2 || Vector2.DistanceSquared(EqsRunway.Flat(table[i].B), q) <= d2) { Emit(table[i], candidates, ref n); break; }
                }
                return n;
            }
            for (int rank = 0; n < candidates.Length; rank++)
            {
                int i = EqsRunway.Nearest(table, EqsRunway.Flat(anchor), sensor.SearchRadius, rank);
                if (i < 0) break;
                if (!HasSpots(table[i])) continue;   // ⭐ CE-14023 — a runway with NO parking does not stop the next one being offered
                Emit(table[i], candidates, ref n);
            }
            return n;
        }

        private static void Emit(TerrainRunway r, Span<EqsResult> candidates, ref int n)
        {
            // ⭐⭐ CE-14013 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §31) — a DECK's parking is the spots she DECLARES, posed where she
            //   lies now. ⛔ She has no pads to fall back on (CE-14021: a land airfield's reach 65 m from the strip, over her side), so this is her
            //   only parking — and it is why FindParkingSpots answers a carrier at all.
            var deck = r.DeckSpots;
            if (deck.Length > 0)
            {
                for (int k = 0; k < deck.Length && n < candidates.Length; k++, n++)
                    candidates[n] = EqsRunway.Result(deck[k], (k & 1) == 0 ? EqsRunway.SpotOfFirst : EqsRunway.SpotOfSecond, EqsRunway.SpotOfFirst | EqsRunway.SpotOfSecond, -n);
                return;
            }
            for (int end = 0; end < 2; end++)
                for (int k = 0; k < r.SpotsPerPad && n < candidates.Length; k++, n++)
                    candidates[n] = EqsRunway.Result(r.Spot(end, k), end == 0 ? EqsRunway.SpotOfFirst : EqsRunway.SpotOfSecond, EqsRunway.SpotOfFirst | EqsRunway.SpotOfSecond, -n);
        }

        /// <summary>⭐ <c>CE-14013</c> — has this runway any parking at all? A deck's declared spots, else its pads. ⭐ <c>CE-14023</c>'s guard asks
        /// THIS, so a runway with parking is never passed over and one without never swallows the match.</summary>
        internal static bool HasSpots(TerrainRunway r) => r.DeckSpots.Length > 0 || r.SpotsPerPad > 0;
    }

    /// <summary>
    /// ⭐ <c>CE-13134</c> (AF-17) — keeps a parking spot only when an aircraft can stand on it: nothing solid (a building, a wall, a lone tree) and no wood within <see cref="ClearMetres"/>, the ground flat, and no other
    /// body on it. The asker is not in its own way. No allocation.
    /// </summary>
    public sealed class SpotClearTest : IEqsTest
    {
        public float ClearMetres { get; set; } = 10f;
        /// <summary>Another body's reference point this close takes the spot: half the pitch of the row.</summary>
        public float BodyMetres { get; set; } = TerrainRunway.SpotPitch * 0.5f;
        /// <summary>A body this far above the spot flies over it.</summary>
        public float OverheadMetres { get; set; } = 8f;
        /// <summary>The steepest the ground may be across a spot (rise ÷ run).</summary>
        public float MaxGradient { get; set; } = 0.03f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo) return;
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            if (world != null)
            {
                for (int k = 0; k < world.Prisms.Count; k++)
                {
                    var prism = world.Prisms[k];
                    for (int i = 0; i < candidates.Length; i++)
                    {
                        ref var c = ref candidates[i];
                        if (c.EntityId == -1L) continue;
                        float dx = MathF.Max(0f, MathF.Max(prism.Min.X - c.PositionX, c.PositionX - prism.Max.X)), dy = MathF.Max(0f, MathF.Max(prism.Min.Y - c.PositionY, c.PositionY - prism.Max.Y));
                        if (dx * dx + dy * dy <= ClearMetres * ClearMetres) c.EntityId = -1;
                    }
                }
                for (int i = 0; i < candidates.Length; i++)
                {
                    ref var c = ref candidates[i];
                    if (c.EntityId != -1L && (Wooded(world, c.PositionX, c.PositionY) || Steep(world, c.PositionX, c.PositionY))) c.EntityId = -1;
                }
            }
            if (!repo.HasSingletonUnmanaged<SpatialGridData>()) return;
            var self = EqsContext.Self(view, observer, sensor);
            ref readonly var grid = ref repo.GetSingletonUnmanagedRO<SpatialGridData>();
            Span<(Entity entity, Vector2 pos)> near = stackalloc (Entity, Vector2)[32];
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                int n = grid.Grid.QueryNeighbors(new Vector2(c.PositionX, c.PositionY), BodyMetres, near);
                for (int k = 0; k < n; k++)
                {
                    var e = near[k].entity;
                    if (e == self || e == observer || !repo.HasComponent<SimTransform>(e)) continue;
                    var at = repo.GetComponentRO<SimTransform>(e).Position;
                    if (at.Z > c.PositionZ + OverheadMetres) continue;
                    float dx = at.X - c.PositionX, dy = at.Y - c.PositionY;
                    if (dx * dx + dy * dy > BodyMetres * BodyMetres) continue;
                    c.EntityId = -1; break;
                }
            }
        }

        private bool Wooded(TerrainWorld w, float x, float y)
        {
            if (w.Woods is not { } density) return false;
            float d = ClearMetres;
            return density.DensityAt(x, y) > 0f || density.DensityAt(x + d, y) > 0f || density.DensityAt(x - d, y) > 0f || density.DensityAt(x, y + d) > 0f || density.DensityAt(x, y - d) > 0f;
        }

        private bool Steep(TerrainWorld w, float x, float y)
        {
            const float d = 6f;
            float most = MaxGradient * 2f * d;
            return MathF.Abs(w.GroundHeightAt(x + d, y) - w.GroundHeightAt(x - d, y)) > most || MathF.Abs(w.GroundHeightAt(x, y + d) - w.GroundHeightAt(x, y - d)) > most;
        }
    }

    /// <summary>⭐ <c>CE-13134</c> (AF-17) — WHICH RUNWAYS ARE THERE: the usable runways near the asker, nearest first, each as its pair of thresholds (<see cref="EqsRunway.TryReadPair"/>); at most 8.</summary>
    [EqsTemplate(AssetId)]
    public static class FindRunways
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e13f0a1";
        public const uint BlueprintId = 0xBD397FD5u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new RunwayEndsGenerator(),
            FilterCheap   = new IEqsTest[] { new RunwayUsableTest() },
            MaxCandidates = 16,
        };
    }

    /// <summary>⭐ <c>CE-13134</c> (AF-17) — WHERE CAN IT PARK: the clear spots of the runway whose threshold is the context point (slot 1), or of the runways near the asker when none is named; at most 16.</summary>
    [EqsTemplate(AssetId)]
    public static class FindParkingSpots
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e13f0a2";
        public const uint BlueprintId = 0xBA397B1Cu;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new ParkingSpotsGenerator(),
            FilterExpensive = new IEqsTest[] { new SpotClearTest() },
            MaxCandidates   = 32,
        };
    }
}

using System.Numerics;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐⭐ <c>CE-5070</c> (📄 docs/DESIGN_Terrain_OSM_Bridges.md §9 P-4, P-7) — the importer's piers: per deck, the input set's EXACT piers (a Point belongs to the deck whose
/// line it stands on), else its COUNT (<c>{"bridge": "&lt;deck key&gt;", "piers": N}</c>), else the shared default (<see cref="PierDefaults"/>) — placed by the ONE rule
/// (<see cref="DeckGeometry.Piers"/>) on the stored ground, kept off what stands under the deck: the GROUND roads and rails (the net's lanes not on a bridge or in a
/// tunnel) and the houses. An exact pier on one is written as given and reported.
/// </summary>
internal static class PierPlan
{
    /// <summary>A Point belongs to a deck when it stands within this much (m) beyond the deck's half-width of its line.</summary>
    public const float MatchSlackM = 3f;

    public static List<(string, IReadOnlyList<DeckGeometry.Pier>)> For(IReadOnlyList<Bridges.Deck> decks, IReadOnlyList<PierFeature> data, double swX, double swY,
                                                                      Func<float, float, float> ground, IReadOnlyList<Corridors.Edge> edges,
                                                                      IReadOnlyList<BuiltBuilding> built, ImportReport rep)
    {
        // the exact piers, each to the nearest deck whose line it stands on (input frame → terrain-local)
        var exact = new Dictionary<string, List<DeckGeometry.PierPlace>>(StringComparer.Ordinal);
        foreach (var f in data)
        {
            if (f.At is not { } at) continue;
            var p = new Vector2((float)(at.X - swX), (float)(at.Y - swY));
            Bridges.Deck? best = null; float bd = float.MaxValue;
            foreach (var d in decks)
            {
                float dist = Distance(d.Line, p);
                if (dist <= d.Width / 2f + MatchSlackM && dist < bd) { bd = dist; best = d; }
            }
            if (best == null) { rep.Warnings.Add($"a pier at ({at.X:0.0}, {at.Y:0.0}) stands on no bridge deck — ignored"); continue; }
            if (!exact.TryGetValue(best.Id, out var l)) exact[best.Id] = l = new List<DeckGeometry.PierPlace>();
            l.Add(new DeckGeometry.PierPlace(p, (float)(f.Across ?? 0), (float)(f.Along ?? 0), f.HeadingDeg is double h ? (float)h : float.NaN));
        }
        var counts = data.Where(f => f.At == null && f.Bridge != null && f.Count != null).GroupBy(f => f.Bridge!, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Last().Count!.Value, StringComparer.Ordinal);
        // what stands under the decks: the ground lanes (roads and rails) and the houses
        var lanes = edges.Where(e => !e.OffGround).SelectMany(e => e.Lanes).ToList();
        var houses = built.Select(b => b.Ring.Select(q => new Vector2((float)q.X, (float)q.Y)).ToArray()).ToList();
        bool Blocked(Vector2[] fp)
        {
            foreach (var lane in lanes)
                for (int i = 0; i + 1 < lane.Shape.Length; i++)
                    for (int c = 0; c < 4; c++)
                        if (SegmentDistance(fp[c], fp[(c + 1) % 4], lane.Shape[i], lane.Shape[i + 1]) < lane.Width / 2f) return true;
            foreach (var ring in houses)
            {
                foreach (var c in fp) if (Inside(ring, c)) return true;
                foreach (var v in ring) if (Inside(fp, v)) return true;
            }
            return false;
        }
        var result = new List<(string, IReadOnlyList<DeckGeometry.Pier>)>(decks.Count);
        foreach (var d in decks)
        {
            var spec = exact.TryGetValue(d.Id, out var ex) ? new DeckGeometry.PierSpec(Exact: ex)
                     : counts.TryGetValue(d.Id, out int n) ? new DeckGeometry.PierSpec(Count: n) : DeckGeometry.PierSpec.Default;
            var onSomething = new List<DeckGeometry.PierPlace>();
            var piers = DeckGeometry.Piers(d.Line, d.Width, d.ZAt, q => ground(q.X, q.Y), spec, Blocked, onSomething);
            foreach (var bad in onSomething)
                rep.Warnings.Add($"{d.Id}: the pier given at ({bad.At.X + swX:0.0}, {bad.At.Y + swY:0.0}) stands on a road, a rail or a house");
            rep.Piers += piers.Count;
            if (piers.Count > 0) result.Add((d.Id, piers));
        }
        return result;
    }

    private static float Distance(Vector2[] line, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++) best = MathF.Min(best, PointSegment(p, line[i], line[i + 1]));
        return best;
    }

    private static float PointSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float l2 = ab.LengthSquared();
        float t = l2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f) : 0f;
        return Vector2.Distance(p, a + ab * t);
    }

    private static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        static float Cross(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;
        float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a), d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
        if ((d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0)) return 0f;   // they cross
        return MathF.Min(MathF.Min(PointSegment(a, c, d), PointSegment(b, c, d)), MathF.Min(PointSegment(c, a, b), PointSegment(d, a, b)));
    }

    private static bool Inside(IReadOnlyList<Vector2> ring, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            if ((ring[i].Y > p.Y) != (ring[j].Y > p.Y) && p.X < (ring[j].X - ring[i].X) * (p.Y - ring[i].Y) / (ring[j].Y - ring[i].Y) + ring[i].X) inside = !inside;
        return inside;
    }
}

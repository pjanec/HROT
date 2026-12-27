using Clipper2Lib;

namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐⭐ <c>CE-13092</c> (NV-7, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the SEA from OSM's <c>natural=coastline</c>: OSM draws the coast as LINES with the
/// LAND on their LEFT, so the sea is assembled, not read. ① the coastline ways are chained end to start (node ids); ② each chain is clipped to the area's
/// rectangle; ③ each piece, followed forward (the sea on its right), is closed along the rectangle's edge CLOCKWISE (the interior on the right) to the next
/// piece's entry, until the ring closes; ④ a closed chain wholly inside is an ISLAND (the land on its left = inside it) and is cut out of the sea. A coast
/// that never crosses the rectangle with islands inside ⇒ the sea is the rectangle minus the islands. The sea's level is 0 m (the import's rule for a <c>sea</c>).
/// </summary>
public static class CoastlineRules
{
    /// <summary>The sea as regions (a counter-clockwise outer ring, its islands as holes), or none when the area has no coastline.</summary>
    public static List<PolyRegion> Sea(OsmModel model, AreaBounds b)
    {
        var chains = Chains(new GeometryAssembler(model).Lines(t => OsmTags.Is(t, "natural", "coastline")));
        var mapped = MappedIslands(model);
        if (chains.Count == 0 && mapped.Count == 0) return new List<PolyRegion>();
        var rect = new RectD(b.MinX, b.MinY, b.MaxX, b.MaxY);
        var pieces = new List<PathD>();
        var islands = new PathsD();
        foreach (var (path, closed) in chains)
        {
            if (closed && Inside(path, b)) { islands.Add(path); continue; }
            foreach (var piece in Polygons.ClipLines(path, b.MinX, b.MinY, b.MaxX, b.MaxY))
                if (piece.Count >= 2) pieces.Add(Snap(piece, b));
        }
        foreach (var ring in mapped) islands.Add(ring);
        var sea = new PathsD();
        if (pieces.Count == 0)
        {
            if (islands.Count == 0) return new List<PolyRegion>();
            sea.Add(Polygons.Rect(b.MinX, b.MinY, b.MaxX, b.MaxY));
        }
        else foreach (var ring in Close(pieces, b)) sea.Add(Polygons.Ccw(new PathD(ring)));   // each closed ring IS sea: an outer, whatever way it was walked
        if (islands.Count > 0) sea = Clipper.Difference(sea, islands, FillRule.NonZero, 2);
        // ⚠ the difference gives each island back as a HOLE ring (the other orientation): outers (positive area) are the sea, holes go into the outer holding them
        var result = new List<PolyRegion>();
        var holes = new List<PathD>();
        foreach (var ring in sea)
        {
            if (ring.Count < 3 || Polygons.Area(ring) <= 1.0) continue;
            if (Polygons.SignedArea(ring) > 0) result.Add(new PolyRegion(new PathD(ring)));
            else holes.Add(Polygons.Ccw(new PathD(ring)));
        }
        foreach (var h in holes)
            foreach (var r in result)
                if (Polygons.Contains(r.Outer, h[0].x, h[0].y)) { r.Holes.Add(h); break; }
        return result;
    }

    /// <summary>⭐ CE-5502 — islands mapped as areas (<c>place=island|islet</c>), not as coastline: Peleliu's outline is such a multipolygon of 34 untagged ways.</summary>
    private static List<PathD> MappedIslands(OsmModel model)
        => new GeometryAssembler(model).Areas(t => (OsmTags.Is(t, "place", "island") || OsmTags.Is(t, "place", "islet")) && !OsmTags.Is(t, "natural", "coastline"))
                                       .SelectMany(a => a.Regions).Select(r => Polygons.Ccw(new PathD(r.Outer))).ToList();

    /// <summary>⭐ CE-5502 — every island's outline: the closed coastline chains and the mapped island areas. An open chain (a mainland coast) is not one.</summary>
    public static List<PathD> Islands(OsmModel model)
    {
        var rings = Chains(new GeometryAssembler(model).Lines(t => OsmTags.Is(t, "natural", "coastline"))).Where(c => c.Closed).Select(c => Polygons.Ccw(c.Path)).ToList();
        rings.AddRange(MappedIslands(model));
        return rings;
    }

    /// <summary>The coastline ways chained end to start (a way whose first node is another's last continues it); each chain and whether it closed.</summary>
    internal static List<(PathD Path, bool Closed)> Chains(IEnumerable<LineShape> lines)
    {
        var open = lines.Select(l => (Pts: new List<PointD>(l.Points), First: l.NodeIds[0], Last: l.NodeIds[^1])).ToList();
        var result = new List<(PathD, bool)>();
        while (open.Count > 0)
        {
            var cur = open[0]; open.RemoveAt(0);
            bool grew = true;
            while (grew && cur.First != cur.Last)
            {
                grew = false;
                for (int i = 0; i < open.Count; i++)
                {
                    var o = open[i];
                    if (o.First == cur.Last) { cur.Pts.AddRange(o.Pts.Skip(1)); cur.Last = o.Last; open.RemoveAt(i); grew = true; break; }
                    if (o.Last == cur.First) { o.Pts.AddRange(cur.Pts.Skip(1)); cur = (o.Pts, o.First, cur.Last); open.RemoveAt(i); grew = true; break; }
                }
            }
            result.Add((new PathD(cur.Pts), cur.First == cur.Last));
        }
        return result;
    }

    private static bool Inside(PathD p, AreaBounds b) => p.All(q => q.x > b.MinX && q.x < b.MaxX && q.y > b.MinY && q.y < b.MaxY);

    /// <summary>A piece's ends on the rectangle's edge (a chain that stops inside — a cut extract — is carried to its nearest edge).</summary>
    private static PathD Snap(PathD piece, AreaBounds b)
    {
        var p = new PathD(piece);
        p[0] = ToEdge(p[0], b); p[^1] = ToEdge(p[^1], b);
        return p;
    }

    private static PointD ToEdge(PointD q, AreaBounds b)
    {
        double dl = q.x - b.MinX, dr = b.MaxX - q.x, db = q.y - b.MinY, dt = b.MaxY - q.y;
        double m = Math.Min(Math.Min(dl, dr), Math.Min(db, dt));
        if (m == dl) return new PointD(b.MinX, q.y);
        if (m == dr) return new PointD(b.MaxX, q.y);
        if (m == db) return new PointD(q.x, b.MinY);
        return new PointD(q.x, b.MaxY);
    }

    /// <summary>Where a point on the edge lies along it, walked CLOCKWISE from the north-west corner (top, right, bottom, left).</summary>
    private static double Along(PointD q, AreaBounds b)
    {
        double w = b.MaxX - b.MinX, h = b.MaxY - b.MinY;
        double dl = Math.Abs(q.x - b.MinX), dr = Math.Abs(b.MaxX - q.x), db = Math.Abs(q.y - b.MinY), dt = Math.Abs(b.MaxY - q.y);
        double m = Math.Min(Math.Min(dl, dr), Math.Min(db, dt));
        if (m == dt) return q.x - b.MinX;                           // top: west → east
        if (m == dr) return w + (b.MaxY - q.y);                     // right: north → south
        if (m == db) return w + h + (b.MaxX - q.x);                 // bottom: east → west
        return 2 * w + h + (q.y - b.MinY);                          // left: south → north
    }

    /// <summary>The corners met walking clockwise from <paramref name="from"/> to <paramref name="to"/> (positions along the edge).</summary>
    private static IEnumerable<PointD> CornersBetween(double from, double to, AreaBounds b)
    {
        double w = b.MaxX - b.MinX, h = b.MaxY - b.MinY, per = 2 * (w + h);
        var corners = new[] { (w, new PointD(b.MaxX, b.MaxY)), (w + h, new PointD(b.MaxX, b.MinY)), (2 * w + h, new PointD(b.MinX, b.MinY)), (per, new PointD(b.MinX, b.MaxY)) };
        double span = ((to - from) % per + per) % per;
        foreach (var (at, c) in corners.Concat(corners.Select(x => (x.Item1 + per, x.Item2))).OrderBy(x => x.Item1))
        {
            double d = at - from;
            if (d > 1e-9 && d < span - 1e-9) yield return c;
        }
    }

    /// <summary>The sea's rings: each piece forward (the sea on its right), then the edge clockwise to the next piece's entry, until the ring closes.</summary>
    private static PathsD Close(List<PathD> pieces, AreaBounds b)
    {
        double per = 2 * ((b.MaxX - b.MinX) + (b.MaxY - b.MinY));
        var entry = pieces.Select(p => Along(p[0], b)).ToArray();
        var used = new bool[pieces.Count];
        var rings = new PathsD();
        for (int start = 0; start < pieces.Count; start++)
        {
            if (used[start]) continue;
            var ring = new PathD();
            int cur = start;
            for (int guard = 0; guard <= pieces.Count; guard++)
            {
                used[cur] = true;
                ring.AddRange(pieces[cur]);
                double exit = Along(pieces[cur][^1], b);
                // the next entry met walking clockwise from this exit (the start piece closes the ring)
                int next = -1; double best = double.MaxValue;
                for (int k = 0; k < pieces.Count; k++)
                {
                    if (used[k] && k != start) continue;
                    double d = ((entry[k] - exit) % per + per) % per;
                    if (d < best) { best = d; next = k; }
                }
                if (next < 0) break;
                ring.AddRange(CornersBetween(exit, entry[next], b));
                if (next == start) break;
                cur = next;
            }
            if (ring.Count >= 3) rings.Add(ring);
        }
        return rings;
    }
}

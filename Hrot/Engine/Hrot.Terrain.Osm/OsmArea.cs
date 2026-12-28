using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐ <c>CE-5515</c> (DESIGN_Terrain_From_OSM §15) — what the author picked: ONE box, and optionally 1 m insets inside it. 🔒 No inset ⇒ <see cref="IsDense"/>: the box IS the
/// terrain, all of it at 1 m — exactly today's path (user `2026-12-28`: <i>"we should still support the case where there is no big terrain surrounding some inset"</i>). With
/// insets the box is the COARSE area at <see cref="OuterCellM"/> (R-5084: 20 m by default) and each inset is 1 m with a <see cref="OsmAreaRules.RingM"/> ring.
/// </summary>
public sealed record OsmArea(GeoBox Outer, IReadOnlyList<OsmInsetBox> Insets, double OuterCellM = OsmArea.DefaultOuterCellM)
{
    /// <summary>R-5084 — the coarse area's height cell (m) by default; 10 and 50 are offered.</summary>
    public const double DefaultOuterCellM = 20;
    public static readonly double[] OuterCells = { 10, 20, 50 };

    /// <summary>One box alone — today's dense 1 m terrain.</summary>
    public static OsmArea Dense(GeoBox box) => new(box, Array.Empty<OsmInsetBox>());

    /// <summary>No inset: the one box is the terrain at 1 m.</summary>
    public bool IsDense => Insets.Count == 0;
}

/// <summary>A 1 m inset of an <see cref="OsmArea"/>: its name (the layout's inset name, a folder name) and its box.</summary>
public sealed record OsmInsetBox(string Name, GeoBox Box);

/// <summary>A rule's verdict on an area: <see cref="AreaSeverity.Hard"/> = the terrain could not hold it (the wizard greys Next, the pipeline refuses);
/// <see cref="AreaSeverity.Recommendation"/> = over a recommended size (shown amber, the import still runs — R-5082).</summary>
public enum AreaSeverity { Hard, Recommendation }

/// <summary>One finding: how bad, which box (<c>null</c> = the area itself, else the inset's name), and the sentence shown. <paramref name="Short"/> = the few words a list row
/// has room for (null = <paramref name="Text"/> is short enough); <paramref name="Other"/> = the second inset of a pair finding (too close / overlapping), for Merge.</summary>
public sealed record AreaFinding(AreaSeverity Severity, string? Who, string Text, string? Short = null, string? Other = null);

/// <summary>
/// ⭐ <c>CE-5515</c> (DESIGN_Terrain_From_OSM §15.4, R-5082) — the rules an <see cref="OsmArea"/> is checked by, live in the wizard and again by the pipeline. The HARD rules
/// are the layout format's own (<see cref="InputSetChecks"/>: inside the outer with the ring, a gap of 2 × ring, <see cref="InputSetChecks.MaxPosts"/> per grid), so the
/// wizard cannot allow a layout the import refuses; the size rules are RECOMMENDATIONS (amber, never a refusal).
/// </summary>
public static class OsmAreaRules
{
    /// <summary>The ring round every inset (m) — every layout producer's (the synth presets, the archipelago).</summary>
    public const double RingM = 100;
    /// <summary>R-5082 — the recommended largest side of a 1 m box (an inset, or a dense terrain), and of the coarse area (m).</summary>
    public const double RecommendedInsetSideM = 6000, RecommendedAreaSideM = 40000;
    /// <summary>The smallest side any box may have (m).</summary>
    public const double MinSideM = 20;

    /// <summary>Every finding for <paramref name="area"/>, the area's own first, then each inset's in order. Empty = nothing to say.</summary>
    public static List<AreaFinding> Check(OsmArea area)
    {
        var found = new List<AreaFinding>();
        if (AreaFrame.Validate(area.Outer) is string bad) { found.Add(new(AreaSeverity.Hard, null, bad)); return found; }
        var outer = AreaFrame.FromBox(area.Outer);
        if (outer.Width < MinSideM || outer.Height < MinSideM)
            found.Add(new(AreaSeverity.Hard, null, $"the area is {outer.Width:0} × {outer.Height:0} m — too small to be a terrain"));
        if (area.IsDense)
        {
            // one box alone: all of it at 1 m (today's terrain)
            if (Posts(outer.Width, outer.Height, 1) > InputSetChecks.MaxPosts)
                found.Add(new(AreaSeverity.Hard, null, $"the area is {Km(outer.Width)} × {Km(outer.Height)} km at 1 m — more than {InputSetChecks.MaxPosts / (1024 * 1024)} M posts; make it smaller or add insets"));
            else if (outer.Width > RecommendedInsetSideM + 0.5 || outer.Height > RecommendedInsetSideM + 0.5)
                found.Add(new(AreaSeverity.Recommendation, null, $"over {Km(RecommendedInsetSideM)} × {Km(RecommendedInsetSideM)} km at 1 m"));
            return found;
        }
        if (!(area.OuterCellM > 0)) found.Add(new(AreaSeverity.Hard, null, "the coarse cell must be positive"));
        else if (Posts(outer.Width, outer.Height, area.OuterCellM) > InputSetChecks.MaxPosts)
            found.Add(new(AreaSeverity.Hard, null, $"the coarse area at {area.OuterCellM:0} m is more than {InputSetChecks.MaxPosts / (1024 * 1024)} M posts; use a coarser cell"));
        if (outer.Width > RecommendedAreaSideM + 0.5 || outer.Height > RecommendedAreaSideM + 0.5)
            found.Add(new(AreaSeverity.Recommendation, null, $"over {Km(RecommendedAreaSideM)} × {Km(RecommendedAreaSideM)} km"));

        var boxes = new List<(string Name, double MinX, double MinY, double MaxX, double MaxY)>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var inset in area.Insets)
        {
            string who = inset.Name;
            if (string.IsNullOrWhiteSpace(inset.Name)) { found.Add(new(AreaSeverity.Hard, who, "an inset has no name", "no name")); who = "?"; }
            else
            {
                if (!TerrainName.IsValid(inset.Name)) found.Add(new(AreaSeverity.Hard, who, TerrainName.InsetRefusal, "not a folder name"));   // it becomes a folder of the set
                if (!names.Add(inset.Name)) found.Add(new(AreaSeverity.Hard, who, "two insets have this name", "duplicate name"));
            }
            if (AreaFrame.Validate(inset.Box) is string ib) { found.Add(new(AreaSeverity.Hard, who, ib)); continue; }
            var b = InFrame(outer.Frame, inset.Box);
            double w = b.MaxX - b.MinX, h = b.MaxY - b.MinY;
            if (w < MinSideM || h < MinSideM) found.Add(new(AreaSeverity.Hard, who, "too small to be an inset", "too small"));
            if (b.MinX < outer.MinX || b.MinY < outer.MinY || b.MaxX > outer.MaxX || b.MaxY > outer.MaxY)
                found.Add(new(AreaSeverity.Hard, who, "outside the area"));
            else if (b.MinX - RingM < outer.MinX || b.MinY - RingM < outer.MinY || b.MaxX + RingM > outer.MaxX || b.MaxY + RingM > outer.MaxY)
                found.Add(new(AreaSeverity.Hard, who, $"its {RingM:0} m ring leaves the area — move it {RingM:0} m in from the edge", "ring leaves the area"));
            if (Posts(w + 2 * RingM, h + 2 * RingM, 1) > InputSetChecks.MaxPosts)
                found.Add(new(AreaSeverity.Hard, who, $"{Km(w)} × {Km(h)} km at 1 m is more than {InputSetChecks.MaxPosts / (1024 * 1024)} M posts", "too large for 1 m"));
            else if (w > RecommendedInsetSideM + 0.5 || h > RecommendedInsetSideM + 0.5)
                found.Add(new(AreaSeverity.Recommendation, who, $"over {Km(RecommendedInsetSideM)} × {Km(RecommendedInsetSideM)} km"));
            foreach (var o in boxes)
            {
                double gap = Gap(b.MinX, b.MinY, b.MaxX, b.MaxY, o.MinX, o.MinY, o.MaxX, o.MaxY);
                if (gap < 2 * RingM) found.Add(new(AreaSeverity.Hard, who, gap <= 0 ? $"overlaps {o.Name}" : $"{gap:0} m from {o.Name} — needs {2 * RingM:0} m",
                    gap <= 0 ? null : $"too close to {o.Name}", o.Name));
            }
            boxes.Add((who, b.MinX, b.MinY, b.MaxX, b.MaxY));
        }
        return found;
    }

    /// <summary>Any <see cref="AreaSeverity.Hard"/> finding.</summary>
    public static bool AnyHard(IReadOnlyList<AreaFinding> findings)
    {
        for (int i = 0; i < findings.Count; i++) if (findings[i].Severity == AreaSeverity.Hard) return true;
        return false;
    }

    /// <summary><paramref name="box"/>'s local rectangle in <paramref name="frame"/> (the coarse area's): the outer rectangle of its four corners, whole metres outwards.</summary>
    public static (double MinX, double MinY, double MaxX, double MaxY) InFrame(UtmFrame frame, GeoBox box)
    {
        var sw = AreaFrame.ToLocal(frame, box.South, box.West); var se = AreaFrame.ToLocal(frame, box.South, box.East);
        var nw = AreaFrame.ToLocal(frame, box.North, box.West); var ne = AreaFrame.ToLocal(frame, box.North, box.East);
        return (Math.Floor(Math.Min(sw.X, nw.X)), Math.Floor(Math.Min(sw.Y, se.Y)), Math.Ceiling(Math.Max(se.X, ne.X)), Math.Ceiling(Math.Max(nw.Y, ne.Y)));
    }

    /// <summary>The union box of two insets (the wizard's Merge): the smallest box holding both.</summary>
    public static GeoBox Union(GeoBox a, GeoBox b) => new(Math.Min(a.South, b.South), Math.Min(a.West, b.West), Math.Max(a.North, b.North), Math.Max(a.East, b.East));

    private static long Posts(double w, double h, double cell) => ((long)Math.Ceiling(w / cell) + 1) * ((long)Math.Ceiling(h / cell) + 1);

    // the gap between two rectangles: their separation along the axis where they are apart (Chebyshev, as InputSetChecks' 2 × ring test); ≤ 0 = they overlap
    private static double Gap(double ax0, double ay0, double ax1, double ay1, double bx0, double by0, double bx1, double by1)
        => Math.Max(Math.Max(bx0 - ax1, ax0 - bx1), Math.Max(by0 - ay1, ay0 - by1));

    private static string Km(double m) => (m / 1000).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
}

namespace Hrot.Terrain.InputSet;

/// <summary>
/// ⭐ The input set's FORMAT conformance — what every producer's output must pass and what the importer may rely on: the files exist, the
/// manifest's hashes and sizes match, the height grid's size agrees with its description, every polygon is closed and counter-clockwise,
/// ids are unique, the per-building fields are consistent. ⛔ It does NOT check the clean-geometry rules (doors on their floor, headings outward):
/// a real set has noise (§10.7: 3 % of headings point inwards) and the importer tolerates it.
/// </summary>
public static class InputSetChecks
{
    public static IReadOnlyList<string> Check(string folder)
    {
        var problems = new List<string>();
        InputSetReader? opened = null;
        string? broken = null;
        if (File.Exists(Path.Combine(folder, InputSetLayout.Manifest)))
            try { opened = InputSetReader.Open(folder); }
            catch (Exception e) when (e is InvalidDataException or System.Text.Json.JsonException or KeyNotFoundException) { broken = "manifest: " + e.Message; }
        if (broken != null) return new[] { broken };

        var required = opened == null ? InputSetLayout.Required : InputSetLayout.RequiredFor(opened.Manifest);   // which heights files depends on the manifest's layout
        foreach (var rel in required)
            if (!File.Exists(Path.Combine(folder, rel))) problems.Add($"missing {rel}");
        if (problems.Count > 0) return problems;

        var set = opened!;
        var m = set.Manifest;
        if (!(m.MinX < m.MaxX && m.MinY < m.MaxY)) problems.Add("manifest: bounds are empty or inverted");
        if (m.Frame.Zone < 1 || m.Frame.Zone > 60) problems.Add($"manifest: UTM zone {m.Frame.Zone} is not 1…60");
        foreach (var rel in required.Concat(InputSetLayout.Optional))
        {
            if (rel == InputSetLayout.Manifest || !set.Has(rel)) continue;
            if (!m.Files.TryGetValue(rel, out var f)) { problems.Add($"manifest: {rel} is not listed"); continue; }
            if (f.Bytes != new FileInfo(set.PathOf(rel)).Length) problems.Add($"manifest: {rel} size differs");
            else if (!string.Equals(f.Sha256, Manifest.Sha256(set.PathOf(rel)), StringComparison.OrdinalIgnoreCase)) problems.Add($"manifest: {rel} sha256 differs");
        }

        if (m.Layout is { } layout) CheckLayout(problems, set, layout);
        else CheckHeights(problems, set, InputSetLayout.HeightsDir, "heights");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var b in set.ReadBuildings())
        {
            string who = $"building {b.Id}";
            if (string.IsNullOrEmpty(b.Id)) problems.Add("a building has no id");
            else if (!ids.Add(b.Id)) problems.Add($"{who}: duplicate id");
            Ring(problems, who, b.Footprint);
            if (b.StoreyZ.Count == 0) problems.Add($"{who}: no storeys");
            for (int i = 1; i < b.StoreyZ.Count; i++)
                if (!(b.StoreyZ[i] > b.StoreyZ[i - 1])) { problems.Add($"{who}: storeyZ not ascending"); break; }
            if (b.StoreyZ.Count > 0 && Math.Abs(b.StoreyZ[0] - b.BaseZ) > 1e-6) problems.Add($"{who}: storeyZ[0] != baseZ");
            if (!(b.Height > 0)) problems.Add($"{who}: height must be positive");
            if (b.Roof != "flat" && b.Roof != "pitched") problems.Add($"{who}: roof '{b.Roof}' is not flat / pitched");
            if (b.Roof == "pitched" && !(b.RidgeZ > b.BaseZ + b.Height - 1e-6)) problems.Add($"{who}: a pitched roof's ridgeZ must be above the eaves");
            foreach (var o in b.Openings)
            {
                if (o.Type != "door" && o.Type != "window") { problems.Add($"{who}: opening type '{o.Type}'"); break; }
                if (o.Storey < 0 || o.Storey >= b.StoreyZ.Count) { problems.Add($"{who}: an opening's storey {o.Storey} is outside 0…{b.StoreyZ.Count - 1}"); break; }
                if (!(o.Heading >= 0 && o.Heading < 360)) { problems.Add($"{who}: heading {o.Heading} is not in [0, 360)"); break; }
            }
        }
        foreach (var o in set.ReadUnassigned())
            if (o.Type != "door" && o.Type != "window") { problems.Add($"unassigned: type '{o.Type}'"); break; }
        foreach (var rel in new[] { InputSetLayout.Water, InputSetLayout.Scrub, InputSetLayout.Woods, InputSetLayout.Sand })
            foreach (var a in set.ReadAreas(rel))
            {
                Ring(problems, rel, a.Ring);
                if (rel == InputSetLayout.Woods && !(a.Density > 0)) problems.Add($"{rel}: a wood without a positive density");
            }
        foreach (var w in set.ReadWalls())
            if (w.Line.Count < 2 || !(w.Height > 0)) { problems.Add("walls: a wall needs ≥ 2 points and a positive height"); break; }
        // ⭐ CE-12020 (§10.11) — the authored earthworks: a known mode (the world parser's vocabulary), enough points, a non-negative value / width
        try
        {
            foreach (var g in set.ReadGround())
            {
                string who = $"{InputSetLayout.Ground} '{g.Label ?? "?"}'";
                if (Array.IndexOf(GroundModes, g.Mode) < 0) { problems.Add($"{who}: mode '{g.Mode}' is not one of {string.Join(", ", GroundModes)}"); continue; }
                if (g.Points.Count < (g.Area ? 3 : 2)) problems.Add($"{who}: {(g.Area ? "an area needs ≥ 3 points" : "a line needs ≥ 2 points")}");
                if (g.Mode == "runway" && g.Area) problems.Add($"{who}: a runway is a LineString between its two thresholds, not an area");   // ⭐ CE-13152
                if (g.Value is < 0 || g.Width is <= 0) problems.Add($"{who}: a negative value or a non-positive width");
                if (g.Value is null && g.Mode is "level" or "raise" or "lower") problems.Add($"{who}: mode '{g.Mode}' needs a value (the world reads a missing one as 0 — the shape would do nothing)");
            }
        }
        catch (InvalidDataException e) { problems.Add(e.Message); }
        try { set.ReadTrees(); } catch (FormatException e) { problems.Add("trees: " + e.Message); } catch (InvalidDataException e) { problems.Add("trees: " + e.Message); }
        return problems;
    }

    /// <summary>⭐ CE-5095 — the most posts one heights file of a SPARSE set may hold: the importer reads a whole source grid into one array.</summary>
    public const long MaxPosts = 64L * 1024 * 1024;

    // one heights grid: its size agrees with its description, a positive cell, the manifest's frame
    private static HeightsInfo? CheckHeights(List<string> problems, InputSetReader set, string dir, string who)
    {
        try
        {
            var h = HeightsGrid.ReadInfo(set.Folder, dir);
            long expected = (long)h.Cols * h.Rows * 4, actual = new FileInfo(set.PathOf(InputSetLayout.HeightFiles(dir).F32)).Length;
            if (expected != actual) problems.Add($"{who}: heights.f32 is {actual} bytes, cols × rows × 4 = {expected}");
            if (h.CellSize <= 0) problems.Add($"{who}: cellSize must be positive");
            if (h.Frame != set.Manifest.Frame) problems.Add($"{who}: the frame differs from the manifest's");
            return h;
        }
        catch (Exception e) when (e is InvalidDataException or System.Text.Json.JsonException or KeyNotFoundException) { problems.Add($"{who}: " + e.Message); return null; }
    }

    // ⭐ CE-5095 (DESIGN_Sparse_Terrain_Build §12) — a sparse set's layout
    private static void CheckLayout(List<string> problems, InputSetReader set, SetLayout l)
    {
        const double Eps = 1e-6;
        // ⭐ CE-5095 (§12) — the OUTER's heights may be FINER than its posts (the importer takes its posts from them and the steep store sees what they hide)
        void Part(LayoutPart p, double ring, string who, bool finer = false)
        {
            if (CheckHeights(problems, set, p.Heights, who) is not { } h) return;
            if ((long)h.Cols * h.Rows > MaxPosts) problems.Add($"{who}: {h.Cols} × {h.Rows} posts is more than {MaxPosts}");
            if (finer ? h.CellSize - p.CellM > Eps : Math.Abs(h.CellSize - p.CellM) > Eps) problems.Add($"{who}: the heights cell {InputSetReader.F(h.CellSize)} differs from the layout's cellM {InputSetReader.F(p.CellM)}");
            if (h.OriginX > p.MinX - ring + Eps || h.OriginY > p.MinY - ring + Eps
                || h.OriginX + (h.Cols - 1) * h.CellSize < p.MaxX + ring - Eps || h.OriginY + (h.Rows - 1) * h.CellSize < p.MaxY + ring - Eps)
                problems.Add($"{who}: the heights do not cover its bounds{(ring > 0 ? " and ring" : "")}");
        }

        Part(l.Outer, 0, "layout outer", finer: true);
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < l.Insets.Count; i++)
        {
            var a = l.Insets[i];
            string who = $"layout inset '{a.Name}'";
            if (string.IsNullOrEmpty(a.Name)) problems.Add("layout: an inset has no name");
            else
            {
                if (!TerrainName.IsValid(a.Name)) problems.Add($"{who}: {TerrainName.InsetRefusal}");   // it is the folder insets/<name>/
                if (!names.Add(a.Name)) problems.Add($"{who}: duplicate name");
            }
            if (!(a.MinX < a.MaxX && a.MinY < a.MaxY)) problems.Add($"{who}: bounds are empty or inverted");
            if (a.MinX < l.Outer.MinX || a.MinY < l.Outer.MinY || a.MaxX > l.Outer.MaxX || a.MaxY > l.Outer.MaxY)
                problems.Add($"{who}: not inside the outer");
            // ⭐ CE-5519 (DESIGN_Terrain_From_OSM §15.4) — its RING too: the ring's posts are written into the OUTER store, so a ring past the outer's edge has nowhere to go
            else if (a.MinX - l.RingM < l.Outer.MinX - Eps || a.MinY - l.RingM < l.Outer.MinY - Eps || a.MaxX + l.RingM > l.Outer.MaxX + Eps || a.MaxY + l.RingM > l.Outer.MaxY + Eps)
                problems.Add($"{who}: its {InputSetReader.F(l.RingM)} m ring is not inside the outer");
            for (int j = 0; j < i; j++)
            {
                var b = l.Insets[j];
                // two bounds ⊕ ringM overlap when the gap between the bounds is under 2 × ringM on both axes (rings that only touch are apart)
                if (a.MinX - b.MaxX < 2 * l.RingM && b.MinX - a.MaxX < 2 * l.RingM && a.MinY - b.MaxY < 2 * l.RingM && b.MinY - a.MaxY < 2 * l.RingM)
                    problems.Add($"{who}: its ring overlaps inset '{b.Name}' (merge them)");
            }
            Part(a, l.RingM, who);
            // ⭐ unreal-ig's ground.json v2 answer (NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer): the IG grows an inset to its collar post by post, so the inset's
            //   corner lies on its own lattice in the outer's frame, and the outer's cell is a whole multiple of the inset's — then the collar is on both lattices
            static bool Whole(double v) => Math.Abs(v - Math.Round(v)) < 1e-6;
            if (a.CellM > 0 && !(Whole((a.MinX - l.Outer.MinX) / a.CellM) && Whole((a.MinY - l.Outer.MinY) / a.CellM)))
                problems.Add($"{who}: its corner is not on its own {InputSetReader.F(a.CellM)} m lattice (counted from the outer's corner)");
            if (a.CellM > 0 && !Whole(l.Outer.CellM / a.CellM))
                problems.Add($"{who}: the outer's cell {InputSetReader.F(l.Outer.CellM)} m is not a whole multiple of its cell {InputSetReader.F(a.CellM)} m");
        }
    }

    /// <summary>⭐ CE-12020 — the <c>ground</c> modes the world parser reads (<c>GroundShapes.ModeOf</c>, Fdp.Toolkits — not referenced from this format library).</summary>
    public static readonly string[] GroundModes = { "level", "raise", "lower", "ditch", "at-ditch", "foxhole", "dugout", "berm", "runway" };   // ⭐ CE-13020 — a dugout is a pick compiled into three parts

    private static void Ring(List<string> problems, string who, IReadOnlyList<(double X, double Y)> ring)
    {
        if (ring.Count < 4) { problems.Add($"{who}: a ring needs ≥ 4 points (closed)"); return; }
        if (ring[0] != ring[^1]) { problems.Add($"{who}: the ring is not closed (first != last)"); return; }
        double a2 = 0;
        for (int i = 0; i + 1 < ring.Count; i++) a2 += (ring[i].X - ring[0].X) * (ring[i + 1].Y - ring[0].Y) - (ring[i + 1].X - ring[0].X) * (ring[i].Y - ring[0].Y);
        if (!(a2 > 0)) problems.Add($"{who}: the ring is not counter-clockwise (or has no area)");
    }
}

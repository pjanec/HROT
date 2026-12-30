namespace Hrot.Terrain.Import;

/// <summary>What an import did — counts, warnings and the seconds each stage took (the CLI prints it; tests assert on it).</summary>
public sealed class ImportReport
{
    public string TerrainName { get; set; } = "";
    public Dictionary<string, double> StageSeconds { get; } = new();
    public List<string> Warnings { get; } = new();
    /// <summary>⭐ AQ112 A — the content hash of the terrain this import REPLACED, now kept under <c>versions/&lt;hash&gt;/</c> (null: nothing was replaced).</summary>
    public string? KeptVersionHash { get; set; }

    public int HeightCols { get; set; }
    public int HeightRows { get; set; }
    public long HeightPostsFilled { get; set; }

    public int BuildingsEnterable { get; set; }
    /// <summary>Solid prisms: not enterable in the input (R-4193) plus the ones whose stairs did not fit.</summary>
    public int BuildingsSolid { get; set; }
    public int SolidBecauseNoStair { get; set; }
    public int RoofCaps { get; set; }
    /// <summary>⭐ CE-5056 ④ — entrance ramps generated for raised ground-floor doors (<see cref="EntranceSteps"/>).</summary>
    public int EntranceSteps { get; set; }
    public int SharedWallsMerged { get; set; }

    public int OpeningsPlaced { get; set; }
    public int OpeningsDroppedOffWall { get; set; }
    public int OpeningsDroppedOnPartyWall { get; set; }
    public int OpeningsDroppedOverlap { get; set; }
    public int OpeningsDroppedOther { get; set; }
    /// <summary>⭐ CE-5029 — enterable houses that got their door from the ≥ 1 door rule (the data had none that fit).</summary>
    public int DoorsAdded { get; set; }
    /// <summary>⭐ CE-5029 — enterable houses left with no door: every wall shared (warned per building).</summary>
    public int Doorless { get; set; }
    public int OpeningsDropped => OpeningsDroppedOffWall + OpeningsDroppedOnPartyWall + OpeningsDroppedOverlap + OpeningsDroppedOther;
    /// <summary>Ramps written (a straight stair is one, a switch-back two).</summary>
    public int Stairs { get; set; }
    /// <summary>⭐ CE-4379: the stairs that needed the switch-back because no wall took the straight flight.</summary>
    public int StairsSwitchBack { get; set; }

    public int WoodsPolygons { get; set; }
    /// <summary>⭐ CE-5512 — wood polygons a road corridor cut, and lone trees dropped from a corridor.</summary>
    public int WoodsCutByRoads { get; set; }
    public int TreesOffRoads { get; set; }
    public int WoodsFromPoints { get; set; }
    public int LoneTrees { get; set; }
    public int WaterAreas { get; set; }
    /// <summary>⭐ CE-5105 — the stream bodies a road corridor cut (a culvert: the road stays dry).</summary>
    public int BrookCulverts { get; set; }
    /// <summary>⭐ CE-13092 — the water bodies whose bed was carved, and the posts lowered.</summary>
    public int WaterBodies { get; set; }
    public long WaterPostsCarved { get; set; }
    /// <summary>⭐ CE-5069 — water bodies merged into an overlapping one (one body per water), and overlaps kept apart (their union was not one simple ring).</summary>
    public int WaterBodiesMerged { get; set; }
    public int WaterOverlapsKept { get; set; }
    public int WaterOverlapsSplit { get; set; }
    public int Walls { get; set; }
    /// <summary>⭐ CE-12020 — the authored earthworks written as the terrain's own <c>ground</c> features.</summary>
    public int GroundFeatures { get; set; }

    /// <summary>⭐ CE-4403 (P-1) — house pads cut into the ground: pads, posts lowered, pads whose skirt was widened past 4 m for a deep cut (V-16).</summary>
    public int Pads { get; set; }
    public long PadPostsCut { get; set; }
    public int PadsWidened { get; set; }

    /// <summary>⭐ CE-4403 (P-1 part 2) — road corridors levelled into the ground: corridors, junctions, posts levelled, posts kept natural (a cut / fill over 6 m), road posts under a house (D-3).</summary>
    public int RoadCorridors { get; set; }
    /// <summary>⭐ CE-5057 — the OSM bridges made decks (one per bridged edge chain).</summary>
    public int Bridges { get; set; }
    /// <summary>⭐ CE-5104 — islands taken out of a sea polygon.</summary>
    public int SeaIslands { get; set; }
    /// <summary>⭐ CE-5070 — the piers written under the decks (exact, counted or the default).</summary>
    public int Piers { get; set; }
    public int RoadJunctions { get; set; }
    public long RoadPostsLevelled { get; set; }
    public long RoadPostsKeptNatural { get; set; }
    public long RoadPostsUnderHouses { get; set; }
    /// <summary>⭐ G-25 — the net's points re-elevated from the levelled store.</summary>
    public int NetPointsElevated { get; set; }
    public int ScrubPolygons { get; set; }
    public int UnassignedSkipped { get; set; }

    /// <summary>⭐ CE-4393 — the navmesh prefill (0 when none ran): tiles visited, baked, files written and their size.</summary>
    public int NavmeshTiles { get; set; }
    public int NavmeshBaked { get; set; }
    public int NavmeshFiles { get; set; }
    public long NavmeshBytes { get; set; }

    /// <summary>⭐ CE-5095 — a sparse import: its insets, and what no inset holds (buildings: not written, a built-up area later, G9; bridge decks: laid on the outer, D8).</summary>
    public int Insets { get; set; }
    public int BuildingsOutsideInsets { get; set; }
    public int BridgesOutsideInsets { get; set; }

    /// <summary>⭐ CE-5095 — takes in what the ground stages counted over ONE fine grid: posts and per-inset things add up; world-wide things every grid sees
    /// (the roads, the water bodies) count once.</summary>
    internal void Absorb(ImportReport grid)
    {
        RoadCorridors = Math.Max(RoadCorridors, grid.RoadCorridors); RoadJunctions = Math.Max(RoadJunctions, grid.RoadJunctions);
        RoadPostsLevelled += grid.RoadPostsLevelled; RoadPostsKeptNatural += grid.RoadPostsKeptNatural; RoadPostsUnderHouses += grid.RoadPostsUnderHouses;
        Pads += grid.Pads; PadPostsCut += grid.PadPostsCut; PadsWidened += grid.PadsWidened; EntranceSteps += grid.EntranceSteps;
        WaterBodies = Math.Max(WaterBodies, grid.WaterBodies); WaterPostsCarved += grid.WaterPostsCarved;
        WaterBodiesMerged = Math.Max(WaterBodiesMerged, grid.WaterBodiesMerged);
        WaterOverlapsKept = Math.Max(WaterOverlapsKept, grid.WaterOverlapsKept); WaterOverlapsSplit = Math.Max(WaterOverlapsSplit, grid.WaterOverlapsSplit);
        var said = new HashSet<string>(Warnings, StringComparer.Ordinal);
        Warnings.AddRange(grid.Warnings.Where(w => !said.Contains(w)));
    }

    public long OutputBytes { get; set; }
    public double TotalSeconds => StageSeconds.Values.Sum();
}

public static class ImportReportText
{
    public static void WriteTo(this ImportReport r, TextWriter w, int maxWarnings = 10)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        w.WriteLine(string.Create(inv, $"terrain '{r.TerrainName}': heights {r.HeightCols} x {r.HeightRows} posts at 1 m ({r.HeightPostsFilled} NODATA filled)"));
        if (r.Insets > 0)
            w.WriteLine(string.Create(inv, $"sparse: {r.Insets} insets, the heights above are the outer's; {r.BuildingsOutsideInsets} buildings outside every inset not written, {r.BridgesOutsideInsets} bridges laid on the outer"));
        w.WriteLine(string.Create(inv, $"buildings: {r.BuildingsEnterable} enterable, {r.BuildingsSolid} solid ({r.SolidBecauseNoStair} for want of a stair), {r.RoofCaps} roof caps, {r.EntranceSteps} entrance steps, {r.SharedWallsMerged} shared walls merged, {r.Stairs} stairs ({r.StairsSwitchBack} switch-back)"));
        w.WriteLine(string.Create(inv, $"openings: {r.OpeningsPlaced} placed, {r.OpeningsDropped} dropped (off wall {r.OpeningsDroppedOffWall}, party wall {r.OpeningsDroppedOnPartyWall}, overlap {r.OpeningsDroppedOverlap}, other {r.OpeningsDroppedOther}); {r.UnassignedSkipped} unassigned points ignored"));
        w.WriteLine(string.Create(inv, $"vegetation: {r.WoodsPolygons} wood polygons ({r.WoodsCutByRoads} cut by roads, {r.TreesOffRoads} trees off roads — CE-5512) + {r.WoodsFromPoints} clustered from points, {r.LoneTrees} lone trees, {r.WaterAreas} water areas ({r.WaterBodies} beds carved, {r.WaterPostsCarved} posts — CE-13092; {r.WaterBodiesMerged} merged into an overlapping one, {r.WaterOverlapsSplit} overlaps split (one level) — CE-5069; {r.BrookCulverts} stream bodies cut by a road — CE-5105), {r.Walls} walls, {r.ScrubPolygons} scrub areas, {r.GroundFeatures} earthworks"));
        w.WriteLine(string.Create(inv, $"pads: {r.Pads} house pads, {r.PadPostsCut} posts cut, {r.PadsWidened} skirts widened for a deep cut"));
        w.WriteLine(string.Create(inv, $"roads: {r.RoadCorridors} corridors, {r.RoadJunctions} junctions levelled ({r.RoadPostsLevelled} posts; {r.RoadPostsKeptNatural} kept natural past 6 m; {r.RoadPostsUnderHouses} under houses); {r.NetPointsElevated} net points re-elevated; {r.Bridges} bridges ({r.Piers} piers)"));
        if (r.NavmeshTiles > 0)
            w.WriteLine(string.Create(inv, $"navmesh: {r.NavmeshTiles} tiles ({r.NavmeshBaked} baked), {r.NavmeshFiles} files, {r.NavmeshBytes / 1e6:0.0} MB in navtiles/"));
        string stages = string.Join(", ", r.StageSeconds.Select(kv => string.Create(inv, $"{kv.Key} {kv.Value:0.0}")));
        w.WriteLine(string.Create(inv, $"output {r.OutputBytes / 1e6:0.0} MB; seconds per stage: {stages} (total {r.TotalSeconds:0.0})"));
        foreach (var warn in r.Warnings.Take(maxWarnings)) w.WriteLine("  - " + warn);
        if (r.Warnings.Count > maxWarnings) w.WriteLine($"  … and {r.Warnings.Count - maxWarnings} more warnings");
    }
}

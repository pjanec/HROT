namespace Hrot.Terrain.InputSet;

/// <summary>The relative paths of the input set's files (§10) — the one place they are spelled.</summary>
public static class InputSetLayout
{
    public const string Manifest = "manifest.json";
    /// <summary>The height files' names, the same in every heights directory.</summary>
    public const string HeightsF32Name = "heights.f32", HeightsHdrName = "heights.hdr", HeightsJsonName = "heights.json";
    /// <summary>The heights directory of a DENSE set (no manifest <c>layout</c>).</summary>
    public const string HeightsDir = "heights";
    public const string HeightsF32 = HeightsDir + "/" + HeightsF32Name;
    public const string HeightsHdr = HeightsDir + "/" + HeightsHdrName;
    public const string HeightsJson = HeightsDir + "/" + HeightsJsonName;
    /// <summary>⭐ CE-5095 — the outer's heights directory of a sparse set.</summary>
    public const string OuterHeights = "outer/heights";
    public const string Buildings = "buildings/buildings.geojson";
    public const string Unassigned = "buildings/unassigned.geojson";
    public const string Trees = "trees/trees.csv";
    public const string RoadsNet = "roads/roads.net.xml";
    /// <summary>⭐ CE-5133 — the net's PLAIN files (netconvert's input); present without <see cref="RoadsNet"/> = the net was never built.</summary>
    public const string RoadsNodes = "roads/roads.nod.xml", RoadsEdges = "roads/roads.edg.xml";
    public const string Walls = "walls/walls.geojson";
    /// <summary>Optional (§10.9).</summary>
    public const string Water = "water/water.geojson";
    /// <summary>Optional (§10.9).</summary>
    public const string Scrub = "vegetation/scrub.geojson";
    /// <summary>Optional (§10.9 ②): woods as polygons with a density; then trees.csv holds only trees outside woods.</summary>
    public const string Woods = "vegetation/woods.geojson";
    /// <summary>⭐ CE-12020 — optional (§10.11): AUTHORED earthworks (a trench, an anti-tank ditch, a berm, a foxhole, a raised / lowered / levelled area) the terrain
    /// carries as its OWN <c>ground</c> features — the importer writes them into the world, and the world carves them on load (R-11028). OSM does not map them reliably.</summary>
    public const string Ground = "ground/ground.geojson";
    /// <summary>⭐ CE-5503 — optional: SAND areas (beaches), written into the world as <c>surface: sand</c>.</summary>
    public const string Sand = "ground/sand.geojson";
    /// <summary>⭐ CE-5070 — optional (DESIGN_Terrain_OSM_Bridges §9 P-7): a bridge's PIERS as data — a <c>Point</c> per exact pier (it belongs to the deck whose line it
    /// stands on; <c>across</c> / <c>along</c> / <c>headingDeg</c> optional), or a feature with no geometry <c>{"bridge": "osm-bridge/&lt;edge&gt;", "piers": N}</c> (a count).
    /// A deck it names nothing for takes the shared default by its length (<c>PierDefaults</c>).</summary>
    public const string Piers = "bridges/piers.geojson";
    /// <summary>⭐ CE-13304 — points of interest (optional).</summary>
    public const string Pois = "pois/pois.geojson";

    public static readonly string[] Required = { Manifest, HeightsF32, HeightsHdr, HeightsJson, Buildings, Unassigned, Trees, Walls };
    public static readonly string[] Optional = { RoadsNet, Water, Scrub, Woods, Ground, Sand };

    /// <summary>⭐ CE-5095 — an inset's heights directory of a sparse set.</summary>
    public static string InsetHeights(string name) => "insets/" + name + "/" + HeightsDir;

    /// <summary>The three height files under a heights directory (relative to the set).</summary>
    public static (string F32, string Hdr, string Json) HeightFiles(string heightsDir)
        => (heightsDir + "/" + HeightsF32Name, heightsDir + "/" + HeightsHdrName, heightsDir + "/" + HeightsJsonName);

    /// <summary>The files this set must have: with a <c>layout</c>, each part's height files in place of the top-level <c>heights/</c>.</summary>
    public static IReadOnlyList<string> RequiredFor(ManifestInfo m)
    {
        if (m.Layout is null) return Required;
        var list = new List<string>(Required);
        list.RemoveAll(r => r == HeightsF32 || r == HeightsHdr || r == HeightsJson);
        foreach (var part in m.Layout.Insets.Prepend<LayoutPart>(m.Layout.Outer))
        {
            var (f32, hdr, json) = HeightFiles(part.Heights);
            list.Add(f32); list.Add(hdr); list.Add(json);
        }
        return list;
    }
}

namespace Hrot.Terrain.InputSet;

/// <summary>The relative paths of the input set's files (§10) — the one place they are spelled.</summary>
public static class InputSetLayout
{
    public const string Manifest = "manifest.json";
    public const string HeightsF32 = "heights/heights.f32";
    public const string HeightsHdr = "heights/heights.hdr";
    public const string HeightsJson = "heights/heights.json";
    public const string Buildings = "buildings/buildings.geojson";
    public const string Unassigned = "buildings/unassigned.geojson";
    public const string Trees = "trees/trees.csv";
    public const string RoadsNet = "roads/roads.net.xml";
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
    /// <summary>⭐ CE-5070 — optional (DESIGN_Terrain_OSM_Bridges §9 P-7): a bridge's PIERS as data — a <c>Point</c> per exact pier (it belongs to the deck whose line it
    /// stands on; <c>across</c> / <c>along</c> / <c>headingDeg</c> optional), or a feature with no geometry <c>{"bridge": "osm-bridge/&lt;edge&gt;", "piers": N}</c> (a count).
    /// A deck it names nothing for takes the shared default by its length (<c>PierDefaults</c>).</summary>
    public const string Piers = "bridges/piers.geojson";

    public static readonly string[] Required = { Manifest, HeightsF32, HeightsHdr, HeightsJson, Buildings, Unassigned, Trees, Walls };
    public static readonly string[] Optional = { RoadsNet, Water, Scrub, Woods, Ground };
}

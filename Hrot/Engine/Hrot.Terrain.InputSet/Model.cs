namespace Hrot.Terrain.InputSet;

// ⭐ The input set's MODEL (docs/DESIGN_Terrain_Import_UTM.md §10, §10.6, §10.9) — shared by every producer and the importer.
// Coordinates are local metres of the terrain's frame: x east, y north, z up (absolute); headings compass degrees, 0 = north, clockwise.

/// <summary>The terrain's frame: a UTM zone and the local origin (metres) — the manifest's <c>frame.utm</c>.</summary>
public readonly record struct UtmFrame(int Zone, bool South, double E0, double N0);

/// <summary>A door or a window: its reference point, the outward compass heading and its storey (0-based).</summary>
/// <remarks>⭐ CE-13304 (DESIGN_Terrain_From_OSM §16) — <paramref name="DoorKind"/> (<c>"Garage"</c>) and <paramref name="Width"/> (m) of a door that is not the default one.</remarks>
public sealed record Opening(string Type, double X, double Y, double Z, double Heading, int Storey, string? DoorKind = null, double? Width = null);

/// <summary>⭐ CE-13304 (§16, D-6) — the Garage door: its kind, width and head (m), and the jamb a wall needs each side of it.</summary>
public static class GarageDoor
{
    public const string Kind = "Garage";
    public const double Width = 4.8, Head = 2.4, Jamb = 0.3;
}

/// <summary>⭐ CE-13304 (§16) — one point of interest (<c>pois/pois.geojson</c>): its kind (a SumoSharp <c>PedPoiKind</c> name, or <c>Helipad</c>), position, the deciding OSM
/// <c>key=value</c>, name and entrance.</summary>
/// <summary>⭐ CE-13480 — <paramref name="Facing"/> is the way a bench's sitters look (a unit vector, X east, Y north); <paramref name="Capacity"/> its places. Both optional.</summary>
public sealed record PoiFeature(string Kind, double X, double Y, string Tag, string? Name, (double X, double Y)? Entrance,
                                (double X, double Y)? Facing = null, int? Capacity = null);

/// <summary>One building (R-4191: every building its own exact template): a closed counter-clockwise footprint (first == last).</summary>
public sealed record Building(
    string Id,
    IReadOnlyList<(double X, double Y)> Footprint,
    double BaseZ,
    double Height,
    string Roof,
    double? RidgeZ,
    IReadOnlyList<double> StoreyZ,
    IReadOnlyList<Opening> Openings,
    string? Material = null,
    bool Enterable = true);

/// <summary>A polygon of an optional file (water, scrub, woods): a closed counter-clockwise ring and its single property.</summary>
/// <remarks>⭐ CE-12023 — <paramref name="Look"/>: a LOOK-only mark an image generator draws by (a wood <c>"burnt"</c>, U-31); HROT's simulation ignores it (it reads <paramref name="Density"/>).</remarks>
public sealed record AreaFeature(IReadOnlyList<(double X, double Y)> Ring, string? Kind = null, double? Density = null, string? Look = null)
{
    /// <summary>⭐ CE-13092 (DESIGN_Water_And_Boats §3a) — a water body's authored deepest depth, bank slope and still level (null ⇒ the kind's default / the bank rule).</summary>
    public double? Depth { get; init; }
    public double? Slope { get; init; }
    public double? Level { get; init; }
    /// <summary>⭐ CE-5105 (§3c B-4) — a water body's authored bank cut slope, rise per metre from the waterline (null ⇒ the kind's, <c>WaterBed.BankOf</c>).</summary>
    public double? Bank { get; init; }
}

/// <summary>⭐ CE-12020 (§10.11) — one authored earthwork: a LINE (<paramref name="Area"/> false: a ditch / at-ditch / foxhole / berm strip) or an AREA's open outer ring
/// (true: raise / lower / level), the world's <c>ground</c> mode, its value (depth or height, m; null = the preset's), its width (lines; null = the preset's), label and draw order.</summary>
public sealed record GroundFeature(IReadOnlyList<(double X, double Y)> Points, bool Area, string Mode, double? Value, double? Width, string? Label, int Order);

/// <summary>A wall, fence or hedge: a line with its height and thickness.</summary>
public sealed record WallFeature(IReadOnlyList<(double X, double Y)> Line, double Height, double Thickness, string Kind);

/// <summary>The height grid's description — <c>heights/heights.json</c>.</summary>
public sealed record HeightsInfo(double OriginX, double OriginY, double CellSize, int Cols, int Rows, UtmFrame Frame)
{
    public const float NoData = -9999f;
    /// <summary>The true resolution of the source data (m), when coarser than <see cref="CellSize"/> (e.g. a 30 m DEM resampled to 1 m).</summary>
    public double? SourceResolution { get; init; }
}

/// <summary>The manifest's fixed head: what every producer writes before its own section.</summary>
public sealed record ManifestHead(string Name, UtmFrame Frame, double MinX, double MinY, double MaxX, double MaxY, double AnchorX = 0, double AnchorY = 0)
{
    /// <summary>⭐ CE-5095 — a SPARSE set's layout (null: a dense set with the one top-level <c>heights/</c>).</summary>
    public SetLayout? Layout { get; init; }
}

/// <summary>⭐ CE-5095 (DESIGN_Sparse_Terrain_Build §12) — one height grid of a sparse set: its bounds (input frame), cell (m) and directory in the set.</summary>
public record LayoutPart(double MinX, double MinY, double MaxX, double MaxY, double CellM, string Heights);

/// <summary>A named fine inset; its heights cover its bounds ⊕ <see cref="SetLayout.RingM"/>.</summary>
public sealed record LayoutInset(string Name, double MinX, double MinY, double MaxX, double MaxY, double CellM, string Heights)
    : LayoutPart(MinX, MinY, MaxX, MaxY, CellM, Heights);

/// <summary>The manifest's <c>layout</c>: the coarse outer, the ring width (m) and the fine insets. The features stay world-wide.</summary>
public sealed record SetLayout(LayoutPart Outer, double RingM, IReadOnlyList<LayoutInset> Insets);

/// <summary>⭐ CE-5070 (DESIGN_Terrain_OSM_Bridges §9 P-7) — one row of <c>bridges/piers.geojson</c>: an EXACT pier (<paramref name="At"/>, input frame; size / heading
/// optional) or a COUNT for the deck keyed <paramref name="Bridge"/> (<c>osm-bridge/&lt;edge&gt;</c>).</summary>
public sealed record PierFeature((double X, double Y)? At, string? Bridge = null, int? Count = null, double? Across = null, double? Along = null, double? HeadingDeg = null);

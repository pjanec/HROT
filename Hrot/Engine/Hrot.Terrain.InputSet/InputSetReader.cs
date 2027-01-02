using System.Globalization;
using System.Text.Json;

namespace Hrot.Terrain.InputSet;

/// <summary>What the manifest says.</summary>
public sealed record ManifestInfo(int SchemaVersion, string Name, UtmFrame Frame, double MinX, double MinY, double MaxX, double MaxY,
                                  double AnchorX, double AnchorY, IReadOnlyDictionary<string, (string Sha256, long Bytes)> Files)
{
    /// <summary>⭐ CE-5095 — the sparse set's layout (schemaVersion 2); null on a dense set.</summary>
    public SetLayout? Layout { get; init; }
}

/// <summary>
/// ⭐ THE reader of an input set (docs/DESIGN_Terrain_Import_UTM.md §10) — the importer and every tool read through it, never the files directly.
/// The optional files (§10.9) read as empty when absent.
/// </summary>
public sealed class InputSetReader
{
    public string Folder { get; }
    public ManifestInfo Manifest { get; }

    private InputSetReader(string folder, ManifestInfo m) { Folder = folder; Manifest = m; }

    public static InputSetReader Open(string folder)
    {
        string path = Path.Combine(folder, InputSetLayout.Manifest);
        if (!File.Exists(path)) throw new FileNotFoundException($"not an input set: {path} is missing", path);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
        var r = doc.RootElement;
        int schema = r.GetProperty("schemaVersion").GetInt32();
        if (schema is < 1 or > 2) throw new InvalidDataException($"{path}: schemaVersion {schema} — this reader knows 1 and 2");
        bool hasLayout = r.TryGetProperty("layout", out var layout);
        if (hasLayout != (schema == 2)) throw new InvalidDataException($"{path}: schemaVersion {schema} {(hasLayout ? "may not carry" : "needs")} a layout");
        var b = r.GetProperty("bounds");
        var anchor = r.TryGetProperty("sumoAnchor", out var a) ? (a[0].GetDouble(), a[1].GetDouble()) : (0.0, 0.0);
        var files = new Dictionary<string, (string, long)>(StringComparer.Ordinal);
        if (r.TryGetProperty("files", out var fl))
            foreach (var f in fl.EnumerateObject())
                files[f.Name] = (f.Value.GetProperty("sha256").GetString() ?? "", f.Value.GetProperty("bytes").GetInt64());
        var m = new ManifestInfo(schema, r.GetProperty("name").GetString() ?? "", ReadFrame(r, path),
                                 b[0].GetDouble(), b[1].GetDouble(), b[2].GetDouble(), b[3].GetDouble(), anchor.Item1, anchor.Item2, files)
        { Layout = hasLayout ? ReadLayout(layout) : null };
        return new InputSetReader(folder, m);
    }

    private static SetLayout ReadLayout(JsonElement l)
    {
        static (double, double, double, double, double, string) Part(JsonElement p)
        {
            var b = p.GetProperty("bounds");
            return (b[0].GetDouble(), b[1].GetDouble(), b[2].GetDouble(), b[3].GetDouble(), p.GetProperty("cellM").GetDouble(), p.GetProperty("heights").GetString() ?? "");
        }
        var (x0, y0, x1, y1, cell, heights) = Part(l.GetProperty("outer"));
        var insets = new List<LayoutInset>();
        foreach (var i in l.GetProperty("insets").EnumerateArray())
        {
            var p = Part(i);
            insets.Add(new LayoutInset(i.GetProperty("name").GetString() ?? "", p.Item1, p.Item2, p.Item3, p.Item4, p.Item5, p.Item6));
        }
        return new SetLayout(new LayoutPart(x0, y0, x1, y1, cell, heights), l.GetProperty("ringM").GetDouble(), insets);
    }

    internal static UtmFrame ReadFrame(JsonElement root, string where)
    {
        if (!root.TryGetProperty("frame", out var f) || !f.TryGetProperty("utm", out var u))
            throw new InvalidDataException($"{where}: no frame.utm");
        string hemi = u.GetProperty("hemisphere").GetString() ?? "N";
        return new UtmFrame(u.GetProperty("zone").GetInt32(), hemi == "S", u.GetProperty("e0").GetDouble(), u.GetProperty("n0").GetDouble());
    }

    public string PathOf(string relative) => Path.Combine(Folder, relative);
    public bool Has(string relative) => File.Exists(PathOf(relative));

    /// <summary>The top-level grid of a dense set (a sparse set has none — see <see cref="ManifestInfo.Layout"/>).</summary>
    public HeightsInfo Heights => HeightsGrid.ReadInfo(Folder);
    /// <summary>Null when the set has no <c>roads.net.xml</c> (written only with netconvert).</summary>
    public string? RoadsNet => Has(InputSetLayout.RoadsNet) ? PathOf(InputSetLayout.RoadsNet) : null;

    public List<Building> ReadBuildings()
    {
        var list = new List<Building>();
        foreach (var f in Features(InputSetLayout.Buildings))
        {
            var p = f.GetProperty("properties");
            var ring = Ring(f.GetProperty("geometry").GetProperty("coordinates")[0]);
            var storeys = p.GetProperty("storeyZ").EnumerateArray().Select(e => e.GetDouble()).ToList();
            var openings = new List<Opening>();
            if (p.TryGetProperty("openings", out var os))
                foreach (var o in os.EnumerateArray())
                    openings.Add(new Opening(o.GetProperty("type").GetString() ?? "", o.GetProperty("x").GetDouble(), o.GetProperty("y").GetDouble(),
                                             o.GetProperty("z").GetDouble(), o.GetProperty("heading").GetDouble(), o.GetProperty("storey").GetInt32(),
                                             Str(o, "doorKind"), Num(o, "width")));
            list.Add(new Building(Str(p, "id") ?? "", ring, p.GetProperty("baseZ").GetDouble(), p.GetProperty("height").GetDouble(),
                                  Str(p, "roof") ?? "flat", p.TryGetProperty("ridgeZ", out var rz) ? rz.GetDouble() : null, storeys, openings,
                                  Str(p, "material"), !(p.TryGetProperty("enterable", out var en) && en.ValueKind == JsonValueKind.False)));
        }
        return list;
    }

    public List<Opening> ReadUnassigned()
    {
        var list = new List<Opening>();
        foreach (var f in Features(InputSetLayout.Unassigned))
        {
            var c = f.GetProperty("geometry").GetProperty("coordinates");
            var p = f.GetProperty("properties");
            list.Add(new Opening(Str(p, "type") ?? "", c[0].GetDouble(), c[1].GetDouble(), c.GetArrayLength() > 2 ? c[2].GetDouble() : 0,
                                 p.GetProperty("heading").GetDouble(), p.TryGetProperty("storey", out var s) ? s.GetInt32() : 0));
        }
        return list;
    }

    public List<(double X, double Y, double Z)> ReadTrees() => TreesCsv.Read(PathOf(InputSetLayout.Trees));

    public List<WallFeature> ReadWalls()
    {
        var list = new List<WallFeature>();
        foreach (var f in Features(InputSetLayout.Walls))
        {
            var p = f.GetProperty("properties");
            list.Add(new WallFeature(Ring(f.GetProperty("geometry").GetProperty("coordinates")), p.GetProperty("height").GetDouble(),
                                     p.TryGetProperty("thickness", out var t) ? t.GetDouble() : 0.3, Str(p, "kind") ?? "wall"));
        }
        return list;
    }

    /// <summary>⭐ CE-12020 — the authored earthworks (§10.11); empty when the optional file is absent. An area's ring is returned OPEN (no repeated first point).</summary>
    public List<GroundFeature> ReadGround()
    {
        var list = new List<GroundFeature>();
        if (!Has(InputSetLayout.Ground)) return list;
        foreach (var f in Features(InputSetLayout.Ground))
        {
            var g = f.GetProperty("geometry");
            var p = f.GetProperty("properties");
            string type = g.GetProperty("type").GetString() ?? "";
            bool area = type == "Polygon";
            if (!area && type != "LineString") throw new InvalidDataException($"{InputSetLayout.Ground}: a ground feature is a LineString or a Polygon, not '{type}'");
            var pts = Ring(area ? g.GetProperty("coordinates")[0] : g.GetProperty("coordinates"));
            if (area && pts.Count > 1 && pts[0] == pts[^1]) pts.RemoveAt(pts.Count - 1);
            list.Add(new GroundFeature(pts, area, Str(p, "mode") ?? "", p.TryGetProperty("value", out var v) ? v.GetDouble() : null,
                                       p.TryGetProperty("width", out var wd) ? wd.GetDouble() : null, Str(p, "label"),
                                       p.TryGetProperty("order", out var o) ? o.GetInt32() : 0));
        }
        return list;
    }

    /// <summary>Water, scrub or woods (§10.9) — empty when the optional file is absent.</summary>
    public List<AreaFeature> ReadAreas(string relative)
    {
        var list = new List<AreaFeature>();
        if (!Has(relative)) return list;
        foreach (var f in Features(relative))
        {
            var p = f.GetProperty("properties");
            list.Add(new AreaFeature(Ring(f.GetProperty("geometry").GetProperty("coordinates")[0]), Str(p, "kind"),
                                     p.TryGetProperty("density", out var d) ? d.GetDouble() : null, Str(p, "look"))   // ⭐ CE-12023 — the look mark
            {
                // ⭐ CE-13092 — a water body's authored depth / bed slope / still level; ⭐ CE-5105 its bank slope
                Depth = Num(p, "depth"), Slope = Num(p, "slope"), Level = Num(p, "level"), Bank = Num(p, "bank"),
            });
        }
        return list;
    }

    /// <summary>⭐ CE-5070 — the bridges' piers as data (<see cref="InputSetLayout.Piers"/>); empty when the optional file is absent.</summary>
    public List<PierFeature> ReadPiers()
    {
        var list = new List<PierFeature>();
        if (!Has(InputSetLayout.Piers)) return list;
        foreach (var f in Features(InputSetLayout.Piers))
        {
            var p = f.GetProperty("properties");
            (double, double)? at = null;
            if (f.TryGetProperty("geometry", out var g) && g.ValueKind == JsonValueKind.Object && g.GetProperty("type").GetString() == "Point")
            {
                var c = g.GetProperty("coordinates");
                at = (c[0].GetDouble(), c[1].GetDouble());
            }
            int? count = p.TryGetProperty("piers", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : null;
            list.Add(new PierFeature(at, Str(p, "bridge"), count, Num(p, "across"), Num(p, "along"), Num(p, "headingDeg")));
        }
        return list;
    }

    /// <summary>⭐ CE-13304 — the points of interest (<see cref="InputSetLayout.Pois"/>); empty when the optional file is absent.</summary>
    public List<PoiFeature> ReadPois()
    {
        var list = new List<PoiFeature>();
        if (!Has(InputSetLayout.Pois)) return list;
        foreach (var f in Features(InputSetLayout.Pois))
        {
            var c = f.GetProperty("geometry").GetProperty("coordinates");
            var p = f.GetProperty("properties");
            (double, double)? entrance = p.TryGetProperty("entrance", out var e) && e.ValueKind == JsonValueKind.Array ? (e[0].GetDouble(), e[1].GetDouble()) : null;
            (double, double)? facing = p.TryGetProperty("facing", out var fc) && fc.ValueKind == JsonValueKind.Array ? (fc[0].GetDouble(), fc[1].GetDouble()) : null;
            int? capacity = p.TryGetProperty("capacity", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : null;
            list.Add(new PoiFeature(Str(p, "poiKind") ?? "", c[0].GetDouble(), c[1].GetDouble(), Str(p, "tag") ?? "", Str(p, "name"), entrance, facing, capacity));
        }
        return list;
    }

    private IEnumerable<JsonElement> Features(string relative)
    {
        using var doc = JsonDocument.Parse(File.ReadAllBytes(PathOf(relative)));
        foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray()) yield return f.Clone();
    }

    private static double? Num(JsonElement p, string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    private static string? Str(JsonElement p, string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static List<(double X, double Y)> Ring(JsonElement coords)
    {
        var ring = new List<(double, double)>(coords.GetArrayLength());
        foreach (var c in coords.EnumerateArray()) ring.Add((c[0].GetDouble(), c[1].GetDouble()));
        return ring;
    }

    internal static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}

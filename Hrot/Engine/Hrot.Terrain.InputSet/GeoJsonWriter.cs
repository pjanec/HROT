using System.Text.Json;

namespace Hrot.Terrain.InputSet;

/// <summary>Writes buildings, loose openings, areas, walls and empty collections in the input set's GeoJSON layout (compact JSON).</summary>
public static class GeoJsonWriter
{
    private const string FrameNote = "local metres of the terrain frame (see manifest)";
    private const string ZNote = "absolute";
    private const string HeadingNote = "compass degrees, 0 = north (+y), clockwise, outward";

    public static void WriteBuildings(string path, IReadOnlyList<Building> b)
    {
        WriteCollection(path, null, w =>
        {
            foreach (var building in b)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", "Polygon");
                w.WriteStartArray("coordinates");
                WriteRing(w, building.Footprint);
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                w.WriteString("id", building.Id);
                w.WriteNumber("baseZ", building.BaseZ);
                w.WriteNumber("height", building.Height);
                w.WriteString("roof", building.Roof);
                if (building.Roof == "pitched" && building.RidgeZ is double ridge) w.WriteNumber("ridgeZ", ridge);
                if (building.Material != null) w.WriteString("material", building.Material);
                if (!building.Enterable) w.WriteBoolean("enterable", false);   // R-4193: solid (garages, sheds); absent = enterable
                w.WriteStartArray("storeyZ");
                foreach (var z in building.StoreyZ) w.WriteNumberValue(z);
                w.WriteEndArray();
                w.WriteStartArray("openings");
                foreach (var o in building.Openings)
                {
                    w.WriteStartObject();
                    w.WriteString("type", o.Type);
                    w.WriteNumber("x", o.X);
                    w.WriteNumber("y", o.Y);
                    w.WriteNumber("z", o.Z);
                    w.WriteNumber("heading", o.Heading);
                    w.WriteNumber("storey", o.Storey);
                    if (o.DoorKind != null) w.WriteString("doorKind", o.DoorKind);   // ⭐ CE-13304
                    if (o.Width is double ow) w.WriteNumber("width", ow);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    public static void WriteUnassigned(string path, IReadOnlyList<Opening> u)
    {
        WriteCollection(path, null, w =>
        {
            foreach (var o in u)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", "Point");
                w.WriteStartArray("coordinates");
                w.WriteNumberValue(o.X);
                w.WriteNumberValue(o.Y);
                w.WriteNumberValue(o.Z);
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                w.WriteString("type", o.Type);
                w.WriteNumber("heading", o.Heading);
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    /// <summary>Polygon features with a single property: kind (water, scrub) or density (woods).</summary>
    public static void WriteAreas(string path, IReadOnlyList<AreaFeature> areas)
    {
        WriteCollection(path, null, w =>
        {
            foreach (var a in areas)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", "Polygon");
                w.WriteStartArray("coordinates");
                WriteRing(w, a.Ring);
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                if (a.Kind != null) w.WriteString("kind", a.Kind);
                if (a.Density is double d) w.WriteNumber("density", d);
                if (a.Look is string lk) w.WriteString("look", lk);   // ⭐ CE-12023
                if (a.Depth is double dp) w.WriteNumber("depth", dp);   // ⭐ CE-13092 — a water body's authored depth / slope / still level
                if (a.Slope is double sl) w.WriteNumber("slope", sl);
                if (a.Level is double lv) w.WriteNumber("level", lv);
                if (a.Bank is double bk) w.WriteNumber("bank", bk);   // ⭐ CE-5105 — an authored bank slope
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    /// <summary>⭐ CE-5070 — the bridges' piers (<see cref="InputSetLayout.Piers"/>): a Point per exact pier, a geometry-less feature per count.</summary>
    public static void WritePiers(string path, IReadOnlyList<PierFeature> piers)
    {
        WriteCollection(path, null, w =>
        {
            foreach (var p in piers)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                if (p.At is { } at)
                {
                    w.WriteStartObject("geometry");
                    w.WriteString("type", "Point");
                    w.WriteStartArray("coordinates"); w.WriteNumberValue(at.X); w.WriteNumberValue(at.Y); w.WriteEndArray();
                    w.WriteEndObject();
                }
                else w.WriteNull("geometry");
                w.WriteStartObject("properties");
                if (p.Bridge != null) w.WriteString("bridge", p.Bridge);
                if (p.Count is int n) w.WriteNumber("piers", n);
                if (p.Across is double a) w.WriteNumber("across", a);
                if (p.Along is double l) w.WriteNumber("along", l);
                if (p.HeadingDeg is double h) w.WriteNumber("headingDeg", h);
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    /// <summary>⭐ CE-13304 — the points of interest (<see cref="InputSetLayout.Pois"/>): a Point each, <c>properties: { poiKind, tag, name?, entrance? }</c>.</summary>
    public static void WritePois(string path, IReadOnlyList<PoiFeature> pois)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        WriteCollection(path, null, w =>
        {
            foreach (var p in pois)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", "Point");
                w.WriteStartArray("coordinates"); w.WriteNumberValue(p.X); w.WriteNumberValue(p.Y); w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                w.WriteString("poiKind", p.Kind);
                w.WriteString("tag", p.Tag);
                if (p.Name != null) w.WriteString("name", p.Name);
                if (p.Entrance is { } e) { w.WriteStartArray("entrance"); w.WriteNumberValue(e.X); w.WriteNumberValue(e.Y); w.WriteEndArray(); }
                if (p.Facing is { } f) { w.WriteStartArray("facing"); w.WriteNumberValue(f.X); w.WriteNumberValue(f.Y); w.WriteEndArray(); }   // ⭐ CE-13480
                if (p.Capacity is { } c) w.WriteNumber("capacity", c);
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    /// <summary>LineString features: <c>properties: { height, thickness, kind }</c>; an empty list writes an empty collection with the note.</summary>
    public static void WriteWalls(string path, IReadOnlyList<WallFeature> walls, string? emptyNote = null)
    {
        if (walls.Count == 0) { WriteCollection(path, emptyNote, _ => { }); return; }
        WriteCollection(path, null, w =>
        {
            foreach (var wl in walls)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", "LineString");
                w.WriteStartArray("coordinates");
                foreach (var (x, y) in wl.Line) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                w.WriteNumber("height", wl.Height);
                w.WriteNumber("thickness", wl.Thickness);
                w.WriteString("kind", wl.Kind);
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });
    }

    /// <summary>⭐ CE-13152 — the ground features (§10.11) <see cref="InputSetReader.ReadGround"/> reads.</summary>
    public static void WriteGround(string path, IReadOnlyList<GroundFeature> ground)
        => WriteCollection(path, null, w =>
        {
            foreach (var g in ground)
            {
                w.WriteStartObject();
                w.WriteString("type", "Feature");
                w.WriteStartObject("geometry");
                w.WriteString("type", g.Area ? "Polygon" : "LineString");
                w.WriteStartArray("coordinates");
                if (g.Area) w.WriteStartArray();
                foreach (var (x, y) in g.Area ? g.Points.Append(g.Points[0]) : g.Points) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
                if (g.Area) w.WriteEndArray();
                w.WriteEndArray();
                w.WriteEndObject();
                w.WriteStartObject("properties");
                w.WriteString("mode", g.Mode);
                if (g.Value is double v) w.WriteNumber("value", v);
                if (g.Width is double wd) w.WriteNumber("width", wd);
                if (g.Label != null) w.WriteString("label", g.Label);
                if (g.Order != 0) w.WriteNumber("order", g.Order);
                w.WriteEndObject();
                w.WriteEndObject();
            }
        });

    public static void WriteEmpty(string path, string note) => WriteCollection(path, note, _ => { });

    private static void WriteRing(Utf8JsonWriter w, IReadOnlyList<(double X, double Y)> ring)
    {
        w.WriteStartArray();
        foreach (var (x, y) in ring)
        {
            w.WriteStartArray();
            w.WriteNumberValue(x);
            w.WriteNumberValue(y);
            w.WriteEndArray();
        }
        w.WriteEndArray();
    }

    private static void WriteCollection(string path, string? note, Action<Utf8JsonWriter> features)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
        using var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = false });
        w.WriteStartObject();
        w.WriteString("type", "FeatureCollection");
        w.WriteStartObject("hrotInput");
        w.WriteString("frame", FrameNote);
        w.WriteString("z", ZNote);
        w.WriteString("heading", HeadingNote);
        w.WriteEndObject();
        if (note != null) w.WriteString("note", note);
        w.WriteStartArray("features");
        features(w);
        w.WriteEndArray();
        w.WriteEndObject();
    }
}

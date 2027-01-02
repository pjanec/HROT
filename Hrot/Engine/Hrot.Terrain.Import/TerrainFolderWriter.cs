using Fdp.Toolkit.Terrain;
using System.Text;
using System.Text.Json;
using Fdp.Modules.Geographic.Transforms;

namespace Hrot.Terrain.Import;

/// <summary>A wall, fence or hedge for the world file (terrain-local).</summary>
internal sealed record WorldWall(IReadOnlyList<(double X, double Y)> Line, double Height, double Thickness, string Kind, string Material);

/// <summary>⭐ <c>CE-5095</c> — a sparse terrain's ground in the world file (§12): the ring width, the outer's store and each inset's (names beside the world file).</summary>
/// <summary>A sparse terrain's ground: the ring, the outer store, its steep store (null: nothing steeper than a vehicle's limit) and the inset stores.</summary>
internal sealed record SparseGround(double RingM, string Outer, IReadOnlyList<(string Name, string File)> Insets, string? Steep = null, float SeaLevel = float.NaN);

/// <summary>
/// ⭐ The terrain folder as <c>scripts/terrain-from-sumo.py</c> writes it, in C#: <c>terrain.json</c> (name, origin, world, sumoNet + anchor),
/// <c>&lt;name&gt;.world.geojson</c> (the <c>hrot</c> block, features), <c>buildings/&lt;id&gt;.building.json</c>, the net copied unchanged, the height store.
/// I-b: <c>origin</c> = the lat / lon of the terrain's (0, 0) AND the exact <c>frame</c> (UTM zone, hemisphere, e0, n0 and the corner) beside it —
/// the terrain definition parser reads only the keys it knows, so the extra key is tolerated.
/// </summary>
internal static class TerrainFolderWriter
{
    public static void WriteTemplate(string folder, string templateName, string json)
    {
        string dir = Path.Combine(folder, "buildings");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, templateName + ".building.json"), json, new UTF8Encoding(false));
    }

    public static void WriteWorld(string path, string description, double width, double height, string? heightGrid,
                                  IReadOnlyList<WorldWater> water, IReadOnlyList<Wood> woods,
                                  IReadOnlyList<BuiltBuilding> buildings, IReadOnlyList<WorldWall> walls, IReadOnlyList<(double X, double Y)> trees,
                                  IReadOnlyList<EntranceSteps.Ramp>? entrances = null,
                                  IReadOnlyList<(string Structure, IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Part> Parts)>? bridges = null,
                                  IReadOnlyList<GroundFeature>? ground = null,
                                  IReadOnlyList<(string Structure, IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Pier> Piers)>? piers = null,
                                  SparseGround? sparse = null,
                                  IReadOnlyList<IReadOnlyList<(double X, double Y)>>? builtUp = null,
                                  IReadOnlyList<IReadOnlyList<(double X, double Y)>>? sand = null,
                                  IReadOnlyList<IReadOnlyList<(double X, double Y)>>? scrub = null,
                                  IReadOnlyList<PoiFeature>? pois = null)
    {
        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16);
        using var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = false });
        w.WriteStartObject();
        w.WriteString("type", "FeatureCollection");
        w.WriteStartObject("hrot");
        w.WriteNumber("schemaVersion", sparse == null ? 1 : 2);
        w.WriteStartArray("bounds"); w.WriteNumberValue(0); w.WriteNumberValue(0); w.WriteNumberValue(width); w.WriteNumberValue(height); w.WriteEndArray();
        w.WriteNumber("groundZ", 0);
        w.WriteString("description", description);
        if (heightGrid != null) w.WriteString("heightGrid", heightGrid);
        if (sparse != null)   // ⭐ CE-5095 (D4) — no top-level heightGrid: the insets ARE the fine ground, the outer is round them; an inset's rect is its store's extent
        {
            w.WriteNumber("ringM", sparse.RingM);
            w.WriteStartObject("outer"); w.WriteString("heightGrid", sparse.Outer); if (sparse.Steep != null) w.WriteString("steep", sparse.Steep);
            if (float.IsFinite(sparse.SeaLevel)) w.WriteNumber("seaLevel", Math.Round(sparse.SeaLevel, 3));   // ⭐ CE-5098 — the sea round the insets
            w.WriteEndObject();
            w.WriteStartArray("insets");
            foreach (var (name, file) in sparse.Insets) { w.WriteStartObject(); w.WriteString("name", name); w.WriteString("heightGrid", file); w.WriteEndObject(); }
            w.WriteEndArray();
        }
        // ⭐ CE-12022 (Terrain Import UTM §10.11; DESIGN_Earthworks_V_Trench VT-8, R-4410) — an authored TRENCH or FOXHOLE line is a placed FEATURE, not a raw
        //   ground shape: the world's `ground` mode "ditch" is still the old banked strip, while the feature (hrot.features, CE-13038) expands on load into the
        //   V, its board floor, its fighting positions and climb links — the ONE expansion a scenario's trench goes through. Nothing expanded is written.
        var vLines = new List<(GroundFeature G, int Index)>();
        var plain = new List<GroundFeature>();
        int earthwork = 0;
        foreach (var g in ground ?? Array.Empty<GroundFeature>())
        {
            if (IsVEarthwork(g) || IsRunway(g)) vLines.Add((g, earthwork)); else plain.Add(g);
            earthwork++;
        }
        if (vLines.Count > 0)
        {
            w.WriteStartArray(BaseFeatures.Key);
            foreach (var v in vLines) WriteVFeature(w, v.G, v.Index);
            w.WriteEndArray();
        }
        w.WriteEndObject();
        w.WriteStartArray("features");

        void Ring(IReadOnlyList<(double X, double Y)> ring)
        {
            w.WriteStartArray("coordinates"); w.WriteStartArray();
            foreach (var (x, y) in ring) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
            w.WriteStartArray(); w.WriteNumberValue(ring[0].X); w.WriteNumberValue(ring[0].Y); w.WriteEndArray();
            w.WriteEndArray(); w.WriteEndArray();
        }
        void Feature(Action props, string geomType, Action geom)
        {
            w.WriteStartObject();
            w.WriteString("type", "Feature");
            w.WriteStartObject("properties"); props(); w.WriteEndObject();
            w.WriteStartObject("geometry"); w.WriteString("type", geomType); geom(); w.WriteEndObject();
            w.WriteEndObject();
        }

        foreach (var ring in builtUp ?? Array.Empty<IReadOnlyList<(double X, double Y)>>())   // ⭐ CE-5096 — the outer's built-up areas (a sparse terrain)
            Feature(() => w.WriteString("kind", "builtup"), "Polygon", () => Ring(ring));
        int sn = 0;
        foreach (var ring in sand ?? Array.Empty<IReadOnlyList<(double X, double Y)>>())   // ⭐ CE-5503 — beaches: before the water, which wins where both hold a point
            Feature(() => { w.WriteString("kind", "surface"); w.WriteString("surface", "sand"); w.WriteString("label", "sand " + sn++); }, "Polygon", () => Ring(ring));
        int sc = 0;
        foreach (var ring in scrub ?? Array.Empty<IReadOnlyList<(double X, double Y)>>())   // ⭐ CE-5502 — the set's scrub areas (read and dropped before)
            Feature(() => { w.WriteString("kind", "surface"); w.WriteString("surface", "scrub"); w.WriteString("label", "scrub " + sc++); }, "Polygon", () => Ring(ring));
        int i = 0;
        foreach (var body in water)
            Feature(() =>
            {
                w.WriteString("kind", "surface"); w.WriteString("surface", "water"); w.WriteString("label", (body.Kind ?? "water") + " " + i++);
                // ⭐ CE-13092 (DESIGN_Water_And_Boats §3a) — the body's kind, the still level the import took (before it carved the bed), an authored depth / slope
                if (Fdp.Toolkit.Terrain.WaterBed.KindOf(body.Kind, null) is string k) w.WriteString("water", k);
                if (float.IsFinite(body.Level)) w.WriteNumber("level", Math.Round(body.Level, 3));
                if (float.IsFinite(body.Depth)) w.WriteNumber("depth", body.Depth);
                if (float.IsFinite(body.Slope)) w.WriteNumber("slope", body.Slope);
            }, "Polygon", () => Ring(body.Ring));
        i = 0;
        foreach (var wd in woods)
            Feature(() => { w.WriteString("kind", "surface"); w.WriteString("surface", "forest"); w.WriteString("label", "wood " + i++); w.WriteNumber("density", wd.Density);
                              if (wd.Look != null) w.WriteString("look", wd.Look); },   // ⭐ CE-12023 — as an authored surface's "look" (tall-grass precedent): HROT ignores it
                    "Polygon", () => Ring(wd.Ring));
        foreach (var b in buildings)
        {
            if (b.Solid)
                Feature(() => { w.WriteString("kind", "building"); w.WriteNumber("height", b.SolidHeight); w.WriteNumber("baseZ", b.BaseZ); w.WriteNumber("floors", b.Floors);
                                w.WriteString("material", b.Material); w.WriteString("label", b.Id); }, "Polygon", () => Ring(b.Ring));
            else
                Feature(() => { w.WriteString("kind", "building"); w.WriteString("template", b.TemplateName); w.WriteString("label", b.Id);
                                w.WriteNumber("rotation", 0); w.WriteNumber("baseZ", b.BaseZ); }, "Point",
                        () => { w.WriteStartArray("coordinates"); w.WriteNumberValue(b.Origin.X); w.WriteNumberValue(b.Origin.Y); w.WriteEndArray(); });
            if (b.CapHeight > 0)   // I-h: a pitched roof = a flat roof + a SOLID cap from the eaves to the ridge — a template's and (ui, 2026-11-10) a solid building's alike
                Feature(() => { w.WriteString("kind", "building"); w.WriteNumber("height", b.CapHeight); w.WriteNumber("baseZ", b.CapBaseZ); w.WriteNumber("floors", 0);
                                w.WriteString("material", b.Material); w.WriteString("label", b.Id + "-roof"); }, "Polygon", () => Ring(b.Ring));
        }
        // ⭐ CE-5056 ④ — the entrance ramps: ground-relative (each vertex's z is its height above the ground under it; the foot's 0 is buried by the parser)
        foreach (var r in entrances ?? Array.Empty<EntranceSteps.Ramp>())
            Feature(() => { w.WriteString("kind", "ramp"); w.WriteString("zRef", "ground"); w.WriteBoolean("steps", true); w.WriteString("label", r.Building + "-steps"); }, "Polygon", () =>
            {
                w.WriteStartArray("coordinates"); w.WriteStartArray();
                void V((double X, double Y) p, double z) { w.WriteStartArray(); w.WriteNumberValue(Math.Round(p.X, 3)); w.WriteNumberValue(Math.Round(p.Y, 3)); w.WriteNumberValue(z); w.WriteEndArray(); }
                V(r.TopA, r.TopAboveA); V(r.TopB, r.TopAboveB); V(r.FootB, 0); V(r.FootA, 0); V(r.TopA, r.TopAboveA);
                w.WriteEndArray(); w.WriteEndArray();
            });
        // ⭐ CE-5057 / CE-11063 (DESIGN_Terrain_OSM_Bridges D-6) — the OSM bridges: the authored bridge's own parts (slabs, ramps) under one collapsible structure,
        //   ground-relative (each corner's z is its height above the ground under it — the deck runs straight between the banks over the valley)
        foreach (var (structure, parts) in bridges ?? Array.Empty<(string, IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Part>)>())
            for (int pi = 0; pi < parts.Count; pi++)
            {
                var q = parts[pi];
                string kind = q.Kind == Fdp.Toolkit.Terrain.TerrainWalkableKind.Ramp ? "ramp" : "slab";
                string label = structure + "/" + pi.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Feature(() => { w.WriteString("kind", kind); w.WriteString("zRef", "ground"); w.WriteString("structure", structure); w.WriteString("label", label); }, "Polygon", () =>
                {
                    w.WriteStartArray("coordinates"); w.WriteStartArray();
                    for (int c = 0; c <= 4; c++)
                    {
                        var (at, above) = q[c % 4];
                        w.WriteStartArray(); w.WriteNumberValue(Math.Round(at.X, 3)); w.WriteNumberValue(Math.Round(at.Y, 3)); w.WriteNumberValue(Math.Round(above, 3)); w.WriteEndArray();
                    }
                    w.WriteEndArray(); w.WriteEndArray();
                });
            }
        // ⭐ CE-5070 (DESIGN_Terrain_OSM_Bridges §9 P-2, P-3) — the decks' PIERS: concrete prisms from their sunk foot up to the deck's underside (absolute baseZ); ⛔ no
        //   "structure": a pier stands when its deck falls (user). Labelled <deck>/pier/<k> — what Unreal reads to draw HROT's piers.
        foreach (var (structure, list) in piers ?? Array.Empty<(string, IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Pier>)>())
            for (int k = 0; k < list.Count; k++)
            {
                var pr = list[k];
                string label = structure + "/pier/" + k.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Feature(() => { w.WriteString("kind", "prism"); w.WriteString("material", "concrete"); w.WriteNumber("height", Math.Round(pr.TopZ - pr.BaseZ, 3)); w.WriteNumber("baseZ", Math.Round(pr.BaseZ, 3)); w.WriteString("label", label); }, "Polygon", () =>
                {
                    w.WriteStartArray("coordinates"); w.WriteStartArray();
                    for (int c = 0; c <= 4; c++) { var at = pr.Footprint[c % 4]; w.WriteStartArray(); w.WriteNumberValue(Math.Round(at.X, 3)); w.WriteNumberValue(Math.Round(at.Y, 3)); w.WriteEndArray(); }
                    w.WriteEndArray(); w.WriteEndArray();
                });
            }
        foreach (var wl in walls)
            Feature(() => { w.WriteString("kind", wl.Kind); w.WriteNumber("height", wl.Height); w.WriteNumber("thickness", wl.Thickness); w.WriteString("material", wl.Material); },
                    "LineString", () =>
                    {
                        w.WriteStartArray("coordinates");
                        foreach (var (x, y) in wl.Line) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
                        w.WriteEndArray();
                    });
        // ⭐ CE-12020 (Terrain Import UTM §10.11) — the input set's AUTHORED earthworks as the terrain's own `ground` features (terrain-local); the world carves them on load (R-11028)
        foreach (var g in plain)
            Feature(() =>
            {
                w.WriteString("kind", "ground"); w.WriteString("mode", g.Mode);
                // a preset line (ditch / at-ditch / foxhole / berm) with no value gets its PRESET's depth — the world reads a missing value as 0, so the
                // writer resolves it exactly as a scenario's feature does (FeatureKinds: pad > 0 ? pad : preset.Depth)
                double? value = g.Value ?? (!g.Area && DitchPresets.Of(g.Mode) is { } preset ? preset.Depth : null);
                if (value is double v) w.WriteNumber("value", v);
                if (g.Width is double wd) w.WriteNumber("width", wd);
                if (g.Order != 0) w.WriteNumber("order", g.Order);
                if (g.Label != null) w.WriteString("label", g.Label);
            }, g.Area ? "Polygon" : "LineString", () =>
            {
                if (g.Area) { Ring(g.Points); return; }
                w.WriteStartArray("coordinates");
                foreach (var (x, y) in g.Points) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
                w.WriteEndArray();
            });
        // ⭐ CE-13304 (DESIGN_Terrain_From_OSM §16) — the points of interest, terrain-local
        foreach (var p in pois ?? Array.Empty<PoiFeature>())
            Feature(() =>
            {
                w.WriteString("kind", "poi"); w.WriteString("poiKind", p.Kind); w.WriteString("tag", p.Tag);
                if (p.Name != null) w.WriteString("name", p.Name);
                if (p.Entrance is { } e) { w.WriteStartArray("entrance"); w.WriteNumberValue(e.X); w.WriteNumberValue(e.Y); w.WriteEndArray(); }
                if (p.Facing is { } f) { w.WriteStartArray("facing"); w.WriteNumberValue(f.X); w.WriteNumberValue(f.Y); w.WriteEndArray(); }   // ⭐ CE-13480
                if (p.Capacity is { } c) w.WriteNumber("capacity", c);
            }, "Point", () => { w.WriteStartArray("coordinates"); w.WriteNumberValue(p.X); w.WriteNumberValue(p.Y); w.WriteEndArray(); });
        foreach (var (x, y) in trees)
            Feature(() => w.WriteString("kind", "tree"), "Point", () => { w.WriteStartArray("coordinates"); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); });
        w.WriteEndArray();
        w.WriteEndObject();
    }

    /// <summary>⭐ <c>CE-5060</c> — THE one rule for an imported terrain's origin: the geodetic point of its (0, 0) — the input set's south-west corner
    /// (<paramref name="swX"/>, <paramref name="swY"/>) in <paramref name="frame"/>. Written by <see cref="WriteTerrainJson"/> and read ahead of an
    /// import by <c>SourceImport.TryReadInputDefinition</c>, so both answer the same origin by construction.</summary>
    public static (double Lat, double Lon) OriginOf(UtmFrame frame, double swX, double swY) => Utm.ToGeodetic(frame.E0 + swX, frame.N0 + swY, frame.Zone, frame.South);

    public static void WriteTerrainJson(string path, string name, string worldFile, UtmFrame frame, double swX, double swY, string? netFile, double anchorX, double anchorY, string? roadsFile = null, string? inputManifestSha256 = null, int importerRevision = 0,
                                        IReadOnlyList<Fdp.Toolkit.Terrain.OverlayBridge>? bridges = null, IReadOnlyList<string>? warnings = null)
    {
        var (lat, lon) = OriginOf(frame, swX, swY);
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("$comment", "Generated by hrot-terrain-import (CE-4368) from an input set. origin = the lat / lon of the terrain's (0, 0) (the south-west corner of the set's bounds); " +
                                      "frame = the exact UTM frame of that corner (for the UtmTransform); the SUMO net is placed by an anchor (E1b).");
            w.WriteNumber("schemaVersion", 2);
            w.WriteStartObject("origin"); w.WriteNumber("lat", lat); w.WriteNumber("lon", lon); w.WriteNumber("alt", 0.0); w.WriteEndObject();
            w.WriteStartObject("frame");
            w.WriteStartObject("utm"); w.WriteNumber("zone", frame.Zone); w.WriteString("hemisphere", frame.South ? "S" : "N");
            w.WriteNumber("e0", frame.E0); w.WriteNumber("n0", frame.N0); w.WriteEndObject();
            w.WriteStartArray("corner"); w.WriteNumberValue(swX); w.WriteNumberValue(swY); w.WriteEndArray();
            w.WriteEndObject();
            w.WriteString("name", name);
            w.WriteString("world", worldFile);
            // ⭐ CE-11037 (UTM §13 F-4) — the sha256 of the input set's manifest.json this folder was imported from: a changed input is told by it (the manifest hashes every file)
            if (inputManifestSha256 != null) w.WriteString("inputManifestSha256", inputManifestSha256);
            if (importerRevision > 0) w.WriteNumber(SourceImport.RecordedRevisionKey, importerRevision);   // ⭐ CE-5056 — what generated it (a changed generator re-imports)
            if (roadsFile != null) { w.WriteStartArray("roadNetworks"); w.WriteStringValue(roadsFile); w.WriteEndArray(); }   // ⭐ CE-6001 — the vehicles' road graph, from the same net
            if (netFile != null)
            {
                w.WriteStartObject("sumoNet");
                w.WriteString("file", netFile);
                w.WriteStartArray("anchor"); w.WriteNumberValue(anchorX); w.WriteNumberValue(anchorY); w.WriteEndArray();
                w.WriteEndObject();
            }
            if (bridges is { Count: > 0 })   // ⭐ CE-11075 — one row per OSM deck, the overlay header's shape (TerrainOverlayHeader.ParseBridges reads both)
            {
                w.WriteStartArray("bridges");
                foreach (var b in bridges)
                {
                    w.WriteStartObject();
                    w.WriteString("key", b.Key); w.WriteBoolean("snapped", b.Snapped);
                    w.WriteStartArray("segments"); foreach (int s in b.Segments) w.WriteNumberValue(s); w.WriteEndArray();
                    w.WriteStartArray("sumoEdges"); foreach (var e in b.SumoEdges) w.WriteStringValue(e); w.WriteEndArray();
                    w.WriteEndObject();
                }
                w.WriteEndArray();
            }
            if (warnings is { Count: > 0 })   // ⭐ CE-5133 — what the import went on without; TerrainDefinition.Warnings
            {
                w.WriteStartArray("warnings");
                foreach (var x in warnings) w.WriteStringValue(x);
                w.WriteEndArray();
            }
            w.WriteEndObject();
        }
        File.WriteAllText(path, Encoding.UTF8.GetString(ms.ToArray()).Replace("\r\n", "\n") + "\n", new UTF8Encoding(false));
    }
    /// <summary>⭐ CE-12022 — an authored line that is an earthwork for PEOPLE (a trench, a foxhole, a dugout): it becomes a V-trench feature (<see cref="BaseFeatures"/>).
    /// The anti-tank ditch, the berm and every area mode stay raw ground shapes.</summary>
    public static bool IsVEarthwork(GroundFeature g) => !g.Area && g.Mode is "ditch" or "foxhole" or "dugout";   // a dugout: a foxhole + its thin roof (VT-6)

    /// <summary>⭐ CE-13152 — a RUNWAY line (from OSM, or authored by hand): a placed feature too, expanded on load by the one runway maker (<c>FeatureExpander.Runway</c>).</summary>
    public static bool IsRunway(GroundFeature g) => !g.Area && g.Mode == "runway";

    private static void WriteVFeature(Utf8JsonWriter w, GroundFeature g, int index)
    {
        w.WriteStartObject();
        if (IsRunway(g))
        {
            w.WriteString("key", $"runway-{index}");
            w.WriteString("kind", nameof(TerrainFeature.Runway));
            if (g.Width is double width) w.WriteNumber("pad", width);
            w.WriteStartArray("points");
            foreach (var (x, y) in g.Points) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
            w.WriteEndArray();
            w.WriteEndObject();
            return;
        }
        w.WriteString("key", $"earthwork-{index}");
        w.WriteString("kind", "ground");
        w.WriteString("template", g.Mode);
        if (g.Value is double depth) w.WriteNumber("pad", depth);   // the V's depth; none => the design's (DitchPresets.VDepth)
        if (g.Mode is "foxhole" or "dugout")
        {
            // a foxhole is placed by its centre and heading (FeatureKinds.FoxholeV: heading 0 = north, clockwise; the V runs along it)
            var a = g.Points[0]; var b = g.Points[^1];
            w.WriteStartArray("at"); w.WriteNumberValue((a.X + b.X) / 2); w.WriteNumberValue((a.Y + b.Y) / 2); w.WriteEndArray();
            double heading = Math.Atan2(b.X - a.X, b.Y - a.Y) * 180 / Math.PI;
            w.WriteNumber("headingDeg", Math.Round(heading < 0 ? heading + 360 : heading, 3));
        }
        else
        {
            w.WriteStartArray("points");
            foreach (var (x, y) in g.Points) { w.WriteStartArray(); w.WriteNumberValue(x); w.WriteNumberValue(y); w.WriteEndArray(); }
            w.WriteEndArray();
        }
        w.WriteEndObject();
    }
}

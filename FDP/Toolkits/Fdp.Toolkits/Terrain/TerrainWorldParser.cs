using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ Parses a terrain WORLD file — a GeoJSON <c>FeatureCollection</c> in the engine's local metres
    /// (X east, Y north, optional Z up) — into a <see cref="TerrainWorld"/>.
    ///
    /// <para><b>Feature kinds</b> (<c>properties.kind</c>):</para>
    /// <list type="table">
    ///   <item><term><c>building</c></term><description>Polygon → solid prism <c>baseZ</c>..<c>baseZ+height</c>; <c>floors</c>, <c>label</c> optional</description></item>
    ///   <item><term><c>wall</c></term><description>LineString + <c>thickness</c> → one thin prism per segment</description></item>
    ///   <item><term><c>slab</c></term><description>Polygon with Z per vertex (or <c>z</c>) → walkable floor</description></item>
    ///   <item><term><c>ramp</c></term><description>Polygon with Z per vertex → sloped walkable link</description></item>
    ///   <item><term><c>surface</c></term><description>Polygon + <c>surface</c> = open / forest / water (⛔ road retired, CE-3128 — roads are the road graph)</description></item>
    /// </list>
    ///
    /// <para>⛔ <b>Fails loudly</b> on anything it does not understand — an unknown kind, a polygon with
    /// holes, a missing height — rather than silently dropping a wall a unit would then walk through
    /// (the <c>BP-526</c> precedent for the definition parser).</para>
    /// <para>⭐ GeoJSON's WGS84 rule is deliberately NOT followed: coordinates are local metres
    /// (user, 2026-10-03: <i>"small numbers over large ones"</i>).</para>
    /// 📄 docs/DESIGN_Terrain_World.md §2.
    /// </summary>
    public static class TerrainWorldParser
    {
        /// <summary>The <c>hrot.schemaVersion</c> this build writes and understands.</summary>
        /// <para>⭐ <c>CE-5093</c> / <c>CE-5094</c> (sparse terrain, D4 R-5077): 2 = a world with an <c>outer</c> and / or <c>insets</c> — such a world MUST say 2, so a build
        /// that understands only 1 refuses it loudly instead of loading its fine grid alone.</para>
        public const int CurrentSchemaVersion = 2;

        /// <summary>Margin added around the features when the file declares no bounds.</summary>
        public const float DefaultBoundsMargin = 50f;

        public static TerrainWorld Parse(string geojson) => Parse(geojson, name: null);

        /// <summary>Parses <paramref name="geojson"/> and stamps the terrain's catalog <paramref name="name"/> on it.</summary>
        public static TerrainWorld Parse(string geojson, string? name) => Parse(geojson, name, assets: null);

        /// <summary>
        /// ⭐ Stage 1 — as above, with the side files a world may reference: building templates and the material library
        /// (<see cref="TerrainAssets.ForFolder"/> for a terrain folder). <c>null</c> ⇒ the shared materials and no templates
        /// (a world that places a template then fails loudly, naming it).
        /// </summary>
        public static TerrainWorld Parse(string geojson, string? name, TerrainAssets? assets) => Parse(geojson, name, assets, groundOf: null);

        /// <summary>
        /// ⭐ CE-5014 — as above, for an OVERLAY: a document that names no height grid of its own stands its pieces (a wall, a fence, a tree, a prism, a slab's
        /// vertices) on <paramref name="groundOf"/> — the BASE terrain's relief it is merged onto — instead of the flat <c>groundZ</c>. 📐 Measured: without it a fence
        /// drawn on a 50 m hill baked at base 0, under the ground. The result's <see cref="TerrainWorld.Height"/> stays the document's own (null): the merge keeps the base's.
        /// </summary>
        public static TerrainWorld Parse(string geojson, string? name, TerrainAssets? assets, TerrainWorld? groundOf) => Parse(geojson, name, assets, groundOf, carveOwnGround: false);

        /// <summary>
        /// ⭐ <c>CE-11122</c> (R-11028) — as above; with <paramref name="carveOwnGround"/> the world's OWN <c>ground</c> features (ditch / foxhole / raise / lower / level) are applied to its height grid as the world is built — by the
        /// same <see cref="GroundShapes.Apply"/> a scenario overlay's shapes go through at <see cref="TerrainWorldMerge.Merge"/> (a flat terrain gets <see cref="TerrainWorldMerge.FlatGrid"/>; a shape stops at a road
        /// corridor, leaves the world's buildings as islands, and the touched corridors are re-levelled). ONLY the BASE load path (<see cref="TerrainFolderWorld.ReadWorld"/>) passes it: an overlay's shapes are carved by the merge, once,
        /// onto the (already carved) base — the merge never re-applies the base's. No shapes ⇒ the grid is exactly the one read.
        /// </summary>
        public static TerrainWorld Parse(string geojson, string? name, TerrainAssets? assets, TerrainWorld? groundOf, bool carveOwnGround)
        {
            assets ??= TerrainAssets.None;
            var materials = assets.Materials;
            if (string.IsNullOrWhiteSpace(geojson))
                throw new ArgumentException("Terrain world file is empty.", nameof(geojson));

            JsonNode? root;
            try { root = JsonNode.Parse(geojson); }
            catch (JsonException ex)
            {
                throw new ArgumentException($"Terrain world file is not valid JSON: {ex.Message}", nameof(geojson), ex);
            }

            if (root is not JsonObject obj || (string?)obj["type"] != "FeatureCollection")
                throw new ArgumentException("Terrain world root must be a GeoJSON FeatureCollection.", nameof(geojson));

            var meta = obj["hrot"] as JsonObject;
            int version = meta?["schemaVersion"]?.GetValue<int>() ?? CurrentSchemaVersion;
            if (version <= 0 || version > CurrentSchemaVersion)
                throw new ArgumentException(
                    $"Terrain world schemaVersion {version} is not supported by this build (understands 1..{CurrentSchemaVersion}).",
                    nameof(geojson));

            float groundZ = meta?["groundZ"] is JsonNode gz ? ReadFloat(gz, "hrot.groundZ") : 0f;
            // ⭐ CE-1034 H1 (TH-A) — the ground's relief: an ESRI ASCII grid beside the world file, named here. ⚠ Here, not in
            //   terrain.json: it REPLACES the groundZ above, and a world file must describe its whole ground (DESIGN_Terrain_Height §4b).
            TerrainHeightGrid? grid = null;
            if (meta?["heightGrid"] is JsonNode hg)
            {
                string file = (string?)hg ?? throw new ArgumentException("Terrain world hrot.heightGrid must be a file name.", nameof(geojson));
                if (file.EndsWith(TerrainHeightGrid.StoreSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    // ⭐ CE-4365 (L-3) — the binary height store (a large terrain at 1 m); the .asc stays for small terrains
                    using var store = assets.OpenFile?.Invoke(file)
                        ?? throw new ArgumentException($"Terrain world hrot.heightGrid: '{file}' was not found beside the world file.", nameof(geojson));
                    grid = TerrainHeightGrid.ReadStore(store, file);
                }
                else
                {
                    string text = assets.ReadFile?.Invoke(file)
                        ?? throw new ArgumentException($"Terrain world hrot.heightGrid: '{file}' was not found beside the world file.", nameof(geojson));
                    grid = TerrainHeightGrid.ParseAsciiGrid(text, file, groundZ);
                }
            }
            // ⭐⭐ CE-5094 (sparse terrain B4, §12, D4 R-5077) — the INSETS: hrot.insets = [{ "name": "village", "heightGrid": "<file>.heights" }, …] (binary stores beside
            //   the world file; an inset's rectangle IS its store's extent — no "rect"), and the OUTER ground round them: hrot.outer = { "heightGrid": "<file>.heights" }
            //   (the ring already baked into it). Both need schemaVersion 2; insets exclude a top-level heightGrid (one ground, one way).
            OuterGround? outer = null;
            if (meta?["outer"] is JsonObject outerMeta)
            {
                if (version < 2) throw new ArgumentException("Terrain world hrot.outer needs hrot.schemaVersion 2 (a sparse terrain).", nameof(geojson));
                outer = new OuterGround(ReadStoreNamed(outerMeta["heightGrid"], "hrot.outer.heightGrid", assets, geojson));
                if (outerMeta["steep"] is JsonNode steepNode)   // ⭐ CE-5095 (B4 ⑤) — hrot.outer.steep = "<file>.steep"
                {
                    string file = (string?)steepNode ?? throw new ArgumentException("Terrain world hrot.outer.steep must be a file name.", nameof(geojson));
                    using var store = assets.OpenFile?.Invoke(file)
                        ?? throw new ArgumentException($"Terrain world hrot.outer.steep: '{file}' was not found beside the world file.", nameof(geojson));
                    outer.AttachSteep(TerrainSteepGrid.ReadStore(store, file));
                }
                if (outerMeta["seaLevel"] is JsonNode seaNode)   // ⭐ CE-5098 (B7 ①) — the sea round the insets: hrot.outer.seaLevel = metres
                    outer.AttachSea(ReadFloat(seaNode, "hrot.outer.seaLevel"));
            }
            TerrainInset[]? insets = null;
            if (meta?["insets"] is JsonNode insetsNode)
            {
                if (version < 2) throw new ArgumentException("Terrain world hrot.insets needs hrot.schemaVersion 2 (a sparse terrain).", nameof(geojson));
                if (grid != null) throw new ArgumentException("Terrain world: hrot.insets and hrot.heightGrid exclude each other (a sparse terrain's fine ground is its insets).", nameof(geojson));
                var arr = insetsNode as JsonArray ?? throw new ArgumentException("Terrain world hrot.insets must be an array.", nameof(geojson));
                insets = new TerrainInset[arr.Count];
                var names = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < arr.Count; i++)
                {
                    var o = arr[i] as JsonObject ?? throw new ArgumentException($"Terrain world hrot.insets[{i}] must be an object.", nameof(geojson));
                    string iname = (string?)o["name"] ?? throw new ArgumentException($"Terrain world hrot.insets[{i}] needs a \"name\".", nameof(geojson));
                    if (!names.Add(iname)) throw new ArgumentException($"Terrain world hrot.insets: the name '{iname}' is used twice.", nameof(geojson));
                    var g = ReadStoreNamed(o["heightGrid"], $"hrot.insets[{i}].heightGrid", assets, geojson);
                    insets[i] = new TerrainInset { Name = iname, Min = g.Origin, Max = g.Max, Height = g };
                }
            }
            // ⭐ TH-C — a piece with no explicit baseZ stands on the LOWEST ground under it (no gap on the downhill side)
            var ground = ParseGround.Of(grid, groundOf, insets, outer);   // ⭐ CE-5014 — an overlay stands on its base's relief; ⭐ CE-5094 — the base's COMPOSED ground (its insets)
            float GroundUnder(IReadOnlyList<Vector2> polygon) => ground?.LowestUnder(polygon) ?? groundZ;
            var buried = new List<BuriedVolume>();   // ⭐ CE-3593 — the storeys of the buried buildings that reach under the ground
            float GroundAlong(IReadOnlyList<Vector2> line) => ground?.LowestAlong(line) ?? groundZ;

            List<string>? warnings = null;
            var sink = new TerrainBuildingExpander.Sink();
            var prisms = sink.Prisms;
            var walkables = sink.Walkables;
            var surfaces = new List<TerrainSurface>();
            var builtUp = new List<Vector2[]>();   // ⭐ CE-5096 — the outer's built-up areas
            var groundShapes = new List<GroundShape>();   // ⭐ CE-4592 (P-5)
            var roadCorridors = new List<RoadCorridor>();   // ⭐ CE-4592 (G-24)
            var runways = new List<TerrainRunway>();   // ⭐ CE-13133
            var pois = new List<TerrainPoi>();   // ⭐ CE-13304
            var removed = new List<string>();   // ⭐ CE-5025 BE-1 — base buildings this overlay removes
            // ⭐ O-2 (CE-4416) — "structure": "<key>" groups slab / ramp / polygon-building parts into ONE collapsible TerrainBuilding (no panels)
            var structures = new Dictionary<string, StructureAcc>(StringComparer.Ordinal);
            int StructureOf(JsonObject p, string where, IReadOnlyList<Vector2> plan, float minZ, float maxZ)
            {
                if (p["structure"] is not JsonNode sn) return -1;
                string key = (string?)sn ?? throw new ArgumentException($"Terrain world {where}: 'structure' must be a string key.");
                if (key.Length == 0) throw new ArgumentException($"Terrain world {where}: 'structure' must not be empty.");
                if (!structures.TryGetValue(key, out var acc))
                {
                    structures[key] = acc = new StructureAcc { Index = sink.Buildings.Count };
                    sink.Buildings.Add(new TerrainBuilding { Label = key, Solid = true });   // replaced with the grouped footprint once every part is read
                }
                acc.Add(plan, MathF.Min(minZ, GroundUnder(plan)), maxZ);   // the structure stands from the ground under it (the rubble mound's base)
                return acc.Index;
            }

            if (obj["features"] is not JsonArray features)
                throw new ArgumentException("Terrain world has no 'features' array.", nameof(geojson));

            int index = 0;
            foreach (var featureNode in features)
            {
                Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — the load advances (docs/DESIGN_Cluster_Load_Phase.md §12)
                string where = $"feature #{index++}";
                if (featureNode is not JsonObject feature)
                    throw new ArgumentException($"Terrain world {where} is not an object.");

                var props = feature["properties"] as JsonObject
                    ?? throw new ArgumentException($"Terrain world {where} has no 'properties'.");
                string kind = (string?)props["kind"]
                    ?? throw new ArgumentException($"Terrain world {where} has no 'properties.kind'.");
                var geometry = feature["geometry"] as JsonObject
                    ?? throw new ArgumentException($"Terrain world {where} ({kind}) has no 'geometry'.");
                string geomType = (string?)geometry["type"] ?? string.Empty;
                string? label = (string?)props["label"] ?? (string?)props["name"];
                where = label != null ? $"{where} '{label}'" : where;

                switch (kind)
                {
                    case "building" when geomType == "Point":
                    {
                        // ⭐ Stage 1 — an INSTANCE of a building template (§3a): the template by name (side file) or inline.
                        var pos = ReadPositions(new JsonArray(geometry["coordinates"]?.DeepClone()), where);
                        string? templateName = (string?)props["template"];
                        JsonObject template = props["building"] is JsonObject inline
                            ? inline
                            : templateName != null
                                ? assets.LoadTemplate(templateName, where)
                                : throw new ArgumentException($"Terrain world {where}: a Point building needs 'template' or an inline 'building'.");
                        var overrides = new Dictionary<string, TerrainDoorState>(StringComparer.Ordinal);
                        if (props["doors"] is JsonObject doors)
                            foreach (var (id, st) in doors)
                                overrides[id] = TerrainBuildingExpander.ParseDoorState((string?)st, $"{where}.doors.{id}");
                        var placement = new TerrainBuildingExpander.Placement(
                            new Vector2(pos[0].X, pos[0].Y),
                            props["rotation"] is JsonNode rot ? ReadFloat(rot, where + ".rotation") : 0f,
                            props["baseZ"] is JsonNode bz ? ReadFloat(bz, where + ".baseZ") : (float?)null,   // null ⇒ TH-C, resolved on the footprint
                            label ?? templateName ?? $"building-{sink.Buildings.Count}",
                            props["building"] is JsonObject ? null : templateName,
                            overrides, (string?)props["name"], Pad: props["pad"] is not null,   // ⭐ CE-4597 (G-5) — it stands on a pad
                            Buried: props["buried"]?.GetValue<bool>() == true);   // ⭐ CE-3593 — a buried building: explicit floor depth, no pad
                        int doorsBefore = sink.Doors.Count, buildingsBefore = sink.Buildings.Count;
                        TerrainBuildingExpander.Expand(template, placement, GroundUnder, materials, name, sink, where);
                        if (placement.Buried && sink.Buildings.Count > buildingsBefore)
                        {
                            var doorsAt = new List<Vector2>(); for (int di = doorsBefore; di < sink.Doors.Count; di++) doorsAt.Add(sink.Doors[di].Center);
                            var shortfalls = new List<string>();
                            var mouthPts = new List<Vector3>(); if (props["mouths"] is JsonArray ma) foreach (var mn in ma) if (mn is JsonArray mp && mp.Count >= 2) mouthPts.Add(new Vector3(mp[0]!.GetValue<float>(), mp[1]!.GetValue<float>(), mp.Count > 2 ? mp[2]!.GetValue<float>() : 0f));   // ⭐ CE-3601 — a corridor's open ends: x, y, half-width
                            buried.AddRange(TerrainBuildingExpander.BuriedVolumesOf(sink.Buildings[^1], sink.Buildings.Count - 1, (x, y) => ground?.Sample(x, y) ?? groundZ, doorsAt, shortfalls, mouthPts));
                            if (shortfalls.Count > 0) throw new ArgumentException($"Terrain world {where}: refused — " + string.Join("; ", shortfalls) + ".");   // ⭐ CE-3593 (D-11) — minimum earth, the shortfall named
                        }
                        break;
                    }
                    case "building":
                    {
                        // the solid special case — today's polygon building, unchanged
                        float? explicitBase = props["baseZ"] is JsonNode b ? ReadFloat(b, where + ".baseZ") : null;
                        float height = RequireFloat(props, "height", where);
                        int floors = props["floors"]?.GetValue<int>() ?? 0;
                        var material = materials.Get((string?)props["material"] ?? TerrainMaterialLibrary.DefaultMaterial, where);
                        foreach (var ring in OuterRings(geometry, geomType, where))
                        {
                            var flat = Flatten(ring);
                            float baseZ = explicitBase ?? GroundUnder(flat);
                            var pr = MakePrism(TerrainPrismKind.Building, flat, baseZ, baseZ + height, floors, label, where);
                            prisms.Add(new TerrainPrism
                            {
                                Kind = pr.Kind, Footprint = pr.Footprint, BaseZ = pr.BaseZ, TopZ = pr.TopZ, Floors = pr.Floors,
                                Label = pr.Label, Triangles = pr.Triangles, Min = pr.Min, Max = pr.Max, Material = material,
                                Building = StructureOf(props, where, pr.Footprint, pr.BaseZ, pr.TopZ),
                            });
                        }
                        break;
                    }
                    case "wall":
                    case "fence":
                    {
                        // ⭐ Stage 1 — a wall is a panel per segment (§3c M1: a fence is a wall whose default material is fence-wood);
                        //   its prisms are exactly the old thin prisms, now carrying a material.
                        if (geomType != "LineString")
                            throw new ArgumentException($"Terrain world {where}: a {kind} must be a LineString (got '{geomType}').");
                        float? explicitWallBase = props["baseZ"] is JsonNode b ? ReadFloat(b, where + ".baseZ") : null;
                        float height = RequireFloat(props, "height", where);
                        float thickness = props["thickness"] is JsonNode th ? ReadFloat(th, where + ".thickness")
                            : kind == "fence" ? 0.05f : 0.3f;
                        var material = materials.Get((string?)props["material"]
                            ?? (kind == "fence" ? TerrainMaterialLibrary.DefaultFenceMaterial : TerrainMaterialLibrary.DefaultMaterial), where);
                        var line = ReadPositions(geometry["coordinates"], where);
                        var openings = props["openings"] as JsonArray;
                        if (openings != null && line.Count != 2)
                            throw new ArgumentException($"Terrain world {where}: openings need a single-segment {kind} (got {line.Count - 1} segments).");
                        if (explicitWallBase is { } fixedBase || ground is null || openings != null)
                        {
                            // an explicit base, a flat world, or a wall with openings (an opening is placed along ONE panel): one panel per segment on one base
                            float baseZ = explicitWallBase ?? GroundAlong(line.Select(p => new Vector2(p.X, p.Y)).ToList());
                            for (int i = 0; i + 1 < line.Count; i++)
                                TerrainBuildingExpander.AddPanel(sink, new Vector2(line[i].X, line[i].Y), new Vector2(line[i + 1].X, line[i + 1].Y),
                                    thickness, baseZ, baseZ + height, material, openings, -1, -1, label, name, null, where);
                            break;
                        }
                        // ⭐ CE-5015 (user, `2026-11-16`: "the wall should follow the slope") — on relief a wall STEPS with the ground, as a garden wall on a hill is built: a segment
                        //   whose ground varies more than WallStepTolerance is cut into pieces of at most WallStepLength, each standing on the LOWEST ground under it (TH-C, no gap
                        //   downhill), its top the wall's height above that. A flat segment stays ONE panel. The pieces join end to end with one label: one wall line
                        //   (BuildingPanelIndex), its breaches mapped by geometry (TryMapBreach).
                        for (int i = 0; i + 1 < line.Count; i++)
                        {
                            var a = new Vector2(line[i].X, line[i].Y); var c = new Vector2(line[i + 1].X, line[i + 1].Y);
                            float len = Vector2.Distance(a, c);
                            int pieces = 1;
                            if (len > WallStepLength)
                            {
                                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                                int samples = Math.Max(2, (int)MathF.Ceiling(len / ground.CellAt(a.X, a.Y)) + 1);
                                for (int k = 0; k < samples; k++) { var q = Vector2.Lerp(a, c, k / (float)(samples - 1)); float z = ground.Sample(q.X, q.Y); lo = MathF.Min(lo, z); hi = MathF.Max(hi, z); }
                                if (hi - lo > WallStepTolerance) pieces = (int)MathF.Ceiling(len / WallStepLength);
                            }
                            for (int k = 0; k < pieces; k++)
                            {
                                var p0 = Vector2.Lerp(a, c, k / (float)pieces); var p1 = Vector2.Lerp(a, c, (k + 1) / (float)pieces);
                                float pieceBase = ground.LowestAlong(new[] { p0, p1 });
                                TerrainBuildingExpander.AddPanel(sink, p0, p1, thickness, pieceBase, pieceBase + height, material, null, -1, -1, label, name, null, where);
                            }
                        }
                        break;
                    }
                    case "tree":
                    {
                        // ⭐ CE-4369 (L-7, R-4190 T-1) — a LONE tree (one outside every wood): its trunk, an octagon prism of radius
                        //   `radius` (0.3 m) from the ground to `height` (10 m), material tree-trunk — in the object index, an obstacle in the
                        //   navmesh, cover for the cover build. ⛔ Trees inside a wood are the woods grid, never trunks (T-1).
                        if (geomType != "Point")
                            throw new ArgumentException($"Terrain world {where}: a tree must be a Point (got '{geomType}').");
                        var at = ReadPositions(new JsonArray(geometry["coordinates"]?.DeepClone()), where)[0];
                        float r = props["radius"] is JsonNode rn ? ReadFloat(rn, where + ".radius") : TreeTrunkRadius;
                        float h = props["height"] is JsonNode hn ? ReadFloat(hn, where + ".height") : TreeTrunkHeight;
                        var ring = new Vector2[8];
                        for (int k = 0; k < 8; k++)
                            ring[k] = new Vector2(at.X + r * MathF.Cos(k * MathF.PI / 4f), at.Y + r * MathF.Sin(k * MathF.PI / 4f));
                        float baseZ = props["baseZ"] is JsonNode bz ? ReadFloat(bz, where + ".baseZ") : GroundUnder(ring);
                        var trunk = MakePrism(TerrainPrismKind.Tree, ring, baseZ, baseZ + h, 0, label, where);
                        prisms.Add(new TerrainPrism
                        {
                            Kind = trunk.Kind, Footprint = trunk.Footprint, BaseZ = trunk.BaseZ, TopZ = trunk.TopZ, Floors = trunk.Floors,
                            Label = trunk.Label, Triangles = trunk.Triangles, Min = trunk.Min, Max = trunk.Max,
                            Material = materials.Get((string?)props["material"] ?? TreeTrunkMaterial, where),
                        });
                        break;
                    }
                    case "prism":
                    {
                        // ⭐ T-2 (CE-4429 G-3) — a SOLID of a material: a Polygon footprint, `height` (above `baseZ`, default the ground under it), `material`, `label`. What a static obstacle is in the terrain
                        //   (kind Wall, the sight / fire / navmesh solid), written into an overlay so baked CLUTTER (a car, sandbags, a crate) costs no entity. Not destructible (G-15).
                        if (geomType != "Polygon")
                            throw new ArgumentException($"Terrain world {where}: a prism must be a Polygon (got '{geomType}').");
                        float prismHeight = RequireFloat(props, "height", where);
                        var prismMaterial = materials.Get((string?)props["material"] ?? TerrainMaterialLibrary.DefaultMaterial, where);
                        foreach (var ring in OuterRings(geometry, geomType, where))
                        {
                            var flat = Flatten(ring);
                            float prismBase = props["baseZ"] is JsonNode pb ? ReadFloat(pb, where + ".baseZ") : GroundUnder(flat);
                            var pr = MakePrism(TerrainPrismKind.Wall, flat, prismBase, prismBase + prismHeight, 0, label, where);
                            prisms.Add(new TerrainPrism
                            {
                                Kind = pr.Kind, Footprint = pr.Footprint, BaseZ = pr.BaseZ, TopZ = pr.TopZ, Label = pr.Label, Triangles = pr.Triangles, Min = pr.Min, Max = pr.Max, Material = prismMaterial,
                            });
                        }
                        break;
                    }
                    case "slab":
                    case "ramp":
                    {
                        // ⭐ CE-1034 H5a (TH-I) — heights may be GROUND-RELATIVE: "aboveGround": h (every vertex h above the ground
                        //   under it), or "zRef": "ground" with the usual "z" / per-vertex Z read as heights above the ground.
                        //   Absolute Z (the default) is unchanged. 📄 docs/DESIGN_Terrain_Height.md §3.4.
                        float? aboveGround = props["aboveGround"] is JsonNode ag ? ReadFloat(ag, where + ".aboveGround") : null;
                        bool relative = aboveGround.HasValue || (string?)props["zRef"] == "ground";
                        float? flatZ = aboveGround ?? (props["z"] is JsonNode z ? ReadFloat(z, where + ".z") : null);
                        var walkableKind = kind == "ramp" ? TerrainWalkableKind.Ramp : TerrainWalkableKind.Slab;
                        foreach (var ring in OuterRings(geometry, geomType, where))
                        {
                            if (relative)
                                for (int i = 0; i < ring.Count; i++)
                                {
                                    float above = flatZ ?? ring[i].Z;
                                    // ⭐ TH-K — a RAMP's foot (a vertex AT the ground) is BURIED: sunk below the ground, so the walkable
                                    //   top surface is max(ground, ramp), joined along their intersection whatever the grid's
                                    //   triangulation — continuous for the navmesh's step and for SurfaceZ by construction.
                                    above = Buried(walkableKind, above);
                                    float under = ground?.Sample(ring[i].X, ring[i].Y) ?? groundZ;
                                    ring[i] = new Vector3(ring[i].X, ring[i].Y, under + above);
                                }
                            var walkable = MakeWalkable(walkableKind, ring, relative ? null : flatZ, where, (string?)props["material"]);
                            // ⭐ CE-5056 ④ — a flight of STEPS ("steps": true; the importer's entrance steps) is for feet: too steep for a vehicle by design, so no warning
                            if (walkableKind == TerrainWalkableKind.Ramp && props["steps"]?.GetValue<bool>() != true && MaxSlopeDegrees(walkable) > VehicleRampMaxSlopeDegrees)
                                (warnings ??= new List<string>()).Add(
                                    $"Terrain world {where}: ramp slope {MaxSlopeDegrees(walkable):F0}° is steeper than the vehicle navmesh's {VehicleRampMaxSlopeDegrees:F0}° — vehicles cannot use it.");
                            int structure = StructureOf(props, where, PlanOf(walkable), walkable.MinZ, walkable.MaxZ);
                            if (structure >= 0) walkable = WithBuilding(walkable, structure);
                            walkables.Add(walkable);
                        }
                        break;
                    }
                    case "ground":
                    {
                        // ⭐ CE-4592 (P-5, G-14) — an authored ground SHAPE (level / raise / lower an area); applied to the height grid where the world is merged
                        var mode = GroundShapes.ModeOf((string?)props["mode"] ?? "raise", where);
                        float value = props["value"] is JsonNode vn ? ReadFloat(vn, where + ".value") : 0f;
                        uint order = props["order"] is JsonNode on ? on.GetValue<uint>() : 0u;
                        string modeText = (string?)props["mode"] ?? "raise";
                        if (geomType == "LineString" && mode == GroundShapeMode.V)
                        {
                            // ⭐ CE-13036 (V-1, VT-1) — a V earthwork: its CENTRELINE is the shape; "obstacle" closes it to vehicles (a trench; a foxhole's walls close it by their slope)
                            var cl = ReadPositions(geometry["coordinates"], where).Select(p => new Vector2(p.X, p.Y)).ToArray();
                            groundShapes.Add(new GroundShape(mode, cl, value, order, (string?)props["label"] ?? "") { Obstacle = props["obstacle"]?.GetValue<bool>() ?? false, Group = (string?)props["group"] });
                            break;
                        }
                        if (geomType == "LineString" && DitchPresets.Of(modeText) is { } preset)
                        {
                            // ⭐ CE-4593 (P-6) — a ditch / foxhole: its line widened into quads
                            float width = props["width"] is JsonNode wn ? ReadFloat(wn, where + ".width") : preset.Width;
                            var line = ReadPositions(geometry["coordinates"], where).Select(p => new Vector2(p.X, p.Y)).ToList();
                            foreach (var quad in DitchPresets.Strip(line, width))
                                groundShapes.Add(new GroundShape(mode, quad, value, order, (string?)props["label"] ?? "") { Obstacle = preset.Obstacle });
                            break;
                        }
                        Vector4 axis = default; Vector2 axisZ = default;
                        if (mode == GroundShapeMode.Grade)
                        {
                            // ⭐ CE-13133 — a graded plane: its axis and the height at each end
                            if (props["axis"] is not JsonArray ax || ax.Count != 4 || props["zA"] is not JsonNode za || props["zB"] is not JsonNode zb)
                                throw new ArgumentException($"Terrain world {where}: a grade needs 'properties.axis' [x0, y0, x1, y1], 'zA' and 'zB'.");
                            axis = new Vector4(ReadFloat(ax[0]!, where + ".axis"), ReadFloat(ax[1]!, where + ".axis"), ReadFloat(ax[2]!, where + ".axis"), ReadFloat(ax[3]!, where + ".axis"));
                            axisZ = new Vector2(ReadFloat(za, where + ".zA"), ReadFloat(zb, where + ".zB"));
                        }
                        foreach (var ring in OuterRings(geometry, geomType, where))
                        {
                            var flatRing = Flatten(ring);
                            groundShapes.Add(new GroundShape(mode, flatRing, value, order, (string?)props["label"] ?? "") { Group = (string?)props["group"], Axis = axis, AxisZ = axisZ });
                        }
                        break;
                    }
                    case "runway":
                    {
                        // ⭐ CE-13133 (AF-16) — a row of the RUNWAY TABLE: the centreline between the thresholds (canonical order), the width and the height at each
                        if (geomType != "LineString") throw new ArgumentException($"Terrain world {where}: a runway is a LineString.");
                        if (props["width"] is not JsonNode rw || props["zA"] is not JsonNode rza || props["zB"] is not JsonNode rzb)
                            throw new ArgumentException($"Terrain world {where}: a runway needs 'properties.width', 'zA' and 'zB'.");
                        var line = ReadPositions(geometry["coordinates"], where);
                        if (line.Count != 2) throw new ArgumentException($"Terrain world {where}: a runway has two points (got {line.Count}).");
                        // the feature's key, without the part number
                        string part = (string?)props["label"] ?? ""; int slash = part.LastIndexOf('/');
                        runways.Add(new TerrainRunway(slash > 0 ? part[..slash] : part, new Vector3(line[0].X, line[0].Y, ReadFloat(rza, where + ".zA")), new Vector3(line[1].X, line[1].Y, ReadFloat(rzb, where + ".zB")),
                                                      ReadFloat(rw, where + ".width")));
                        break;
                    }
                    case "poi":
                    {
                        // ⭐ CE-13304 (DESIGN_Terrain_From_OSM §16) — a point of interest: nothing draws or senses it
                        if (geomType != "Point") throw new ArgumentException($"Terrain world {where}: a poi is a Point.");
                        string poiKind = (string?)props["poiKind"] ?? throw new ArgumentException($"Terrain world {where}: a poi needs 'properties.poiKind'.");
                        var at = ReadPositions(new JsonArray(geometry["coordinates"]?.DeepClone()), where)[0];
                        Vector2? entrance = props["entrance"] is JsonArray e && e.Count == 2
                            ? new Vector2(ReadFloat(e[0]!, where + ".entrance"), ReadFloat(e[1]!, where + ".entrance")) : null;
                        // ⭐ CE-13406 (PB-3) — which way a person using it looks, and how many it takes (SumoSharp PedPoi's names)
                        Vector2? facing = props["facing"] is JsonArray fa && fa.Count == 2
                            ? new Vector2(ReadFloat(fa[0]!, where + ".facing"), ReadFloat(fa[1]!, where + ".facing")) : null;
                        int? capacity = props["capacity"] is JsonNode cap ? (int)ReadFloat(cap, where + ".capacity") : null;
                        pois.Add(new TerrainPoi(poiKind, new Vector2(at.X, at.Y), (string?)props["tag"] ?? "", (string?)props["name"], entrance, facing, capacity));
                        break;
                    }
                    case "remove":
                    {
                        // ⭐ CE-5025 BE-1 (DESIGN_Terrain_Base_Edits D-2) — this overlay REMOVES a base building by its label (the merge drops it, with its parts)
                        string target = (string?)props["target"] ?? throw new ArgumentException($"Terrain world {where}: a remove needs 'properties.target' (the building's label).");
                        if (target.Length == 0) throw new ArgumentException($"Terrain world {where}: a remove's 'target' must not be empty.");
                        if (!removed.Contains(target)) removed.Add(target);
                        break;
                    }
                    case "corridor":
                    {
                        // ⭐ CE-4592 (G-24) — a base road corridor the overlay's ground change touches: its line and the half-width it levels
                        if (geomType != "LineString") throw new ArgumentException($"Terrain world {where}: a corridor is a LineString.");
                        float half = props["halfWidth"] is JsonNode hw ? ReadFloat(hw, where + ".halfWidth") : throw new ArgumentException($"Terrain world {where}: a corridor needs 'properties.halfWidth'.");
                        var line = ReadPositions(geometry["coordinates"], where).Select(p => new Vector2(p.X, p.Y)).ToArray();
                        roadCorridors.Add(new RoadCorridor(line, half, 0f, 0f));
                        break;
                    }
                    case "builtup":   // ⭐ CE-5096 (B5 ④, G9) — a built-up AREA out on a sparse terrain's outer (not a surface: nothing draws or senses it)
                        foreach (var ring in OuterRings(geometry, geomType, where)) builtUp.Add(Flatten(ring));
                        break;
                    case "surface":
                    {
                        string surface = (string?)props["surface"]
                            ?? throw new ArgumentException($"Terrain world {where}: a surface needs 'properties.surface'.");
                        var type = surface switch
                        {
                            // ⛔ CE-3128 (R-231) — roads are the terrain's road GRAPH now (terrain.json "roadNetworks"):
                            //   lanes with widths, junctions, the route planner and the danger sensor all read it. A road
                            //   polygon would be a second, drifting shape of the same road (R-132).
                            "road" => throw new ArgumentException(
                                $"Terrain world {where}: 'surface: road' is retired — declare the road in the terrain's road "
                              + "network (terrain.json \"roadNetworks\", lanes with widths) instead (CE-3128)."),
                            "open" => TerrainSurfaceType.Open,
                            "forest" => TerrainSurfaceType.Forest,
                            "water" => TerrainSurfaceType.Water,
                            "scrub" => TerrainSurfaceType.Scrub,   // ⭐ T-2 (CE-4429) — low brush: a surface that is drawn and walked on
                            "paved" => TerrainSurfaceType.Paved,   // ⭐ CE-13133 — a runway's strip and pads (⛔ never a road: CE-3128)
                            "sand" => TerrainSurfaceType.Sand,     // ⭐ CE-5503 — a beach
                            _ => throw new ArgumentException(
                                $"Terrain world {where}: unknown surface '{surface}' (open, forest, water, scrub, paved, sand)."),
                        };
                        foreach (var ring in OuterRings(geometry, geomType, where))
                        {
                            var poly = Flatten(ring);
                            var (min, max) = Box(poly);
                            surfaces.Add(new TerrainSurface
                            {
                                Type = type, Polygon = poly, Triangles = PolygonMath.Triangulate(poly), Min = min, Max = max,
                                Label = (string?)props["label"],   // ⭐ CE-5506
                                Tag = (string?)props["tag"],   // ⭐ CE-13445 Q5 — OSM's tag: "amenity=parking" makes an open lot (OpenLots)
                                // ⭐ CE-4369 (R-4190) — a wood's trees per hectare and canopy height; the defaults where absent
                                Density = props["density"] is JsonNode dn ? ReadFloat(dn, where + ".density") : TerrainWoods.DefaultDensity,
                                Canopy = props["canopy"] is JsonNode cn ? ReadFloat(cn, where + ".canopy") : TerrainWoods.DefaultCanopy,
                                Look = (string?)props["look"] == FeatureExpander.BurntLook ? TerrainWoodLook.Burnt : TerrainWoodLook.Summer,   // ⭐ CE-6577
                                // ⭐ CE-13092 (DESIGN_Water_And_Boats §3a) — a water body's kind, its stored level, an authored depth / slope
                                WaterKind = type == TerrainSurfaceType.Water ? WaterBed.KindOf((string?)props["water"], (string?)props["label"]) : null,
                                WaterLevel = type == TerrainSurfaceType.Water && props["level"] is JsonNode lv ? ReadFloat(lv, where + ".level") : float.NaN,
                                WaterDepth = type == TerrainSurfaceType.Water && props["depth"] is JsonNode dp ? ReadFloat(dp, where + ".depth") : float.NaN,
                                WaterSlope = type == TerrainSurfaceType.Water && props["slope"] is JsonNode sl ? ReadFloat(sl, where + ".slope") : float.NaN,
                            });
                        }
                        break;
                    }
                    default:
                        throw new ArgumentException(
                            $"Terrain world {where}: unknown kind '{kind}' (building, wall, fence, tree, prism, slab, ramp, surface, builtup, ground, runway, poi).");
                }
            }

            foreach (var acc in structures.Values)
            {
                var old = sink.Buildings[acc.Index];
                sink.Buildings[acc.Index] = new TerrainBuilding
                {
                    Label = old.Label, Solid = true, Structure = true, BaseZ = acc.MinZ, StoreyZ = new[] { acc.MinZ, acc.MaxZ },   // ⭐ CE-4694 — marked a structure
                    Footprint = acc.Footprint(), Position = acc.Centre(),
                };
            }

            Vector2 bMin, bMax;
            if (meta?["bounds"] is JsonArray bounds && bounds.Count == 4)
            {
                bMin = new Vector2(ReadFloat(bounds[0]!, "hrot.bounds"), ReadFloat(bounds[1]!, "hrot.bounds"));
                bMax = new Vector2(ReadFloat(bounds[2]!, "hrot.bounds"), ReadFloat(bounds[3]!, "hrot.bounds"));
            }
            else
            {
                bMin = new Vector2(float.MaxValue);
                bMax = new Vector2(float.MinValue);
                foreach (var p in prisms) { bMin = Vector2.Min(bMin, p.Min); bMax = Vector2.Max(bMax, p.Max); }
                foreach (var w in walkables) { bMin = Vector2.Min(bMin, w.Min); bMax = Vector2.Max(bMax, w.Max); }
                foreach (var s in surfaces) { bMin = Vector2.Min(bMin, s.Min); bMax = Vector2.Max(bMax, s.Max); }
                if (grid != null) { bMin = Vector2.Min(bMin, grid.Origin); bMax = Vector2.Max(bMax, grid.Max); }   // ⭐ H1 — the relief is ground too
                if (bMin.X > bMax.X) { bMin = Vector2.Zero; bMax = Vector2.Zero; }
                bMin -= new Vector2(DefaultBoundsMargin);
                bMax += new Vector2(DefaultBoundsMargin);
            }

            if (warnings != null)
                foreach (var w in warnings) Fdp.Core.Logging.FdpLog<TerrainWorld>.Warn(w);

            // ⭐ CE-5093 (sparse terrain B2 ③, DESIGN_Sparse_Terrain_Build §12, D4 R-5077) — the OUTER ground round this rectangle: hrot.outer = { "heightGrid": "<file>.heights" }
            //   (a binary store beside the world file; its header carries its own origin and cell — the ring already baked into it)
            if (insets != null)   // ⭐ CE-5094 — the bounds hold every inset
                foreach (var s in insets) { bMin = Vector2.Min(bMin, s.Min); bMax = Vector2.Max(bMax, s.Max); }
            var built = new TerrainWorld
            {
                Name = name,
                SourceFolder = assets.Folder,   // ⭐ CE-4393 — the importer's navtiles live there
                BoundsMin = bMin,
                BoundsMax = bMax,
                GroundZ = groundZ,
                Height = insets != null ? null : carveOwnGround ? CarveOwnGround(grid, groundShapes, roadCorridors, sink.Buildings, bMin, bMax, groundZ) : grid,   // ⭐ CE-11122
                Insets = insets == null ? null! : carveOwnGround ? CarveInsets(insets, groundShapes, roadCorridors, sink.Buildings, groundZ) : insets,   // ⭐ CE-5094
                Prisms = prisms,
                Walkables = walkables,
                Surfaces = surfaces,
                Runways = runways,   // ⭐ CE-13133
                Pois = pois,   // ⭐ CE-13304
                GroundShapes = groundShapes,   // ⭐ CE-4592 (P-5)
                RoadCorridors = roadCorridors,   // ⭐ CE-4592 (G-24)
                RemovedBuildings = removed,   // ⭐ CE-5025 BE-1
                Panels = sink.Panels,
                Buildings = sink.Buildings,
                Buried = buried,   // ⭐ CE-3593
                Doors = sink.Doors,
                Materials = materials,
                Breaches = assets.Breaches,   // ⭐ CE-4391 S-1
                Solids = assets.Solids,   // ⭐ CE-11116
                Warnings = warnings ?? (IReadOnlyList<string>)Array.Empty<string>(),
            };
            if (outer != null)
            {
                if (builtUp.Count > 0) outer.AttachBuiltUp(builtUp);
                built.AttachOuter(outer);
            }
            return built;
        }

        /// <summary>⭐ CE-5093 / CE-5094 — a <see cref="TerrainHeightGrid.StoreSuffix"/> store named by <paramref name="node"/>, beside the world file.</summary>
        private static TerrainHeightGrid ReadStoreNamed(JsonNode? node, string where, TerrainAssets assets, string geojson)
        {
            string file = (string?)node ?? throw new ArgumentException($"Terrain world {where} must be a file name.", nameof(geojson));
            if (!file.EndsWith(TerrainHeightGrid.StoreSuffix, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Terrain world {where}: '{file}' must be a {TerrainHeightGrid.StoreSuffix} store.", nameof(geojson));
            using var store = assets.OpenFile?.Invoke(file)
                ?? throw new ArgumentException($"Terrain world {where}: '{file}' was not found beside the world file.", nameof(geojson));
            return TerrainHeightGrid.ReadStore(store, file);
        }

        /// <summary>⭐ CE-5094 — <see cref="CarveOwnGround"/> on each inset over its own rectangle (a shape carves the insets it reaches; on the outer it carves nothing, D2).</summary>
        private static TerrainInset[] CarveInsets(TerrainInset[] insets, List<GroundShape> shapes, List<RoadCorridor> corridors, List<TerrainBuilding> buildings, float groundZ)
        {
            var list = new TerrainInset[insets.Length];
            for (int i = 0; i < list.Length; i++)
                list[i] = insets[i].With(CarveOwnGround(insets[i].Height, shapes, corridors, buildings, insets[i].Min, insets[i].Max, groundZ) ?? insets[i].Height, null);
            return list;
        }

        /// <summary>
        /// ⭐ <c>CE-11122</c> — the world's own ground shapes carved into <paramref name="grid"/> (a flat terrain: a <see cref="TerrainWorldMerge.FlatGrid"/> at its bounds first): the merge's rule for an overlay's shapes
        /// (<see cref="GroundShapes.OffCorridors"/> → <see cref="GroundShapes.Apply"/> with the buildings as islands → <see cref="RoadCorridors.Relevel"/>), run once for the base. No shapes ⇒ <paramref name="grid"/> itself.
        /// </summary>
        private static TerrainHeightGrid? CarveOwnGround(TerrainHeightGrid? grid, IReadOnlyList<GroundShape> shapes, IReadOnlyList<RoadCorridor> corridors, IReadOnlyList<TerrainBuilding> buildings, Vector2 bMin, Vector2 bMax, float groundZ)
        {
            if (shapes.Count == 0) return grid;
            var cut = GroundShapes.OffCorridors(shapes, corridors);
            var islands = new List<Vector2[]>(buildings.Count);
            foreach (var b in buildings) if (b.Footprint.Length >= 3 && !b.Buried) islands.Add(b.Footprint);   // ⭐ CE-3601 — a buried building is no island
            return RoadCorridors.Relevel(GroundShapes.Apply(grid ?? TerrainWorldMerge.FlatGrid(bMin, bMax, groundZ, cut), cut, islands), corridors, islands);
        }

        // ── helpers ───────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ O-2 — the parts of one "structure": a single part keeps its own outline as the building's footprint, several get their bounding box.</summary>
        private sealed class StructureAcc
        {
            public int Index;
            public float MinZ = float.MaxValue, MaxZ = float.MinValue;
            private Vector2 _min = new(float.MaxValue), _max = new(float.MinValue);
            private Vector2[]? _only; private int _parts;
            public void Add(IReadOnlyList<Vector2> plan, float minZ, float maxZ)
            {
                _parts++;
                _only = _parts == 1 ? Ccw(plan) : null;
                foreach (var v in plan) { _min = Vector2.Min(_min, v); _max = Vector2.Max(_max, v); }
                MinZ = MathF.Min(MinZ, minZ); MaxZ = MathF.Max(MaxZ, maxZ);
            }
            public Vector2[] Footprint() => _only ?? new[] { _min, new Vector2(_max.X, _min.Y), _max, new Vector2(_min.X, _max.Y) };
            public Vector2 Centre() => (_min + _max) * 0.5f;
            private static Vector2[] Ccw(IReadOnlyList<Vector2> plan)
            {
                var a = new Vector2[plan.Count];
                for (int i = 0; i < a.Length; i++) a[i] = plan[i];
                if (PolygonMath.SignedArea2(a) < 0f) Array.Reverse(a);
                return a;
            }
        }

        private static Vector2[] PlanOf(TerrainWalkable w)
        {
            var plan = new Vector2[w.Vertices.Length];
            for (int i = 0; i < plan.Length; i++) plan[i] = new Vector2(w.Vertices[i].X, w.Vertices[i].Y);
            return plan;
        }

        private static TerrainWalkable WithBuilding(TerrainWalkable w, int building) => new()
        {
            Kind = w.Kind, Vertices = w.Vertices, Triangles = w.Triangles, Min = w.Min, Max = w.Max, MinZ = w.MinZ, MaxZ = w.MaxZ, Building = building,
        };

        /// <summary>⭐ CE-4369 — a lone tree's trunk: radius (m), height (m) and material when the world file names none.</summary>
        public const float TreeTrunkRadius = 0.3f, TreeTrunkHeight = 10f;

        /// <summary>⭐ CE-5015 — the longest piece a wall on a slope is cut into (m), and how much the ground under a segment must vary before it is cut (m).</summary>
        public const float WallStepLength = 2f, WallStepTolerance = 0.25f;
        public const string TreeTrunkMaterial = "tree-trunk";

        internal static TerrainPrism MakePrismForExpander(TerrainPrismKind kind, Vector2[] footprint, float baseZ, float topZ,
            int floors, string? label, string where) => MakePrism(kind, footprint, baseZ, topZ, floors, label, where);

        internal static TerrainWalkable MakeWalkableForExpander(TerrainWalkableKind kind, List<Vector3> ring, float? flatZ, string where)
            => MakeWalkable(kind, ring, flatZ, where);

        internal static Vector2[] WallQuadForExpander(Vector2 a, Vector2 b, float thickness) => WallQuad(a, b, thickness);

        private static TerrainPrism MakePrism(TerrainPrismKind kind, Vector2[] footprint, float baseZ, float topZ,
            int floors, string? label, string where)
        {
            if (topZ <= baseZ)
                throw new ArgumentException($"Terrain world {where}: height must be positive.");
            var tris = PolygonMath.Triangulate(footprint);
            if (tris.Length == 0)
                throw new ArgumentException($"Terrain world {where}: footprint is degenerate (fewer than 3 distinct points or zero area).");
            var (min, max) = Box(footprint);
            return new TerrainPrism
            {
                Kind = kind, Footprint = footprint, BaseZ = baseZ, TopZ = topZ, Floors = floors, Label = label,
                Triangles = tris, Min = min, Max = max,
            };
        }

        /// <summary>⭐ TH-K — a ramp vertex's height above the ground, its FOOT (at the ground) buried <see cref="RampFootSink"/> below it. The one rule, for the parser and the laid bridge (CE-4692).</summary>
        public static float Buried(TerrainWalkableKind kind, float above) => kind == TerrainWalkableKind.Ramp && above <= RampFootTolerance ? -RampFootSink : above;

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-4 — a walkable from GROUND-RELATIVE corners (each its height above the ground under it, a ramp's foot buried — TH-K), exactly as the parser makes a
        /// <c>"zRef": "ground"</c> slab or ramp: the laid bridge's deck (<see cref="TerrainObstacles.DeckOf"/>) is built by the same code as the authored one's.
        /// </summary>
        public static TerrainWalkable GroundRelativeWalkable(TerrainWalkableKind kind, IReadOnlyList<(Vector2 At, float Above)> corners, Func<float, float, float> groundAt, string where)
        {
            var ring = new List<Vector3>(corners.Count);
            foreach (var (at, above) in corners) ring.Add(new Vector3(at.X, at.Y, groundAt(at.X, at.Y) + Buried(kind, above)));
            return MakeWalkable(kind, ring, null, where);
        }

        /// <summary>⭐ TH-K — how far a ramp's foot is sunk below the ground (m).</summary>
        public const float RampFootSink = 0.3f;

        /// <summary>A ground-relative ramp vertex at or below this height is a FOOT (m).</summary>
        public const float RampFootTolerance = 0.01f;

        /// <summary>The steepest ramp the Vehicle navmesh layer walks (degrees; <c>RecastNavmeshBaker</c>'s Vehicle MaxSlope).</summary>
        public const float VehicleRampMaxSlopeDegrees = global::CarKinem.Controllers.VehicleGrade.WheeledLayerDegrees;   // ⭐ CE-13005 — the one grade table (was a copy of 20)

        /// <summary>The steepest triangle of a walkable (degrees from horizontal).</summary>
        public static float MaxSlopeDegrees(TerrainWalkable w)
        {
            float max = 0f;
            for (int t = 0; t + 2 < w.Triangles.Length; t += 3)
            {
                var a = w.Vertices[w.Triangles[t]]; var b = w.Vertices[w.Triangles[t + 1]]; var c = w.Vertices[w.Triangles[t + 2]];
                var n = Vector3.Cross(b - a, c - a);
                float len = n.Length();
                if (len < 1e-6f) continue;
                max = MathF.Max(max, MathF.Acos(Math.Clamp(MathF.Abs(n.Z) / len, 0f, 1f)) * 180f / MathF.PI);
            }
            return max;
        }

        private static TerrainWalkable MakeWalkable(TerrainWalkableKind kind, List<Vector3> ring, float? flatZ, string where, string? material = null)
        {
            var verts = new Vector3[ring.Count];
            for (int i = 0; i < ring.Count; i++)
                verts[i] = flatZ.HasValue ? new Vector3(ring[i].X, ring[i].Y, flatZ.Value) : ring[i];
            var plan = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++) plan[i] = new Vector2(verts[i].X, verts[i].Y);
            if (PolygonMath.SignedArea2(plan) < 0f)
            {
                Array.Reverse(verts);
                Array.Reverse(plan);
            }
            var tris = PolygonMath.Triangulate(plan);
            if (tris.Length == 0)
                throw new ArgumentException($"Terrain world {where}: walkable outline is degenerate.");
            var (min, max) = Box(plan);
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var v in verts) { minZ = MathF.Min(minZ, v.Z); maxZ = MathF.Max(maxZ, v.Z); }
            return new TerrainWalkable
            {
                Kind = kind, Vertices = verts, Triangles = tris, Min = min, Max = max, MinZ = minZ, MaxZ = maxZ, Material = material,
            };
        }

        private static IEnumerable<List<Vector3>> OuterRings(JsonObject geometry, string geomType, string where)
        {
            switch (geomType)
            {
                case "Polygon":
                    yield return OuterRing(geometry["coordinates"] as JsonArray, where);
                    break;
                case "MultiPolygon":
                    if (geometry["coordinates"] is not JsonArray polys)
                        throw new ArgumentException($"Terrain world {where}: MultiPolygon has no coordinates.");
                    foreach (var poly in polys)
                        yield return OuterRing(poly as JsonArray, where);
                    break;
                default:
                    throw new ArgumentException($"Terrain world {where}: expected a Polygon or MultiPolygon (got '{geomType}').");
            }
        }

        private static List<Vector3> OuterRing(JsonArray? rings, string where)
        {
            if (rings == null || rings.Count == 0)
                throw new ArgumentException($"Terrain world {where}: polygon has no rings.");
            if (rings.Count > 1)
                throw new ArgumentException(
                    $"Terrain world {where}: polygons with holes are not supported in v1 — split the shape instead.");
            var ring = ReadPositions(rings[0], where);
            if (ring.Count > 1 && ring[0] == ring[^1]) ring.RemoveAt(ring.Count - 1);   // GeoJSON closes rings
            if (ring.Count < 3)
                throw new ArgumentException($"Terrain world {where}: a polygon ring needs at least 3 distinct points.");
            return ring;
        }

        private static List<Vector3> ReadPositions(JsonNode? node, string where)
        {
            if (node is not JsonArray arr)
                throw new ArgumentException($"Terrain world {where}: coordinates must be an array of positions.");
            var list = new List<Vector3>(arr.Count);
            foreach (var p in arr)
            {
                if (p is not JsonArray pos || pos.Count < 2)
                    throw new ArgumentException($"Terrain world {where}: a position must be [x, y] or [x, y, z].");
                float x = ReadFloat(pos[0]!, where), y = ReadFloat(pos[1]!, where);
                float z = pos.Count > 2 ? ReadFloat(pos[2]!, where) : 0f;
                list.Add(new Vector3(x, y, z));
            }
            return list;
        }

        /// <summary>Plan-view footprint, made counter-clockwise.</summary>
        private static Vector2[] Flatten(List<Vector3> ring)
        {
            var poly = new Vector2[ring.Count];
            for (int i = 0; i < ring.Count; i++) poly[i] = new Vector2(ring[i].X, ring[i].Y);
            if (PolygonMath.SignedArea2(poly) < 0f) Array.Reverse(poly);
            return poly;
        }

        private static Vector2[] WallQuad(Vector2 a, Vector2 b, float thickness)
        {
            var d = b - a;
            float len = d.Length();
            if (len < 1e-4f) return new[] { a, a, a };
            var n = new Vector2(-d.Y, d.X) / len * (thickness * 0.5f);
            return new[] { a - n, b - n, b + n, a + n };   // counter-clockwise
        }

        private static (Vector2 Min, Vector2 Max) Box(IReadOnlyList<Vector2> poly)
        {
            var min = new Vector2(float.MaxValue);
            var max = new Vector2(float.MinValue);
            foreach (var p in poly) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return (min, max);
        }

        private static float RequireFloat(JsonObject props, string name, string where)
            => props[name] is JsonNode n
                ? ReadFloat(n, $"{where}.{name}")
                : throw new ArgumentException($"Terrain world {where}: '{name}' is required.");

        private static float ReadFloat(JsonNode node, string where)
        {
            try { return (float)node.GetValue<double>(); }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException)
            {
                throw new ArgumentException(
                    $"Terrain world {where}: expected a number, got '{node.ToJsonString()}'.", ex);
            }
        }
    }

    /// <summary>
    /// ⭐ <c>CE-5094</c> (sparse terrain B3 ①) — the ground a document's pieces stand on while it is parsed: its OWN grid, or its base terrain's composed ground (the
    /// inset under a piece, the outer between) — or none (the document's flat <c>groundZ</c>).
    /// </summary>
    internal sealed class ParseGround
    {
        private readonly TerrainHeightGrid? _grid;
        private readonly TerrainWorld? _world;
        private ParseGround(TerrainHeightGrid? grid, TerrainWorld? world) { _grid = grid; _world = world; }

        /// <summary>⭐ CE-5094 — a sparse document's OWN insets (and outer): its pieces stand on them, composed as the world will compose them.</summary>
        public static ParseGround? Of(TerrainHeightGrid? own, TerrainWorld? @base, TerrainInset[]? ownInsets, OuterGround? ownOuter)
        {
            if (ownInsets == null && ownOuter == null) return Of(own, @base);
            var provisional = new TerrainWorld { Name = "(parsing)", Insets = ownInsets ?? Array.Empty<TerrainInset>() };
            if (ownOuter != null) provisional.AttachOuter(ownOuter);
            return new ParseGround(null, provisional);
        }

        public static ParseGround? Of(TerrainHeightGrid? own, TerrainWorld? @base)
            => own != null ? new ParseGround(own, null)
             : @base != null && (@base.Insets.Count > 0 || @base.Outer != null) ? new ParseGround(null, @base) : null;

        public float Sample(float x, float y) => _grid?.Sample(x, y) ?? (_world!.InsetAt(x, y) is { } i ? i.Height.Sample(x, y) : _world.GroundHeightAt(x, y));
        public float LowestUnder(System.Collections.Generic.IReadOnlyList<System.Numerics.Vector2> polygon) => _grid?.LowestUnder(polygon) ?? _world!.LowestGroundUnder(polygon);
        public float LowestAlong(System.Collections.Generic.IReadOnlyList<System.Numerics.Vector2> line) => _grid?.LowestAlong(line) ?? _world!.LowestGroundAlong(line);
        public float CellAt(float x, float y) => _grid?.CellSize ?? _world!.FineCellAt(x, y);
    }
}

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐ THE terrain importer (docs/DESIGN_Terrain_Import_UTM.md §11, CE-4368): an input set → <c>assets/terrain/&lt;name&gt;/</c>. Heights at 1 m
/// (<see cref="HeightStage"/>), one template per enterable building (<see cref="BuildingTemplateGenerator"/>), woods and trees
/// (<see cref="VegetationStage"/>), the folder (<see cref="TerrainFolderWriter"/>). ⭐ I-m: all or nothing — written into a temp folder beside the
/// target and moved into place; Cancel or a failure leaves nothing.
/// </summary>
public sealed partial class TerrainImporter : ITerrainImporter
{
    /// <summary>
    /// ⭐ <c>CE-5056</c> — the GENERATOR's revision, recorded in <c>terrain.json</c> beside the input's manifest sha256 (§13 F-4): a first use whose recorded revision differs
    /// re-imports, exactly as a changed input does — so a change to what the importer GENERATES reaches every machine that imported before. ⭐ Bump it with any such change.
    /// 5 = an OSM bridge edge becomes a DECK from bank to bank, the net's bridged lanes on it (CE-5057 / CE-11063, DESIGN_Terrain_OSM_Bridges). 4 = a two-way road is ONE corridor (CE-4694 ②: no cliff down its middle). 3 = entrance steps for raised ground doors (CE-5056 ④). 2 = 1.2 m doors and stairs clear of the ground doors (CE-5056, village-street: 234 of 582 ground
    /// doors had no path through). 1 = everything before (recorded as none).
    /// </summary>
    /// <summary>⭐ CE-11075 — a deck's bridge row: <c>Key</c> = its structure label (the collapse names it), every SUMO edge it bridges (both directions) and their road segments.</summary>
    internal static Fdp.Toolkit.Terrain.OverlayBridge DeckRow(Bridges.Deck d, IReadOnlyDictionary<string, List<int>> segmentsOfEdge)
    {
        var segs = new SortedSet<int>();
        foreach (var e in d.EdgeIds) if (segmentsOfEdge.TryGetValue(e, out var l)) foreach (int i in l) segs.Add(i);
        var edges = d.EdgeIds.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        return new Fdp.Toolkit.Terrain.OverlayBridge(d.Id, true, segs.ToArray(), edges);
    }

    public const int Revision = 17;   // ⭐ CE-5523 (terrain) — 17: a junction on a slope is a tilted plane (G-21b); an existing import must re-import · was 16: ⭐ CE-5521 (terrain) — 16: a deck at a bridged chain's end starts on the bank road beyond its line (Štěchovice's old town cut off); an existing import must re-import · was 15: ⭐ CE-5108 (bumped by backend, CE-3854) — 15: a stream's bed and banks are 1 : 5; an existing import (1 : 3 brooks) must re-import
    // ⭐ CE-5098 — 14: a sparse terrain writes hrot.outer.seaLevel (the sea round the insets)
    // ⭐ CE-5104 — 13: a sea keeps its islands and bathymetry (only the surface posts are carved; an island is cut out of the polygon)
    // 12: ⭐ CE-5095 — 12: a sparse terrain's steepest-slope store (<name>.outer.steep, hrot.outer.steep)
    // ⭐ CE-5070 — 11: the bridges' PIERS (concrete prisms, as data or the shared default)
    // ⭐ CE-13127 — 10: across an edge two water bodies share the water goes on (the bed is measured to the LAND — no bar at a river mouth)
    // ⭐ CE-12038 — 9: a deck part's `above` is measured on the carved (stored) ground, so a deck over water no longer sags
    // ⭐ CE-5069 — 8: the bed carves only the WET posts (the bank inside OSM's area stays, cut to 1 : 1 at the waterline) and overlapping water bodies are one
    // 7:   // ⭐ CE-13092 — 7: the water BED is carved into the heights and the world file carries each body's kind and level (DESIGN_Water_And_Boats §3a)
    // 6:   // ⭐ CE-11075 — 6: terrain.json carries each OSM deck's bridge row (its road segments and SUMO edges), so a fallen OSM bridge closes its road

    private readonly string? _terrainsRoot, _scenariosRoot;

    /// <param name="terrainsRoot">default <c>&lt;repo&gt;/assets/terrain</c></param>
    /// <param name="scenariosRoot">default <c>&lt;repo&gt;/scenarios</c></param>
    public TerrainImporter(string? terrainsRoot = null, string? scenariosRoot = null)
    {
        _terrainsRoot = terrainsRoot; _scenariosRoot = scenariosRoot;
    }

    public string TerrainsRoot => _terrainsRoot ?? Path.Combine(Repo(), "assets", "terrain");
    public string ScenariosRoot => _scenariosRoot ?? Path.Combine(Repo(), "scenarios");

    /// <summary>
    /// ⭐ CE-4393 (UTM §12.1 N-3) — bakes the written terrain's navmesh into its <c>navtiles/</c> before the swap, so its first load bakes
    /// nothing; null ⇒ no "navmesh" stage (<c>--no-navmesh</c>; the library's own tests).
    /// </summary>
    public ITerrainNavmeshPrefill? NavmeshPrefill { get; init; }

    /// <summary>What the last <see cref="ImportAsync"/> did.</summary>
    public ImportReport? LastReport { get; private set; }

    private static string Repo() => Netconvert.RepoRoot() ?? throw new InvalidOperationException("HROT.sln was not found above the working directory — pass the terrains root explicitly");


    public Task<string> ImportAsync(string inputSetFolder, string terrainName, bool replace, IProgress<ImportProgress>? progress, CancellationToken cancellation)
    {
        if (!TerrainName.IsValid(terrainName)) throw new ArgumentException($"'{terrainName}' is not a terrain name (letters, digits, '-' and '_')", nameof(terrainName));
        string target = Path.Combine(TerrainsRoot, terrainName!);
        if (Directory.Exists(target) && !replace)
            throw new InvalidOperationException($"the terrain '{terrainName}' already exists ({target}) — pass replace to overwrite it");
        return Task.Run(() => Import(inputSetFolder, terrainName!, target, progress, cancellation), cancellation);
    }

    private string Import(string setFolder, string name, string target, IProgress<ImportProgress>? progress, CancellationToken ct)
    {
        var rep = new ImportReport { TerrainName = name };
        LastReport = rep;
        var sw = Stopwatch.StartNew();
        void Stage(string s) { rep.StageSeconds[s] = rep.StageSeconds.GetValueOrDefault(s) + sw.Elapsed.TotalSeconds; sw.Restart(); }   // a sparse import runs a stage per inset

        var set = InputSetReader.Open(setFolder);
        var problems = InputSetChecks.Check(setFolder);
        if (problems.Count > 0) throw new InvalidDataException("the input set has problems: " + string.Join("; ", problems.Take(8)));
        Stage("read");
        ct.ThrowIfCancellationRequested();

        Directory.CreateDirectory(TerrainsRoot);
        string tmp = target + ".import-" + Guid.NewGuid().ToString("N")[..8];
        Directory.CreateDirectory(tmp);
        try
        {
            var m = set.Manifest;
            // ⭐ CE-5095 — terrain-local = the south-west corner of the set's bounds; a sparse set's are its OUTER's
            var layout = m.Layout;
            double swX = layout?.Outer.MinX ?? m.MinX, swY = layout?.Outer.MinY ?? m.MinY;
            double width = (layout?.Outer.MaxX ?? m.MaxX) - swX, height = (layout?.Outer.MaxY ?? m.MaxY) - swY;

            // ⭐ CE-4403 (P-1, G-4) — a dense set's posts are resampled here and WRITTEN after the buildings: each house's pad is cut into them first
            //   (a sparse set's parts are resampled by its ground step)
            PostGrid? densePosts = layout == null ? HeightStage.Resample(set, rep, ct, progress) : null;
            if (densePosts != null) Stage("heights");

            // the net is copied UNCHANGED (D1) and placed by an anchor: terrain local = net − anchor, anchor = sumoAnchor + the corner (I-a)
            string? netFile = null, roadsFile = null;
            var terrainWarnings = new List<string>();   // written into terrain.json (CE-5133)
            double ax = m.AnchorX + swX, ay = m.AnchorY + swY;
            List<TerrainWoods.RoadSegment> roads = new();
            var segmentsOfEdge = new Dictionary<string, List<int>>(StringComparer.Ordinal);   // ⭐ CE-11075 — each SUMO edge's road-graph segments
            if (set.RoadsNet is string net)
            {
                netFile = name + ".net.xml";
                File.Copy(net, Path.Combine(tmp, netFile));
                roads = NetRoads.Read(net, ax, ay);
                // ⭐ CE-6001 (§18k) — and the VEHICLES' road network from the same net, so a bridge (T-7a) has road nodes to snap to
                roadsFile = name + ".roads.json";
                File.WriteAllText(Path.Combine(tmp, roadsFile), NetRoadNetwork.Read(net, ax, ay, segmentsOfEdge).ToJsonString(), new System.Text.UTF8Encoding(false));
            }
            // ⭐ CE-5133 — the plain files without a net: the generator's netconvert was missing (or failed). ⛔ Never a throw (a machine without SUMO imports these sets)
            else if (set.Has(InputSetLayout.RoadsEdges) || set.Has(InputSetLayout.RoadsNodes))
            {
                rep.Warnings.Add(Netconvert.NoRoadNetWarning);
                terrainWarnings.Add("no road net: " + Netconvert.NoRoadNetWarning);
                Fdp.Core.Logging.FdpLog<TerrainImporter>.Warn($"[Terrain import] '{name}': {Netconvert.NoRoadNetWarning}");
            }
            else rep.Warnings.Add("the input set has no roads/roads.net.xml — the terrain has no SUMO net");
            progress?.Report(new ImportProgress("roads", 1));
            Stage("roads");
            ct.ThrowIfCancellationRequested();

            var buildings = set.ReadBuildings();
            List<List<(double X, double Y)>>? builtUp = null;
            if (layout != null)
            {
                // ⭐ CE-5095 (§12) — a sparse terrain keeps the buildings an inset holds WITH their pads; the rest become BUILT-UP areas (CE-5096, G9)
                int all = buildings.Count;
                builtUp = BuiltUpOf(buildings.Where(b => !layout.Insets.Any(i => Holds(i, b.Footprint))), swX, swY);
                buildings = buildings.Where(b => layout.Insets.Any(i => Holds(i, b.Footprint))).ToList();
                rep.BuildingsOutsideInsets = all - buildings.Count;
            }
            var built = BuildingTemplateGenerator.Generate(buildings, swX, swY, rep, ct);
            // ⭐ CE-11040 — the levelling is ~36 s on Stechovice (4 cores): each sub-step is its own stage and reports, so a load's stall check sees it move
            Stage("plans"); progress?.Report(new ImportProgress("levelling", 0.2));

            // the water bodies, terrain-local (their beds are carved by the ground stages)
            var bodies = set.ReadAreas(InputSetLayout.Water).Select(a => new WorldWater(
                    a.Ring.Take(a.Ring.Count - 1).Select(p => (Math.Round(p.X - swX, 3), Math.Round(p.Y - swY, 3))).ToList(), a.Kind,
                    a.Level is double lv ? (float)lv : float.NaN, a.Depth is double dp ? (float)dp : float.NaN, a.Slope is double sl ? (float)sl : float.NaN)
                    { Bank = a.Bank is double bk ? (float)bk : float.NaN }).ToList();

            // ⭐⭐ THE GROUND: carved and its height store(s) written — one dense grid, or an inset each and the outer round them
            var job = new GroundJob(set, name, tmp, swX, swY, width, height, set.RoadsNet, ax, ay, built, bodies, rep, Stage, progress, ct);
            var ground = layout == null ? DenseGround(job, densePosts!) : SparseGroundOf(job, layout);
            densePosts = null;
            var (entrances, decks, water, stored) = (ground.Entrances, ground.Decks, ground.Water, ground.Stored);
            rep.Bridges = decks.Count;
            // ⭐⭐ CE-11075 (DESIGN_Terrain_OSM_Bridges.md §8) — each deck's BRIDGE ROW (the overlay's shape): its structure label, the road segments and SUMO edges it carries, so the
            //   closure step (BridgeClosureSystem) drops them from both nets when the deck collapses — as an authored bridge's
            var bridgeRows = decks.Select(d => DeckRow(d, segmentsOfEdge)).ToList();
            // ⭐⭐ CE-12038 (DESIGN_Terrain_OSM_Bridges §2) — each deck part's height ABOVE THE GROUND is measured on the ground as STORED (after the bed is carved):
            //   the world keeps ground + above, so a part measured before the carve sank by the bed's depth over the water (the deck sagged mid-river). The deck's own
            //   line and heights (Plan) stay from the levelled ground — its ends are on the bank roads, which the carve never lowers.
            var bridgeParts = decks.Select(d => (d.Id, (IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Part>)Fdp.Toolkit.Terrain.DeckGeometry.BuildAlong(
                d.Line, d.Width, d.ZAt, p => stored(p.X, p.Y)))).ToList();
            // ⭐⭐ CE-5070 (DESIGN_Terrain_OSM_Bridges §9 P-4, P-7) — each deck's PIERS as DATA: the input set's exact piers (by where they stand) or count (by the deck's key),
            //   else the shared default by its length — on the stored ground, kept off the ground roads / rails and the houses under the deck
            var bridgePiers = decks.Count == 0 ? new List<(string, IReadOnlyList<Fdp.Toolkit.Terrain.DeckGeometry.Pier>)>()
                : PierPlan.For(decks, set.ReadPiers(), swX, swY, stored,
                               set.RoadsNet is string pierNet ? Corridors.Read(pierNet, ax, ay).Edges : new List<Corridors.Edge>(), built, rep);
            Stage("store"); progress?.Report(new ImportProgress("levelling", 0.8));
            // ⭐ G-25 / V-21 — the copied net re-elevated from the LEVELLED store (forced: netconvert's / the pipeline's old z overwritten; net − anchor = local)
            if (netFile != null)
            {
                // ⭐ CE-5057 (D-7) — a bridged edge's lanes (and a junction ON a bridge) take the deck's height, not the river bed's
                var onDeck = new Dictionary<string, Func<double, double, double>>(StringComparer.Ordinal);
                var junctionZ = new Dictionary<string, double>(StringComparer.Ordinal);
                var junctionAt = decks.Count > 0 && set.RoadsNet is string jn ? Corridors.Read(jn, ax, ay).Junctions.ToDictionary(j => j.Id, j => j.At) : null;
                // per bridged edge, its decks (an edge longer than its structure may have several, or none): a lane point ON one takes the deck's height, any other the ground's
                var decksOf = new Dictionary<string, List<Bridges.Deck>>(StringComparer.Ordinal);
                foreach (var d in decks)
                    foreach (var id in d.EdgeIds) { if (!decksOf.TryGetValue(id, out var l)) decksOf[id] = l = new List<Bridges.Deck>(); l.Add(d); }
                foreach (var (id, list) in decksOf)
                    onDeck[id] = (x, y) =>
                    {
                        var p = new System.Numerics.Vector2((float)(x - ax), (float)(y - ay));
                        foreach (var d in list) if (d.Covers(p, out float z)) return z;
                        return stored(p.X, p.Y);
                    };
                foreach (var d in decks)
                    foreach (var j in d.InnerJunctions)
                        if (junctionAt != null && junctionAt.TryGetValue(j, out var at) && d.Covers(at, out float jz)) junctionZ[j] = jz;
                var res = Hrot.Terrain.InputSet.NetElevation.Apply(Path.Combine(tmp, netFile), (x, y) => stored((float)(x - ax), (float)(y - ay)), force: true,
                                                                   edgeSurface: onDeck, junctionZ: junctionZ);
                rep.NetPointsElevated = res.PointsAfter;
            }
            var (heightsFile, sparseGround) = (ground.HeightsFile, ground.Sparse);
            ground = null!; stored = null!;   // the posts are on disk: not held through the vegetation and the navmesh
            progress?.Report(new ImportProgress("heights", 1));
            Stage("net");
            foreach (var b in built.Where(b => !b.Solid)) TerrainFolderWriter.WriteTemplate(tmp, b.TemplateName!, b.TemplateJson!);
            rep.UnassignedSkipped = set.ReadUnassigned().Count;
            progress?.Report(new ImportProgress("buildings", 1));
            Stage("buildings");
            ct.ThrowIfCancellationRequested();

            var veg = VegetationStage.Run(set, swX, swY, width, height, roads, rep);
            rep.WaterAreas = water.Count;   // ⭐ CE-13092 — read (and carved) before the store, above
            var walls = set.ReadWalls().Select(wl => new WorldWall(
                wl.Line.Select(p => (Math.Round(p.X - swX, 3), Math.Round(p.Y - swY, 3))).ToList(), wl.Height, wl.Thickness,
                wl.Kind == "fence" ? "fence" : "wall", WallMaterial(wl.Kind))).ToList();
            rep.Walls = walls.Count;
            // ⭐ CE-12020 — the authored earthworks, terrain-local (input − the south-west corner, as every other feature)
            var earthworks = set.ReadGround().Select(g => g with { Points = g.Points.Select(p => (Math.Round(p.X - swX, 3), Math.Round(p.Y - swY, 3))).ToList() }).ToList();
            rep.GroundFeatures = earthworks.Count;
            // ⭐ CE-5503 — sand areas (beaches), terrain-local
            List<IReadOnlyList<(double X, double Y)>>? Local(string layer) => set.Has(layer)
                ? set.ReadAreas(layer).Select(a => (IReadOnlyList<(double X, double Y)>)a.Ring.Select(p => (Math.Round(p.X - swX, 3), Math.Round(p.Y - swY, 3))).ToList()).ToList()
                : null;
            var sand = Local(InputSetLayout.Sand);
            var scrub = Local(InputSetLayout.Scrub);   // ⭐ CE-5502
            progress?.Report(new ImportProgress("vegetation", 1));
            Stage("vegetation");
            ct.ThrowIfCancellationRequested();

            // ⭐ CE-13304 (§16) — the points of interest, terrain-local (input − the south-west corner, as the piers)
            var pois = set.ReadPois().Select(p => p with
            {
                X = Math.Round(p.X - swX, 3), Y = Math.Round(p.Y - swY, 3),
                Entrance = p.Entrance is { } e ? (Math.Round(e.X - swX, 3), Math.Round(e.Y - swY, 3)) : null,
            }).ToList();

            string worldFile = name + ".world.geojson";
            TerrainFolderWriter.WriteWorld(Path.Combine(tmp, worldFile), Describe(set), width, height, heightsFile, water, veg.Woods, built, walls, veg.LoneTrees, entrances, bridgeParts, earthworks, bridgePiers, sparseGround, builtUp, sand, scrub, pois);
            TerrainFolderWriter.WriteTerrainJson(Path.Combine(tmp, "terrain.json"), name, worldFile, m.Frame, swX, swY, netFile, ax, ay, roadsFile, Hrot.Terrain.InputSet.Manifest.Sha256(set.PathOf(InputSetLayout.Manifest)), Revision, bridgeRows, terrainWarnings);
            progress?.Report(new ImportProgress("write", 1));
            Stage("write");
            ct.ThrowIfCancellationRequested();

            // ⭐ CE-4393 — the whole navmesh into tmp/navtiles, BEFORE the swap: a cancelled or failed bake leaves no half-baked folder
            if (NavmeshPrefill != null)
            {
                // ⭐ CE-5502 — the committed preview goes in BEFORE the bake: the bake's stamp holds the folder's content hash, which reads it; carried only after
                //   the swap (CE-14019) the hash never matched again, and the first load gathered and hashed every tile (📐 arch-lipe: 87 s against 3 s)
                CarryCommittedPreview(target, tmp, rep);
                var navProgress = progress == null ? null : new Progress1(f => progress.Report(new ImportProgress("navmesh", f)));
                var nav = NavmeshPrefill.Bake(tmp, navProgress, ct);
                rep.NavmeshTiles = nav.Tiles; rep.NavmeshBaked = nav.Baked; rep.NavmeshFiles = nav.Files; rep.NavmeshBytes = nav.Bytes;
                progress?.Report(new ImportProgress("navmesh", 1));
                Stage("navmesh");
                ct.ThrowIfCancellationRequested();
            }
            rep.OutputBytes = Directory.EnumerateFiles(tmp, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);

            Swap(tmp, target, rep);
            return target;
        }
        catch
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    /// <summary>An <see cref="IProgress{T}"/> that reports on the CALLING thread (the bake's workers), never posting to a context.</summary>
    private sealed class Progress1 : IProgress<double>
    {
        private readonly Action<double> _report;
        public Progress1(Action<double> report) => _report = report;
        public void Report(double value) => _report(value);
    }

    /// <summary>
    /// ⭐⭐ AQ112 A (R-4280) — a replace KEEPS the old terrain: its whole folder is moved to <c>&lt;target&gt;/versions/&lt;oldContentHash&gt;/</c> (the catalog finds it by hash —
    /// <see cref="TerrainCatalog.ResolveDefinition(string, string?)"/>); an older <c>versions/</c> stays where it is, never nested into the new version. A folder with no
    /// <c>terrain.json</c> (nothing to name a hash) is simply replaced. A failure while filing the old version leaves it in its <c>.old-</c> folder and warns — the new terrain is already in place.
    /// </summary>
    /// <summary>
    /// ⭐⭐⭐ <c>CE-14019</c> (aero; 📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §56) — carry the terrain's COMMITTED <c>preview.jpg</c> across a re-import.
    /// <para>🔒 <c>R-4117</c> (user): a terrain's <c>preview.jpg</c> is one of the few images committed to git on purpose — it is embedded in the product.
    /// ⛔ <b>No import produces one</b> (measured: a fresh <c>airfield</c> import writes heights, the net and roads, and no image), so
    /// <see cref="Swap"/> either DELETED it with the old folder or buried it under <c>versions/&lt;hash&gt;/</c>. Either way the working tree lost a
    /// committed file, silently, whenever another lane edited that terrain's input set.</para>
    /// 📐 Measured `2026-12-24`: `assets/terrain-input/coast` changed at 13:21 (CE-3846) and the next coast run deleted
    /// `assets/terrain/coast/preview.jpg`; four probes that ran once the terrain was WARM could not reproduce it, because a warm terrain is never re-imported.
    /// ⚠ Deliberately NARROW — only this one named file, because it is the only one the user's ruling commits into an import's own target.
    /// </summary>
    private static void CarryCommittedPreview(string old, string target, ImportReport rep)
    {
        const string Preview = "preview.jpg";
        try
        {
            string from = Path.Combine(old, Preview), to = Path.Combine(target, Preview);
            if (File.Exists(from) && !File.Exists(to)) File.Copy(from, to);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            rep.Warnings.Add($"the terrain's committed {Preview} could not be carried across the re-import ({e.Message})");
        }
    }

    private void Swap(string tmp, string target, ImportReport rep)
    {
        if (!Directory.Exists(target)) { Move(tmp, target); return; }
        string? oldHash = File.Exists(Path.Combine(target, TerrainCatalog.DefinitionFileName)) ? TerrainContentHash.OfTerrain(Path.Combine(target, TerrainCatalog.DefinitionFileName)) : null;
        string old = target + ".old-" + Guid.NewGuid().ToString("N")[..8];
        Move(target, old);
        try { Move(tmp, target); }
        catch { Move(old, target); throw; }
        CarryCommittedPreview(old, target, rep);   // ⭐ CE-14019 — see below: the preview is COMMITTED, and no import produces it
        if (oldHash == null) { try { Directory.Delete(old, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } return; }
        try
        {
            if (string.Equals(TerrainContentHash.OfTerrain(Path.Combine(target, TerrainCatalog.DefinitionFileName)), oldHash, StringComparison.Ordinal))
            {   // the very same content again: nothing to keep — but an older versions/ folder is carried over all the same
                string older = Path.Combine(old, TerrainCatalog.VersionsDirectoryName);
                if (Directory.Exists(older)) Move(older, Path.Combine(target, TerrainCatalog.VersionsDirectoryName));
                Directory.Delete(old, true);
                return;
            }
            string versions = Path.Combine(target, TerrainCatalog.VersionsDirectoryName);
            string oldVersions = Path.Combine(old, TerrainCatalog.VersionsDirectoryName);
            if (Directory.Exists(oldVersions)) Move(oldVersions, versions); else Directory.CreateDirectory(versions);
            string slot = Path.Combine(versions, oldHash);
            if (Directory.Exists(slot)) Directory.Delete(old, true);   // the very same content was kept already
            else Move(old, slot);
            rep.KeptVersionHash = oldHash;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            rep.Warnings.Add($"the old terrain version {oldHash} could not be filed under versions/ ({e.Message}); it stays in '{old}'");
        }
    }

    // Windows: a folder whose files were JUST written (or are open in a viewer) is briefly held by the virus scanner / indexer, and renaming it
    // fails with "access denied" — measured as a flaky import on the user's machine; a few short retries ride it out
    private static void Move(string from, string to)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { Directory.Move(from, to); return; }
            catch (Exception e) when ((e is IOException || e is UnauthorizedAccessException) && attempt < 20 && Directory.Exists(from) && !Directory.Exists(to))
            {
                Thread.Sleep(50 * (attempt + 1));
            }
        }
    }

    /// <summary>Wall kinds of the input set (stone / mud / fence / hedge, and the OSM names) → the material library's names.</summary>
    public static string WallMaterial(string kind) => kind switch
    {
        "fence" => "fence-wood", "hedge" => "hedge", "mud" => "earth-berm",
        "retaining_wall" or "city_wall" => "concrete",
        _ => "brick",   // stone, wall
    };

    private static string Describe(InputSetReader set)
    {
        string text = $"Imported by hrot-terrain-import (CE-4368) from the input set '{set.Manifest.Name}'. Local metres = the set's metres minus the south-west corner of its bounds ({set.Manifest.MinX:0.##}, {set.Manifest.MinY:0.##}); X east, Y north, Z up.";
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(set.PathOf(InputSetLayout.Manifest)));
            if (doc.RootElement.TryGetProperty("source", out var src) && src.TryGetProperty("attribution", out var at) && at.GetString() is string a) text += " " + a + ".";
            else if (doc.RootElement.TryGetProperty("generator", out var g) && g.TryGetProperty("name", out var gn)) text += $" Generated by {gn.GetString()}.";
        }
        catch (JsonException) { }
        return text;
    }

    [GeneratedRegex("\"terrainName\"\\s*:\\s*\"([^\"]*)\"")]
    private static partial Regex TerrainNameKey();

    /// <summary>
    /// The scenarios (folder names under the scenarios root) whose <c>scenario.json</c> header names this terrain — <c>header.terrainName</c>,
    /// which the scenario serializer writes first; any depth under the scenarios root (<c>ScenarioHeaderDto.TerrainName</c>), so the first 64 KB are enough.
    /// </summary>
    public IReadOnlyList<string> ScenariosUsing(string terrainName)
    {
        var list = new List<string>();
        if (!Directory.Exists(ScenariosRoot)) return list;
        // ⭐ CE-4360 (Q-S2) — every scenario folder at any depth, named by its leaf; ordinal by name (as the top-level listing was)
        foreach (var folder in Fdp.Toolkit.Orchestration.ScenarioFolderIndex.Enumerate(ScenariosRoot).OrderBy(f => f.Name, StringComparer.Ordinal))
        {
            var dir = folder.Directory;
            string file = Path.Combine(dir, "scenario.json");
            if (!File.Exists(file)) continue;
            var buf = new char[65536];
            int n;
            using (var r = new StreamReader(file)) n = r.Read(buf, 0, buf.Length);
            var mt = TerrainNameKey().Match(new string(buf, 0, n));
            if (mt.Success && string.Equals(mt.Groups[1].Value, terrainName, StringComparison.Ordinal)) list.Add(Path.GetFileName(dir));
        }
        return list;
    }
}

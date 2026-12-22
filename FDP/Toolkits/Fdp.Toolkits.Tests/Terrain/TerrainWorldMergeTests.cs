using System.Numerics;
using System;
using System.IO;
using System.Linq;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ O-2 (CE-4416, docs/DESIGN_Terrain_Authoring.md §18a) — the general world MERGE (<see cref="TerrainWorldMerge"/>) and the overlay reader
    /// (<see cref="TerrainFolderWorld.ReadOverlay"/>): the overlay APPENDS, base indices never move, every cross-index of an overlay part is offset.
    /// </summary>
    public sealed class TerrainWorldMergeTests
    {
        // base: a closed house "B" at (20,20) with a door; overlay: another house "O" with a door and a roof slab at (80,20) (indices from 0 in its own world)
        internal const string Base = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,60,60],"groundZ":0},"features":[
              {"type":"Feature","properties":{"kind":"building","label":"B","doors":{"front":"open"},"building":{
                 "footprint":[[0,0],[10,0],[10,8],[0,8]],
                 "storeys":[{"height":3,"walls":[
                      {"from":[0,0],"to":[10,0],"openings":[{"kind":"door","at":4.4,"width":1.2,"doorId":"front"}]},
                      {"from":[10,0],"to":[10,8]},{"from":[10,8],"to":[0,8]},{"from":[0,8],"to":[0,0]}]}]}},
               "geometry":{"type":"Point","coordinates":[20,20]}}]}
            """;

        internal const string Overlay = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[60,0,120,60],"groundZ":0},"features":[
              {"type":"Feature","properties":{"kind":"building","label":"O","doors":{"front":"open"},"building":{
                 "footprint":[[0,0],[10,0],[10,8],[0,8]],
                 "storeys":[{"height":3,"walls":[
                      {"from":[0,0],"to":[10,0],"openings":[{"kind":"door","at":4.4,"width":1.2,"doorId":"front"}]},
                      {"from":[10,0],"to":[10,8]},{"from":[10,8],"to":[0,8]},{"from":[0,8],"to":[0,0]}]}]}},
               "geometry":{"type":"Point","coordinates":[80,20]}},
              {"type":"Feature","properties":{"kind":"surface","surface":"forest"},"geometry":{"type":"Polygon","coordinates":[[[100,40],[110,40],[110,50],[100,50],[100,40]]]}}]}
            """;

        internal static TerrainWorld BaseWorld() => TerrainWorldParser.Parse(Base, "range");
        internal static TerrainWorld OverlayWorld() => TerrainWorldParser.Parse(Overlay, "range");

        /// <summary>
        /// Base parts keep their index (same objects, same positions); overlay part i lands at base.Count + i and EVERY cross-index is offset: a prism's Panel / Building, a walkable's
        /// Building, a panel's Building, a door's Panel (its Opening is panel-local, NOT offset) — the door still names ITS panel's opening. 🔴 Red-proof: drop the <c>Panel</c> offset of
        /// the door (or the prism's <c>Building</c>) in <see cref="TerrainWorldMerge.Merge"/> ⇒ this fails.
        /// </summary>
        [Fact]
        public void Merge_AppendsTheOverlay_AndOffsetsEveryCrossIndex_WhileTheBaseKeepsItsIndices()
        {
            var b = BaseWorld(); var o = OverlayWorld();
            Assert.NotEmpty(o.Walkables);   // the house has a roof slab
            var m = TerrainWorldMerge.Merge(b, o);

            Assert.Equal(b.Prisms.Count + o.Prisms.Count, m.Prisms.Count);
            Assert.Equal(b.Walkables.Count + o.Walkables.Count, m.Walkables.Count);
            Assert.Equal(b.Panels.Count + o.Panels.Count, m.Panels.Count);
            Assert.Equal(b.Buildings.Count + o.Buildings.Count, m.Buildings.Count);
            Assert.Equal(b.Doors.Count + o.Doors.Count, m.Doors.Count);
            Assert.Equal(b.Surfaces.Count + o.Surfaces.Count, m.Surfaces.Count);

            for (int i = 0; i < b.Prisms.Count; i++) Assert.Same(b.Prisms[i], m.Prisms[i]);          // the base's own indices, unchanged
            for (int i = 0; i < b.Panels.Count; i++) Assert.Same(b.Panels[i], m.Panels[i]);
            for (int i = 0; i < b.Doors.Count; i++) Assert.Same(b.Doors[i], m.Doors[i]);
            for (int i = 0; i < b.Buildings.Count; i++) Assert.Same(b.Buildings[i], m.Buildings[i]);
            for (int i = 0; i < b.Walkables.Count; i++) Assert.Same(b.Walkables[i], m.Walkables[i]);

            for (int i = 0; i < o.Prisms.Count; i++)
            {
                var p = m.Prisms[b.Prisms.Count + i];
                Assert.Equal(o.Prisms[i].Panel < 0 ? -1 : o.Prisms[i].Panel + b.Panels.Count, p.Panel);
                Assert.Equal(o.Prisms[i].Building < 0 ? -1 : o.Prisms[i].Building + b.Buildings.Count, p.Building);
                Assert.Equal(o.Prisms[i].Footprint, p.Footprint);
            }
            for (int i = 0; i < o.Walkables.Count; i++)
                Assert.Equal(o.Walkables[i].Building < 0 ? -1 : o.Walkables[i].Building + b.Buildings.Count, m.Walkables[b.Walkables.Count + i].Building);
            for (int i = 0; i < o.Panels.Count; i++)
                Assert.Equal(o.Panels[i].Building < 0 ? -1 : o.Panels[i].Building + b.Buildings.Count, m.Panels[b.Panels.Count + i].Building);
            for (int i = 0; i < o.Doors.Count; i++)
            {
                var d = m.Doors[b.Doors.Count + i];
                Assert.Equal(o.Doors[i].Panel + b.Panels.Count, d.Panel);
                Assert.Equal(o.Doors[i].Opening, d.Opening);                                           // panel-local: not offset
                Assert.Equal(d.Key, m.Panels[d.Panel].Openings[d.Opening].DoorKey);                    // it still names ITS panel's opening
                Assert.Equal("O", m.Buildings[m.Panels[d.Panel].Building].Label);                      // ...of the overlay's building
                Assert.Equal(b.Doors.Count + i, m.DoorIndexOf(d.Key));
            }

            Assert.Equal(new System.Numerics.Vector2(0, 0), m.BoundsMin);                              // the union
            Assert.Equal(new System.Numerics.Vector2(120, 60), m.BoundsMax);
            Assert.Equal("range", m.Name);
        }

        /// <summary>A key must stay globally unique: a building label or a door key present in both is a thrown error naming it. 🔴 Red-proof: drop either check ⇒ no throw.</summary>
        [Fact]
        public void Merge_ADuplicateBuildingLabelOrDoorKey_Throws_NamingIt()
        {
            var b = BaseWorld();
            var sameLabel = Assert.Throws<ArgumentException>(() => TerrainWorldMerge.Merge(b, BaseWorld()));
            Assert.Contains("'B'", sameLabel.Message);
            var sameDoor = Assert.Throws<ArgumentException>(() => TerrainWorldMerge.Merge(b, new TerrainWorld { Doors = b.Doors }));   // no building: only the door key clashes
            Assert.Contains(b.Doors[0].Key, sameDoor.Message);
        }

        /// <summary>The seed folders of the merged world are the base's, then the overlay's; a derived world (obstacles) keeps them.</summary>
        [Fact]
        public void Merge_SeedFoldersAreTheBasesThenTheOverlays_AndASingleFolderWorldDefaultsToItsSourceFolder()
        {
            var b = new TerrainWorld { SourceFolder = "/t/base" };
            var o = new TerrainWorld { SourceFolder = "/t/overlay" };
            Assert.Equal(new[] { "/t/base" }, b.SeedFolders);
            Assert.Empty(new TerrainWorld().SeedFolders);
            var m = TerrainWorldMerge.Merge(b, o);
            Assert.Equal(new[] { "/t/base", "/t/overlay" }, m.SeedFolders);
            Assert.Equal("/t/base", m.SourceFolder);
            var car = TerrainObstacles.PrismOf(new System.Numerics.Vector3(1, 1, 0), 0f, new ObstacleShape { Length = 4f, Width = 2f, Height = 1.5f }, m.Materials.Get("concrete", "t"), "o");
            Assert.Equal(m.SeedFolders, TerrainObstacles.With(m, new[] { car }).SeedFolders);
        }

        /// <summary>
        /// ⭐ The merged world's navmesh bake seeds from EVERY folder's <c>navtiles/</c> (the base's, then the overlay's): each part's tiles, prefilled alone, are cache hits in the merged bake;
        /// with the overlay's folder gone only the base's are. 🔴 Red-proof: make <c>RecastNavmeshFactory</c> seed from the first folder only ⇒ the two counts are equal.
        /// </summary>
        [Fact]
        public void TheMergedBake_SeedsFromTheBasesAndTheOverlaysTiles()
        {
            string root = Path.Combine(Path.GetTempPath(), "seeds-" + Guid.NewGuid().ToString("N"));
            string a = Path.Combine(root, "base"), o = Path.Combine(root, "overlay");
            Directory.CreateDirectory(a); Directory.CreateDirectory(o);
            try
            {
                var wa = TerrainWorldParser.Parse(Base, "range", new TerrainAssets { Folder = a });
                var wo = TerrainWorldParser.Parse(Overlay, "range", new TerrainAssets { Folder = o });
                var layers = NavLayerMask.Infantry;
                new RecastNavmeshFactory { Layers = layers, TileCache = NavTileCache.ForPrefill(Path.Combine(a, NavTileCache.TerrainFolderName)) }.Build(wa);
                new RecastNavmeshFactory { Layers = layers, TileCache = NavTileCache.ForPrefill(Path.Combine(o, NavTileCache.TerrainFolderName)) }.Build(wo);
                var merged = TerrainWorldMerge.Merge(wa, wo);
                Assert.Equal(new[] { a, o }, merged.SeedFolders);

                var both = new RecastNavmeshFactory { Layers = layers, TileCache = new NavTileCache() };
                both.Build(merged);
                Directory.Move(Path.Combine(o, NavTileCache.TerrainFolderName), Path.Combine(o, "gone"));
                var baseOnly = new RecastNavmeshFactory { Layers = layers, TileCache = new NavTileCache() };
                baseOnly.Build(merged);

                Assert.True(baseOnly.LastStats.FromCache > 0, "the base's prefilled tiles are hits");
                Assert.True(both.LastStats.FromCache > baseOnly.LastStats.FromCache, $"the overlay's tiles are hits too ({both.LastStats.FromCache} vs {baseOnly.LastStats.FromCache})");
            }
            finally { try { Directory.Delete(root, true); } catch { } }
        }

        /// <summary>
        /// <c>ReadOverlay</c> reads <c>overlay.json</c> + the world file it names through the one parser: a template placement resolves from the shared
        /// buildings root passed in (the base terrain's <c>assets/buildings</c> in production), SourceFolder is the overlay folder, and the header fields come back.
        /// 🔴 Red-proof: pass no shared root (or parse with <c>TerrainAssets.None</c>) ⇒ "building template 'shared-hut' was not found".
        /// </summary>
        [Fact]
        public void ReadOverlay_ReadsTheHeaderAndTheWorld_ResolvingSharedTemplates()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ovl-" + Guid.NewGuid().ToString("N"));
            string shared = Path.Combine(Path.GetTempPath(), "ovl-shared-" + Guid.NewGuid().ToString("N"));   // stands for the base terrain's shared assets/buildings
            Directory.CreateDirectory(dir); Directory.CreateDirectory(shared);
            try
            {
                File.WriteAllText(Path.Combine(shared, "shared-hut.building.json"), """{"solid":true,"footprint":[[0,0],[4,0],[4,4],[0,4]],"height":3}""");
                File.WriteAllText(Path.Combine(dir, "overlay.json"),
                    """{"format":1,"contentHash":"abc","base":{"name":"bt-range","contentHash":"def"},"scenario":"s1","world":"overlay.world.geojson"}""");
                File.WriteAllText(Path.Combine(dir, "overlay.world.geojson"), """
                    {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,200],"groundZ":0},"features":[
                     {"type":"Feature","properties":{"kind":"building","template":"shared-hut","label":"g1/0"},"geometry":{"type":"Point","coordinates":[100,100]}}]}
                    """);
                var ov = TerrainFolderWorld.ReadOverlay(dir, "bt-range", shared);
                Assert.Equal(1, ov.Header.Format); Assert.Equal("abc", ov.Header.ContentHash);
                Assert.Equal("bt-range", ov.Header.BaseName); Assert.Equal("def", ov.Header.BaseHash); Assert.Equal("s1", ov.Header.ScenarioId);
                Assert.Equal(Path.GetFullPath(dir), ov.World.SourceFolder);
                Assert.Equal("g1/0", Assert.Single(ov.World.Buildings).Label);
                Assert.NotEmpty(ov.World.Prisms);
                Assert.Empty(ov.World.Doors);

                File.WriteAllText(Path.Combine(dir, "overlay.json"), """{"format":2}""");
                Assert.Throws<ArgumentException>(() => TerrainFolderWorld.ReadOverlay(dir, "bt-range"));
            }
            finally { try { Directory.Delete(dir, true); Directory.Delete(shared, true); } catch { } }
        }
    
        /// <summary>
        /// ⭐ O-1 (CE-4415, Terrain Authoring §18b) — the MEASUREMENT, opt-in (<c>HROT_MEASURE_OVERLAY=1</c>; input by
        /// <c>scratchpad/o1/split.py</c>: scale-1 split into a 951-house base and a 700-house + 40-woods overlay). Times the overlay read and the merge, and
        /// counts the navmesh tiles the overlay's parts touch (the tiles a compile must bake; every other tile is the base's). Writes the numbers to
        /// <c>HROT_MEASURE_OUT</c> (a JSON file). Skips silently when not asked for.
        /// </summary>
        [Fact]
        public void O1_Measure_AScaleOneOverlay()
        {
            if (Environment.GetEnvironmentVariable("HROT_MEASURE_OVERLAY") != "1") return;
            string root = Environment.GetEnvironmentVariable("HROT_REPO") ?? throw new InvalidOperationException("HROT_REPO");
            string baseDef = Path.Combine(root, "assets/terrain/scale-1-o1base/terrain.json");
            string ovDir = Path.Combine(root, "scenarios/scale-rig-o1/terrain-overlay");
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var def = TerrainFolderWorld.ReadDefinition(baseDef);
            var baseWorld = TerrainFolderWorld.ReadWorld(baseDef, def, "scale-1-o1base")!;
            long baseMs = sw.ElapsedMilliseconds; sw.Restart();
            var overlay = TerrainFolderWorld.ReadOverlay(ovDir, "scale-1-o1base", TerrainAssets.RecipesSibling(Path.GetDirectoryName(baseDef)!));
            long ovMs = sw.ElapsedMilliseconds; sw.Restart();
            var merged = TerrainWorldMerge.Merge(baseWorld, overlay.World);
            long mergeMs = sw.ElapsedMilliseconds;
            float t = RecastNavmeshBaker.DefaultTileMetres;
            var tiles = new System.Collections.Generic.HashSet<(int, int)>();
            void Box(System.Numerics.Vector2 min, System.Numerics.Vector2 max)
            {
                for (int x = (int)MathF.Floor(min.X / t); x <= (int)MathF.Floor(max.X / t); x++)
                    for (int y = (int)MathF.Floor(min.Y / t); y <= (int)MathF.Floor(max.Y / t); y++) tiles.Add((x, y));
            }
            foreach (var p in overlay.World.Prisms) Box(p.Min, p.Max);
            foreach (var w in overlay.World.Walkables) Box(w.Min, w.Max);
            foreach (var s in overlay.World.Surfaces) Box(s.Min, s.Max);
            var b = merged.BoundsMax - merged.BoundsMin;
            long allTiles = (long)MathF.Ceiling(b.X / t) * (long)MathF.Ceiling(b.Y / t);
            long bytes = 0; foreach (var f in Directory.EnumerateFiles(ovDir, "*", SearchOption.AllDirectories)) bytes += new FileInfo(f).Length;
            string json = $"{{\"baseReadMs\":{baseMs},\"overlayReadMs\":{ovMs},\"mergeMs\":{mergeMs},\"overlayBuildings\":{overlay.World.Buildings.Count},"
                + $"\"overlayPrisms\":{overlay.World.Prisms.Count},\"overlayPanels\":{overlay.World.Panels.Count},\"overlayDoors\":{overlay.World.Doors.Count},"
                + $"\"overlayWalkables\":{overlay.World.Walkables.Count},\"overlaySurfaces\":{overlay.World.Surfaces.Count},\"overlayFolderBytes\":{bytes},"
                + $"\"tilesTouched\":{tiles.Count},\"tilesInTerrainPerLayer\":{allTiles},\"mergedPrisms\":{merged.Prisms.Count}}}";
            File.WriteAllText(Environment.GetEnvironmentVariable("HROT_MEASURE_OUT") ?? Path.Combine(Path.GetTempPath(), "o1.json"), json);
        }

        /// <summary>
        /// ⭐ O-7 (CE-4418) step 1 — the MEASUREMENT of a live edit on scale-1, opt-in (<c>HROT_MEASURE_OVERLAY=1</c>; <c>HROT_MEASURE_OUT</c> = the table's file, else the temp folder; <c>HROT_REPO</c> = the repo root).
        /// A: today's path (<c>TerrainResidency.BakeObstacles</c>'s four stages: <c>TerrainObstacles.With</c>, <c>BepuTerrainIndex.AttachTo</c>, <c>RecastNavmeshFactory.Build</c> through an in-memory
        /// <c>NavTileCache</c>, <c>TerrainCoverProvider.Build</c>) for one wall, then the wall moved 2 m. B: a hamlet block expanded + merged + indexed + baked + covered, then moved 20 m.
        /// C: tiles touched vs total, and the all-hit navmesh build (hash + reassemble, no bake) as the floor. Skips silently when not asked for. ⚠ The first bake over scale-1 is COLD (≈ 9 min on 4 cores).
        /// </summary>
        [Fact]
        public void O7_Measure_ALiveEditOnScaleOne()
        {
            if (Environment.GetEnvironmentVariable("HROT_MEASURE_OVERLAY") != "1") return;
            string root = Environment.GetEnvironmentVariable("HROT_REPO") ?? ContentLayout.TryFindSourceTree() ?? throw new InvalidOperationException("HROT_REPO");
            string baseDef = Path.Combine(root, "assets", "terrain", "scale-1", "terrain.json");
            string baseFolder = Path.GetDirectoryName(baseDef)!;
            var table = new System.Text.StringBuilder();
            void Row(string k, string v) { table.AppendLine($"{k,-58} {v}"); Console.WriteLine($"[O7] {k,-58} {v}"); }
            long Ms(Action a) { var w = System.Diagnostics.Stopwatch.StartNew(); a(); return w.ElapsedMilliseconds; }
            RecastNavmeshFactory factory = null!;
            void Stages(string tag) { var st = factory!.LastStats; Row($"{tag} stages: wall total / parallel / assemble ms", $"{st.Milliseconds} / {st.ParallelMs} / {st.AssembleMs}"); Row($"{tag} thread-ms: gather / hash / cache(read+deserialise) / bake", $"{st.GatherMs} / {st.HashMs} / {st.CacheMs} / {st.BakeMs}"); }
            long Med(Action a) { var t = new long[3]; for (int i = 0; i < 3; i++) t[i] = Ms(a); Array.Sort(t); return t[1]; }

            TerrainWorld baseWorld = null!;
            Row("read scale-1 (TerrainFolderWorld.ReadWorld) ms", Ms(() => baseWorld = TerrainFolderWorld.ReadWorld(baseDef, TerrainFolderWorld.ReadDefinition(baseDef), "scale-1")!).ToString());
            Row("base: prisms / buildings / walkables / surfaces", $"{baseWorld.Prisms.Count} / {baseWorld.Buildings.Count} / {baseWorld.Walkables.Count} / {baseWorld.Surfaces.Count}");
            factory = new RecastNavmeshFactory { TileCache = new NavTileCache() };   // memory only: what a warm editor's cache is, without the disk
            var concrete = baseWorld.Materials.Get("concrete", "measure");
            var site = baseWorld.Buildings[baseWorld.Buildings.Count / 2].Position + new System.Numerics.Vector2(40f, 0f);
            Row("edit site (m)", $"{site.X:0},{site.Y:0}");
            TerrainPrism Wall(float dx) => TerrainObstacles.PrismOf(new System.Numerics.Vector3(site.X + dx, site.Y, 0f), 0f, new ObstacleShape { Length = 5f, Width = 0.3f, Height = 2f }, concrete, "obstacle:1");

            // ── A. today's baseline ─────────────────────────────────────────────────────────────────────────────────────────────────────────
            TerrainWorld w1 = null!;
            Row("A0 With(base, 1 wall) ms", Ms(() => w1 = TerrainObstacles.With(baseWorld, new[] { Wall(0f) })).ToString());
            Row("A0 index (BepuTerrainIndex.AttachTo) ms", Ms(() => Fdp.Toolkit.Spatial.Bepu.BepuTerrainIndex.AttachTo(w1)).ToString());
            Row("A0 navmesh COLD (first bake of the town) ms", Ms(() => factory.Build(w1)).ToString());
            Row("A0 navmesh tiles / baked / from cache", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache}");
            Row("A0 cover ms", Ms(() => Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(w1)).ToString());

            TerrainWorld w2 = null!;
            Row("A1 With(base, wall moved 2 m) ms (median of 3)", Med(() => w2 = TerrainObstacles.With(baseWorld, new[] { Wall(2f) })).ToString());
            Row("A1 index ms (median of 3)", Med(() => Fdp.Toolkit.Spatial.Bepu.BepuTerrainIndex.AttachTo(w2 = TerrainObstacles.With(baseWorld, new[] { Wall(2f) }))).ToString());
            Row("A1 navmesh, warm cache ms", Ms(() => factory.Build(w2)).ToString());
            Row("A1 navmesh tiles / baked / from cache", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache}"); Stages("A1");
            Row("A1 cover ms (median of 3)", Med(() => Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(w2)).ToString());
            // O-7 A — the same edit with the DIRTY path: the wall moved 2 m again, told where it changed (its old and new box)
            var w3 = TerrainObstacles.With(baseWorld, new[] { Wall(4f) });
            Row("A2 (dirty) navmesh ms", Ms(() => factory.Build(w3, new[] { (w2.Prisms[^1].Min, w2.Prisms[^1].Max), (w3.Prisms[^1].Min, w3.Prisms[^1].Max) })).ToString());
            Row("A2 (dirty) tiles / baked / from cache / reused", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache} / {factory.LastStats.Reused}"); Stages("A2 dirty");
            w2 = w3;
            long floorMs = Ms(() => factory.Build(w2));
            Row("C  navmesh, EVERY tile a hit (no bake) ms", floorMs.ToString());
            Row("C  … tiles / baked / from cache", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache}");

            // ── B. a block edit ────────────────────────────────────────────────────────────────────────────────────────────────────────────
            var recipe = TerrainRecipe.Find("hamlet", new[] { Path.Combine(root, "assets", "terrain-recipes") });
            var assets = TerrainAssets.ForFolder(baseFolder);
            (TerrainWorld Merged, TerrainWorld Overlay) Edit(float dx, string tag, bool timed)
            {
                FeatureExpansion x = null!; TerrainWorld overlay = null!, merged = null!;
                long te = Ms(() => x = FeatureExpander.Expand(recipe, 21, site + new System.Numerics.Vector2(dx, 0f), 0f, TerrainBlock.FitAll, baseWorld, "g1", assets));
                string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"groundZ\":" + baseWorld.GroundZ.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    + ",\"bounds\":[" + string.Join(",", new[] { baseWorld.BoundsMin.X, baseWorld.BoundsMin.Y, baseWorld.BoundsMax.X, baseWorld.BoundsMax.Y }.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture))) + "]},\"features\":["
                    + string.Join(",", x.Features.Select(f => f.ToJsonString())) + "]}";
                long tp = Ms(() => overlay = TerrainWorldParser.Parse(json, "scale-1", assets));
                long tm = Ms(() => merged = TerrainWorldMerge.Merge(baseWorld, overlay));
                if (timed) { Row($"{tag} expand ({x.Houses} houses, {x.Woods} woods) ms", te.ToString()); Row($"{tag} parse overlay world ms", tp.ToString()); Row($"{tag} merge ms", tm.ToString()); }
                return (merged, overlay);
            }
            var (m1, o1) = Edit(0f, "B0", true);
            Row("B0 index ms", Ms(() => Fdp.Toolkit.Spatial.Bepu.BepuTerrainIndex.AttachTo(m1)).ToString());
            Row("B0 navmesh (warm for the base; the block's tiles are new) ms", Ms(() => factory.Build(m1)).ToString());
            Row("B0 navmesh tiles / baked / from cache", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache}");
            Row("B0 cover ms", Ms(() => Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(m1)).ToString());

            var (m2, o2) = Edit(20f, "B1 (moved 20 m)", true);
            Row("B1 index ms", Ms(() => Fdp.Toolkit.Spatial.Bepu.BepuTerrainIndex.AttachTo(m2)).ToString());
            Row("B1 navmesh (old + new block tiles in the cache) ms", Ms(() => factory.Build(m2)).ToString());
            Row("B1 navmesh tiles / baked / from cache", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache}");
            Stages("B1"); int bakedByMove = factory.LastStats.Baked, tilesAll = factory.LastStats.Tiles;
            // O-7 A — the block moved another 20 m, told where it changed (the old and new block's parts)
            var (m3, o3) = Edit(40f, "B2 (moved 20 m more)", true);
            var dirtyB = new System.Collections.Generic.List<(System.Numerics.Vector2, System.Numerics.Vector2)>();
            foreach (var o in new[] { o2, o3 }) { foreach (var p in o.Prisms) dirtyB.Add((p.Min, p.Max)); foreach (var w in o.Walkables) dirtyB.Add((w.Min, w.Max)); foreach (var sf in o.Surfaces) dirtyB.Add((sf.Min, sf.Max)); }
            Row("B2 (dirty) index ms", Ms(() => Fdp.Toolkit.Spatial.Bepu.BepuTerrainIndex.AttachTo(m3)).ToString());
            Row("B2 (dirty) navmesh ms", Ms(() => factory.Build(m3, dirtyB)).ToString());
            Row("B2 (dirty) tiles / baked / from cache / reused", $"{factory.LastStats.Tiles} / {factory.LastStats.Baked} / {factory.LastStats.FromCache} / {factory.LastStats.Reused}"); Stages("B2 dirty");
            Row("B2 (dirty) cover ms", Ms(() => Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(m3)).ToString());
            Row("B1 cover ms", Ms(() => Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(m2)).ToString());

            // ── C. tiles touched vs total; the cost of looking at every tile ───────────────────────────────────────────────────────────────
            float t = RecastNavmeshBaker.DefaultTileMetres;
            var touched = new System.Collections.Generic.HashSet<(int, int)>();
            void Box(System.Numerics.Vector2 lo, System.Numerics.Vector2 hi)
            {
                for (int tx = (int)MathF.Floor(lo.X / t); tx <= (int)MathF.Floor(hi.X / t); tx++)
                    for (int tz = (int)MathF.Floor(lo.Y / t); tz <= (int)MathF.Floor(hi.Y / t); tz++) touched.Add((tx, tz));
            }
            foreach (var o in new[] { o1, o2 })
            { foreach (var p in o.Prisms) Box(p.Min, p.Max); foreach (var w in o.Walkables) Box(w.Min, w.Max); foreach (var sf in o.Surfaces) Box(sf.Min, sf.Max); }
            Row("C  tile squares touched by the old + new block (boxes, 24 m)", touched.Count.ToString());
            Row("C  navmesh work tiles in the town (layers x squares with geometry)", tilesAll.ToString());
            Row("C  tiles the move actually baked (changed keys)", bakedByMove.ToString());
            long floor2 = Ms(() => factory.Build(m2));
            Row("C  EVERY tile a hit on the merged block world ms", floor2.ToString()); Stages("C floor");
            // the gather half of that floor, sampled: TerrainTileTriangles.Gather over 200 squares around the site, scaled to every square
            var tri = new TerrainTileTriangles(m2);
            var verts = new System.Collections.Generic.List<float>(); var idx = new System.Collections.Generic.List<int>();
            int sx = (int)MathF.Floor(site.X / t), sz = (int)MathF.Floor(site.Y / t), n = 0;
            long gather = Ms(() => { for (int dx = -7; dx <= 7; dx++) for (int dz = -7; dz <= 7; dz++) { verts.Clear(); idx.Clear(); tri.Gather((sx + dx) * t, (sz + dz) * t, (sx + dx + 1) * t, (sz + dz + 1) * t, verts, idx); n++; } });
            long squares = (long)MathF.Ceiling((m2.BoundsMax.X - m2.BoundsMin.X) / t) * (long)MathF.Ceiling((m2.BoundsMax.Y - m2.BoundsMin.Y) / t);
            Row("C  Gather over 225 squares around the site ms (a dense town part)", gather.ToString());
            Row("C  … scaled to every square of the terrain ms (upper bound: the rest is sparser)", (gather * squares / Math.Max(1, n)).ToString());

            // ── D. incremental-capable? (by reading the code) ──────────────────────────────────────────────────────────────────────────────
            Row("D  BepuTerrainIndex", "whole only: ctor builds the tree from every prism/walkable; AttachTo replaces it (BepuTerrainIndex.cs:17-64); no Add/Remove");
            Row("D  TerrainCoverProvider", "whole only: Build loops every prism and panel (TerrainCoverProvider.cs:47-69); PointsAround (:77) is per piece but the provider is an immutable array");
            File.WriteAllText(Environment.GetEnvironmentVariable("HROT_MEASURE_OUT") ?? Path.Combine(Path.GetTempPath(), "o7.txt"), table.ToString());
        }


        // ── CE-4597 (P-3; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4 G-5, G-6) — a scenario house stands on its pad wherever the overlay merges ──

        /// <summary>A 1 m grid over 0..100 rising 0.2 m per metre to the east.</summary>
        private static TerrainWorld SlopeBase()
        {
            var sb = new System.Text.StringBuilder("ncols 101\nnrows 101\nxllcenter 0\nyllcenter 0\ncellsize 1\nNODATA_value -9999\n");
            for (int row = 0; row < 101; row++)
                for (int c = 0; c < 101; c++) sb.Append((0.2f * c).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(c < 100 ? " " : "\n");
            string grid = sb.ToString();
            const string geojson = "{ \"type\": \"FeatureCollection\", \"hrot\": { \"schemaVersion\": 1, \"bounds\": [0, 0, 100, 100], \"groundZ\": 0, \"heightGrid\": \"s.height.asc\" }, \"features\": [] }";
            return TerrainWorldParser.Parse(geojson, "slope", new TerrainAssets { ReadFile = n => n == "s.height.asc" ? grid : null });
        }

        private static string House(string label, float x, float baseZ, bool pad) =>
            "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"" + label + "\",\"baseZ\":" + baseZ.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            (pad ? ",\"pad\":" + baseZ.ToString(System.Globalization.CultureInfo.InvariantCulture) : "") +
            ",\"building\":{\"footprint\":[[0,0],[8,0],[8,6],[0,6]],\"storeys\":[{\"height\":3,\"walls\":[{\"from\":[0,0],\"to\":[8,0]},{\"from\":[8,0],\"to\":[8,6]},{\"from\":[8,6],\"to\":[0,6]},{\"from\":[0,6],\"to\":[0,0]}]}]}}," +
            "\"geometry\":{\"type\":\"Point\",\"coordinates\":[" + x.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",40]}}";

        /// <summary>
        /// ⭐⭐ <c>CE-4597</c> (G-5, G-6) — an overlay house that stands on a pad (its feature carries <c>"pad"</c>) is cut into the base's ground at its base where the overlay
        /// merges — the same on every node, the base grid unchanged and its far tiles shared; an overlay house with no pad (a bridge, say) leaves the ground alone.
        /// 🔴 Red-proof: merge with the base's Height as it is ⇒ the uphill corner stays 1.6 m up.
        /// </summary>
        [Fact]
        public void CE4597_AnOverlayHouseOnAPad_IsCutIntoTheBase_AnotherWithoutOne_IsNot()
        {
            var b = SlopeBase();
            var o = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,100,100],\"groundZ\":0},\"features\":[" +
                House("p", 20f, 4f, pad: true) + "," + House("n", 60f, 12f, pad: false) + "]}", "slope");
            Assert.True(o.Buildings[0].Pad); Assert.False(o.Buildings[1].Pad);
            var m = TerrainWorldMerge.Merge(b, o);
            Assert.NotSame(b.Height, m.Height);
            Assert.InRange(m.Height!.Sample(28f, 46f), 3.99f, 4.01f);             // the pad house's uphill corner: on its pad (natural 5.6)
            Assert.InRange(b.Height!.Sample(28f, 46f), 5.59f, 5.61f);             // the base is unchanged
            Assert.InRange(m.Height.Sample(68f, 46f), 13.59f, 13.61f);            // the house with no pad: untouched slope
            Assert.Equal(TerrainWorldMerge.PadHeights(b.Height, o)!.Sample(24f, 43f), m.Height.Sample(24f, 43f));   // the same answer every merge
        }
    

        // ── ⭐ CE-5025 BE-1 (📄 docs/DESIGN_Terrain_Base_Edits.md D-2, D-3) — an overlay REMOVES a base building ─────────────────────────────────────────

        private static TerrainWorld SlopeBaseWith(params string[] features)
        {
            var sb = new System.Text.StringBuilder("ncols 101\nnrows 101\nxllcenter 0\nyllcenter 0\ncellsize 1\nNODATA_value -9999\n");
            for (int row = 0; row < 101; row++)
                for (int c = 0; c < 101; c++) sb.Append((0.2f * c).ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(c < 100 ? " " : "\n");
            string grid = sb.ToString();
            string geojson = "{ \"type\": \"FeatureCollection\", \"hrot\": { \"schemaVersion\": 1, \"bounds\": [0, 0, 100, 100], \"groundZ\": 0, \"heightGrid\": \"s.height.asc\" }, \"features\": [" + string.Join(",", features) + "] }";
            return TerrainWorldParser.Parse(geojson, "slope", new TerrainAssets { ReadFile = n => n == "s.height.asc" ? grid : null });
        }

        private const string SolidBlock = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"S\",\"height\":4},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[70,10],[76,10],[76,16],[70,16],[70,10]]]}}";

        /// <summary>
        /// ⭐⭐ <c>CE-5025</c> BE-1 — <see cref="TerrainWorldMerge.Without"/> drops a building RECORD with every part of it (panels, their prisms, its walkables, the doors in its panels) and a
        /// SOLID BLOCK prism by its label (an imported solid house has no record), re-points every remaining index (the kept house's panels, prisms and door still name ITS parts), and only
        /// WARNS for a label the world lacks. 🔴 Red-proof: leave the panel indices un-remapped ⇒ the kept house's door names a panel of the removed one ⇒ red.
        /// </summary>
        [Fact]
        public void CE5025_Without_DropsTheBuildingWithItsParts_AndASolidBlockByLabel_ReindexingTheRest()
        {
            var two = TerrainWorldMerge.Merge(BaseWorld(), OverlayWorld());   // B (base) then O (overlay) — two houses with doors, panels and prisms
            var withBlock = TerrainWorldMerge.Merge(two, TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,120,60],\"groundZ\":0},\"features\":[" + SolidBlock + "]}", "range"));
            Assert.Contains(withBlock.Prisms, p => p.Label == "S");

            var w = TerrainWorldMerge.Without(withBlock, new[] { "B", "S", "Z" });
            var o = Assert.Single(w.Buildings);
            Assert.Equal("O", o.Label);
            Assert.DoesNotContain(w.Prisms, p => p.Label == "S");
            Assert.All(w.Panels, p => Assert.Equal(0, p.Building));                                      // only O's panels, pointing at O (index 0)
            Assert.All(w.Prisms, p => Assert.True(p.Panel < 0 || w.Panels[p.Panel].Building == 0, $"prism {p.Label} names panel {p.Panel}"));
            Assert.All(w.Prisms, p => Assert.True(p.Building < 0 || p.Building == 0));
            var door = Assert.Single(w.Doors);
            Assert.Equal(0, w.Panels[door.Panel].Building);
            Assert.Equal(withBlock.Doors.Single(d => d.Key == door.Key).Center, door.Center);
            Assert.Contains(w.Warnings, x => x.Contains("'Z'"));
            Assert.Equal(withBlock.Panels.Count(p => withBlock.Buildings[p.Building].Label == "O"), w.Panels.Count);
            // ⭐ every prism of B is gone — its floors and roof caps (Building, no panel) as well as its walls: a kept one would remap to "no building" and slip past the
            //   index checks above (📐 red-proof found that blind spot)
            bool OfB(TerrainPrism p) => (p.Building >= 0 && withBlock.Buildings[p.Building].Label == "B")
                                        || (p.Panel >= 0 && withBlock.Panels[p.Panel].Building >= 0 && withBlock.Buildings[withBlock.Panels[p.Panel].Building].Label == "B");
            Assert.Equal(withBlock.Prisms.Count(p => !OfB(p) && p.Label != "S"), w.Prisms.Count);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5025</c> BE-1 (🔒 user: "removed building leaves bare flattened ground") — an EDIT (<see cref="TerrainFeature.Edit"/>, <c>remove</c>) of a base house on a slope, merged:
        /// the house and its parts are gone, its footprint is LEVELLED at its floor height (no longer an island), the slope away from it is untouched, and the other house stays.
        /// 🔴 Red-proof: drop the edit's level ground part ⇒ the footprint keeps the natural slope ⇒ red.
        /// </summary>
        [Fact]
        public void CE5025_AnEditRemovingABaseHouse_LeavesItsFootprintLevelledAtItsFloor()
        {
            var b = SlopeBaseWith(House("B", 20f, 4f, pad: false), House("C", 60f, 12f, pad: false));
            Assert.Equal(2, b.Buildings.Count);
            var parts = FeatureExpander.OfKind(TerrainFeature.Edit, "e1", "remove", 0f, 0f, 0u, new Vector2(24f, 43f), Array.Empty<Vector2>(), b, new TerrainAssets(), Array.Empty<string?>(), target: "B");
            Assert.Equal(2, parts.Count);                                                                 // the remove and the levelled ground
            var overlay = TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(b, parts).ToJsonString(), "slope", new TerrainAssets(), b.Height);
            Assert.Equal(new[] { "B" }, overlay.RemovedBuildings);

            var m = TerrainWorldMerge.Merge(b, overlay);
            Assert.Equal("C", Assert.Single(m.Buildings).Label);
            Assert.InRange(m.Height!.Sample(24f, 43f), 3.99f, 4.01f);   // the footprint's middle: its floor (natural 4.8)
            Assert.InRange(m.Height.Sample(27.5f, 45.5f), 3.99f, 4.01f); // its uphill corner (natural 5.5)
            Assert.InRange(m.Height.Sample(50f, 10f), 9.99f, 10.01f);    // away from it: the slope as it was
            Assert.InRange(b.Height!.Sample(24f, 43f), 4.79f, 4.81f);    // the base is unchanged
        }

        // ── ⭐ CE-4592 (P-5; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4a G-14, G-18, V-28) — authored ground shapes ─────────────────────────────

        private static TerrainWorld FlatBase()
        {
            int n = 201;
            return new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
        }

        private static TerrainWorld ShapeOverlay(params System.Text.Json.Nodes.JsonObject[] features)
        {
            var doc = new System.Text.Json.Nodes.JsonObject { ["type"] = "FeatureCollection", ["features"] = new System.Text.Json.Nodes.JsonArray(features.Select(f => (System.Text.Json.Nodes.JsonNode)f).ToArray()) };
            return TerrainWorldParser.Parse(doc.ToJsonString(), "overlay");
        }

        private static System.Text.Json.Nodes.JsonObject Ground(string key, string mode, float value, uint order, params Vector2[] square)
            => FeatureExpander.OfKind(TerrainFeature.Ground, key, mode, 0f, value, order, Vector2.Zero, square, FlatBase(), new TerrainAssets(), Array.Empty<string?>())[0];

        private static Vector2[] Square(float cx, float cy, float half) => new[] { new Vector2(cx - half, cy - half), new Vector2(cx + half, cy - half), new Vector2(cx + half, cy + half), new Vector2(cx - half, cy + half) };

        /// <summary>
        /// ⭐ G-14 — a Raise 5 m square compiled (the ONE expander), parsed and merged: inside +5, the skirt blends to the natural ground (≥ 1.5 × 5 = 7.5 m), outside
        /// untouched; a Level shape sets its height; where two overlap the NEWEST (the higher order) wins whichever is listed first (V-28). 🔴 Red-proof: drop
        /// <c>GroundShapes.Apply</c> from the merge ⇒ the hill is gone.
        /// </summary>
        [Fact]
        public void CE4592_AGroundShape_RaisesLevelsAndBlends_AndTheNewestWins()
        {
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(Ground("g1", "raise", 5f, 1, Square(0f, 0f, 10f))));
            Assert.Equal(5f, merged.GroundHeightAt(0f, 0f), 3);
            Assert.Equal(5f, merged.GroundHeightAt(9.5f, 0f), 3);
            float mid = merged.GroundHeightAt(10f + 3.75f, 0f);
            Assert.InRange(mid, 0.5f, 4.5f);                       // in the skirt
            Assert.Equal(0f, merged.GroundHeightAt(10f + 8f, 0f), 3);   // past the 7.5 m skirt

            var both = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(Ground("b", "level", 2f, 2, Square(5f, 0f, 6f)), Ground("a", "raise", 5f, 1, Square(0f, 0f, 10f))));
            Assert.Equal(2f, both.GroundHeightAt(5f, 0f), 3);       // the level (order 2) is the newest: it wins over the raise
            Assert.Equal(5f, both.GroundHeightAt(-8f, 0f), 3);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1963</c> / <c>CE-1964</c> (the user, `2026-11-17`: "the ditch tool draws a line but no ditch appears" · "the raise / lower tool does nothing") — on a FLAT
        /// terrain (no height grid, only <c>GroundZ</c>: bt-range, the test ranges) a ditch is carved and a raise raises, exactly as on a terrain with heights; outside the
        /// shapes the ground stays <c>GroundZ</c>. 📐 Reproduced live (the editor, bt-range): a ditch and a 2 m raise drawn ⇒ <c>/terrain/levels</c> read z 0 at both. Every
        /// rail above uses a base WITH a grid (<c>FlatBase</c> is a zero grid), which is why none saw it. 🔴 Red-proof: drop the flat grid in the merge ⇒ both read 0.
        /// </summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(34f)]
        public void CE1963_OnATerrainWithNoHeightGrid_ADitchIsCarved_AndARaiseRaises(float groundZ)
        {
            var bare = new TerrainWorld { Name = "flat-no-grid", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), GroundZ = groundZ };
            Assert.Null(bare.Height);
            var merged = TerrainWorldMerge.Merge(bare, ShapeOverlay(
                Ditch("d", "ditch", 0f, 1, Vector2.Zero, 0f, new Vector2(-20f, 0f), new Vector2(20f, 0f)),
                Ground("r", "raise", 2f, 2, Square(0f, 50f, 10f))));
            Assert.True(merged.GroundHeightAt(0f, 0f) <= groundZ - 0.9f, $"no ditch: z {merged.GroundHeightAt(0f, 0f):F2}");
            Assert.Equal(groundZ + 2f, merged.GroundHeightAt(0f, 50f), 2);
            Assert.Equal(groundZ, merged.GroundHeightAt(-80f, -80f), 3);   // untouched ground
            Assert.Equal(groundZ, merged.GroundHeightAt(99f, -99f), 3);     // the grid's edge stays the flat ground (beyond the bounds, CE-4122's hills as before)
        }

        /// <summary>⭐ V-28 / G-18 — a house inside a raised area keeps its ground (an island with a metre's margin); an unknown mode fails at the compile.</summary>
        [Fact]
        public void CE4592_AHouseInsideAShape_IsAnIsland_AndAnUnknownModeFails()
        {
            const string House = """{ "type": "Feature", "properties": { "kind": "building", "label": "H", "building": { "footprint": [[0,0],[6,0],[6,6],[0,6]], "storeys": [ { "height": 3, "walls": [ { "from": [0,0], "to": [6,0] }, { "from": [6,0], "to": [6,6] }, { "from": [6,6], "to": [0,6] }, { "from": [0,6], "to": [0,0] } ] } ] } }, "geometry": { "type": "Point", "coordinates": [-3, -3] } }""";
            var house = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(House)!;
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(house, Ground("g1", "raise", 4f, 1, Square(0f, 0f, 15f))));
            Assert.Equal(0f, merged.GroundHeightAt(0f, 0f), 3);     // the house's floor
            Assert.Equal(4f, merged.GroundHeightAt(10f, 10f), 3);   // the hill round it
            Assert.Throws<ArgumentException>(() => Ground("bad", "dig", 1f, 1, Square(0f, 0f, 2f)));
        }
    
        // ── ⭐ CE-4593 (P-6; §4c G-26…G-28, §4c-1 G-36) — ditches and foxholes ─────────────────────────────

        private static System.Text.Json.Nodes.JsonObject Ditch(string key, string mode, float depth, uint order, Vector2 at, float heading, params Vector2[] line)
            => FeatureExpander.OfKind(TerrainFeature.Ground, key, mode, heading, depth, order, at, line, FlatBase(), new TerrainAssets(), Array.Empty<string?>())[0];

        /// <summary>
        /// ⭐ G-26 / G-28 — a ditch drawn along a line is 2 m wide × 1 m deep, an obstacle area (every vehicle keeps out, D-2); an anti-tank ditch 4 × 2 m;
        /// a foxhole at a click and a heading a 2 m dip, no obstacle. ⭐ CE-13002 (MF-1a SL-5, D-1) — its banks are 1.5 × its depth wide, so never steeper than 45°
        /// (a man scrambles them); ⛔ SUPERSEDED CE-4593's 0.6·d + 0.3 steep bank (63° on an at-ditch). 🔴 Red-proof: the old skirt ⇒ the steepest bank is above 45°.
        /// </summary>
        [Fact]
        public void CE4593_ADitch_IsASteepBankedStrip_AndAnObstacle_AFoxholeADip()
        {
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(
                Ditch("d", "ditch", 0f, 1, Vector2.Zero, 0f, new Vector2(-20f, 0f), new Vector2(20f, 0f)),
                Ditch("a", "at-ditch", 0f, 2, Vector2.Zero, 0f, new Vector2(-20f, 30f), new Vector2(20f, 30f)),
                Ditch("f", "foxhole", 0f, 3, new Vector2(0f, -40f), 90f)));
            // ⭐ CE-13036 (VT-1) — the `ditch` and `foxhole` presets are V shapes now: 4.0 m at the centreline, natural ground one cell (1 m) each side
            Assert.Equal(-4f, merged.GroundHeightAt(0f, 0f), 3);           // the V's floor line
            Assert.Equal(-2f, merged.GroundHeightAt(0f, 0.5f), 2);         // half way up its side
            Assert.Equal(0f, merged.GroundHeightAt(0f, 1.0f), 3);          // one cell away: natural
            Assert.Equal(0f, merged.GroundHeightAt(0f, 4.0f), 3);          // past it: untouched
            // ⭐ CE-13002 — the anti-tank ditch (still a bank-skirted strip) has no bank steeper than a man's limit (45°), sampled every 5 cm
            for (float y = 25f; y < 35f; y += 0.05f)
            {
                float grade = MathF.Abs(merged.GroundHeightAt(0f, y + 0.05f) - merged.GroundHeightAt(0f, y)) / 0.05f;
                Assert.True(grade <= MathF.Tan(global::CarKinem.Controllers.HumanGait.MaxSlopeDegrees * MathF.PI / 180f) + 0.02f, $"the anti-tank ditch has a bank of {MathF.Atan(grade) * 180f / MathF.PI:F1}° at y {y:F2}");
            }
            Assert.Equal(-2f, merged.GroundHeightAt(0f, 30f), 3);          // the anti-tank ditch
            Assert.Equal(-4f, merged.GroundHeightAt(0f, -40f), 3);         // the foxhole's V
            Assert.Equal(-3.5f, merged.GroundHeightAt(0.5f, -40f), 3);     // along its heading (east): its 1.5 m segment; the 1 m posts are −4 and −3 (0.25 m past the segment's end)
            Assert.Equal(0f, merged.GroundHeightAt(0f, -41f), 3);          // across it, one cell away
            var obstacles = merged.GroundShapes.Where(g => g.Obstacle).ToList();
            Assert.Equal(2, obstacles.Count);                              // the trench and the anti-tank ditch, not the foxhole
            var vol = Fdp.Toolkit.Navigation.Recast.NavDoorways.Ditches(merged);
            // ⭐ CE-13056 — per ≤ 2 m piece of a V, two triangles of the board band (TrenchArea, a trench only) and two of the NULL volume under the boards (area 0: no floor under them)
            Assert.Equal(40, vol.Count(v => v.Area == Fdp.Toolkit.Navigation.Recast.NavDoorways.TrenchArea));   // the 40 m V trench: 20 pieces × 2 — infantry's cheap ground (CE-13016)
            Assert.Equal(2, vol.Count(v => v.Area == Fdp.Toolkit.Navigation.Recast.NavDoorways.CraterArea));    // the anti-tank ditch: closed to every vehicle
            Assert.Equal(42, vol.Count(v => v.Area == 0));                                                        // under the trench's boards (40) and the foxhole's (2)
        }

        /// <summary>
        /// ⭐ CE-13007 (MF-1 B-2 VG-5, D-2; 📄 docs/DESIGN_Terrain_Height.md §10.1) — a vehicle sent onto an anti-tank ditch's FLOOR (a point it cannot stand on) is routed to
        /// the NEAREST point it can reach, not refused; "is there a path to the floor?" still answers no. 📐 PROBES_Trench_Slope Q3: such orders moved 0 m in 60 s.
        /// 🔴 Red-proof: no nearest-point step in RoutePlanner ⇒ no route.
        /// </summary>
        [Fact]
        public void CE13007_SentOntoAnAntiTankDitchFloor_AVehicleIsRoutedToTheNearestPointItCanReach()
        {
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(
                Ditch("a", "at-ditch", 0f, 1, Vector2.Zero, 0f, new Vector2(-20f, 30f), new Vector2(20f, 30f))));
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Vehicle, TileCache = null }.Build(merged)!;
            var from = new Vector3(0f, -20f, 0f); var floor = new Vector3(0f, 30f, -2f);
            uint mask = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Vehicle;
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner();
            var backend = planner.Plan(new Fdp.Toolkit.Navigation.RouteQuery(from, floor, Fdp.Toolkit.Navigation.RoadUse.Neutral, Fdp.Toolkit.Navigation.NavigationBackend.Auto, mask),
                default, nav, null, out _);
            Assert.NotNull(backend);
            var end = planner.Points[^1];
            Assert.InRange(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(floor.X, floor.Y)), 2f, 12f);   // near the ditch, not in it
            Assert.False(nav.PathExists(from, floor, mask));                                                        // and still no path to the floor itself
            // a MAN's request is not changed: an unreachable order stays an answer his behaviour reads
            Assert.Null(planner.Plan(new Fdp.Toolkit.Navigation.RouteQuery(from, floor, Fdp.Toolkit.Navigation.RoadUse.Neutral, Fdp.Toolkit.Navigation.NavigationBackend.Auto,
                (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry), default, nav, null, out _));
        }

        /// <summary>
        /// ⭐ CE-13007 (VG-5) — a vehicle sent onto a 3 m berm's CREST (a vehicle-mesh island: flat on top, 45° flanks no hull climbs) drives to the nearest point it can
        /// reach below it. 📐 Measured: the crest is walkable (y 18–22), its flanks are not, and the planner refused the order. 🔴 Red-proof: keep "on the mesh ⇒ unreachable" ⇒ no route.
        /// </summary>
        [Fact]
        public void CE13007_SentOntoABermsCrest_AVehicleDrivesAsNearAsItCan()
        {
            int n = 201;
            var flat = new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
            var feat = FeatureExpander.OfKind(TerrainFeature.Ground, "b", "berm", 0f, 3f, 1, Vector2.Zero, new[] { new Vector2(-30f, 20f), new Vector2(30f, 20f) }, flat, new TerrainAssets(), Array.Empty<string?>());
            var merged = TerrainWorldMerge.Merge(flat, TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(flat, feat).ToJsonString(), "o", new TerrainAssets(), flat.Height));
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Vehicle, TileCache = null }.Build(merged)!;
            uint mask = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Vehicle;
            var crest = new Vector3(15f, 20f, merged.GroundHeightAt(15f, 20f));
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner();
            Assert.NotNull(planner.Plan(new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(15f, -5f, 0f), crest, Fdp.Toolkit.Navigation.RoadUse.Neutral,
                Fdp.Toolkit.Navigation.NavigationBackend.Auto, mask), default, nav, null, out _));
            var end = planner.Points[^1];
            Assert.InRange(end.Y, 8f, 15f);                     // at the berm's foot, on the near side
            Assert.True(end.Z < 0.5f, $"on the ground, not the crest: z {end.Z:F2}");
        }

        /// <summary>
        /// ⭐ CE-5014 (user finding `2026-11-16`: "fences or ditches … are shown under the terrain, probably at zero altitude") — an overlay's pieces stand on the BASE's
        /// relief: a fence and a lone tree drawn on a 50 m slope have their base on the ground under them (the LOWEST along / under, TH-C), not at the overlay's flat
        /// groundZ; the overlay keeps no height of its own. 📐 Measured before the fix: base 0, top 1.6 on 50 m ground. 🔴 Red-proof: drop <c>groundOf</c> in the parser ⇒ base 0.
        /// </summary>
        /// <remarks>⭐ CE-5015 (user: "the wall should follow the slope") — and steps with it; a flat world's wall stays one panel per segment. 🔴 Red-proof: one piece per segment ⇒ 1 panel, the high end buried.</remarks>
        [Fact]
        public void CE5014_AnOverlaysFenceAndTree_StandOnTheBasesRelief_NotAtZero()
        {
            var flatWall = TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(FlatBase(), FeatureExpander.OfKind(TerrainFeature.Wall, "w", "", 0f, 0f, 1, Vector2.Zero, new[] { new Vector2(-20, 0), new Vector2(20, 0), new Vector2(20, 20) }, FlatBase(), new TerrainAssets(), Array.Empty<string?>())).ToJsonString(), "flat", new TerrainAssets(), FlatBase().Height);
            Assert.Equal(2, flatWall.Panels.Count);                                         // flat ground: a panel per segment, as before
            int n = 201; var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = 50f + 0.2f * (x - 100);   // a slope: 50 m at x = 0, rising east
            var hill = new TerrainWorld { Name = "hill", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, h) };
            var parts = FeatureExpander.OfKind(TerrainFeature.Fence, "f", "", 0f, 0f, 1, Vector2.Zero, new[] { new Vector2(-20, 5), new Vector2(20, 5) }, hill, new TerrainAssets(), Array.Empty<string?>())
                .Concat(FeatureExpander.OfKind(TerrainFeature.Tree, "t", "", 0f, 0f, 2, new Vector2(30f, 30f), Array.Empty<Vector2>(), hill, new TerrainAssets(), Array.Empty<string?>())).ToList();
            var overlay = TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(hill, parts).ToJsonString(), "hill", new TerrainAssets(), hill.Height);
            Assert.Null(overlay.Height);                                                   // the overlay keeps no relief of its own: the merge keeps the base's
            var merged = TerrainWorldMerge.Merge(hill, overlay);
            var fence = merged.Panels.Where(p => p.Label == "f/0").ToList();
            Assert.Equal(new Vector2(-20, 5), fence[0].A);                                 // where it was drawn, end to end
            Assert.Equal(new Vector2(20, 5), fence[^1].B);
            Assert.InRange(fence[0].BaseZ, 45f, 47f);                                      // on the ground at its low end (46 m) …
            // ⭐ CE-5015 — … and it FOLLOWS the slope: 2 m steps, each on the lowest ground under it, joined end to end
            Assert.Equal(20, fence.Count);
            for (int i = 0; i < fence.Count; i++)
            {
                Assert.Equal(hill.Height!.LowestAlong(new[] { fence[i].A, fence[i].B }), fence[i].BaseZ, 3);
                Assert.Equal(1.6f, fence[i].TopZ - fence[i].BaseZ, 3);
                if (i > 0) Assert.Equal(fence[i - 1].B, fence[i].A);
            }
            Assert.InRange(fence[^1].BaseZ, 53f, 54f);                                     // the high end stands 8 m higher, not buried
            var tree = merged.Prisms.Single(p => p.Kind == TerrainPrismKind.Tree);
            Assert.InRange(tree.BaseZ, 55.5f, 56.5f);                                      // 50 + 0.2 × 30, less the trunk's lowest corner
        }

        /// <summary>
        /// ⭐ CE-5012 (docs/DESIGN_Terrain_Editor_UX.md §5 TE-12; §8 R-11) — a BERM drawn along a line raises a 3 m strip 1.5 m (its own height overrides), blended out by a skirt,
        /// and is no obstacle area (a terrain-class line). 🔴 Red-proof: map "berm" to the ditch mode ⇒ the strip is LOWERED.
        /// </summary>
        [Fact]
        public void CE5012_ABerm_IsARaisedStrip_NotAnObstacle()
        {
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(
                Ditch("b", "berm", 0f, 1, Vector2.Zero, 0f, new Vector2(-20f, 0f), new Vector2(20f, 0f)),
                Ditch("h", "berm", 3f, 2, Vector2.Zero, 0f, new Vector2(-20f, 40f), new Vector2(20f, 40f))));
            Assert.Equal(1.5f, merged.GroundHeightAt(0f, 0f), 3);          // the crest
            Assert.Equal(1.5f, merged.GroundHeightAt(5f, 0.5f), 2);        // still the crest across its 3 m
            Assert.Equal(0f, merged.GroundHeightAt(0f, 12f), 3);           // past the skirt: untouched
            Assert.Equal(3f, merged.GroundHeightAt(0f, 40f), 3);           // its own height
            Assert.DoesNotContain(merged.GroundShapes, g => g.Obstacle);
        }

        /// <summary>
        /// ⭐ G-27 / G-36 / V-29 / V-30 — cover: a 1 m ditch 40 m long gives crouch points along BOTH banks, each facing its bank, on the ditch's floor; a foxhole gives four
        /// all-round points. 🔴 Red-proof: drop <c>AddGroundCover</c> from the build ⇒ none.
        /// </summary>
        [Fact]
        public void CE4593_ADitchGivesCoverAlongBothBanks_AFoxholeFourAllRound()
        {
            var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(
                Ditch("d", "ditch", 0f, 1, Vector2.Zero, 0f, new Vector2(-20f, 0f), new Vector2(20f, 0f)),
                Ditch("f", "foxhole", 0f, 2, new Vector2(0f, -40f), 90f),
                Ditch("a", "at-ditch", 0f, 3, Vector2.Zero, 0f, new Vector2(-20f, 30f), new Vector2(20f, 30f))));
            var cover = Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(merged).Points;
            // ⭐ CE-13036 (VT-9) — a V's cover IS its fighting positions (on the boards, 1.5 m down): no plain ground-cover ring over it
            Assert.DoesNotContain(cover, p => p.Kind == Fdp.Toolkit.Spatial.Eqs.CoverKind.Cover && MathF.Abs(p.PositionY) < 1.5f);
            Assert.DoesNotContain(cover, p => p.Kind == Fdp.Toolkit.Spatial.Eqs.CoverKind.Cover && MathF.Abs(p.PositionY + 40f) < 1.5f && MathF.Abs(p.PositionX) < 1.5f);
            Assert.Contains(cover, p => p.Kind == Fdp.Toolkit.Spatial.Eqs.CoverKind.Cover && MathF.Abs(p.PositionY - 30f) < 3f);   // the anti-tank ditch keeps its banks' cover
        }

        /// <summary>
        /// ⭐ G-19 — a road running straight across a 5 m hill: the shape's steepest road grade is the skirt's (5 m over ≈ 7.5 m, smoothstepped — over the 15 % warning); a road
        /// 60 m away reads 0; a gentle 0.5 m rise stays under the warning.
        /// </summary>
        [Fact]
        public void CE4592_TheGradeReadOut_WarnsForAHillAcrossARoad()
        {
            var b = new global::CarKinem.Road.RoadNetworkBuilder();
            b.AddNode(new Vector2(-50f, 0f), 0f); b.AddNode(new Vector2(50f, 0f), 0f); b.AddNode(new Vector2(-50f, 60f), 0f); b.AddNode(new Vector2(50f, 60f), 0f);
            b.AddSegment(new Vector2(-50f, 0f), new Vector2(100f, 0f), new Vector2(50f, 0f), new Vector2(100f, 0f), laneWidth: 3.5f, laneCount: 2, startNodeIdx: 0, endNodeIdx: 1);
            b.AddSegment(new Vector2(-50f, 60f), new Vector2(100f, 0f), new Vector2(50f, 60f), new Vector2(100f, 0f), laneWidth: 3.5f, laneCount: 2, startNodeIdx: 2, endNodeIdx: 3);
            var roads = b.Build(cellSize: 10f, gridWidth: 20, gridHeight: 20);
            try
            {
                var hill = Ground("g", "raise", 5f, 1, Square(0f, 0f, 10f));
                var merged = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(hill));
                var shape = merged.GroundShapes[0];
                Assert.True(GroundShapes.SteepestRoadGrade(merged, in roads, in shape) > GroundShapes.GradeWarning);
                var gentle = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(Ground("h", "raise", 0.5f, 1, Square(0f, 0f, 10f))));
                Assert.True(GroundShapes.SteepestRoadGrade(gentle, in roads, gentle.GroundShapes[0]) < GroundShapes.GradeWarning);
                var far = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(Ground("f", "raise", 5f, 1, Square(0f, -60f, 5f))));
                Assert.Equal(0f, GroundShapes.SteepestRoadGrade(far, in roads, far.GroundShapes[0]));
            }
            finally { roads.Dispose(); }
        }
    
        // ── ⭐ CE-4592 / CE-4593 (G-24, G-29) — a ground change re-levels the road it touches; a ditch stops at a road ─────────────────────────────

        /// <summary>Two straight 2-lane roads (3.5 m lanes ⇒ a 4.5 m half-width with the shoulder): one along y = 0, one along y = 60.</summary>
        private static TerrainRoads TwoRoads()
        {
            static global::CarKinem.Road.Vector2Json V(float x, float y) => new() { X = x, Y = y };
            var json = new global::CarKinem.Road.RoadNetworkJson
            {
                Nodes = new[] { new global::CarKinem.Road.RoadNodeJson { Id = 0, Position = V(-60f, 0f) }, new global::CarKinem.Road.RoadNodeJson { Id = 1, Position = V(60f, 0f) },
                                new global::CarKinem.Road.RoadNodeJson { Id = 2, Position = V(-60f, 60f) }, new global::CarKinem.Road.RoadNodeJson { Id = 3, Position = V(60f, 60f) } },
                Segments = new[]
                {
                    new global::CarKinem.Road.RoadSegmentJson { Id = 0, StartNodeId = 0, EndNodeId = 1, LaneWidth = 3.5f, LaneCount = 2, ControlPoints = new() { P0 = V(-60f, 0f), T0 = V(120f, 0f), P1 = V(60f, 0f), T1 = V(120f, 0f) } },
                    new global::CarKinem.Road.RoadSegmentJson { Id = 1, StartNodeId = 2, EndNodeId = 3, LaneWidth = 3.5f, LaneCount = 2, ControlPoints = new() { P0 = V(-60f, 60f), T0 = V(120f, 0f), P1 = V(60f, 60f), T1 = V(120f, 0f) } },
                },
            };
            return TerrainRoads.FromJson(json);
        }

        private static TerrainWorld WithRoads(params System.Text.Json.Nodes.JsonObject[] features)
            => TerrainWorldParser.Parse(OverlayExpansion.WorldDocument(FlatBase(), features, TwoRoads()).ToJsonString(), "overlay");

        /// <summary>
        /// ⭐ G-24 — a 5 m raise whose edge runs along a road's centre: the overlay carries that road's corridor (not the far one), and the merge re-levels it — LEVEL
        /// ACROSS its width, the uphill half not 5 m above the downhill one. 🔴 Red-proof: the same overlay without its corridors ⇒ the road is tilted ≥ 2 m across.
        /// </summary>
        [Fact]
        public void CE4592_AHillOverARoad_ReLevelsTheRoadAcrossItsWidth()
        {
            var hill = Ground("g", "raise", 5f, 1, Square(0f, 10f, 10f));      // y 0…20: its edge on the road's centre line
            var overlay = WithRoads(hill);
            Assert.Single(overlay.RoadCorridors);                               // only the road it reaches
            Assert.Equal(4.5f, overlay.RoadCorridors[0].HalfWidth, 3);
            var merged = TerrainWorldMerge.Merge(FlatBase(), overlay);
            Assert.Equal(merged.GroundHeightAt(0f, -3.5f), merged.GroundHeightAt(0f, 3.5f), 2);   // level across
            Assert.Equal(5f, merged.GroundHeightAt(0f, 15f), 3);                // the hill beyond the road's reach stays

            var bare = TerrainWorldMerge.Merge(FlatBase(), ShapeOverlay(hill));
            Assert.True(bare.GroundHeightAt(0f, 3.5f) - bare.GroundHeightAt(0f, -3.5f) > 2f);   // without: tilted
        }

        /// <summary>
        /// ⭐ G-29 — a ditch drawn across a road stops at it: the road stays level over the ditch's line and no vehicle-closing area crosses it; the ditch either side is
        /// whole. 🔴 Red-proof: drop <c>OffCorridors</c> from the merge ⇒ an obstacle slice sits on the road.
        /// </summary>
        [Fact]
        public void CE4593_ADitchAcrossARoad_StopsAtTheRoad()
        {
            var ditch = Ditch("d", "ditch", 0f, 1, Vector2.Zero, 0f, new Vector2(0f, -30f), new Vector2(0f, 30f));
            var merged = TerrainWorldMerge.Merge(FlatBase(), WithRoads(ditch));
            Assert.Equal(0f, merged.GroundHeightAt(0f, 0f), 2);                 // the road over the ditch's line
            Assert.Equal(-4f, merged.GroundHeightAt(0f, -20f), 3);              // the V south of it (CE-13036)
            Assert.Equal(-4f, merged.GroundHeightAt(0f, 20f), 3);               // and north
            foreach (var g in merged.GroundShapes.Where(g => g.Obstacle))
                Assert.True(g.Polygon.All(pt => MathF.Abs(pt.Y) > 4.5f), "no V slice on the road");
            Assert.NotEmpty(Fdp.Toolkit.Navigation.Recast.NavDoorways.Ditches(merged));
        }

        // ── ⭐⭐ CE-11074 / CE-11111 (gateway DD-036 P-1…P-5, P-9; docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-39) — a scenario's own terrain, stated once ─────────────

        private static TerrainWorld ScenarioMerged(TerrainWorld @base, params System.Text.Json.Nodes.JsonObject[] features)
        {
            string doc = OverlayExpansion.WorldDocument(@base, features).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, @base.Name, new TerrainAssets(), @base.Height);
            overlay.AttachOverlayJson(doc);   // as the compiled overlay's reader and the live overlay do
            return TerrainWorldMerge.Merge(@base, overlay);
        }

        private static System.Collections.Generic.IReadOnlyList<System.Text.Json.Nodes.JsonObject> Kind(TerrainWorld b, byte kind, string key, string template, float pad, Vector2 at, params Vector2[] points)
            => FeatureExpander.OfKind(kind, key, template, 0f, pad, 1, at, points, b, new TerrainAssets(), Array.Empty<string?>(), target: key == "rm" ? "B" : null);

        /// <summary>
        /// ⭐⭐ <c>CE-11074</c> (DD-036 P-1, P-3, P-4) — the scenario's parts are the expanded ones, each under its label, with the world file's numbers: a sandbag wall (0.6 m thick), a water polygon at HROT's
        /// ONE level (<see cref="TerrainWater.LevelOf(TerrainWorld, Vector2[])"/> = the lowest bank − 0.15 m, the level the drawn mesh uses), a bridge (its slab and two ramps, ground-relative, one structure), a tree, a
        /// removal naming the base's house; no base part, no ground shape. A world without an overlay has none. 🔴 Mutations: the water level taken from the polygon's first vertex ⇒ not the lowest bank; the
        /// overlay not kept by the merge ⇒ no parts.
        /// </summary>
        [Fact]
        public void CE11074_TheScenariosParts_AreTheExpandedOnes_WithTheWorldFilesNumbers_AndHROTsWaterLevel()
        {
            var b = SlopeBaseWith(House("B", 20f, 4f, pad: false));
            var features = Kind(b, TerrainFeature.Wall, "w", "sandbags", 1f, Vector2.Zero, new Vector2(60, 10), new Vector2(80, 10))
                .Concat(Kind(b, TerrainFeature.Water, "lake", "", 0f, Vector2.Zero, new Vector2(50, 60), new Vector2(50, 80), new Vector2(30, 80), new Vector2(30, 60)))
                .Concat(Kind(b, TerrainFeature.Bridge, "br", "", 4f, Vector2.Zero, new Vector2(50, 20), new Vector2(50, 40)))
                .Concat(Kind(b, TerrainFeature.Tree, "t", "", 0f, new Vector2(70, 70)))
                .Concat(Kind(b, TerrainFeature.Edit, "rm", "remove", 0f, new Vector2(24f, 43f))).ToArray();
            var merged = ScenarioMerged(b, features);
            var parts = ScenarioTerrain.PartsOf(merged).ToDictionary(p => p.Label);

            var wall = parts["w/0"];
            Assert.Equal((ScenarioPartKind.Wall, "sandbags", 0.6f, 1f), (wall.Kind, wall.Material, wall.Thickness, wall.Height));
            Assert.Equal(new[] { new Vector2(60, 10), new Vector2(80, 10) }, wall.Points.Select(q => new Vector2(q.X, q.Y)).ToArray());

            var lake = parts["lake/0"];
            Assert.Equal(ScenarioPartKind.Water, lake.Kind);
            float lowestBank = new[] { 30f, 50f }.Min(x => new[] { 60f, 80f }.Min(y => merged.GroundHeightAt(x, y)));
            Assert.Equal(lowestBank - 0.15f, lake.WaterLevel, 3);                                           // the lowest bank − 0.15
            Assert.Equal(TerrainWater.LevelOf(merged, lake.Points.Select(q => new Vector2(q.X, q.Y)).ToArray()), lake.WaterLevel, 4);   // … which is THE rule
            var surface = merged.Surfaces.Single(sf => sf.Type == TerrainSurfaceType.Water);
            Assert.Equal(TerrainWater.LevelOf(merged, surface), lake.WaterLevel, 4);                        // the drawn mesh's own call

            Assert.Equal(new[] { "br/0", "br/1", "br/2" }, parts.Keys.Where(k => k.StartsWith("br/", StringComparison.Ordinal)).OrderBy(k => k, StringComparer.Ordinal).ToArray());
            Assert.Equal(ScenarioPartKind.Slab, parts["br/0"].Kind); Assert.Equal(ScenarioPartKind.Ramp, parts["br/1"].Kind);
            Assert.All(new[] { "br/0", "br/1", "br/2" }, k => { Assert.True(parts[k].GroundRelative); Assert.Equal("br", parts[k].Structure); Assert.Equal(4, parts[k].Points.Length); });
            Assert.Equal(ScenarioPartKind.Tree, parts["t/0"].Kind);
            Assert.Equal(("B", ScenarioPartKind.RemovedBuilding), (parts["rm/0"].Target, parts["rm/0"].Kind));
            Assert.DoesNotContain(parts.Keys, k => k == "B");                                               // no base part is ever sent
            Assert.DoesNotContain(parts.Values, p => p.Label.StartsWith("rm/1", StringComparison.Ordinal)); // the levelled ground is a patch, not a part
            Assert.Empty(ScenarioTerrain.PartsOf(b));                                                       // no overlay: none
            Assert.Equal(parts.Count, ScenarioTerrain.PartsOf(merged).Select(p => p.Label).Distinct().Count());   // each label once
        }

        /// <summary>
        /// ⭐ <c>CE-11074</c> (DD-036 P-5) + <c>CE-11111</c> (P-9) — the scenario's reshaped ground is sent as the MERGED grid's heights over each shape's rectangle plus its skirt, in tiles of at most 64 × 64 samples
        /// on the terrain's own grid; every sample equals the merged grid; the soil beside it is <see cref="GroundPatches.SoilOf"/> (255 in the lowered area and the ditch, 0 in a raised one, 0 far away).
        /// 🔴 Mutations: the tile width not bounded ⇒ a 100 m area is one tile; the soil of a raised area 255.
        /// </summary>
        [Fact]
        public void CE11074_HeightPatches_AreTheMergedGrid_InBoundedTiles_WithTheSoilOfTheDigging()
        {
            var b = FlatBase();
            var features = Kind(b, TerrainFeature.Ground, "low", "lower", 1.5f, Vector2.Zero, new Vector2(-60, -60), new Vector2(40, -60), new Vector2(40, 40), new Vector2(-60, 40))
                .Concat(Kind(b, TerrainFeature.Ground, "up", "raise", 2f, Vector2.Zero, new Vector2(60, 60), new Vector2(80, 60), new Vector2(80, 80), new Vector2(60, 80)))
                .Concat(Kind(b, TerrainFeature.Ground, "dit", "ditch", 0f, Vector2.Zero, new Vector2(-90, 70), new Vector2(-40, 70))).ToArray();
            var merged = ScenarioMerged(b, features);
            var patches = ScenarioTerrain.HeightPatches(merged);
            Assert.All(patches, p => { Assert.InRange(p.Columns, 1, ScenarioTerrain.MaxTile); Assert.InRange(p.Rows, 1, ScenarioTerrain.MaxTile); Assert.Equal(p.Columns * p.Rows, p.Heights.Length); Assert.Equal(p.Heights.Length, p.Soil.Length); Assert.Equal(1f, p.Cell); });
            Assert.True(patches.Count(p => p.PatchId.StartsWith("low/0#", StringComparison.Ordinal)) >= 4);   // 100 m + skirts > 64 samples each way
            foreach (var p in patches)                                                                          // every sample is the merged grid's own
                for (int r = 0; r < p.Rows; r++)
                    for (int c = 0; c < p.Columns; c++)
                    {
                        float x = p.OriginX + c * p.Cell, y = p.OriginY + r * p.Cell;
                        Assert.Equal(merged.Height!.Sample(x, y), p.Heights[r * p.Columns + c], 4);
                        Assert.Equal(GroundPatches.SoilOf(merged, x, y), p.Soil[r * p.Columns + c]);
                    }
            Assert.Equal((byte)255, GroundPatches.SoilOf(merged, -10f, -10f));       // inside the lowered area
            Assert.Equal((byte)255, GroundPatches.SoilOf(merged, -65f, 70f));        // on the ditch
            Assert.Equal((byte)0, GroundPatches.SoilOf(merged, 70f, 70f));           // inside the RAISED area: not dug
            Assert.Equal((byte)0, GroundPatches.SoilOf(merged, 90f, -90f));          // untouched ground
            Assert.InRange(merged.Height!.Sample(-10f, -10f), -1.51f, -1.49f);       // (and it is the lowered height that is sent)
            Assert.Empty(ScenarioTerrain.HeightPatches(b));                          // no overlay: no patches
        }

        /// <summary>
        /// ⭐ <c>CE-11111</c> (G-39) — a ditch or a foxhole, drawn from its feature, is soil along its strip and across its banks, and the 3-D mesh tags the ground cells it covers (<c>soil-N</c>); a world with no digging
        /// has no soil mask and tags none. 🔴 Mutation: the mesh not asking <c>GroundMaterialAt</c> ⇒ no soil tags.
        /// </summary>
        [Fact]
        public void CE11111_ADitchAndAFoxhole_AreSoil_AndTheGroundMeshTagsThem()
        {
            var b = FlatBase();
            var merged = ScenarioMerged(b, Kind(b, TerrainFeature.Ground, "d", "ditch", 0f, Vector2.Zero, new Vector2(-30, 0), new Vector2(30, 0))
                .Concat(Kind(b, TerrainFeature.Ground, "f", "foxhole", 0f, new Vector2(0, 40))).ToArray());
            Assert.Equal((byte)255, GroundPatches.SoilOf(merged, 0f, 0f));            // the ditch's floor line
            Assert.Equal((byte)255, GroundPatches.SoilOf(merged, 0f, 40f));           // the foxhole's
            Assert.Equal((byte)0, GroundPatches.SoilOf(merged, 0f, 20f));             // between them
            Assert.InRange((int)GroundPatches.SoilOf(merged, 0f, 0.5f), 1, 254);      // on the V's side: partly
            TerrainWorldMesh.BuildDrawn(merged, out _, out _, out var tags);
            Assert.Contains(tags, g => g.Kind == TerrainTriangleKind.Ground && g.Material != null && g.Material.StartsWith(TerrainWorldMesh.SoilMaterialPrefix, StringComparison.Ordinal));   // ⭐ CE-13036: a V is 1 m wide, its cells sit on its sides
            TerrainWorldMesh.BuildDrawn(b, out _, out _, out var plain);
            Assert.DoesNotContain(plain, g => g.Material != null && g.Material.StartsWith(TerrainWorldMesh.SoilMaterialPrefix, StringComparison.Ordinal));
        }




        /// <summary>
        /// ⭐⭐ <c>CE-13021</c> (NR-2; §4c-3) — a 100 m NETTING line compiles into ten 10 m bays of three prisms each (a canopy and two curtains) of the <c>anti-drone-net</c> material, with an EXPLICIT <c>baseZ</c>: the
        /// canopy's 0.1 m slab is <c>NetHeight</c> (4.5 m) over the lowest ground of its bay, the curtains run from that ground up to it, labels per bay (<c>nt/&lt;bay&gt;/canopy</c> …) so a tear can find them.
        /// 🔴 Red-proofs: no explicit <c>baseZ</c> ⇒ the canopy is at 4.5 on a 2 m ground · bays of 20 m ⇒ 5 bays.
        /// </summary>
        [Fact]
        public void CE13021_ANettingLine_CompilesTenBays_CanopyAndCurtains_WithAnExplicitBaseZ()
        {
            var parts = NetTestWorld.Parts();
            Assert.Equal(30, parts.Count);
            Assert.All(parts, p => Assert.Equal("anti-drone-net", (string)p["properties"]!["material"]!));
            Assert.All(parts, p => Assert.NotNull(p["properties"]!["baseZ"]));
            Assert.Equal(10, parts.Select(p => ((string)p["properties"]!["label"]!).Split('/')[1]).Distinct().Count());
            var merged = NetTestWorld.Merged();
            var canopies = merged.Prisms.Where(p => p.Label.EndsWith("/canopy", StringComparison.Ordinal)).ToList();
            Assert.Equal(10, canopies.Count);
            Assert.All(canopies, c => { Assert.Equal(NetTestWorld.GroundZ + FeatureExpander.NetHeight, c.BaseZ, 2); Assert.Equal(FeatureExpander.NetThickness, c.TopZ - c.BaseZ, 3); });
            var curtains = merged.Prisms.Where(p => p.Label.Contains("/curtain-", StringComparison.Ordinal)).ToList();
            Assert.Equal(20, curtains.Count);
            Assert.All(curtains, c => { Assert.Equal(NetTestWorld.GroundZ, c.BaseZ, 2); Assert.Equal(NetTestWorld.GroundZ + FeatureExpander.NetHeight + FeatureExpander.NetThickness, c.TopZ, 2); });
            // 7 m wide by default; a "netting:9" template is 9 m
            Assert.Equal(FeatureExpander.NetWidth, FeatureExpander.NettingWidthOf("netting"), 3);
            Assert.Equal(9f, FeatureExpander.NettingWidthOf("netting:9"), 3);
            var wide = NetTestWorld.Parts("netting:9");
            Assert.Equal(30, wide.Count);
        }

        /// <summary>
        /// ⭐ <c>CE-11126</c> — what an image generator receives (<see cref="ScenarioTerrain.PartsOf"/> → DPS <c>TerrainPart</c>) for a net, a dugout's thin roof and a trench's boards: a prism keeps its
        /// explicit <c>baseZ</c> (a net canopy 4.5 m over the ground, a curtain and the roof from the ground), a board slab carries the material <c>boards</c>.
        /// 🔴 Red-proofs: <c>PartsOf</c> sends a prism's BaseZ as 0 (the canopy lands on the ground) · the board slab without its material.
        /// </summary>
        [Fact]
        public void CE11126_TheParts_AnImageGeneratorDraws_KeepTheirBaseZ_AndTheBoardsSayBoards()
        {
            var net = ScenarioTerrain.PartsOf(ScenarioMerged(DugoutTestWorld.Flat(NetTestWorld.GroundZ), NetTestWorld.Parts().ToArray())).Where(p => p.Label.StartsWith("nt/", StringComparison.Ordinal)).ToList();
            Assert.Equal(30, net.Count);
            Assert.All(net, p => { Assert.Equal(ScenarioPartKind.Building, p.Kind); Assert.Equal("anti-drone-net", p.Material); });
            Assert.All(net.Where(p => p.Label.EndsWith("/canopy", StringComparison.Ordinal)), p => Assert.Equal(NetTestWorld.GroundZ + FeatureExpander.NetHeight, p.BaseZ, 2));
            Assert.All(net.Where(p => p.Label.Contains("/curtain-", StringComparison.Ordinal)), p => Assert.Equal(NetTestWorld.GroundZ, p.BaseZ, 2));

            const float ground = 3f;
            var dugout = ScenarioTerrain.PartsOf(ScenarioMerged(DugoutTestWorld.Flat(ground), DugoutTestWorld.Parts(0f, 0f, ground).ToArray()));
            var roof = Assert.Single(dugout, p => p.Material == "branches");
            Assert.Equal(ground, roof.BaseZ, 2);
            var boards = dugout.Where(p => p.Label.Contains("/boards/", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(boards);
            Assert.All(boards, b => { Assert.Equal(ScenarioPartKind.Slab, b.Kind); Assert.Equal(DitchPresets.BoardMaterial, b.Material); Assert.All(b.Points, q => Assert.Equal(ground - DitchPresets.DugoutBoardDepth, q.Z, 2)); });   // ⭐ CE-6575 — a dugout's floor is its own depth
        }

        /// <summary>
        /// ⭐ <c>CE-13021</c> (NR-1) — the net is DRAWN (a catcher is never a volume effect: a cloud with sight and no blocking movement is not), and every OTHER material of the shared library is as it was:
        /// no <c>catchesFlyers</c>, and the volume-effect test unchanged. 🔴 Red-proof: <c>IsVolumeEffect</c> without the catcher clause ⇒ the net is a cloud and is not drawn.
        /// </summary>
        [Fact]
        public void CE13021_TheNetIsDrawn_AndEveryOtherMaterialIsAsItWas()
        {
            var lib = TerrainMaterialLibrary.Shared;
            Assert.True(lib.TryGet("anti-drone-net", out var net));
            Assert.True(net.CatchesFlyers);
            Assert.Equal(0.6f, net.SightTransmittance);
            Assert.False(net.BlocksMovement);
            var merged = NetTestWorld.Merged();
            Assert.All(merged.Prisms.Where(p => p.Label.StartsWith("nt/", StringComparison.Ordinal)), p => { Assert.False(TerrainWorldMesh.IsVolumeEffect(p)); Assert.True(TerrainWorldMesh.IsDrawn(p)); });
            foreach (var name in new[] { "concrete", "brick", "timber", "sandbags", "door-wood", "earth-berm", "glass", "hedge", "fence-chainlink", "log-earth", "tree-trunk", "rubble" })
                if (lib.TryGet(name, out var m)) Assert.False(m.CatchesFlyers, name);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (V-1; DESIGN_Earthworks_V_Trench VT-1 / VT-2; the generator <c>V_TRENCH_Geometry.py</c>) — a TRENCH is a V on the 1 m grid: 4.0 m deep at its line where it passes a post, 0 one cell each side; its BOARD floor
        /// (a 1 m <c>slab</c> walkable, 1.5 m down) is above the ground at EVERY angle and offset: within ±0.3 m of the centre the ground stays at least 0.2 m below the boards (the generator's own worst case, bilinear, is 0.33 m — a
        /// terrain's triangles differ a little). 🔴 Red-proofs: depth 3.0 ⇒ the boards are buried in places · the V rule made a Euclidean-to-polygon ditch ⇒ no 4 m.
        /// </summary>
        [Fact]
        public void CE13036_ATrenchIsAV_AndItsBoardsClearTheGroundAtEveryAngleAndOffset_AsTheGeneratorSays()
        {
            float worst = float.MinValue;
            foreach (int deg in new[] { 0, 15, 30, 45 })
                foreach (float off in new[] { 0f, 0.25f, 0.5f, 0.75f })
                {
                    float a = deg * MathF.PI / 180f;
                    var start = new Vector2(20f, 20f + off); var end = start + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 10f;
                    var merged = DugoutTestWorld.Trench(0f, start, end);
                    if (deg == 0 && off == 0f) Assert.Equal(-4f, merged.GroundHeightAt(25f, 20f), 3);                  // the V's depth, at a post on its line
                    for (int k = 0; k <= 200; k++)
                    {
                        float t = k * 0.05f;
                        var c = start + new Vector2(MathF.Cos(a), MathF.Sin(a)) * t;
                        foreach (float lat in new[] { -0.3f, 0f, 0.3f })
                        {
                            var p = c + new Vector2(-MathF.Sin(a), MathF.Cos(a)) * lat;
                            if (t < 0.5f || t > 9.5f) continue;                                                       // the line's two ends are caps, not the rule
                            worst = MathF.Max(worst, merged.GroundHeightAt(p.X, p.Y) - (-DitchPresets.BoardDepth));
                        }
                    }
                    var mid = start + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 5f; var off2 = new Vector2(-MathF.Sin(a), MathF.Cos(a)) * 2.5f;
                    Assert.Equal(0f, merged.GroundHeightAt(mid.X + off2.X, mid.Y + off2.Y), 2);          // 2.5 m beside the line: the natural ground (the cut is one cell wide)
                }
            Assert.True(worst <= -0.2f, $"the ground within ±0.3 m of the line is at most {worst:F2} m from the boards' level (must stay ≥ 0.2 m below)");
        }

        /// <summary>
        /// ⭐ <c>CE-13036</c> (VT-2, VT-8) — the BOARD FLOOR is a walkable terrain part, absolute 1.5 m under the NATURAL ground (written by the compile from the base ground, 2.0 m here): a man at the natural level over the trench (a spawn before the carve)
        /// falls onto the boards, not the V's 4 m floor; he stands there. 🔴 Red-proof: the board deck not emitted ⇒ he stands on the V's floor, 4 m down.
        /// </summary>
        [Fact]
        public void CE13036_TheBoardFloor_IsAWalkableDeck_1p5MUnderTheNaturalGround()
        {
            var merged = DugoutTestWorld.MergeParts(2f, DugoutTestWorld.TrenchParts(2f, new Vector2(20f, 20f), new Vector2(40f, 20f)));
            Assert.Contains(merged.Walkables, w => w.Kind == TerrainWalkableKind.Slab);
            Assert.Equal(2f - DitchPresets.BoardDepth, merged.SurfaceZ(30f, 20f, 2f), 2);               // from the natural level: onto the boards
            Assert.Equal(2f - DitchPresets.BoardDepth, merged.SurfaceZ(30f, 20f, 0.5f), 2);             // from the boards: they
            Assert.Equal(2f - DitchPresets.VDepth, merged.GroundHeightAt(30f, 20f), 3);                  // the ground under them is the V's
            Assert.Equal(2f, merged.SurfaceZ(30f, 25f, 2f), 3);                                          // beside the trench: the natural ground
        }

        // ── ⭐⭐ CE-13045 (DESIGN_Trench_Fighting §14 VS-1, §14.4; TF-11) — the BUNKER: a sunk one-room building under a heavy roof, one path to everyone ──────────

        private static TerrainAssets BunkerAssets()
            => TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "solid-yard"));

        private static (TerrainWorld Merged, System.Collections.Generic.IReadOnlyList<System.Text.Json.Nodes.JsonObject> Parts) Bunker(float ground, float headingDeg, Vector2 at)
        {
            var assets = BunkerAssets();
            var flat = DugoutTestWorld.Flat(ground);
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "bk", DitchPresets.Bunker, headingDeg, 0f, 1, at, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return (TerrainWorldMerge.Merge(flat, overlay), parts);
        }

        /// <summary>
        /// ⭐⭐ A bunker on 2 m ground, its door to the NORTH (compass heading 0): ONE building of template <c>bunker</c> whose floor is the trench's board level (ground − 1.5 m), the pit dug under it, its one
        /// door on the north side, and a 0.7 m <c>log-earth</c> roof on its 2.2 m walls (CE-3700) labelled <c>dugout-roof/…</c>. 🔴 Red-proofs: the base not sunk ⇒ the floor at the ground · the door wall
        /// not turned to the heading ⇒ the door south.
        /// </summary>
        [Fact]
        public void CE13045_ABunker_IsASunkOneRoomBuilding_ItsDoorToTheHeading_UnderAHeavyRoof()
        {
            const float ground = 2f;
            var at = new Vector2(10f, 10f);
            var (w, parts) = Bunker(ground, 0f, at);
            Assert.Equal(4, parts.Count);   // the building, the roof, the approach's boards and its dug ground
            var b = Assert.Single(w.Buildings, x => x.Template == DitchPresets.BunkerTemplate);
            Assert.Equal(ground - DitchPresets.BoardDepth, b.BaseZ, 2);
            Assert.Equal(ground - DitchPresets.BoardDepth, w.GroundHeightAt(at.X, at.Y), 1);   // the pit
            Assert.Equal(ground, w.GroundHeightAt(at.X + 6f, at.Y), 1);                         // outside it, the ground as it was
            var approach = Assert.Single(w.Walkables, x => x.Min.Y > at.Y + 1f && x.Max.Y > at.Y + 3f);   // the APPROACH: a board slab at the floor from the doorway out (north)
            Assert.Equal(ground - DitchPresets.BoardDepth, approach.MinZ, 2);
            Assert.Equal(at.Y + 1.5f + DitchPresets.BunkerApproachLength, approach.Max.Y, 1);
            for (float y = at.Y + 1.5f; y <= at.Y + 1.5f + DitchPresets.BunkerApproachLength; y += 0.1f)   // no earth stands above the approach's boards anywhere along it
                Assert.True(w.GroundHeightAt(at.X, y) <= ground - DitchPresets.BoardDepth + 0.1f, $"earth above the approach at y {y:F1}: {w.GroundHeightAt(at.X, y):F2}");
            var east = Bunker(ground, 90f, at).Merged.Doors[0].Center;
            Assert.True(east.X > at.X + 1f && MathF.Abs(east.Y - at.Y) < 0.5f, $"heading 90 ⇒ the door east: {east}");
            var door = Assert.Single(w.Doors);
            Assert.True(door.Center.Y > at.Y + 1f && MathF.Abs(door.Center.X - at.X) < 0.5f, $"the door faces the heading (north): {door.Center}");
            var roof = Assert.Single(w.Prisms, p => p.Label == DitchPresets.DugoutRoofLabel + "/bk");
            Assert.Equal("log-earth", roof.Material?.Name);
            Assert.Equal(ground - DitchPresets.BoardDepth + 2.2f, roof.BaseZ, 2);   // ⭐ CE-3700 — the bunker's storey is 2.2 m (was 2.0)
            Assert.Equal(DitchPresets.BunkerRoofThickness, roof.TopZ - roof.BaseZ, 2);
            Assert.True(TerrainWorldQuery.IsClosedBarrier("prism", null, roof.Label), "the burst is on the roof, the man under it");
        }

        /// <summary>
        /// ⭐ The SAME bunker everywhere: the gateway's parts (the building by its template and the roof prism with its baseZ — Unreal draws both), and the room survey <c>ClearRoom</c> reads
        /// (ONE indoor room, a door to OUTSIDE). And a burst over the roof does not see the man inside. 🔴 Red-proof: no roof prism ⇒ the line from above reaches him.
        /// </summary>
        [Fact]
        public void CE13045_TheBunkersParts_ReachTheGateway_ItIsOneRoomWithADoor_AndItsRoofCoversTheManInside()
        {
            const float ground = 2f;
            var at = new Vector2(10f, 10f);
            var (w, _) = Bunker(ground, 0f, at);
            var parts = ScenarioTerrain.PartsOf(w);
            var building = Assert.Single(parts, p => p.Kind == ScenarioPartKind.Building && p.Template == DitchPresets.BunkerTemplate);
            Assert.Equal(ground - DitchPresets.BoardDepth, building.BaseZ, 2);
            var roof = Assert.Single(parts, p => p.Label == DitchPresets.DugoutRoofLabel + "/bk");
            Assert.Equal("log-earth", roof.Material);
            Assert.Equal(ground - DitchPresets.BoardDepth + 2.2f, roof.BaseZ, 2);   // ⭐ CE-3700 — the bunker's storey is 2.2 m (was 2.0)

            int bi = w.Buildings.ToList().FindIndex(x => x.Template == DitchPresets.BunkerTemplate);
            var layout = BuildingLayout.Derive(w, bi);
            Assert.Single(layout.Rooms, r => r.Indoors);
            Assert.Contains(layout.Portals, p => p.Kind == BuildingPortalKind.Door && (p.RoomA == -1 || p.RoomB == -1));

            var man = new Vector3(at.X, at.Y, ground - DitchPresets.BoardDepth + 1.0f);
            Assert.True(w.SegmentBlocked(new Vector3(at.X + 0.3f, at.Y + 0.2f, ground + 3f), man), "a burst over the roof does not see him");
        }

        // ── ⭐⭐ CE-3590 → CE-3602 (underground B2; DESIGN_Buried_Buildings_And_Moving_Rooms §6 AS BUILT) — the SIDE DUGOUT: stepped buried boxes and a room beside a trench ─────────────

        private static TerrainWorld TrenchWithSideDugout(float ground, float headingDeg)
        {
            var flat = DugoutTestWorld.Flat(ground);
            var assets = new TerrainAssets();
            var trench = FeatureExpander.OfKind(TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, new Vector2(-30, 0), new[] { new Vector2(-30, 0), new Vector2(30, 0) }, flat, assets, Array.Empty<string?>());
            var dug = FeatureExpander.OfKind(TerrainFeature.Ground, "sd", DitchPresets.SideDugout, headingDeg, 0f, 1, Vector2.Zero, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            Assert.Equal(7, dug.Count);   // six stepped boxes and the room: ⛔ no levelled ground, no boards, no thin roof (CE-3590 v1)
            string doc = OverlayExpansion.WorldDocument(flat, trench.Concat(dug).ToList()).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
        }

        /// <summary>
        /// ⭐⭐ CE-3602 (retargets CE-3590's chamber rail) — a side dugout NORTH of a trench on 2 m ground, to the corrected heights: two 0.35 m steps in the open notch of the V's wall (−1.85, −2.2), the DOORWAY at −2.2 under the lintel at −0.1, three
        /// 0.3 m steps inside, the ROOM 4 × 3 with its floor at −3.1 and ceiling at −1.0 (1 m of earth over), `log-earth` walls and a door in its trench-side wall; ⭐ CE-3704 — every box's ceiling ≥ <see cref="TerrainBuildingExpander.PassableHeadroom"/> over the HIGHER of its floor and
        /// the step before it; the ground over and around it untouched (sampled), nothing standing above the ground.
        /// 🔴 Red-proofs: the room one step shallower ⇒ the floor assertion · the headroom measured from each box's own floor (the WIP build) ⇒ the CE-3704 assertion · the v1 carve back ⇒ the ground sample.
        /// </summary>
        [Fact]
        public void CE3602_ASideDugout_IsAStepsDownPassageAndARoom_AtTheCorrectedHeights_TheGroundOverItUntouched()
        {
            const float ground = 2f;
            var w = TrenchWithSideDugout(ground, 0f);
            Assert.Equal(7, w.Buried.Count);
            var chain = w.Buried.OrderBy(v => v.Min.Y).ToArray();   // from the trench outward (the dugout goes north)
            Assert.Equal(new[] { -1.85f, -2.2f, -2.2f, -2.5f, -2.8f, -3.1f, -3.1f }, chain.Select(v => MathF.Round(v.FloorZ - ground, 2)).ToArray());   // the boards (−1.5) → 0.35 → 0.35 → 0 → 0.3 → 0.3 → 0.3 → 0: every step under the navmesh's climb
            float prev = ground - DitchPresets.BoardDepth;
            foreach (var v in chain)
            {
                Assert.True(v.CeilingZ - MathF.Max(prev, v.FloorZ) >= TerrainBuildingExpander.PassableHeadroom - 1e-3f, $"{v.Label}: CE-3704 — 2.1 m over the higher of its floor ({v.FloorZ - ground:0.00}) and the step before it ({prev - ground:0.00}); ceiling {v.CeilingZ - ground:0.00}");
                prev = v.FloorZ;
            }
            var mouth = chain[2];
            Assert.Equal(ground - 0.1f, mouth.CeilingZ, 2);                                  // the lintel at −0.1: 2.1 m over the doorway's floor
            Assert.True(chain[0].CeilingZ > ground && chain[1].CeilingZ > ground, "the two steps are in the open notch");
            var room = chain[^1];
            Assert.EndsWith("/room", room.Label);
            Assert.Equal(ground - 3.1f, room.FloorZ, 2);
            Assert.Equal(ground - 1.0f, room.CeilingZ, 2);                                   // 1 m of earth over it (D-11)
            for (float y = 1.1f; y <= 6.1f; y += 0.4f)
                foreach (float x in new[] { -1.8f, 0f, 1.8f })
                    Assert.Equal(ground, w.GroundHeightAt(x, y), 2);                         // the ground OVER the passage and the room: as it was
            Assert.Equal(ground, w.GroundHeightAt(0f, -8f), 1);                              // south of the trench, as it was
            Assert.True(w.InVolume(new Vector3(0f, 4.2f, room.FloorZ + 1f)));
            Assert.True(w.InEarth(new Vector3(0f, 4.2f, room.CeilingZ + 0.5f), null), "earth over the room");
            Assert.False(w.InVolume(new Vector3(0f, 1.25f, mouth.CeilingZ + 0.02f)), "the lintel over the doorway: no volume above −0.1 …");
            Assert.Equal(ground, w.GroundHeightAt(0f, 1.25f), 2);                            // … and the ground over it whole (the top of the trench wall)
            Assert.Equal(room.FloorZ, w.SurfaceZ(0f, 4.2f, room.FloorZ + 1f), 2);          // a man stands on its floor
            Assert.True(w.Prisms.All(p => p.TopZ <= ground + 0.01f), "nothing stands above the ground");
            Assert.All(w.Panels.Where(p => p.Building >= 0 && w.Buildings[p.Building].Label!.StartsWith("sd")), p => Assert.Equal("log-earth", p.Material.Name));
            int bi = w.Buildings.ToList().FindIndex(x => x.Label!.EndsWith("/room"));
            var layout = BuildingLayout.Derive(w, bi);
            Assert.Single(layout.Rooms, r => r.Indoors);                                     // the room survey sees a room …
            Assert.Contains(layout.Portals, p => p.Kind == BuildingPortalKind.Door && (p.RoomA == -1 || p.RoomB == -1));   // … with a doorway
        }

        /// <summary>
        /// ⭐⭐ CE-13106 — the walker's slot rescue (VT-14, <see cref="CarKinem.Systems.CarKinematicsSystem.TrySlotRescue"/>) does NOT take a man off the side dugout's
        /// notch steps: they are built floors 0.35 / 0.70 m under the boards inside the V, not the V's ground; a step from the boards into the SLOT (the V's ground beside
        /// them) is still rescued. 🔴 Red-proofs: drop the on-the-ground guard ⇒ the notch step is "rescued"; drop the room-air probe ⇒ the step's EDGE is (📐 the as-measured landing, front-side-dugout row (1) red).
        /// </summary>
        [Fact]
        public void CE13106_TheSlotRescue_LeavesAManOnTheSideDugoutsSteps_ButStillCatchesADropIntoTheSlot()
        {
            const float ground = 2f;
            var w = TrenchWithSideDugout(ground, 0f);
            var q = Fdp.Toolkit.Terrain.TerrainWorldQuery.For(w);
            float boards = ground - DitchPresets.BoardDepth;
            var steps = w.Buried.OrderBy(v => v.Min.Y).Take(2).ToArray();
            foreach (var step in steps)
            {
                float midX = (step.Min.X + step.Max.X) * 0.5f;
                // the centre AND the trench-side EDGE (📐 front-side-dugout: he steps onto the first step at its edge, y 100.52, where the V's floor is only ~0.1 under it)
                foreach (var c in new[] { new Vector2(midX, (step.Min.Y + step.Max.Y) * 0.5f), new Vector2(midX - 0.3f, step.Min.Y + 0.03f), new Vector2(midX + 0.3f, step.Min.Y + 0.03f) })
                {
                    Assert.True(Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint(w, c, out _), $"{step.Label} at {c}: the step lies inside the V (the rescue's reach)");
                    Assert.False(global::CarKinem.Systems.CarKinematicsSystem.TrySlotRescue(w, q, c, boards, step.FloorZ, out _), $"{step.Label} at {c}: a man going down the dugout's step is not lifted back");
                }
            }
            var slot = new Vector2(15f, DitchPresets.BoardWidth * 0.5f + 0.02f);
            float slotZ = w.GroundHeightAt(slot.X, slot.Y);
            Assert.True(slotZ < boards - 0.25f, "the fixture's slot lies under the boards' level");
            Assert.True(global::CarKinem.Systems.CarKinematicsSystem.TrySlotRescue(w, q, slot, boards, slotZ, out var onBoards), "a drop into the slot is still rescued");
            Assert.Equal(boards, onBoards.Z, 2);
        }

        /// <summary>⭐ CE-3705 — a side dugout ANYWHERE has all seven volumes and its route: off the origin and turned (📐 city-battle's dugout at y 100.5 lost both notch steps — the earth-cover sampling's fixed 0.5 m lattice put no sample in a
        /// 0.25 m tread there, so it got no volume, silently, while the rails at the origin passed). 🔴 Red-proof: the old lattice (min + 0.25, every 0.5) ⇒ fewer volumes at an offset.</summary>
        [Theory]
        [InlineData(30f, 80.5f, 0f)] [InlineData(-41.3f, 57.25f, 90f)] [InlineData(12f, -63.7f, 270f)] [InlineData(0.37f, 0.5f, 180f)]
        [InlineData(12f, -63.7f, 10f)] [InlineData(12f, -63.7f, 33f)] [InlineData(12f, -63.7f, 45f)]   // ⭐ CE-3706 — a trench DIAGONAL to the height grid (📐 backend: no route at 10° / 33° / 45°)
        public void CE3705_ASideDugoutAnywhere_HasAllItsVolumes_AndItsRoute(float x, float y, float headingDeg)
        {
            const float ground = 2f;
            var flat = DugoutTestWorld.Flat(ground);
            var assets = new TerrainAssets();
            var at = new Vector2(x, y);
            float h = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(h), MathF.Cos(h)); var along = new Vector2(dir.Y, -dir.X);
            var trench = FeatureExpander.OfKind(TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, at - along * 20f, new[] { at - along * 20f, at + along * 20f }, flat, assets, Array.Empty<string?>());
            var dug = FeatureExpander.OfKind(TerrainFeature.Ground, "sd", DitchPresets.SideDugout, headingDeg, 0f, 1, at, new[] { at }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, trench.Concat(dug).ToList()).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, overlay);
            Assert.Equal(7, w.Buried.Count);
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w)!;
            uint inf = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry;
            var room = at + dir * 4.6f;
            float cost = nav.PathCost(new Vector3(at.X - along.X * 6f, at.Y - along.Y * 6f, ground - 1.5f), new Vector3(room.X, room.Y, ground - 3.1f), inf);
            Assert.True(cost < 25f, $"a route from the boards into the room at ({x}, {y}) heading {headingDeg}: cost {cost}");
        }

        /// <summary>⭐ CE-3602 (retargets CE-3590's route rail) — a man goes in: the Infantry navmesh routes from the trench's boards down the steps through the doorway into the room — on a LADDER of ground heights (CE-3700: a passage open at one
        /// voxel alignment can be shut at the next). 🔴 Red-proof: a 0.5 m step ⇒ no route.</summary>
        [Theory]
        [InlineData(2.0f)] [InlineData(2.05f)] [InlineData(2.1f)] [InlineData(2.15f)] [InlineData(2.3f)] [InlineData(1.45f)]
        public void CE3602_TheNavmeshRoutesFromTheTrenchsBoardsIntoTheSideDugoutsRoom(float ground)
        {
            var w = TrenchWithSideDugout(ground, 0f);
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w)!;
            uint inf = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry;
            float cost = nav.PathCost(new Vector3(-6f, 0f, ground - 1.5f), new Vector3(0f, 4.4f, ground - 3.1f), inf);
            Assert.True(cost < 25f, $"a route from the boards into the room: cost {cost}");
        }

        /// <summary>
        /// ⭐ <c>CE-3600</c> (underground A8) — the gateway's parts of a scenario with a BURIED building: besides the building's own parts, ONE <c>Buried</c> part per volume — its label, the footprint ring at the floor, the floor and the ceiling (height) — so an
        /// image generator can cut its landscape where the ground lies inside it. A world with no buried building sends none. 🔴 Red-proof: no <c>AddBuried</c> ⇒ none.
        /// </summary>
        [Fact]
        public void CE3600_ABuriedBuildingsVolume_TravelsAsABuriedPart_WithItsFootprintFloorAndCeiling()
        {
            var (w, plain) = BuriedTestWorld.Build();
            var part = Assert.Single(ScenarioTerrain.PartsOf(w), p => p.Kind == ScenarioPartKind.Buried);
            var v = w.Buried[0];
            Assert.Equal(v.Label + "/buried/0", part.Label);
            Assert.Equal(v.FloorZ, part.BaseZ, 3);
            Assert.Equal(v.CeilingZ - v.FloorZ, part.Height, 3);
            Assert.Equal(v.Footprint.Length, part.Points.Length);
            Assert.All(part.Points, q => Assert.Equal(v.FloorZ, q.Z, 3));
            Assert.DoesNotContain(ScenarioTerrain.PartsOf(plain), p => p.Kind == ScenarioPartKind.Buried);
        }
}
}

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Fdp.Core;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-11052</c> (the tool <c>hrot-ig-export panels</c> (was hrot-building-panels); 📄 docs/designs/IG/DRAFT_Unreal_Image_Generator.md "Building panels for Unreal") — a terrain's panels and openings as JSON,
    /// IN THE ORDER HROT's own damage code indexes them. The judge is HROT's own code: a breach and a window hit are written through the damage records and the SAVE
    /// (<see cref="TerrainObjectsSection"/>, the same <see cref="BuildingPanelIndex"/> rank the wire uses), and the dump must show, at the (key, panel, opening) the save wrote,
    /// the very wall and opening the damage was applied to.
    /// </summary>
    public sealed class BuildingPanelDumpTests
    {
        // two houses: "A" (one storey, no openings) and "B" (two storeys; a door in the south wall of the ground storey, a window in the east wall of the upper one) — B's panels have
        // global indices past A's, so a within-building rank is NOT the global index (the case a mix-up hides in).
        private const string Houses = """
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "building", "label": "A",
                  "building": { "footprint": [[0,0],[10,0],[10,8],[0,8]],
                    "storeys": [ { "height": 3, "walls": [
                      { "from": [0,0], "to": [10,0], "thickness": 0.3, "material": "brick" },
                      { "from": [10,0], "to": [10,8], "thickness": 0.3, "material": "brick" },
                      { "from": [10,8], "to": [0,8], "thickness": 0.3, "material": "brick" },
                      { "from": [0,8], "to": [0,0], "thickness": 0.3, "material": "brick" } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [20, 20] } },
              { "type": "Feature", "properties": { "kind": "building", "label": "B", "doors": { "front": "closed" },
                  "building": { "footprint": [[0,0],[12,0],[12,9],[0,9]],
                    "storeys": [
                      { "height": 3, "walls": [
                        { "from": [0,0], "to": [12,0], "thickness": 0.3, "material": "brick", "openings": [ { "kind": "door", "at": 4.5, "width": 1, "doorId": "front" } ] },
                        { "from": [12,0], "to": [12,9], "thickness": 0.3, "material": "brick" },
                        { "from": [12,9], "to": [0,9], "thickness": 0.3, "material": "brick" },
                        { "from": [0,9], "to": [0,0], "thickness": 0.3, "material": "brick" } ] },
                      { "height": 3, "walls": [
                        { "from": [0,0], "to": [12,0], "thickness": 0.3, "material": "brick" },
                        { "from": [12,0], "to": [12,9], "thickness": 0.3, "material": "brick", "openings": [ { "kind": "window", "at": 3, "width": 1.4 } ] },
                        { "from": [12,9], "to": [0,9], "thickness": 0.3, "material": "brick" },
                        { "from": [0,9], "to": [0,0], "thickness": 0.3, "material": "brick" } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [60, 40] } } ] }
            """;

        private static TerrainWorld World() => TerrainWorldParser.Parse(Houses, "range");

        private static JsonObject Dump(TerrainWorld w) => (JsonObject)JsonNode.Parse(BuildingPanelDump.ToJson(w))!;

        private static JsonObject Building(JsonObject dump, string key)
            => (JsonObject)dump["buildings"]!.AsArray().Single(b => (string)b!["key"]! == key)!;

        private static float F(JsonNode? n) => (float)n!;

        /// <summary>
        /// ⭐⭐ THE invariant. A breach on a panel of house B and a window hit on B's upper-storey window are applied through HROT's damage code and written through the save
        /// (the panel as its rank WITHIN the building — the wire's <c>BuildingDamage.Panel</c> / <c>WindowDamage.Panel</c>). At that (key, panel, opening) the dump shows the SAME wall (both
        /// ends, base, top, storey) and the SAME opening (kind, along, width, sill, head) the damage was applied to.
        /// 🔴 Red-proof: shuffle the panel order in <see cref="BuildingPanelDump"/> (or number the panels by global index) ⇒ the ends no longer match.
        /// </summary>
        [Fact]
        public void ABreachAndAWindowHit_AppliedThroughHrotsCode_AreFoundAtTheSamePanelAndOpeningInTheDump()
        {
            var w = World();
            int b = w.Buildings.ToList().FindIndex(x => x.Label == "B");
            // B's window: the panel of the upper storey with an opening of kind window; B's breach: its ground-storey east wall
            int windowPanel = Enumerable.Range(0, w.Panels.Count).Single(i => w.Panels[i].Building == b && w.Panels[i].Openings.Any(o => o.Kind == TerrainOpeningKind.Window));
            int windowOpening = w.Panels[windowPanel].Openings.ToList().FindIndex(o => o.Kind == TerrainOpeningKind.Window);
            int breachPanel = Enumerable.Range(0, w.Panels.Count).First(i => w.Panels[i].Building == b && w.Panels[i].Storey == 0 && w.Panels[i].A.X > 11f && w.Panels[i].B.X > 11f);
            Assert.NotEqual(BuildingPanelIndex.ToLocal(w, breachPanel), breachPanel);   // the fixture can tell a rank from a global index

            using var repo = new EntityRepository();
            repo.RegisterComponent<BuildingDamage>();
            repo.RegisterComponent<WindowDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.SetSingletonManaged(w);
            var bd = new BuildingDamage { Building = b };
            BuildingDamages.Add(ref bd, new WallBreach(breachPanel, 2f, 3.5f, 0.2f, 2.4f, BreachKind.Hole), null);
            var wd = new WindowDamage { Building = b };
            Assert.Equal(WindowChange.Broke, WindowDamages.Break(ref wd, windowPanel, windowOpening));
            var e = repo.CreateEntity();
            repo.AddComponent(e, bd);
            repo.AddComponent(e, wd);
            repo.SetManagedComponent(e, new TerrainObjectKey { Key = BuildingDamages.KeyOf(w, b) });

            var section = TerrainObjectsSection.Write(repo)!;
            var key = Assert.Single(section).Key;
            var entry = (JsonObject)section[key]!;
            int savedBreachPanel = (int)entry["breaches"]![0]![0]!;
            var savedWindow = entry["windows"]![0]!.AsArray();
            int savedWindowPanel = (int)savedWindow[0]!, savedWindowOpening = (int)savedWindow[1]!;

            var dump = Dump(w);
            var building = Building(dump, key);
            var panels = building["panels"]!.AsArray();

            var wb = w.Panels[breachPanel];
            var pb = (JsonObject)panels[savedBreachPanel]!;
            Assert.Equal(savedBreachPanel, (int)pb["panel"]!);
            Assert.Equal(wb.A.X, F(pb["a"]![0])); Assert.Equal(wb.A.Y, F(pb["a"]![1]));
            Assert.Equal(wb.B.X, F(pb["b"]![0])); Assert.Equal(wb.B.Y, F(pb["b"]![1]));
            Assert.Equal(wb.BaseZ, F(pb["base"])); Assert.Equal(wb.TopZ, F(pb["top"])); Assert.Equal(wb.Storey, (int)pb["storey"]!);

            var ww = w.Panels[windowPanel];
            var pw = (JsonObject)panels[savedWindowPanel]!;
            Assert.Equal(ww.A.X, F(pw["a"]![0])); Assert.Equal(ww.A.Y, F(pw["a"]![1]));
            Assert.Equal(ww.B.X, F(pw["b"]![0])); Assert.Equal(ww.B.Y, F(pw["b"]![1]));
            Assert.Equal(ww.Storey, (int)pw["storey"]!);
            var ow = ww.Openings[windowOpening];
            var ojson = (JsonObject)pw["openings"]![savedWindowOpening]!;
            Assert.Equal(savedWindowOpening, (int)ojson["opening"]!);
            Assert.Equal("window", (string)ojson["kind"]!);
            Assert.Equal(ow.At, F(ojson["at"])); Assert.Equal(ow.Width, F(ojson["width"]));
            Assert.Equal(ow.SillZ, F(ojson["sill"])); Assert.Equal(ow.HeadZ, F(ojson["head"]));
            Assert.Equal(ow.Glazed, (bool)ojson["glazed"]!);
        }

        /// <summary>
        /// ⭐ Every panel of the world sits at <c>BuildingPanelIndex.ToLocal</c> in its group's list, with its openings in list order — and the dump holds every group (buildings, then
        /// free-wall lines) under <see cref="BuildingDamages.KeyOf"/>, each panel once. The door carries its id.
        /// 🔴 Red-proof: iterate <c>world.Panels</c> and number by position ⇒ B's ranks restart at the wrong place; drop the <c>doorId</c> write ⇒ the door row.
        /// </summary>
        [Fact]
        public void EveryPanel_IsAtItsRank_InItsGroupsKey_WithItsOpeningsInOrder()
        {
            var w = World();
            var dump = Dump(w);
            var groups = dump["buildings"]!.AsArray();
            Assert.Equal(WallGroups.Count(w), groups.Count);
            Assert.Equal(w.Panels.Count, groups.Sum(g => g!["panels"]!.AsArray().Count));
            for (int gp = 0; gp < w.Panels.Count; gp++)
            {
                int g = WallGroups.Of(w, gp), rank = BuildingPanelIndex.ToLocal(w, gp);
                var group = (JsonObject)groups[g]!;
                Assert.Equal(BuildingDamages.KeyOf(w, g), (string)group["key"]!);
                var p = (JsonObject)group["panels"]![rank]!;
                var panel = w.Panels[gp];
                Assert.Equal(panel.A.X, F(p["a"]![0]));
                Assert.Equal(panel.B.Y, F(p["b"]![1]));
                var openings = p["openings"]!.AsArray();
                Assert.Equal(panel.Openings.Count, openings.Count);
                for (int o = 0; o < openings.Count; o++)
                {
                    Assert.Equal(panel.Openings[o].At, F(openings[o]!["at"]));
                    Assert.Equal(panel.Openings[o].Kind == TerrainOpeningKind.Door ? "door" : panel.Openings[o].Kind == TerrainOpeningKind.Window ? "window" : "gap", (string)openings[o]!["kind"]!);
                }
            }
            var door = Building(dump, "range/B")["panels"]!.AsArray().SelectMany(p => p!["openings"]!.AsArray()).Single(o => (string)o!["kind"]! == "door");
            Assert.Equal("front", (string)door!["doorId"]!);
            Assert.Equal("range/B/front", (string)door["doorKey"]!);
            Assert.Equal("Single", (string)door["doorKind"]!);
        }

        /// <summary>⭐ CE-13291 (D-11) — the door's kind is exported beside its key. 🔴 Red-proof: drop the <c>doorKind</c> write ⇒ red.</summary>
        [Theory]
        [InlineData("Double")]
        [InlineData("Garage")]
        public void ADoorsKind_IsExported(string kind)
        {
            var w = TerrainWorldParser.Parse(Houses.Replace("\"doorId\": \"front\"", $"\"doorId\": \"front\", \"doorKind\": \"{kind}\""), "range");
            var door = Building(Dump(w), "range/B")["panels"]!.AsArray().SelectMany(p => p!["openings"]!.AsArray()).Single(o => (string)o!["kind"]! == "door");
            Assert.Equal(kind, (string)door!["doorKind"]!);
        }

        /// <summary>⭐ Deterministic and language-neutral (user R-4221): the same world writes the same bytes twice — also under <c>cs-CZ</c>, where a culture-aware writer would print decimal commas.
        /// 🔴 Red-proof: write the numbers with <c>ToString()</c> and no invariant culture ⇒ the cs-CZ bytes differ.</summary>
        [Fact]
        public void TheDump_IsByteIdenticalTwice_AndUnderCzechCulture_WithNoDecimalComma()
        {
            var w = World();
            var a = BuildingPanelDump.ToJson(w);
            var b = BuildingPanelDump.ToJson(w);
            Assert.Equal(a, b);
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
                var c = BuildingPanelDump.ToJson(World());
                Assert.Equal(a, c);
            }
            finally { CultureInfo.CurrentCulture = old; }
            var text = Encoding.UTF8.GetString(a);
            Assert.DoesNotMatch(@"\d,\d", text.Replace(",\r\n", "").Replace(",\n", ""));   // a comma between two digits would be a decimal comma (array commas end a line or are followed by a space)
        }

        /// <summary>⭐ A real committed terrain through the tool's own loader step (<see cref="TerrainFolderWorld"/>): the dump is deterministic and holds every panel of the world, in rank order, keyed by its terrain.
        /// Skips when the repository's <c>assets/terrain/cqb-village</c> is not reachable from the test's folder.</summary>
        [Fact]
        public void ARealTerrain_cqbVillage_DumpsEveryPanel_Deterministically()
        {
            string? dir = AppContext.BaseDirectory;
            string? def = null;
            while (dir != null && def == null)
            {
                string cand = Path.Combine(dir, "assets", "terrain", "cqb-village", "terrain.json");
                if (File.Exists(cand)) def = cand;
                dir = Path.GetDirectoryName(dir);
            }
            if (def == null) return;
            var definition = TerrainFolderWorld.ReadDefinition(def);
            var world = TerrainFolderWorld.ReadWorld(def, definition, definition.Name ?? "cqb-village")!;
            Assert.True(world.Panels.Count > 0);
            var a = BuildingPanelDump.ToJson(world);
            Assert.Equal(a, BuildingPanelDump.ToJson(world));
            var groups = ((JsonObject)JsonNode.Parse(a)!)["buildings"]!.AsArray();
            Assert.Equal(world.Panels.Count, groups.Sum(g => g!["panels"]!.AsArray().Count));
            Assert.Equal(world.Buildings.Count, groups.Count(g => (string)g!["kind"]! == "building"));
            foreach (var g in groups)
            {
                var panels = g!["panels"]!.AsArray();
                for (int i = 0; i < panels.Count; i++) Assert.Equal(i, (int)panels[i]!["panel"]!);
            }
        }
    
        // ── ⭐⭐ CE-3708 (underground §8.1; unreal-ig CE-11130) — a scenario building's walls, openings, floors and stairs: BuildingRecords, the one walker ──────────────

        private static TerrainWorld Flat(float ground = 0f)
        {
            int n = 81; var h = new float[n * n]; Array.Fill(h, ground);
            return new TerrainWorld { Name = "rec", BoundsMin = new System.Numerics.Vector2(-40f), BoundsMax = new System.Numerics.Vector2(40f), Height = new TerrainHeightGrid(new System.Numerics.Vector2(-40f), 1f, n, n, h) };
        }

        private static TerrainWorld Merged(TerrainWorld flat, System.Collections.Generic.IEnumerable<JsonObject> parts, TerrainAssets assets)
        {
            string doc = OverlayExpansion.WorldDocument(flat, parts.ToList()).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
        }

        private static JsonObject House(string label, float x, float y, float rot) => new()
        {
            ["type"] = "Feature",
            ["properties"] = new JsonObject { ["kind"] = "building", ["template"] = "house-2f", ["label"] = label, ["rotation"] = rot },
            ["geometry"] = new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(x, y) },
        };

        /// <summary>
        /// ⭐ <c>CE-3725</c> (DESIGN_Link_Traversal LT-8) — a building's LADDER reaches a client from the one record it builds the house from: the ladder-house's record carries it on its east
        /// wall line at (8, 3) from its foot's floor (0) to the roof (6), the climber facing west; the export writes it. 🔴 Red-proof: the ladders not copied into the record ⇒ none.
        /// </summary>
        [Fact]
        public void CE3725_ABuildingsLadder_IsInItsRecord_AndInTheExport()
        {
            var world = TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"ladder-house","label":"L","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
                """, "ladders", TerrainAssets.ForFolder(System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range")));
            var rec = BuildingRecords.Of(world, 0);
            var l = Assert.Single(rec.Ladders!);
            Assert.Equal(8f, l.At.X, 2); Assert.Equal(3f, l.At.Y, 2); Assert.Equal(0f, l.At.Z, 2);
            Assert.Equal(6f, l.TopZ, 2);
            Assert.Equal(-1f, l.Facing.X, 3); Assert.Equal(0f, l.Facing.Y, 3);
            using var ms = new System.IO.MemoryStream();
            BuildingPanelDump.Write("ladders", new[] { rec }, ms);
            var doc = JsonNode.Parse(System.Text.Encoding.UTF8.GetString(ms.ToArray()))!;
            var written = doc["buildings"]![0]!["ladders"]![0]!;
            Assert.Equal(6f, written["topZ"]!.GetValue<float>(), 2);
            Assert.Equal(8f, written["at"]![0]!.GetValue<float>(), 2);
        }

        /// <summary>⭐ ONE implementation: the dump of a world IS its records — one entry per wall group, every panel with its material, every building with its walkables; and a scenario house gives the SAME panels, materials, openings and
        /// floors as the same house in a base terrain (one numbering). 🔴 Red-proof: the material not written to the dump ⇒ the dump's material assertion; the walkables filter broken ⇒ no walkables.</summary>
        [Fact]
        public void CE3708_TheDumpIsTheRecords_AndAScenarioHouseHasTheSameWallsAsTheSameHouseInABaseTerrain()
        {
            var assets = BuriedTestWorld.Assets();
            var flat = Flat();
            string baseDoc = OverlayExpansion.WorldDocument(flat, new System.Collections.Generic.List<JsonObject> { House("h", 5f, 5f, 30f) }).ToJsonString();
            var baseWorld = TerrainWorldParser.Parse(baseDoc, "rec", assets, flat);
            var merged = Merged(flat, new[] { House("h", 5f, 5f, 30f) }, assets);

            var dump = JsonNode.Parse(BuildingPanelDump.ToJson(merged))!["buildings"]!.AsArray();
            var all = BuildingRecords.All(merged);
            Assert.Equal(all.Count, dump.Count);
            for (int g = 0; g < all.Count; g++)
            {
                Assert.Equal(all[g].Key, (string)dump[g]!["key"]!);
                Assert.Equal(all[g].Panels.Count, dump[g]!["panels"]!.AsArray().Count);
            }
            var scenario = Assert.Single(ScenarioTerrain.BuildingsOf(merged));
            Assert.Equal("h", scenario.Label);
            Assert.Equal("house-2f", scenario.Template);
            Assert.All(scenario.Panels, p => Assert.False(string.IsNullOrEmpty(p.Material)));
            Assert.Contains(dump, b => (string)b!["key"]! == scenario.Key && b["panels"]!.AsArray().All(p => !string.IsNullOrEmpty((string?)p!["material"])));
            Assert.NotEmpty(scenario.Walkables);   // its upper floor and its stair

            var inBase = BuildingRecords.Of(baseWorld, 0);
            Assert.Equal(inBase.Panels.Count, scenario.Panels.Count);
            for (int i = 0; i < inBase.Panels.Count; i++)
            {
                var a = inBase.Panels[i]; var b = scenario.Panels[i];
                Assert.Equal(a.A, b.A); Assert.Equal(a.B, b.B); Assert.Equal(a.Base, b.Base); Assert.Equal(a.Top, b.Top); Assert.Equal(a.Material, b.Material);
                Assert.Equal(a.Openings.Select(o => (o.Kind, o.At, o.Width, o.Sill, o.Head, o.DoorId)), b.Openings.Select(o => (o.Kind, o.At, o.Width, o.Sill, o.Head, o.DoorId)));
            }
            Assert.Equal(inBase.Walkables.Count, scenario.Walkables.Count);
        }

        /// <summary>⭐ a TUNNEL: a segment whose end is OPEN has no panel across it; a closed end has one; the side walls are `log-earth`; its floor travels. 🔴 Red-proof: the end walls always written ⇒ the open end has a panel.</summary>
        [Fact]
        public void CE3708_ATunnelsRecords_HaveNoPanelAcrossAnOpenEnd_AndOneAcrossAClosedEnd()
        {
            var assets = BuriedTestWorld.Assets();
            var flat = Flat(2f);
            var merged = Merged(flat, FeatureExpander.OfKind(TerrainFeature.Ground, "tn", "tunnel-infantry-open-b", 0f, 0f, 1, new System.Numerics.Vector2(-10f, 0f),
                new[] { new System.Numerics.Vector2(-10f, 0f), new System.Numerics.Vector2(10f, 0f) }, flat, assets, Array.Empty<string?>()), assets);
            var r = Assert.Single(ScenarioTerrain.BuildingsOf(merged));
            bool Across(PanelRecord p, float x) => MathF.Abs(p.A.X - x) < 0.3f && MathF.Abs(p.B.X - x) < 0.3f;
            Assert.Contains(r.Panels, p => Across(p, -10f));        // the first end is under the ground: closed
            Assert.DoesNotContain(r.Panels, p => Across(p, 10f));   // -open-b: the last end is open
            Assert.All(r.Panels, p => Assert.Equal("log-earth", p.Material));
            Assert.Contains(r.Walkables, w => w.Kind == "slab");
        }

        /// <summary>⭐ the SIDE DUGOUT: its room has the 1.0 × 2.1 m door on its trench-side panel; no passage box has a panel ACROSS the passage. 🔴 Red-proof: the room's door removed ⇒ the door assertion.</summary>
        [Fact]
        public void CE3708_TheSideDugoutsRecords_TheRoomsDoor_AndNoPanelAcrossThePassage()
        {
            var assets = BuriedTestWorld.Assets();
            var flat = DugoutTestWorld.Flat(2f);
            var trench = FeatureExpander.OfKind(TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, new System.Numerics.Vector2(-30, 0), new[] { new System.Numerics.Vector2(-30, 0), new System.Numerics.Vector2(30, 0) }, flat, assets, Array.Empty<string?>());
            var dug = FeatureExpander.OfKind(TerrainFeature.Ground, "sd", DitchPresets.SideDugout, 0f, 0f, 1, System.Numerics.Vector2.Zero, new[] { System.Numerics.Vector2.Zero }, flat, assets, Array.Empty<string?>());
            var recs = ScenarioTerrain.BuildingsOf(Merged(flat, trench.Concat(dug), assets));
            Assert.Equal(7, recs.Count);
            var room = Assert.Single(recs, r => r.Label.EndsWith("/room"));
            var door = room.Panels.SelectMany(p => p.Openings.Select(o => (p, o))).Single(t => t.o.Kind == "door");
            Assert.True(MathF.Abs(door.p.A.Y - door.p.B.Y) < 0.01f, "the door is in the trench-side (east-west) wall");
            Assert.Equal(FeatureExpander.DugoutPassageWidth, door.o.Width, 2);   // the room's door is the passage's width (⭐ CE-3706: 1.2 m)
            Assert.Equal(TerrainBuildingExpander.PassableHeadroom, door.o.Head - door.p.Base, 2);
            foreach (var box in recs.Where(r => !r.Label.EndsWith("/room")))
                Assert.DoesNotContain(box.Panels, p => MathF.Abs(p.A.Y - p.B.Y) < 0.01f && MathF.Abs(p.A.X - p.B.X) > 0.5f);   // nothing east-west across the north-going passage
        }

        /// <summary>⭐ the UNDERGROUND POST: the entrance's storey 0 carries its stair (a ramp walkable), the hut (storey 1) its walls and its door; the post its two storeys' walls, doors and a window. 🔴 Red-proof: the shaft's stair removed ⇒ no ramp.</summary>
        [Fact]
        public void CE3708_ThePostsRecords_TheShaftsStair_TheHutsWallsAndDoor()
        {
            var assets = BuriedTestWorld.Assets();
            var flat = Flat(2f);
            var recs = ScenarioTerrain.BuildingsOf(Merged(flat, FeatureExpander.OfKind(TerrainFeature.Ground, "up", FeatureExpander.UndergroundPostTemplate, 90f, 0f, 1, System.Numerics.Vector2.Zero,
                new[] { System.Numerics.Vector2.Zero }, flat, assets, Array.Empty<string?>()), assets));
            var entrance = Assert.Single(recs, r => r.Label.EndsWith("/entrance"));
            var post = Assert.Single(recs, r => r.Label.EndsWith("/post"));
            Assert.Contains(entrance.Walkables, w => w.Kind == "ramp");                                                   // the shaft's stair
            Assert.True(entrance.Panels.Count(p => p.Storey == 1) >= 4, "the hut's four walls");
            Assert.Contains(entrance.Panels, p => p.Storey == 1 && p.Openings.Any(o => o.Kind == "door" && o.DoorId == "hut"));
            Assert.Contains(post.Panels, p => p.Openings.Any(o => o.Kind == "window"));
            Assert.Contains(post.Panels, p => p.Storey == 1 && p.Openings.Any(o => o.DoorId == "entrance"));
            Assert.Contains(post.Walkables, w => w.Kind == "ramp");                                                       // the stair between the storeys
        }
}
}

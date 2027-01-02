using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Testing;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Scenario;
using Hrot.CGF.Orchestration;
using Hrot.Common.Macros;
using Hrot.Core.Network;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ Macros S3a ④ (docs/DESIGN_Scenario_Macros.md §15, SR-146 / SR-155 / SR-167 / SR-169 / SR-149 / SR-156) — the expander turns ONE
    /// instance into every child request from the FILES: transient, owned by the instance's owner, GUIDs derived per instance, relocated from
    /// the authored anchor to the instance's (rotated too), bound to the instance's args, nested instances flattened with their transforms
    /// composed — and a bad file / arg / cycle / pinned move fails naming the path, with nothing to create.
    /// </summary>
    public sealed class MacroExpanderTests
    {
        private const string FireTeam = "test/fire-team";
        private static readonly NodeId Owner = (NodeId)3;

        static MacroExpanderTests()
        {
            // the staging repo registers every globally known type: make the CGF host's set known, as a running Brain has (ScenarioEntityKeySweepTests)
            using var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(repo);
        }

        private static MacroExpander Expander(IMacroLibrary library)
        {
            var serializer = Hrot.SimHost.Serializers.HrotScenarioSerializerFactory.Build(
                new Fdp.Toolkit.Behavior.BehaviorRegistry(), null, UnknownComponentPolicy.WarnAndSkip);
            return new MacroExpander(library, new StagingEntityExtractor(), serializer);
        }

        private static string FireTeamJson() => File.ReadAllText(Path.Combine(TestRepo.Root, "macros", "test", "fire-team", "scenario.json"));

        private static InMemoryMacroLibrary Library(params (string Path, string Json)[] files)
        {
            var lib = new InMemoryMacroLibrary();
            lib.Files[FireTeam] = FireTeamJson();
            foreach (var (p, j) in files) lib.Files[p] = j;
            return lib;
        }

        private static SimTransform At(float x, float y, float headingDeg)
            => new SimTransform { Position = new WorldPoint(x, y, 0), Rotation = WorldRotation.FromHeadingDeg(headingDeg) };

        private static MacroExpander.Result Expand(MacroExpander x, string macro, Guid guid, SimTransform at, string args = "{}", int instanceId = 500)
            => x.Expand(new MacroInstance { Macro = macro, ArgsJson = args }, instanceId, guid, Owner, at, outside: null, new SequentialIdAllocator());

        private static T One<T>(EntityCreationRequest r) => r.InitialComponents!.OfType<T>().Single();

        private static Dictionary<Guid, WorldPoint> AuthoredPositions()
        {
            var d = new Dictionary<Guid, WorldPoint>();
            foreach (var (k, e) in JsonNode.Parse(FireTeamJson())!["entities"]!.AsObject())
            {
                var p = e!["SimTransform"]!["Position"]!.AsArray();
                d[Guid.Parse(k)] = new WorldPoint(p[0]!.GetValue<float>(), p[1]!.GetValue<float>(), p[2]!.GetValue<float>());
            }
            return d;
        }

        [Fact]
        public void TheFireTeam_ExpandsIntoItsFourMen_TransientOwnedDerivedAndMarked()
        {
            var guid = Guid.NewGuid();
            var r = Expand(Expander(Library()), FireTeam, guid, At(100, 100, 0));

            Assert.True(r.Ok, r.Failure);
            Assert.Equal(4, r.Children.Count);
            var authored = AuthoredPositions();
            foreach (var c in r.Children)
            {
                Assert.True(c.IsTransient);                                           // SR-169
                Assert.Equal((int)Owner, c.OwnerAppInstanceId);
                Assert.NotEqual(0, c.PreAllocatedNetworkId);                          // SR-151: a fresh id each
                var origin = One<MacroOrigin>(c);
                Assert.Equal(500, origin.Instance.NetworkId);                         // SR-170
                Assert.True(authored.ContainsKey(origin.Local));
                Assert.Equal(EntityGuidDerivation.Derive(guid, "macro:" + origin.Local.ToString("D")), One<EntityGuid>(c).Value);   // SR-167
                Assert.Empty(c.InitialComponents!.OfType<ParamBindings>());           // SR-168: a transient child drops them
                Assert.Equal(authored[origin.Local], One<SimTransform>(c).Position);  // placed at its own authored anchor: unmoved
            }
        }

        [Fact]
        public void TwoInstances_GetDistinctGuids_AndOneInstanceTheSameGuidsEveryTime()
        {
            var x = Expander(Library());
            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            var ga = Expand(x, FireTeam, a, At(100, 100, 0)).Children.Select(c => One<EntityGuid>(c).Value).ToHashSet();
            var gb = Expand(x, FireTeam, b, At(100, 100, 0)).Children.Select(c => One<EntityGuid>(c).Value).ToHashSet();
            var ga2 = Expand(x, FireTeam, a, At(900, 900, 45)).Children.Select(c => One<EntityGuid>(c).Value).ToHashSet();

            Assert.Empty(ga.Intersect(gb));      // SR-187
            Assert.True(ga.SetEquals(ga2));      // stable: the same instance (another place) gives the same identities (SR-150's reconcile key)
        }

        [Fact]
        public void PlacedElsewhere_AndTurned_EveryManMovesWithTheAnchor()
        {
            var r = Expand(Expander(Library()), FireTeam, Guid.NewGuid(), At(1100, 100, 90));
            Assert.True(r.Ok, r.Failure);
            var authored = AuthoredPositions();
            foreach (var c in r.Children)
            {
                var a = authored[One<MacroOrigin>(c).Local];
                float dx = a.X - 100, dy = a.Y - 100;
                var p = One<SimTransform>(c).Position;
                // +90° (clockwise): east → south — x' = 1100 + dy, y' = 100 − dx
                Assert.Equal(1100 + dy, p.X, 3);
                Assert.Equal(100 - dx, p.Y, 3);
                // each man turned with it: authored facing east (an identity rotation is compass 90°), now south (180°)
                Assert.Equal(180f, One<SimTransform>(c).Rotation.HeadingDeg, 1);
            }
        }

        /// <summary>
        /// ⭐ CE-2517 (drone training §9.2c item ①, DC-1) — a macro's ROUTE moves with it: every <c>RoutePlan</c> waypoint is moved AND turned from the
        /// authored anchor to the instance's, exactly as the entity beside it (the one walk, <c>ScenarioEntityWalk.Apply</c>, on the one slice expansion).
        /// ✅ Red-proof: the walk's <c>RoutePlan</c> arm skipped ⇒ the waypoints stay where they were authored ⇒ red.
        /// </summary>
        [Fact]
        public void CE2517_ARoute_MovesAndTurnsWithTheMacro_AsTheEntityBesideIt()
        {
            var drone = Guid.NewGuid();
            var route = Guid.NewGuid();
            var kit = Wrap("macro", $$$"""
                "{{{drone:D}}}": { "SimTransform": {"Position": [10, 0, 0], "Rotation": {{{NorthFacing()}}}}, "TkbIdentity": {"TkbType": 8813} },
                "{{{route:D}}}": { "TkbIdentity": {"TkbType": 8813},
                                   "RoutePlan": { "Waypoints": [ {"X": 10, "Y": 0, "Z": 5, "TargetSpeed": 0}, {"X": 10, "Y": 50, "Z": 5, "TargetSpeed": 0},
                                                                 {"X": 60, "Y": 50, "Z": 5, "TargetSpeed": 0} ], "IsLoop": false } }
                """);
            var r = Expand(Expander(Library(("test/kit", kit))), "test/kit", Guid.NewGuid(), At(1100, 100, 90));

            Assert.True(r.Ok, r.Failure);
            var placedDrone = One<SimTransform>(r.Children.Single(c => c.InitialComponents!.OfType<SimTransform>().Any())).Position;
            var plan = One<Hrot.Map.Common.Components.RoutePlan>(r.Children.Single(c => c.InitialComponents!.OfType<Hrot.Map.Common.Components.RoutePlan>().Any()));
            // +90° (clockwise) about the anchor (0,0) → (1100,100): x' = 1100 + dy, y' = 100 − dx
            Assert.Equal(new WorldPoint(1100, 90, 0), placedDrone);
            var expected = new[] { (1100f, 90f), (1150f, 90f), (1150f, 40f) };
            Assert.Equal(expected.Length, plan.Waypoints.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.Equal(expected[i].Item1, plan.Waypoints[i].Position.X, 3);
                Assert.Equal(expected[i].Item2, plan.Waypoints[i].Position.Y, 3);
                Assert.Equal(5f, plan.Waypoints[i].Position.Z, 3);
            }
            // the first waypoint sits on the drone, as authored
            Assert.Equal(placedDrone.X, plan.Waypoints[0].Position.X, 3);
            Assert.Equal(placedDrone.Y, plan.Waypoints[0].Position.Y, 3);
        }

        /// <summary>⭐ CE-4855 — the macro placement is the SAME Relocation as a paste: a house's <c>HeadingDeg</c> (anticlockwise) turns by minus the heading difference, and a line feature's polyline offsets (world axes, relative to its
        /// entity) turn about the entity: +90° compass takes heading 20 to 290, and an offset 10 m east to 10 m south.</summary>
        [Fact]
        public void CE4855_ATurnedMacro_TurnsAHousesHeading_AndAPolylinesOffsets()
        {
            var house = Guid.NewGuid();
            var wall = Guid.NewGuid();
            var kit = Wrap("macro", $$$"""
                "{{{house:D}}}": { "SimTransform": {"Position": [10, 0, 0], "Rotation": {{{NorthFacing()}}}}, "TkbIdentity": {"TkbType": 8813},
                                   "TerrainFeature": {"Kind": 1, "Template": "shed", "HeadingDeg": 20, "Pad": 0, "Seed": 0} },
                "{{{wall:D}}}": { "SimTransform": {"Position": [0, 20, 0], "Rotation": {{{NorthFacing()}}}}, "TkbIdentity": {"TkbType": 8813},
                                  "TerrainFeature": {"Kind": 2, "Template": "", "HeadingDeg": 0, "Pad": 0, "Seed": 0},
                                  "EditablePolyline": {"Points": [{"X": 0, "Y": 0}, {"X": 10, "Y": 0}], "Version": 0} }
                """);
            var r = Expand(Expander(Library(("test/kit", kit))), "test/kit", Guid.NewGuid(), At(1100, 100, 90));
            Assert.True(r.Ok, r.Failure);
            var h = One<Fdp.Toolkit.Terrain.TerrainFeature>(r.Children.Single(c => c.InitialComponents!.OfType<Fdp.Toolkit.Terrain.TerrainFeature>().Any(f => f.Kind == 1)));
            Assert.Equal(290f, h.HeadingDeg, 2);
            var pts = One<Hrot.Map.Common.Components.EditablePolyline>(r.Children.Single(c => c.InitialComponents!.OfType<Hrot.Map.Common.Components.EditablePolyline>().Any())).Points;
            Assert.Equal(0f, pts[0].X, 3); Assert.Equal(0f, pts[0].Y, 3);
            Assert.Equal(0f, pts[1].X, 3); Assert.Equal(-10f, pts[1].Y, 3);   // 10 m east, turned a quarter right about its entity ⇒ 10 m south
        }

        /// <summary>
        /// ⭐ CE-2515 B (drone §9.9 DB-2 / DB-3) — the DRAW is separate from the identity: a macro with a Pick group and <c>$between</c> values, expanded under the same draw salt with two different instance GUIDs, gives the same picks and
        /// values; under other salts it differs (a seed found that does); a NESTED macro repeats too (its salt derives from the draw salt as its GUID from the instance GUID); no draw salt = the instance GUID, as before.
        /// 🔴 Red-proof (compiles): the expander ignores the draw salt (<c>Prepare</c> keyed on the instance GUID) ⇒ two instance GUIDs draw differently ⇒ red.
        /// </summary>
        [Fact]
        public void CE2515B_TheDrawSaltRepeatsThePicksAndTheValues_ApartFromTheInstanceGuid_AlsoThroughANestedMacro()
        {
            var ents = string.Join(",\n", Enumerable.Range(1, 8).Select(i => $$"""
                "{{Guid.NewGuid():D}}": { "EntityInfo": {"Name": "E{{i}}"}, "SimTransform": {"Position": [{"$between": [0, 1000]}, 0, 0], "Rotation": {{NorthFacing()}}},
                                          "TkbIdentity": {"TkbType": 8813}, "Pick": {"group": "g", "count": 4} }
                """));
            var draw = Wrap("macro", ents);
            var outer = Wrap("macro", InstanceEntity(Guid.NewGuid(), "test/draw", 0, 0));
            var x = Expander(Library(("test/draw", draw), ("test/outer", outer)));
            const int Variant = 7;
            MacroExpander.Result Run(string macro, Guid instance, Guid? salt)
                => x.Expand(new MacroInstance { Macro = macro }, 500, instance, Owner, At(0, 0, 0), outside: null, new SequentialIdAllocator(), Variant, drawSalt: salt);
            static string Summary(MacroExpander.Result r) => string.Join("|", r.Children.Where(c => c.InitialComponents!.OfType<EntityInfo>().Any())
                .Select(c => $"{One<EntityInfo>(c).Name}@{One<SimTransform>(c).Position.X:0.###}").OrderBy(t => t, StringComparer.Ordinal));

            foreach (string macro in new[] { "test/draw", "test/outer" })
            {
                var salt = Guid.Parse("11111111-2222-4333-8444-555555555555");
                var one = Run(macro, Guid.NewGuid(), salt); var two = Run(macro, Guid.NewGuid(), salt);
                Assert.True(one.Ok, one.Failure); Assert.True(two.Ok, two.Failure);
                Assert.Equal(Summary(one), Summary(two));                                            // the same draw, two identities
                Assert.Contains("@", Summary(one));
                var other = Enumerable.Range(1, 40).Select(i => Run(macro, Guid.NewGuid(), new Guid(i, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1))).Select(Summary).Distinct().ToList();
                Assert.Contains(other, o => o != Summary(one));                                      // another salt draws another
                var g = Guid.NewGuid();
                Assert.Equal(Summary(Run(macro, g, null)), Summary(Run(macro, Guid.NewGuid(), g)));   // no draw salt = the instance GUID (the identity IS the draw, as before)
                Assert.NotEqual(One<Fdp.Toolkit.Scenario.EntityGuid>(one.Children[0]).Value, One<Fdp.Toolkit.Scenario.EntityGuid>(two.Children[0]).Value);   // …and the identities stayed apart
            }
        }

        [Fact]
        public void AnArg_OverridesTheDefault_ThroughTheFilesBindings()
        {
            var x = Expander(Library());
            var dflt = Expand(x, FireTeam, Guid.NewGuid(), At(100, 100, 0));
            var friend = Expand(x, FireTeam, Guid.NewGuid(), At(100, 100, 0), """{"side": "Friend"}""");

            Assert.All(dflt.Children, c => Assert.Equal(ForceId.Hostile, One<EntityInfo>(c).ForceId));
            Assert.All(friend.Children, c => Assert.Equal(ForceId.Friend, One<EntityInfo>(c).ForceId));
        }

        private static string Wrap(string kind, string entitiesJson, bool relocatable = true) => $$"""
            { "$meta": {"docType": "Hrot.Scenario", "schemaVersion": 1},
              "header": {"subsystemType": "Hrot.Scenario", "Kind": "{{kind}}", "Anchor": {"Position": [0, 0, 0], "Heading": 0}{{(relocatable ? "" : ", \"Relocatable\": false")}}},
              "entities": { {{entitiesJson}} } }
            """;

        // ⚠ an identity rotation faces EAST (compass 90°): an instance authored "unturned" must say north explicitly
        private static string NorthFacing()
        {
            var q = (System.Numerics.Quaternion)WorldRotation.FromHeadingDeg(0);
            return FormattableString.Invariant($"[{q.X:R}, {q.Y:R}, {q.Z:R}, {q.W:R}]");
        }

        private static string InstanceEntity(Guid key, string macro, float x, float y) => $$$"""
            "{{{key:D}}}": { "SimTransform": {"Position": [{{{x}}}, {{{y}}}, 0], "Rotation": {{{NorthFacing()}}}},
                           "TkbIdentity": {"TkbType": 8813},
                           "MacroInstance": {"Macro": "{{{macro}}}", "Args": {}} }
            """;

        [Fact]
        public void ANestedInstance_IsFlattened_ItsMenUnderIt_TheTransformsComposed()
        {
            var nestedKey = Guid.NewGuid();
            var outer = Wrap("macro", InstanceEntity(nestedKey, FireTeam, 200, 0));
            var r = Expand(Expander(Library(("test/outer", outer))), "test/outer", Guid.NewGuid(), At(1000, 1000, 0));

            Assert.True(r.Ok, r.Failure);
            Assert.Equal(5, r.Children.Count);
            var nested = r.Children.Single(c => c.InitialComponents!.OfType<MacroInstance>().Any());
            Assert.Equal(MacroExpansionState.Done, One<MacroExpansionStatus>(nested).State);      // E-2: never expanded again
            Assert.Equal(new WorldPoint(1200, 1000, 0), One<SimTransform>(nested).Position);    // moved by the outer anchor

            var authored = AuthoredPositions();
            foreach (var man in r.Children.Where(c => c != nested))
            {
                Assert.Equal(nested.PreAllocatedNetworkId, One<MacroOrigin>(man).Instance.NetworkId);   // under the NESTED instance
                var a = authored[One<MacroOrigin>(man).Local];
                // the fire team's anchor (100,100) → the nested instance's place (1200,1000): SR-155, the transforms compose
                Assert.Equal(new WorldPoint(1200 + (a.X - 100), 1000 + (a.Y - 100), 0), One<SimTransform>(man).Position);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13450</c> ① (📄 docs/designs/city-life/DESIGN_Living_Town.md §6, BB-3) — a station TWO macro levels deep: the town kit names the building, the station block writes it into its post's <c>@Key</c>
        /// (the one link to the building, <c>StationSites</c>), the expansion leaves it alone, and a second load gives the same identities. 🔴 Red-proof: the block's <c>RefKey.Value</c> binding dropped ⇒ it keeps the
        /// block's own name.
        /// </summary>
        [Fact]
        public void CE13450_AStationTwoLevelsDeep_KeepsItsBuildingsLabelAsItsKey_AndTheSameIdentitiesEachTime()
        {
            string Entity(string key, string rest) => "\"" + key + "\": { \"SimTransform\": {\"Position\": [188, 153.5, 0], \"Rotation\": " + NorthFacing() + "}, " + rest + " }";
            string WithParam(string json, string name, string byDefault)
            {
                var n = JsonNode.Parse(json)!;
                n["header"]!["Params"] = new JsonArray(new JsonObject { ["Name"] = name, ["TypeId"] = "string", ["Default"] = byDefault });
                return n.ToJsonString();
            }
            var block = WithParam(Wrap("macro", Entity("13450000-0000-4000-8000-000000000001",
                "\"TkbIdentity\": {\"TkbType\": 662}, \"EntityInfo\": {\"Name\": \"Police post\", \"ForceId\": \"Neutral\"}, \"RefKey\": {\"Value\": \"the-block\"}, \"ParamBindings\": {\"Bindings\": {\"RefKey.Value\": \"building\"}}")), "building", "police-station");
            var kit = WithParam(Wrap("macro", Entity("13450000-0000-4000-8000-000000000002",
                "\"TkbIdentity\": {\"TkbType\": 8813}, \"MacroInstance\": {\"Macro\": \"test/block\", \"Args\": {}}, \"ParamBindings\": {\"Bindings\": {\"MacroInstance.Args.building\": \"police\"}}")), "police", "nowhere");
            var outer = Wrap("macro", Entity("13450000-0000-4000-8000-000000000003",
                "\"TkbIdentity\": {\"TkbType\": 8813}, \"MacroInstance\": {\"Macro\": \"test/kit\", \"Args\": {\"police\": \"police-station-1\"}}"));
            var x = Expander(Library(("test/block", block), ("test/kit", kit), ("test/outer", outer)));
            var instance = Guid.NewGuid();
            var r = Expand(x, "test/outer", instance, At(0, 0, 0));
            Assert.True(r.Ok, r.Failure);
            var station = r.Children.Single(c => c.InitialComponents!.OfType<RefKey>().Any());
            Assert.Equal("police-station-1", One<RefKey>(station).Value.ToString());
            var again = Expand(x, "test/outer", instance, At(0, 0, 0));
            Assert.Equal(r.Children.Select(c => One<EntityGuid>(c).Value), again.Children.Select(c => One<EntityGuid>(c).Value));
        }

        /// <summary>⭐ CE-13450 ③ — the SHIPPED town kits, through the real library: every station with the @Key of its building and the TKB type's own stock; the building exists
        /// (baked in living-town's terrain, placed by the kit on demo-city-green); the HQ, one station of each kind; a part left out is left out. 🔴 Red-proof: a kit's 'building' arg dropped.</summary>
        [Theory]
        [InlineData("living-town", "hospital", "fire-station", "police-station", "news-station", false)]
        [InlineData("demo-city-green", "hospital-1", "fire-station-1", "police-station-1", "news-station-1", true)]
        public void CE13450_ATownKit_PlacesEveryStationAtItsBuilding(string town, string hospital, string fire, string police, string news, bool placesBuildings)
        {
            var x = RealParts().Expander;
            var r = Expand(x, $"towns/{town}/services", Guid.NewGuid(), At(0, 0, 90));
            Assert.True(r.Ok, r.Failure);
            var keys = new Dictionary<long, string>();
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            foreach (var c in r.Children)
            {
                long type = (long)c.TkbType;
                if (type is < 660 or > 664) continue;
                keys.Add(type, One<RefKey>(c).Value.ToString());
                Assert.True(tkb.TryGetByType(type, out var t));
                Assert.Equal(Fdp.Toolkit.Motion.DroneStocks.From(t!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneStockDto>()!), One<Fdp.Toolkit.Motion.DroneStock>(c));
            }
            Assert.Equal(new[] { hospital, fire, police, news }, new[] { keys[660], keys[661], keys[662], keys[663] });
            var labels = placesBuildings
                ? r.Children.SelectMany(c => c.InitialComponents!.OfType<Fdp.Toolkit.Terrain.TerrainFeature>()).Select(f => f.Target.ToString()).ToList()
                : JsonNode.Parse(File.ReadAllText(Path.Combine(TestRepo.Root, "assets", "terrain", town, town + ".world.geojson")))!["features"]!.AsArray()
                    .Select(f => (string?)f!["properties"]?["label"]).Where(l => l != null).Select(l => l!).ToList();
            foreach (var key in keys.Values) Assert.Contains(key, labels);
            Assert.Single(r.Children, c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.ControlMarker);

            var without = Expand(x, $"towns/{town}/services", Guid.NewGuid(), At(0, 0, 90), "{\"police\": \"services/none\"}");
            Assert.True(without.Ok, without.Failure);
            Assert.DoesNotContain(without.Children, c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Station_Police);

            var life = Expand(x, $"towns/{town}/life", Guid.NewGuid(), At(0, 0, 90), "{\"cars\": 40}");
            Assert.True(life.Ok, life.Failure);
            Assert.Equal(40, life.Children.SelectMany(c => c.InitialComponents!.OfType<Fdp.Toolkit.Traffic.TrafficDemand>()).Single().TargetCars);
        }

        /// <summary>⭐ CE-13450 (§6 bb-args) — the police block's args: exactly the asked cars in its stock; patrol on puts two cars on a beat of the asked radius, off none.
        /// 🔴 Red-proof: the block's 'cars' binding dropped.</summary>
        [Fact]
        public void CE13450_ThePoliceBlock_HonoursItsCarsAndItsPatrol()
        {
            var x = RealParts().Expander;
            var on = Expand(x, "services/police-station", Guid.NewGuid(), At(188, 157, 90), "{\"cars\": 2, \"patrol\": \"services/police-patrol\", \"radius\": 300}");
            Assert.True(on.Ok, on.Failure);
            var post = on.Children.Single(c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Station_Police);
            Assert.Equal(2, Fdp.Toolkit.Motion.DroneStocks.CountOf(One<Fdp.Toolkit.Motion.DroneStock>(post), Hrot.Map.Common.TkbEntityTypes.Car_PoliceCruiser));
            var patrol = on.Children.Where(c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Car_PoliceCruiser).ToList();
            Assert.Equal(2, patrol.Count);
            foreach (var c in patrol)
            {
                var slot = One<Fdp.Toolkit.Behavior.Components.UnitIntent>(c).Behavior;
                Assert.Equal("CityPatrol", slot?.Name);
                Assert.Equal(300f, JsonNode.Parse(slot!.Params)!["PatrolRadiusMetres"]!.GetValue<float>());
            }
            var off = Expand(x, "services/police-station", Guid.NewGuid(), At(188, 157, 90), "{\"cars\": 2}");
            Assert.True(off.Ok, off.Failure);
            Assert.Single(off.Children, c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Station_Police);
            Assert.DoesNotContain(off.Children, c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Car_PoliceCruiser);
        }

        /// <summary>⭐ CE-13450 ④ (§6) — the duplication stays gone: no Living City scenario places a station (660–664) or the traffic settings (8850) by hand — they are instances of
        /// <c>services/*</c> — except one whose story needs its own, which its description says. 🔴 Red-proof: one station put back by hand.</summary>
        [Fact]
        public void CE13450_NoLivingCityScenarioPlacesAStationOrTheTrafficByHand()
        {
            var byHand = new List<string>();
            int read = 0;
            foreach (var file in Directory.GetFiles(Path.Combine(TestRepo.Root, "scenarios", "demos", "living-city"), "scenario.json", SearchOption.AllDirectories))
            {
                var root = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
                var entities = (root["entities"] ?? root["Entities"])!.AsObject();
                var header = (root["header"] ?? root["Header"]) as JsonObject;
                bool said = ((string?)(header?["description"] ?? header?["Description"]) ?? "").Contains("placed by hand on purpose", StringComparison.Ordinal);
                read++;
                foreach (var (_, e) in entities)
                {
                    long type = e!["TkbIdentity"]?["TkbType"]?.GetValue<long>() ?? 0;
                    if (!said && (type is >= 660 and <= 664 || type == 8850)) byHand.Add($"{Path.GetFileName(Path.GetDirectoryName(file))}: {type}");
                }
            }
            Assert.True(read > 40, $"{read} scenarios read");
            Assert.True(byHand.Count == 0, string.Join("; ", byHand));
        }

        [Fact]
        public void AMissingMacro_AnUnknownArg_ACycle_AndAPinnedMove_EachFailNamingIt_AndCreateNothing()
        {
            var selfKey = Guid.NewGuid();
            var cyclic = Wrap("macro", InstanceEntity(selfKey, "test/cyclic", 10, 0));
            var pinned = Wrap("macro", "", relocatable: false);
            var x = Expander(Library(("test/cyclic", cyclic), ("test/pinned", pinned), ("test/not-a-macro", Wrap("scenario", ""))));

            void Fails(MacroExpander.Result r, string expected)
            {
                Assert.False(r.Ok);
                Assert.Empty(r.Children);
                Assert.Contains(expected, r.Failure);
            }

            Fails(Expand(x, "test/nowhere", Guid.NewGuid(), At(0, 0, 0)), "'test/nowhere' not found");
            Fails(Expand(x, FireTeam, Guid.NewGuid(), At(100, 100, 0), """{"colour": "red"}"""), "arg 'colour' is not a param");
            Fails(Expand(x, "test/cyclic", Guid.NewGuid(), At(0, 0, 0)), "macro cycle");
            Fails(Expand(x, "test/pinned", Guid.NewGuid(), At(50, 0, 0)), "is pinned at its anchor");
            Fails(Expand(x, "test/not-a-macro", Guid.NewGuid(), At(0, 0, 0)), "not a macro");
            Assert.True(Expand(x, "test/pinned", Guid.NewGuid(), At(0, 0, 0)).Ok);   // a pinned macro AT its anchor expands
        }
            /// <summary>⭐ Macros debt A1 (SR-65, SR-188) — an <c>@Key</c> resolves against the LIVE world the production registry builds (it registered
        /// <c>RefKey</c> only on the staging repo, so a runtime instance's <c>"@Bridge"</c> arg never resolved); a key two entities carry resolves to
        /// the first and is reported.</summary>
        [Fact]
        public void A1_AnAtKey_ResolvesAgainstTheLiveWorld_TheFirstOfADuplicateWins()
        {
            using var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Assert.True(repo.IsComponentTypeRegistered<RefKey>());   // 🔴 the defect: false before A1
            var map = new NetworkEntityMap();
            Entity Keyed(int id, string key, float x)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new RefKey(key));
                repo.AddComponent(e, At(x, 0, 0));
                repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });   // the live scope reads ids off the entity
                map.Register(id, e);
                return e;
            }
            Keyed(900, "Bridge", 10);
            Keyed(901, "Ford", 20);
            Keyed(902, "Ford", 30);

            var scope = Fdp.Toolkit.Scenario.LiveRefScope.Of(repo);   // ⭐ the ONE live-world scope
            Assert.True(scope.TryResolve(RefSpec.ByKey("Bridge"), out var bridge));
            Assert.Equal(900, bridge.NetworkId);
            Assert.True(scope.TryPositionOf(bridge, out var at));
            Assert.Equal(10f, at.X);
            Assert.True(scope.TryResolve(RefSpec.ByKey("Ford"), out var ford));
            Assert.Equal(901, ford.NetworkId);
            Assert.True(scope.Ambiguous.ContainsKey("Ford"));
            Assert.False(scope.TryResolve(RefSpec.ByKey("Nowhere"), out _));
        }

        // ════════ ⭐ ⑤ placement, driven through MacroExpansionSystem (§15.2: ask once, park, apply; any Failed ⇒ nothing; no answer ⇒ E-6) ════════

        private static void Ensure<T>(EntityRepository repo) where T : class
        {
            if (!repo.Bus.IsRegisteredManaged<T>()) repo.RegisterManagedEvent<T>();
        }

        private static (EntityRepository Repo, MacroExpansionSystem System, Entity Instance) ExpandingWorld()
        {
            var (repo, sys, inst, _) = ExpandingWorldWithMap();
            return (repo, sys, inst);
        }

        private static (EntityRepository Repo, MacroExpansionSystem System, Entity Instance, NetworkEntityMap Map) ExpandingWorldWithMap(
            string macro = FireTeam, IMacroLibrary? library = null)
        {
            var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(repo);
            Ensure<EntityCreationRequest>(repo);
            Ensure<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo);
            Ensure<Fdp.Toolkit.Navigation.PlacementResponseBatch>(repo);
            var map = new NetworkEntityMap();
            var inst = repo.CreateEntity();
            repo.AddComponent(inst, At(100, 100, 0));
            repo.SetManagedComponent(inst, new MacroInstance { Macro = macro });
            repo.AddComponent(inst, new MacroExpansionStatus { State = MacroExpansionState.Expanding });
            repo.SetManagedComponent(inst, new MacroExpansionIntent());
            map.Register(500, inst);
            return (repo, new MacroExpansionSystem(Expander(library ?? Library()), map, new SequentialIdAllocator(), Owner), inst, map);
        }

        private static T[] Frame<T>(EntityRepository repo, MacroExpansionSystem sys) where T : class
        {
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            return ((ISimulationView)repo).ReadManagedEvents<T>().ToArray();
        }

        /// <summary>The creation path, in miniature: each request becomes an entity with its GUID, origin, place and identity, in the map.</summary>
        private static Dictionary<Guid, Entity> Create(EntityRepository repo, NetworkEntityMap map, IEnumerable<EntityCreationRequest> made)
        {
            var byGuid = new Dictionary<Guid, Entity>();
            foreach (var r in made)
            {
                var e = repo.CreateEntity();
                foreach (var c in r.InitialComponents!)
                    switch (c)
                    {
                        case EntityGuid g: repo.AddComponent(e, g); byGuid[g.Value] = e; break;
                        case MacroOrigin o: repo.AddComponent(e, o); break;
                        case SimTransform t: repo.AddComponent(e, t); break;
                        case EntityInfo i: repo.AddComponent(e, i); break;
                    }
                repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = r.PreAllocatedNetworkId });
                map.Register(r.PreAllocatedNetworkId, e);
            }
            return byGuid;
        }

        private static Fdp.Toolkit.Navigation.PlacementResponseBatch AnswerAll(Fdp.Toolkit.Navigation.PlacementRequestBatch ask, System.Numerics.Vector3 shift,
                                                                               Fdp.Toolkit.Navigation.PlacementOutcome lastOutcome = Fdp.Toolkit.Navigation.PlacementOutcome.Shifted)
        {
            var answer = new Fdp.Toolkit.Navigation.PlacementResponseBatch { RequestId = ask.RequestId, SourceNodeId = Owner };
            foreach (var slot in ask.Slots)
                answer.Answers.Add(new Fdp.Toolkit.Navigation.PlacementAnswer
                {
                    Key = slot.Key, Point = slot.Point + shift, Reason = "no walkable ground within 30 m",
                    Outcome = slot.Key == ask.Slots[^1].Key ? lastOutcome : Fdp.Toolkit.Navigation.PlacementOutcome.Shifted,
                });
            return answer;
        }

        private static (EntityRepository Repo, MacroExpansionSystem System, Entity Instance, Dictionary<Guid, Entity> Men) ExpandedTeam(
            string macro = FireTeam, IMacroLibrary? library = null)
        {
            var (repo, sys, inst, map) = ExpandingWorldWithMap(macro, library);
            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            repo.Bus.PublishManaged(AnswerAll(ask, System.Numerics.Vector3.Zero));
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var men = Create(repo, map, ((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());
            sys.Execute(repo, 0f);   // every child exists ⇒ Done + the reconcile baseline
            Assert.Equal(MacroExpansionState.Done, repo.GetComponentRO<MacroExpansionStatus>(inst).State);
            return (repo, sys, inst, men);
        }

        // ════════ ⭐ CE-4740 (DESIGN_Training_Data_And_Rules §26, TDR-2) — an inserted macro carries its inserter's EPISODE, two hops ════════

        /// <summary>The ONE insertion request from an inserter (with or without an episode), the instance the creation path makes from it, and the children its expansion publishes.</summary>
        private static (EntityRepository Repo, NetworkEntityMap Map, MacroExpansionSystem Sys) CourseWorld()
        {
            var repo = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(repo);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(repo);
            if (!repo.IsComponentTypeRegistered<EpisodeTag>()) repo.RegisterComponent<EpisodeTag>();
            Ensure<EntityCreationRequest>(repo);
            Ensure<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo);
            Ensure<Fdp.Toolkit.Navigation.PlacementResponseBatch>(repo);
            var map = new NetworkEntityMap();
            var sys = new MacroExpansionSystem(Expander(Library()), map, new SequentialIdAllocator(), Owner);
            return (repo, map, sys);
        }

        /// <summary>
        /// ⭐ CE-4794 ③ (DESIGN_Time_Architecture.md §17.y; Scenario Entity Keys G2) — an inserted macro's instance GUID is keyed on the sim STEP, so it is the same when the run had 0 or 9 PAUSED frames before step 1
        /// (<c>SimulationTick</c> counts them; a verify run's count was wall-chosen). 🔴 Red-proof (compiles): the key back on <c>world.SimulationTick</c> ⇒ the two GUIDs differ ⇒ red.
        /// </summary>
        [Fact]
        public void CE4794_AnInsertedMacrosGuid_IsTheSame_WhateverTheNumberOfPausedFramesBeforeStep1()
        {
            Guid Insert(int pausedFrames)
            {
                var (repo, _, _) = CourseWorld();
                for (int i = 0; i < pausedFrames; i++) repo.Tick();                                       // paused kernel frames: SimulationTick moves, the sim step does not
                repo.SetSingleton(new Fdp.Core.GlobalTime { TotalTime = 3.0, DeltaTime = 1f / 60f, TimeScale = 1f, FrameNumber = 180 });
                var inserter = repo.CreateEntity();
                repo.AddComponent(inserter, new EntityGuid(new Guid("11111111-2222-3333-4444-555555555555")));
                Assert.Null(Hrot.AI.Behaviors.Brains.Objectives.Verbs.MacroInsertion.Request(repo, inserter, FireTeam, new WorldPoint(100, 100, 0), new Bearing(0f), "{}", out var guid));
                return guid;
            }
            Assert.Equal(Insert(0), Insert(9));
        }

        private static (EntityRepository Repo, Entity Instance, EntityCreationRequest Request, EntityCreationRequest[] Children) InsertAndExpand(EpisodeTag? episode)
        {
            var (repo, map, sys) = CourseWorld();
            var inserter = repo.CreateEntity();
            repo.AddComponent(inserter, new EntityGuid(Guid.NewGuid()));
            if (episode is { } ep) repo.AddComponent(inserter, ep);
            Assert.Null(Hrot.AI.Behaviors.Brains.Objectives.Verbs.MacroInsertion.Request(repo, inserter, FireTeam, new WorldPoint(100, 100, 0), new Bearing(0f), "{}", out _));
            repo.Bus.SwapBuffers();
            var request = Assert.Single(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());
            var (inst, children) = ExpandRequest(repo, map, sys, request);
            return (repo, inst, request, children);
        }

        /// <summary>The creation path in miniature: the instance entity is made FROM the request's creation components, then the expansion runs.</summary>
        private static (Entity Instance, EntityCreationRequest[] Children) ExpandRequest(EntityRepository repo, NetworkEntityMap map, MacroExpansionSystem sys, EntityCreationRequest request)
        {
            var inst = repo.CreateEntity();
            foreach (var c in request.InitialComponents!)
                switch (c)
                {
                    case EntityGuid g: repo.AddComponent(inst, g); break;
                    case SimTransform t: repo.AddComponent(inst, t); break;
                    case EntityInfo i: repo.AddComponent(inst, i); break;
                    case EpisodeTag t: repo.AddComponent(inst, t); break;
                    case MacroInstance mi: repo.SetManagedComponent(inst, mi); break;
                }
            repo.AddComponent(inst, new MacroExpansionStatus { State = MacroExpansionState.Expanding });
            repo.SetManagedComponent(inst, new MacroExpansionIntent());
            map.Register(500, inst);

            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            repo.Bus.PublishManaged(AnswerAll(ask, System.Numerics.Vector3.Zero));
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var children = ((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray();
            return (inst, children);
        }

        // ═══ ⭐ CE-4764 / CE-4765 (§40) — a COURSE episode: the handler's request IS the brain's request shape, at a RefKey place, tagged ═══

        private sealed class NoScenarios : Fdp.Toolkit.Orchestration.IScenarioLoader { public string? TryLoadScenarioJson(string scenarioId) => null; }

        private static (Hrot.CGF.Orchestration.Handlers.CgfEpisodeLoadHandler Handler, Fdp.Toolkit.Orchestration.ExecuteNodeOpIntent Intent) CourseHandler(
            EntityRepository repo, Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec spec)
        {
            var handler = Hrot.CGF.Orchestration.Handlers.EpisodeHandlers.For(
                new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Test.Scenario").Build(), new NoScenarios(), new StagingEntityExtractor(), new StubIdAllocator(900), repo, null)
                .OfType<Hrot.CGF.Orchestration.Handlers.CgfEpisodeLoadHandler>().Single();
            var intent = new Fdp.Toolkit.Orchestration.ExecuteNodeOpIntent
            {
                TransactionId = Guid.NewGuid(), TargetNodeId = (NodeId)0, Operation = Fdp.Toolkit.Orchestration.NodeOpType.StartEpisode, DomainPayload = spec,
            };
            return (handler, intent);
        }

        private static Entity PlaceAt(EntityRepository repo, string key, float x, float y, float headingDeg)
        {
            var place = repo.CreateEntity();
            repo.AddComponent(place, new RefKey { Value = key });
            repo.AddComponent(place, At(x, y, headingDeg));
            return place;
        }

        /// <summary>
        /// ⭐ EP-12 / EP-13 — StartEpisode of a COURSE at <c>Lane3</c>: the handler publishes ONE macro-instance request built by <c>MacroInstanceRequest.Build</c> (transient, the place's position, the macro and its args,
        /// a GUID derived from the episode id, the episode's tag in its creation components), and the expansion tags EVERY child with the episode.
        /// 🔴 Red-proofs: the tag dropped from the course request ⇒ red; the place's position not used (origin) ⇒ red.
        /// </summary>
        [Fact]
        public async System.Threading.Tasks.Task CourseEpisode_SpawnsTheMacroAtThePlace_Tagged()
        {
            var (repo, map, sys) = CourseWorld();
            PlaceAt(repo, "Lane3", 120f, 80f, 90f);
            var episode = EpisodeId.NewId();
            var spec = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(episode, null, FireTeam, "@Lane3", "{}", IsStart: true);
            Assert.Null(spec.Validate());
            var (handler, intent) = CourseHandler(repo, spec);

            await handler.PrepareAsync(intent, default);
            Assert.Empty(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());   // nothing before the commit
            handler.Commit(intent, repo);
            repo.Bus.SwapBuffers();
            var request = Assert.Single(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());

            Assert.True(request.IsTransient);
            Assert.Equal(FireTeam, One<MacroInstance>(request).Macro);
            Assert.Equal(new WorldPoint(120f, 80f, 0), One<SimTransform>(request).Position);                      // the PLACE's position …
            Assert.Equal(90f, Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.RotationToHeadingDeg(One<SimTransform>(request).Rotation), 1);   // … and heading
            Assert.Equal(episode, One<EpisodeTag>(request).EpisodeId);
            Assert.Equal(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive((Guid)episode, "episode-course:" + FireTeam), One<EntityGuid>(request).Value);   // derived from the episode id

            var (inst, children) = ExpandRequest(repo, map, sys, request);
            Assert.Equal(episode, repo.GetComponentRO<EpisodeTag>(inst).EpisodeId);
            Assert.NotEmpty(children);
            foreach (var child in children) Assert.Equal(episode, Assert.Single(child.InitialComponents!.OfType<EpisodeTag>()).EpisodeId);   // every expanded child
        }

        /// <summary>
        /// ⭐ CE-4776 (§43 OS-1) — the SITE travels on the tag: the course path sets <c>EpisodeTag.SiteNetworkId</c> from the resolved <c>At</c> entity's network id, and the expansion copies the WHOLE struct onto every
        /// child (a child's tag has the site too, so a <c>site</c> evaluation reads its own). A place with no network id ⇒ site 0. 🔴 Red-proof: the handler leaves the site out ⇒ red.
        /// </summary>
        [Fact]
        public async System.Threading.Tasks.Task EpisodeTag_CarriesTheSite()
        {
            var (repo, map, sys) = CourseWorld();
            var place = PlaceAt(repo, "Lane3", 120f, 80f, 90f);
            repo.AddComponent(place, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
            var episode = EpisodeId.NewId();
            var (handler, intent) = CourseHandler(repo, new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(episode, null, FireTeam, "@Lane3", "{}", IsStart: true));
            await handler.PrepareAsync(intent, default);
            handler.Commit(intent, repo);
            repo.Bus.SwapBuffers();
            var request = Assert.Single(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());
            Assert.Equal((episode, 4242), (One<EpisodeTag>(request).EpisodeId, One<EpisodeTag>(request).SiteNetworkId));
            var (inst, children) = ExpandRequest(repo, map, sys, request);
            Assert.Equal(4242, repo.GetComponentRO<EpisodeTag>(inst).SiteNetworkId);
            Assert.NotEmpty(children);
            foreach (var child in children) Assert.Equal((episode, 4242), (Assert.Single(child.InitialComponents!.OfType<EpisodeTag>()).EpisodeId, Assert.Single(child.InitialComponents!.OfType<EpisodeTag>()).SiteNetworkId));

            // a place with no network id: site 0 (no site)
            var (repo2, _, _) = CourseWorld();
            PlaceAt(repo2, "Lane3", 1f, 1f, 0f);
            var (h2, i2) = CourseHandler(repo2, new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(EpisodeId.NewId(), null, FireTeam, "@Lane3", "{}", IsStart: true));
            await h2.PrepareAsync(i2, default);
            h2.Commit(i2, repo2);
            repo2.Bus.SwapBuffers();
            Assert.Equal(0, One<EpisodeTag>(Assert.Single(((ISimulationView)repo2).ReadManagedEvents<EntityCreationRequest>().ToArray())).SiteNetworkId);
        }

        /// <summary>
        /// ⭐ CE-4744 (§44 L-2) — the COURSE START travels on the tag: the course path stamps <c>EpisodeTag.StartedAt</c> with the node's sim time, and the expansion copies the whole struct onto every child (a member instance made later still
        /// reads the course's own start). 🔴 Red-proof: the handler leaves <c>StartedAt</c> out ⇒ 0 ⇒ red.
        /// </summary>
        [Fact]
        public async System.Threading.Tasks.Task EpisodeTag_CarriesTheCourseStart()
        {
            var (repo, map, sys) = CourseWorld();
            PlaceAt(repo, "Lane3", 120f, 80f, 90f);
            repo.SetSingleton(new GlobalTime { TotalTime = 7.5 });
            var episode = EpisodeId.NewId();
            var (handler, intent) = CourseHandler(repo, new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(episode, null, FireTeam, "@Lane3", "{}", IsStart: true));
            await handler.PrepareAsync(intent, default);
            handler.Commit(intent, repo);
            repo.Bus.SwapBuffers();
            var request = Assert.Single(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());
            Assert.Equal(7.5, One<EpisodeTag>(request).StartedAt, 3);
            var (inst, children) = ExpandRequest(repo, map, sys, request);
            Assert.Equal(7.5, repo.GetComponentRO<EpisodeTag>(inst).StartedAt, 3);
            Assert.NotEmpty(children);
            foreach (var child in children) Assert.Equal(7.5, Assert.Single(child.InitialComponents!.OfType<EpisodeTag>()).StartedAt, 3);
        }

        /// <summary>⭐ EP-12 — a place this node does not hold ⇒ NOT participating: nothing is published (and the reason is in the log).</summary>
        [Fact]
        public async System.Threading.Tasks.Task CourseEpisode_UnknownPlace_NotParticipating()
        {
            var (repo, _, _) = CourseWorld();
            PlaceAt(repo, "Lane3", 120f, 80f, 0f);
            var (handler, intent) = CourseHandler(repo, new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(EpisodeId.NewId(), null, FireTeam, "@Nowhere", "{}", IsStart: true));

            await handler.PrepareAsync(intent, default);
            handler.Commit(intent, repo);
            repo.Bus.SwapBuffers();
            Assert.Empty(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());
        }

        /// <summary>⭐ EP-13 — the brain path's request is BYTE-IDENTICAL to what <c>MacroInsertion.Request</c> built before the builder was extracted: the same components in the same order with the same values
        /// (the transient ScenarioMacro request; the GUID from the inserter + the tick; the inserter's tag appended last). The expected request is the OLD inline body, written out.</summary>
        [Fact]
        public void MacroInsertion_SameRequestAsBefore()
        {
            foreach (bool tagged in new[] { false, true })
            {
                var (repo, _, _) = CourseWorld();
                var inserter = repo.CreateEntity();
                var inserterGuid = Guid.Parse("aaaaaaaa-0000-4000-8000-000000000001");
                repo.AddComponent(inserter, new EntityGuid(inserterGuid));
                var tag = new EpisodeTag { EpisodeId = EpisodeId.NewId() };
                if (tagged) repo.AddComponent(inserter, tag);
                var at = new WorldPoint(33f, 44f, 5f);
                Assert.Null(Hrot.AI.Behaviors.Brains.Objectives.Verbs.MacroInsertion.Request(repo, inserter, FireTeam, at, new Bearing(30f), "{\"k\":1}", out var guid, salt: "m7"));
                repo.Bus.SwapBuffers();
                var actual = Assert.Single(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray());

                // the old body, verbatim
                var rotation = Fdp.Modules.Geographic.Systems.SimTransformBridgeSystem.WithHeadingDeg(System.Numerics.Quaternion.Identity, 30f);
                var expected = new List<object>
                {
                    new SimTransform { Position = at, Rotation = rotation },
                    new EntityInfo { Name = FireTeam },
                    new EntityGuid(EntityGuidDerivation.Derive(inserterGuid, $"insert:{inserter.Index}:{repo.SimulationTick}:m7")),
                    new MacroInstance { Macro = FireTeam, ArgsJson = "{\"k\":1}" },
                };
                if (tagged) expected.Add(tag);

                Assert.Equal(guid, ((EntityGuid)expected[2]).Value);
                Assert.Equal(expected.Select(c => c.GetType()).ToArray(), actual.InitialComponents!.Select(c => c.GetType()).ToArray());
                for (int i = 0; i < expected.Count; i++) Assert.Equal(expected[i], actual.InitialComponents![i]);
                Assert.True(actual.IsTransient);
                Assert.Equal((TkbTypeId)Hrot.Map.Common.TkbEntityTypes.ScenarioMacro, actual.TkbType);
                Assert.Equal(Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor, actual.OwnerAppInstanceId);
                Assert.Equal(ReliableInitType.None, actual.InitType);
            }
        }

        /// <summary>⭐ EP-14 — the validation: a scenario OR a course at a place, never both, never neither; a stop needs only the id.
        /// 🔴 Red-proof: the course arm dropping its <c>At</c> requirement ⇒ red.</summary>
        [Fact]
        public void EpisodeSpec_Validate()
        {
            var id = EpisodeId.NewId();
            Assert.Null(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, "s1", null, null, null, true).Validate());                                  // a scenario episode
            Assert.Null(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, FireTeam, "Lane3", "{}", true).Validate());                          // a course episode
            Assert.NotNull(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, FireTeam, null, null, true).Validate());                          // a course with no place
            Assert.NotNull(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, "s1", FireTeam, "Lane3", null, true).Validate());                       // both
            Assert.NotNull(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, null, null, null, true).Validate());                              // neither
            Assert.NotNull(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(default, "s1", null, null, null, true).Validate());                         // no id
            Assert.Null(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, null, null, null, false).Validate());                                // a stop: only the id
            Assert.True(new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(id, null, FireTeam, "Lane3", null, true).IsCourse);
        }

        /// <summary>⭐ EP-11 — the DTOs keep their JSON names and add Course / At / Args as optional: an OLD scenario-episode message still reads (and one is written byte-identical),
        /// and a course spec survives the wire both ways.</summary>
        [Fact]
        public void EpisodeSpec_JsonRoundTrip_OldMessageReads()
        {
            var opts = Hrot.Network.Orchestration.OrchestrationJsonOptions.Default;
            var id = Guid.Parse("11111111-2222-3333-4444-555555555555");
            const string old = "{\"IsStart\":true,\"EpisodeId\":\"11111111-2222-3333-4444-555555555555\",\"ScenarioId\":\"scn1\"}";
            var dto = System.Text.Json.JsonSerializer.Deserialize<Hrot.Network.Orchestration.ManageEpisodePayloadDto>(old, opts)!;
            var spec = dto.ToSpec();
            Assert.Equal((EpisodeId)id, spec.EpisodeId); Assert.Equal("scn1", spec.ScenarioId); Assert.True(spec.IsStart);
            Assert.Null(spec.Course); Assert.Null(spec.At); Assert.Null(spec.ArgsJson);
            Assert.Equal(old, System.Text.Json.JsonSerializer.Serialize(Hrot.Network.Orchestration.ManageEpisodePayloadDto.From(spec), opts));   // written as before: no new keys

            var course = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec((EpisodeId)id, null, FireTeam, "Lane3", "{\"n\":2}", true);
            var json = System.Text.Json.JsonSerializer.Serialize(Hrot.Network.Orchestration.NodeEpisodePayloadDto.From(course), opts);
            Assert.Equal(course, System.Text.Json.JsonSerializer.Deserialize<Hrot.Network.Orchestration.NodeEpisodePayloadDto>(json, opts)!.ToSpec());
            // ⭐ CE-4766 — Keep rides the same way: absent ⇒ false (and not written), present ⇒ read back
            var keep = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec((EpisodeId)id, null, null, null, null, IsStart: false, Keep: true);
            string keepJson = System.Text.Json.JsonSerializer.Serialize(Hrot.Network.Orchestration.ManageEpisodePayloadDto.From(keep), opts);
            Assert.Contains("\"Keep\":true", keepJson);
            Assert.Equal(keep, System.Text.Json.JsonSerializer.Deserialize<Hrot.Network.Orchestration.ManageEpisodePayloadDto>(keepJson, opts)!.ToSpec());
            Assert.DoesNotContain("Keep", System.Text.Json.JsonSerializer.Serialize(Hrot.Network.Orchestration.ManageEpisodePayloadDto.From(keep with { Keep = false }), opts));
        }

        /// <summary>
        /// ⭐ EP-1 / EP-2 — an inserter carrying <see cref="EpisodeTag"/> <c>e</c> inserts a macro: the INSTANCE's creation components carry <c>e</c> (EP-1), and every entity the
        /// instance expands into is created WITH <c>e</c> in its creation components (EP-2) — never Added afterwards — so the episode recorder and <c>PhaseOf</c> see them from tick
        /// one. The expansion runs in <c>MacroExpansionSystem</c> (<c>SystemPhase.Input</c>, serial); the tag is read from the instance's own entity and travels in the requests.
        /// 🔴 Red-proofs: EP-1 dropped (the instance untagged) ⇒ red; EP-2 dropped (the children untagged) ⇒ red.
        /// </summary>
        [Fact]
        public void InsertedMacro_CarriesTheEpisode()
        {
            var e = new EpisodeTag { EpisodeId = EpisodeId.NewId() };
            var (repo, inst, request, children) = InsertAndExpand(e);

            Assert.Equal(e.EpisodeId, One<EpisodeTag>(request).EpisodeId);                 // EP-1: in the instance's creation components
            Assert.True(repo.HasComponent<EpisodeTag>(inst));
            Assert.Equal(e.EpisodeId, repo.GetComponentRO<EpisodeTag>(inst).EpisodeId);

            Assert.NotEmpty(children);
            foreach (var child in children)                                                 // EP-2: every expanded entity, with its final value from creation
            {
                var tags = child.InitialComponents!.OfType<EpisodeTag>().ToArray();
                Assert.Equal(e.EpisodeId, Assert.Single(tags).EpisodeId);
            }
        }

        /// <summary>⭐ EP-3 — an inserter WITHOUT an episode inserts exactly as before: no tag on the instance, none on any child, the same component types as a plain expansion.</summary>
        [Fact]
        public void InsertedMacro_WithoutAnEpisode_Unchanged()
        {
            var (repo, inst, request, children) = InsertAndExpand(null);

            Assert.DoesNotContain(request.InitialComponents!, c => c is EpisodeTag);
            Assert.Equal(new[] { "SimTransform", "EntityInfo", "EntityGuid", "MacroInstance" }, request.InitialComponents!.Select(c => c.GetType().Name).ToArray());
            Assert.False(repo.HasComponent<EpisodeTag>(inst));
            Assert.NotEmpty(children);
            Assert.All(children, child => Assert.DoesNotContain(child.InitialComponents!, c => c is EpisodeTag));

            // the children's component types are exactly a plain expansion's
            var plain = Expand(Expander(Library()), FireTeam, Guid.NewGuid(), At(100, 100, 0));
            Assert.Equal(plain.Children.Select(c => string.Join(",", c.InitialComponents!.Select(x => x.GetType().Name).OrderBy(x => x, StringComparer.Ordinal))).OrderBy(x => x, StringComparer.Ordinal),
                         children.Select(c => string.Join(",", c.InitialComponents!.Select(x => x.GetType().Name).OrderBy(x => x, StringComparer.Ordinal))).OrderBy(x => x, StringComparer.Ordinal));
        }

        /// <summary>⭐ N-9 (CE-4471) — the placement answer moves the children by building NEW requests: the published children stand where the
        /// solver put them, and the PARKED requests (held by the managed <c>MacroExpansionIntent</c>, which snapshots and the presentation world
        /// share by reference) are left exactly as they were. 🔴 Red-proof: write the placed position into the parked request's own list ⇒ the
        /// parked position moves too ⇒ red.</summary>
        [Fact]
        public void N9_ThePlacementAnswer_BuildsNewRequests_TheParkedOnesAreNeverChanged()
        {
            var (repo, sys, inst, map) = ExpandingWorldWithMap(FireTeam, null);
            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            var parked = ((ISimulationView)repo).GetManagedComponentRO<MacroExpansionIntent>(inst).Parked!;
            var before = parked.Select(r => r.InitialComponents!.OfType<SimTransform>().Single().Position.X).ToArray();
            repo.Bus.PublishManaged(AnswerAll(ask, new System.Numerics.Vector3(10f, 0f, 0f)));
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var published = ((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray();
            Assert.Equal(parked.Count, published.Length);
            Assert.Equal(before, parked.Select(r => r.InitialComponents!.OfType<SimTransform>().Single().Position.X).ToArray());   // untouched
            for (int i = 0; i < published.Length; i++)
            {
                Assert.NotSame(parked[i].InitialComponents, published[i].InitialComponents);
                Assert.Equal(before[i] + 10f, published[i].InitialComponents!.OfType<SimTransform>().Single().Position.X, precision: 3);   // moved
            }
        }

        /// <summary>⭐ Macros debt A6 (SR-180: "the layer comes from the child's template mobility") — a child whose FILE carries no DIS type
        /// (0 ⇒ it used to be guessed infantry) is placed on the layer its TKB TEMPLATE states: a wheeled template ⇒ the vehicle layer, its
        /// radius half the larger footprint side; a pedestrian one ⇒ infantry; no template ⇒ the DIS guess. 🔴 Red-proof: ignore the template ⇒
        /// the vehicle child lands on the infantry layer.</summary>
        [Fact]
        public void A6_AVehicleChild_IsPlacedOnTheVehicleLayer_FromItsTemplate()
        {
            const long Truck = 7701, Man = 7702;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var truck = new Fdp.Interfaces.TkbTemplate("Truck", Truck);
            truck.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            truck.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleParametersDto { Length = 7f, Width = 2.5f });
            db.Register(truck);
            var man = new Fdp.Interfaces.TkbTemplate("Man", Man);
            man.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian });
            db.Register(man);

            var sys = new MacroExpansionSystem(null, new NetworkEntityMap(), new SequentialIdAllocator(), Owner, db);
            EntityCreationRequest Child(long tkb) => new()
            {
                TkbType = (TkbTypeId)tkb, DisType = 0,   // ⚠ no DIS type in the file — what used to make every child "infantry"
                InitialComponents = new List<object> { At(10, 10, 0) },
            };
            var ask = MacroExpansionSystem.BuildPlacement(new[] { Child(Truck), Child(Man), Child(9999) }, 30f, null, sys.LayerOf)!;

            Assert.Equal((Fdp.Toolkit.Navigation.PlacementLayer.Vehicle, 3.5f), (ask.Slots[0].Layer, ask.Slots[0].Radius));
            Assert.Equal(Fdp.Toolkit.Navigation.PlacementLayer.Infantry, ask.Slots[1].Layer);
            Assert.Equal(Fdp.Toolkit.Navigation.PlacementLayer.Infantry, ask.Slots[2].Layer);   // no template ⇒ the DIS guess (0 ⇒ infantry)

            // ⭐ CE-13450 — a station post (at its building's bay) and an area stay where authored. 🔴 Red-proof: LayerOf's station clause removed.
            const long Post = 7703;
            var post = new Fdp.Interfaces.TkbTemplate("Post", Post);
            post.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto());
            db.Register(post);
            var area = Child(Man);
            area.InitialComponents!.Add(new Hrot.Map.Common.Components.EditablePolyline());
            var sites = MacroExpansionSystem.BuildPlacement(new[] { Child(Post), area, Child(Man) }, 30f, null, sys.LayerOf)!;
            Assert.Equal(2, Assert.Single(sites.Slots).Key);
        }

        /// <summary>⭐ Macros debt A4 (SR-150) — after a RESTORE the transient baseline is gone; it is rebuilt from the instance as it stands, so the
        /// next args edit still reconciles (here: <c>side</c> → every man's <c>ForceId</c>). 🔴 Red-proof: skip the rebuild ⇒ the men keep Hostile.</summary>
        [Fact]
        public void A4_AfterARestore_AnArgsEdit_StillReconciles()
        {
            var (repo, sys, inst, men) = ExpandedTeam();
            repo.RemoveComponent<MacroExpandedWith>(inst);                                       // what a restore leaves (the baseline is transient)

            sys.Execute(repo, 0f);
            Assert.True(repo.HasManagedComponent<MacroExpandedWith>(inst));                     // rebuilt from the instance as it stands

            repo.SetManagedComponent(inst, new MacroInstance { Macro = FireTeam, ArgsJson = """{"side": "Friend"}""" });   // an edit: a NEW record
            sys.Execute(repo, 0f);

            Assert.All(men.Values, m => Assert.Equal("Friend", repo.GetComponentRO<EntityInfo>(m).ForceId.ToString()));
        }

        /// <summary>
        /// ⭐⭐ CE-4326 P2 (📄 docs/UX/DESIGN_Scenario_Presets.md §9a.3) — a param bound into a component OTHER than the transform and the identity (here
        /// <c>Health.Max</c>, standing in for a behaviour's args) reaches the KEPT men when the instance's args change — what a Preview's preset does to a
        /// macro in place. Only what the args changed is applied: a component the old args made the same (<c>TkbIdentity</c>) is not written.
        /// 🔴 Red-proof (compiles): <c>ArgsChanged</c> returning false ⇒ the men keep 100 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4326_P2_AnArgBoundIntoAKeptChildsComponent_ReachesIt_AndNothingElseIsWritten()
        {
            const string HpTeam = "test/hp-team";
            var file = JsonNode.Parse(FireTeamJson())!.AsObject();
            ((JsonArray)file["header"]!["Params"]!).Add(new JsonObject { ["Name"] = "hp", ["TypeId"] = "float", ["Default"] = 100 });
            foreach (var (_, man) in file["entities"]!.AsObject())
                man!["ParamBindings"]!["Bindings"]!["Health.Max"] = "hp";
            var lib = Library((HpTeam, file.ToJsonString()));

            var (repo, sys, inst, men) = ExpandedTeam(HpTeam, lib);
            Assert.All(men.Values, m => Assert.False(repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(m)));   // the miniature creation made them bare

            repo.SetManagedComponent(inst, new MacroInstance { Macro = HpTeam, ArgsJson = """{"hp": 250}""" });   // the preset's args: a NEW record
            sys.Execute(repo, 0f);

            Assert.All(men.Values, m => Assert.Equal(250f, repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(m).Max));
            Assert.All(men.Values, m => Assert.False(repo.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(m)));   // unchanged by the args ⇒ not written
        }

        /// <summary>⭐⭐ CE-3944 — the GROUND moving under an instance (a blast's crater lowers its marker 0.7 m) is not the author moving it: no
        /// re-placement and no reconcile (which re-hosted a runtime-inserted car bomb's waiting Emergency call, so it never fired). A drag on the ground
        /// plane still re-places (A3, below). 🔴 Red-proof (compiles): <c>SameAnchor</c> comparing Z again ⇒ a placement request is published ⇒ red.</summary>
        [Fact]
        public void CE3944_TheGroundSinkingUnderAnInstance_DoesNotRePlaceIt()
        {
            var (repo, sys, inst, men) = ExpandedTeam();
            var sunk = repo.GetComponentRO<SimTransform>(inst);
            sunk.Position = new WorldPoint(sunk.Position.X, sunk.Position.Y, sunk.Position.Z - 0.7f);
            repo.SetComponent(inst, sunk);
            Assert.Empty(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
        }

        /// <summary>⭐ Macros debt A3 (SR-157 / SR-180) — MOVING an instance re-runs placement for its children: one request, every slot naming
        /// the man it moves (so his old spot is not an obstacle), and the men stand where the solver said. 🔴 Red-proof: apply the moved transform
        /// without asking ⇒ no request is published.</summary>
        [Fact]
        public void A3_MovingAnInstance_RePlacesItsMen_ThroughTheSolver()
        {
            var (repo, sys, inst, men) = ExpandedTeam();
            var before = men.ToDictionary(kv => kv.Key, kv => repo.GetComponentRO<SimTransform>(kv.Value).Position);

            var moved = repo.GetComponentRO<SimTransform>(inst);
            moved.Position = new WorldPoint(moved.Position.X + 50, moved.Position.Y, 0);
            repo.SetComponent(inst, moved);

            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            Assert.Equal(4, ask.Slots.Count);
            Assert.All(ask.Slots, s => Assert.NotEqual(0, s.Self));                    // each slot moves an existing man
            Assert.All(men.Values, m => Assert.Equal(before[repo.GetComponentRO<EntityGuid>(m).Value], repo.GetComponentRO<SimTransform>(m).Position));   // nothing moved yet

            repo.Bus.PublishManaged(AnswerAll(ask, new System.Numerics.Vector3(0, 3, 0)));
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);

            foreach (var (g, m) in men)
            {
                var p = repo.GetComponentRO<SimTransform>(m).Position;
                Assert.Equal(before[g].X + 50, p.X, 3);
                Assert.Equal(before[g].Y + 3, p.Y, 3);                                  // where the SOLVER said, not just the relocated point
            }
            Assert.Equal(MacroExpansionState.Done, repo.GetComponentRO<MacroExpansionStatus>(inst).State);
        }

        /// <summary>⭐ A3, found LIVE — under SPLIT AUTHORITY the men's body belongs to the simulation node, so the instance's node must ASK the
        /// owner (the engine's one attribute-request route), never write its replica: 📌 live, "4 kept" and the men never moved. 🔴 Red-proof:
        /// write the transform locally regardless of ownership ⇒ no request, and the replica is written.</summary>
        [Fact]
        public void A3_UnderSplitAuthority_TheMovedMen_AreRequestedFromTheirOwner_NotWrittenHere()
        {
            var (repo, sys, inst, men) = ExpandedTeam();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkAuthority>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
            if (!repo.Bus.IsRegisteredManaged<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>())
                repo.Bus.RegisterManaged<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>();
            foreach (var m in men.Values)
            {
                repo.AddComponent(m, new Fdp.Toolkit.Replication.Components.NetworkAuthority { PrimaryOwnerId = 400, LocalNodeId = (Fdp.Core.NodeId)400 });
                repo.SetAuthority(m, ComponentType<SimTransform>.ID, false);   // the body is the simulation node's
            }
            var before = men.ToDictionary(kv => kv.Key, kv => repo.GetComponentRO<SimTransform>(kv.Value).Position);
            var moved = repo.GetComponentRO<SimTransform>(inst);
            moved.Position = new WorldPoint(moved.Position.X + 50, moved.Position.Y, 0);
            repo.SetComponent(inst, moved);

            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            repo.Bus.PublishManaged(AnswerAll(ask, System.Numerics.Vector3.Zero));
            repo.Bus.SwapBuffers();
            var asked = Frame<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>(repo, sys);

            Assert.Equal(4, asked.Length);
            foreach (var (g, m) in men)
            {
                Assert.Equal(before[g], repo.GetComponentRO<SimTransform>(m).Position);   // the replica is not written
                int id = repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(m).Value;
                var cmd = Assert.Single(asked, c => c.NetworkId == id);
                Assert.Contains($"\"X\":{(before[g].X + 50).ToString(System.Globalization.CultureInfo.InvariantCulture)}", cmd.AttributePatchJson);
                Assert.Contains("\"Heading\":", cmd.AttributePatchJson);
            }
        }

        /// <summary>⭐ A3 — a failed RE-placement fails loudly and leaves the old placement.</summary>
        [Fact]
        public void A3_AFailedRePlacement_IsLoud_AndLeavesTheOldPlacement()
        {
            var (repo, sys, inst, men) = ExpandedTeam();
            var before = men.ToDictionary(kv => kv.Key, kv => repo.GetComponentRO<SimTransform>(kv.Value).Position);
            var moved = repo.GetComponentRO<SimTransform>(inst);
            moved.Position = new WorldPoint(moved.Position.X + 50, moved.Position.Y, 0);
            repo.SetComponent(inst, moved);

            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            repo.Bus.PublishManaged(AnswerAll(ask, System.Numerics.Vector3.Zero, Fdp.Toolkit.Navigation.PlacementOutcome.Failed));
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);

            foreach (var (g, m) in men) Assert.Equal(before[g], repo.GetComponentRO<SimTransform>(m).Position);
            var status = repo.GetComponentRO<MacroExpansionStatus>(inst);
            Assert.Equal(MacroExpansionState.Failed, status.State);
            Assert.Contains("old placement kept", status.Reason.ToString());
        }

        [Fact]
        public void Placement_IsAskedOnce_ChildrenWait_ThenStandWhereTheSolverSaid()
        {
            var (repo, sys, inst) = ExpandingWorld();

            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));
            Assert.Equal(4, ask.Slots.Count);                                           // SR-185: one batch for the tree
            Assert.Equal(ScenarioHeader.DefaultMaxShift, ask.MaxShift);
            Assert.Empty(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>());   // nothing created before the answer

            var answer = new Fdp.Toolkit.Navigation.PlacementResponseBatch { RequestId = ask.RequestId, SourceNodeId = Owner };
            foreach (var slot in ask.Slots)
                answer.Answers.Add(new Fdp.Toolkit.Navigation.PlacementAnswer
                {
                    Key = slot.Key, Outcome = Fdp.Toolkit.Navigation.PlacementOutcome.Shifted, Point = slot.Point + new System.Numerics.Vector3(7, 0, 0),
                });
            repo.Bus.PublishManaged(answer);
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var made = ((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>().ToArray();
            Assert.Equal(4, made.Length);
            var wanted = ask.Slots.Select(s => s.Point.X + 7).OrderBy(x => x).ToArray();
            Assert.Equal(wanted, made.Select(c => One<SimTransform>(c).Position.X).OrderBy(x => x).ToArray());
            Assert.True(((ISimulationView)repo).GetManagedComponentRO<MacroExpansionIntent>(inst)!.Published);
        }

        [Fact]
        public void Placement_OneFailedSlot_FailsTheWholeExpansion_NamingTheMan_AndCreatesNothing()
        {
            var (repo, sys, inst) = ExpandingWorld();
            var ask = Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));

            var answer = new Fdp.Toolkit.Navigation.PlacementResponseBatch { RequestId = ask.RequestId, SourceNodeId = Owner };
            foreach (var slot in ask.Slots)
                answer.Answers.Add(new Fdp.Toolkit.Navigation.PlacementAnswer
                {
                    Key = slot.Key, Point = slot.Point, Reason = "no walkable ground within 30 m",
                    Outcome = slot.Key == ask.Slots[^1].Key ? Fdp.Toolkit.Navigation.PlacementOutcome.Failed : Fdp.Toolkit.Navigation.PlacementOutcome.Exact,
                });
            repo.Bus.PublishManaged(answer);
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            Assert.Empty(((ISimulationView)repo).ReadManagedEvents<EntityCreationRequest>());   // SR-183: all or nothing
            var status = repo.GetComponentRO<MacroExpansionStatus>(inst);
            Assert.Equal(MacroExpansionState.Failed, status.State);
            Assert.Contains("no walkable ground", status.Reason.ToString());
            Assert.False(repo.HasManagedComponent<MacroExpansionIntent>(inst));
        }

        [Fact]
        public void Placement_NoSolverAnswers_PlacesOnThisNode_AndSaysSo()
        {
            var (repo, sys, inst) = ExpandingWorld();
            Assert.Single(Frame<Fdp.Toolkit.Navigation.PlacementRequestBatch>(repo, sys));

            EntityCreationRequest[] made = Array.Empty<EntityCreationRequest>();
            for (int i = 0; i <= MacroExpansionSystem.PlacementWaitFrames && made.Length == 0; i++)
                made = Frame<EntityCreationRequest>(repo, sys);

            Assert.Equal(4, made.Length);                                                       // E-6: the load is not stuck
            Assert.Contains("placed unchecked", repo.GetComponentRO<MacroExpansionStatus>(inst).Reason.ToString());
        }

        /// <summary>⭐ Macros S3b B3 (SR-99) — the counter-attack DIRECTOR is a macro (no director entity): the real
        /// <c>macros/control/counter-attack</c> prepared with two different <c>delay</c> args (the ONE routine the expander uses) gives its trigger each
        /// scenario's own fire time through the <c>ParamBindings</c> path into the trigger's params JSON; no args ⇒ the declared default.
        /// 🔴 Red-proof: drop the binding from the file ⇒ every fire time is the authored 60.</summary>
        [Fact]
        public void B3_TheDirectorMacro_UsedTwice_WithDifferentParams()
        {
            string file = File.ReadAllText(Path.Combine(TestRepo.Root, "macros", "control", "counter-attack", "scenario.json"));
            double FireTime(string args)
            {
                var dom = (JsonObject)JsonNode.Parse(file)!;
                ScenarioParams.Prepare(dom, ScenarioHeaderJson.Read(dom), args, null, "macro 'control/counter-attack'", 0, Guid.NewGuid());
                var trig = (JsonObject)((JsonObject)dom["entities"]!).Single().Value!;
                var p = JsonNode.Parse(Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(trig["Behavior"]!["Params"])!)!;
                Assert.Equal("Trigger", trig["Behavior"]!["Name"]!.GetValue<string>());
                return p["when"]!["fromSeconds"]!.GetValue<double>();
            }
            Assert.Equal(4, FireTime("""{"delay": 4}"""));
            Assert.Equal(9, FireTime("""{"delay": 9}"""));
            Assert.Equal(60, FireTime(""));
        }

        private sealed class OutsideScope : IRefScope
        {
            public string Describe => "outside";
            public bool TryResolve(in RefSpec spec, out EntityRef entity)
            { entity = spec.KeyText == "Evaluation" ? new EntityRef(77) : spec.KeyText == "Exercise" ? new EntityRef(78) : EntityRef.None; return !entity.IsNone; }
            public bool TryPositionOf(EntityRef entity, out WorldPoint position) { position = default; return false; }
        }

        /// <summary>⭐ S4 ① live gate — the SHIPPED <c>macros/evaluation/selection-mean</c> through the REAL expander + <see cref="FileMacroLibrary"/> with the args
        /// <c>MemberEvaluation</c> passes: the behaviour's params read the given title / group / by / key (strings: bound through <c>ParamBindings</c> — a
        /// <c>"^title"</c> string leaf is NOT bound by the walker, it stayed the literal text live) and the scope / parent links resolve.
        /// 🔴 Red-proof: drop the file's ParamBindings (a temp copy) ⇒ the title stays the declared default.</summary>
        [Fact]
        public void TheShippedSelectionMean_ExpandsThroughTheRealExpander_WithItsStringsAndLinksBound()
        {
            const string Args = """{"by": "standard", "key": "No fratricide", "scope": "@Evaluation", "parent": "@Exercise", "title": "Mean of No fratricide", "group": "Standards"}""";
            var registry = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            Hrot.CGF.Configuration.CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var serializer = Hrot.SimHost.Serializers.HrotScenarioSerializerFactory.Build(registry, null, UnknownComponentPolicy.WarnAndSkip);
            var expander = new MacroExpander(new FileMacroLibrary(TestRepo.Root), new StagingEntityExtractor(), serializer,
                                          Hrot.CGF.Configuration.CgfBehaviorSetup.CreateBehaviorRemapper(registry));

            var r = expander.Expand(new MacroInstance { Macro = "evaluation/selection-mean", ArgsJson = Args }, 500, Guid.NewGuid(), Owner, At(0, 0, 0),
                                    new OutsideScope(), new SequentialIdAllocator());
            Assert.True(r.Ok, r.Failure);
            var child = Assert.Single(r.Children);
            var p = ParamsOf(child);

            Assert.Equal("Mean of No fratricide", (string)p["common"]!["title"]!);
            Assert.Equal("Standards", (string)p["common"]!["group"]!);
            Assert.Equal("standard", (string)p["by"]!);
            Assert.Equal("No fratricide", (string)p["key"]!);
            var typed = System.Text.Json.JsonSerializer.Deserialize<Hrot.Map.Definitions.Behavior.SelectionMeanParamsJsonDto>(p.ToJsonString(), Fdp.Toolkit.Behavior.BehaviorParams.JsonOptions);
            Assert.Equal(77, typed.Scope.Ref.NetworkId);
            Assert.Equal(78, typed.Common.Parent.Ref.NetworkId);
        }

        // ═══════════ ⭐ CE-4769 (DESIGN_Scenario_Macros §18) — a macro's trigger STEP args are rebased per instance ═══════════

        private static (MacroExpander Expander, Fdp.Toolkit.Behavior.BehaviorRegistry Registry, Fdp.Toolkit.Behavior.ScenarioBehaviorRemapper Remapper, Fdp.Toolkit.Scenario.ScenarioSerializer Serializer) RealParts()
        {
            var registry = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            Hrot.CGF.Configuration.CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var serializer = Hrot.SimHost.Serializers.HrotScenarioSerializerFactory.Build(registry, null, UnknownComponentPolicy.WarnAndSkip);
            var remapper = Hrot.CGF.Configuration.CgfBehaviorSetup.CreateBehaviorRemapper(registry);
            return (new MacroExpander(new FileMacroLibrary(TestRepo.Root), new StagingEntityExtractor(), serializer, remapper), registry, remapper, serializer);
        }

        /// <summary>The first step's <c>args</c> of the trigger titled <paramref name="title"/> among <paramref name="children"/> (its params blob).</summary>
        private static JsonObject StepArgs(IEnumerable<EntityCreationRequest> children, string title, int step = 0)
        {
            foreach (var c in children)
            {
                var slot = c.InitialComponents!.OfType<Fdp.Toolkit.Behavior.Components.UnitIntent>().FirstOrDefault()?.Behavior;
                if (slot?.Name != "Trigger") continue;
                var p = JsonNode.Parse(slot.Params)!;
                if (p["common"]?["title"]?.GetValue<string>() == title) return (JsonObject)p["do"]![step]!["args"]!;
            }
            throw new Xunit.Sdk.XunitException($"no trigger titled '{title}'");
        }

        private static Guid Local(int n) => Guid.Parse($"f2100000-0000-4000-8000-{n:000000000000}");

        /// <summary>
        /// ⭐ CE-4769 ① — TWO instances of the shipped <c>evaluation/navigation-level2</c>: each instance's <c>Checkpoint 2 opens</c> step names ITS OWN checkpoint 2 (the child GUID derived from ITS instance, SR-167), never the first
        /// instance's; the two differ. 🔴 Red-proof: <c>EntersRunTimeArgs = false</c> on <c>SliceRefRebase</c> ⇒ the step keeps the authored <c>@Checkpoint2</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE4769_TwoInstancesOfNavigationLevel2_EachStepNamesItsOwnCheckpoint()
        {
            var x = RealParts().Expander;
            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            var ra = x.Expand(new MacroInstance { Macro = "evaluation/navigation-level2/Default", ArgsJson = "{}" }, 500, a, Owner, At(200, 300, 0), null, new SequentialIdAllocator());
            var rb = x.Expand(new MacroInstance { Macro = "evaluation/navigation-level2/Default", ArgsJson = "{}" }, 501, b, Owner, At(300, 300, 0), null, new SequentialIdAllocator());
            Assert.True(ra.Ok, ra.Failure); Assert.True(rb.Ok, rb.Failure);
            string ta = StepArgs(ra.Children, "Checkpoint 2 opens")["target"]!.GetValue<string>();
            string tb = StepArgs(rb.Children, "Checkpoint 2 opens")["target"]!.GetValue<string>();
            Assert.Equal(SliceExpander.ChildGuid(a, "macro:", Local(4)), Guid.Parse(ta));
            Assert.Equal(SliceExpander.ChildGuid(b, "macro:", Local(4)), Guid.Parse(tb));
            Assert.NotEqual(ta, tb);
            // and it IS a child of its own instance (the entity the step will find at run time)
            Assert.Contains(ra.Children, c => One<EntityGuid>(c).Value == Guid.Parse(ta));
        }

        /// <summary>⭐ CE-4769 ② — an OUTSIDE key stays a key (the world resolves it at run time): <c>control/counter-attack</c>'s <c>InsertMacro.at</c> is still <c>@CounterAttackFrom</c>.</summary>
        [Fact]
        public void CE4769_AnOutsideKey_StaysAKey()
        {
            var r = RealParts().Expander.Expand(new MacroInstance { Macro = "control/counter-attack", ArgsJson = "{}" }, 502, Guid.NewGuid(), Owner, At(0, 0, 0), null, new SequentialIdAllocator());
            Assert.True(r.Ok, r.Failure);
            Assert.Equal("@CounterAttackFrom", StepArgs(r.Children, "Counter-attack")["at"]!.GetValue<string>());
        }

        /// <summary>⭐ CE-4769 ③ — a PASTE slice (<c>LocalKeys: false</c>) rebases a slice-local GUID to its own copy and keeps a key (K-2). The same slice as the macro's, its <c>@Checkpoint2</c> written once as a key, once as the file GUID.</summary>
        [Fact]
        public void CE4769_APasteSlice_RebasesAGuid_AndKeepsAKey()
        {
            var parts = RealParts();
            string file = File.ReadAllText(Path.Combine(TestRepo.Root, "macros", "evaluation", "navigation-level2", "Default", "scenario.json"));
            var slice = new SliceExpander(new StagingEntityExtractor(), parts.Serializer, parts.Remapper);
            Guid root = Guid.NewGuid();
            List<EntityCreationRequest> Run(string json)
            {
                var into = new List<EntityCreationRequest>();
                slice.Expand(json, null, new SequentialIdAllocator(), new SliceExpander.Options(root, "copy:", (int)Owner, Transient: false, BeforeResolve: null, LocalKeys: false), into);
                return into;
            }
            Assert.Equal("@Checkpoint2", StepArgs(Run(file), "Checkpoint 2 opens")["target"]!.GetValue<string>());   // a key is kept
            string asGuid = file.Replace("@Checkpoint2", Local(4).ToString("D"));
            Assert.NotEqual(file, asGuid);
            Assert.Equal(SliceExpander.ChildGuid(root, "copy:", Local(4)), Guid.Parse(StepArgs(Run(asGuid), "Checkpoint 2 opens")["target"]!.GetValue<string>()));
        }

        private static JsonNode ParamsOf(EntityCreationRequest child)
        {
            var slot = One<Fdp.Toolkit.Behavior.Components.UnitIntent>(child).Behavior;
            Assert.Equal("SelectionMean", slot?.Name);
            return JsonNode.Parse(slot!.Params)!;
        }
    }
}

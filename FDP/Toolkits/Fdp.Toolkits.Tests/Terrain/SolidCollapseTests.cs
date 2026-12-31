using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-11116</c> (R-11025; 📄 docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md §6 Tests) — SOLID buildings (garages, sheds: R-4193's solid prisms) collapse: the rule
    /// (<see cref="SolidBuildings"/>), the HE trigger by area (<c>solids.json</c>), the record and its view (<see cref="SolidDamage"/> → <see cref="CollapsedSolids"/> on <see cref="DoorStates.Solids"/>), sight / fire
    /// at the rubble height the same tick (R-4232), the bake that swaps the prism (and the roof cap) for the mound, and the save. The contact half (a tank through a shed) is
    /// <c>CarKinematicsSystemTests.CE11116_*</c>. The <see cref="TreeFellingTests"/> shape.
    /// </summary>
    public sealed class SolidCollapseTests : IDisposable
    {
        private const long Hg16 = 9101, Hg10 = 9102, Bomb = 6106;

        // a garage 6 x 3 = 18 m2 (with its pitched roof's cap), a shed 2.5 x 2 = 5 m2, a solid house 10 x 6 = 60 m2
        private const string Town = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,100],"groundZ":0},"features":[
             {"type":"Feature","properties":{"kind":"building","label":"garage","height":2.5,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[50,50],[56,50],[56,53],[50,53],[50,50]]]}},
             {"type":"Feature","properties":{"kind":"building","label":"garage-roof","height":1.0,"baseZ":2.5,"floors":0,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[50,50],[56,50],[56,53],[50,53],[50,50]]]}},
             {"type":"Feature","properties":{"kind":"building","label":"shed","height":2.2,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[100,50],[102.5,50],[102.5,52],[100,52],[100,50]]]}},
             {"type":"Feature","properties":{"kind":"building","label":"solid-house","height":3.0,"material":"concrete"},"geometry":{"type":"Polygon","coordinates":[[[150,50],[160,50],[160,56],[150,56],[150,50]]]}}]}
            """;

        private readonly EntityRepository _w = new();
        private readonly TerrainWorld _terrain = TerrainWorldParser.Parse(Town, "town");
        private readonly AreaEffectSystem _area = new();

        public SolidCollapseTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<Health>(); _w.RegisterComponent<PhysicsCollider>(); _w.RegisterComponent<StanceIntent>();
            _w.RegisterComponent<DoorState>(); _w.RegisterComponent<BuildingDamage>(); _w.RegisterComponent<GroundDamage>(); _w.RegisterComponent<TreeDamage>();
            _w.RegisterComponent<SolidDamage>(); _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterManagedComponent<TerrainObjectKey>();
            _w.RegisterEvent<DetonationNotification>(); _w.RegisterEvent<DamageAssessedEvent>(); _w.RegisterEvent<DoorCommandEvent>();
            _w.RegisterEvent<BuildingDamageEvent>(); _w.RegisterEvent<CraterEvent>(); _w.RegisterEvent<TreeFellEvent>(); _w.RegisterEvent<SolidCollapseEvent>();
            var db = new TkbDatabase();
            db.Register(Warhead("120 mm HEAT (1.6 kg)", Hg16, 1.6f));
            db.Register(Warhead("1 kg HE", Hg10, 1.0f));
            db.Register(new TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
            _w.SetSingletonManaged<ITkbDatabase>(db);
            _w.SetSingletonManaged(_terrain);
        }

        public void Dispose() => _w.Dispose();

        private static TkbTemplate Warhead(string name, long type, float kg)
        {
            var t = new TkbTemplate(name, type) { DisType = new DISEntityType { Kind = 2 } };
            t.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, ExplosiveKg = kg, BlastLethalDamage = 400f, BlastLethalRadiusM = 1.5f, BlastInjuryRadiusM = 6f });
            return t;
        }

        private TerrainPrism Solid(string label) => _terrain.Prisms.First(p => p.Label == label);

        private SolidCollapseEvent[] Burst(long ammo, Vector3 at)
        {
            _w.Bus.Publish(new DetonationNotification { Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = ammo });
            _w.Bus.SwapBuffers(); _area.Execute(_w, 0.016f); _w.Bus.SwapBuffers();
            return _w.Bus.Read<SolidCollapseEvent>().ToArray();
        }

        /// <summary>A record entity holding <paramref name="keys"/> collapsed (as <see cref="SolidDamageSystem"/> leaves it).</summary>
        private Entity Collapse(params TerrainPrism[] solids)
        {
            var d = new SolidDamage();
            (d.CellX, d.CellY) = SolidBuildings.CellOf(SolidBuildings.KeyOf(solids[0]));
            foreach (var p in solids)
            {
                var k = SolidBuildings.KeyOf(p);
                var item = new SolidCollapse { X = k.X, Y = k.Y, At = 12.5f, Cause = (byte)BreachCause.Detonation, BlastX = 49.7f, BlastY = 51.5f, BlastZ = 1f };
                SolidDamages.Add(ref d, in item, out _);
            }
            var e = _w.CreateEntity(); _w.AddComponent(e, d);
            return e;
        }

        /// <summary>
        /// ⭐ <c>CE-11120</c> (gateway DD-043 P-4) — a solid's client key is <c>&lt;terrain&gt;/&lt;BODY label&gt;</c>, built like <see cref="BuildingDamages.KeyOf"/>: the garage and its roof cap (one key) give the garage's label, a key naming
        /// no solid gives null, a world with no name gives the bare label; the lookup allocates nothing after the first. 🔴 Mutations: the cap's label; the terrain name dropped.
        /// </summary>
        [Fact]
        public void CE11120_ASolidsClientKey_IsTheTerrainAndBodyLabel_NeverTheRoofCap_UnknownIsNull()
        {
            var garage = Solid("garage"); var cap = Solid("garage-roof");
            Assert.Equal("town/garage", SolidBuildings.LabelKeyOf(_terrain, SolidBuildings.KeyOf(garage)));
            Assert.Equal("town/garage", SolidBuildings.LabelKeyOf(_terrain, SolidBuildings.KeyOf(cap)));   // the cap shares the body's key and never names it
            Assert.Equal("town/shed", SolidBuildings.LabelKeyOf(_terrain, SolidBuildings.KeyOf(Solid("shed"))));
            Assert.Equal("town/solid-house", SolidBuildings.LabelKeyOf(_terrain, SolidBuildings.KeyOf(Solid("solid-house"))));
            Assert.Null(SolidBuildings.LabelKeyOf(_terrain, (1, 2)));
            var unnamed = TerrainWorldParser.Parse(Town);
            Assert.Equal("garage", SolidBuildings.LabelKeyOf(unnamed, SolidBuildings.KeyOf(unnamed.Prisms.First(p => p.Label == "garage"))));
            var k = SolidBuildings.KeyOf(garage);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) SolidBuildings.LabelKeyOf(_terrain, k);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐ <c>CE-11120</c> — on the REAL terrains: every solid body of the committed <c>solid-yard</c> and Stechovice worlds is keyed <c>&lt;terrain&gt;/&lt;its label&gt;</c>, and a roof cap (Garage 1-roof) names its body.</summary>
        [Theory]
        [InlineData("solid-yard")]
        [InlineData("Stechovice")]
        public void CE11120_EveryRealSolid_IsKeyedByItsTerrainAndLabel(string terrain)
        {
            var folder = System.IO.Path.Combine(Fdp.Testing.TestRepo.Root, "assets", "terrain", terrain);
            // ⭐⭐ CE-13389 — A TERRAIN THAT IS NOT IN THE REPO IS "NOT APPLICABLE HERE", NOT A FAILURE.
            //   📐 Measured 2026-12-31: `.gitignore:77` ignores `assets/terrain/*` and un-ignores 28 terrains by name; **`Stechovice` is not
            //   one of them** (`git ls-files` finds zero of its files, and it was never committed and deleted — there is no delete in history).
            //   ⇒ this case threw `DirectoryNotFoundException` on every fresh checkout and in CI, which is an ENVIRONMENT fact, not a defect in
            //   the keying it asserts. ⛔ The assertion is NOT weakened: where the terrain IS present (a workstation that has it) the whole body
            //   below still runs. ⚠ `solid-yard` IS committed, so the committed half can never silently vanish this way.
            if (!System.IO.Directory.Exists(folder)) return;
            var world = TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Directory.GetFiles(folder, "*.world.geojson").Single()), terrain, TerrainAssets.ForFolder(folder));
            int solids = 0;
            foreach (var p in world.Prisms)
            {
                if (!SolidBuildings.IsSolid(p) || SolidBuildings.IsRoofCap(p) || string.IsNullOrEmpty(p.Label)) continue;
                var key = SolidBuildings.LabelKeyOf(world, SolidBuildings.KeyOf(p));
                Assert.NotNull(key);
                Assert.StartsWith(terrain + "/", key);
                Assert.False(key!.EndsWith("-roof", StringComparison.Ordinal));
                solids++;
            }
            Assert.True(solids > 0);
            if (terrain == "solid-yard")
            {
                var garage = world.Prisms.First(p => p.Label == "Garage 1"); var cap = world.Prisms.First(p => p.Label == "Garage 1-roof");
                Assert.Equal("solid-yard/Garage 1", SolidBuildings.LabelKeyOf(world, SolidBuildings.KeyOf(garage)));
                Assert.Equal("solid-yard/Garage 1", SolidBuildings.LabelKeyOf(world, SolidBuildings.KeyOf(cap)));
            }
        }

        /// <summary>⭐ The rule: a polygon building with no panel / building index is solid; its roof cap is solid AND a cap and shares the body's key; the mound and an obstacle's box are not.</summary>
        [Fact]
        public void TheRule_KnowsASolid_ItsRoofCapAndItsKey_AndNotARubbleMoundOrAnObstacle()
        {
            var garage = Solid("garage"); var cap = Solid("garage-roof"); var house = Solid("solid-house");
            Assert.True(SolidBuildings.IsSolid(garage)); Assert.False(SolidBuildings.IsRoofCap(garage));
            Assert.True(SolidBuildings.IsSolid(cap)); Assert.True(SolidBuildings.IsRoofCap(cap));
            Assert.Equal(SolidBuildings.KeyOf(garage), SolidBuildings.KeyOf(cap));   // one key: they go together
            Assert.Equal((5300, 5150), SolidBuildings.KeyOf(garage));                // the box centre (53, 51.5) m in cm
            Assert.Equal(18f, SolidBuildings.AreaOf(garage), 3); Assert.Equal(60f, SolidBuildings.AreaOf(house), 3);
            var mound = SolidBuildings.RubbleOf(_terrain, garage)!;
            Assert.False(SolidBuildings.IsSolid(mound));
            Assert.Equal(2.5f * 0.18f, mound.TopZ - mound.BaseZ, 3);
            Assert.True(mound.TopZ - mound.BaseZ < global::CarKinem.Systems.CarKinematicsSystem.VehicleMaxStepM, "the shipped heap of a garage is under the hull's step: a tank drives across what it flattened");
            Assert.True(SolidCollapseTable.Shared.RubbleFraction * 2.6f < global::CarKinem.Systems.CarKinematicsSystem.VehicleMaxStepM);   // an 18 m2 / 2.6 m garage
            Assert.Equal("rubble", mound.Material!.Name);
            Assert.Null(SolidBuildings.RubbleOf(_terrain, cap));
            var obstacle = TerrainObstacles.PrismOf(new Vector3(70, 50, 0), 0f, new ObstacleShape { Length = 4.5f, Width = 1.8f, Height = 1.5f }, TerrainMaterialLibrary.Shared.Get("car-body", "t"), TerrainObstacles.LabelPrefix + "7");
            Assert.False(SolidBuildings.IsSolid(obstacle));
            Assert.Same(mound, SolidBuildings.RubbleOf(_terrain, garage));   // cached: a trace asking every query allocates nothing
        }

        /// <summary>
        /// ⭐⭐ P-4 — a 1.6 kg burst against the 18 m² garage's wall collapses it (one event, its key, cause Detonation, the blast point); the same on the 60 m² solid house does not (0.07 × 60 = 4.2 kg); a 1 kg burst
        /// never collapses even the 5 m² shed (below <c>minKg</c>); a burst 3 m off is beyond <c>reachZ × ∛kg</c>; the Mk-82 collapses the house. 🔴 Red-proof: ignore the area ⇒ the house collapses at 1.6 kg;
        /// ignore the solids ⇒ none.
        /// </summary>
        [Fact]
        public void AnHeBurst_CollapsesASolidByItsArea_NotAHouseSizedOne_NotBelowMinKg_NotFarAway()
        {
            var g = Assert.Single(Burst(Hg16, new Vector3(49.7f, 51.5f, 1.2f)));
            Assert.Equal(SolidBuildings.KeyOf(Solid("garage")), (g.X, g.Y));
            Assert.Equal((byte)BreachCause.Detonation, g.Cause);
            Assert.Equal((49.7f, 51.5f, 1.2f), (g.BlastX, g.BlastY, g.BlastZ));
            Assert.Equal(1.6f, g.ExplosiveKg, 3);
            Assert.Empty(Burst(Hg16, new Vector3(149.7f, 53f, 1.2f)));    // the 60 m2 house: 4.2 kg needed
            Assert.Empty(Burst(Hg10, new Vector3(99.7f, 51f, 1.0f)));      // 1 kg: never
            Assert.Empty(Burst(Hg16, new Vector3(46f, 51.5f, 1.2f)));      // 4 m from the wall: out of reach
            Assert.Empty(Burst(Hg16, new Vector3(53f, 51.5f, 9f)));        // an air burst well above the roof
            Assert.Single(Burst(Bomb, new Vector3(149.7f, 53f, 1.2f)));   // 94 kg takes the house too
        }

        /// <summary>⭐ P-3 / R-4232 — the tick the record says collapsed, sight and fire see the MOUND (a third of the garage's height) in its place and the roof cap gone — no bake. 🔴 Red-proof: drop the <c>solids.Collapsed</c> test in the trace loops ⇒ the garage still blocks.</summary>
        [Fact]
        public void ACollapsedSolid_IsItsMoundForSightAndFire_TheTickItsRecordIsWritten_AndItsRoofCapIsGone()
        {
            var from = new Vector3(40f, 51.5f, 1.5f); var to = new Vector3(60f, 51.5f, 1.5f);
            Assert.True(_terrain.SegmentBlocked(from, to, DoorStates.Of(_w, _terrain)));
            var cap = new Vector3(40f, 51.5f, 3.0f); var capTo = new Vector3(60f, 51.5f, 3.0f);
            Assert.True(_terrain.SegmentBlocked(cap, capTo, DoorStates.Of(_w, _terrain)));   // the cap stops a line at the ridge
            Collapse(Solid("garage"), Solid("garage-roof"));
            var doors = DoorStates.Of(_w, _terrain);
            Assert.NotNull(doors.Solids);
            Assert.True(doors.Solids!.Collapsed(Solid("garage")) && doors.Solids.Collapsed(Solid("garage-roof")));
            Assert.False(doors.Solids.Collapsed(Solid("shed")));
            Assert.False(_terrain.SegmentBlocked(from, to, doors));                           // over the 0.83 m mound
            Assert.False(_terrain.SegmentBlocked(cap, capTo, doors));                         // the cap is gone
            var low = new List<TerrainWorld.FireCrossing>();
            _terrain.QueryFire(new Vector3(40f, 51.5f, 0.4f), new Vector3(60f, 51.5f, 0.4f), low, doors);
            Assert.Contains(low, c => c.Material == "rubble");                                // a round at the mound's height crosses its rubble
            var high = new List<TerrainWorld.FireCrossing>();
            _terrain.QueryFire(from, to, high, doors);
            Assert.Empty(high);
            Assert.True(_terrain.SegmentBlocked(new Vector3(90f, 51f, 1.5f), new Vector3(110f, 51f, 1.5f), doors));   // the shed still stands
        }

        /// <summary>⭐ P-1 — the BAKE drops the collapsed solid and its roof cap and adds ONE rubble mound (the house rule: footprint, a third of the height, material rubble) that is not itself solid; the others stay. 🔴 Red-proof: drop the swap in <c>TerrainObstacles.With</c> ⇒ the garage stays.</summary>
        [Fact]
        public void TheBake_SwapsTheSolidAndItsCapForItsMound()
        {
            Collapse(Solid("garage"), Solid("garage-roof"));
            var baked = TerrainObstacles.With(_terrain, Array.Empty<TerrainPrism>(), null, null, null, null, null, DoorStates.Of(_w, _terrain).Solids);
            Assert.NotSame(_terrain, baked);
            Assert.DoesNotContain(baked.Prisms, p => p.Label == "garage" || p.Label == "garage-roof");
            var heap = Assert.Single(baked.Prisms, p => p.Label == "garage (rubble)");
            Assert.Equal(2.5f * 0.18f, heap.TopZ - heap.BaseZ, 3);
            Assert.Equal(_terrain.Prisms.First(p => p.Label == "garage").Footprint, heap.Footprint);
            Assert.False(SolidBuildings.IsSolid(heap));
            Assert.Contains(baked.Prisms, p => p.Label == "shed");
            Assert.Contains(baked.Prisms, p => p.Label == "solid-house");
            // standing again (a seek back): no record, no swap
            Assert.Same(_terrain, TerrainObstacles.With(_terrain, Array.Empty<TerrainPrism>(), null, null, null, null, null, null));
        }

        /// <summary>⭐ Sight and fire read the same through the BAKED world (no view) as through the view over the base world: the mound, not the garage.</summary>
        [Fact]
        public void TheBakedWorld_AndTheViewOverTheBase_AgreeOnWhatStandsThere()
        {
            Collapse(Solid("garage"), Solid("garage-roof"));
            var solids = DoorStates.Of(_w, _terrain).Solids;
            var baked = TerrainObstacles.With(_terrain, Array.Empty<TerrainPrism>(), null, null, null, null, null, solids);
            var from = new Vector3(40f, 51.5f, 1.5f); var to = new Vector3(60f, 51.5f, 1.5f);
            Assert.False(baked.SegmentBlocked(from, to, DoorStates.Authored(baked)));
            Assert.False(_terrain.SegmentBlocked(from, to, DoorStates.Of(_w, _terrain)));
            Assert.True(baked.SegmentBlocked(new Vector3(40f, 51.5f, 0.4f), new Vector3(60f, 51.5f, 0.4f), DoorStates.Authored(baked)));   // the mound stops a low line
        }

        /// <summary>⭐ The solids near a point (the trigger's footprint grid): the garage within reach of a wall, the shed 50 m off not; a roof cap is never listed (its body brings it).</summary>
        [Fact]
        public void TheFootprintGrid_ListsTheSolidsNearAPoint_BodiesOnly()
        {
            var near = new List<int>();
            SolidBuildings.Near(_terrain, new Vector2(49.7f, 51.5f), 0.6f, near);
            Assert.Equal("garage", _terrain.Prisms[Assert.Single(near)].Label);
            near.Clear();
            SolidBuildings.Near(_terrain, new Vector2(101f, 51f), 0.1f, near);
            Assert.Equal("shed", _terrain.Prisms[Assert.Single(near)].Label);
            near.Clear();
            SolidBuildings.Near(_terrain, new Vector2(120f, 51f), 30f, near);
            Assert.Equal(new[] { "shed", "solid-house" }, near.Select(i => _terrain.Prisms[i].Label).OrderBy(s => s).ToArray());
        }

        /// <summary>⭐ <c>solids.json</c>: the shared table's numbers, a terrain folder's override of the keys it names, a bad table refused.</summary>
        [Fact]
        public void TheTable_HasTheDesignsNumbers_AFolderOverridesKeys_AndABadOneIsRefused()
        {
            var t = SolidCollapseTable.Shared;
            Assert.Equal((1.5f, 0.07f, 0.5f), (t.MinKg, t.KgPerSquareMetre, t.ReachZ));
            Assert.Equal(0.18f, t.RubbleFraction, 3);
            var over = t.WithOverrides("{\"minKg\":4.0}", "folder");
            Assert.Equal(4.0f, over.MinKg); Assert.Equal(0.07f, over.KgPerSquareMetre);
            Assert.Throws<ArgumentException>(() => SolidCollapseTable.Parse("{\"minKg\":1}", "bad"));
            Assert.Throws<ArgumentException>(() => t.WithOverrides("{\"rubbleFraction\":0}", "bad"));
        }

        /// <summary>⭐ P-2 — the record: a key is added once (dedup), a cell holds 16 (the 17th says full), the view unions every record, carries when / why / the blast, and is the same instance while nothing changes.</summary>
        [Fact]
        public void TheRecord_DedupsByKey_FillsAtSixteen_AndTheViewCarriesWhenWhyAndTheBlast()
        {
            var d = new SolidDamage();
            for (int i = 0; i < SolidDamage.Capacity; i++) { var item = new SolidCollapse { X = i, Y = 0, At = i }; Assert.True(SolidDamages.Add(ref d, in item, out bool f)); Assert.False(f); }
            var dup = new SolidCollapse { X = 3, Y = 0, At = 99f };
            Assert.False(SolidDamages.Add(ref d, in dup, out bool full1)); Assert.False(full1);
            var seventeenth = new SolidCollapse { X = 99, Y = 0 };
            Assert.False(SolidDamages.Add(ref d, in seventeenth, out bool full2)); Assert.True(full2);
            Assert.Equal(3f, d.Get(3).At);   // the first record of a key wins

            var e = Collapse(Solid("garage"));
            var view = CollapsedSolids.Of(_w)!;
            Assert.Equal(1, view.Count);
            Assert.True(view.TryGet(SolidBuildings.KeyOf(Solid("garage")), out var c));
            Assert.Equal((12.5f, (byte)BreachCause.Detonation, 49.7f, 51.5f, 1f), (c.At, c.Cause, c.BlastX, c.BlastY, c.BlastZ));
            Assert.Same(view, CollapsedSolids.Of(_w));
            _w.DestroyEntity(e);
            Assert.Null(CollapsedSolids.Of(_w));   // a seek back: the record is gone, the solid stands
        }

        /// <summary>⭐ The writer: an event becomes a creation request for this node's record carrying the key, the cause, the blast and the SIM time it was written at.</summary>
        [Fact]
        public void TheSystem_WritesTheEventIntoACellRecord_WithItsCauseBlastAndTime()
        {
            var sys = new SolidDamageSystem();
            var k = SolidBuildings.KeyOf(Solid("shed"));
            _w.Bus.Publish(new SolidCollapseEvent { X = k.X, Y = k.Y, Cause = (byte)BreachCause.Ram, BlastX = 99f, BlastY = 51f, BlastZ = 0.5f });
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.016f); _w.Bus.SwapBuffers();
            var request = Assert.Single(_w.Bus.ReadManaged<EntityCreationRequest>().ToArray());
            Assert.Equal((Fdp.Core.TkbTypeId)SolidDamages.TkbType, request.TkbType);
            var born = request.InitialComponents!.OfType<SolidDamage>().Single();
            var item = Assert.Single(Enumerable.Range(0, born.Count).Select(born.Get));
            Assert.Equal((k.X, k.Y, (byte)BreachCause.Ram, 99f, 51f, 0.5f), (item.X, item.Y, item.Cause, item.BlastX, item.BlastY, item.BlastZ));
            Assert.Equal(SolidBuildings.CellOf(k), (born.CellX, born.CellY));
        }

        /// <summary>⭐ Save: the owned collapses are written as <c>TerrainObjects["#solids"]</c> with their time, cause and blast and read back whole; two slices merge to the union; a two-number row is an authored flattened garage; a malformed row throws.</summary>
        [Fact]
        public void TheCollapses_SaveAndReload_AndTwoSlicesMerge_AndAMalformedRowThrows()
        {
            Collapse(Solid("garage"), Solid("shed"));
            var section = TerrainObjectsSection.Write(_w)!;
            var dom = new JsonObject { [TerrainObjectsSection.Name] = JsonNode.Parse(section.ToJsonString()) };
            var read = TerrainObjectsSection.ReadSolids(dom);
            Assert.Equal(2, read.Count);
            var g = read.Single(c => c.X == 5300);
            Assert.Equal((12.5f, (byte)BreachCause.Detonation, 49.7f, 51.5f, 1f), (g.At, g.Cause, g.BlastX, g.BlastY, g.BlastZ));
            var merged = TerrainObjectsSection.MergeSolids((JsonObject)section[TerrainObjectsSection.SolidsKey]!, new JsonObject { ["collapsed"] = new JsonArray(new JsonArray(15500, 5500)) });
            Assert.Equal(3, TerrainObjectsSection.ReadSolids(new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.SolidsKey] = merged } }).Count);
            var authored = TerrainObjectsSection.ReadSolids(new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.SolidsKey] = new JsonObject { ["collapsed"] = new JsonArray(new JsonArray(5300, 5150)) } } });
            Assert.Equal((5300, 5150, 0f, (byte)0), (authored[0].X, authored[0].Y, authored[0].At, authored[0].Cause));
            var bad = new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.SolidsKey] = new JsonObject { ["collapsed"] = new JsonArray(new JsonArray(1, 2, 3)) } } };
            Assert.Throws<InvalidOperationException>(() => TerrainObjectsSection.ReadSolids(bad));
            Assert.True(TerrainObjectsSection.IsSolidsEntry(section[TerrainObjectsSection.SolidsKey]));
        }

        /// <summary>⭐ The contact rule names a solid by its key and its footprint area (it used to say "nothing breakable"); a tree and an obstacle are still named as before.</summary>
        [Fact]
        public void TheContactRule_NamesASolidWithItsArea()
        {
            int pi = _terrain.Prisms.ToList().FindIndex(p => p.Label == "shed");
            var hit = new global::CarKinem.Controllers.BarrierHit(false, pi, new Vector2(99.7f, 51f), -Vector2.UnitX);
            Assert.True(global::CarKinem.Controllers.ContactBreach.Identify(_terrain, in hit, 0f, out _, out int panel, out int obstacle, out _, out var tree, out var solid));
            Assert.Equal((-1, -1), (panel, obstacle)); Assert.Null(tree);
            Assert.Equal(SolidBuildings.KeyOf(Solid("shed")), (solid!.Value.X, solid.Value.Y));
            Assert.Equal(5f, solid.Value.Area, 3);
        }

        /// <summary>⭐ Hot path (R-2084): a view with a collapsed solid asked for the same prisms again allocates nothing, and a trace through it allocates nothing after its first call.</summary>
        [Fact]
        public void ASteadyViewAndTrace_AllocateNothing()
        {
            Collapse(Solid("garage"), Solid("garage-roof"));
            var from = new Vector3(40f, 51.5f, 1.5f); var to = new Vector3(60f, 51.5f, 1.5f);
            var fire = new List<TerrainWorld.FireCrossing>(8);
            for (int i = 0; i < 3; i++) { _terrain.QueryFire(from, to, fire, DoorStates.Of(_w, _terrain)); _terrain.SegmentBlocked(from, to, DoorStates.Of(_w, _terrain)); fire.Clear(); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) { var doors = DoorStates.Of(_w, _terrain); _terrain.SegmentBlocked(from, to, doors); _terrain.QueryFire(from, to, fire, doors); fire.Clear(); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}

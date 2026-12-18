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
using Fdp.Toolkit.World;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4603</c> (B-6; 📄 docs/DESIGN_Vehicle_Breaching.md §7.7, D-6 R-4241) — lone trees felled: the <see cref="TreeDamage"/> record keyed by the trunk's
    /// centimetre position, the view's <see cref="FelledTrees"/> (sight and fire skip a felled trunk the same tick), a blast fells the trunks in its radius
    /// (<c>trees.json</c>), the contact rule fells one for a tank or an IFV row, and the save keeps them.
    /// </summary>
    public sealed class TreeFellingTests
    {
        private const long Grenade = 6105, Bomb = 6106;

        private const string Field = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,200],"groundZ":0},"features":[
             {"type":"Feature","properties":{"kind":"tree","label":"oak"},"geometry":{"type":"Point","coordinates":[50,50]}},
             {"type":"Feature","properties":{"kind":"tree","label":"ash"},"geometry":{"type":"Point","coordinates":[80,50]}}]}
            """;

        private static TerrainWorld World() => TerrainWorldParser.Parse(Field, "field");
        private static int Trunk(TerrainWorld w, float x) => w.Prisms.ToList().FindIndex(p => p.Kind == TerrainPrismKind.Tree && MathF.Abs((p.Min.X + p.Max.X) * 0.5f - x) < 0.5f);

        private static EntityRepository Repo(TerrainWorld w)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<TreeDamage>();
            repo.RegisterComponent<NetworkAuthority>();
            repo.SetSingletonManaged(w);
            return repo;
        }

        private static Entity Fell(EntityRepository repo, params (int X, int Y)[] keys)
        {
            var d = new TreeDamage();
            (d.CellX, d.CellY) = TreeDamages.CellOf(keys[0]);
            foreach (var k in keys) TreeDamages.Add(ref d, k, out _);
            var e = repo.CreateEntity(); repo.AddComponent(e, d);
            return e;
        }

        /// <summary>
        /// ⭐ A lone trunk blocks a line through it; once its record says felled, sight and fire pass it the SAME tick (no bake). 🔴 Red-proof: drop the
        /// <c>felled.Felled(prism)</c> skip in the segment loops ⇒ the line stays blocked.
        /// </summary>
        [Fact]
        public void AFelledTrunk_NoLongerBlocksSightOrFire_TheTickItsRecordIsWritten()
        {
            var w = World();
            using var repo = Repo(w);
            var from = new Vector3(40f, 50f, 1.5f); var to = new Vector3(60f, 50f, 1.5f);
            Assert.True(w.SegmentBlocked(from, to, DoorStates.Of(repo, w)));
            Fell(repo, TreeDamages.KeyOf(w.Prisms[Trunk(w, 50f)]));
            var doors = DoorStates.Of(repo, w);
            Assert.NotNull(doors.Trees);
            Assert.False(w.SegmentBlocked(from, to, doors));
            var fire = new List<TerrainWorld.FireCrossing>();
            w.QueryFire(from, to, fire, doors);
            Assert.Empty(fire);
            Assert.True(w.SegmentBlocked(new Vector3(70f, 50f, 1.5f), new Vector3(90f, 50f, 1.5f), doors));   // the ash still stands
        }

        /// <summary>
        /// ⭐ A Mk-82 3 m from the oak fells it (one <see cref="TreeFellEvent"/>), not the ash 27 m off; a grenade fells nothing. 🔴 Red-proof: drop the
        /// <c>FellTrees</c> call in <c>Assess</c> ⇒ no event. ⭐ <c>CE-11110</c> — the burst is EAST of the oak, so its crown falls WEST (yaw π), stamped with the
        /// deciding tick's sim time. 🔴 Red-proof: the yaw from trunk to burst ⇒ 0.
        /// </summary>
        [Fact]
        public void ABomb_FellsTheLoneTrunksInItsRadius_AGrenadeFellsNone()
        {
            var w = World();
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<Health>(); repo.RegisterComponent<PhysicsCollider>(); repo.RegisterComponent<StanceIntent>();
            repo.RegisterComponent<DoorState>(); repo.RegisterComponent<BuildingDamage>(); repo.RegisterComponent<GroundDamage>(); repo.RegisterComponent<TreeDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterEvent<DetonationNotification>(); repo.RegisterEvent<DamageAssessedEvent>(); repo.RegisterEvent<DoorCommandEvent>();
            repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("M67 grenade", Grenade) { DisType = new DISEntityType { Kind = 2 } });
            db.Register(new TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
            repo.SetSingletonManaged<ITkbDatabase>(db);
            repo.SetSingletonManaged(w);
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 42.5 });
            var area = new AreaEffectSystem();
            TreeFellEvent[] Burst(long ammo, Vector3 at)
            {
                repo.Bus.Publish(new DetonationNotification { Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = ammo });
                repo.Bus.SwapBuffers(); area.Execute(repo, 0.016f); repo.Bus.SwapBuffers();
                return repo.Bus.Read<TreeFellEvent>().ToArray();
            }
            Assert.Empty(Burst(Grenade, new Vector3(51f, 50f, 0f)));
            var felled = Burst(Bomb, new Vector3(53f, 50f, 0.1f));
            var ev = Assert.Single(felled);
            Assert.Equal(TreeDamages.KeyOf(w.Prisms[Trunk(w, 50f)]), (ev.X, ev.Y));
            Assert.True(MathF.Abs(MathF.Abs(ev.FallYaw) - MathF.PI) < 10f * MathF.PI / 180f, $"the crown falls away from the burst (west, ±π): yaw {ev.FallYaw:F3}");
            Assert.Equal(42.5, ev.At);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11110</c> — the writer carries each trunk's fall into the record: the event's yaw and time; an event with no time is stamped with the writer's
        /// frame. A trunk felled again keeps its FIRST fall (equality is the key). 🔴 Red-proof: <c>ReadItems</c> dropping the fall ⇒ yaw 0 / time 0.
        /// </summary>
        [Fact]
        public void CE11110_TheRecord_CarriesEachTrunksFall_TheFirstFallStays()
        {
            var w = World();
            using var repo = Repo(w);
            repo.RegisterEvent<TreeFellEvent>();
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 12.5 });
            var oak = TreeDamages.KeyOf(w.Prisms[Trunk(w, 50f)]);
            var ash = TreeDamages.KeyOf(w.Prisms[Trunk(w, 80f)]);   // another 64 m cell: its own record
            var sys = new TreeDamageSystem();
            repo.Bus.Publish(new TreeFellEvent { X = oak.X, Y = oak.Y, FallYaw = 1.25f, At = 7.0 });
            repo.Bus.Publish(new TreeFellEvent { X = ash.X, Y = ash.Y, FallYaw = -0.5f });   // no time: the writer's frame
            repo.Bus.SwapBuffers();
            sys.Execute(repo, 0.016f); repo.Bus.SwapBuffers();
            var born = repo.Bus.ReadManaged<EntityCreationRequest>().ToArray().Select(r => r.InitialComponents!.OfType<TreeDamage>().Single()).ToArray();
            Assert.Equal(2, born.Length);
            var o = born.Single(b => b.Get(0) == oak).Trunk(0);
            var a = born.Single(b => b.Get(0) == ash).Trunk(0);
            Assert.Equal((1.25f, 7.0), (o.Yaw, o.At));
            Assert.Equal((-0.5f, 12.5), (a.Yaw, a.At));

            var d = new TreeDamage();
            Assert.True(TreeDamages.Add(ref d, new FelledTrunk(oak.X, oak.Y, 1.25f, 7.0), out _));
            Assert.False(TreeDamages.Add(ref d, new FelledTrunk(oak.X, oak.Y, 3f, 9.0), out _));   // felled again: one trunk, its first fall
            Assert.Equal((1.25f, 7.0), (d.Trunk(0).Yaw, d.Trunk(0).At));
            Assert.True(TreeDamages.Add(ref d, ash, out _));   // a save's load: no live fall
            Assert.Equal(0.0, d.Trunk(1).At);
        }

        /// <summary>⭐ D-6 — the contact rule names a trunk as a TREE (its key), and only the tank and IFV rows fell one; a wheeled vehicle qualifies for no row.</summary>
        [Fact]
        public void TheContactRule_NamesATrunk_AndOnlyTheTankAndIfvRowsFellIt()
        {
            var w = World();
            int pi = Trunk(w, 50f);
            var hit = new global::CarKinem.Controllers.BarrierHit(false, pi, new Vector2(49.7f, 50f), -Vector2.UnitX);
            Assert.True(global::CarKinem.Controllers.ContactBreach.Identify(w, in hit, 0f, out _, out int panel, out int obstacle, out _, out var tree));
            Assert.Equal(-1, panel); Assert.Equal(-1, obstacle);
            Assert.Equal(TreeDamages.KeyOf(w.Prisms[pi]), tree);
            var table = Fdp.Toolkit.Terrain.ContactBreachTable.Shared;
            Assert.True(table.For(tracked: true, 60000f)!.Trees);
            Assert.True(table.For(tracked: true, 25000f)!.Trees);
            Assert.Null(table.For(tracked: false, 12000f));
        }

        /// <summary>⭐ The owned felled trunks are saved in <c>TerrainObjects["#trees"]</c> and read back; two slices merge to the union; a malformed row throws.</summary>
        [Fact]
        public void TheFelledTrunks_SaveAndReload_AndTwoSlicesMerge()
        {
            var w = World();
            using var repo = Repo(w);
            var oak = TreeDamages.KeyOf(w.Prisms[Trunk(w, 50f)]);
            Fell(repo, oak);
            var section = TerrainObjectsSection.Write(repo)!;
            var dom = new JsonObject { [TerrainObjectsSection.Name] = JsonNode.Parse(section.ToJsonString()) };
            Assert.Equal(new[] { oak }, TerrainObjectsSection.ReadTrees(dom).ToArray());
            var merged = TerrainObjectsSection.MergeTrees((JsonObject)section[TerrainObjectsSection.TreesKey]!, new JsonObject { ["felled"] = new JsonArray(new JsonArray(8000, 5000)) });
            Assert.Equal(2, TerrainObjectsSection.ReadTrees(new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.TreesKey] = merged } }).Count);
            var bad = new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.TreesKey] = new JsonObject { ["felled"] = new JsonArray(new JsonArray(1)) } } };
            Assert.Throws<InvalidOperationException>(() => TerrainObjectsSection.ReadTrees(bad));
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-13021</c> (NR-5; §4c-3) — a net bay TEARS: a bomb on a bay publishes one <see cref="TreeFellEvent"/> per prism of THAT bay (its canopy and two curtains, by their centre keys — the felled-trunk record,
        /// replication and view, no new wire type) and none for the next bay; a burst beside the net tears none. Through the view that holds those keys the torn bay catches no flyer and reduces no sight, the next bay still does.
        /// 🔴 Red-proofs: the <c>TearNets</c> call dropped ⇒ no event · <c>Felled</c> refusing a catcher prism ⇒ the torn bay still catches (the SECOND drone through the same bay is caught).
        /// </summary>
        [Fact]
        public void CE13021_ABurstOnANetBay_TearsThatBayOnly_AndATornBayCatchesAndShadesNothing()
        {
            var w = NetTestWorld.Merged();
            float g = NetTestWorld.GroundZ;
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<Health>(); repo.RegisterComponent<PhysicsCollider>(); repo.RegisterComponent<StanceIntent>();
            repo.RegisterComponent<DoorState>(); repo.RegisterComponent<BuildingDamage>(); repo.RegisterComponent<GroundDamage>(); repo.RegisterComponent<TreeDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.RegisterEvent<DetonationNotification>(); repo.RegisterEvent<DamageAssessedEvent>(); repo.RegisterEvent<DoorCommandEvent>();
            repo.RegisterEvent<BuildingDamageEvent>(); repo.RegisterEvent<CraterEvent>(); repo.RegisterEvent<TreeFellEvent>();
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("M67 grenade", Grenade) { DisType = new DISEntityType { Kind = 2 } });
            db.Register(new TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
            repo.SetSingletonManaged<ITkbDatabase>(db);
            repo.SetSingletonManaged(w);
            repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 7.0 });
            var area = new AreaEffectSystem();
            TreeFellEvent[] Burst(long ammo, Vector3 at)
            {
                repo.Bus.Publish(new DetonationNotification { Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = ammo });
                repo.Bus.SwapBuffers(); area.Execute(repo, 0.016f); repo.Bus.SwapBuffers();
                return repo.Bus.Read<TreeFellEvent>().ToArray();
            }
            var onBay0 = new Vector3(-45f, 0f, g + FeatureExpander.NetHeight + 0.1f);        // bay 0 spans x −50..−40
            Assert.Empty(Burst(Grenade, new Vector3(-45f, 30f, g + FeatureExpander.NetHeight)));   // a burst 30 m beside the net tears nothing
            var torn = Burst(Bomb, onBay0);
            Assert.Equal(3, torn.Length);
            var bay0 = w.Prisms.Where(p => p.Label.StartsWith("nt/0/", StringComparison.Ordinal)).Select(TreeDamages.KeyOf).ToHashSet();
            Assert.Equal(3, bay0.Count);
            Assert.All(torn, e => Assert.Contains((e.X, e.Y), bay0));
            // the view that holds those keys
            using var view = Repo(w);
            Fell(view, torn.Select(e => (e.X, e.Y)).ToArray());
            var doors = DoorStates.Of(view, w);
            IWorldQuery q = new TerrainWorldQuery(w, doors);
            Vector3 Dive(float x) => new(x, 1f, g + 12f); Vector3 Down(float x) => new(x, 1f, g + 1f);
            Assert.False(q.FlyerCaught(Dive(-45f), Down(-45f), out _));                       // the torn bay: the second drone flies through
            Assert.True(q.FlyerCaught(Dive(-35f), Down(-35f), out _));                        // the next bay still catches
            Assert.Equal(1f, w.QuerySight(new Vector3(-45f, 0f, g + 0.2f), new Vector3(-45f, 0f, g + 12f), doors).Transmittance, 3);   // no sight reduced under the tear
            Assert.Equal(0.6f, w.QuerySight(new Vector3(-35f, 0f, g + 0.2f), new Vector3(-35f, 0f, g + 12f), doors).Transmittance, 3);
        }

        // ── ⭐⭐ CE-13046 (TF-12, §14 VS-2 / VS-3; 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14.3) — a felled trunk LIES as a log ──────────────────────

        private static Entity FellToward(EntityRepository repo, (int X, int Y) key, float yaw)
        {
            var d = new TreeDamage();
            (d.CellX, d.CellY) = TreeDamages.CellOf(key);
            TreeDamages.Add(ref d, new FelledTrunk(key.X, key.Y, yaw, 1.0), out _);
            var e = repo.CreateEntity(); repo.AddComponent(e, d);
            return e;
        }

        /// <summary>
        /// ⭐⭐ The oak (10 m) felled toward NORTH lies as a log from its stump 10 m north, 0.6 m thick: a man lying 5 m up its length (eye 0.3 m) is hidden from a
        /// watcher lying across it, a man standing (1.5 m) is not; before any rebake (the query's own pieces) AND in the rebaked world (its pieces), never tested
        /// twice. 🔴 Red-proof: drop the fallen pieces from the segment loop ⇒ the prone line passes.
        /// </summary>
        [Fact]
        public void CE13046_AFelledTrunk_LiesAsALogAlongItsFall_ItHidesAManLyingBehindIt_BeforeAndAfterTheRebake()
        {
            var w = World();
            using var repo = Repo(w);
            var oak = w.Prisms[Trunk(w, 50f)];
            FellToward(repo, TreeDamages.KeyOf(oak), MathF.PI / 2f);
            var doors = DoorStates.Of(repo, w);
            Vector3 Prone(float x) => new(x, 55f, 0.3f);
            Vector3 Stand(float x) => new(x, 55f, 1.5f);
            Assert.True(w.SegmentBlocked(Prone(44f), Prone(56f), doors), "before the rebake: the log hides a man lying behind it");
            Assert.False(w.SegmentBlocked(Stand(44f), Stand(56f), doors), "a standing man sees over it");
            Assert.False(w.SegmentBlocked(new Vector3(44f, 61f, 0.3f), new Vector3(56f, 61f, 0.3f), doors), "the log ends at the tree's height (10 m), not beyond");

            var rebaked = TerrainObstacles.With(w, Array.Empty<TerrainPrism>(), null, null, doors.Trees);
            Assert.DoesNotContain(rebaked.Prisms, p => p.Kind == TerrainPrismKind.Tree && TreeDamages.KeyOf(p) == TreeDamages.KeyOf(oak));
            var log = Assert.Single(rebaked.Prisms, p => p.Label == "oak" + FallenTrunks.LogSuffix);
            Assert.Single(rebaked.Prisms, p => p.Label == "oak" + FallenTrunks.StumpSuffix);
            Assert.Equal(60f, log.Max.Y, 1);
            Assert.Equal(0.6f, log.TopZ - log.BaseZ, 2);
            Assert.Equal("tree-trunk", log.Material?.Name);
            Assert.Empty(doors.Trees!.PiecesStandingIn(rebaked));   // its trunk is gone there ⇒ the pieces are its own, not tested twice
            var rebakedDoors = DoorStates.Of(repo, rebaked);
            Assert.True(rebaked.SegmentBlocked(Prone(44f), Prone(56f), rebakedDoors), "after the rebake: the same log, now a piece of the world");
            Assert.False(rebaked.SegmentBlocked(Stand(44f), Stand(56f), rebakedDoors));
            // the rebaked world's cover build: PRONE points along the log (0.6 m ⇒ StanceFor's prone band), none there before the fall
            var near = new Fdp.Toolkit.Spatial.Eqs.CoverPoint[16];
            int n = Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(rebaked).GetCoverPointsInRadius(new Vector2(51f, 55f), 1.5f, near);
            Assert.True(n > 0, "a cover point beside the log");
            Assert.All(near.Take(n), p => Assert.Equal(0, p.StanceHeight));
            Assert.Equal(0, Fdp.Toolkit.Spatial.Eqs.TerrainCoverProvider.Build(w).GetCoverPointsInRadius(new Vector2(51f, 55f), 1.5f, near));
        }

        /// <summary>⭐ The fall decides where the log lies (the same trunk felled WEST lies west), and the pieces of one view are built ONCE per world — ⛔ no allocation
        /// on the query's hot path after that. 🔴 Red-proof: ignore the yaw (always east) ⇒ the west line passes.</summary>
        [Fact]
        public void CE13046_TheLogLiesWhereTheTreeFell_AndItsPiecesAreBuiltOncePerWorld()
        {
            var w = World();
            using var repo = Repo(w);
            FellToward(repo, TreeDamages.KeyOf(w.Prisms[Trunk(w, 50f)]), MathF.PI);
            var doors = DoorStates.Of(repo, w);
            Assert.True(w.SegmentBlocked(new Vector3(45f, 44f, 0.3f), new Vector3(45f, 56f, 0.3f), doors), "lying WEST of the stump");
            Assert.False(w.SegmentBlocked(new Vector3(55f, 44f, 0.3f), new Vector3(55f, 56f, 0.3f), doors), "nothing east of it");
            var first = doors.Trees!.PiecesStandingIn(w);
            Assert.Same(first, doors.Trees.PiecesStandingIn(w));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) w.SegmentBlocked(new Vector3(45f, 44f, 0.3f), new Vector3(45f, 56f, 0.3f), doors);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐ VS-3 — an AUTHORED fallen trunk is the <c>log</c> clutter type: a 10 × 0.6 × 0.6 m prism of the trunk material along its heading, the size a felled lone
        /// tree lies as. 🔴 Red-proof: no <c>Log</c> in <see cref="ClutterTypes"/> ⇒ "unknown clutter type".</summary>
        [Fact]
        public void CE13046_AnAuthoredLog_IsALogClutterItem_TheSizeAFelledTreeLiesAs()
        {
            var flat = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,100,100],"groundZ":0},"features":[]}""", "flat");
            var parts = FeatureExpander.OfKind(TerrainFeature.Clutter, "lg", "log", 90f, 0f, 1, new Vector2(30f, 30f), Array.Empty<Vector2>(), flat,
                                               new TerrainAssets(), Array.Empty<string?>());
            var doc = new JsonObject { ["type"] = "FeatureCollection", ["hrot"] = new JsonObject { ["schemaVersion"] = 1, ["bounds"] = new JsonArray(0, 0, 100, 100), ["groundZ"] = 0 },
                                       ["features"] = new JsonArray(parts.Select(p => (JsonNode)p.DeepClone()).ToArray()) };
            var w = TerrainWorldParser.Parse(doc.ToJsonString(), "lg");
            var log = Assert.Single(w.Prisms);
            Assert.Equal("tree-trunk", log.Material?.Name);
            Assert.Equal(0.6f, log.TopZ - log.BaseZ, 2);
            Assert.Equal(10f, log.Max.Y - log.Min.Y, 1);   // heading 90° ⇒ along north
            Assert.Equal(0.6f, log.Max.X - log.Min.X, 2);
        }
}
}

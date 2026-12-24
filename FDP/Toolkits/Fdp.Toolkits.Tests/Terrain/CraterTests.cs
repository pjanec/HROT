using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Numerics;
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
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.World;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4591</c> (P-4; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7, D-1, V-7, V-10) — the crater record and the cratered ground: the rule
    /// (<c>craters.json</c>), the profile, the view's table (content-sorted, commutative), the SAME-TICK truth through the world query and the terrain's ground
    /// trace (no bake), and the burst → <see cref="CraterEvent"/> → <see cref="GroundDamageSystem"/> → record chain.
    /// </summary>
    public sealed class CraterTests
    {
        private const long Grenade = 6105, Bomb = 6106, Ball = 6104;

        /// <summary>A flat 400 × 400 m height grid at z 0 (a grid, so the ground trace is the grid's walk).</summary>
        private static TerrainWorld Flat()
        {
            int n = 201;
            return new TerrainWorld { Name = "flat", Height = new TerrainHeightGrid(new Vector2(-200f, -200f), 2f, n, n, new float[n * n]) };
        }

        private static EntityRepository World(TerrainWorld terrain)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<GroundDamage>();
            repo.RegisterComponent<BuildingDamage>();
            repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.SetSingletonManaged(terrain);
            return repo;
        }

        private static Entity Record(EntityRepository repo, params Crater[] craters)
        {
            var d = new GroundDamage();
            if (craters.Length > 0) (d.CellX, d.CellY) = GroundDamages.CellOf(craters[0].Centre);
            foreach (var c in craters) Assert.True(GroundDamages.Add(ref d, in c, out _));
            var e = repo.CreateEntity();
            repo.AddComponent(e, d);
            return e;
        }

        private static Crater Big(float x = 0f, float y = 0f) => new(new Vector2(x, y), 3.6f, 1.6f, 0.36f, (SimInstant)10.0, CraterKind.Large);

        // ── the rule ────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ The cube-root sizes, the threshold, the air burst, the house's floor.</summary>
        [Fact]
        public void TheRule_SizesByTheCubeRootOfTheCharge_AndMakesNoneBelowTheThreshold_InTheAir_OrOnAFloor()
        {
            var t = CraterRuleTable.Shared;
            var flat = Flat();
            Assert.True(CraterRule.TryDecide(t, flat, new Vector3(10f, 10f, 0.1f), 89f, (SimInstant)5.0, out var bomb));     // a Mk-82's 89 kg
            Assert.Equal(0.8f * MathF.Cbrt(89f), bomb.Radius, 3);                                                // ≈ 3.57 m
            Assert.Equal(0.35f * MathF.Cbrt(89f), bomb.Depth, 3);                                                // ≈ 1.56 m
            Assert.Equal(CraterKind.Large, bomb.Kind);
            Assert.Equal(5.0, (double)bomb.BornAt);
            Assert.True(CraterRule.TryDecide(t, flat, new Vector3(10f, 10f, 0f), 7f, default, out var shell));
            Assert.Equal(CraterKind.Small, shell.Kind);                                                          // a 155 mm shell: ≈ 1.53 m
            Assert.False(CraterRule.TryDecide(t, flat, new Vector3(10f, 10f, 0f), 0.18f, default, out _));             // a grenade: below the threshold
            Assert.False(CraterRule.TryDecide(t, flat, new Vector3(10f, 10f, 5f), 89f, default, out _));               // an air burst 5 m up
            var house = BreachFixtures.House();
            Assert.False(CraterRule.TryDecide(t, house, new Vector3(25f, 24f, 0.1f), 89f, default, out _));            // inside the house: a floor
            Assert.True(CraterRule.TryDecide(t, house, new Vector3(25f, 14f, 0.1f), 89f, default, out _));             // 6 m south of it: open ground
        }

        // ── the profile and the table ───────────────────────────────────────────────────────

        /// <summary>⭐ The bowl, the rim, the untouched ground beyond; overlapping craters take the minimum, whatever order their records arrive in.</summary>
        [Fact]
        public void TheProfile_BowlRimAndBeyond_AndOverlappingCratersCombineByTheMinimum_InAnyOrder()
        {
            var c = Big();
            Assert.True(c.TryOffset(0f, 0f, out float centre)); Assert.Equal(-1.6f, centre, 4);
            Assert.True(c.TryOffset(3.6f - 1e-4f, 0f, out float edge)); Assert.Equal(0.36f, edge, 2);
            Assert.False(c.TryOffset(3.6f * Crater.RimOuterFactor + 0.01f, 0f, out _));

            var a = Big(0f, 0f); var b = Big(3f, 0f) with { Depth = 1.0f };
            var w1 = World(Flat()); Record(w1, a); Record(w1, b);
            var w2 = World(Flat()); Record(w2, b); Record(w2, a);
            var t1 = CraterTable.Of(w1)!; var t2 = CraterTable.Of(w2)!;
            for (float x = -6f; x <= 9f; x += 0.37f)
                Assert.Equal(t1.Offset(x, 0.3f), t2.Offset(x, 0.3f));                                          // commutative: the same bits
            a.TryOffset(1.5f, 0f, out float oa); b.TryOffset(1.5f, 0f, out float ob);
            Assert.Equal(MathF.Min(oa, ob), t1.Offset(1.5f, 0f));
            Assert.Equal(0f, t1.Offset(50f, 50f));
        }

        // ── the same-tick truth (D-1) ───────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ D-1 — the ground height a mover reads comes from the record in the SAME tick: no bake. 🔴 Red-proof: <c>TerrainWorldQuery.GroundHeightAt</c>
        /// back to <c>World.GroundHeightAt(x, y)</c> ⇒ the centre reads 0.
        /// </summary>
        [Fact]
        public void TheGroundHeight_IsTheCrateredGround_TheTickTheRecordIsWritten()
        {
            var terrain = Flat();
            var repo = World(terrain);
            var q0 = TerrainWorldQuery.ForView(repo, terrain);
            Assert.Equal(0f, q0.GroundHeightAt(0f, 0f));
            Record(repo, Big());
            var q = TerrainWorldQuery.ForView(repo, terrain);
            Assert.Equal(-1.6f, q.GroundHeightAt(0f, 0f), 4);
            Assert.Equal(-1.6f, q.SurfaceZ(0f, 0f, 0f), 4);
            Assert.Equal(-1.6f, q.HullSurfaceZ(0f, 0f, 0f), 4);
            Assert.Equal(-1.6f, q.ResolveLevel(0f, 0f, 0), 4);
            Assert.Equal(0f, q.GroundHeightAt(40f, 40f));
        }

        /// <summary>
        /// ⭐⭐ D-1 — a man lying in a crater is hidden by its rim from an observer on the level 100 m off, and seen by one standing on its rim; fire meets
        /// the ground on the same line. Without the crater the same man would be "under the ground" (malformed, ignored). 🔴 Red-proof: the terrain's
        /// ground trace back to the bare grid (<c>Height.Crosses</c>) ⇒ the far line is clear.
        /// </summary>
        [Fact]
        public void AManInTheCrater_IsHiddenByItsRim_FromTheLevel_AndSeenFromTheRim_SightAndFireAlike()
        {
            var terrain = Flat();
            var repo = World(terrain);
            Record(repo, Big());
            var doors = DoorStates.Of(repo, terrain);
            var man = new Vector3(0f, 0f, -1.6f + 0.3f);                 // prone, at the bottom
            var far = new Vector3(100f, 0f, 1.8f);                      // standing on the level 100 m east
            var rim = new Vector3(3.8f, 0f, 0.3f + 1.8f);               // standing on the rim
            Assert.True(terrain.SegmentBlocked(far, man, doors));
            Assert.True(terrain.SegmentBlocked(man, far, doors));
            Assert.False(terrain.SegmentBlocked(rim, man, doors));
            Assert.True(terrain.QuerySight(far, man, doors).Transmittance < TerrainWorld.SightThreshold);
            var fire = new List<TerrainWorld.FireCrossing>();
            terrain.QueryFire(far, man, fire, doors);
            Assert.Contains(fire, f => f.Kind == TerrainWorld.GroundKind);
            Assert.False(terrain.SegmentBlocked(far, man));              // no view: the bare grid, the man is under it (ignored)
            Assert.False(terrain.SegmentBlocked(far, new Vector3(-100f, 0f, 1.8f), doors));   // a line well above the crater: clear
        }

        /// <summary>⭐ R-2084 / R-220 — a steady frame (the records unchanged): the view's table and a ground read allocate 0 B, and hand back the same table.</summary>
        [Fact]
        public void ASteadyFrame_AllocatesNothing_AndKeepsTheTable()
        {
            var terrain = Flat();
            var repo = World(terrain);
            Record(repo, Big()); Record(repo, Big(20f, 0f));
            var first = DoorStates.Of(repo, terrain);
            var q = TerrainWorldQuery.ForView(repo, terrain);
            float sum = q.GroundHeightAt(1f, 1f) + q.SurfaceZ(2f, 0f, 0f);
            terrain.SegmentBlocked(new Vector3(100f, 0f, 1.8f), new Vector3(0f, 0f, -1.3f), first);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                var d = DoorStates.Of(repo, terrain);
                var qq = TerrainWorldQuery.ForView(repo, terrain);
                sum += qq.GroundHeightAt(1f, 1f) + qq.SurfaceZ(2f, 0f, 0f);
                terrain.SegmentBlocked(new Vector3(100f, 0f, 1.8f), new Vector3(0f, 0f, -1.3f), d);
                Assert.Same(first.Craters, d.Craters);
            }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sum < 0f);
        }

        // ── the chain: a burst → the record ─────────────────────────────────────────────────

        private sealed class Chain
        {
            public readonly EntityRepository W = new();
            public readonly AreaEffectSystem Area = new();
            public readonly GroundDamageSystem Damage = new();

            public Chain(TerrainWorld terrain)
            {
                W.RegisterComponent<SimTransform>();
                W.RegisterComponent<Health>();
                W.RegisterComponent<PhysicsCollider>();
                W.RegisterComponent<StanceIntent>();
                W.RegisterComponent<DoorState>();
                W.RegisterComponent<BuildingDamage>();
                W.RegisterComponent<GroundDamage>();
                W.RegisterComponent<NetworkAuthority>();
                W.RegisterManagedComponent<TerrainObjectKey>();
                W.RegisterEvent<DetonationNotification>();
                W.RegisterEvent<DamageAssessedEvent>();
                W.RegisterEvent<DoorCommandEvent>();
                W.RegisterEvent<BuildingDamageEvent>();
                W.RegisterEvent<CraterEvent>();
                var db = new TkbDatabase();
                db.Register(new TkbTemplate("M67 grenade", Grenade) { DisType = new DISEntityType { Kind = 2 } });
                db.Register(new TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
                db.Register(new TkbTemplate("5.56x45 ball", Ball));
                W.SetSingletonManaged<ITkbDatabase>(db);
                W.SetSingletonManaged(terrain);
            }

            public DetonationRecord? Burst(long ammo, Vector3 at)
            {
                W.Bus.Publish(new DetonationNotification { Target = Entity.Null, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = ammo });
                W.Bus.SwapBuffers();
                long before = DetonationLog.Peek(W)?.Count ?? 0;
                Area.Execute(W, 0.016f);
                W.Bus.SwapBuffers();
                var log = DetonationLog.Peek(W);
                return log != null && log.Count > before ? log.Recent(1).Single() : null;
            }

            public List<EntityCreationRequest> Tick()
            {
                Damage.Execute(W, 0.016f);
                W.Bus.SwapBuffers();
                return W.Bus.ReadManaged<EntityCreationRequest>().ToList();
            }

            public Entity Materialise(EntityCreationRequest r)
            {
                var e = W.CreateEntity();
                foreach (var c in r.InitialComponents!)
                    switch (c)
                    {
                        case SimTransform t: W.AddComponent(e, t); break;
                        case GroundDamage d: W.AddComponent(e, d); break;
                    }
                return e;
            }
        }

        /// <summary>
        /// ⭐⭐ G-7 — a bomb on open ground ⇒ ONE <see cref="CraterEvent"/>, a creation request born holding the crater (transient, its cell's anchor), and once
        /// the entity is made the ground there is the crater's; a second bomb in the same cell is written into the SAME entity; a grenade or a 5.56 round makes
        /// none. 🔴 Red-proof: drop the <c>MakeCrater</c> call in <c>Assess</c> ⇒ no event, no request.
        /// </summary>
        [Fact]
        public void ABomb_OnOpenGround_MakesACraterRecord_TheGroundFollows_AndASecondBombInTheCellJoinsIt()
        {
            var terrain = Flat();
            var chain = new Chain(terrain);
            var rec = chain.Burst(Bomb, new Vector3(10f, 10f, 0.1f));
            Assert.NotNull(rec);
            Assert.StartsWith("crater r ", rec!.Crater);
            var ev = Assert.Single(chain.W.Bus.Read<CraterEvent>().ToArray());
            Assert.Equal((byte)CraterKind.Large, ev.Kind);

            var request = Assert.Single(chain.Tick());
            Assert.Equal(GroundDamages.TkbType, (long)request.TkbType);
            Assert.True(request.IsTransient);
            var d0 = request.InitialComponents!.OfType<GroundDamage>().Single();
            Assert.Equal(1, d0.Count);
            Assert.Equal((0, 0), (d0.CellX, d0.CellY));
            chain.Materialise(request);
            Assert.Equal(-ev.Depth, TerrainWorldQuery.ForView(chain.W, terrain).GroundHeightAt(10f, 10f), 4);

            chain.Burst(Bomb, new Vector3(30f, 30f, 0.1f));                 // the same 64 m cell
            Assert.Empty(chain.Tick());                                     // the pending request is answered: no second entity asked for
            var all = new List<Entity>(); foreach (var x in chain.W.Query().With<GroundDamage>().Build()) all.Add(x);
            var e = Assert.Single(all);
            Assert.Equal(2, chain.W.GetComponentRO<GroundDamage>(e).Count);

            Assert.Null(chain.Burst(Grenade, new Vector3(-50f, -50f, 0f))?.Crater);
            chain.Burst(Ball, new Vector3(-50f, -50f, 0f));
            Assert.Empty(chain.W.Bus.Read<CraterEvent>().ToArray());
        }

        /// <summary>
        /// ⭐⭐ CE-5019 (R-5064) — a demolition charge that breaches the wall it is TOUCHING spends itself on the wall: the passage, and NO crater at the wall's
        /// foot (before: a 1.6 m × 0.7 m pit in front of the hole the breachers could not climb out of, bd-destruction). ⭐ The same charge 3 m off the wall
        /// still craters the ground. 🔴 Red-proof: <c>wallContactM</c> 0 (or the <c>_spentOnWall</c> guard dropped in <c>Assess</c>) ⇒ a crater at the wall.
        /// </summary>
        [Fact]
        public void CE5019_AChargeThatBreachesTheWallItTouches_MakesNoCrater_ButOneOffTheWallDoes()
        {
            const long Charge = 6101;
            var terrain = BreachFixtures.HouseCollapsingAt(1e6f);
            var chain = new Chain(terrain);
            ((TkbDatabase)chain.W.GetSingletonManaged<ITkbDatabase>()).Register(new TkbTemplate("8 kg demolition charge", Charge) { DisType = new DISEntityType { Kind = 2 } });

            var rec = chain.Burst(Charge, new Vector3(25f, 19.75f, 0.5f));   // 0.1 m off the south wall's face, at its foot
            Assert.NotNull(rec);
            Assert.NotEmpty(rec!.BuildingBreaches);                         // the passage
            Assert.Empty(chain.W.Bus.Read<CraterEvent>().ToArray());        // ⛔ no pit in front of it
            Assert.StartsWith("none: spent on the wall", rec.Crater);

            var off = chain.Burst(Charge, new Vector3(25f, 16.85f, 0.1f));    // 3 m out on open ground
            Assert.StartsWith("crater r ", off!.Crater);
            Assert.Single(chain.W.Bus.Read<CraterEvent>().ToArray());
        }

        /// <summary>⭐ Capacity: past <see cref="GroundDamage.Capacity"/> craters in one cell a second entity is asked for; the view unions them.</summary>
        [Fact]
        public void PastCapacity_ASecondEntityIsAskedFor_AndTheViewUnionsBoth()
        {
            var terrain = Flat();
            var chain = new Chain(terrain);
            for (int i = 0; i < GroundDamage.Capacity; i++)
                chain.W.Bus.Publish(CraterEvent.Of(new Crater(new Vector2(1f + i, 1f), 1f, 0.4f, 0.1f, (SimInstant)i, CraterKind.Small), Entity.Null));
            chain.W.Bus.SwapBuffers();
            var first = Assert.Single(chain.Tick());
            Assert.Equal(1, first.InitialComponents!.OfType<GroundDamage>().Single().Count);   // born with the first; the rest wait for it
            chain.Materialise(first);
            Assert.Empty(chain.Tick());                                                          // the waiting 15 applied
            chain.W.Bus.Publish(CraterEvent.Of(new Crater(new Vector2(40f, 1f), 1f, 0.4f, 0.1f, (SimInstant)99, CraterKind.Small), Entity.Null));
            chain.W.Bus.SwapBuffers();
            var second = Assert.Single(chain.Tick());
            chain.Materialise(second);
            Assert.Equal(GroundDamage.Capacity + 1, CraterTable.Of(chain.W)!.Count);
        }
    
        // ── the save (part 3) ───────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐ G-7 — the craters this host OWNS are saved in <c>TerrainObjects["#ground"]</c>, read back through TEXT to the same craters (the same table bits), a
        /// replica's are not written (each slice once), two slices' entries merge to the union, and a malformed row fails loudly.
        /// 🔴 Red-proof: drop the <c>OwnsDamage</c> gate ⇒ the replica's crater is written too.
        /// </summary>
        [Fact]
        public void TheOwnedCraters_SaveAndReload_ToTheSameGround_TwoSlicesMerge_AndAMalformedRowThrows()
        {
            var terrain = Flat();
            var repo = World(terrain);
            repo.RegisterComponent<NetworkAuthority>();
            var a = Big(0f, 0f); var b = Big(10f, 3f) with { Depth = 0.9f };
            Record(repo, a);
            var replica = Record(repo, Big(40f, 40f));
            repo.AddComponent(replica, new NetworkAuthority(primaryOwnerId: 7, localNodeId: 1));   // another node's
            Record(repo, b);

            var section = TerrainObjectsSection.Write(repo)!;
            var dom = new JsonObject { [TerrainObjectsSection.Name] = JsonNode.Parse(section.ToJsonString()) };
            var back = TerrainObjectsSection.ReadCraters(dom);
            Assert.Equal(new[] { a, b }, back.ToArray());
            Assert.Empty(TerrainObjectsSection.ReadDoors(dom));

            var merged = TerrainObjectsSection.MergeCraters((JsonObject)section[TerrainObjectsSection.GroundKey]!,
                new JsonObject { ["craters"] = new JsonArray(new JsonArray(40f, 40f, 3.6f, 1.6f, 0.36f, 10.0, 2), new JsonArray(0f, 0f, 3.6f, 1.6f, 0.36f, 10.0, 2)) });
            Assert.Equal(3, TerrainObjectsSection.ReadCraters(new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.GroundKey] = merged } }).Count);

            var bad = new JsonObject { [TerrainObjectsSection.Name] = new JsonObject { [TerrainObjectsSection.GroundKey] = new JsonObject { ["craters"] = new JsonArray(new JsonArray(1, 2, 3)) } } };
            Assert.Contains("#ground", Assert.Throws<InvalidOperationException>(() => TerrainObjectsSection.ReadCraters(bad)).Message);
        }
    
        /// <summary>
        /// ⭐ G-35 — a large crater born at 10 s is no cover at 30 s (its gases: 60 s) and is from 70 s: points round the inside of the bowl, facing out, prone (its rim
        /// ≈ 0.54 m above them), at the cratered ground. 🔴 Red-proof: drop the <c>coverAfterSeconds</c> test ⇒ points at 30 s.
        /// </summary>
        [Fact]
        public void ACratersRim_IsCover_OnlyAfterItsGasesClear_ProneAndFacingOut()
        {
            var terrain = Flat();
            var repo = World(terrain);
            Record(repo, Big());
            var craters = DoorStates.Of(repo, terrain).Craters!;
            var pts = new List<Fdp.Toolkit.Spatial.Eqs.CoverPoint>();
            CraterCover.Points(craters, terrain, CraterRuleTable.Shared, (SimInstant)30.0, Vector2.Zero, 30f, pts);
            Assert.Empty(pts);
            CraterCover.Points(craters, terrain, CraterRuleTable.Shared, (SimInstant)70.0, Vector2.Zero, 30f, pts);
            Assert.True(pts.Count >= 8, $"{pts.Count} rim points");
            foreach (var p in pts)
            {
                var at = new Vector2(p.PositionX, p.PositionY);
                Assert.Equal(3.6f * CraterCover.RingFactor, at.Length(), 2);
                Assert.True(Vector2.Dot(Vector2.Normalize(at), new Vector2(p.DirectionX, p.DirectionY)) > 0.99f);   // facing out
                Assert.Equal((byte)0, p.StanceHeight);
                Assert.Equal(craters.Offset(p.PositionX, p.PositionY), p.PositionZ, 3);
            }
        }
    
        /// <summary>
        /// ⭐ G-11 / V-8 — re-grounding: a crater opens under a man this node owns ⇒ he stands on the cratered ground; a man owned by another node, a static obstacle and an
        /// aircraft above are left alone; a steady frame moves nobody. 🔴 Red-proof: drop the <c>HasAuthority</c> test ⇒ the replica moves.
        /// </summary>
        [Fact]
        public void ACraterUnderAnOwnedMan_RegroundsHim_NotAReplica_AnObstacle_OrAnAircraft()
        {
            var terrain = Flat();
            var repo = World(terrain);
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<NetworkAuthority>();
            repo.RegisterComponent<StaticObstacle>();
            Entity At(float x, float z) { var e = repo.CreateEntity(); repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, z) }); return e; }
            var mine = At(0f, 0f);
            var theirs = At(1f, 0f); repo.AddComponent(theirs, new NetworkAuthority(primaryOwnerId: 7, localNodeId: 1));
            var barrier = At(-1f, 0f); repo.AddComponent(barrier, new StaticObstacle());
            var plane = At(0.5f, 300f);
            var sys = new CraterRegroundSystem();
            sys.Execute(repo, 0.016f);
            Record(repo, Big());
            sys.Execute(repo, 0.016f);
            Assert.Equal(-1.6f, repo.GetComponentRO<SimTransform>(mine).Position.Z, 3);
            Assert.Equal(0f, repo.GetComponentRO<SimTransform>(theirs).Position.Z);
            Assert.Equal(0f, repo.GetComponentRO<SimTransform>(barrier).Position.Z);
            Assert.Equal(300f, repo.GetComponentRO<SimTransform>(plane).Position.Z);
            sys.Execute(repo, 0.016f);
            Assert.Equal(1, sys.Regrounded);
        }
    
        /// <summary>
        /// ⭐ V-12 (R-5029) — a crater opening under a vehicle this node owns STRANDS it: <c>CanMove</c> stripped (its area is closed to every vehicle); a vehicle on the
        /// rim (outside the bowl) and a man in the bowl keep moving; a steady frame strands nobody twice. 🔴 Red-proof: drop the <c>Strand</c> call ⇒ the vehicle keeps CanMove.
        /// </summary>
        [Fact]
        public void ACraterUnderAnOwnedVehicle_StrandsIt_NotOneOnTheRim_NorAMan()
        {
            var repo = World(Flat());
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<NetworkAuthority>();
            repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>();
            const Fdp.Toolkit.Behavior.Components.ActorCapabilities both = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove | Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot;
            Entity At(float x, bool vehicle)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f) });
                repo.AddComponent(e, new Fdp.Toolkit.Behavior.Components.ActorCapabilityState { Capabilities = both });
                if (vehicle) repo.AddComponent(e, new global::CarKinem.Core.VehicleState());
                return e;
            }
            var tank = At(1f, true); var rim = At(4.5f, true); var man = At(-1f, false);
            var sys = new CraterRegroundSystem();
            sys.Execute(repo, 0.016f);
            Record(repo, Big());
            sys.Execute(repo, 0.016f);
            Fdp.Toolkit.Behavior.Components.ActorCapabilities Caps(Entity e) => repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(e).Capabilities;
            Assert.Equal(Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot, Caps(tank));   // stranded, still fights
            Assert.Equal(both, Caps(rim));
            Assert.Equal(both, Caps(man));
            sys.Execute(repo, 0.016f);
            Assert.Equal(1, sys.Stranded);
        }

        /// <summary>
        /// ⭐ V-11 — a baked crater is drawn: its chunk's objects carry a dark disc and a lighter ring of Ground-kind scorch, draped 6 cm over the cratered bowl, the same bytes
        /// every rebuild; a world without the crater draws none. 🔴 Red-proof: drop the <c>AddCraterScorch</c> call ⇒ no scorch.
        /// </summary>
        [Fact]
        public void ABakedCrater_IsDrawnWithItsScorch_DrapedOnTheBowl_TheSameEveryRebuild()
        {
            var bare = Flat();
            var repo = World(bare);
            Record(repo, Big(20f, 20f));
            var baked = TerrainObstacles.With(bare, Array.Empty<TerrainPrism>(), null, CraterTable.Of(repo));
            var layout = TerrainWorldMesh.ChunkLayout(baked);
            int cx = (int)MathF.Floor((20f - layout.Origin.X) / layout.ChunkSize), cy = (int)MathF.Floor((20f - layout.Origin.Y) / layout.ChunkSize);
            List<(Vector3[] V, TerrainTriangleTag[] G)> runs = new();
            for (int r = 0; r < 2; r++)
            {
                var v = new List<Vector3>(); var t = new List<int>(); var g = new List<TerrainTriangleTag>();
                TerrainWorldMesh.BuildChunkObjects(baked, cx, cy, v, t, g, out _);
                runs.Add((v.ToArray(), g.ToArray()));
            }
            Assert.Contains(runs[0].G, x => x.Material == TerrainWorldMesh.ScorchMaterial && x.Kind == TerrainTriangleKind.Ground);
            Assert.Contains(runs[0].G, x => x.Material == TerrainWorldMesh.ScorchLightMaterial);
            Assert.Equal(runs[0].V, runs[1].V);
            var bottom = runs[0].V.Single(p => MathF.Abs(p.X - 20f) < 1e-3f && MathF.Abs(p.Y - 20f) < 1e-3f);
            Assert.Equal(-1.6f + 0.06f, bottom.Z, 3);

            var v2 = new List<Vector3>(); var t2 = new List<int>(); var g2 = new List<TerrainTriangleTag>();
            TerrainWorldMesh.BuildChunkObjects(bare, cx, cy, v2, t2, g2, out _);
            Assert.DoesNotContain(g2, x => x.Material == TerrainWorldMesh.ScorchMaterial);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11111</c> (G-39; DD-036 P-9) — a crater is DUG SOIL: 255 in the bowl (inside its radius), fading linearly to 0 across its rim (to its outer radius), 0 beyond; untouched ground 0; and the 3-D
        /// mesh tags the ground cells it covers <c>soil-N</c> (the colour blends to soil), a world without a crater none. 🔴 Mutations: the bowl not counted ⇒ the centre reads 0; the rim not faded ⇒ the rim's edge reads 255.
        /// </summary>
        [Fact]
        public void CE11111_ACraterIsDugSoil_BowlFull_RimFading_BeyondNone_AndTheMeshTagsIt()
        {
            var flat = Flat();
            var bare = new TerrainWorld { Name = flat.Name, BoundsMin = new Vector2(-200f), BoundsMax = new Vector2(200f), Height = flat.Height };   // with bounds: the ground mesh needs a rectangle
            var repo = World(bare);
            var crater = Big(20f, 20f);
            Record(repo, crater);
            var baked = TerrainObstacles.With(bare, Array.Empty<TerrainPrism>(), null, CraterTable.Of(repo));
            Assert.Equal((byte)255, GroundPatches.SoilOf(baked, 20f, 20f));                                  // the middle of the bowl
            Assert.Equal((byte)255, GroundPatches.SoilOf(baked, 20f + crater.Radius - 0.05f, 20f));           // its edge, inside
            float mid = crater.Radius + (crater.OuterRadius - crater.Radius) * 0.5f;
            Assert.InRange(GroundPatches.SoilOf(baked, 20f + mid, 20f), 120, 135);                            // half way across the rim
            Assert.Equal((byte)0, GroundPatches.SoilOf(baked, 20f + crater.OuterRadius + 0.2f, 20f));         // beyond
            Assert.Equal((byte)0, GroundPatches.SoilOf(bare, 20f, 20f));                                      // the world without the crater
            var layout = TerrainWorldMesh.ChunkLayout(baked);
            int cx = (int)MathF.Floor((20f - layout.Origin.X) / layout.ChunkSize), cy = (int)MathF.Floor((20f - layout.Origin.Y) / layout.ChunkSize);
            var v = new List<Vector3>(); var t = new List<int>(); var g = new List<TerrainTriangleTag>();
            TerrainWorldMesh.BuildChunkGround(baked, cx, cy, 0, v, t, g);
            Assert.Contains(g, x => x.Kind == TerrainTriangleKind.Ground && x.Material == "soil-4");
            var v2 = new List<Vector3>(); var t2 = new List<int>(); var g2 = new List<TerrainTriangleTag>();
            TerrainWorldMesh.BuildChunkGround(bare, cx, cy, 0, v2, t2, g2);
            Assert.DoesNotContain(g2, x => x.Material != null && x.Material.StartsWith(TerrainWorldMesh.SoilMaterialPrefix, StringComparison.Ordinal));
        }
    
        /// <summary>
        /// ⭐ <c>CE-11112</c> (gateway DD-036) — a crater inside a reshaped-ground tile is NOT in the tile's heights: the tiles carry the ground without baked craters, so a client that adds
        /// <c>GroundDamage</c> craters on top draws each crater once. Its soil is still in the tile (soil takes the largest, it does not add). 🔴 Mutation: sample <c>Height</c> ⇒ the bowl is in the tile.
        /// </summary>
        [Fact]
        public void CE11112_ACraterInAReshapedTile_IsNotInTheTileHeights_OnlyInItsSoil()
        {
            var flat = Flat();
            var ditch = new GroundShape(GroundShapeMode.Lower, new[] { new Vector2(0, 0), new Vector2(40, 0), new Vector2(40, 40), new Vector2(0, 40) }, 1f, 0, "low");
            var bare = new TerrainWorld { Name = flat.Name, Height = flat.Height, OverlayWorld = new TerrainWorld { Name = "overlay", GroundShapes = new[] { ditch } } };
            var repo = World(bare);
            Record(repo, Big(20f, 20f));
            var baked = TerrainObstacles.With(bare, Array.Empty<TerrainPrism>(), null, CraterTable.Of(repo));
            Assert.True(baked.Height!.Sample(20f, 20f) < baked.SimHeight!.Sample(20f, 20f) - 0.5f);   // the bake did lay the bowl into Height
            var patches = ScenarioTerrain.HeightPatches(baked);
            Assert.NotEmpty(patches);
            bool sawCentre = false;
            foreach (var p in patches)
                for (int r = 0; r < p.Rows; r++)
                    for (int c = 0; c < p.Columns; c++)
                    {
                        float x = p.OriginX + c * p.Cell, y = p.OriginY + r * p.Cell;
                        Assert.Equal(baked.SimHeight!.Sample(x, y), p.Heights[r * p.Columns + c], 4);
                        if (MathF.Abs(x - 20f) < 0.01f && MathF.Abs(y - 20f) < 0.01f) { sawCentre = true; Assert.Equal((byte)255, p.Soil[r * p.Columns + c]); }
                    }
            Assert.True(sawCentre);
        }

        // ── ⭐⭐ CE-3596 (underground stage A4; DESIGN_Buried_Buildings_And_Moving_Rooms §4) — craters over a buried room: the height test, and breaking into it ─────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-3596</c> A4 ①②③ — ① a shell bursting on the ground OVER a buried room leaves its crater (the burst is on open ground: the room's floor is 3.5 m down); ② a shell on a house's floor still leaves none (unchanged);
        /// ③ a crater deeper than the earth over the room (1.6 m bowl over 1.51 m of earth) BREAKS INTO it: sight from straight above the crater down into the room is clear, and without the crater the same line is blocked by the earth.
        /// 🔴 Red-proofs: the footprint test without the height ⇒ ① leaves none · the earth rule not asking the view's craters ⇒ ③ stays blocked.
        /// </summary>
        [Fact]
        public void CE3596_ACraterOverABuriedRoom_IsMade_AndABowlDeeperThanTheEarthBreaksIntoIt()
        {
            var t = CraterRuleTable.Shared;
            var (buried, _) = BuriedTestWorld.Build();
            Assert.True(CraterRule.TryDecide(t, buried, new Vector3(0f, 0f, 0.1f), 89f, default, out _), "① a bomb on the ground over the buried room leaves its crater");
            // ② a shell on a house's floor still leaves none: the unchanged rule, asserted by TheRule_SizesByTheCubeRootOfTheCharge… above (inside the house: a floor)

            var repo = World(buried);
            var above = new Vector3(0f, -0.05f, 2.0f);
            var inRoom = new Vector3(0f, 0f, buried.Buried[0].FloorZ + 1.0f);
            Assert.True(buried.SegmentBlocked(above, inRoom, DoorStates.Of(repo, buried)), "no crater: the earth is in the way");
            Record(repo, Big());   // 1.6 m bowl, 3.6 m radius, at the origin: its bottom (−1.6) is under the room's ceiling (−1.51)
            var doors = DoorStates.Of(repo, buried);
            Assert.False(buried.SegmentBlocked(above, inRoom, doors), "③ the crater broke into the room: sight from straight above is clear");
        }

        /// <summary>
        /// ⭐ CE-5093 (sparse terrain B2 ②b) — a CRATER out on the OUTER ground, between an observer and a 60 m ridge further out: the line passes over the crater,
        /// so the crater trace answers — and it still sees the RIDGE (its plain pieces walk the composed bare ground). 🔴 Red-proof: the plain pieces on the one
        /// grid ⇒ the ridge on the outer is never seen past a crater.
        /// </summary>
        [Fact]
        public void ACraterOnTheOuterGround_DoesNotHideTheRidgeBehindIt()
        {
            int n = 201;
            var terrain = new TerrainWorld { Name = "inset", BoundsMin = new Vector2(-200f, -200f), BoundsMax = new Vector2(200f, 200f), Height = new TerrainHeightGrid(new Vector2(-200f, -200f), 2f, n, n, new float[n * n]) };
            int m = 101; var z = new float[m * m];
            for (int r = 0; r < m; r++) for (int c = 0; c < m; c++) { float x = -1000f + c * 20f; z[r * m + c] = x >= -520f && x <= -480f ? 60f : 0f; }
            terrain.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1000f, -1000f), 20f, m, m, z)));
            var repo = World(terrain);
            Record(repo, Big(-300f, 0f));
            var doors = DoorStates.Of(repo, terrain);
            Assert.NotNull(doors.Craters);
            var eye = new Vector3(0f, 0f, 30f); var far = new Vector3(-800f, 0f, 30f); var near = new Vector3(-400f, 0f, 30f);
            Assert.False(doors.Craters!.Misses(eye, far));                      // the line passes over the crater: the crater trace answers
            Assert.True(terrain.GroundCrosses(eye, far, doors), "the ridge at x −500 must block, crater or not");
            Assert.False(terrain.GroundCrosses(eye, near, doors), "short of the ridge the line is clear");
        }
}
}

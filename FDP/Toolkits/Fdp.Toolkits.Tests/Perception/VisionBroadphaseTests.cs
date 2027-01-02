using System;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Perception.Systems;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// Unit tests for <see cref="VisionBroadphase"/> — what a unit can look at (range, FOV cone, other forces, the
    /// nearest <see cref="VisionBroadphase.MaxCandidatesPerObserver"/>), read from the perception grid.
    /// <para>⭐ <c>CE-3052</c> — re-homed from the retired <c>VisionBroadphaseSystem</c> onto the class the visual sensor
    /// calls (<c>VisualSensorGenerator</c>); the scenes and the assertions are unchanged, "a LOS request for X" is now
    /// "X is selected".</para>
    ///
    /// <b>Forward convention (critical):</b>
    ///   Forward direction is derived from <c>Vector3.Transform(Vector3.UnitX, tf.Rotation)</c>.
    ///   <c>Quaternion.Identity</c> â†’ yaw=0 â†’ facing east (+X). A target placed at (obsX+d, obsY, 0)
    ///   is directly ahead; a target at (obsX, obsY+d, 0) is 90Â° off-axis.
    /// </summary>
    public class VisionBroadphaseTests
    {
        // â”€â”€ Helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>
        /// Creates a small spatial grid (100Ă—100 cells, 5 m/cell) suitable for unit tests.
        /// Caller is responsible for disposing.
        /// </summary>
        private static SpatialHashGrid CreateTestGrid() =>
            SpatialHashGrid.Create(100, 100, 5f, 1000, Allocator.Persistent);

        /// <summary>The targets the broadphase selects for <paramref name="observer"/> (its receptor's range and cone).</summary>
        private static System.Collections.Generic.List<Entity> Selected(ISimulationView view, SpatialHashGrid grid, Entity observer, Fdp.Interfaces.ITkbDatabase? tkb = null)
        {
            var broadphase = new VisionBroadphase();
            broadphase.Rebuild(view, grid, tkb);
            ref readonly var r = ref view.GetComponentRO<PerceptionReceptor>(observer);
            var list = new System.Collections.Generic.List<Entity>();
            foreach (var (_, target) in broadphase.Select(view, observer, r.VisionRange, r.FieldOfViewCos)) list.Add(target);
            return list;
        }

        // â”€â”€ Test 1 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>⭐ <c>CE-13380</c> — a neutral in civilian clothes with a weapon is looked at by his own side too; an unarmed neighbour still is not. 🔴 Red-proof: the armed man kept on his side ⇒ nobody.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13380_AGunmanAmongHisOwnSide_IsSeenByIt(bool armed)
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            var grid = CreateTestGrid();
            Entity Person(Vector3 at)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                world.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
                world.SetDisType(e, new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Civilian });
                grid.Add(e, new Vector2(at.X, at.Y));
                return e;
            }
            var she = Person(new Vector3(100f, 100f, 0f));
            world.AddComponent(she, new PerceptionReceptor { VisionRange = 30f, FieldOfViewCos = -1f });
            var man = Person(new Vector3(110f, 100f, 0f));
            if (armed) world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 10, MaxAmmo = 10 });
            Assert.Equal(armed ? new[] { man } : Array.Empty<Entity>(), Selected(world, grid, she));
            grid.Dispose();
        }

        /// <summary>⭐⭐ <c>CE-13379</c> — a Neutral animal that ATTACKS is seen by the Neutral people about it; a calm one is not looked at. 📐 s6-dog-attack: a stray 3 m from a man for two minutes, and nobody saw
        /// it. 🔴 Red-proof: it kept on its side ⇒ nobody sees it.</summary>
        [Theory]
        [InlineData(true, false, true)]
        [InlineData(false, false, false)]
        [InlineData(false, true, true, true)]    // ⭐ CE-13486 — on a view with no TKB of its own (the solver's snapshot), the live one handed in. 🔴 Red-proof: the one handed in not read ⇒ nobody sees it
        [InlineData(false, true, true)]    // ⭐ CE-13425 — a stray that has calmed down: of a kind that attacks. 🔴 Red-proof: only the flag asked ⇒ nobody sees it
        public void CE13379_AnAttackingAnimal_IsSeenByItsOwnSide(bool attacks, bool stray, bool seen, bool snapshot = false)
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) world.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var grid = CreateTestGrid();
            Entity Neutral(Vector3 at)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                world.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
                grid.Add(e, new Vector2(at.X, at.Y));
                return e;
            }
            var she = Neutral(new Vector3(100f, 100f, 0f));
            world.AddComponent(she, new PerceptionReceptor { VisionRange = 30f, FieldOfViewCos = -1f });
            var dog = Neutral(new Vector3(103f, 100f, 0f));
            world.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Flags = attacks ? Fdp.Toolkit.Animals.AnimalFlags.Dangerous : 0 });
            Fdp.Interfaces.ITkbDatabase? handed = null;
            if (stray)
            {
                var type = new Fdp.Interfaces.TkbTemplate("StrayDog", 717);
                type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = (byte)Fdp.Toolkit.Animals.AnimalSpecies.Dog, GoesForPeople = true });
                var db = new Fdp.Toolkit.Tkb.TkbDatabase(); db.Register(type);
                if (snapshot) handed = db; else world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
                world.AddComponent(dog, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)717 });
            }
            Assert.Equal(seen ? new[] { dog } : Array.Empty<Entity>(), Selected(world, grid, she, handed));
            grid.Dispose();
        }

        [Fact]
        public void VisionBroadphase_EmitsLosCheckRequest_ForEnemyInFOV()
        {
            // Arrange
            var world  = PerceptionTestWorldFactory.Create();
            var view   = (ISimulationView)world;
            var grid   = CreateTestGrid();

            // Observer: Blue, at origin, facing east (Identity = yaw 0 = east).
            // FOV half-cosine = cos(30Â°) â‰ 0.866 â†’ 60Â° full FOV.
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity, // facing east
            });
            world.AddComponent(observer, new EntityInfo    { ForceId = ForceId.Friend }); // Blue
            world.AddComponent(observer, new PerceptionReceptor
            {
                VisionRange    = 200f,
                HearingRange   = 50f,
                FieldOfViewCos = MathF.Cos(MathF.PI / 6f), // cos 30Â° â‰ 0.866
            });
            world.AddComponent(observer, new TargetMemory());

            // Target: Red, directly east â€” exactly in the forward cone.
            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform
            {
                Position = new Vector3(100f, 0f, 0f), // due east of observer
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(target, new EntityInfo { ForceId = ForceId.Hostile }); // Red

            // Add target to the local grid at its position.
            grid.Clear();
            grid.Add(target, new Vector2(100f, 0f));

            var selected = Selected(view, grid, observer);

            // Assert â€” exactly one LOS request emitted.
            
            Assert.Single(selected);
            Assert.Equal(target,   selected[0]);

            grid.Dispose();
        }

        // â”€â”€ Test 2 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void VisionBroadphase_ExcludesSameFaction_EmitsNoEvent()
        {
            // Arrange
            var world  = PerceptionTestWorldFactory.Create();
            var view   = (ISimulationView)world;
            var grid   = CreateTestGrid();

            // Observer and target both Blue â†’ same faction â†’ excluded.
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(observer, new EntityInfo    { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor
            {
                VisionRange    = 200f,
                HearingRange   = 50f,
                FieldOfViewCos = MathF.Cos(MathF.PI / 6f), // cos(30Â°) â€” 60Â° full FOV
            });
            world.AddComponent(observer, new TargetMemory());

            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform
            {
                Position = new Vector3(50f, 0f, 0f),
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(target, new EntityInfo { ForceId = ForceId.Friend }); // also Blue

            // Add target to grid (it's in the world but same faction â€” should be excluded).
            grid.Clear();
            grid.Add(target, new Vector2(50f, 0f));

            var selected = Selected(view, grid, observer);

            // Assert â€” no event because target is friendly.
            
            Assert.Empty(selected);

            grid.Dispose();
        }

        // â”€â”€ Test 3 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void VisionBroadphase_ExcludesTarget_BeyondVisionRange()
        {
            // Arrange
            var world  = PerceptionTestWorldFactory.Create();
            var view   = (ISimulationView)world;
            var grid   = CreateTestGrid();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(observer, new EntityInfo    { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor
            {
                VisionRange    = 50f,    // target is at 100 m â€” outside range
                HearingRange   = 50f,
                FieldOfViewCos = MathF.Cos(MathF.PI / 6f), // cos(30Â°) â€” 60Â° full FOV
            });
            world.AddComponent(observer, new TargetMemory());

            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform
            {
                Position = new Vector3(100f, 0f, 0f), // 100 m east â€” beyond 50 m range
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(target, new EntityInfo { ForceId = ForceId.Hostile });

            // Target is in the grid at 100 m. QueryNeighbors with radius 50 m won't return it.
            grid.Clear();
            grid.Add(target, new Vector2(100f, 0f));

            var selected = Selected(view, grid, observer);

            // Assert â€” no event because target is beyond VisionRange.
            
            Assert.Empty(selected);

            grid.Dispose();
        }

        // â”€â”€ Test 4 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void VisionBroadphase_ExcludesTarget_OutsideFOVCone()
        {
            // Arrange
            var world  = PerceptionTestWorldFactory.Create();
            var view   = (ISimulationView)world;
            var grid   = CreateTestGrid();

            // Observer facing east (Identity). FieldOfViewCos = cos(30Â°) â‰ 0.866.
            // A target due north has dot(forward=(1,0), dir=(0,1)) = 0 < 0.866 â†’ outside cone.
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity, // yaw=0 â†’ east
            });
            world.AddComponent(observer, new EntityInfo    { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor
            {
                VisionRange    = 200f,
                HearingRange   = 50f,
                FieldOfViewCos = MathF.Cos(MathF.PI / 6f), // 30Â° â†’ 60Â° full FOV
            });
            world.AddComponent(observer, new TargetMemory());

            // Target directly north â€” 90Â° off observer's forward axis.
            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform
            {
                Position = new Vector3(0f, 100f, 0f), // due north
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(target, new EntityInfo { ForceId = ForceId.Hostile });

            // Add target to grid at its position (within VisionRange, but outside FOV cone).
            grid.Clear();
            grid.Add(target, new Vector2(0f, 100f));

            var selected = Selected(view, grid, observer);

            // Assert â€” dot(east, north) = 0 < 0.866 â†’ outside FOV â†’ no event.
            
            Assert.Empty(selected);

            grid.Dispose();
        }

        // â”€â”€ Test 5 (DEBT-011 isolation proof) â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>
        /// DEBT-011: Proves that <see cref="VisionBroadphase"/> queries the injected
        /// local grid and does <b>not</b> perform a brute-force world scan.
        /// <para>
        /// Setup: two enemy entities are both within VisionRange and inside the FOV cone.
        /// The local grid contains only one of them. The assertion is that exactly one
        /// target is selected â€” for the entity that is in the grid.
        /// If it were scanning the world it would select both.
        /// </para>
        /// </summary>
        [Fact]
        public void VisionBroadphase_UsesLocalGrid_DoesNotBruteForce()
        {
            // Arrange
            var world  = PerceptionTestWorldFactory.Create();
            var view   = (ISimulationView)world;
            var grid   = CreateTestGrid();

            // Observer: Blue, at origin, facing east.
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor
            {
                VisionRange    = 200f,
                HearingRange   = 50f,
                FieldOfViewCos = MathF.Cos(MathF.PI / 6f), // cos(30Â°) â€” 60Â° full FOV
            });
            world.AddComponent(observer, new TargetMemory());

            // Target A: in the world AND in the grid.
            var targetA = world.CreateEntity();
            world.AddComponent(targetA, new SimTransform
            {
                Position = new Vector3(50f, 0f, 0f), // due east â€” inside FOV
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(targetA, new EntityInfo { ForceId = ForceId.Hostile }); // Red

            // Target B: in the world but NOT in the grid.
            var targetB = world.CreateEntity();
            world.AddComponent(targetB, new SimTransform
            {
                Position = new Vector3(80f, 0f, 0f), // also due east â€” inside FOV
                Rotation = Quaternion.Identity,
            });
            world.AddComponent(targetB, new EntityInfo { ForceId = ForceId.Hostile }); // Red

            // Local grid contains only Target A.
            grid.Clear();
            grid.Add(targetA, new Vector2(50f, 0f));
            // Target B is intentionally NOT added to the grid.

            var selected = Selected(view, grid, observer);

            // Assert: only one LosCheckRequest â€” for Target A.
            // If it were scanning the world it would select both enemies.
            
            Assert.Single(selected);
            Assert.Equal(targetA,  selected[0]);

            grid.Dispose();
        }
        // ── CE-3032 ─────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐ CE-3032 — over the cap the NEAREST hostiles win, and friendlies never take a slot. 🔴 The broadphase used
        /// to keep the first 256 neighbours the cell scan reached, friendlies included, so a near enemy could be lost
        /// to a far one. 40 hostiles + 40 friendlies, all in range ⇒ exactly the 32 nearest hostiles are checked.
        /// </summary>
        [Fact]
        public void VisionBroadphase_OverTheCap_ChecksTheNearestHostiles_FriendliesTakeNoSlot_CE3032()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var grid  = CreateTestGrid();
            grid.Clear();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = new Vector3(250f, 250f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor { VisionRange = 240f, FieldOfViewCos = -1f });

            var hostiles = new System.Collections.Generic.List<(Entity E, float D)>();
            for (int i = 0; i < 40; i++)
            {
                // Hostiles on a spiral, distances 10..205 m; friendlies placed CLOSER than every hostile.
                float d = 10f + i * 5f, a = i * 0.7f;
                var h = world.CreateEntity();
                var hp = new Vector2(250f + d * MathF.Cos(a), 250f + d * MathF.Sin(a));
                world.AddComponent(h, new SimTransform { Position = new Vector3(hp, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(h, new EntityInfo { ForceId = ForceId.Hostile });
                grid.Add(h, hp);
                hostiles.Add((h, d));

                var f = world.CreateEntity();
                var fp = new Vector2(250f + 2f * MathF.Cos(a), 250f + 2f * MathF.Sin(a));
                world.AddComponent(f, new SimTransform { Position = new Vector3(fp, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(f, new EntityInfo { ForceId = ForceId.Friend });
                grid.Add(f, fp);
            }

            var selected = Selected(view, grid, observer);

            
            Assert.Equal(VisionBroadphase.MaxCandidatesPerObserver, selected.Count);
            var expected = new System.Collections.Generic.HashSet<Entity>();
            for (int i = 0; i < VisionBroadphase.MaxCandidatesPerObserver; i++) expected.Add(hostiles[i].E);
            foreach (var e in selected) Assert.Contains(e, expected);

            grid.Dispose();
        }

        /// <summary>
        /// ⭐ CE-3032 — the coarse index finds exactly what the fine grid holds: a target just inside the range on a
        /// coarse-cell boundary is checked, one just outside is not, and an entity in the world but not in the grid is
        /// still not seen (the grid stays the source of truth).
        /// </summary>
        [Fact]
        public void VisionBroadphase_CoarseIndex_RangeEdgesAndGridMembership_CE3032()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var grid  = CreateTestGrid();
            grid.Clear();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = new Vector3(49.5f, 10f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor { VisionRange = 100f, FieldOfViewCos = -1f });

            Entity Hostile(float x, float y, bool inGrid)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(e, new EntityInfo { ForceId = ForceId.Hostile });
                if (inGrid) grid.Add(e, new Vector2(x, y));
                return e;
            }
            var inside   = Hostile(149.5f, 10f, true);   // exactly 100 m — inclusive, in the next coarse cells
            var outside  = Hostile(149.6f, 10f, true);   // 100.1 m
            var notInGrid = Hostile(60f, 10f, false);

            var selected = Selected(view, grid, observer);


            Assert.Single(selected);
            Assert.Equal(inside, selected[0]);
            _ = outside; _ = notInGrid;
            grid.Dispose();
        }

        // ── CE-3146 — the chain guard ────────────────────────────────────────

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3146</c> — <b>a MALFORMED grid chain must not hang <see cref="VisionBroadphase.Rebuild"/>.</b>
        /// 📌 The user reported the editor "easily gets stuck, looping inside Rebuild"; the walk follows the perception
        /// grid's intrusive linked list and terminates only when that list does.
        /// <para>⚠ <b>This rail HANGS FOREVER without the guard</b> — that is the point, and it is why it carries an
        /// explicit timeout rather than just calling Rebuild: a plain call would wedge the whole test run instead of
        /// failing it. ⭐ The red-proof is to delete the `steps > slotCapacity` branch and watch this time out.</para>
        /// </summary>
        [Fact]
        public void CE3146_ASelfCyclingGridChain_DoesNotHangRebuild()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var grid  = CreateTestGrid();
            try
            {
                var target = world.CreateEntity();
                world.AddComponent(target, new SimTransform { Position = new Vector3(100f, 0f, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(target, new EntityInfo  { ForceId = ForceId.Hostile });
                grid.Add(target, new Vector2(100f, 0f));

                // Corrupt the list exactly as a double-handed-out slot would: the cell's head points at itself.
                int corruptedCell = -1;
                for (int c = 0; c < grid.Width * grid.Height; c++)
                {
                    if (grid.GridHead[c] >= 0) { corruptedCell = c; break; }
                }
                Assert.True(corruptedCell >= 0, "the target was not inserted — the fixture, not the guard, is wrong");
                int head = grid.GridHead[corruptedCell];
                grid.GridNext[head] = head;          // 🔴 self-cycle

                var broadphase = new VisionBroadphase();
                var rebuilt = System.Threading.Tasks.Task.Run(() => broadphase.Rebuild(view, grid));

                Assert.True(rebuilt.Wait(TimeSpan.FromSeconds(10)),
                    "Rebuild did not return within 10 s on a self-cycling chain — the CE-3146 guard is missing or "
                  + "its bound is wrong, and the editor will hang here.");
                Assert.Null(rebuilt.Exception);      // ⛔ it must DEGRADE, not throw: this runs on a module thread
            }
            finally
            {
                grid.Dispose();
            }
        }

        // ── CE-1055 — one broadphase per calling thread ─────────────────────────────

        /// <summary>A world with a Blue observer at the origin facing east and a Red target 100 m east — the same entity
        /// handles in every world built by it, so one grid serves all of them.</summary>
        private static (EntityRepository World, Entity Observer, Entity Target) DuelWorld()
        {
            var world = PerceptionTestWorldFactory.Create();
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform { Position = new Vector3(100f, 0f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(target, new EntityInfo { ForceId = ForceId.Hostile });
            return (world, observer, target);
        }

        /// <summary>⭐ CE-1055 — the map's gizmo asks the AI's generator with ITS view on ITS thread: that must not rebuild the
        /// solver's broadphase. Owner (view 1) → a second thread (view 2) → owner again, same tick: the owner's index is
        /// reused (2 rebuilds in all, not 3) and the second thread got its own.</summary>
        [Fact]
        public void CE1055_ASecondThreadWithItsOwnView_NeverRebuildsTheOwnersBroadphase()
        {
            var (w1, _, target) = DuelWorld();
            var (w2, _, _) = DuelWorld();
            var grid = CreateTestGrid();
            try
            {
                grid.Clear();
                grid.Add(target, new Vector2(100f, 0f));
                var cache = new BroadphaseCache();

                var owner = cache.For(w1, grid);
                VisionBroadphase? other = null;
                var t = new System.Threading.Thread(() => other = cache.For(w2, grid));
                t.Start(); t.Join();
                var ownerAgain = cache.For(w1, grid);

                Assert.Equal(2, cache.Rebuilds);
                Assert.Same(owner, ownerAgain);
                Assert.NotSame(owner, other);
            }
            finally { grid.Dispose(); w1.Dispose(); w2.Dispose(); }
        }

        /// <summary>⭐ CE-1055 — the measured fault's shape: two threads, two views, one cache, rebuilding and selecting at
        /// once. Every select finds the target and nothing throws (before: "a concurrent update … corrupted its state").</summary>
        [Fact]
        public void CE1055_TwoThreadsRebuildingAndSelectingAtOnce_NeverCorruptEachOther()
        {
            var (w1, o1, target) = DuelWorld();
            var (w2, o2, _) = DuelWorld();
            var grid = CreateTestGrid();
            try
            {
                grid.Clear();
                grid.Add(target, new Vector2(100f, 0f));
                var cache = new BroadphaseCache();
                Exception? fault = null;
                int misses = 0;
                void Loop(EntityRepository w, Entity observer)
                {
                    try
                    {
                        for (int i = 0; i < 2000; i++)
                        {
                            w.Tick();   // a new tick each pass ⇒ a rebuild each pass, like a solver run per frame
                            int n = 0;
                            foreach (var _ in cache.For(w, grid).Select(w, observer, 200f, -1f)) n++;
                            if (n != 1) System.Threading.Interlocked.Increment(ref misses);
                        }
                    }
                    catch (Exception ex) { fault ??= ex; }
                }
                var a = new System.Threading.Thread(() => Loop(w1, o1));
                var b = new System.Threading.Thread(() => Loop(w2, o2));
                a.Start(); b.Start(); a.Join(); b.Join();

                Assert.Null(fault);
                Assert.Equal(0, misses);
            }
            finally { grid.Dispose(); w1.Dispose(); w2.Dispose(); }
        }
    
        /// <summary>⭐ M7 (DESIGN_FPV_Drone §1, §5) — a drone straight ABOVE the observer is a candidate: it has no horizontal bearing, and the
        /// old 2-D "degenerate" test dropped it (so it was neither seen nor heard). The observer itself is still skipped.</summary>
        [Fact]
        public void M7_ADroneOverhead_IsInTheBroadphase()
        {
            var world = PerceptionTestWorldFactory.Create();
            var grid = CreateTestGrid();
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor { VisionRange = 200f, HearingRange = 50f, FieldOfViewCos = MathF.Cos(MathF.PI / 6f) });
            world.AddComponent(observer, new TargetMemory());
            var drone = world.CreateEntity();
            world.AddComponent(drone, new SimTransform { Position = new Vector3(0f, 0f, 60f), Rotation = Quaternion.Identity });
            world.AddComponent(drone, new EntityInfo { ForceId = ForceId.Hostile });
            grid.Clear();
            grid.Add(observer, Vector2.Zero);
            grid.Add(drone, Vector2.Zero);

            var selected = Selected(world, grid, observer);
            Assert.Equal(new[] { drone }, selected.ToArray());
            grid.Dispose();
        }


        /// <summary>
        /// ⭐ <c>CE-3252</c> (LD-2) — the cone is around the EYES: a man facing east whose head is turned 60° left sees the enemy to
        /// his north-west-ish (60°) and no longer the one dead ahead (60° cone). With no look the cone is the body's, as before.
        /// ✅ Red-proof: read the body rotation in <c>VisionBroadphase.Select</c> ⇒ he still sees ahead and not left.
        /// </summary>
        [Fact]
        public void CE3252_TheConeIsAroundTheEyes_NotTheChest()
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Look.LookState>())
                world.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            var grid = CreateTestGrid();
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });   // body east
            world.AddComponent(observer, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(observer, new PerceptionReceptor { VisionRange = 200f, HearingRange = 50f, FieldOfViewCos = MathF.Cos(MathF.PI / 6f) });
            world.AddComponent(observer, new TargetMemory());
            Entity Enemy(float x, float y)
            {
                var t = world.CreateEntity();
                world.AddComponent(t, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(t, new EntityInfo { ForceId = ForceId.Hostile });
                grid.Add(t, new Vector2(x, y));
                return t;
            }
            grid.Clear();
            var ahead = Enemy(100f, 0f);
            var left = Enemy(50f, 86.6f);   // 60° left

            Assert.Equal(new[] { ahead }, Selected(world, grid, observer).ToArray());
            world.AddComponent(observer, new Fdp.Toolkit.Perception.Look.LookState { HasTarget = 1, HeadYaw = (Fdp.Core.Angle)(MathF.PI / 3f) });
            Assert.Equal(new[] { left }, Selected(world, grid, observer).ToArray());
            grid.Dispose();
        }
    
        /// <summary>⭐ CE-5101 (sparse terrain B8a, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §15.3) — a 40 km world (today's 300² grid stretched to 133 m cells) with a
        /// crowd of 300 in one square km and 100 scattered: for observers at every range from 300 m to 30 km, the OCCUPIED walk selects exactly the
        /// box walk's candidates, in the same order (row-major both) — no golden can move.</summary>
        [Fact]
        public void CE5101_OccupiedWalk_SelectsExactlyWhatTheBoxWalkSelects_InTheSameOrder()
        {
            var (world, grid, observers) = WideWorld(seed: 5101);
            var occupied = new VisionBroadphase(); occupied.Rebuild(world, grid);
            var box = new VisionBroadphase { ForceBoxWalk = true }; box.Rebuild(world, grid);
            int compared = 0, underCap = 0;
            foreach (var (obs, range) in observers)
            {
                var a = occupied.Select(world, obs, range, -1f).ToArray();
                var b = box.Select(world, obs, range, -1f).ToArray();
                Assert.Equal(b, a);
                if (a.Length > 1 && a.Length < VisionBroadphase.MaxCandidatesPerObserver) underCap++;
                compared += a.Length;
            }
            Assert.True(compared > 100, $"the scene must actually select something ({compared})");
            Assert.True(underCap >= 2, $"at least two observers must compare in WALK order, under the cap ({underCap})");
            grid.Dispose();
        }

        /// <summary>⭐ CE-5101 — a 30 km observer over a sparse world: the occupied walk costs well under 0.2 ms (the box walk visits 1.44 M coarse cells),
        /// and a steady-state Select allocates nothing (CLAUDE.md, hot path).</summary>
        [Fact]
        public void CE5101_A30kmQuery_IsFast_AndAllocatesNothing()
        {
            var (world, grid, observers) = WideWorld(seed: 7);
            var bp = new VisionBroadphase(); bp.Rebuild(world, grid);
            var (obs, _) = observers[0];
            for (int w = 0; w < 50; w++) bp.Select(world, obs, 30000f, -1f);
            var sw = System.Diagnostics.Stopwatch.StartNew();   // ⚠ before the counter: the Stopwatch object itself is an allocation
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) bp.Select(world, obs, 30000f, -1f);
            sw.Stop();
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            var boxBp = new VisionBroadphase { ForceBoxWalk = true }; boxBp.Rebuild(world, grid);
            for (int w = 0; w < 5; w++) boxBp.Select(world, obs, 30000f, -1f);
            long b0 = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 200; i++) boxBp.Select(world, obs, 30000f, -1f); long b1 = GC.GetAllocatedBytesForCurrentThread();
            Assert.True(a1 - a0 == 0, $"the occupied walk allocated {(a1 - a0) / 200} B per Select (the box walk on the same query: {(b1 - b0) / 200} B)");
            double ms = sw.Elapsed.TotalMilliseconds / 200;
            Assert.True(ms < 0.2, $"a 30 km Select took {ms:F3} ms (the box walk: ~7.7 ms, §9d M-3)");
            grid.Dispose();
        }

        private static (Fdp.Core.EntityRepository World, SpatialHashGrid Grid, System.Collections.Generic.List<(Entity, float)> Observers) WideWorld(int seed)
        {
            var world = PerceptionTestWorldFactory.Create();
            // ⭐ today's real shape: the fixed 300² grid STRETCHED over 40 km (133 m cells) — one fine cell's bodies fall in several coarse rows, so the
            //   rebuild meets coarse cells OUT of row-major order (a grid with the coarse cell's own 50 m would hide a missing sort)
            var grid = SpatialHashGrid.Create(300, 300, 40000f / 300f, 1000, Allocator.Persistent, -20000f, -20000f);
            grid.Clear();
            var rng = new Random(seed);
            void Put(float x, float y, ForceId force)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(e, new EntityInfo { ForceId = force });
                grid.Add(e, new Vector2(x, y));
            }
            for (int i = 0; i < 300; i++) Put(3000f + (float)rng.NextDouble() * 1000f, -2000f + (float)rng.NextDouble() * 1000f, i % 2 == 0 ? ForceId.Hostile : ForceId.Friend);
            for (int i = 0; i < 100; i++) Put(-19000f + (float)rng.NextDouble() * 38000f, -19000f + (float)rng.NextDouble() * 38000f, ForceId.Hostile);
            var observers = new System.Collections.Generic.List<(Entity, float)>();
            foreach (var range in new[] { 30000f, 300f, 800f, 2000f, 5000f, 12000f })
            {
                var o = world.CreateEntity();
                float ox = 3500f + (float)rng.NextDouble() * 200f, oy = -1500f + (float)rng.NextDouble() * 200f;
                world.AddComponent(o, new SimTransform { Position = new Vector3(ox, oy, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)rng.NextDouble() * 6f) });
                world.AddComponent(o, new EntityInfo { ForceId = ForceId.Friend });
                world.AddComponent(o, new PerceptionReceptor { VisionRange = range, HearingRange = 50f, FieldOfViewCos = -1f });
                world.AddComponent(o, new TargetMemory());
                observers.Add((o, range));
            }
            // ⭐ and observers FAR from the crowd, whose candidates stay under MaxCandidatesPerObserver: Select keeps them in WALK order (over the cap it
            //   re-sorts by distance, which would hide an order defect)
            foreach (var range in new[] { 3000f, 6000f, 9000f, 12000f })
            {
                var o = world.CreateEntity();
                world.AddComponent(o, new SimTransform { Position = new Vector3(-15000f, 15000f, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(o, new EntityInfo { ForceId = ForceId.Friend });
                world.AddComponent(o, new PerceptionReceptor { VisionRange = range, HearingRange = 50f, FieldOfViewCos = -1f });
                world.AddComponent(o, new TargetMemory());
                observers.Add((o, range));
            }
            {   // ⭐ the case a missing SORT breaks: two enemies in ONE 133 m fine row — the left one in a HIGHER coarse row (y 120 → row 2) than the right
                //   one (y 10 → row 0), so the rebuild's fine-row walk meets row 2 before row 0. Row-major is row 0 first; an observer sees only these two.
                Put(-500f, 120f, ForceId.Hostile); Put(500f, 10f, ForceId.Hostile);
                var o = world.CreateEntity();
                world.AddComponent(o, new SimTransform { Position = new Vector3(0f, 60f, 0f), Rotation = Quaternion.Identity });
                world.AddComponent(o, new EntityInfo { ForceId = ForceId.Friend });
                world.AddComponent(o, new PerceptionReceptor { VisionRange = 1000f, HearingRange = 50f, FieldOfViewCos = -1f });
                world.AddComponent(o, new TargetMemory());
                observers.Add((o, 1000f));
            }
            return (world, grid, observers);
        }
}
}

using System;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using Fdp.Toolkit.Physics.Components;
using Fdp.Core;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// Integration tests for <see cref="SpatialHashSystem"/>.
    ///
    /// <para>BATCH-05 Task 2: <see cref="SpatialHashSystem"/> now filters on
    /// <c>PhysicsCollider</c> (component ID <see cref="GlobalComponentIds.PhysicsCollider"/>)
    /// alongside <see cref="SimTransform"/>.  Entities without a physics collider are excluded
    /// from the broadphase grid to avoid unnecessary CPU insertion cost.</para>
    /// </summary>
    public class SpatialHashSystemTests
    {
        /// <summary>
        /// BATCH-05 Task 2: <see cref="SpatialHashSystem"/> indexes entities that have
        /// both <see cref="SimTransform"/> and a <c>PhysicsCollider</c>.
        /// An entity with <see cref="SimTransform"/> but no collider must NOT appear in the grid.
        /// An entity with <see cref="SimTransform"/> AND a collider MUST appear in the grid.
        /// </summary>
        [Fact]
        public void SpatialHashSystem_IndexesEntity_WithSimTransformButNoVehicleState()
        {
            // Arrange
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();

            var sys = new SpatialHashSystem();

            // Entity WITH collider — must be indexed.
            var collidable = repo.CreateEntity();
            repo.AddComponent(collidable, new SimTransform
            {
                Position = new Vector3(100f, 100f, 0f),
                Rotation = Quaternion.Identity,
            });
            repo.AddComponent(collidable, new PhysicsCollider { Radius = 2.0f });

            // Entity WITHOUT collider — must NOT be indexed (non-collidable camera / waypoint).
            var nonCollidable = repo.CreateEntity();
            repo.AddComponent(nonCollidable, new SimTransform
            {
                Position = new Vector3(100f, 100f, 0f),
                Rotation = Quaternion.Identity,
            });
            // Deliberately NOT adding PhysicsCollider.

            // Act
            sys.Execute(repo, 0.016f);

            // Assert: grid singleton exists.
            Assert.True(repo.HasSingleton<SpatialGridData>(),
                "SpatialHashSystem must publish a SpatialGridData singleton.");

            var gridData = repo.GetSingleton<SpatialGridData>();

            Span<(Entity foundEntity, Vector2 pos)> results =
                stackalloc (Entity, Vector2)[10];
            int count = gridData.Grid.QueryNeighbors(
                new Vector2(100f, 100f), radius: 1f, results);

            // Only the collidable entity is indexed.
            Assert.Equal(1, count);
            Assert.Equal(collidable, results[0].foundEntity);

            // Cleanup
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ CE-3018 (W9) — the collider grid FOLLOWS the resident terrain. An entity outside today's [-750,750)² is
        /// invisible to avoidance until a terrain that contains it is resident; a terrain INSIDE the default extent
        /// changes nothing (same origin, same cell).
        /// </summary>
        [Fact]
        public void ColliderGrid_RebasesToTheResidentTerrain_CE3018()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            var sys = new SpatialHashSystem();
            var far = repo.CreateEntity();
            repo.AddComponent(far, new SimTransform { Position = new Vector3(2000f, 100f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(far, new PhysicsCollider { Radius = 1f });

            int Hits()
            {
                Span<(Entity entity, Vector2 pos)> hits = stackalloc (Entity, Vector2)[4];
                return repo.GetSingleton<SpatialGridData>().Grid.QueryNeighbors(new Vector2(2000f, 100f), 1f, hits);
            }

            sys.Execute(repo, 0.016f);
            Assert.Equal(0, Hits());                                   // the defect: silently missing
            var dflt = sys.Geometry;

            repo.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
                { BoundsMin = new Vector2(0f, 0f), BoundsMax = new Vector2(200f, 200f) });
            sys.Execute(repo, 0.016f);
            Assert.Equal(dflt, sys.Geometry);                          // fits ⇒ unchanged

            repo.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
                { BoundsMin = new Vector2(0f, 0f), BoundsMax = new Vector2(2500f, 500f) });
            sys.Execute(repo, 0.016f);
            Assert.Equal(1, Hits());
            Assert.Equal(dflt.OriginX, sys.Geometry.OriginX);          // only the side the terrain leaves moved
            Assert.Equal(dflt.CellSize, sys.Geometry.CellSize);       // ⭐ CE-5099 — more cells, not coarser ones
            Assert.True(sys.Geometry.Width > dflt.Width);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2193</c> (DESIGN_Terrain_World §4.4; behaviors' handoff) — a collider the grid cannot place is SAID, once: at (2 000, 0) on
        /// the ±750 m default grid it is dropped every frame (<c>Dropped</c> 1) and warned about exactly once over 100 frames; one at (100, 0)
        /// is never warned about; a terrain re-fit that covers it again stops the drop. 🔴 Red-proof: before CE-2193 <c>Add</c> returned
        /// nothing and the drop had no count and no word.
        /// </summary>
        [Fact]
        public void CE2193_AColliderOutsideTheGrid_IsWarnedAboutOnce_AndARefitThatCoversItStopsTheDrop()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            var sys = new SpatialHashSystem();
            foreach (var x in new[] { 2000f, 100f })
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                repo.AddComponent(e, new PhysicsCollider { Radius = 1f });
            }

            for (int i = 0; i < 100; i++) sys.Execute(repo, 0.016f);
            Assert.Equal(1, sys.Dropped);
            Assert.Equal(1, sys.Warnings);

            repo.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
                { BoundsMin = new Vector2(-100f, -100f), BoundsMax = new Vector2(2500f, 500f) });
            sys.Execute(repo, 0.016f);
            Assert.Equal(0, sys.Dropped);
            Assert.Equal(1, sys.Warnings);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-10006</c> (air combat AC-8, R-10029) — an AIRCRAFT beyond the grid is kept aside for the rounds (<c>AirOutside</c>, in the
        /// published <see cref="SpatialGridData"/>), never counted as dropped nor warned about; a GROUND unit at the same place is still the
        /// authoring error CE-2193 says (dropped, warned). 🔴 Red-proof (mutant, run): the aircraft branch removed ⇒ Dropped 2, AirOutside 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE10006_AnAircraftBeyondTheGrid_IsKeptForTheRounds_AGroundUnitIsStillDropped()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            Entity At(float x, Fdp.Toolkit.Tkb.Domain.LocomotionClass c)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 2000f), Rotation = Quaternion.Identity });
                repo.AddComponent(e, new PhysicsCollider { Radius = 2f, Height = 4.9f });
                repo.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = c });
                return e;
            }
            var jet = At(3000f, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing);
            At(-3000f, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked);
            At(100f, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing);   // inside: in the grid as before
            var sys = new SpatialHashSystem();
            sys.Execute(repo, 0.016f);
            Assert.Equal(1, sys.Dropped);      // the tank
            Assert.Equal(1, sys.Warnings);
            Assert.Equal(1, sys.AirOutside);   // the jet
            var data = repo.GetSingleton<SpatialGridData>();
            Assert.Equal(1, data.AirOutsideCount);
            Assert.Equal(jet, data.AirOutside[0]);
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c (R-271) — the collider hash (the door for bullets, near misses, the radius search, network raycasts
        /// and avoidance) leaves out a passenger inside an ENCLOSED vehicle and keeps one on an OPEN cabin. 📄 DESIGN_Entity_Interactions §7.2a.</summary>
        [Fact]
        public void CE3110_I2c_AnEnclosedPassenger_IsNotInTheColliderHash_AnExposedOneIs()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            Entity At(float x) { var e = repo.CreateEntity(); repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 100f, 0f), Rotation = Quaternion.Identity }); repo.AddComponent(e, new PhysicsCollider { Radius = 0.5f }); return e; }
            var apc = At(100f);
            var enclosed = At(100.2f);
            repo.AddComponent(enclosed, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = apc, Exposed = 0 });
            var exposed = At(100.4f);
            repo.AddComponent(exposed, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = apc, Exposed = 1 });

            new SpatialHashSystem().Execute(repo, 0.016f);

            Span<(Entity foundEntity, Vector2 pos)> results = stackalloc (Entity, Vector2)[10];
            int count = repo.GetSingleton<SpatialGridData>().Grid.QueryNeighbors(new Vector2(100f, 100f), 2f, results);
            var found = results.Slice(0, count).ToArray().Select(r => r.foundEntity).ToList();
            Assert.Contains(apc, found);
            Assert.Contains(exposed, found);
            Assert.DoesNotContain(enclosed, found);
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-2163</c> — a ROUND IN FLIGHT is not in the collider hash (<c>PhysicalPresence.IsHidden</c>): it searches the
        /// hash, it is never found in it. The body it was fired at, standing beside it, is.</summary>
        [Fact]
        public void CE2163_ARoundInFlight_IsNotInTheColliderHash()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            Entity At(float x, float r) { var e = repo.CreateEntity(); repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 100f, 0f), Rotation = Quaternion.Identity }); repo.AddComponent(e, new PhysicsCollider { Radius = r }); return e; }
            var soldier = At(100f, 0.4f);
            var round = At(101f, 0.05f);
            repo.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = soldier });

            new SpatialHashSystem().Execute(repo, 0.016f);

            Span<(Entity foundEntity, Vector2 pos)> results = stackalloc (Entity, Vector2)[10];
            int count = repo.GetSingleton<SpatialGridData>().Grid.QueryNeighbors(new Vector2(100f, 100f), 2f, results);
            var found = results.Slice(0, count).ToArray().Select(r => r.foundEntity).ToList();
            Assert.Contains(soldier, found);
            Assert.DoesNotContain(round, found);
            repo.Dispose();
        }
    
        /// <summary>⭐ CE-5099 — the grown collider grid (≈ 17 MB at its cap, native memory with no finalizer) is FREED when its module is disposed; disposing twice is
        /// harmless. 🔴 Red-proof: the module not disposing its systems ⇒ the system stays undisposed (17 MB leaked per world).</summary>
        [Fact]
        public void CE5099_TheModuleFreesItsColliderGrid()
        {
            var module = new Fdp.Toolkit.CarKinem.Modules.GroundKinematicsModule();
            SpatialHashSystem? spatial = null;
            foreach (var sys in module.SimulationSystems) if (sys is SpatialHashSystem s) spatial = s;
            Assert.NotNull(spatial);
            Assert.False(spatial!.IsDisposed);
            module.Dispose();
            Assert.True(spatial.IsDisposed);
            module.Dispose();
            spatial.Dispose();
        }
}
}

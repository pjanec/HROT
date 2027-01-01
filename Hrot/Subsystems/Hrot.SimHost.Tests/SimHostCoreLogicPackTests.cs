using System.Linq;
using System;
using CarKinem.Core;
using CarKinem.Formation;
using CarKinem.Road;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.CarKinem.Systems;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Systems;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Physics;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Systems;
using Fdp.Toolkit.Replication.Services;
using Hrot.Common.Systems;
using Hrot.SimHost;
using Hrot.SimHost.Systems;
using Fdp.ModuleHost;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Unit tests for <see cref="SimHostCoreLogicPack"/> (PACK2-P001).
    /// </summary>
    public class SimHostCoreLogicPackTests
    {
        // Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬ World factory Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬

        private static EntityRepository CreateEmptyWorld()
        {
            var world = new EntityRepository();

            // Behavior / locomotion
            world.RegisterComponent<BehaviorState>();
            world.RegisterComponent<LocomotionChannel>();
            world.RegisterComponent<WeaponChannel>();
            world.RegisterComponent<InteractionChannel>();
            world.RegisterComponent<ActorCapabilityState>();
            world.RegisterComponent<PreviousCapabilities>();
            world.RegisterComponent<PassengerBuffer>();
            world.RegisterComponent<IsEmbarkedTag>();

            // Perception
            world.RegisterComponent<EntityInfo>();
            world.RegisterComponent<PerceptionReceptor>();
            world.RegisterComponent<TargetMemory>();

            // Combat & Physics
            world.RegisterComponent<PhysicsCollider>();
            world.RegisterComponent<WeaponState>();
            world.RegisterComponent<Health>();
            world.RegisterComponent<BallisticProjectile>();

            // Core simulation (Fdp.Core + CarKinem)
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<SimVelocity>();
            world.RegisterComponent<VehicleState>();
            world.RegisterComponent<VehicleParams>();
            world.RegisterComponent<NavState>();
            world.RegisterComponent<FormationController>();

            // Navigation CQRS
            world.RegisterComponent<NavigationIntent>();
            world.RegisterComponent<NavigationApplied>();   // ⭐ R-3039 S1 — what the bridge already applied
            world.RegisterComponent<NavigationStatus>();
            world.RegisterComponent<FrustrationTicks>();

            // GlobalTime singleton
            world.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });

            var physicsModule = new PhysicsToolkitModule();
            physicsModule.Initialize(world);

            return world;
        }

        private static void DisposeRaycastBatchData(EntityRepository world)
        {
            if (world.HasSingleton<RaycastBatchData>())
            {
                ref var batch = ref world.GetSingleton<RaycastBatchData>();
                if (batch.Hits.IsCreated) batch.Hits.Dispose();
            }
        }

        // Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬ Tests Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬

        /// <summary>
        /// All four sub-module system sets register without error, and a single-frame
        /// pump does not throw on an empty world.
        /// </summary>
        // A (Stale Test TH-3): EqsResultUpdateSystem added to SimHostCoreLogicPack simList;
        // SimulationSystems count corrected from 8 to 9.
        /// <summary>
        /// ⭐ <c>CE-3719</c> (DESIGN_Buried_Buildings_And_Moving_Rooms §7.3a) — the ONE carry is cross-role: the Interactions capability puts it in the
        /// post-simulation tier of EVERY host (as EmbarkedStateSystem), and the muscle pack does not add a second one. 🔴 Red-proof: the carry left
        /// out of Interactions ⇒ red.
        /// </summary>
        [Fact]
        public void CE3719_EveryHost_CarriesItsPassengers_OnceInItsPostSimulationTier()
        {
            using var world = CreateEmptyWorld();
            var pack = new SimHostCoreLogicPack(new NetworkEntityMap(), roadNetwork: new RoadNetworkBuilder().Build(10f, 10, 10), trajectoryPool: new TrajectoryPoolManager());
            Assert.DoesNotContain(pack.PostSimulationSystems, s => s is Fdp.Toolkit.Terrain.CarrySystem);
            var input = new System.Collections.Generic.List<IEcsModuleSystem>(); var sim = new System.Collections.Generic.List<IEcsModuleSystem>(); var post = new System.Collections.Generic.List<IEcsModuleSystem>();
            new Hrot.Common.Infrastructure.CoreInfrastructureCapabilities.Interactions().PopulateSystems(null!, input, sim, post);
            Assert.Single(post, s => s is Fdp.Toolkit.Terrain.CarrySystem);
            Assert.Contains(input, s => s is Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem);
        }

        [Fact]
        public void SimHostCoreLogicPack_EmptyWorld_AllSystemsRegisterAndRunWithoutException()
        {
            // Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬ Arrange Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬Ă˘â€ťâ‚¬
            using var world = CreateEmptyWorld();
            var entityMap        = new NetworkEntityMap();
            var roadNetwork      = new RoadNetworkBuilder().Build(10f, 10, 10);
            var trajectoryPool   = new TrajectoryPoolManager();

            var pack = new SimHostCoreLogicPack(
                entityMap,
                roadNetwork:    roadNetwork,
                trajectoryPool: trajectoryPool);

            var view = (ISimulationView)world;
            var ex = Record.Exception(() =>
            {
                foreach (var s in pack.InputSystems)          s.Execute(view, 0.016f);
                foreach (var s in pack.SimulationSystems)     s.Execute(view, 0.016f);
                foreach (var s in pack.PostSimulationSystems) s.Execute(view, 0.016f);
            });

            Assert.Null(ex);

            // Verify system counts match expected numbers from sub-module implementations:
            // CombatModule: WeaponTaskDispatcherSystem (⭐ WL-2, the weapon muscle), FireProcessingSystem, RaycastSolverSystem,
            //   HitResolutionSystem (input=4)
            // PersonalRouteAuthoringSystem (input=1) -- InputSystems total = 5
            Assert.Equal(5, pack.InputSystems.Count);

            // CombatModule: no systems in sim (sim=0)
            // DamageAssessmentModule: DamageCalculationSystem (sim=1)
            // Navigation bridges: NavigationIntentBridgeSystem, RouteTrajectorySyncSystem (sim=2)
            // GroundKinematicsModule.SimulationSystems: SpatialHashSystem, FormationTargetSystem,
            //   VehicleCommandSystem, NavigationExecutionSystem (sim=4)
            // ⭐⭐ CE-221 — UnitHierarchySystem and EqsResultUpdateSystem are NO LONGER IN THIS PACK.
            //    They are cross-role infrastructure: no role selects them, every carrier appended
            //    them at the tail of Simulation, and carrying them here meant every Brain+Muscle
            //    node registered each twice — which killed the hosted Stride editor outright once
            //    [SingleInstance] made the duplicate loud. They now come from
            //    CoreInfrastructureCapabilities.UnitHierarchy / EqsResultUpdateCapability, declared
            //    once per plan, so the NODE still runs exactly one of each.
            //    ⇒ sim = 9 - 2 = 7.
            // ⭐ Buildings 5d-3 (2026-10-08) — +1: DoorPassageSystem in GroundKinematicsModule (stops at a closed door, opens it) ⇒ 8.
            // ⭐ Buildings Stage 6 (CE-1032, 2026-10-08) — +1: AreaEffectSystem in DamageAssessmentModule (blast and fragments) ⇒ 9.
            // ⭐ R-3039 S2 §7c (2026-10-22) — +1: TrajectoryRestoreSystem in GroundKinematicsModule (a restored mover's path is back) ⇒ 10.
            // ⭐ CE-4391 S-1 (2026-11-10) — +1: BuildingDamageSystem in DamageAssessmentModule (the breaches a burst decided, written into the building's damage entity) ⇒ 11.
            // ⭐ CE-4583 (2026-11-14) — +1: ShelledAreaSystem in DamageAssessmentModule (the shelled areas, from the same bursts) ⇒ 12.
            // ⭐ CE-4591 / CE-4603 / CE-4601 (terrain lane, 2026-11-14) — +4 in DamageAssessmentModule: GroundDamageSystem, CraterRegroundSystem, DozerCutSystem, TreeDamageSystem ⇒ 16.
            // ⭐ CE-4664 (terrain lane, 2026-11-18) — the count had gone stale at 16 while the pack grew to 22 (measured at 1d3d23356: +3 the minefield writers in
            //   DamageAssessmentModule — MinefieldStrikesSystem, PlaceKnowledgeSystem, MinefieldLanesSystem, CE-4624, terrain's own; +3 elsewhere since); +1 GroundHeatMarkSystem ⇒ 23.
            // ⭐ CE-2468 (backend, 2026-11-21) — stale again: +3 the flame lane's NapalmSystem, StructureFlameSystem, GroundFireSystem (CE-3487 / CE-3488, DamageAssessmentModule)
            //   and +2 UnderFireWriter, UnderFireSightSystem (UF-2 / UF-4) ⇒ 28.
            //   ⭐ CE-6512 (backend, 2026-12-05) — stale again at 29 (red at base f2c18948e, one system since added elsewhere); +1 PlaceRequestSystem in GroundKinematicsModule (a brain's request to put a body somewhere) ⇒ 30.
            //   ⭐ CE-3718 (backend, 2026-12-21) — stale again at 30: +1 SolidDamageSystem (CE-11116, 2026-12-14 — the solid buildings that collapse).
            Assert.Equal(37, pack.SimulationSystems.Count);   // ⭐ CE-13445 BayGrantSystem · ⭐ CE-3909 (flame §9.8) LiquidStreamSystem · ⭐ CE-3903 (flame §9 W-9): +1 FireSpreadSystem · ⭐ CE-3901 / CE-3900 (flame §9): +2 WaterJetSystem, FireDouseSystem (DamageAssessmentModule) · ⭐ CE-13077 (R-4): +1 DroneBatterySystem (the battery is the motion node's)
            // ⭐ CE-2468 — every system the pack registers declares its tick mode (CE-3293): 📌 UnderFireSightSystem shipped without one and every node aborted on its first frame
            //   while the pack's rails stayed green (they never reach the scheduler). 🔴 Red-proof: drop its [TickMode] ⇒ this throws naming it.
            foreach (var s in pack.InputSystems) Fdp.ModuleHost.Abstractions.TickModes.OfSystem(s.GetType());
            foreach (var s in pack.SimulationSystems) Fdp.ModuleHost.Abstractions.TickModes.OfSystem(s.GetType());
            Assert.Contains(pack.SimulationSystems, s => s is Fdp.Toolkit.Terrain.GroundHeatMarkSystem);
            Assert.Contains(pack.SimulationSystems, s => s is Fdp.Toolkit.Squad.DangerArea.ShelledAreaSystem);
            Assert.Contains(pack.SimulationSystems, s => s is Fdp.Toolkit.Combat.Systems.WaterJetSystem);   // ⭐ CE-3901
            Assert.Contains(pack.SimulationSystems, s => s is Fdp.Toolkit.Combat.Systems.FireDouseSystem);   // ⭐ CE-3900
            Assert.Contains(pack.SimulationSystems, s => s is Fdp.Toolkit.Combat.Systems.FireSpreadSystem);   // ⭐ CE-3903

            // ⛔ And assert the REMOVAL, so a silent re-add is caught rather than merely changing a
            //    count somebody would re-baseline.
            Assert.DoesNotContain(pack.SimulationSystems, s => s is UnitHierarchySystem);
            Assert.DoesNotContain(pack.SimulationSystems, s => s is EqsResultUpdateSystem);

            // CombatModule: BallisticsSystem (postSim=1)
            // GroundKinematicsModule.PostSimulationSystems: CarKinematicsSystem, LinearKinematicsSystem (postSim=2)
            Assert.NotEmpty(pack.PostSimulationSystems);
            Assert.Contains(pack.PostSimulationSystems, s => s is BallisticsSystem);
            Assert.Contains(pack.PostSimulationSystems, s => s is CarKinematicsSystem);
            Assert.Contains(pack.PostSimulationSystems, s => s is LinearKinematicsSystem);
            // ⭐ CE-2168 (Motion Domains MD-B) / M7 — the AIR domain beside the ground one (this pack is the SimHost's and the editor's
            //   Muscle): it moves the air bodies, then lets them meet what they fly into
            int air = pack.PostSimulationSystems.ToList().FindIndex(s => s is Fdp.Toolkit.Motion.AirMotionSystem);
            int impact = pack.PostSimulationSystems.ToList().FindIndex(s => s is Fdp.Toolkit.Motion.DroneImpactSystem);
            Assert.True(air >= 0 && impact > air, $"air motion at {air}, drone impact at {impact}");
            // ⭐ CE-13094 part 2 (MD-B) — and the NAVAL domain: the boats are moved on the same Muscle
            Assert.Contains(pack.PostSimulationSystems, s => s is Fdp.Toolkit.Motion.NavalMotionSystem);

            // Cleanup
            roadNetwork.Dispose();
            trajectoryPool.Dispose();
            DisposeRaycastBatchData(world);
        }

        /// <summary>
        /// Verifies that systems belonging to each of the four sub-modules are present
        /// in the appropriate groups.
        /// </summary>
        [Fact]
        public void SimHostCoreLogicPack_ContainsSystemsFromAllFourSubModules()
        {
            using var world      = CreateEmptyWorld();
            var entityMap        = new NetworkEntityMap();
            var pack             = new SimHostCoreLogicPack(entityMap);

            var inputSystems   = pack.InputSystems;
            var simSystems     = pack.SimulationSystems;
            var postSimSystems = pack.PostSimulationSystems;

            Assert.Contains(inputSystems,   s => s is FireProcessingSystem);
            Assert.Contains(inputSystems,   s => s is RaycastSolverSystem);
            Assert.Contains(inputSystems,   s => s is HitResolutionSystem);
            Assert.Contains(postSimSystems, s => s is BallisticsSystem);

            // DamageAssessmentModule systems
            Assert.Contains(simSystems, s => s is DamageCalculationSystem);
            Assert.Contains(simSystems, s => s is AreaEffectSystem);   // ⭐ CE-1032 W-5 — beside the direct hit
            Assert.Contains(simSystems, s => s is Fdp.Toolkit.Terrain.BuildingDamageSystem);   // ⭐ CE-4391 S-1 — after it: the breaches it decides

            // GroundKinematicsModule sim systems
            Assert.Contains(simSystems, s => s is SpatialHashSystem);
            // ⭐ CE-221 — UnitHierarchySystem is no longer pack content; the coverage moved to the
            //   capability that now supplies it, so it is asserted as ABSENT here rather than
            //   dropped silently. See CoreInfrastructureCapabilities.
            Assert.DoesNotContain(simSystems, s => s is UnitHierarchySystem);
            // GroundKinematicsModule post-sim systems
            Assert.Contains(postSimSystems, s => s is CarKinematicsSystem);
            Assert.Contains(postSimSystems, s => s is LinearKinematicsSystem);

            // AutonomousPerceptionModule: does not add systems to groups -- runs via Tick().
            Assert.Equal("SimHostCoreLogicPack", pack.Name);

            DisposeRaycastBatchData(world);
        }

        /// <summary>
        /// ⭐ <c>CE-3702</c> — the silent-default rail, on the CONSTRUCTED object: the pack's ground-kinematics module holds the ONE shared "terrain is settling" predicate in its paused clamp (not null), and it is false on a world with no live overlay.
        /// 🔴 Red-proof: the pack not passing it ⇒ null.
        /// </summary>
        [Fact]
        public void CE3702_ThePacksPausedClamp_HoldsTheSharedTerrainSettlingPredicate()
        {
            using var world = CreateEmptyWorld();
            var pack = new SimHostCoreLogicPack(new NetworkEntityMap());
            var held = pack.GroundKinematics.ClampWhilePaused.TerrainSettling;
            Assert.NotNull(held);
            Assert.Same(SimHostCoreLogicPack.TerrainSettling, held);
            Assert.False(held!(world), "no live overlay: not settling");
        }

        /// <summary>
        /// ⭐⭐ CE-221 — the coverage the two <c>DoesNotContain</c> assertions above gave up, re-homed
        /// rather than deleted: the node still runs <c>UnitHierarchySystem</c> and
        /// <c>EqsResultUpdateSystem</c>, they just arrive from the infrastructure capabilities instead of
        /// from the pack.
        ///
        /// <para>⭐ Asserting ONE of each is the whole point. Both systems carry
        /// <c>[SingleInstance]</c>, and a second copy is a corruption, not a wasted tick — a second
        /// <c>UnitHierarchySystem</c> re-reads the same non-destructive <c>CmdAssignSubordinate</c>
        /// events and appends a duplicate roster entry until legitimate assignments are rejected at
        /// capacity.</para>
        /// </summary>
        [Fact]
        public void TheInfrastructureCapabilitiesSupplyExactlyOneOfEachHoistedSystem()
        {
            var input      = new List<IEcsModuleSystem>();
            var simulation = new List<IEcsModuleSystem>();
            var postSim    = new List<IEcsModuleSystem>();

            new Hrot.Common.Infrastructure.CoreInfrastructureCapabilities.UnitHierarchy()
                .PopulateSystems(context: null!, input, simulation, postSim);
            new Hrot.SimHost.EqsResultUpdateCapability()
                .PopulateSystems(context: null!, input, simulation, postSim);

            Assert.Single(simulation.Where(s => s is UnitHierarchySystem));
            Assert.Single(simulation.Where(s => s is EqsResultUpdateSystem));

            // ⛔ Infrastructure contributes to Simulation only — a stray input/post-sim registration
            //    would change phase ordering on every host at once.
            Assert.Empty(input);
            Assert.Empty(postSim);
        }

        /// <summary>
        /// Verify that <see cref="SimHostCoreLogicPack"/> exposes accessible shared resources
        /// (TrajectoryPool and FormationTemplates) for composition-root wiring.
        /// </summary>
        [Fact]
        public void SimHostCoreLogicPack_ExposesSharedResources()
        {
            var entityMap = new NetworkEntityMap();
            var pack      = new SimHostCoreLogicPack(entityMap);

            Assert.NotNull(pack.TrajectoryPool);
            Assert.NotNull(pack.FormationTemplates);
        }

        /// <summary>
        /// TASK-CS004 integration test: SimHostComponentRegistry.RegisterAll registers
        /// UnitRoster and UnitSubordinate so their component tables are available.
        /// </summary>
        [Fact]
        public void SimHostComponentRegistry_RegisterAll_ProvidesUnitHierarchyComponentTables()
        {
            var world = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(world);

            Assert.NotNull(world.GetComponentTable<Fdp.Core.CommandHierarchy.UnitRoster>());
            Assert.NotNull(world.GetComponentTable<Fdp.Core.CommandHierarchy.UnitSubordinate>());

            // Dispose NativeArrays allocated by SimHostComponentRegistry (PathfindingBatchData, RaycastBatchData)
            if (world.HasSingleton<PathfindingBatchData>())
            {
                ref var batch = ref world.GetSingleton<PathfindingBatchData>();
                if (batch.Results.IsCreated) batch.Results.Dispose();
            }
            DisposeRaycastBatchData(world);
            world.Dispose();
        }
    }
}

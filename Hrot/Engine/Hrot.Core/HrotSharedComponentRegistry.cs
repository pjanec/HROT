using Hrot.Map.Common.Events;
using Hrot.Map.Definitions.Tkb;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Lifecycle.Events;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;

namespace Hrot.Map.Common;

/// <summary>
/// Single source of truth for ECS component and event registrations that are
/// shared by every Hrot application (IG, SimHost, any future subsystem).
///
/// <para>This covers the "network replication" layer, the geographic foundation,
/// shared managed definitions, and the lifecycle event protocol.  Application-
/// or subsystem-specific registrations (e.g. behaviour-AI, CarKinem physics,
/// IG visual components) are handled by their respective registries.</para>
///
/// <para>Usage example:
/// <code>
/// var world = new EntityRepository();
/// HrotSharedComponentRegistry.RegisterAll(world);
/// // … then add application-specific registrations …
/// </code>
/// </para>
/// </summary>
public static class HrotSharedComponentRegistry
{
    /// <summary>
    /// Registers all shared components and events into <paramref name="world"/>.
    /// Must be called immediately after <see cref="EntityRepository"/> construction,
    /// before any module or system is initialised.
    /// </summary>
    public static void RegisterAll(EntityRepository world)
    {
        // ⭐⭐ CE-4013 D19 (R-4057 + R-3015) — what the SHARED translator pack writes, registered with it. Every networked ECS node
        //   runs that pack, so a node registering only this set must still accept every sample. 📌 Measured 2026-10-17: the traffic
        //   node (this set only) crashed on "Component EntityInfo is not registered" from EntityInfoIngressTranslator. A sweep of
        //   all 34 shared ingress translators found SIX such types, from three of them (EntityInfo, MapVisualOverlay, MapRoute);
        //   the other hosts reached them only through their own role registries. Registration is idempotent, so those stay.
        //   ⛔ Not the whole union of registries — DESIGN_Role_Affinity_Ownership.md §3.9b keeps registration narrowing.
        //   Rail: SharedRegistryCoversTheSharedPackTests.
        world.RegisterComponent<EntityInfo>();                                         // EntityInfoIngressTranslator
        world.RegisterComponent<Hrot.Common.DeployRole>();                             // ⭐ Player Join S2 — a role, a spawn area, the gameplay settings (authored; read by the gameplay server pack)
        world.RegisterComponent<Hrot.Common.SpawnArea>();
        world.RegisterComponent<Hrot.Common.TraineeOf>();   // ⭐ CE-4732 (training TST-4) — whose man this is, stamped by the deploy server
        world.RegisterComponent<Hrot.Common.CabinOf>();       // ⭐ CE-4750 (training TST-9) — the cabin a vehicle serves
        world.RegisterComponent<Hrot.Common.CabinPosition>(); // ⭐ CE-4750 (TST-10, E-67) — the station controlling a seated cabin man
        world.RegisterComponent<Hrot.Common.GameplaySettings>();
        world.RegisterComponent<Hrot.Common.Playable>();                              // ⭐ Player Join D-9 — a unit a Player may deploy into (authored; read by the gameplay server pack)
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();          // read by EntityInfoIngressTranslator
        world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>();        // published by EntityInfoIngressTranslator
        world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdRemoveSubordinate>();        // published by EntityInfoIngressTranslator
        world.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();       // MapVisualOverlayIngressTranslator
        world.RegisterComponent<Hrot.Map.Common.Components.MapOverlayStyle>();               // MapVisualOverlayIngressTranslator
        world.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>();      // MapRouteIngressTranslator

        // ── Network replication components ────────────────────────────────────
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<NetworkAuthority>();   // CE-281: NetworkOwnership retired (merged into NetworkAuthority)
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<GhostStateTracker>();
        world.RegisterComponent<PendingNetworkAck>();
        world.RegisterComponent<ReportLifecycleOnActive>();   // CE-283: reliable-init barrier peer tag
        world.RegisterComponent<NetworkTransform>();
        world.RegisterComponent<NetworkVelocity>();
        world.RegisterComponent<LightweightRound>();   // ⭐ LR-2 (R-271) — a round replicated with no lifecycle, on every node

        // ── Geographic / physics ──────────────────────────────────────────────
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();

        // ── Hierarchical entity linking (personal routes, sub-entities) ──────
        world.RegisterComponent<PartMetadata>();
        // ⭐ CE-485: the brain-local owner stamp of a part (an EQS sensor) — every host that can create one.
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>();
        // ⭐ WL-1 (DESIGN_Weapon_Layers W-9) — a turret part's pose; every node builds the turret children, so every node registers it.
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.TurretPose>();
        // ⭐ WL-2 (W-11 / R-267) — the turret's order (Brain) and the muscle's report on it, on the same part.
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponTask>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponTaskStatus>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMuscleState>();   // ⭐ WL-3 — the muscle's fire timing, never sent
        // ⭐ WL-6 (W-13, R-272) — the weapon brain's at ease / ready / aimed; the Brain writes it, every node draws it.
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        // ⭐ CE-3172 / CE-3173 S4e (docs/DESIGN_Entity_Control.md §8c) — possession's replicated state, on every host
        world.RegisterComponent<Fdp.Toolkit.Navigation.ManualDrive>();
        // ⭐ CE-2168 (Motion Domains MD-A) / M7 (FPV) — how a body moves, and a flyer's parameters and state; every node.
        // ⭐ CE-3451 (CE-3268's rail) — the road column's formation pair: the shared pack carries their egress translators (CE-9007), so every node
        //   that builds the pack registers what they target (SimHost's KinematicComponentRegistry registers them too — a repeat is a no-op)
        world.RegisterComponent<CarKinem.Formation.FormationController>();
        world.RegisterComponent<CarKinem.Formation.FormationFollower>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        world.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>();
        world.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
        world.RegisterComponent<Fdp.Toolkit.Motion.DroneBattery>();   // ⭐ devices SD-S2b (D-108) — a drone's one battery (DroneBatterySystem, brain group)
        world.RegisterComponent<Fdp.Toolkit.Motion.AirframeCondition>();
        world.RegisterComponent<Fdp.Toolkit.Malfunctions.MalfunctionReactions>();   // ⭐ CE-2510 (drone §13.4) — the reactions to an entity's malfunctions (its brain's judge; brain group)   // ⭐ CE-2509 (drone §13.10) — an aircraft's physical condition (its brain writes, the muscle applies; brain group)
        world.RegisterComponent<Fdp.Toolkit.Motion.FlightLog>();   // ⭐ CE-2515 (drone §9.6) — the drone's current flight segment (no topic: the sealed record travels)
        world.RegisterComponent<Fdp.Toolkit.Motion.FlightSegment>();   // ⭐ CE-2515 — a sealed flight segment record (dtFlightSegment 263)
        world.RegisterComponent<Fdp.Toolkit.Motion.Moored>();         // ⭐ CE-5087 — a ship at its berth (the naval mover's own state, recorded)
        world.RegisterComponent<Fdp.Toolkit.Motion.HullFlooding>();   // ⭐ CE-13096 — a hull's water (the naval mover's own state, recorded)
        world.RegisterComponent<Fdp.Toolkit.Motion.RadioLink>();      // ⭐ CE-13077 — a drone's radio, modelled by the node that moves it (Muscle group)
        world.RegisterComponent<Fdp.Toolkit.Motion.DroneLink>();      // ⭐ devices SD-S2c (D-106) — a remotely piloted drone's link + telemetry (its brain, brain group)
        world.RegisterComponent<Fdp.Toolkit.Motion.DroneHqLink>();   // ⭐ CE-13027 (Drone_War §12.2) — the drone HQ a drone belongs to (authored; its link's station when no device flies it)
        world.RegisterComponent<Fdp.Toolkit.Motion.DroneStock>();    // ⭐ CE-13088 (Drone_War §14.10) — a drone HQ's live stock (its brain, brain group, dtDroneStock)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();   // ⭐ CE-3174 — the HUD's ammunition (dtWeaponAmmo)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Possession.OperatorUseStatus>();   // ⭐ CE-1153 — the use verdict (dtOperatorUseStatus)
        world.RegisterComponent<Fdp.Toolkit.Perception.Radar.RadarEmission>();          // ⭐ CE-4617 (RS-10) — is a radar radiating (dtRadarEmission)
        world.RegisterComponent<Fdp.Toolkit.Combat.LiquidStream>();   // ⭐ CE-3909 (flame §9.8, R-3136) — a unit's flame / water stream: its arc and where it ends (dtLiquidStream)
        world.RegisterComponent<Fdp.Toolkit.Perception.Signatures.HeatSource>();       // ⭐ CE-4657 (TD-3) — an engine's / a body's heat state (dtHeatSource)
        world.RegisterComponent<Fdp.Toolkit.Perception.Signatures.HeatTrack>();        // ⭐ CE-3565 (R-3039 S1) — HeatSourceSystem's per-entity timers (recorded, never on the wire)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.BayRequest>();   // ⭐ CE-13445 Q4 — an open-lot bay asked (dtBayRequest, the brain group)
        world.RegisterComponent<Fdp.Toolkit.Terrain.BayGrant>();     // ⭐ CE-13445 Q4 — its answer (dtBayGrant, the muscle group)
        world.RegisterComponent<Fdp.Toolkit.Terrain.BayTable>();     // ⭐ CE-13445 Q4 — who holds each bay (muscle-local)
        world.RegisterComponent<Fdp.Toolkit.Traffic.TripLeg>();      // ⭐ CE-13445 Q1 — the switch asked (dtTripLeg, the brain group) / its record (traffic-local)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>();     // ⭐ CE-4670 (VA-S3) — lights (dtVehicleLights)   // ⭐ CE-4670 (VA-S2) — hatches / doors / ramps (dtVehicleOpenings)
        world.RegisterComponent<Fdp.Toolkit.Perception.Signatures.FireState>();        // ⭐ CE-4657 (TD-6) — the fire spots (dtFireState)
        // ⭐ CE-8001 (CE-4616 ST-0 ③) — the stochastic unit (dtAggregateUnit / dtUnitSlotTable / dtUnitHoldings) on every host; the node-local
        //   attrition / sensor state and the run seed too, so a recording carries them wherever it is played (SV-12).
        world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitSlotTable>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitHoldings>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.FireAllocation>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.UnitDetections>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.RunSeed>();
        world.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateChild>();     // ⭐ CE-8012 — a split's children (SV-4 / SV-6)
        world.RegisterComponent<Fdp.Toolkit.Aggregate.PlannedPosts>();       // ⭐ DP3-C (R-4286) — a split's planned posts (agg-behaviors' planner writes, the manager reads)
        world.RegisterComponent<Fdp.Toolkit.Aggregate.ResolutionPolicy>();   // ⭐ CE-8300 (ST-5, §16b) — the resolution manager's policy, on the World Environment (saved, recorded)
        world.RegisterManagedComponent<Fdp.Toolkit.Aggregate.UnitRoute>();   // ⭐ CE-8004 — the follower's route (node-local, NoScenario | NoReplay)
        world.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();                       // ⭐ CE-3256 — detained / restrained / searched (dtCustody)
        world.RegisterComponent<Fdp.Toolkit.Civilians.Utterance>();                     // ⭐ CE-3264 (G1) — what a man says (dtUtterance)
        world.RegisterComponent<Fdp.Toolkit.Civilians.Partner>();                       // ⭐ CE-13405 — whom he talks or argues with (dtPartner)
        world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();                      // ⭐ CE-3265 (G2) / CE-4628 — how a creature seems (dtDemeanour; was Demeanour)
        world.RegisterComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>();       // ⭐ CE-3271 (Q94 D) — a spawn's birth level (dtSpawnLevel)
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.UnderFire>();             // ⭐ CE-1223 — when a man was last under fire (dtUnderFire); idempotent beside CombatComponentRegistry
        world.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();                     // ⭐ CE-4623 AB-3 — an animal's state (dtAnimalState), on every node
        world.RegisterComponent<Fdp.Toolkit.Animals.FlockState>();                      // ⭐ CE-4623 AB-3 — a bird flock's state (dtFlockState)
        world.RegisterComponent<Fdp.Toolkit.Animals.AnimalArea>();                      // ⭐ CE-4623 AB-10 — an animal area's species / count / seed (AUTHORED: every node that loads a scenario)
        world.RegisterComponent<Fdp.Toolkit.Terrain.Minefield>();                       // ⭐ CE-4624 MS-U3 (cross-lane, one line — terrain's MS-T1 owns it): the minefield's parameters + lanes (AUTHORED), so the editor can place and edit one
        world.RegisterComponent<Fdp.Toolkit.Animals.AnimalAreaPopulated>();             // ⭐ CE-4623 AB-10 — the area has made its animals (recorded, never saved)
        world.RegisterComponent<Fdp.Toolkit.Combat.Lean>();                             // ⭐ CE-3257 — a man leaning round a corner (dtLean)
        world.RegisterComponent<Fdp.Toolkit.Civilians.HostileAct>();                    // ⭐ CE-3238 — a man's hostile act (dtHostileAct)
        world.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();        // ⭐ CE-13010 (MF-1 B-3) — the man is in a hole (muscle-written, replicated; R-4405)
        world.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();                  // ⭐ CE-3219 part 3 — a gas / smoke cloud (dtAreaEffectCloud)
        world.RegisterComponent<Fdp.Toolkit.Ambient.Ambience>();                        // ⭐ CE-11034 (R-11014) — an ambience layer: a kind, intensity, radius, end time (dtAmbience; AUTHORED too: a scenario entity)
        world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();                      // ⭐ CE-3219 — non-lethal effects (dtEffectState)
        world.RegisterComponent<Fdp.Toolkit.Civilians.TaxiCall>();                      // ⭐ CE-13444 — a person who phoned for a taxi
        world.RegisterComponent<Fdp.Toolkit.Civilians.TaxiJob>();                       // ⭐ CE-13444 — a taxi's fare and how far it is
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();         // ⭐ CE-14042 — the casualty a medic has taken, so a second medic goes to the next man
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>();   // ⭐ CE-3210 — wounds per body part (dtPartDamage)
        world.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();      // ⭐ CE-3252 — where a person looks (dtLookState)
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();     // ⭐ CE-3210 — where rounds struck (dtHitMarks)
        world.RegisterComponent<Fdp.Toolkit.Motion.Descent>();                  // ⭐ airborne B-1 — a man coming down (dtDescent)
        world.RegisterComponent<Fdp.Toolkit.Motion.CargoRig>();                 // ⭐ CE-13161 — a vehicle rigged for an airdrop (dtCargoRig)
        world.RegisterComponent<Fdp.Toolkit.Motion.DisplaySmoke>();             // ⭐ CE-19001 — coloured display smoke (dtDisplaySmoke)
        world.RegisterComponent<Fdp.Toolkit.Motion.DisplaySlot>();              // ⭐ CE-19004 — a place in a display formation (dtDisplaySlot)
        world.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();            // ⭐ CE-4153 — the scenario file's stable entity key (dtEntityGuid)
        world.RegisterComponent<Fdp.Toolkit.Scenario.RefKey>();                // ⭐ macros debt A1 (SR-65, SR-188) — the authored name "@Key" resolves against the LIVE world too
                                                                                //   (was registered only on the staging repo ⇒ a runtime `@Key` arg never resolved, and a save dropped the keys)
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroExpansionIntent>();
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroExpandedWith>();     // ⭐ macros S3a ⑥ — the reconcile's baseline (transient)  // ⭐ macros S3a ④ — the wait of one expansion (transient)
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.ParamBindings>();  // ⭐ macros S3a ① (SR-161) — scalar bindings to params; NoReplay, saved by its translator
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroInstance>();       // ⭐ macros S3a ③ (SR-170) — a macro instance (dtMacroInstance); saved by its translator
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.VariantForms>();        // ⭐ CE-3374 (macros §17.1) — the authored variant forms of an instance (NoReplay); a variant scenario's spawn writes it (it threw: never registered)
        world.RegisterComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>();       // ⭐ macros S3a ③ (SR-175) — the expansion verdict (dtMacroExpansionStatus); NoScenario
        world.RegisterComponent<Fdp.Toolkit.Scenario.MacroOrigin>();                // ⭐ macros S3a ③ (SR-178) — an expanded entity's origin (dtMacroOrigin); NoScenario
        world.RegisterComponent<Fdp.Core.EpisodeTag>();                             // ⭐ CE-4767 — the episode an entity belongs to (84): the first REAL episode run (an episode do-row on the editor node) crashed the spawn — the component was registered only by the tests
        world.RegisterComponent<Fdp.Toolkit.Motion.EjectionDone>();             // ⭐ R-3039 S1 — this aircraft's crew has ejected (EjectionSystem)

        // ── Terrain / zone loading ────────────────────────────────────────────
        // ⭐ Registered UNCONDITIONALLY on every ECS host, exactly like the save handler and
        //   TkbLoadClusterStateHandler. A host that loads nothing still stamps the marker (a node with
        //   nothing to do is satisfied immediately, not left unset) — if a non-building node left it
        //   unset, its map would read "not loaded" forever.
        // ⛔ Node-local: [DataPolicy(NoScenario | NoReplay)], never replicated. See the type's own notes.
        world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainAssetLoadState>();

        // ⚠⚠ THIS REGISTRATION IS LOAD-BEARING, NOT BOOKKEEPING. [DataPolicy] on a MANAGED type is
        //    applied by RegisterManagedComponent and by nothing else — SetSingletonManaged
        //    auto-registers through ManagedComponentType<T>.ID, which does not read the attribute and
        //    leaves the registry defaults (recordable = saveable = TRUE). ⇒ remove this line and the
        //    parsed terrain definition starts being written into flight recordings, silently, despite
        //    carrying NoReplay. Pinned by SettingTheSingletonWithoutRegistering_SilentlyIgnoresTheDataPolicy.
        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainDefinition>();
        // ⭐ CE-3288 — the loaded scenario's description (§4d), a managed singleton with the same policy as the terrain definition
        world.RegisterManagedComponent<Fdp.Toolkit.Scenario.ScenarioDescriptionResident>();
        // ⭐ Buildings Stage 5b — door entities: the replicated state and the terrain-object key (§3j). Shared: every node mirrors them.
        world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
        // ⭐ CE-4391 S-1 (UTM §8.2 B-1, B-11) — a building's breaches (dtBuildingDamage): a runtime entity its deciding node owns, replicated to every node, read
        //   by every view's DoorStates.Damage. The event is the local "a detonation breached this wall" the deciding node's system turns into the component.
        world.RegisterComponent<Fdp.Toolkit.Terrain.BuildingDamage>();
        // ⭐ O-4 (CE-4415, §18c) — authored terrain blocks / features: saved with the scenario, expanded into the overlay at save (never at load)
        world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainBlock>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainFeature>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.PlacementGroup>();   // ⭐ CE-5008 (R-5041) — a placed obstacle row's group id, saved with each member
        world.RegisterEvent<Fdp.Toolkit.Terrain.BuildingDamageEvent>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.BuildingFireEvent>();   // ⭐ CE-3488 (flame FL-4) — a building set alight: the record writer adds its FireState
        world.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
        // ⭐ CE-4591 (P-4, G-7) — the craters of one ground cell (dtGroundDamage): a runtime entity its deciding node owns, replicated, read by every view's
        //   DoorStates.Craters (the cratered ground, D-1). The event is the local "a burst made this crater" the deciding node's system turns into the component.
        world.RegisterComponent<Fdp.Toolkit.Terrain.GroundDamage>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.CraterEvent>();
        // ⭐ CE-3487 (flame FL-3) — a ground fire spot a napalm burst lays: the local event the cell's fire-record writer turns into FireState (dtFireState)
        world.RegisterEvent<Fdp.Toolkit.Terrain.GroundFireEvent>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.FireDouseEvent>();   // ⭐ CE-3900 (flame §9 W2) — water landed: the local event every fire holder's writer (FireDouseSystem) cools its spots by
        // ⭐ CE-4624 (minefields §3a, MS-T1) — the minefield (authored: parameters + lanes), its ground-truth strikes record and the per-side knowledge record (every node: KG-9),
        //   and the local events the trigger and the recon brain raise for the writers (§6.1)
        world.RegisterComponent<Fdp.Toolkit.Terrain.Minefield>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldStrikes>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldKnowledge>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.UnderFireKnowledge>();   // ⭐ CE-2468 (§9b) — the second place-knowledge kind (every node: the readers take the union)
        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.UnderFireSightHolder>();   // ⭐ CE-2468 — the published sight, a derived singleton a background snapshot carries
        world.RegisterEvent<Fdp.Toolkit.Terrain.UnderFireLearned>();         //   and the local event its detectors raise for the writer
        world.RegisterComponent<Fdp.Toolkit.Terrain.MinefieldLanes>();     // ⭐ CE-4624 MS-T4 — the lanes a node cleared (a runtime record), and the clearer's tool marker
        world.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.BridgeCarried>();   // ⭐ CE-4693 (BL-S3) — a bridge engineer's span and its brain's order (Brain group, dtBridgeCarried): read by the mover's BridgeWorkSystem
        world.RegisterComponent<Fdp.Toolkit.Terrain.MineBreadcrumbs>();   // ⭐ CE-4624 MS-T2 (MR-5) — a unit's back-out track near a field (its brain node writes it)
        world.RegisterComponent<CarKinem.Core.RamOrder>();   // ⭐ CE-4622 K-2 — a hull's ram order (Brain group, dtRamOrder): read by the mover's avoidance and breach gate
        world.RegisterComponent<Fdp.Toolkit.Motion.DiveOrder>();   // ⭐ CE-19010 — a submarine's ordered depth (Brain group, dtDiveOrder)
        world.RegisterComponent<Fdp.Toolkit.Squad.Components.StowedAboard>();   // ⭐ CE-13110 (naval §10.10) — a squad whose men are still aboard a ship (authored; Brain group, dtStowedAboard)
        world.RegisterComponent<Fdp.Toolkit.Motion.HomeRunway>();   // ⭐ CE-13141 (Airfields §12a B2) — an aircraft's home runway (authored / saved; brain-local)
        world.RegisterComponent<Fdp.Toolkit.Perception.Components.AirWatch>();   // ⭐ CE-13030 (Drone_War §6.2a) — the sky-watcher's mark (Brain group, dtAirWatch): read by the perception node on the observer
        world.RegisterComponent<Fdp.Toolkit.Navigation.PlaceRequest>();   // ⭐ CE-6512 (training §48) — a brain's request to put a body at a point (Brain group, dtPlaceRequest): applied once per Seq by the SimTransform owner
        world.RegisterComponent<Fdp.Toolkit.Combat.LethalitySettings>();   // ⭐ CE-6016 (devices §3.13h) — the scenario's drone-endurance and armour scales, on the World Environment (Brain group, dtLethalitySettings)
        world.RegisterComponent<Fdp.Toolkit.Combat.CheckpointWatch>();   // ⭐ CE-4622 K-4 — a checkpoint commander's watch on its approach (brain-local; read by the ladder and the checks)
        world.RegisterEvent<Fdp.Toolkit.Terrain.MineStruck>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.MinefieldCellsSwept>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.MinefieldMarked>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.LaneCleared>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.MinesCleared>();   // ⭐ CE-4624 MS-T4 (MR-15) — mines a plough / flail / line charge cleared (the strikes writer reads it as Cleared)
        // ⭐ CE-4603 (B-6) — the lone trunks one node felled in one cell (dtTreeDamage), read by every view's DoorStates.Trees; the local "a trunk was felled"
        world.RegisterComponent<Fdp.Toolkit.Terrain.TreeDamage>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.TreeFellEvent>();
        // ⭐ CE-11116 (R-11025) — the solid buildings (garages, sheds) one node collapsed in one cell (dtSolidDamage), read by every view's DoorStates.Solids; the local "a solid collapsed"
        world.RegisterComponent<Fdp.Toolkit.Terrain.SolidDamage>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.SolidCollapseEvent>();
        // ⭐ CE-4664 (thermal drivers TD-14) — the warm stands one moving node's vehicles left in one cell (dtGroundHeatMarks); the local "a vehicle left a warm stand"
        world.RegisterComponent<Fdp.Toolkit.Terrain.GroundHeatMarks>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.GroundHeatMarkEvent>();
        // ⭐ CE-5033 (glass windows GW-2) — a building's damaged window panes (dtWindowDamage), on its damage entity, read by every view's DoorStates.Windows; the local
        //   "a pane was hit / must break" and "a pane shattered" (its sound)
        world.RegisterComponent<Fdp.Toolkit.Terrain.WindowDamage>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.WindowHitEvent>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.WindowBrokenEvent>();
        // ⭐ CE-4601 (B-4) — a bulldozer's blade-cut marker (Brain group, dtBladeCut): written by its ClearObstacle point order, read by the Muscle's DozerCutSystem
        world.RegisterComponent<Fdp.Toolkit.Terrain.BladeCut>();   // ⭐ CE-4600 (B-3) — a vehicle broke a barrier / met one too strong
        // ⭐ CE-10000 (air lane, DESIGN_Air_Combat §4a) — air combat: the brain's order (dtAirCombatSteer), the motion node's report (dtFighterPilotState),
        //   the behaviour's and the missile defence's working state (brain, recorded), the authored arena (dtAirArena)
        world.RegisterComponent<Fdp.Toolkit.Motion.AirCombatSteer>();
        world.RegisterComponent<Fdp.Toolkit.Motion.FighterPilotState>();
        world.RegisterComponent<Fdp.Toolkit.Motion.AirCombatState>();
        world.RegisterComponent<Fdp.Toolkit.Motion.MissileDefenceState>();
        world.RegisterComponent<Fdp.Toolkit.Motion.AirArena>();
        // ⭐ CE-3136 P-7a — static obstacles (a parked car, a sandbag wall …): terrain every node bakes. Shared: every node derives the
        //   marker from the TKB and receives the box (EntityObstacleShape). 📄 docs/DESIGN_Peek_And_Fire.md §9.
        world.RegisterComponent<Fdp.Toolkit.Terrain.StaticObstacle>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.ObstacleShape>();
        // ⭐ CE-3605 (underground stage C1) — a building carried in an entity's own frame (design §7); every node reads it to know where the frame's pieces stand.
        world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
        // ⭐ CE-3607 (underground stage C3) — a body standing in a moving building (design §7.2): set by its own step, carried by its frame (C4).
        world.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.FrameMomentum>();   // ⭐ CE-3763 ② — the speed kept after stepping off a moving frame
        world.RegisterComponent<Fdp.Toolkit.Terrain.Track>();          // ⭐ CE-3613 (stage D, §7.6a) — a lift or a train car on its track
        world.RegisterComponent<Fdp.Toolkit.Terrain.TrackState>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.TrackCoupling>();   // ⭐ CE-3617 — a train's trailing car
        // ⭐ CE-13062 (V-trench VT-11) — a body crossing a link (climb, ladder, vault, lift); written by his own step, read by the stance system (DESIGN_Link_Traversal).
        world.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
        // ⭐ CE-3720 — a man's own navigation profile (its PreferredLayerMask is his DEFAULT mask, NavLayerSelection.ForMover): registered so a scenario may author it
        //   (the traversal scenarios open the climb with it as a TEST SET-UP — in play the brain opens a family per move, behaviors' CE-13040). Nothing produces it.
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavAgentProfile>();
        // ⭐ CE-3172 S4e — possession: raised by a station anywhere, applied by the unit's brain owner (InteractionCodecs)
        world.RegisterEvent<Fdp.Toolkit.Behavior.Possession.PossessRequestEvent>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Possession.ReleasePossessionEvent>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Possession.OperatorControlFrameEvent>();
        // ⭐ CE-1993 — a station's DEVICE input and a device's message are raised by a station (the UI) as its body's control frame is: registered on EVERY world
        //   at bootstrap, never only lazily by the device tick on its first run. 🔴 Measured: the threaded presentation world A copies S's bus registrations ONCE at
        //   compose (StagedPresentation.Compose) — before the device tick's first run registered DeviceInputEvent on S — so A's bus never knew it, the panel's
        //   encoder (DeviceInputEncoder.Flush: "nothing is published when the event is not registered") dropped every click and hotkey, and no device ever
        //   powered up from the HUD (user, 2026-11-30: "LMB click does not power the device up … Same when i press the P key … applies to all other devices").
        world.RegisterEvent<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Devices.DeviceMessageEvent>();
        // ⭐ CE-1148 S2 (Node Roles §3.5) — the world events every node now receives (a shot, a burst, a round's mark).
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.WeaponFireNotification>();
        world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
        world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.DoorCommandEvent>();
        world.RegisterEvent<Fdp.Toolkit.Terrain.TrackCallEvent>();   // ⭐ CE-3613 (TR-4) — a call to a car
        // ⭐ CE-3235 (B-13) — picking a round up: the ask (to the round's flier) and the grant (to the man's brain owner), on EVERY host
        world.RegisterEvent<Fdp.Toolkit.Combat.PickUpRoundEvent>();
        world.RegisterEvent<Fdp.Toolkit.Combat.PickUpGrantEvent>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.RestationEvent>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.OpeningRequestEvent>();   // ⭐ CE-4670 (VA-4) — a crewman's head out / in (interaction kind 15)
        world.RegisterEvent<Fdp.Toolkit.Behavior.LightsRequestEvent>();    // ⭐ CE-4670 (VA-3) — a station's light switch (interaction kind 16)
        world.RegisterEvent<Fdp.Toolkit.Motion.DisplaySmokeRequestEvent>();   // ⭐ CE-19001 — switch an entity's display smoke (interaction kind 17)
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();   // ⭐ CE-3246 — the EntityHitDamage ingress runs on every node
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.ManDownedEvent>();   // ⭐ CE-3364 D5 — the dtManDowned ingress runs on every node
        world.RegisterEvent<Fdp.Toolkit.Combat.StrikeNotification>();   // ⭐ CE-3266 (G3) — a blow struck (MeleeStrike topic)
        world.RegisterEvent<Fdp.Toolkit.Civilians.CustodyEvent>();   // ⭐ CE-3256 (BR-4) — search / detain / restrain (interaction kind 13)
        world.RegisterEvent<Fdp.Toolkit.Combat.DetonateChargeEvent>();   // ⭐ CE-3233 (B-11b) — set a charge off, on its position owner   // ⭐ CE-3233 (B-11) — draw / stow / conceal, applied by the list owner   // ⭐ 5d — door commands: raised anywhere, applied by the door's owner
        // ⭐ CE-3110 I-2a — the embarkation interaction kinds: raised on any node, carried to the vehicle's owner (R-221 needs each
        //   kind's event on EVERY host — the ingress republishes it wherever a request lands).
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EjectPassengersCommand>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.StartDescentCommand>();
        world.RegisterEvent<Fdp.Toolkit.Behavior.Events.EjectRequestEvent>();   // ⭐ airborne insertion B-8 — read by EjectionSystem (the Health owner)   // ⭐ airborne insertion B-4 — applied by the passenger's position owner
        // ⭐⭐ CE-3110 I-2c — the embarkation STATE too, on every host: any node that can own a live entity can own a vehicle or a
        //   passenger, and every node receives the passenger list (I-2b's ingress) and derives the passenger side. 🔴 They were
        //   registered only by the CGF and SimHost registries, so IG — which runs I-2b's ingress — would have applied an
        //   unregistered PassengerBuffer. (EmbarkationComponentRegistry still registers them too; registration is idempotent.)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();   // ⭐ CE-2151 — a carrier type's seats (Gen.Carrier)
        // ⭐ Weapon systems WS-1 (R-2016) — a host's station seats; a weapon system's handling and its replicated deploy state.
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.SeatPresetsFilled>();   // ⭐ WS-4 (W-I)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();    // ⭐ WS-4 (W-I)
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();   // ⭐ Simulated devices S1a — the device marker
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInput>();  // ⭐ S1b-2 — the newest frame a device took
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePose>();   // ⭐ S1b-3 — where a device points, relative to its mount
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceSensor>();   // ⭐ CE-11081 — a device optic's sensor mode (only on a type with modes)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.LaserPointing>();   // ⭐ S1c — a device's laser as its logic points it
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.LaserSpot>();       // ⭐ S1c — where it lands (the muscle's LaserSpotSystem writes it)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DevicePanel>();     // ⭐ S1c — a device's generic panel outputs, on change
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.ControlledEntities>();   // ⭐ SD-S2c (D-147) — what a device commands (authored; ControlledBy indexes it)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.RemoteControl>();        // ⭐ SD-S2c (D-104) — the ground station's command on itself
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DriveControl>();         // ⭐ CE-4748 (training §21 E-63) — the driver device's command on itself
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.ReplicaOf>();            // ⭐ CE-4734 (training E-31) — the replica a device serves
        world.RegisterManagedComponent<Fdp.Toolkit.Behavior.Devices.DeviceParams>();  // ⭐ CE-4735 (training E-45) — a device's params, set once at creation
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInputBinding>();   // ⭐ CE-4737 (training TST-16) — which replica feeds the device, and whether it is heard
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceView>();           // ⭐ SD-S2c (D-109) — the entity a view bound to the device films through
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.FireControl>();          // SD-S4 (D-76) - what a fire-control device asks of its weapon (the device writes it on itself)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>();      // ⭐ SD-S7 R-1 (D-186) - a rifle device's trigger state (the device writes it on itself)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.AimHistory>();           // ⭐ B-3 (CE-4799) - a rifle device's own ring of aim samples
        world.RegisterComponent<Fdp.Toolkit.Combat.ScoringTarget>();                  // ⭐ B-3 - the tag a scoring-face prop gets at creation
        world.RegisterComponent<Fdp.Toolkit.Combat.AimedShot>();                      // ⭐ B-3 - the per-shot record (one entity per round fired at or striking a face; recorded)
        world.RegisterComponent<Fdp.Toolkit.Combat.EngagementFigure>();                 // ⭐ E-2 (CE-4809; marksmanship §23 EE-1) - when the lane's trainee first saw a figure (stamped once, recorded)
        world.RegisterComponent<Fdp.Toolkit.Combat.MuzzleSweep>();                    // ⭐ CE-4810 G-4b (marksmanship §28 G4b-4) - on the trainee: the seconds his bore swept a friendly (brain-local, recorded)
        world.RegisterComponent<Fdp.Toolkit.Combat.FigureScoring>();                  // ⭐ E-1 (CE-4809; marksmanship §22 EF-5) - the points a hit on a figure scores by part class (authored in a scenario)
        world.RegisterComponent<Fdp.Toolkit.Combat.TargetMechanism>();                // ⭐ B-4 (CE-4802) - a pop-up target's schedule and state (authored in a scenario, recorded)
        world.RegisterManagedComponent<Fdp.Toolkit.Combat.CourseDefinition>();        // ⭐ CH-2 (CE-4803) - a course's schedule (authored in the course macro, set once)
        world.RegisterComponent<Fdp.Toolkit.Combat.CourseProgress>();                 // ⭐ CH-2 - where the course stands (recorded)
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.OperatorWeaponOrders>(); // ⭐ CE-3511 (training §22 RW-7) - an operator's reload / ammo-switch orders, applied by his weapon task
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.GuidedFlight>();         // SD-S4 (D-88) - the flight of the device's round (the muscle writes it on the device)

        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceLinks>();     // ⭐ SD-S5b — the devices a device sends to (scenario-authored)
        world.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInbox>();     // ⭐ SD-S5b — the newest two messages addressed to a device
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        // ⭐ CE-3456 (found by ua-moto-parked-bomb) — an ARMED charge's timer (CE-4621 MV-9): armed on the brain's node, ticked by the ChargeSystem
        //   every node runs. ⛔ Only the weapon translator's produced list named it and nothing registered it: ChargeTimers.Arm refused in
        //   production (its rails register it by hand), so a parked bomb never went off.
        world.RegisterComponent<Fdp.Toolkit.Combat.ChargeTimer>();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();   // ⭐ CE-3216 S1-0 — the World Environment's clock, on every node
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.ObjectiveStatus>();   // ⭐ rules S1-a — an objective's status, on every node (dtObjectiveStatus)
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.ObjectiveLinks>();    // ⭐ rules S1-a — an objective's subject / parent, on every node
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.RuleLeaves>();        // ⭐ rules V-3 — a trigger's when-leaves with their live values, on every node (dtRuleLeaves)
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.ExerciseResult>();    // ⭐ rules S2-e — the exercise's phase and outcome per side, on every node (dtExerciseResult)
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.EvaluationClose>();   // ⭐ CE-4742 — an evaluation instance's own close (492), brain-local, recorded
        world.RegisterManagedComponent<Fdp.Toolkit.ScenarioRules.Actions.ActionArgs>();   // ⭐ rules S2-d — the step lists an entity's actions run (immutable record, 428)
        world.RegisterManagedComponent<Fdp.Toolkit.ScenarioRules.RuleEdit>();              // ⭐ rules ② — a live edit of a rule's params (immutable record, 433), brain-local
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.RuleControl>();                  // ⭐ rules V-4 — a rule entity's runtime control (430), brain-local
        world.RegisterComponent<Fdp.Toolkit.Malfunctions.Malfunctions>();                  // ⭐ CE-2503 — the malfunction registry (88), recorded; on the wire from CE-2505
        world.RegisterComponent<Fdp.Toolkit.Malfunctions.MalfunctionControl>();            // ⭐ CE-2503 — a malfunction request (89), brain-local (the RuleControl twin)
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.Actions.ActionFailure>();      // ⭐ rules S2-d — the reason a shared action failed (CE-4165, 429)
        world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();   // ⭐ CE-3216 S1 — authored weather (global and regional), on every node
        world.RegisterComponent<Fdp.Toolkit.Motion.FibreOpticShare>();   // ⭐ CE-13022 — the scenario's share of fibre-guided drones (absent = 1), on the World Environment, on every node
        world.RegisterComponent<Fdp.Toolkit.Traffic.TrafficDemand>();   // ⭐ AQ93 R-4021 — the scenario's traffic settings, on every node
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();   // ⭐ CE-2152 — a person type that carries / drags a casualty
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsAssistingTag>();   // ⭐ T-a (R-2017) — a team carry's second man
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();   // I-2c (R-271) — the open-cabin vehicle type
        // ⭐⭐ The transient-spawn tag (R-140 D2): NetworkSpawningSystem.ProcessSpawn stamps it on EVERY node that materialises a
        //   transient entity — a door entity (5b, transient: the terrain recreates it), an IG sketch. 🔴 It was registered by no
        //   host, only by the rails (each registers it itself), so the first door spawned in a cluster threw "ScenarioIgnoreTag is
        //   not registered" in CGF's kernel and killed the process (found by the bt-doors live run, 2026-10-08).
        world.RegisterComponent<Fdp.Toolkit.Scenario.ScenarioIgnoreTag>();

        // ── Shared managed definitions ────────────────────────────────────────
        world.RegisterComponent<VisualData>();
        world.RegisterComponent<EntityAppearance>();   // ⭐ CE-1033 S5c — the body colour, stamped beside VisualData from the same TKB visual
        world.RegisterManagedComponent<SimCombatDef>();
        world.RegisterManagedComponent<TkbCompositionDef>();

        // ── Network replication managed components ────────────────────────────
        // DescriptorOwnership: per-entity descriptor → owner node tracking.
        // PendingAuthorityGrants: pre-genesis routing intent (Muscle role).
        world.RegisterManagedComponent<DescriptorOwnership>();
        world.RegisterManagedComponent<PendingAuthorityGrants>();
        world.RegisterManagedComponent<OutgoingGrantsPending>();   // S5: the creator's unconfirmed grants (F7 window)
        world.RegisterManagedComponent<NetworkAckPeerSet>();   // CE-283: reliable-init barrier peer set

        // ── Lifecycle events (network entity construction / destruction) ──────
        world.RegisterEvent<ConstructionOrder>();
        world.RegisterEvent<ConstructionAck>();
        world.RegisterEvent<DestructionOrder>();
        world.RegisterEvent<DestructionAck>();
        world.RegisterEvent<EntityConstructionCompleted>();   // ⭐ AQ107 — the generic lifecycle notifications (§3.4e)
        world.RegisterEvent<EntityDestructionCompleted>();

        // ── Combat ────────────────────────────────────────────────────────────
        // Health is shared so Brain, Muscle, and IG all materialise the same
        // unmanaged struct layout when applying a TKB template.
        world.RegisterComponent<Health>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.MobilityKill>(); // CE-3092 — the TKB mobility-kill opt-in
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>(); // ⭐ CE-2155 — a type's injury band (Gen.Injury), stamped on every node
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.BleedOut>();         // ⭐ R-3039 S1 — the bleed gathered between steps (BleedOutSystem)
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.CoverClaim>();   // CE-3158 G5 — squad-mates keep off each other's cover
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();   // AQ89 B (R-269) — bravery / obedience; the editor saves it too
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>();   // ⭐ CE-2273 DA-A — what he CAN do; the hit model reads it where fire resolves
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.SkillAmplifier>();   // ⭐ macros S3b B3 (SR-100) — the per-side amplifier, on the World Environment
        // ⭐⭐ CE-3268 — a man's / a commander's sector (CE-2282 DA-L), replicated by its owner (dtEngagementArea, CE-3261) ⇒ every node takes it.
        //   🔴 It was registered only by the brain's cognitive registry: SimHost crashed on the first sector order (measured live, 2026-10-19).
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.EngagementArea>();

        // ── Application-layer events ──────────────────────────────────────────
        world.RegisterEvent<FireInteractionEvent>();
        world.RegisterManagedEvent<AdvanceFrameIntent>();
        world.RegisterManagedEvent<FrameStepCompletedEvent>();
        world.RegisterManagedEvent<PauseTimeIntent>();
        world.RegisterManagedEvent<SnapTimeIntent>();
        world.RegisterManagedEvent<JumpTimeIntent>();   // ⭐ CE-3329 R4
        world.RegisterManagedEvent<ResumeTimeIntent>();
        world.RegisterManagedEvent<StepTimeIntent>();
        world.RegisterManagedEvent<SetTimeScaleIntent>();
        world.RegisterManagedEvent<SlaveNodeSetUpdatedEvent>();
        world.RegisterManagedEvent<SpawnEntityCommand>();
        world.RegisterManagedEvent<EntityCreationRequest>();   // ⭐ CE-3228 — the creation request, published on the bus by every local author
        world.RegisterManagedEvent<UpdateEntityCommand>();
        world.RegisterManagedEvent<DestroyEntityCommand>();
        world.RegisterManagedEvent<DeferredTakeOwnershipCommand>();
        world.RegisterManagedEvent<Fdp.Toolkit.Replication.Messages.TransferEntityOwnershipRequest>();   // CE-276
        world.RegisterEvent<SwitchTimeModeEvent>();
        world.RegisterEvent<TimeSyncProbeEvent>();   // CE-4208: the wire TimeSyncRequest/Response never ride the bus
        world.RegisterEvent<TimeSyncOffsetCalculatedEvent>();
        world.RegisterEvent<Fdp.Toolkit.Replication.Components.DescriptorAuthorityChanged>();
        world.RegisterManagedEvent<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>();
        world.RegisterManagedEvent<Fdp.Toolkit.Replication.Edits.EditOutcome>();   // ⭐ CE-2380 part 1 — the outcome of a remote edit (EditOutcomes.Report / the wire ingress)

        // ── Ownership handover bus contract ───────────────────────────────────
        // ⭐⭐⭐ ADDED 2026-09-04 after a MEASURED live cluster failure: a `--mode all` run loaded
        //    hill-attack (8 entities, OperatingLive), ran 50 s of sim time, and NOTHING MOVED.
        //    The run log carried, on every frame:
        //      "Strict Mode Violation: Unmanaged event type 'OwnershipUpdate' (ID: 9030) was
        //       published without being explicitly registered."
        //      at DeferredTakeoverSystem.ExecuteTakeover(...) DeferredTakeoverSystem.cs:125
        //
        // 📐 THE DAMAGE IS WORSE THAN A DROPPED EVENT, because the throw lands MID-METHOD:
        //      2a  SetAuthority(entity, componentId, true)        ✅ applied
        //      2b  Bus.Publish(new OwnershipUpdate{...})          🔴 THROWS  (:125)
        //      3   SetManagedComponent(entity, ownership)         ⛔ never runs
        //      4   RemoveManagedComponent<PendingAuthorityGrants> ⛔ never runs
        //    ⇒ the Muscle claims raw authority bits but never records DescriptorOwnership, the
        //    transient grant is never stripped so the system retries forever, and the Brain never
        //    receives the yield so it never drops ITS bits. Measured on the live cluster: entity
        //    1000 read HasAuthority=true/PrimaryOwnerId=400 on CGF and PrimaryOwnerId=-1 on
        //    SimHost — the Muscle that integrates kinematics had no ownership, so nothing moved.
        // 📄 docs/HROT architecture.md §444, §508-512 describe this handshake in five steps and
        //    name step 5 "Symmetrical Yield ... publishes an OwnershipUpdate ... the Brain's
        //    OwnershipIngressSystem ... drops its local authority bits". Step 5 never ran in
        //    production. Searched docs/ and .dev/ for a record that the handover is deliberately
        //    disabled — none found; user confirmed 2026-09-04 that it is not.
        //
        // ⚠⚠ THE LINE DIRECTLY ABOVE IS NOT THIS ONE — and that near-miss is why this was invisible.
        //    There are TWO distinct types named DescriptorAuthorityChanged:
        //      · Replication.Components.DescriptorAuthorityChanged  EventId 9010  — registered above,
        //        and no production code publishes it;
        //      · Replication.Messages.DescriptorAuthorityChanged    EventId 9031  — published by
        //        OwnershipIngressSystem:87, and registered NOWHERE until now.
        //    ⛔ The Components one is deliberately LEFT REGISTERED rather than deleted: it is
        //    registered-and-unpublished, which is dormant, not harmful, and "unreferenced is not
        //    unintentional" — removing it is a separate call with its own evidence.
        //
        // ⭐ Home chosen to match CE-161's fix exactly: the registration goes on the ONE Hrot-wide
        //    path all four node bootstrappers already call, not into four host registries where it
        //    would be four fresh chances to forget. Both publishers (DeferredTakeoverSystem and
        //    OwnershipEgressSystem) and the consumer (OwnershipIngressSystem) are thereby served on
        //    every node, which is what R-138's "nodes should be equal" requires.
        world.RegisterEvent<Fdp.Toolkit.Replication.Messages.OwnershipUpdate>();
        world.RegisterEvent<Fdp.Toolkit.Replication.Messages.NodeDeparted>();   // S7: a cluster node left (R-167 reclaim)
        world.RegisterEvent<Fdp.Toolkit.Replication.Messages.DescriptorAuthorityChanged>();
        world.RegisterEvent<Fdp.Toolkit.Replication.Messages.DescriptorHandedOver>();   // CE-4079 ②: the F7 giver releases its writer's instance

        // ── Blueprint blackboard tiers ────────────────────────────────────────
        // ⭐⭐⭐ ADDED 2026-09-03 after a MEASURED production crash: a `--mode all` cluster aborted on
        //    its first live scenario load with
        //      "Component BlueprintBlackboard1024 is not registered"
        //    from BehaviorIngressSystem.ProvisionStatefulSlots, on CGF.
        //
        // 📐 BehaviorIngressSystem provisions these tiers and MissionControlModule schedules it, but the
        //    only code that REGISTERED them was Hrot.Blueprints.Editor's BlueprintRuntimeWiring, whose
        //    sole production caller is the Editor. ⇒ CGF scheduled the system and never registered its
        //    precondition. Three of the four node bootstrappers were missing it.
        //
        // ⭐ The tier LIST lives with the tier TYPES (Fdp.Toolkits, the same assembly as the system that
        //    needs them); this registry is the one Hrot-wide call site, so no node can be missing it.
        //    ⛔ Deliberately NOT a line added to CgfComponentRegistry — that would be a fourth chance to
        //    forget, which is exactly how this arose.
        // 📄 docs/DESIGN_Entity_Creation_Unification.md §2.3b.
        Fdp.Toolkit.Blueprints.Components.BlueprintBlackboardTiers.RegisterAll(world);

        // ── Squad cognitive state (O1, 2026-09-20) ────────────────────────────
        // ⭐⭐ REGISTERED HERE FOR THE SAME REASON THE TIERS ARE (CE-161): UnitHierarchySystem now
        //    ADDS this component when an entity becomes a commander, and that system runs on every
        //    node. A per-host registration would be a per-host chance to forget — which is exactly
        //    how CE-161's "Component BlueprintBlackboard1024 is not registered" crash on CGF arose.
        // ⚠ Registration is not allocation: it creates table metadata, and the 1024 bytes only
        //    materialise on an entity that actually becomes a commander.
        world.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();
        // ⭐ R-3039 S1 — the squad sense's memory (SquadSenseChanges), on the man and the commander, beside the squad state it reads.
        world.RegisterComponent<Fdp.Toolkit.Squad.SquadMemberSense>();
        world.RegisterComponent<Fdp.Toolkit.Squad.SquadUnitSense>();
        // ⭐ CE-2125 (R-272) — a unit is not a body (the TKB translator stamps it on every node) and its leadership (CGF).
        world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        world.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>();   // ⭐ CE-2324 — a map graphic is not a body (TKB-stamped, like UnitEntity)
        world.RegisterComponent<Fdp.Toolkit.Squad.SquadLeadership>();

        // ── Brain interrupts (O2, 2026-09-20) ─────────────────────────────────
        // ⭐ The entity-fact half of the BrainBlackboard split. Registered on the same Hrot-wide path
        //   as the tiers and the squad state, for the same CE-161 reason: BehaviorTkbTranslator adds
        //   it on every node that spawns a brain entity, so a per-host registration would be a
        //   per-host chance to forget.
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BrainInterrupts>();
    }
}

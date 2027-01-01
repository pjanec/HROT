using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Abstractions;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Map.Common;

/// <summary>
/// ⭐⭐⭐ <b>HROT's ownership groups — one per <see cref="NodeRole"/>.</b> 📄 <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c>
/// §1 (the classification each member comes from) and §2 (the groups). 🔒 R-171 (perception is its own group; damage
/// and perception intents stay with the Brain), R-172 (groups are per role, never per node).
///
/// <para>⭐ A component is in a group when that role's logic is its steady-state writer. Members that no descriptor
/// carries are LINKED to the group's anchor descriptor by the network binding (R-165, D-4). Everything in no group and
/// not <see cref="OwnershipGroupTable.Local"/> stays with the entity's creator (R-160).</para>
///
/// <para>⚠ Lives beside <see cref="HrotRoleComponentSets"/> in the same home (D-5). The role tables stay the source of
/// claims until build step S4 retires them; this table is the source of GRANTS and the descriptor binding.</para>
/// </summary>
public static class HrotOwnershipGroups
{
    /// <summary>The table every host and every network binding uses — one instance, so nodes cannot disagree.</summary>
    public static OwnershipGroupTable Table { get; } = Build();

    private static OwnershipGroupTable Build()
    {
        // ── Brain (§1.1) — behaviour, missions, perception INTENTS, damage application ──────────────
        var brain = default(BitMask512);
        brain.SetBit(ComponentType<BehaviorState>.ID);
        brain.SetBit(ComponentType<LocomotionChannel>.ID);
        brain.SetBit(ComponentType<WeaponChannel>.ID);
        brain.SetBit(ComponentType<InteractionChannel>.ID);
        brain.SetBit(ComponentType<PreviousCapabilities>.ID);
        brain.SetBit(ComponentType<BrainInterrupts>.ID);
        brain.SetBit(ComponentType<BTreeTraceWorkingMemory1024>.ID);
        brain.SetBit(ComponentType<HsmTraceWorkingMemory1024>.ID);
        brain.SetBit(GlobalComponentIds.BlueprintBlackboard256);
        brain.SetBit(GlobalComponentIds.BlueprintBlackboard1024);
        brain.SetBit(GlobalComponentIds.BlueprintBlackboard4096);
        brain.SetBit(GlobalComponentIds.BlueprintBlackboard16384);
        brain.SetBit(NavigationContractsComponentIds.NavigationIntent);
        brain.SetBit(GlobalComponentIds.MissionPlanQueue);
        brain.SetBit(BehaviorApplicationComponentIds.ActiveMissionPlan);
        brain.SetBit(ComponentType<Fdp.Toolkit.Perception.Components.PerceptionReceptor>.ID);
        brain.SetBit(GlobalComponentIds.EqsSensor);
        brain.SetBit(GlobalComponentIds.TargetMemory);
        brain.SetBit(Fdp.Toolkit.Perception.PerceptionApplicationComponentIds.ActiveSensorTracks);
        brain.SetBit(GlobalComponentIds.WeaponState);
        brain.SetBit(GlobalComponentIds.CombatHealth);
        brain.SetBit(GlobalComponentIds.ActorCapabilityState);
        // Animation intents (dormant: no production host composes animation replication — design §1.5).
        brain.SetBit(GlobalComponentIds.StanceIntent);
        brain.SetBit(GlobalComponentIds.BladeCut);   // ⭐ CE-4601 (B-4) — the dozer's brain marks where its blade cuts (dtBladeCut); the Muscle reads it
        brain.SetBit(GlobalComponentIds.MineClearing);   // ⭐ CE-4624 MS-T4 — the clearer's tool marker (dtMineClearing), written by its brain's ClearLane (behaviors, cross-lane: it was in no group, so on a
                                                         //   split cluster the brain's write never reached the Muscle that clears)
        brain.SetBit(GlobalComponentIds.BridgeCarried);   // ⭐ CE-4693 (BL-S3, BL-17) — the bridge engineer's span and order (dtBridgeCarried), written by its brain's LayBridge / RecoverBridge; the mover reads it
        brain.SetBit(GlobalComponentIds.RamOrder);   // ⭐ CE-4622 K-2 — the hull's ram order (dtRamOrder), written by its brain's RamTarget; the mover reads it
        brain.SetBit(GlobalComponentIds.DiveOrder);   // ⭐ CE-19010 — a submarine's ordered depth (dtDiveOrder), written by its crew's rule; the mover reads it
        brain.SetBit(GlobalComponentIds.AirWatch);   // ⭐ CE-13030 (Drone_War §6.2a) — the sky-watcher's mark (dtAirWatch), written by his brain on himself; the perception node reads it
        brain.SetBit(GlobalComponentIds.StowedAboard);   // ⭐ CE-13110 (naval §10.10) — a stowed squad's ship (dtStowedAboard): the commander's feed and the strength colour read it on other nodes
        brain.SetBit(GlobalComponentIds.PlaceRequest);   // ⭐ CE-6512 (training §48 LR-1) — a brain's ask to put a body at a point (dtPlaceRequest, the ManualDrive precedent); the muscle that owns SimTransform applies it once per Seq
        brain.SetBit(GlobalComponentIds.LethalitySettings);   // ⭐ CE-6016 (devices §3.13h LS-5) — the scenario's lethality scales: the Brain that loads the scenario owns them (dtLethalitySettings); the muscle that resolves damage reads them
        brain.SetBit(GlobalComponentIds.AnimationMontageQueue);
        // ⭐ CE-513 / R-180 — an animation channel crosses nodes, so it is split: the Brain owns the REQUEST.
        brain.SetBit(GlobalComponentIds.AnimationChannel);
        brain.SetBit(GlobalComponentIds.LookAtChannel);
        // ⭐ CE-3048 — the SOP slot and the ROE: brain-written, carried by dtBrainIntent (they were in no group).
        brain.SetBit(GlobalComponentIds.SopState);
        brain.SetBit(GlobalComponentIds.Roe);
        // ⭐ WL-2b (CE-1049, W-2/W-11) — the weapon brain's order to a turret (dtWeaponTask).
        brain.SetBit(GlobalComponentIds.WeaponTask);
        // ⭐ WL-6 (W-13c, R-272) — the weapon brain's at ease / ready / aimed (dtWeaponPosture).
        brain.SetBit(GlobalComponentIds.WeaponPosture);
        // ⭐ CE-3172 / CE-3173 S4e (docs/DESIGN_Entity_Control.md §8c) — possession: the operator's axes (dtManualDrive, written by
        //   OperatorControl) and who holds the unit (dtPossessedBy, PossessionSystem the one writer). OperatorInput stays brain-local.
        brain.SetBit(GlobalComponentIds.ManualDrive);
        brain.SetBit(GlobalComponentIds.PossessedBy);
        // ⭐ CE-3174 (C-7) — the ammunition per mount, mirrored by the brain from its WeaponStates (dtWeaponAmmo).
        brain.SetBit(GlobalComponentIds.WeaponAmmo);
        // ⭐ CE-1153 (§8h.6) — the brain's verdict on the operator's last use press (dtOperatorUseStatus).
        brain.SetBit(GlobalComponentIds.OperatorUseStatus);
        // ⭐ CE-3219 (civilians B-1, CV-6) — a person's stored non-lethal effects, written beside Health by its owner (dtEffectState).
        brain.SetBit(GlobalComponentIds.EffectState);
        // ⭐ CE-4617 (RS-10) — a radar's emission, switched by the carrier's behaviour (dtRadarEmission).
        brain.SetBit(GlobalComponentIds.RadarEmission);
        // ⭐ CE-4657 (thermal drivers TD-6, TD-16) — the fire on an entity, written by the Health owner when damage ignites it (dtFireState).
        brain.SetBit(GlobalComponentIds.FireState);
        // ⭐ CE-3238 (civilians B-16, AW-22) — a man's hostile act, committed by his behaviour (dtHostileAct).
        brain.SetBit(GlobalComponentIds.HostileAct);
        brain.SetBit(GlobalComponentIds.Custody);   // ⭐ CE-3256 (BR-4) — a man in custody (dtCustody)
        brain.SetBit(GlobalComponentIds.Lean);      // ⭐ CE-3257 (BR-5) — a man leaning round a corner (dtLean)
        brain.SetBit(GlobalComponentIds.Utterance);           // ⭐ CE-3264 (G1) — what a man says now (dtUtterance)
        brain.SetBit(GlobalComponentIds.Partner);             // ⭐ CE-13405 — whom a man talks or argues with (dtPartner)
        brain.SetBit(GlobalComponentIds.Demeanour);           // ⭐ CE-3265 (G2) — how a civilian seems (dtDemeanour)
        brain.SetBit(GlobalComponentIds.EngagementArea);      // ⭐ CE-3261 — a man's or a commander's sector: his men's brain nodes read it (dtEngagementArea)
        brain.SetBit(GlobalComponentIds.CombatProficiency);   // ⭐ CE-3259 (BR-6) — what a soldier CAN do; the muscle's hit model and perception read it (dtCombatProficiency)
        // ⭐ CE-3210 (hit location HL-6) — the damage per body part, written beside Health by its owner (dtPartDamage).
        brain.SetBit(GlobalComponentIds.PartDamage);
        // ⭐ CE-2503 (DESIGN_Malfunctions.md §3c) — the malfunction registry and its request slot: written only on the node whose brain ticks the entity
        //   (its MalfunctionStep). The authority bit is what lets a request apply there directly; anywhere else it is a change-request to that node.
        brain.SetBit(GlobalComponentIds.Malfunctions);
        brain.SetBit(GlobalComponentIds.MalfunctionControl);
        // ⭐ CE-3110 I-2b (R-224) — the vehicle's passenger list: its brain's EmbarkationSystem is the one writer (dtPassengerBuffer).
        brain.SetBit(GlobalComponentIds.PassengerBuffer);
        // ⭐ CE-4670 (VA-S2, VA-4) — the hatches / doors / ramps: the passenger list's owner writes them (dtVehicleOpenings).
        brain.SetBit(GlobalComponentIds.VehicleOpenings);
        // ⭐ CE-4670 (VA-S3, VA-3) — the lights: the crew (the Brain) decides them (dtVehicleLights).
        brain.SetBit(GlobalComponentIds.VehicleLights);
        // ⭐ CE-13445 Q4 (R-180) — an open-lot bay: the asker's brain writes the request (dtBayRequest) …
        brain.SetBit(GlobalComponentIds.BayRequest);
        brain.SetBit(GlobalComponentIds.TripLeg);   // ⭐ CE-13445 Q1 — the car's brain asks for the switch to a plain SUMO car (dtTripLeg)
        // ⭐ Weapon systems WS-1 (W-C, R-136) — a weapon system's deploy state: its brain's WeaponDeploySystem writes it (dtWeaponSystemState).
        brain.SetBit(GlobalComponentIds.WeaponSystemState);
        // ⭐ CE-3216 S1-0 (R-3012, W-6) — the scenario clock: the Brain that loads the scenario creates and owns it, applies an edit (dtScenarioClock).
        brain.SetBit(GlobalComponentIds.ScenarioClock);
        // ⭐ rules S1-a (DESIGN_Scenario_Rules §00.8) — an objective's status (and its links, on the same topic): its own behaviour writes it (dtObjectiveStatus).
        brain.SetBit(GlobalComponentIds.ObjectiveStatus);
        // ⭐ rules S2-e — the exercise's phase and outcome per side: the node that runs EndExercise (the World Environment's creating Brain) writes it (dtExerciseResult).
        brain.SetBit(GlobalComponentIds.ExerciseResult);
        // ⭐ rules V-3 (§00.10) — a trigger's when-leaves with their live values: its owner (the Brain that runs it) samples and writes them (dtRuleLeaves).
        brain.SetBit(GlobalComponentIds.RuleLeaves);
        // ⭐ CE-3216 S1 — authored weather: the Brain that creates the World Environment / a Weather Region owns it (dtWeather).
        brain.SetBit(GlobalComponentIds.WeatherConditions);
        // ⭐ CE-13022 — the fibre-optic share: the Brain that loads the scenario owns it with the World Environment.
        brain.SetBit(GlobalComponentIds.FibreOpticShare);
        // ⭐ CE-6677 — the gameplay settings (the respawn delay): the Brain that loads the scenario owns them with the World Environment (dtGameplaySettings).
        brain.SetBit(GlobalComponentIds.GameplaySettings);
        // ⭐ CE-4623 AB-3 — an animal's state and a flock's: written by its brain (the fear system, the animal HSM) on the node running it (dtAnimalState, dtFlockState).
        brain.SetBit(GlobalComponentIds.AnimalState);
        brain.SetBit(GlobalComponentIds.FlockState);
        // ⭐ CE-9007 (R-9012) — a road column: the convoy behaviour writes the lead's controller and each follower's explicit-leader slot (dtFormationController, dtFormationFollower).
        brain.SetBit(GlobalComponentIds.FormationController);
        brain.SetBit(GlobalComponentIds.FormationFollower);
        // ⭐ CE-8001 (CE-4616 ST-0 ③) — a stochastic unit's state, slot table and holdings: written by its own steps (the path follower, the
        //   attrition, the sensor step) and the resolution manager, on the node running its brain (dtAggregateUnit, dtUnitSlotTable, dtUnitHoldings).
        brain.SetBit(GlobalComponentIds.AggregateUnit);
        brain.SetBit(GlobalComponentIds.UnitSlotTable);
        brain.SetBit(GlobalComponentIds.UnitHoldings);
        // ⭐ CE-10000 (air lane, AC-2 / AC-9 / AC-10) — the fighter's order to its motion node (dtAirCombatSteer), the air-combat behaviour's and the
        //   missile defence's working state, and the arena (dtAirArena; its creator's brain owns it, AirArenaSystem writes LastHitAt).
        brain.SetBit(GlobalComponentIds.AirCombatSteer);
        brain.SetBit(GlobalComponentIds.AirCombatState);
        brain.SetBit(GlobalComponentIds.MissileDefenceState);
        brain.SetBit(GlobalComponentIds.AirArena);
        // ⭐ devices SD-S2b (§3.13c D-108) — a drone's battery: ⛔ SUPERSEDED (CE-13077 R-4, user `2026-12-21`: "move the battery to the muscle too") — it is the MUSCLE's now (below).
        // ⭐ devices SD-S2c (§3.13c D-106) — a remotely piloted drone's link: its brain (RemotePilot) writes it on itself (dtDroneLink, CE-2502).
        brain.SetBit(GlobalComponentIds.DroneLink);
        // ⭐ CE-2502 (drone §13.5) — a ground station's command: the station device's own brain writes it (dtRemoteControl); the drone's brain, maybe on another node, reads it.
        //   DroneBattery / DroneLink above now travel too (dtDroneBattery / dtDroneLink); FlightState's Airborne flag travels from the Muscle (dtFlightState).
        brain.SetBit(GlobalComponentIds.RemoteControl);
        // ⭐ CE-13088 (Drone_War §14.10) — a drone HQ's live stock (its brain launches and takes back; dtDroneStock) and which HQ a drone belongs to (set at its creation
        //   by its HQ's brain; dtDroneHqLink — ⭐ the motion node's radio model reads it for the station, CE-13077, so it must travel).
        brain.SetBit(GlobalComponentIds.DroneStock);
        brain.SetBit(GlobalComponentIds.DroneHqLink);
        // ⭐ CE-2509 (drone §13.10, MF-3) — an aircraft's physical condition: the drone's brain writes it from its motor-failure / gust rows (dtAirframeCondition); the muscle applies it.
        brain.SetBit(GlobalComponentIds.AirframeCondition);
        // ⭐ CE-2510 (drone §13.4, MF-4) — the reactions to an entity's malfunctions: its own brain's judge writes them (dtMalfunctionReactions); the measure and the debrief read them.
        brain.SetBit(GlobalComponentIds.MalfunctionReactions);
        brain.SetBit(GlobalComponentIds.FireControl);   // SD-S4b - what a fire-control device asks of its weapon: its own brain writes it (dtFireControl), the muscle that flies the round reads it
        // ⭐ CE-3538 (devices R7-8) — a device's laser as its logic points it and where it points (dtLaserPointing / dtDevicePose): its own logic writes both on the brain; the muscle traces from them.
        brain.SetBit(GlobalComponentIds.LaserPointing);
        brain.SetBit(GlobalComponentIds.DisplaySlot);   // ⭐ CE-19004 — a place in a display formation: the aircraft's own brain writes it (dtDisplaySlot)
        brain.SetBit(GlobalComponentIds.DevicePose);

        // ── MuscleGround (§1.2) — dtWorldPos WHOLE (R-170), navigation status, its never-sent state ───
        var muscle = default(BitMask512);
        muscle.SetBit(GlobalComponentIds.SimTransform);
        muscle.SetBit(GlobalComponentIds.SimVelocity);
        muscle.SetBit(GlobalComponentIds.VehicleState);
        muscle.SetBit(GlobalComponentIds.VehicleParams);
        muscle.SetBit(GlobalComponentIds.NavState);
        muscle.SetBit(NavigationContractsComponentIds.NavigationStatus);
        muscle.SetBit(GlobalComponentIds.FrustrationTicks);
        // Animation statuses (dormant, as above).
        muscle.SetBit(GlobalComponentIds.StanceStatus);
        // ⭐ CE-3568 (Prone Clearance PC-10) — how he lies at a wall: the muscle's StanceTransitionSystem / ProneClearanceSystem write it on the muscle node; never sent
        //   (the position and yaw it produces travel in SimTransform — dtWorldPos), like FrustrationTicks / WeaponMuscleState.
        muscle.SetBit(GlobalComponentIds.ProneLie);
        muscle.SetBit(GlobalComponentIds.AnimationMontageQueueState);
        // ⭐ CE-513 / R-180 — …and the Muscle owns the REPORT (Architect_Question_80 §0 A).
        muscle.SetBit(GlobalComponentIds.AnimationChannelStatus);
        muscle.SetBit(GlobalComponentIds.LookAtChannelStatus);
        // ⭐ WL-1b (CE-1049, DESIGN_Weapon_Layers W-9) — the weapon MUSCLE aims the turret, so it owns the pose (dtTurretPose).
        muscle.SetBit(GlobalComponentIds.TurretPose);
        // ⭐ CE-3210 (hit location HL-8) — where rounds struck a body: the Muscle resolves the hit (dtHitMarks).
        muscle.SetBit(GlobalComponentIds.HitMarks);
        // ⭐ CE-11088 (marksmanship §25 BR-6) — a pop-up target's changing state: TargetMechanismSystem is composed on the Muscle (CombatModule), so the Muscle owns it (dtTargetMechanism).
        muscle.SetBit(GlobalComponentIds.TargetMechanism);
        // ⛔ CE-3533 (marksmanship §26 D-5) — CourseProgress is NOT the Muscle's: the course runs on the brain (CgfLogicPack), which created the controller and keeps it.
        // ⭐ CE-3252 (LD-1 / LD-2) — where a person looks: the Muscle turns the head and the body (dtLookState).
        muscle.SetBit(GlobalComponentIds.LookState);
        muscle.SetBit(GlobalComponentIds.FightingPositionOccupant);   // ⭐ CE-13010 (MF-1 B-3; R-4405) — a man in a hole: the Muscle tests it where the terrain is (dtFightingPosition)
        // ⭐ Airborne insertion B-1 (D-1) — a man coming down a rope or under a canopy: moved by the node that owns his position (dtDescent).
        muscle.SetBit(GlobalComponentIds.Descent);
        muscle.SetBit(GlobalComponentIds.CargoRig);   // ⭐ CE-13161 — a dropped vehicle's rig: the node that moves it (dtCargoRig)
        muscle.SetBit(GlobalComponentIds.DisplaySmoke);   // ⭐ CE-19001 — coloured display smoke: the node that moves the entity switches it (dtDisplaySmoke)
        muscle.SetBit(GlobalComponentIds.GuidedFlight);   // SD-S4b - the flight of a device's round, written by the muscle ON THE WEAPON (a Muscle-group entity; dtGuidedFlight)
        muscle.SetBit(GlobalComponentIds.LaserSpot);   // ⭐ CE-3538 (devices LS-14, R7-8) - where a device's laser lands: LaserSpotSystem (CombatModule, the muscle) writes it ON THE DEVICE (dtLaserSpot)
        muscle.SetBit(GlobalComponentIds.WeaponTaskStatus);   // ⭐ WL-2b (W-3) — the muscle's report on a turret's task
        muscle.SetBit(GlobalComponentIds.WeaponMuscleState);  // ⭐ WL-3 — its never-sent fire timing (like FrustrationTicks)
        // ⭐ CE-3199 / R-3005 — ONE Muscle role moves every body, ground or air: a flyer's never-sent flight state and its flight
        //   parameters sit here beside VehicleState / VehicleParams (docs/designs/motion-models/DESIGN_Motion_Domains.md §5a).
        muscle.SetBit(GlobalComponentIds.FlightParams);
        muscle.SetBit(GlobalComponentIds.FlightState);
        muscle.SetBit(GlobalComponentIds.FighterPilotState);   // ⭐ CE-10000 (AC-2, AC-9a) — the motion node's g / GCAS / live threat report (dtFighterPilotState)
        // ⭐ CE-3271 (Q94 D, R-3018) — a spawn's birth level travels with the position it sets (dtSpawnLevel).
        muscle.SetBit(GlobalComponentIds.SpawnLevelRequest);
        // ⭐ CE-1223 (Entity Control §8k S-2, R-1010) — when a man was last under fire: stamped on the Muscle (near miss / hit), read by every node's
        //   hit model (a remote station's spread ring) — dtUnderFire.
        muscle.SetBit(GlobalComponentIds.UnderFire);
        // ⭐ CE-13077 (Drone_War §13.9b; user: "the whole radio signal strength is nothing for the brain") — a drone's RADIO and its BATTERY are physical models: the node that
        //   moves the drone writes them (RadioLinkSystem, DroneBatterySystem; dtRadioLink / dtDroneBattery); the brain, the station and its OSD read them.
        muscle.SetBit(GlobalComponentIds.RadioLink);
        muscle.SetBit(GlobalComponentIds.DroneBattery);
        muscle.SetBit(GlobalComponentIds.LiquidStream);   // ⭐ CE-3909 (flame §9.8, R-3136; user: "hose weapon = intent on brain, arc & landing point calculation is on muscle") — the stream LiquidStreamSystem (DamageAssessmentModule) derives from the brain's WeaponPosture / WeaponAmmo (dtLiquidStream)
        muscle.SetBit(GlobalComponentIds.Aboard);   // ⭐ CE-3611 (C7) — a body in a moving building, written by the node that moves it (dtAboard)
        muscle.SetBit(GlobalComponentIds.LinkTraversal);   // ⭐ CE-3725 (LT-8) — a body's crossing, written by the node that moves it (dtLinkTraversal)
        muscle.SetBit(GlobalComponentIds.BayGrant);   // ⭐ CE-13445 Q4 (R-180) — … and the muscle's BayGrantSystem answers it (dtBayGrant)
        muscle.SetBit(GlobalComponentIds.HeatSource);   // ⭐ CE-4657 (TD-3) — the engine / body state, written by the node that moves the entity (dtHeatSource)
        muscle.SetBit(GlobalComponentIds.HullFlooding);   // ⭐ CE-19010 — a hull's water and a submarine's depth, written by the node that moves it (dtHullState): the submarine's brain reads its depth (R-2037)

        // ── Perception (§1.2b, R-171) — perception EXECUTION ─────────────────────────────────────────
        var perception = default(BitMask512);
        perception.SetBit(GlobalComponentIds.EqsCognitiveBuffer);
        perception.SetBit(GlobalComponentIds.SensorEvalState);
        perception.SetBit(Fdp.Toolkit.Perception.PerceptionApplicationComponentIds.SensorContactList);

        // ── Traffic (AQ93 §12 S2, R-4056) — the scenario's traffic SETTINGS: the creating Brain stays the primary owner (lifetime, saving)
        //   and grants this group to the least-loaded Traffic node, which SERVES them (runs SUMO) and applies an edit (dtTrafficDemand).
        var traffic = default(BitMask512);
        traffic.SetBit(GlobalComponentIds.TrafficDemand);

        // ── LOCAL (§1.4) — owned by nobody; only those that appear on a descriptor matter to the binding ──
        var local = default(BitMask512);
        local.SetBit(GlobalComponentIds.NetworkTransform);
        local.SetBit(GlobalComponentIds.NetworkVelocity);
        local.SetBit(Fdp.Toolkit.Geographic.GeographicComponentIds.GroundClampingConfig);

        return new OwnershipGroupTable(new[]
        {
            new OwnershipGroup(NodeRole.Brain,            brain,      HasBrain),
            new OwnershipGroup(NodeRole.MuscleGround,     muscle,     HasKinematics),
            new OwnershipGroup(NodeRole.Perception,       perception, HasPerception),
            // Empty today (§2 G-9): the solver writes no component of its own (requests/responses are events);
            // Map2D claims nothing (R-161).
            new OwnershipGroup(NodeRole.NavigationSolver, default,    _ => false),
            new OwnershipGroup(NodeRole.Map2D,            default,    _ => false),
            new OwnershipGroup(NodeRole.Traffic,          traffic,    HasTrafficDemand),
        }, local);
    }

    // G-4 — the same conditions the TKB translators use to provision each group's components.
    // ⭐ CE-4030 / CE-523 (S8) — and a template that provisions HEALTH (CombatPlatformDefDto ⇒ CombatHealth, in this group): G-4 above, the
    //   group applies where its components are provisioned. Without it a brainless combat platform (the civilian and SUMO cars made hittable
    //   by CE-4030) kept its Health with its creator, and only the Brain node applies damage (HealthApplicationSystem, CgfLogicPack).
    private static bool HasBrain(TkbTemplate t)
        => t.GetDescriptor<BehaviorProfileDto>() is { BrainTier: not 0 } || t.GetDescriptor<CombatPlatformDefDto>() != null;
    // ⭐ CE-3199 / R-3005 — a FLYER (Gen.Flight) is moved by the Muscle too: there is one Muscle role (MuscleGround keeps its name).
    // ⭐⭐ Weapon systems WS-4 (DESIGN_Weapon_Systems §2, §9) — and a WEAPON SYSTEM: it has no locomotion, but the Muscle aims its turret
    //   (TurretPose, WeaponTaskStatus) and carries it in its host's station (SimTransform, like any passenger whose position the Muscle owns).
    //   Without it the turret's pose stays with the node that created the weapon, and on a split cluster the Muscle never fires it.
    private static bool HasKinematics(TkbTemplate t)
        => t.GetDescriptor<VehicleParametersDto>() != null || t.GetDescriptor<FlightParamsDto>() != null
           || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.HullParamsDto>() != null   // ⭐ CE-13094 part 2 — a BOAT: the Muscle's NavalMotionSystem moves it
           || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSystemDto>() != null
           || t.GetDescriptor<Fdp.Toolkit.Terrain.TrackDto>() != null   // ⭐ CE-3613 (§7.6a) — a lift / train CAR: the Muscle's TrackMotionSystem moves it
           // ⭐ CE-3538 (devices R7-8: "LaserSpot a muscle-owned group by a device descriptor (a device has no kinematics descriptor)") — and a DEVICE: the muscle
           //   traces its laser (LaserSpotSystem, CombatModule) and writes LaserSpot ON it. Measured on the split before: a device carried no ownership map at all
           //   (the brain, its creator, owned every descriptor), so the muscle's spot never left it. Its place is set on every node by EmbarkedStateSystem as before.
           || t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>() != null;
    // ⛔ CE-3533 (marksmanship §26 D-5) — a COURSE controller (TKB 8870) is NOT here: the course is training logic and runs on the brain, which keeps its controller
    //   (CE-3530's Muscle clause is retired; the type stays — a positionless template with the CourseDto marker).
    // ⭐ AQ93 S2 — the scenario's traffic settings entity (TKB "Traffic") is served by a Traffic node.
    private static bool HasTrafficDemand(TkbTemplate t) => t.GetDescriptor<Fdp.Toolkit.Traffic.TrafficDemandDto>() != null;

    // ⭐ CE-3036 — a unit with any SENSOR is perceived by the Perception group too (V3: its results publish from there).
    private static bool HasPerception(TkbTemplate t)
        => t.GetDescriptor<SensorCapabilitiesDto>() is { } s && (s.VisionRange > 0f || s.Sensors.Count > 0);
}

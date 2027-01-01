using Fdp.Core;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐ N-11 (CE-4473; docs/DESIGN_Parallel_Simulation.md §18.2, D-6) — the component types brain code (the library behaviours, the helpers
    /// generated code calls, and the generated code itself) reads on ANOTHER unit: inside the brains' per-entity phase such a read is served
    /// from the last-tick view, so the view copies exactly these. Seeded from the entity-access census (§18.1a) and completed by the
    /// determinism rail run with the checks on (<c>HROT_READ_CHECK=1</c>: an undeclared cross read throws, naming the type).
    /// ⚠ The design's target is the GENERATOR emitting each asset's set (§18.2) — this hand list stands for it until then.
    /// </summary>
    public static class BrainReads
    {
        /// <summary>Declares the set (idempotent).</summary>
        public static void Declare()
        {
            // measured by ParallelBrainsDeterminismTests under HROT_READ_CHECK=2 (the survey) — who is in the fight, what side, whose part
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.Health>();
            ParallelReadCheck.DeclareUnmanaged<EntityInfo>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Replication.Components.PartMetadata>();
            // measured on the scale rig (CGF, 300 men, squads marching — the survey, HROT_READ_CHECK=2): a squad play reads its members
            ParallelReadCheck.DeclareUnmanaged<SimTransform>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.SopState>();        // ⭐ CE-13444 — whom he calls: a station that dispatches by its type's standing behaviour
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.BehaviorState>();   // ⭐ every unit writes its own in the phase
            // ⭐ CE-4612 — a commander asks whether its member still runs ITS order (CurrentOrders.Of: the member's start record / paused task)
            ParallelReadCheck.DeclareManaged<Fdp.Toolkit.Behavior.Components.BehaviorStartRecord>();
            ParallelReadCheck.DeclareManaged<Fdp.Toolkit.Behavior.Components.PausedTask>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.Roe>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Replication.Components.NetworkAuthority>();   // ⭐ CE-3470 — WeaponDeployment.Owns: does this node own the gunner's weapon? (OwnershipApplier writes it, outside the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Squad.SquadLeadership>();   // a member's brain asks who leads his squad
            ParallelReadCheck.DeclareUnmanaged<Fdp.Core.CommandHierarchy.UnitRoster>();          // the squad assignment (StandardInputs.IsAssignedTarget)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Squad.SquadCognitiveState>();          // — and its squad's assigned targets
            ParallelReadCheck.DeclareUnmanaged<Fdp.Core.CommandHierarchy.UnitSubordinate>();      // the ROE through his commander (AimAndFireExecutor)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.CoverClaim>();       // a friend's cover claim (R-4208: seen a tick late)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Civilians.TaxiCall>();                 // ⭐ CE-13444 — the station reads its callers, the driver whether his fare still wants him
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Civilians.TaxiJob>();                  // ⭐ CE-13444 — the dispatcher asks who is free, the customer whether his taxi has come (the taxi's own brain writes it)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.CasualtyClaim>();    // ⭐ CE-15056 — a hurt man asks whether a medic is coming for him (the medic's own brain writes it)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Replication.Components.TkbIdentity>(); // a contact's template (the threat level's weapon count)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.StaticObstacle>();             // CE-7012 — the dozer's blocker (nobody writes it in the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.ObstacleShape>();               // — and its box (its nearest face)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Animals.HerdState>();               // ⭐ CE-4623 AB-4 — an animal's herd (the HerdSystem writes it serially, before the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Creatures.Group>();                 // ⭐ CE-4628 — the herd's header (count, centre, lead): the HerdSystem writes it serially, before the phase, with the HerdState
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Animals.AnimalState>();             // ⭐ CE-4623 AB-5 — "is that animal attacking?" (ThreatDanger.IsNeutral), and a guard dog's own; tick-start copy
            // ⭐ CH-1 (CE-4800) — the marksmanship measures (MarksmanshipEvidence) read the per-shot records: written ONLY by the serial AimedShotSystem (PostSimulation), never in the brain phase ⇒ a stable read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.AimedShot>();
            // ⭐ E-2 (CE-4809, marksmanship §23) — the engagement indicators read the lane's figures: FigureExposure (stamped once by the serial FigureExposureSystem, PostSimulation), a figure's Health / EntityInfo / VehicleParams (declared above),
            //   ⚠ CivilianState and TraineeOf are asked by PRESENCE only (HasComponent — not a value read), so they are not declared
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.EngagementFigure>();
            // ⭐ CH-2 (CE-4803 CH2-4a) — a measure reads its OWN EpisodeTag and its record targets' (the course's isolation): stamped once at the episode load, never written in the phase
            ParallelReadCheck.DeclareUnmanaged<Fdp.Core.EpisodeTag>();
            // ⭐ CH-2 (CE-4803 CH2-3) — a course's "Course over" trigger reads its controller's Done (OnEntity / PropertyMatch): written ONLY by the serial CourseSystem (the brain's Simulation, before the brain phase — CE-3533), never in the brain phase ⇒ a stable read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.CourseProgress>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.CombatProficiency>(); // CE-2278 — a squad leader asks whether a man is Regular+ (nobody writes it in the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Perception.Signatures.FireState>();   // ⭐ CE-2615 — a firefighter's brain finds the burning room (FireZones.CollectSpots); the fire and douse systems write it, outside the phase
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.LethalitySettings>();   // ⭐ CE-6016 (devices §3.13h LS-6) — the weapon brain's estimate of a hit (AmmoChoice) reads the armour scale; nobody writes it in the phase
            // ⭐ CE-7035 (X-1) — measured by the drills under HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 (78 of 244 red): a squad play reads its MEMBERS.
            //   ⛔ WeaponState was declared only by the weapon dispatcher (another phase) — the brain phase read it undeclared wherever that phase
            //   did not run, and live on a first frame. ⭐ All as tick-start reads: several are written inside the phase (AimAndFireExecutor writes
            //   WeaponState; a man's own executors his Locomotion), and a stable read is only correct for a type nothing in the phase writes.
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.WeaponState>();          // SquadGates.Track — a member firing
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();      // RoomDrill.FindThrower — a member's grenade mount
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.WeaponSystemParams>();              // SquadDefendPlay.LiftOwnHold — a member's weapon
            // ⭐ S1d-3 (devices D-63 / R4-3) — the body's brain asks whether he carries a device and whether a view shows it (CarriedDevices): DeviceInfo
            //   is written once at creation, DeviceInput by the device tick's serial pre-pass (its own system, after the brains) — never in this phase
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.DeviceInput>();
            // ⭐ CE-8336 — a device CARRIED by a man is used at his EYE (DevicePoses.TryWorld, D-170: THE eye rule over his LOGICAL stance): the device tick reads its
            //   carrier's StanceIntent, which his own brain writes in its phase ⇒ a tick-start read. 📐 measured: dv-rws-remote / -two-guns / fc-static aborted under HROT_READ_CHECK=1 (red at base too)
            ParallelReadCheck.DeclareUnmanaged<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            // ⭐ CE-3568 — LogicalStance.Of reads the target's StanceStatus.ProneBlocked (a refused prone is a crouched man): written by the muscle's own stance systems, never in this phase ⇒ a tick-start read
            ParallelReadCheck.DeclareUnmanaged<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            // ⭐ devices SD-S2c (§3.13c D-104 / D-106) — the drone flown through a ground station reads its station's command (RemoteControl: written by the
            //   device tick, its own system; the station's place is its SimTransform); the station reads its drone's link + telemetry (DroneLink: written by
            //   the drone's brain on itself) — tick-start reads across the brain and device phases. ⚠ Both exist from CREATION (DeviceTkbTranslator /
            //   FlightTkbTranslator): a component another phase ADDED this frame is not in the tick-start view, and the read throws (measured, SD-S2c)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.RemoteControl>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.DriveControl>();   // ⭐ CE-4748 — the cabin vehicle reads its driver device's command
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.DroneLink>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.RadioLink>();   // ⭐ CE-13077 — the motion node's radio, read by the pilot
            // ⭐ CE-2503 (DESIGN_Malfunctions.md §3b) — an entity writes its own Malfunctions in its own tick; a measure, a station or a UI reading ANOTHER entity's rows
            //   reads the tick-start view. ⚠ It exists from CREATION (MalfunctionTkbTranslator), never added mid-frame.
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Malfunctions.Malfunctions>();
            // ⭐ CE-2510 (drone §13.4) — the MalfunctionReaction measure reads the man's DRONE's reactions (its pilot writes them in its own tick — a tick-start read; present from
            //   CREATION) and reaches the drone through his station device's ControlledEntities (written at creation / by the loader / by a rule verb's follow-up and the pre-pass dead-slot clear — CE-2518 — never in the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Malfunctions.MalfunctionReactions>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.ControlledEntities>();
            // ⭐ CE-2512 (drone DR-8) — the drone measures (LinkLosses, LandingAccuracy) and the BatteryLeft input read the man's DRONE: its Airborne flag (FlightState — the muscle
            //   writes it, PostSimulation / the wire, never in the brain phase) and its battery (DroneBatterySystem, serial, before the brains) — tick-start reads
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.FlightState>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.DroneBattery>();
            // devices SD-S4 (sec 3.13b D-94) - the weapon's controller (OperatorControlBehavior) reads its fire-control device's FireControl (written by the device tick, its own
            //   system - a tick-start read; the device holds it from CREATION, DeviceTkbTranslator) and the device reads its weapon's deploy state (WeaponDeploySystem writes it, serially)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.FireControl>();
            // ⭐ SD-S7 R-1 (sec 3.13g D-198) - the man's brain reads his RIFLE device's trigger state (written by the device tick on itself, from creation) and its pose (the bore line,
            //   written by the device tick: DeviceLooks.Follow) - tick-start reads
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.WeaponDeviceAim>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.DevicePose>();
            // ⭐ SD-S7 R-1 — RifleDevices.Of finds the man's OPERATED rifle device by its PossessedBy (another entity; nobody writes it in the brain phase). 📌 Measured: undeclared ⇒
            // ParallelReadCheck threw in dv-rifle-crosshair under HROT_READ_CHECK=1.
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.WeaponSystemState>();
            // devices SD-S4c (sec 3.13f / 3.13g D-175 / D-181) - the control unit copies what the weapon MUSCLE reports of its turret (on target, the measured range, the aim in use) into its own FireControl: a tick-start read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.WeaponTaskStatus>();
            // devices SD-S4b - the sight unit reads the flight of its round off its WEAPON (the muscle writes it there; a Muscle-group entity, so it crosses the wire): a tick-start read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.GuidedFlight>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Mountable>();                       // ⭐ C1 — is a carried thing an item (Items.IsMountable: checkpoint / stop-at-signal, carry stations, operator use)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.WeaponPosture>();            // CE-7035 — a civilian reads how a forces man holds his weapon (covered / aimed at: CE-2239, CE-2241)
            ParallelReadCheck.DeclareUnmanaged<global::CarKinem.Core.VehicleParams>();               // CE-7035 — a civilian / rioter tells a vehicle from a man (its params)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.AmmoLoadout>();              // CE-7035 — what a forces man's weapon is loaded with (a baton round is no cover, CE-2239)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.BallisticProjectile>();      // CE-7035 — a lying round / stone a rioter may pick up (a live grenade is not a stone, CE-2238)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.FighterPilotState>();   // ⭐ CE-10003 (air combat RV-6) — a bandit's live "inbound" (one missile at a time); the MOTION node writes it, never the brain phase
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.AirArena>();            // ⭐ CE-10003 — the arena (AirArenaSystem writes it serially, before the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.EffectState>();                         // CE-7035 — an effect on a man (a rioter's target choice, CE-2238)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.WeaponAmmo>();               // CE-4610 — the SITREP ammo colour (StaffComposerSystem.AmmoOf): a man's rounds, a tick old
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();      // a member aboard
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();    // SquadEmbarkPlay.Outcome — the carrier's seats
            // ⭐⭐ CE-13320 (aero, 2026-12-30; found by BACKEND under HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 — ir-police-cordon threw in 30 s:
            //   "a read of Utterance on entity 1 while processing 33") — HEARING A SHOUT IS A CROSS-ENTITY READ: Utterances.HeardWithin scans
            //   the speakers round a listener (CivilianBehavior.WarnedOff — a cordon sentry's Warning). ⛔ A SPEAKER WRITES HIS OWN Utterance
            //   IN THIS PHASE (HoldTheLineBehavior.WarnAnyoneTooClose), so this is a LAST-TICK read, not a stable one — ⭐ which is also right
            //   in the world: a man hears a shout a moment after it is made, never the instant it leaves the mouth.
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Civilians.Utterance>();
            // ⭐ CE-13405 — who is talking to whom: a talker reads the others' Partner (pairing, the floor); each writes only his own, so it is a last-tick read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Civilians.Partner>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.EngagementArea>();     // EngagementAreas.HasSuperiorSet — the superior's sector
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.RecentSenses>();       // SquadDefendPlay.RoundAtAMan — a round at a member
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.Locomotion>();                      // Locomotions.Of — a member's locomotion
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Perception.Radar.RadarSignature>();    // ⭐ CE-4617 — the radar SAM's salvo reads a target's cross-section (AmmoChoice.InDomain's lock floor); stamped at spawn, written by nothing in the phase
            ParallelReadCheck.DeclareManaged<Fdp.Toolkit.Terrain.TerrainObjectKey>();                 // RoomDrill.OrderFor — a door / room key
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.DoorState>();                      // RoomDrill.OrderFor — the door's state
            // ⭐ CE-3490 — the rest of what the world query's door table carries (DoorStates.Of → BuildingDamageTable, CraterTable, FelledTrees,
            //   PlaceKnowledgeTable, WindowTable): any brain that asks the ground height or a line of sight (WorldQuery.Of) reads them. Each is written
            //   only by its own system (BuildingDamageSystem, GroundDamageSystem, PlaceKnowledgeSystem), the weapon phase or network ingress — never in
            //   the brain phase ⇒ tick-start reads. 📐 dr-dragon-village under HROT_READ_CHECK THREW in the air attack's missile defence (latent for any
            //   brain near a scenario-placed building)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.BuildingDamage>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.WindowDamage>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.GroundDamage>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.TreeDamage>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.MinefieldKnowledge>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(); // an HSM condition on a member's capabilities
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.CombatTemperament>();  // TemperamentOf.Has — a member's temperament
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Motion.Descent>();                         // SquadFastRopePlay — a member on the rope
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.TurretPose>();           // BatteryFireMissionPlay.Plan — a gun's pose
            ParallelReadCheck.DeclareUnmanaged<SimVelocity>();                                        // SquadAirborneExitBehavior.Plan — the carrier's velocity
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.CarrierSeats>();       // an HSM action on the carrier's seats (embark / dismount)
            // ⭐ CE-3450 (D-5) — measured by the read-check survey on showcases/city-battle and by reading the readers:
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Physics.Components.PhysicsCollider>();     // Embarkation.HullRadius — the vehicle's hull (nobody writes it in the phase)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Creatures.Demeanour>();                         // ThreatDanger.ShowsHandsUp — another man's gesture: written in the
                                                                                                       //   phase by CivilianBehavior (own) and AimAndFireExecutor's warning
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.Stress>();
            // ⭐ CE-4810 G-4b — measured by mk-stress / mk-combat-check under HROT_READ_CHECK=1: a man's stress step (StressModel.EnemyShare → ThreatDanger.Of → Armament.Judge → SeeingConditions.Of → ScenarioTime.TryClock) reads the
            //   scenario clock entity; ScenarioClock is written only by its attribute installer / the scenario load (never in the brain phase) ⇒ a tick-start read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Weather.ScenarioClock>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Weather.WeatherConditions>();   // … and the SAME call reads the world environment (WeatherField.GlobalOf → SeeingConditions.Of, Armament.cs:57): written only by its attribute installers / the load
            // ⭐ CE-4810 G-4b — the HeartRate measure reads the belt's DevicePanel through DeviceOutputs.TryRead (measured: HROT_READ_CHECK=1 threw on mk-stress). Written ONLY by a device's own logic in the device tick
            //   (DevicePanels.Write: HeartRateSensorBehavior.cs:149, RangefinderBehavior.cs:178; the first write ADDS it, DevicePanel.cs:79) — i.e. in the phase ⇒ a LAST-TICK read (a value one tick old), not a stable one
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Devices.DevicePanel>();
            // ⭐ CE-4810 G-4b — the MuzzleSafety measure reads the trainee's MuzzleSweep: written ONLY by EngagementFigureSystem.SampleMuzzle (serial, the brain's Simulation phase, before the brain phase) and created zeroed on the
            //   first tick he has a rifle (so it is in the last-tick view long before a course reads it) ⇒ a tick-start read
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.MuzzleSweep>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Perception.Components.SensorMount>();   // ⭐ CE-4591 (terrain lane, cross-lane) — ThreatDanger → EqsTerrainSight.Mount: a contact's eye point (nobody writes it in the phase); found red by wreck-blocks-street under HROT_READ_CHECK=1             // ⭐ CE-7015 — a platoon asks whether its men are broken (CombatEffective.IsStanding; the stress job writes it in its own phase)

            // ⭐⭐ CE-13176 / R-4435 (§18.2d) — the EXISTENCE checks that CE-13176 made honest. Until it, HasComponent<T>(other) answered from
            //   the LIVE world while the read that followed took the last-tick copy, so these cross-entity checks were invisible to the survey.
            //   Measured by the ten civilian demos under HROT_READ_CHECK=2, diffed against the SAME run at the base sha:
            //     pre-existing, surfaced before and still here: AreaEffectCloud, LaidDownWeapons
            //     NEW - reachable only once the fix stopped the earlier throw: UnitEntity, PersonCarrier, KnownCombatantList,
            //       TargetMechanism, MapGraphic, PartDamage
            //     GONE - the fix removed the disagreement outright: EffectState, Demeanour
            //   KnownCombatantList ALSO shows a cross-write in BOTH surveys - a separate N-11 defect (another entity's value may change only
            //   by a command); declaring the READ does not address it. Reported to backend, not fixed here.
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Navigation.LinkTraversal>();   // ⭐ CE-13409 — is another man still getting into the car (PhysicalPresence, BoardingDoors)
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.AreaEffectCloud>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.LaidDownWeapons>();        // WeaponLaying.IsLaidDown: Has then GetComponentRO
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.KnownCombatantList>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.TargetMechanism>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Physics.BodyParts.PartDamage>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Perception.MapGraphic>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            ParallelReadCheck.DeclareUnmanaged<Fdp.Core.CommandHierarchy.UnitEntity>();
            // ⭐ CE-19052 (ship lane) — AmphibiousAssaultBehavior and CombatEffective ask whether a squad is still stowed aboard its ship; only the serial ShipToShoreSystem removes it
            ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Squad.Components.StowedAboard>();
        }
    }
}

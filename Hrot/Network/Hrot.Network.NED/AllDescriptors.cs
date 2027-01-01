using System;
using CycloneDDS.Schema;

namespace Hrot.NED.Descriptors
{
    public enum EDescriptorType
    {
        dtEntityMaster     = 0,
        dtEntityInfo       = 1,
        dtWorldPos         = 2,
        dtMapVisualOverlay = 3,
        dtMapRoute         = 4,
        dtEntityDamage     = 30,
        dtMapEntitySymbol       = 40,
        // Cognitive (Brain-owned) descriptor ordinals.  Values match NavigationIntentEgressTranslator
        // and EntityMissionEgressTranslator ordinals so compile-time schema checks are consistent.
        dtEntityMission    = 51,
        dtNavigationIntent = 52,
        dtNavigationStatus = 53,             // Muscle-owned nav-completion status
        dtDeferredTakeOwnership = 54,        // Out-of-band pre-genesis routing (Brain → Muscle)
        dtOwnershipUpdate       = 55,        // Out-of-band authority handover notification (Muscle → Brain)
        // Sensor / Raycast / Path
        dtSensorConfig          = 60,
        dtRaycastRequestBatch   = 61,
        dtSensorTrackState      = 62,
        dtRaycastResponseBatch  = 63,
        dtPathRequestBatch      = 64,
        dtPathResponseBatch     = 65,
        dtGroundClampingOverride= 66,
        // Weapon / Fire interaction
        dtWeaponFireRequest     = 80,
        dtWeaponFire            = 81,
        dtMunitionDetonation    = 82,
        dtEntityHitDamage       = 83,
        dtAudioTargetDetected   = 84,
        dtNearMiss              = 85,        // ⭐ CE-3064 — a round passed close to a unit (Muscle → Brain)
        // Mission control
        dtMissionControlRequest = 90,
        dtMissionControlAck     = 91,
        // Tactical intent (Brain-to-Brain)
        dtTacticalIntentRequest = 92,
        // ⛔ 93 / 94 — RETIRED 2026-10-01 with the AreaQuery pipeline (dtAreaQueryRequestBatch /
        //   dtAreaQueryResponseBatch, topics "AreaQueryRequestBatch" / "AreaQueryResponseBatch"). A WIRE-CONTRACT
        //   REMOVAL: a peer still on the old build publishes topics nobody reads. ⛔ Never reuse 93 or 94.
        //   📄 docs/designs/eqs-2/EQS_Design_v1.3_final.md §18.
        // EQS v1.3 sensor config and result topics
        dtEqsSensorConfig        = 95,
        dtEqsResult              = 96,
        // ⭐ CE-484 — behaviour fault notification (any node → every operator UI). 📄 DESIGN_Behaviour_Fault_And_Teardown.md §4c
        dtBehaviorFault          = 97,
        // ⭐ CE-3048 — a unit's AI intent (task · SOP · ROE), published by its Brain owner, started by the node that gains
        //   the Brain. TransientLocal. 📄 docs/DESIGN_Sensors_And_Doctrine.md §7.7
        dtBrainIntent            = 98,
        // ── Animation control (Brain ↔ Muscle) — DD-2 §6.
        //    Block 100–119 reserved for animation; new entries append within block.
        //    Channels (intent + status pairs)
        dtAnimationChannelIntent      = 100, // Brain → Muscle: AnimationChannel intent (DD-2 §2.2)
        dtAnimationChannelStatus      = 101, // Muscle → Brain: AnimationChannel status (DD-2 §2.2)
        dtLookAtChannelIntent         = 102, // Brain → Muscle: LookAtChannel intent  (DD-2 §2.3)
        dtLookAtChannelStatus         = 103, // Muscle → Brain: LookAtChannel status  (DD-2 §2.3)
        //    Stance descriptor pair (CQRS — not a channel)
        dtStanceIntent                = 104, // Brain → Muscle: StanceIntent          (DD-2 §3)
        dtStanceStatus                = 105, // Muscle → Brain: StanceStatus          (DD-2 §3)
        //    Side-buffer pair (queue spec + queue progress)
        dtAnimationMontageQueue       = 106, // Brain → Muscle: AnimationMontageQueue (DD-2 §4)
        dtAnimationMontageQueueState  = 107, // Muscle → Brain: queue-state           (DD-2 §4.3)
        // ⭐ Buildings Stage 5b — a terrain door's live state (owner → every node). 📄 docs/DESIGN_Building_Interiors.md §3j
        dtDoorState                   = 120,
        // 121 retired (5d-1's door-only EntityDoorCommand; never reuse)
        // ⭐ R-221 — an actor's interaction with an entity it does not own (any kind) → the target's owner. 📄 docs/DESIGN_Entity_Interactions.md
        dtInteractionRequest          = 122,
        // ⭐ CE-3136 P-7a — a static obstacle's box (creator → every node, before promotion). 📄 docs/DESIGN_Peek_And_Fire.md §9
        dtObstacleShape               = 123,
        // ⭐ WL-1b (CE-1049) — a turret part's pose (the MuscleGround group → every node). 📄 docs/DESIGN_Weapon_Layers.md §5b
        dtTurretPose                  = 124,
        // ⭐ WL-2b (CE-1049, W-11 / R-267) — a turret's order (Brain group → Muscle) and the muscle's report (MuscleGround → Brain).
        dtWeaponTask                  = 125,
        dtWeaponTaskStatus            = 126,
        // ⭐ WL-6 (W-13d, R-272) — the weapon brain's posture of a unit's weapon (Brain group → every node). 📄 docs/DESIGN_Weapon_Layers.md §5h
        dtWeaponPosture               = 127,
        // ⭐ CE-3173 S4e — an operator's motion axes (the Brain group → the Muscle). 📄 docs/DESIGN_Entity_Control.md §8c
        dtManualDrive                 = 128,
        // ⭐ CE-3172 S4e — which station holds a unit (the Brain group → every node; C-3). 📄 docs/DESIGN_Entity_Control.md §8c
        dtPossessedBy                 = 129,
        // ⭐ CE-3174 (C-7) — a unit's ammunition per mount (the Brain group → every node, for the FPS HUD). 📄 docs/DESIGN_Entity_Control.md §8d
        dtWeaponAmmo                  = 130,
        // ⭐ CE-3110 I-2b (R-224) — a vehicle's passenger list, the vehicle's owner (Brain group) → every node, which derives the
        //   passenger's side from it. 📄 docs/DESIGN_Entity_Interactions.md §7.1c
        dtPassengerBuffer             = 131,
        // ⭐ Weapon systems WS-1 (W-C, R-136) — a weapon system's deploy state, its owner (Brain group) → every node.
        //   📄 docs/designs/weapons/DESIGN_Weapon_Systems.md §2, §6
        dtWeaponSystemState           = 132,
        // ⭐ CE-2189 — a missile launched at an aircraft (Muscle → its Brain). 📄 docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md §3c
        dtMissileWarning              = 133,
        // ⛔ RESERVED — CE-2188's flare / chaff request (Brain → Muscle), RETIRED by BS-1-DESIGN §5.4c (a release is an ordinary
        //   WeaponFireRequest on the dispenser mount). No translator uses it. ⚠ Do NOT reuse 134.
        dtDispenseCountermeasure      = 134,
        // ⭐ CE-3210 — the damage per body part (the Health owner, Brain group → every node). 📄 docs/designs/hit-location/… HL-6.
        //   ⚠ 135 / 136 measured free on backend, ui and behaviors 2026-10-16.
        dtPartDamage                  = 135,
        // ⭐ CE-3210 — where rounds struck a body (the Muscle → every node). HL-8.
        dtHitMarks                    = 136,
        // ⭐ Airborne insertion B-1 — a body coming down a rope or under a canopy (the position's owner, Muscle → every node). D-1.
        //   ⚠ 137 measured free on backend, ui and behaviors 2026-10-16.
        dtDescent                     = 137,
        // ⭐ CE-3216 S1-0 (R-3012, W-8) — the scenario clock (start time) on the World Environment, Brain group (its creator owns it).
        dtScenarioClock               = 138,
        // ⭐ CE-3216 S1 (R-3012) — AUTHORED weather (the global on the World Environment, a region's on a Weather Region), Brain group.
        dtWeather                     = 139,
        // ⭐ CE-1128 — a round marked a surface of the world (Muscle → every map host): the puff and the mark. 📄 docs/DESIGN_Visual_Effects.md §10.
        //   ⚠ 138 / 139 are backend's (dtScenarioClock, dtWeather, measured on origin/backend 2026-10-16) — 140 measured free on all three lanes.
        dtRoundImpact                 = 140,
        // ⭐ CE-1153 — the brain's verdict on the operator's last USE press (Brain group → every node, for the FPS HUD).
        //   📄 docs/DESIGN_Entity_Control.md §8h.6. Reserved for this item at dispatch; measured free on ui, behaviors, backend, coordinator.
        dtOperatorUseStatus           = 141,
        // ⭐ CE-3219 (civilians B-1, CV-6) — a person's stored non-lethal effects, beside Health (Brain group → every node).
        //   📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.3. Measured free on ui, behaviors, backend, coordinator.
        dtEffectState                 = 142,
        // 143 retired (CE-4628 §10c: dtGesture's gesture is the Kind of dtDemeanour 153 now; never reuse)
        // ⭐ CE-3219 part 3 (civilians B-1, R-3014) — a gas / smoke cloud's description, its creator → every node (no group).
        //   📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b. Measured free on ui, behaviors, backend, coordinator.
        dtAreaEffectCloud             = 144,
        // ⭐ CE-3238 (civilians B-16, AW-22) — a man's hostile act and its kind (Brain group → every node).
        //   📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.16. Measured free on ui, behaviors, backend, coordinator.
        dtHostileAct                  = 145,
        // ⭐ CE-3250 (behaviors' BR-3) — a report up the chain of command (an event topic, every node). 📄 DESIGN_Building_Clearing.md §5b.
        //   Measured free on ui, behaviors, backend 2026-10-18.
        dtSquadReport                 = 146,
        // ⭐ CE-3252 (LD-1 / LD-2) — where a person looks: the wanted look and the head turn (Muscle group → every node).
        //   📄 docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md §3.2a. Measured free on ui, behaviors, backend, coordinator 2026-10-18.
        dtLookState                   = 147,
        // ⭐ CE-3256 (BR-4) — a man in custody: detained, restrained, searched (Brain group → every node). 📄 DESIGN_Entity_Interactions §7.6.
        //   Measured free on ui, behaviors, backend, coordinator 2026-10-19. ⚠ FDP states it too (CustodyRules.CustodyDescriptorOrdinal; a rail pins it).
        dtCustody                     = 148,
        // ⭐ CE-3257 (BR-5) — a man leaning round a corner (Brain group → every node). 📄 hit location §13. Measured free on ui, behaviors,
        //   backend, coordinator 2026-10-19.
        dtLean                        = 149,
        // ⭐ CE-3259 (BR-6/BR-7) — behaviors' CombatProficiency (CE-2273), its brain → every node: the hit model (the muscle) and the
        //   visual sensor read it where they resolve. Measured free on ui, behaviors, backend, coordinator 2026-10-19.
        dtCombatProficiency           = 150,
        // ⭐ CE-3261 — behaviors' EngagementArea (CE-2282), its brain → every node: a commander's NoFire reaches the brain nodes of the men
        //   under him, wherever they run. Measured free on ui, behaviors, backend, coordinator 2026-10-19.
        dtEngagementArea              = 151,
        // ⭐ CE-3264..3266 (G1/G2/G3, Civilians §7.18) — what a man says, how a civilian seems (Brain group → every node), a blow struck (an
        //   event topic, every node). Measured free on ui, behaviors, backend, coordinator 2026-10-19.
        dtUtterance                   = 152,
        dtDemeanour                   = 153,
        dtMeleeStrike                 = 154,
        // ⭐ CE-3271 (Q94 D, R-3018) — a spawn's birth level: the creator asks, the position's owner resolves it (Muscle group → every node).
        //   📄 docs/blueprints/Architect_Question_94_Brain_Geometry_Sites.md §5.2a. Measured free on ui, behaviors, backend, coordinator 2026-10-19.
        dtSpawnLevel                  = 155,
        // ⭐ CE-1223 (Entity Control §8k S-2, R-1010) — when a man was last under fire (Muscle group → every node): a remote station's spread ring reads it. Measured free on ui, behaviors, backend, coordinator 2026-10-19.
        dtUnderFire                   = 156,
        // ⭐ CE-4153 (docs/DESIGN_Scenario_Entity_Keys.md S3) — an entity's STABLE scenario identity (its creator → every node, no group): whichever
        //   node owns the entity at save time writes the same file key. 157 measured free in this tree 2026-10-31 (the 160–169 block is Traffic's).
        dtEntityGuid                  = 157,
        // ⭐ macros S3a ③ (docs/DESIGN_Scenario_Macros.md §14 SR-170 / SR-175 / SR-178, R-134) — a macro instance, its expansion verdict and an expanded
        //   entity's origin (each its creator → every node, no group). 158 / 159 / 170 measured free on all four lanes 2026-11-02 (160–169 is Traffic's block).
        dtMacroInstance               = 158,
        dtMacroExpansionStatus        = 159,
        dtMacroOrigin                 = 170,
        // ⭐ macros S3a ⑤ (docs/DESIGN_Scenario_Macros.md §14.2 SR-180, R-134) — the placement query pair, the dtPathRequestBatch / dtPathResponseBatch shape
        //   (enum only: a topic of its own, not a creation-request arm). ⚠ 180 / 181, NOT 171 / 172: the rules took 171–179 on behaviors the
        //   same day (dtObjectiveStatus 171, NOTE_Behaviors_To_Backend_Descriptor_170.md) — measured free on all four lanes 2026-11-02.
        dtPlacementRequestBatch       = 180,
        dtPlacementResponseBatch      = 181,
        // ⭐ AQ93 §12 N4 (R-4056) — the TRAFFIC block 160–169, kept clear of the sequential run so lanes cannot collide (TKB 8812
        //   was allocated twice on 2026-10-17). The scenario's traffic settings: the Brain creates them, the Traffic group serves them.
        dtTrafficDemand               = 160,
        // ⭐ rules S1-a (docs/DESIGN_Scenario_Rules.md §00.8) — the RULES block 171–179: 171 an objective / measure / trigger's status (its Brain →
        //   every node); 172 dtExerciseResult and 173 dtPlayerMessage are S2's. ⚠ 170 went to backend's dtMacroOrigin the same afternoon
        //   (both lanes measured it free 2026-11-02, two hours apart) — the rules moved up one; macros and rules share the 170s.
        dtObjectiveStatus             = 171,
        //   ⭐ rules S2-e / S2-f — 172 the exercise's phase and outcome per side (the World Environment's owner → every node, state); 173 a message to
        //   the players (an EVENT topic: published once by the raising node, raised again on every other).
        dtExerciseResult              = 172,
        dtPlayerMessage               = 173,
        //   ⭐ rules V-3 (§00.10) — 174 a trigger's when-leaves with their live values (its owning Brain → every node; STATE, sampled ≤ 2 Hz and only while ui.rules-live-values is on).
        dtRuleLeaves                  = 174,
        //   ⭐ CE-3364 D5 — 175 a man taken out of the fight by a hit (the ManDownedEvent of the node that applies his Health → every other node; an EVENT topic, the dtPlayerMessage shape). 175 measured free on all four lanes 2026-11-03.
        dtManDowned                   = 175,
        // ⭐ macros wire fix — an entity's authored name (<c>RefKey</c>, "@Key"), its creator → every node (no group, as dtMacroOrigin): a RUNTIME-inserted entity carries its key only
        //   on the creating node otherwise, and the live "@Key" scope finds nothing on the others. 182 measured free on backend, ui, behaviors, coordinator 2026-11-02 (180/181 are the
        //   placement pair; 175–179 stay the rules block's).
        dtRefKey                      = 182,
        // ⭐ CE-4391 S-1 (docs/DESIGN_Terrain_Import_UTM.md §8.2 B-11) — a building's wall breaches, the node that DECIDED them (no group: the entity's creator
        //   keeps it) → every node; the receiver's DoorStates.Damage unions every such entity. 183 measured free on backend, ui, behaviors, coordinator 2026-11-10
        //   (the highest in use was 182). ⚠ the toolkit states it too (BuildingDamageSystem.DescriptorOrdinal; a rail pins it).
        dtBuildingDamage              = 183,
        // ⭐ CE-4591 (P-4; docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7) — one ground cell's craters, the node that DECIDED them (no group: the entity's creator keeps it)
        //   → every node; the receiver's DoorStates.Craters unions every such entity. 184 measured free on backend, ui, behaviors, coordinator 2026-11-14 (the highest in use was 183).
        //   ⚠ the toolkit states it too (GroundDamageSystem.DescriptorOrdinal; a rail pins it).
        dtGroundDamage                = 184,
        // ⭐ CE-4603 (B-6; docs/DESIGN_Vehicle_Breaching.md §7.7) — one cell's felled lone trunks, the node that felled them → every node (DoorStates.Trees). 185 measured free
        //   on every lane 2026-11-14. ⚠ the toolkit states it too (TreeDamageSystem.DescriptorOrdinal; a rail pins it).
        dtTreeDamage                  = 185,
        // ⭐ CE-11116 (R-11025; docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md P-2) — one cell's collapsed solid buildings (garages, sheds: their centre key, when, why, the blast point), the node that DECIDED
        //   them → every node (DoorStates.Solids). 269 measured free on every lane 2026-12-14 (the highest in use was 268). ⚠ the toolkit states it too (SolidDamageSystem.DescriptorOrdinal; a rail pins it).
        dtSolidDamage                 = 269,
        // ⭐ CE-4601 (B-4; docs/DESIGN_Vehicle_Breaching.md §7.6) — a bulldozer's blade-cut marker, Brain group → the Muscle that cuts. 186 measured free on every lane
        //   2026-11-14. ⚠ BladeCutTranslators state it; a rail pins it.
        dtBladeCut                    = 186,
        // ⭐ CE-5001 (B-3b, V-17; docs/DESIGN_Vehicle_Breaching.md §7.16) — a vehicle's contact with a barrier, the deciding node → every node (the driver's HUD cue, the dust,
        //   the crash). A one-shot world event, not a descriptor. 187 measured free on every lane 2026-11-14.
        dtContactBreach               = 187,
        // ⭐ CE-4617 (B-1, RS-10; docs/designs/air-attack/DESIGN_Radar_SAM.md) — a radar's emission, the owner (brain) → every node.
        //   Measured free on ui, behaviors, backend, coordinator 2026-11-15 (the highest in use was 187).
        dtRadarEmission               = 188,
        // ⭐ CE-4623 AB-3 (docs/designs/animals/DESIGN_Animals.md §6.1) — an animal's state (Brain group → every node): mode, fear band, species,
        //   flags; and a bird flock's state. Measured free on ui, behaviors, backend, coordinator 2026-11-16.
        dtAnimalState                 = 189,
        dtFlockState                  = 190,
        // ⭐ CE-4624 (docs/designs/minefields/DESIGN_Minefields.md §3a, §6.1) — a minefield (authored: parameters + lanes), its struck / cleared mines (the deciding
        //   node → every node), a side's knowledge of it (the deciding node → every node). 191–193 measured free on every lane 2026-11-16. ⚠ Fdp.Toolkit.Terrain.Minefields
        //   states them (MinefieldDescriptorOrdinal …); a rail pins them.
        dtMinefield                   = 191,
        dtMinefieldStrikes            = 192,
        dtMinefieldKnowledge          = 193,
        // ⭐ CE-2468 (DESIGN_Minefields.md §9b) — a side's knowledge of a place under fire (the deciding node → every node). 210 measured free on every branch 2026-11-21 (210–215 unassigned).
        dtUnderFireKnowledge          = 210,
        // ⭐ CE-4624 MS-T4 — the lanes a node cleared through a field (the deciding node → every node); a clearer's tool marker (Brain group → the Muscle). 194–195 free on every lane 2026-11-16.
        dtMinefieldLanes              = 194,
        dtMineClearing                = 195,
        // ⭐ R-4276 / CE-4616 — the EXPERIMENTAL aggregate lanes' block 220–239: 220 dtAggregateUnit · 221 dtUnitSlotTable · 222 dtUnitHoldings
        //   (the contract, DECLARED by exp/agg-backend CE-8000 — Fdp.Toolkit.Aggregate, the owner → every node); then agg-backend 223–229,
        //   agg-behaviors 230–234, agg-ui 235–239 (reserved).
        dtAggregateUnit               = 220,
        dtUnitSlotTable               = 221,
        dtUnitHoldings                = 222,
        // ⭐ CE-10000 (R-10001, the `air` lane; docs/designs/air-attack/DESIGN_Air_Combat.md §4b, §7) — air combat: a fighter's order from its brain
        //   (Brain group → the motion node), the motion node's g / GCAS / live-threat report (Muscle group → every node), the authored arena (its
        //   creator's brain → every node). 216–219 measured free on every lane branch 2026-11-17 (the top of 207–219, so the convoy lane's three
        //   take 207 upwards, NOTE_Coordinator_To_Convoy_Ordinals.md); 219 is the air lane's spare, not declared.
        dtAirCombatSteer              = 216,
        dtFighterPilotState           = 217,
        dtAirArena                    = 218,
        // ⭐ R-4282 / CE-4631 — the `convoy` lane's block: 198–200 + three from 207 up (⛔ 201–206 are the TIME translators', NOTE_Coordinator_To_Convoy_Ordinals; 216–219 air); 196 dtRamOrder and 197 are the checkpoint's.
        // ⭐ CE-9007 (R-9007 / R-9012; docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md C-8) — a road column's formation, the Brain group (the convoy behaviour
        //   writes both) → every node: the lead's FormationController, a follower's EXPLICIT-leader slot (a commander-led slot is derived on every node by
        //   UnitHierarchySystem from the replicated assign events, so it is not sent). 198–199 measured free on every lane 2026-11-17.
        dtFormationController         = 198,
        dtFormationFollower           = 199,
        // ⭐ CE-4622 K-2 — a hull's ram order (Brain group → the node that moves it). 196 fixed by the coordinator (197 held).
        dtRamOrder                    = 196,
        // ⭐ CE-4664 (thermal drivers TD-14; docs/designs/thermal/DESIGN_Thermal_Drivers.md §4b) — one ground cell's warm vehicle stands, the node that moves the
        //   vehicles (no group: the entity's creator keeps it) → every node. 242 fixed at dispatch (HANDOFF_Coordinator_To_Backend_Thermal_Drivers.md; 240 / 241 backend's).
        //   ⚠ the toolkit states it too (GroundHeatMarkSystem.DescriptorOrdinal; a rail pins it).
        dtGroundHeatMarks             = 242,
        // ⭐ CE-4657 (thermal drivers TD-3 / TD-6; DESIGN_Thermal_Drivers.md §4) — an entity's heat source (the node that moves it, the Muscle group → every node) and
        //   its fire spots (the Health owner, the Brain group → every node). 240 / 241 fixed at dispatch (HANDOFF_Coordinator_To_Backend_Thermal_Drivers.md).
        dtHeatSource                  = 240,
        dtFireState                   = 241,
        // ⭐ CE-4670 (vehicle appearance VA-S2, VA-12) — a vehicle's hatches / doors / ramps (the boarding arbiter → every node). 244 dtVehicleLights reserved (VA-S3).
        dtVehicleOpenings             = 243,
        dtVehicleLights               = 244,   // ⭐ CE-4670 (VA-S3) — lights (the Brain group → every node)
        dtBayRequest                  = 287,   // ⭐ CE-13445 Q4 (R-180) — an open-lot bay asked (the asker's Brain group → the muscle)
        dtBayGrant                    = 288,
        dtTripLeg                     = 289,   // ⭐ CE-13445 Q1 — the switch asked by the car's brain (the Brain group → the traffic node)   // ⭐ CE-13445 Q4 — its answer (the muscle group → every node)
        // ⭐ CE-5033 (glass windows GW-2; docs/DESIGN_Glass_Windows.md D-3) — a building's damaged window panes, on its damage entity, the deciding node (no group) → every node.
        //   245 measured free on backend, ui, behaviors, coordinator 2026-11-18 (243 / 244 are backend's). ⚠ the toolkit states it too (BuildingDamageSystem.WindowDescriptorOrdinal; a rail pins it).
        dtWindowDamage                = 245,
        // ⭐ CE-11034 (R-11014; docs/designs/audio/DESIGN_Ambience.md) — an AMBIENCE LAYER (kind, intensity, radius, end time), its creator → every node (no group; the gateway's DPS row reads it).
        //   246 measured free on every origin branch's AllDescriptors.cs and nowhere else in the tree, 2026-11-22.
        dtAmbience                    = 246,
        // ⭐ CE-4693 (bridge laying BL-S3) — a bridge engineer's span and its brain's order (the Brain group → every node; the mover reads it). 247 measured free on every branch 2026-11-25.
        dtBridgeCarried               = 247,
        // SD-S4b (devices sec 3.13b D-82 / D-88, cluster-correct) - a fire-control device's FireControl (the Brain group: what the device asks of its weapon, the guide line, the stick; the muscle that flies the round reads it) and
        //   the flight of the round it launched (GuidedFlight, the Muscle group, written ON THE WEAPON; the device's brain reads it). 248 / 249 measured free on every origin branch 2026-11-29.
        dtFireControl                 = 248,
        dtGuidedFlight                = 249,
        // ⭐ CE-11088 (marksmanship §25 BR-6) — a pop-up target's CHANGING state (Up, UpSince, Exposure, DownReason, Origin): the Muscle (TargetMechanismSystem) → every node, so the brain's evaluation and gateway read the same state. 250 measured free.
        dtTargetMechanism             = 250,
        // ⭐ CE-3519 (marksmanship §25 BR-1) — the CLOSED shot records and the engagement ROWS as keyed state (key = origin node + sequence), the Muscle → the brain; ingress-built local copies. 251 / 252 measured free.
        dtAimedShotRecord             = 251,
        dtEngagementFigureRow         = 252,
        dtTargetSchedule              = 253,   // ⭐ CE-3525 (marksmanship §25 BR-6 correction) — a pop-up target's AUTHORED schedule, brain (the creator) → the muscle, once
        // ⛔ 254 / 255 RETIRED, NEVER REUSE (CE-3533, marksmanship §26 D-5) — CE-3526's dtCourseDefinition / dtCourseProgress: the course runs on the brain, nothing about it crosses the wire.
        // ⭐ RESERVED 256 … 263 for the BEHAVIORS lane (coordinator, 2026-12-04; user-approved) — the drone + malfunction topics of DESIGN_Drone_Operator_Training.md §13.10 /
        //   DESIGN_Malfunctions.md: dtRemoteControl, dtDroneLink, dtDroneBattery, dtFlightContact (CE-2502), dtMalfunctions (CE-2505), dtAirframeCondition (CE-2509),
        //   dtMalfunctionReactions (CE-2510), one spare. Behaviors allocates inside it as it builds; ⛔ every other lane takes its next ordinal from 264 up.
        //   (Two lanes taking "the next free number" at once is how ids collided before; an ordinal is wire format, never renumbered.)
        dtRemoteControl               = 256,   // ⭐ CE-2502 (drone §13.5, DT-0b) — a ground station's command, its brain → the drone's brain
        dtDroneLink                   = 257,   // ⭐ CE-2502 — a drone's link + telemetry, its brain → the station
        dtDroneBattery                = 258,   // ⭐ CE-2502 — a drone's battery, its brain → the station
        dtFlightState                 = 259,   // ⭐ CE-2502 — a flyer's Airborne flag ONLY, the Muscle → every node (the reservation's "dtFlightContact": the as-built replicates the flag every reader already reads)
        dtMalfunctions                = 260,   // ⭐ CE-2505 (malfunctions §3c, MF-1c) — an entity's malfunction registry, its brain → every node (never read by the muscle, §26)
        dtAirframeCondition           = 261,   // ⭐ CE-2509 (drone §13.10, MF-3) — an aircraft's physical condition (thrust, yaw drift, gust), its brain → the muscle
        dtMalfunctionReactions        = 262,   // ⭐ CE-2510 (drone §13.4, MF-4) — the trainee's reactions to an entity's malfunctions, its brain → every node (the measure, the debrief)
        dtFlightSegment               = 263,   // ⭐ CE-2515 (drone §9.6) — a SEALED segment of a drone's flight (FlightSegment), keyed node + sequence, published ONCE by the node that sealed it → every node (the debrief); the reservation's spare
        // ⭐ CE-3538 (devices §3.8 LS-14, R7-8; backend's ordinals from 264, NOTE_Coordinator_To_Backend_Descriptor_Ordinals_Reserved) — a device's LASER on a split cluster:
        //   where its logic points it (LaserPointing) and where it looks (DevicePose), its brain (the Brain group) → every node — the muscle traces the beam from them;
        //   and where the beam lands (LaserSpot), the muscle (the Muscle group, applied to a device by its descriptor) → every node — the device's brain reads its range.
        dtLaserPointing               = 264,
        dtDevicePose                  = 265,
        dtLaserSpot                   = 266,
        // ⭐ CE-6512 (training §48 LR-1; backend's ordinals from 264) — a brain's ask to put a body at a point (PlaceRequest), its brain → the node that owns the body's SimTransform (the dtManualDrive shape).
        dtPlaceRequest                = 267,
        // ⭐ CE-6016 (devices §3.13h LS-5; backend's ordinals from 264) — the scenario's lethality scales (LethalitySettings), the Brain group's, applied on every other node (the muscle resolving damage reads it).
        dtLethalitySettings           = 268,
        // ⭐ CE-13010 (MF-1 B-3, FP-3; R-4405; backend's ordinals from 264; 270 measured free on behaviors, ui, coordinator, unreal-ig, terrain, convoy 2026-12-17) — a man IN a
        //   fighting position (FightingPositionOccupant), the Muscle → every node: the brain's only view of a hole (docs/designs/modern-front/DESIGN_Fighting_Position.md).
        dtFightingPosition            = 270,
        // ⭐ CE-3725 (docs/designs/motion-models/DESIGN_Link_Traversal.md LT-8; backend's ordinals from 264; 271 measured free on every origin branch 2026-12-21) — a body's CROSSING
        //   (LinkTraversal: a climb, a ladder), the Muscle (the node that moves it) → every node: the brain knows his hands are busy, the IG and the map draw the climb from its kind and progress.
        dtLinkTraversal               = 271,
        // ⭐ CE-13077 (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9b; 272 measured free on every origin branch 2026-12-21) — a drone's RADIO (RadioLink),
        //   the Muscle (the node that moves it, which models it: range, walls, the ground, jamming) → every node: the pilot's failsafe, the station and its OSD read it.
        dtRadioLink                   = 272,
        // ⭐ CE-13088 (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10; 273 / 274 measured free on every origin branch 2026-12-21) — which drone HQ a drone
        //   belongs to (DroneHqLink; its HQ's brain sets it at creation — the motion node's radio model needs the station) and a drone HQ's live stock (DroneStock), the Brain → every node.
        dtDroneHqLink                 = 273,
        dtDroneStock                  = 274,
        // ⭐ CE-3611 (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.7, C7; unreal-ig's CE-11133 rule 1; 275 measured free on every origin branch 2026-12-22) —
        //   which MOVING BUILDING a body stands in and where in it (Aboard), the Muscle (the node that moves it) → every node: a receiver draws the rider on the frame's replica.
        dtAboard                      = 275,
        // ⭐ CE-13030 (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §6.2a; 276 measured free on the origin branches 2026-12-22 — 275 is backend's dtAboard) — a soldier's
        //   "watching the sky" mark (AirWatch), his Brain → the perception node (the dtPlaceRequest shape).
        dtAirWatch                    = 276,
        // ⭐ CE-6569 (from CE-13022; 277 measured free on every origin branch 2026-12-22) — the scenario's fibre-optic share (FibreOpticShare) on the World Environment, the Brain
        //   group → every node: a drone's brain on another node than the loader reads it.
        dtFibreOpticShare             = 277,
        // ⭐ CE-13110 (docs/designs/naval/DESIGN_Water_And_Boats.md §10.10; 278 measured free on every origin branch 2026-12-22) — the ship a stowed squad's men are aboard (StowedAboard),
        //   the Brain group → every node: the commander's feed and the strength colour are read on other nodes than the squad's brain.
        dtStowedAboard                = 278,
        dtCargoRig                    = 279,   // ⭐ CE-13161 — a vehicle rigged for an airdrop, the node that moves it → every node
        dtDisplaySmoke                = 280,   // ⭐ CE-19001 (docs/designs/air-show/DESIGN_Air_Show.md) — an entity's coloured display smoke, the node that moves it → every node
        dtDisplaySlot                 = 281,   // ⭐ CE-19004 — an aircraft's place in a display formation, its brain → every node
        dtDiveOrder                   = 282,   // ⭐ CE-19010 (docs/designs/undersea/DESIGN_Undersea_Warfare.md §10) — a submarine's ordered depth, its brain → every node (the mover reads it)
        dtHullState                   = 283,
        dtLiquidStream                = 284,   // ⭐ CE-3909 (docs/designs/weapons/DESIGN_Flame_Weapons.md §9.8; R-3136) — a unit's flame / water stream: its arc and where it ends, the muscle → every node (an image generator included). 284 measured free on every origin branch 2026-12-27   // ⭐ CE-19010 — a hull's water and a submarine's depth (HullFlooding), the node that moves it → every node (its brain reads the depth, R-2037)
        dtGameplaySettings            = 285,   // ⭐ CE-6677 — the scenario's gameplay settings (GameplaySettings: the respawn delay) on the World Environment, the Brain group → every node. 285 measured free on every origin branch 2026-12-28
        dtPartner                     = 286,   // ⭐ CE-13405 — whom a person talks or argues with (Partner), the Brain group → every node; 286 free on every origin branch 2026-12-31
        // etc., all known descriptor types here
    }

    // Unified descriptor payload
    [DdsUnion]
    [DdsIdlFile("hrot-all-desc")]
    public partial struct EntityDescriptorUnion
    {
        [DdsDiscriminator]
        public EDescriptorType _d;

        [DdsCase(EDescriptorType.dtEntityMaster)]
        public EntityMaster EntityMaster;

        [DdsCase(EDescriptorType.dtEntityInfo)]
        public Hrot.NED.Descriptors.EntityInfo EntityInfo;

        [DdsCase(EDescriptorType.dtWorldPos)]
        public WorldPos WorldPos;

        [DdsCase(EDescriptorType.dtMapVisualOverlay)]
        public MapVisualOverlay MapVisualOverlay;

        [DdsCase(EDescriptorType.dtMapRoute)]
        public MapRoute MapRoute;

        // ⭐ CE-3228 / CE-3219 part 3 — a gas / smoke cloud asked for on one node and created on another (owner 0 ⇒ the default
        //   processor): the forwarded request must carry the cloud, or the creator builds a bare type-7202 entity nothing ends.
        [DdsCase(EDescriptorType.dtAreaEffectCloud)]
        public EntityAreaEffectCloud AreaEffectCloud;

        // ⭐ CE-4153 — a scenario-loaded (or authored) entity's stable key rides the forwarded creation request, so the node that CREATES it
        //   stamps the same EntityGuid the loading node read from the file.
        [DdsCase(EDescriptorType.dtEntityGuid)]
        public EntityStableGuid StableGuid;

        // ⭐ macros S3a ③ — an instance authored on one node and FORWARDED to the expanding node keeps its MacroInstance on the request (status / origin do not ride it).
        [DdsCase(EDescriptorType.dtMacroInstance)]
        public EntityMacroInstance MacroInstance;

        // ⭐ CE-4346 (X-3) — the weather (global or a region's) edited on a node that does not own it travels to the owner WHOLE, the way a route
        //   does (Details forms Q8: a list — the wind levels, the cloud layers — is not a scalar attribute). One encoding: the dtWeather topic's.
        [DdsCase(EDescriptorType.dtWeather)]
        public EntityWeather Weather;

        // ⭐ CE-11034 — an ambience layer asked for on one node and created on another (owner 0 ⇒ the default processor): the forwarded request must carry the layer,
        //   or the creator builds a bare type-8841 entity that sounds nothing (the dtAreaEffectCloud shape).
        [DdsCase(EDescriptorType.dtAmbience)]
        public EntityAmbience Ambience;

    }
}

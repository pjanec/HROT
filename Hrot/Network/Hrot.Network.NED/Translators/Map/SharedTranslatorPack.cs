using System.Collections.Generic;
using Hrot.Map.Common.Replication;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Modules.Geographic;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;

namespace Hrot.Map.Common.Translators
{
    /// <summary>
    /// Factory for the shared translator set that all <see cref="NodeRole"/> values
    /// install regardless of specialisation.
    ///
    /// <para><b>Translators created (in DDS ordinal order):</b></para>
    /// <list type="number">
    ///   <item><see cref="EntityMasterEgressTranslator"/>  — publishes entity births/deaths (ordinal 0).</item>
    ///   <item><see cref="EntityMasterIngressTranslator"/> — ghost-creates remote entities (ordinal -2).</item>
    ///   <item><see cref="EntityInfoEgressTranslator"/>    — publishes entity metadata such as affiliation (ordinal 21).</item>
    ///   <item><see cref="FireInteractionEventTranslator"/>— bidirectional fire-interaction events (Muscle egress / IG ingress).</item>
    ///   <item><see cref="EntityDamageEgressTranslator"/>  — publishes health changes to IG/ExCon (ordinal 30).</item>
    ///   <item><see cref="GeoSpatialEgressTranslator"/>    — publishes position/velocity for owned entities (ordinal 2); moved here
    ///     from <see cref="KinematicTranslatorPack"/> so Brain nodes can broadcast the initial WorldPos before
    ///     handing physics authority to the Muscle.</item>
    ///   <item><see cref="GeoSpatialIngressTranslator"/>   — ingests incoming WorldPos packets so every node (Brain, Muscle, IG)
    ///     can attach SimTransform to ghost entities and allow GhostPromotionSystem to advance lifecycle.</item>
    ///   <item><see cref="OwnershipUpdateTranslator"/>     — bidirectional authority-handover notification (Muscle egress / Brain ingress).</item>
    ///   <item><see cref="MapVisualOverlayEgressTranslator"/> — publishes tactical-graphic overlay geometry for owned area entities.
    ///     Moved here from <see cref="KinematicTranslatorPack"/> so Brain nodes (CGF) can publish overlays for area
    ///     entities they own — same rationale as <see cref="GeoSpatialEgressTranslator"/>.</item>
    ///   <item><see cref="MapVisualOverlayIngressTranslator"/> — applies incoming overlay geometry to ghost entities.
    ///     Needed on all roles (Brain and Muscle) so non-owning nodes maintain an up-to-date
    ///     <see cref="EditablePolyline"/> component for area entities published by the owning node.</item>
    ///   <item><see cref="MapRouteEgressTranslator"/> / <see cref="MapRouteIngressTranslator"/> — a route's <c>RoutePlan</c>, its
    ///     owner → every node (CE-2171: CGF owns scenario routes; SimHost follows them).</item>
    /// </list>
    /// </summary>
    public static class SharedTranslatorPack
    {
        /// <summary>
        /// Creates the shared translator instances.
        /// </summary>
        /// <param name="participant">Live DDS participant; passed to all translator constructors.</param>
        /// <param name="entityMap">Shared <see cref="NetworkEntityMap"/> for egress/ingress lookups.</param>
        /// <param name="localNodeId">Local node identifier; needed by <see cref="EntityMasterEgressTranslator"/>.</param>
        /// <param name="eventBus">
        ///   Application event bus; forwarded to <see cref="EntityMasterIngressTranslator"/>
        ///   so it can publish <c>DestroyEntityCommand</c> on entity teardown.
        /// </param>
        /// <param name="ghostCreationSystem">
        ///   Ghost-creation helper; used by <see cref="EntityMasterIngressTranslator"/>
        ///   and <see cref="MapVisualOverlayIngressTranslator"/> to materialise replicas of remote entities.
        /// </param>
        public static IEnumerable<INetworkTranslator> Create(
            DdsParticipant       participant,
            NetworkEntityMap     entityMap,
            int                 localNodeId,
            FdpEventBus          eventBus,
            GhostCreationSystem  ghostCreationSystem)
        {
            yield return new EntityMasterEgressTranslator(participant, entityMap, localNodeId);
            yield return new EntityMasterIngressTranslator(participant, entityMap, localNodeId, eventBus, ghostCreationSystem);
            yield return new EntityInfoEgressTranslator(participant, entityMap, localNodeId);
            yield return new EntityInfoIngressTranslator(participant, entityMap, eventBus, ghostCreationSystem, localNodeId);
            yield return new FireInteractionEventTranslator(participant, entityMap);
            yield return new EntityDamageEgressTranslator(participant, entityMap);
            // ⭐⭐⭐ CE-272 — the INGRESS half of EntityDamage belongs here, paired with its egress, exactly
            //   like EntityMaster/EntityInfo/GeoSpatial. It was ONLY in EntityStatesIngressPack (pure-IG),
            //   so a Muscle node never ingested Health: damage is applied on the Brain (authority), but the
            //   Muscle's copy stayed at the TKB default. 🔴 Measured on hill-attack (--mode all): targets
            //   at Health 0 on the Brain, Health 3000 on the Muscle — and the target-finding EQS runs on
            //   the MUSCLE (hill-attack DESIGN §1.3), so it never saw the targets die and the platoon
            //   re-engaged forever. That infinite loop is what CE-267's entity-removal was masking. The
            //   ingress guards on HasAuthority<Health>, so it never clobbers the owner's authoritative value.
            yield return new EntityDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ Buildings Stage 5b — a terrain door's live state, owner → every node (readers build their door table from their own view, R-219).
            yield return new EntityDoorStateEgressTranslator(participant);
            yield return new EntityDoorStateIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4391 S-1 — a building's wall breaches, the node that decided them → every node (each node's DoorStates.Damage unions every such entity).
            yield return new EntityBuildingDamageEgressTranslator(participant);
            yield return new EntityBuildingDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-5033 (glass windows GW-2) — the same entity's damaged window panes, the deciding node → every node (DoorStates.Windows).
            yield return new EntityWindowDamageEgressTranslator(participant);
            yield return new EntityWindowDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4591 (P-4) — a ground cell's craters, the node that decided them → every node (each node's DoorStates.Craters unions every such entity).
            yield return new EntityGroundDamageEgressTranslator(participant);
            yield return new EntityGroundDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4624 MS-T2 — the minefield (authored), its strikes and a side's knowledge: every node role (KG-9)
            yield return new EntityMinefieldEgressTranslator(participant);
            yield return new EntityMinefieldIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityMinefieldStrikesEgressTranslator(participant);
            yield return new EntityMinefieldStrikesIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityMinefieldKnowledgeEgressTranslator(participant);
            yield return new EntityMinefieldKnowledgeIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityUnderFireKnowledgeEgressTranslator(participant);               // ⭐ CE-2468 UF-2 — a side's knowledge of a place under fire
            yield return new EntityUnderFireKnowledgeIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityMinefieldLanesEgressTranslator(participant);                  // ⭐ CE-4624 MS-T4 — the lanes a node cleared
            yield return new EntityMinefieldLanesIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityMineClearingEgressTranslator(participant);                    // ⭐ CE-4624 MS-T4 — the clearer's tool marker (Brain group, the BladeCut pair)
            yield return new EntityMineClearingIngressTranslator(participant, entityMap);
            yield return new EntityBridgeCarriedEgressTranslator(participant);                    // ⭐ CE-4693 (BL-S3) — the bridge engineer's span and order (Brain group, the MineClearing pair)
            yield return new EntityBridgeCarriedIngressTranslator(participant, entityMap);
            yield return new EntityRamOrderEgressTranslator(participant);                        // ⭐ CE-4622 K-2 — the hull's ram order (Brain group, the MineClearing pair)
            yield return new EntityRamOrderIngressTranslator(participant, entityMap);
            yield return new EntityDiveOrderEgressTranslator(participant);                       // ⭐ CE-19010 — a submarine's ordered depth (Brain group, the mover reads it)
            yield return new EntityDiveOrderIngressTranslator(participant, entityMap);
            yield return new EntityHullStateEgressTranslator(participant);                       // ⭐ CE-19010 — a hull's water and a submarine's depth (Muscle group; its brain reads the depth)
            yield return new EntityHullStateIngressTranslator(participant, entityMap);
            yield return new EntityPlaceRequestEgressTranslator(participant);                    // ⭐ CE-6512 (training §48) — a brain's request to put a body at a point (Brain group → the SimTransform owner, the ManualDrive pair)
            yield return new EntityPlaceRequestIngressTranslator(participant, entityMap);
            yield return new EntityAirWatchEgressTranslator(participant);                        // ⭐ CE-13030 (Drone_War §6.2a) — the sky-watcher's mark (Brain group → the perception node)
            yield return new EntityAirWatchIngressTranslator(participant, entityMap);
            yield return new EntityStowedAboardEgressTranslator(participant);                    // ⭐ CE-13110 (naval §10.10) — a stowed squad's ship (278)
            yield return new EntityStowedAboardIngressTranslator(participant, entityMap);
            yield return new EntityLethalitySettingsEgressTranslator(participant);                // ⭐ CE-6016 — the scenario's lethality scales (Brain group, the TrafficDemand pair)
            yield return new EntityLethalitySettingsIngressTranslator(participant, entityMap);
            yield return new EntityFibreOpticShareEgressTranslator(participant);                  // ⭐ CE-6569 — the scenario's fibre-optic share (Brain group, the LethalitySettings pair)
            yield return new EntityFibreOpticShareIngressTranslator(participant, entityMap);
            yield return new EntityGameplaySettingsEgressTranslator(participant);                 // ⭐ CE-6677 — the scenario's gameplay settings (Brain group, the FibreOpticShare pair)
            yield return new EntityGameplaySettingsIngressTranslator(participant, entityMap);
            // ⭐ CE-4601 (B-4) — a bulldozer's blade-cut marker, its brain → the Muscle that cuts.
            yield return new EntityBladeCutEgressTranslator(participant);
            yield return new EntityBladeCutIngressTranslator(participant, entityMap);
            // ⭐ CE-4603 (B-6) — a cell's felled lone trunks, the felling node → every node (DoorStates.Trees).
            yield return new EntityTreeDamageEgressTranslator(participant);
            yield return new EntityTreeDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-11116 — a cell's collapsed solid buildings, the deciding node → every node (DoorStates.Solids)
            yield return new EntitySolidDamageEgressTranslator(participant);
            yield return new EntitySolidDamageIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4664 (thermal drivers TD-14) — a cell's warm vehicle stands, the moving node → every node (the image generator, our thermal sensor).
            yield return new EntityGroundHeatMarksEgressTranslator(participant);
            yield return new EntityGroundHeatMarksIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4657 (thermal drivers TD-3 / TD-6) — an entity's heat source (the moving node → every node) and its fire spots (the Health owner → every node)
            yield return new EntityLinkTraversalEgressTranslator(participant);   // ⭐ CE-3725 (LT-8)
            yield return new EntityLinkTraversalIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityAboardEgressTranslator(participant);   // ⭐ CE-3611 (C7) — who stands in which moving building
            yield return new EntityAboardIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityLiquidStreamEgressTranslator(participant);   // ⭐ CE-3909
            yield return new EntityLiquidStreamIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityHeatSourceEgressTranslator(participant);
            yield return new EntityHeatSourceIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityFireStateEgressTranslator(participant);
            yield return new EntityFireStateIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityVehicleOpeningsEgressTranslator(participant);   // ⭐ CE-4670 (VA-S2) — hatches / doors / ramps
            yield return new EntityVehicleOpeningsIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityVehicleLightsEgressTranslator(participant);   // ⭐ CE-4670 (VA-S3) — lights
            yield return new EntityVehicleLightsIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityBayRequestEgressTranslator(participant);   // ⭐ CE-13445 Q4 — the bay asked / granted (R-180)
            yield return new EntityBayRequestIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityBayGrantEgressTranslator(participant);
            yield return new EntityBayGrantIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new EntityTripLegEgressTranslator(participant);   // ⭐ CE-13445 Q1 — the switch asked
            yield return new EntityTripLegIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-3136 P-7a — a static obstacle's box, creator → every node (its ghost waits for it, [PerInstanceValue]).
            yield return new EntityObstacleShapeEgressTranslator(participant);
            yield return new EntityObstacleShapeIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-4153 — an entity's stable scenario key, creator → every node (no group; immutable, so published once and held until its entity is here).
            yield return new EntityStableGuidEgressTranslator(participant);
            yield return new EntityStableGuidIngressTranslator(participant, entityMap);
            // ⭐ macros S3a ③ — a macro instance, its expansion verdict and an expanded entity's origin, creator → every node (no group).
            yield return new EntityMacroInstanceEgressTranslator(participant);
            yield return new EntityMacroInstanceIngressTranslator(participant, entityMap);
            yield return new EntityMacroExpansionStatusEgressTranslator(participant);
            yield return new EntityMacroExpansionStatusIngressTranslator(participant, entityMap);
            yield return new EntityMacroOriginEgressTranslator(participant);
            yield return new EntityMacroOriginIngressTranslator(participant, entityMap);
            // ⭐ macros wire fix — an entity's authored name (RefKey, "@Key"), creator → every node (no group): a runtime-inserted entity's key must resolve on every node.
            yield return new EntityRefKeyEgressTranslator(participant);
            yield return new EntityRefKeyIngressTranslator(participant, entityMap);
            // ⭐ WL-1b (CE-1049) — a turret part's pose, the dtTurretPose owner (the Muscle) → every node. 📄 DESIGN_Weapon_Layers §5b.
            yield return new EntityTurretPoseEgressTranslator(participant);
            yield return new EntityTurretPoseIngressTranslator(participant, entityMap);
            // ⭐ WL-2b (CE-1049) — a turret's order (Brain → Muscle) and the muscle's report (Muscle → Brain). 📄 DESIGN_Weapon_Layers §5d.
            yield return new EntityWeaponTaskEgressTranslator(participant, entityMap);
            yield return new EntityWeaponTaskIngressTranslator(participant, entityMap);
            yield return new EntityWeaponTaskStatusEgressTranslator(participant);
            yield return new EntityWeaponTaskStatusIngressTranslator(participant, entityMap);
            // ⭐ WL-6 (W-13d, R-272) — the weapon brain's posture of a unit's weapon, the dtWeaponPosture owner (the Brain) → every node.
            yield return new EntityWeaponPostureEgressTranslator(participant, entityMap);
            yield return new EntityWeaponPostureIngressTranslator(participant, entityMap);
            // ⭐ CE-3172 / CE-3173 S4e (docs/DESIGN_Entity_Control.md §8c) — possession: the operator's axes (Brain → the Muscle) and
            //   who holds the unit (Brain → every node).
            yield return new EntityManualDriveEgressTranslator(participant);
            yield return new EntityManualDriveIngressTranslator(participant, entityMap);
            yield return new EntityPossessedByEgressTranslator(participant);
            yield return new EntityPossessedByIngressTranslator(participant, entityMap);
            // ⭐ CE-3174 (C-7) — the ammunition per mount (Brain → every node), for the FPS HUD on any station.
            yield return new EntityWeaponAmmoEgressTranslator(participant);
            yield return new EntityWeaponAmmoIngressTranslator(participant, entityMap);
            // ⭐ CE-1153 (§8h.6) — the brain's verdict on the operator's last use press (Brain → every node), for the HUD.
            yield return new EntityOperatorUseStatusEgressTranslator(participant);
            yield return new EntityOperatorUseStatusIngressTranslator(participant, entityMap);
            // ⭐ CE-3219 (civilians B-1) — a person's stored non-lethal effects, beside Health (Brain → every node).
            yield return new EntityEffectStateEgressTranslator(participant);
            yield return new EntityEffectStateIngressTranslator(participant, entityMap);
            // ⭐⭐ CE-1148 S2 (docs/DESIGN_Node_Roles_And_Policies.md §3.5, R-3015) — the world events on EVERY node: a shot, a burst, a
            //   round's mark. The egress sends only this node's local events (IsRemote false) stamped with SourceNodeId; the ingress drops
            //   this node's own samples, so no role needs an exclusion and a node with two shooters' worth of events gets each once.
            yield return new Hrot.Network.NED.SimHost.WeaponFireNotificationEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.Player.WeaponFireIngressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.MunitionDetonationEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.MunitionDetonationIngressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.RoundImpactEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.RoundImpactIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ CE-5001 (§7.16) — a vehicle's contact with a barrier: the deciding node → every node (the driver's cue, the dust, the crash on any station)
            yield return new Hrot.Network.NED.SimHost.ContactBreachEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.ContactBreachIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ CE-3224 (civilians B-6) — a person's gesture (Brain → every node).
            // ⭐ CE-4617 (B-1, RS-10) — a radar's emission (Brain → every node): the radar sensor, the warning receiver, the direction finding read it.
            yield return new EntityRadarEmissionEgressTranslator(participant);
            yield return new EntityRadarEmissionIngressTranslator(participant, entityMap);
            // ⭐ CE-8001 (CE-4616 ST-0 ③, RV-10) — a stochastic unit's state, slot table and holdings, the brain owner → every node
            yield return new EntityAggregateUnitEgressTranslator(participant);
            yield return new EntityAggregateUnitIngressTranslator(participant, entityMap);
            yield return new EntityUnitSlotTableEgressTranslator(participant);
            yield return new EntityUnitSlotTableIngressTranslator(participant, entityMap);
            yield return new EntityUnitHoldingsEgressTranslator(participant);
            yield return new EntityUnitHoldingsIngressTranslator(participant, entityMap);
            // ⭐ CE-10000 (air lane, AC-2 / AC-9a / AC-10) — a fighter's order (Brain → its motion node), its report (Muscle → every node), the arena.
            yield return new EntityAirCombatSteerEgressTranslator(participant);
            yield return new EntityAirCombatSteerIngressTranslator(participant, entityMap);
            yield return new EntityFighterPilotStateEgressTranslator(participant);
            yield return new EntityFighterPilotStateIngressTranslator(participant, entityMap);
            yield return new EntityAirArenaEgressTranslator(participant);
            yield return new EntityAirArenaIngressTranslator(participant, entityMap);
            // ⭐ CE-3256 (BR-4) — a man in custody (Brain → every node).
            yield return new Hrot.Map.Common.Replication.Egress.EntityCustodyEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityCustodyIngressTranslator(participant, entityMap);
            // ⭐ CE-3257 (BR-5) — a man leaning round a corner (Brain → every node).
            yield return new Hrot.Map.Common.Replication.Egress.EntityLeanEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityLeanIngressTranslator(participant, entityMap);
            // ⭐ CE-3259 (BR-6) — a soldier's combat proficiency (Brain → every node).
            yield return new Hrot.Map.Common.Replication.Egress.EntityCombatProficiencyEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityCombatProficiencyIngressTranslator(participant, entityMap);
            // ⭐ CE-3261 — a man's or a commander's sector (Brain → every node).
            yield return new Hrot.Map.Common.Replication.Egress.EntityEngagementAreaEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityEngagementAreaIngressTranslator(participant, entityMap);
            // ⭐ CE-3264..3266 (G1/G2/G3) — speech, mood (Brain → every node) and a blow struck (every node → every node).
            yield return new Hrot.Map.Common.Replication.Egress.EntityUtteranceEgressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityUtteranceIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityPartnerEgressTranslator(participant, entityMap);   // ⭐ CE-13405
            yield return new Hrot.Map.Common.Replication.Ingress.EntityPartnerIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDemeanourEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDemeanourIngressTranslator(participant, entityMap);
            // ⭐ CE-3271 (Q94 D) — a spawn's birth level: the creator's request out, the position owner's "resolved" back.
            yield return new Hrot.Map.Common.Replication.Egress.EntitySpawnLevelEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntitySpawnLevelIngressTranslator(participant, entityMap);
            // ⭐ CE-1223 (Entity Control §8k S-2) — when a man was last under fire: the Muscle's stamp out, every other node's hit model reads it.
            yield return new Hrot.Map.Common.Replication.Egress.EntityUnderFireEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityUnderFireIngressTranslator(participant, entityMap);
            // SD-S4b - a fire-control device's FireControl (its brain's state out, the muscle that flies the round in) and the flight of the round it launched, written on the WEAPON (the muscle out, the device's brain in).
            yield return new Hrot.Map.Common.Replication.Egress.EntityFireControlEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityFireControlIngressTranslator(participant, entityMap);
            // ⭐ CE-2502 (drone §13.5, DT-0b) - the drone <-> station state and a flyer's Airborne flag (256 … 259)
            yield return new Hrot.Map.Common.Replication.Egress.EntityRemoteControlEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityRemoteControlIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDroneLinkEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDroneLinkIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDroneBatteryEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDroneBatteryIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityRadioLinkEgressTranslator(participant);   // ⭐ CE-13077 — the motion node's radio model (272)
            yield return new Hrot.Map.Common.Replication.Ingress.EntityRadioLinkIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDroneHqLinkEgressTranslator(participant);   // ⭐ CE-13088 — which HQ a drone belongs to (273)
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDroneHqLinkIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDroneStockEgressTranslator(participant);    // ⭐ CE-13088 — a drone HQ's live stock (274)
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDroneStockIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityFlightStateEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityFlightStateIngressTranslator(participant, entityMap);
            // ⭐ CE-2505 (malfunctions §3c) - the malfunction registry (260), its brain -> every node
            yield return new Hrot.Map.Common.Replication.Egress.EntityMalfunctionsEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityMalfunctionsIngressTranslator(participant, entityMap);
            // ⭐ CE-2509 (drone §13.10) - an aircraft's physical condition (261), its brain -> the muscle
            yield return new Hrot.Map.Common.Replication.Egress.EntityAirframeConditionEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityAirframeConditionIngressTranslator(participant, entityMap);
            // ⭐ CE-2510 (drone §13.4) - the reactions to an entity's malfunctions (262), its brain -> every node
            yield return new Hrot.Map.Common.Replication.Egress.EntityMalfunctionReactionsEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityMalfunctionReactionsIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityGuidedFlightEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityGuidedFlightIngressTranslator(participant, entityMap);
            // ⭐ CE-3538 (devices §3.8 LS-14, R7-8) - a device's laser: where its brain points it and where it looks (264 / 265, Brain -> the muscle that traces it), and where it lands (266, the muscle -> its brain)
            yield return new Hrot.Map.Common.Replication.Egress.EntityLaserPointingEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityLaserPointingIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDevicePoseEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDevicePoseIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityLaserSpotEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityLaserSpotIngressTranslator(participant, entityMap);
            // ⭐ CE-4623 AB-3 — an animal's state and a flock's: its brain node out, every other node (the presentation's pose, gait, birds) in.
            yield return new Hrot.Map.Common.Replication.Egress.EntityAnimalStateEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityAnimalStateIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityFlockStateEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityFlockStateIngressTranslator(participant, entityMap);
            // ⭐ CE-9007 (DESIGN_Road_Convoy C-8) — a road column: the brain node's formation components out, every other node (the kinematic owner, the traffic node) in.
            yield return new Hrot.Map.Common.Replication.Egress.EntityFormationControllerEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityFormationControllerIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityFormationFollowerEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityFormationFollowerIngressTranslator(participant, entityMap);
            yield return new Hrot.Network.NED.SimHost.MeleeStrikeEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.MeleeStrikeIngressTranslator(participant, entityMap, localNodeId);
            // ⭐⭐ CE-3246 (BS-1 §6.4a, R-3015) — a hit reaches the victim's Health owner from ANY node: the egress sends only the hits this
            //   node does not apply (HealthOwnership.AppliesHere), the ingress drops its own sample; HealthApplicationSystem applies it once.
            yield return new Hrot.Network.NED.SimHost.DamageAssessedEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.EntityHitDamageIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ CE-3364 D5 — a man taken out of the fight (the Health owner's ManDownedEvent → every other node: kill feed, summary, debrief).
            yield return new Hrot.Network.NED.SimHost.ManDownedEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.NED.SimHost.ManDownedIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ CE-3252 (LD-1 / LD-2) — where a person looks (Muscle → every node: vision, the map's cone, HTTP).
            yield return new Hrot.Map.Common.Replication.Egress.EntityLookStateEgressTranslator(participant);
            yield return new Hrot.Map.Common.Replication.Ingress.EntityLookStateIngressTranslator(participant, entityMap);
            // ⭐ CE-3238 (civilians B-16) — a man's hostile act and its kind (Brain → every node).
            yield return new EntityHostileActEgressTranslator(participant);
            yield return new EntityHostileActIngressTranslator(participant, entityMap);
            // ⭐ CE-13010 (MF-1 B-3; R-4405) — a man in a fighting position (Muscle → every node: the brain's view of a hole).
            yield return new EntityFightingPositionEgressTranslator(participant);
            yield return new EntityFightingPositionIngressTranslator(participant, entityMap);
            // ⭐ CE-3219 part 3 (civilians B-1) — a gas / smoke cloud's description (creator → every node).
            yield return new EntityAreaEffectCloudEgressTranslator(participant);
            yield return new EntityAreaEffectCloudIngressTranslator(participant, entityMap);
            // ⭐ CE-11034 (R-11014) — an ambience layer (kind, intensity, radius, end time): its creator → every node; the gateway's DPS row reads it.
            yield return new EntityAmbienceEgressTranslator(participant);
            yield return new EntityAmbienceIngressTranslator(participant, entityMap);
            // ⭐ CE-3210 (hit location HL-6, HL-8) — the damage per body part (the Health owner → every node) and where rounds struck
            //   (the Muscle → every node).
            yield return new EntityPartDamageEgressTranslator(participant);
            yield return new EntityPartDamageIngressTranslator(participant, entityMap);
            yield return new EntityHitMarksEgressTranslator(participant);
            yield return new EntityHitMarksIngressTranslator(participant, entityMap);
            // ⭐ CE-11088 (marksmanship §25 BR-6) — a pop-up target's changing state (the Muscle → every node: the brain's evaluation and gateway read it).
            yield return new EntityTargetMechanismEgressTranslator(participant);
            yield return new EntityTargetMechanismIngressTranslator(participant, entityMap);
            yield return new EntityTargetScheduleEgressTranslator(participant);   // ⭐ CE-3525 — the authored schedule, brain → muscle, once
            yield return new EntityTargetScheduleIngressTranslator(participant, entityMap);
            // ⛔ CE-3533 (§26 D-5) — no course translators: the course runs on the brain (254 / 255 retired).
            // ⭐ CE-3519 (marksmanship §25 BR-1) — the CLOSED shot records and the engagement ROWS as keyed state (origin node + sequence): the Muscle → the brain's local copies.
            yield return new AimedShotRecordEgressTranslator(participant, localNodeId);
            yield return new AimedShotRecordIngressTranslator(participant, entityMap, localNodeId);
            yield return new EngagementFigureRowEgressTranslator(participant, localNodeId);
            yield return new EngagementFigureRowIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ CE-2515 (drone §9.6) — a drone's SEALED flight segments as keyed state, published once: its brain's node → every node.
            yield return new FlightSegmentEgressTranslator(participant, localNodeId);
            yield return new FlightSegmentIngressTranslator(participant, localNodeId);
            yield return new EntityDescentEgressTranslator(participant);                  // ⭐ airborne B-1 — a man coming down
            yield return new EntityDescentIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityCargoRigEgressTranslator(participant);   // ⭐ CE-13161 — a dropped vehicle's rig
            yield return new Hrot.Map.Common.Replication.Ingress.EntityCargoRigIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDisplaySmokeEgressTranslator(participant);   // ⭐ CE-19001 — coloured display smoke
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDisplaySmokeIngressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Egress.EntityDisplaySlotEgressTranslator(participant);   // ⭐ CE-19004 — a place in a display formation
            yield return new Hrot.Map.Common.Replication.Ingress.EntityDisplaySlotIngressTranslator(participant, entityMap);
            // ⭐ CE-3110 I-2b (R-224) — a vehicle's passenger list (its owner → every node; each derives the passenger's side).
            yield return new EntityPassengersEgressTranslator(participant);
            yield return new EntityPassengersIngressTranslator(participant, entityMap);
            // ⭐ Weapon systems WS-1 (W-C) — a weapon system's deploy state (its owner → every node).
            yield return new EntityWeaponSystemStateEgressTranslator(participant);
            yield return new EntityWeaponSystemStateIngressTranslator(participant, entityMap);
            // ⭐ CE-3216 S1-0 (R-3012) — the scenario clock on the World Environment, owner → every node.
            yield return new EntityScenarioClockEgressTranslator(participant);
            yield return new EntityTrafficDemandEgressTranslator(participant);                 // ⭐ AQ93 N4 — the traffic settings
            yield return new EntityTrafficDemandIngressTranslator(participant, entityMap);
            yield return new EntityScenarioClockIngressTranslator(participant, entityMap);
            // ⭐ rules S1-a (DESIGN_Scenario_Rules §00.8) — an objective's status and links, owner (its Brain) → every node.
            yield return new EntityObjectiveStatusEgressTranslator(participant);
            yield return new EntityObjectiveStatusIngressTranslator(participant, entityMap);
            // ⭐ rules S2-e — the exercise's phase and outcome per side (the World Environment's owner → every node; the ingress raises ExerciseEndedEvent once).
            yield return new EntityExerciseResultEgressTranslator(participant);
            yield return new EntityExerciseResultIngressTranslator(participant, entityMap);
            // ⭐ rules V-3 — a trigger's when-leaves with their live values (the owner → every node, only while ui.rules-live-values is on there).
            yield return new EntityRuleLeavesEgressTranslator(participant);
            yield return new EntityRuleLeavesIngressTranslator(participant, entityMap);
            // ⭐ CE-3216 S1 — authored weather (the global and every region), owner → every node; WeatherField derives the rest.
            yield return new EntityWeatherEgressTranslator(participant);
            yield return new EntityWeatherIngressTranslator(participant, entityMap);
            // ⭐ R-221 — every interaction kind (doors first) travels to the target's owner on ONE topic; the kind's handler applies it there.
            yield return new Hrot.Map.Common.Replication.Interactions.InteractionEgressTranslator(participant, entityMap);
            yield return new Hrot.Map.Common.Replication.Interactions.InteractionIngressTranslator(participant, entityMap);
            yield return new GeoSpatialEgressTranslator(participant, entityMap, localNodeId);
            yield return new GeoSpatialIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            yield return new OwnershipUpdateTranslator(participant, (int)localNodeId);
            yield return new MapVisualOverlayEgressTranslator(participant, entityMap, localNodeId);
            yield return new MapVisualOverlayIngressTranslator(participant, entityMap, ghostCreationSystem, localNodeId);
            // ⭐ CE-2171 (Air Ops E2) — a route's plan, its owner → every node. Moved here from KinematicTranslatorPack (egress) and
            //   added (ingress) beside the overlay pair, for the same reason: a SCENARIO route is created and owned by CGF (Brain), and
            //   the egress existed only on the Muscle ⇒ SimHost, where the route is followed, never had the plan. 📄 ROUTES1 §6.1/6.2.
            //   ⭐ CE-1148 S1 — every node, the IG included, polls this pack's ingress (no second IG list).
            yield return new MapRouteEgressTranslator(participant, entityMap);
            yield return new MapRouteIngressTranslator(participant, entityMap);
            yield return new UpdateEntityAttributeCommandEgressTranslator(participant);
            // ⭐ CE-2380 part 1 (R-2082) — the outcome of a remote edit, owner → every node (the editor reads its own world's EditOutcomeLog). 📄 DESIGN_Remote_Edit_Outcome.md.
            yield return new Hrot.Network.Translators.EditOutcomeEgressTranslator(participant);
            yield return new Hrot.Network.Translators.EditOutcomeIngressTranslator(participant);
            // ⭐ CE-2247 — a destroy on a node that does not own the entity's master goes to the owner (DeleteEntityRequest), whose
            //   teardown disposes it everywhere. Was the IG's alone (CreateIgEgressTranslators); a charge set off on SimHost stayed live
            //   on CGF and the IG. 📄 DESIGN_Entity_Creation_Unification.md §3.4c, DESIGN_Node_Roles_And_Policies.md §3.5 (R-3015).
            yield return new DestroyEntityCommandEgressTranslator(participant, eventBus, entityMap, localNodeId);
            // ⭐ CE-484 — every node may host an operator window: a behaviour fault raised on any node becomes a row of
            //   the Message Log's "Behaviour faults" tab here. 📄 DESIGN_Behaviour_Fault_And_Teardown.md §4c
            yield return new Hrot.Network.Translators.BehaviorFaultIngressTranslator(participant, localNodeId);
            // ⭐ CE-3250 (behaviors' BR-3, R-2031) — a report up the chain of command: raised on any node (a staff on a brain node, a
            //   synthetic one over HTTP), every other node takes it in. 📄 DESIGN_Building_Clearing.md §3, §5b.
            yield return new Hrot.Network.Translators.SquadReportEgressTranslator(participant, entityMap, localNodeId);
            yield return new Hrot.Network.Translators.SquadReportIngressTranslator(participant, entityMap, localNodeId);
            // ⭐ rules S2-f (SR-121) — a message to the players: published once by the raising node, raised as PlayerMessageEvent on every other (the SquadReport shape).
            yield return new Hrot.Network.Translators.PlayerMessageEgressTranslator(participant, localNodeId);
            yield return new Hrot.Network.Translators.PlayerMessageIngressTranslator(participant, localNodeId);
        }
    }
}

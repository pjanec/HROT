using System.Linq;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Abstractions;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Hrot.Network.Replication;
using Hrot.Network.Routing;
using Xunit;
using EDescriptorType = Hrot.NED.Descriptors.EDescriptorType;

namespace Hrot.Network.NED.Tests;

/// <summary>
/// ⭐⭐⭐ <b>S3 — the creator grants each applicable ROLE GROUP to a node of that role</b> (push-only, R-164).
/// 📄 <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §2 G-1/G-4/G-5/G-6, §5.2. The production table and the NED
/// descriptor binding are used as-is, so a change to either that alters who gets what reddens a row here.
/// </summary>
public sealed class RoleGroupOwnershipStrategyTests
{
    private const int SimHost = 1, Cgf = 400, Player = 300;

    private static long D(EDescriptorType d) => (long)d;
    private static readonly long[] Brain = { D(EDescriptorType.dtEntityDamage), D(EDescriptorType.dtEntityMission),
        D(EDescriptorType.dtNavigationIntent), D(EDescriptorType.dtSensorConfig), D(EDescriptorType.dtEqsSensorConfig),
        D(EDescriptorType.dtBrainIntent),     // ⭐ CE-3048 — the AI intent is granted with the Brain
        D(EDescriptorType.dtStanceIntent),    // ⭐ CE-2121 — the body-stance request
        D(EDescriptorType.dtWeaponTask),      // ⭐ CE-1049 WL-2 (R-261) — the weapon brain's standing order to a turret
        D(EDescriptorType.dtWeaponPosture),   // ⭐ WL-6 (W-13, R-272) — the weapon brain's posture (ui lane; pinned here at the backend merge)
        D(EDescriptorType.dtManualDrive),     // ⭐ CE-3173 S4e — an operator's motion axes
        D(EDescriptorType.dtPossessedBy),     // ⭐ CE-3172 S4e — who holds the unit
        D(EDescriptorType.dtWeaponAmmo),     // ⭐ CE-3174 — the ammunition per mount
        D(EDescriptorType.dtPassengerBuffer),   // ⭐ CE-3110 I-2b — a vehicle's passenger list (the brain arbitrates boarding, R-224)
        D(EDescriptorType.dtWeaponSystemState),   // ⭐ WS-1 (R-136) — a weapon system's deploy state (pinned at IF-1: WS-1 missed this rail)
        D(EDescriptorType.dtPartDamage),   // ⭐ CE-3210 (HL-6) — the damage per body part, beside Health
        D(EDescriptorType.dtScenarioClock),   // ⭐ CE-3216 S1-0 — the World Environment's clock (its creating Brain)
        D(EDescriptorType.dtWeather),         // ⭐ CE-3216 S1 — authored weather (global and regional)
        D(EDescriptorType.dtOperatorUseStatus),     // ⭐ CE-1153 — the brain's verdict on a use press
        D(EDescriptorType.dtEffectState),           // ⭐ CE-3219 — a person's non-lethal effects
        D(EDescriptorType.dtHostileAct),            // ⭐ CE-3238 — a man's hostile act
        D(EDescriptorType.dtCustody),               // ⭐ CE-3256 — a man in custody
        D(EDescriptorType.dtLean),                  // ⭐ CE-3257 — a man leaning
        D(EDescriptorType.dtCombatProficiency),     // ⭐ CE-3259 — what a soldier CAN do
        D(EDescriptorType.dtEngagementArea),        // ⭐ CE-3261 — a sector
        D(EDescriptorType.dtUtterance),             // ⭐ CE-3264 — speech
        D(EDescriptorType.dtDemeanour),             // ⭐ CE-3265 — mood
        D(EDescriptorType.dtObjectiveStatus),     // ⭐ rules S1-a — an objective's status (its own Brain)
        D(EDescriptorType.dtExerciseResult),      // ⭐ rules S2-e — the exercise's phase and outcome (the World Environment's Brain)
        D(EDescriptorType.dtRuleLeaves),        // ⭐ rules V-3 — a trigger's when-leaves with their live values (its owning Brain)
        D(EDescriptorType.dtBladeCut),          // ⭐ CE-4601 (B-4) — the dozer's blade-cut marker (pinned here at CE-4623: it was missing, the rail was red)
        D(EDescriptorType.dtRadarEmission),     // ⭐ CE-4617 (B-1, RS-10) — a radar's emission (pinned here at CE-4623: it was missing)
        D(EDescriptorType.dtAnimalState),       // ⭐ CE-4623 AB-3 — an animal's state (its brain)
        D(EDescriptorType.dtFlockState),       // ⭐ CE-4623 AB-3 — a bird flock's state (its brain)
        D(EDescriptorType.dtFormationController),   // ⭐ CE-9007 — a road column's lead (the convoy behaviour, its brain)
        D(EDescriptorType.dtFormationFollower),   // ⭐ CE-9007 — a road column's explicit-leader slot (its brain)
        D(EDescriptorType.dtRamOrder),          // ⭐ CE-4622 K-2 — a hull's ram order (its brain) — added by agg-backend at the R-4286 merge: bound, never listed
        D(EDescriptorType.dtDiveOrder),
        D(EDescriptorType.dtMineClearing),      // ⭐ CE-4624 MS-T4 — a clearer's tool marker (its brain) — the same
        D(EDescriptorType.dtAggregateUnit),     // ⭐ CE-8001 — a stochastic unit's state (its brain)
        D(EDescriptorType.dtUnitSlotTable),     // ⭐ CE-8001 — its slot table
        D(EDescriptorType.dtUnitHoldings),    // ⭐ CE-8001 — its holdings
        D(EDescriptorType.dtAirCombatSteer),    // ⭐ CE-10000 (AC-2) — a fighter's order (its brain)
        D(EDescriptorType.dtAirArena),
        // ⭐ pinned by behaviors at CE-2505 (cross-lane: this rail had gone stale — production grants these to the brain, measured 2026-12-04):
        D(EDescriptorType.dtFireState), D(EDescriptorType.dtVehicleOpenings), D(EDescriptorType.dtVehicleLights), D(EDescriptorType.dtBridgeCarried), D(EDescriptorType.dtFireControl),
        D(EDescriptorType.dtRemoteControl),     // ⭐ CE-2502 (256) — a ground station's command (its brain)
        D(EDescriptorType.dtDroneLink),         // ⭐ CE-2502 (257) — a drone's link + telemetry
        D(EDescriptorType.dtMalfunctions),      // ⭐ CE-2505 (260)
        D(EDescriptorType.dtAirframeCondition),
        D(EDescriptorType.dtMalfunctionReactions),   // ⭐ CE-2510 (262) — the reactions to its malfunctions
        D(EDescriptorType.dtLaserPointing), D(EDescriptorType.dtDevicePose), D(EDescriptorType.dtPlaceRequest), D(EDescriptorType.dtLethalitySettings), D(EDescriptorType.dtFibreOpticShare), D(EDescriptorType.dtGameplaySettings),
        D(EDescriptorType.dtDisplaySlot),   // ⭐ CE-19004 (281) — a place in a display formation
        D(EDescriptorType.dtDroneHqLink), D(EDescriptorType.dtDroneStock), D(EDescriptorType.dtAirWatch), D(EDescriptorType.dtStowedAboard) };   // ⭐ CE-13110 (278)   // ⭐ CE-13030 (276) — the sky-watcher's mark   // ⭐ CE-13088 (273 / 274) — which drone HQ a drone belongs to; a drone HQ's live stock (its brain)
          // ⭐ CE-6016 (268, devices §3.13h) — the scenario's lethality scales.    // ⭐ CE-6512 (267, training §48) — a brain's ask to put a body at a point. ⭐ CE-3538 (264 / 265) — a device's laser pointing and pose (its brain);   // ⭐ CE-2509 (261) — an aircraft's physical condition. CE-2505 (260) — an entity's malfunction registry        // ⭐ CE-10000 (AC-10) — the arena (its creator's brain)
    private static readonly long[] Muscle     = { D(EDescriptorType.dtWorldPos), D(EDescriptorType.dtNavigationStatus),
        D(EDescriptorType.dtStanceStatus),    // ⭐ CE-2121 — the body's stance report
        D(EDescriptorType.dtTurretPose),      // ⭐ CE-1049 WL-1b — the turret pose, Muscle-owned
        D(EDescriptorType.dtWeaponTaskStatus),   // ⭐ CE-1049 WL-2 — the weapon muscle's report
        D(EDescriptorType.dtHitMarks),   // ⭐ CE-3210 (HL-8) — where the rounds struck, written by the muscle
        D(EDescriptorType.dtDescent),   // ⭐ airborne insertion B-1 (D-1) — a body coming down, moved with its position
        D(EDescriptorType.dtCargoRig),   // ⭐ CE-13161 (279) — a vehicle rigged for an airdrop, with its position
        D(EDescriptorType.dtStationPad),   // ⭐ CE-3922 (286) — the roof under a station's pad, resolved where the terrain is
        D(EDescriptorType.dtDisplaySmoke),   // ⭐ CE-19001 (280) — coloured display smoke, with its position
        D(EDescriptorType.dtLookState),
        D(EDescriptorType.dtSpawnLevel),   // ⭐ CE-3271 (Q94 D) — the birth level travels with the position
        D(EDescriptorType.dtUnderFire),    // ⭐ CE-1223 — when a man was last under fire, stamped on the Muscle
        D(EDescriptorType.dtFighterPilotState),
        D(EDescriptorType.dtHullState),         // ⭐ CE-19010 — a hull's water and depth (the mover)
        // ⭐ pinned by behaviors at CE-2505 (cross-lane, the rail was stale — production grants these to the muscle, measured 2026-12-04):
        D(EDescriptorType.dtHeatSource), D(EDescriptorType.dtGuidedFlight), D(EDescriptorType.dtTargetMechanism),
        D(EDescriptorType.dtDroneBattery),      // ⭐ CE-13077 (258, R-4) — the battery is the muscle's now
        D(EDescriptorType.dtFlightState), D(EDescriptorType.dtLaserSpot),
        D(EDescriptorType.dtFightingPosition), D(EDescriptorType.dtLinkTraversal),
        D(EDescriptorType.dtRadioLink), D(EDescriptorType.dtAboard), D(EDescriptorType.dtLiquidStream) };   // ⭐ CE-3909 — a unit's flame / water stream (the muscle derives it)   // ⭐ CE-3611 (275, C7) — a body in a moving building (the muscle)   // ⭐ CE-13077 (272) — a drone's radio (the muscle)   // ⭐ CE-3725 (271, LT-8) — a body's crossing (the muscle)  // ⭐ CE-13010 (270, MF-1 B-3) — a man in a hole (the muscle)   // ⭐ CE-3538 (266) — where a device's laser lands (the muscle). ⭐ CE-2502 (259) — a flyer's Airborne flag (the muscle)   // ⭐ CE-10000 (AC-2) — a fighter's report, from its motion node
    private static readonly long[] Perception = { D(EDescriptorType.dtEqsResult) };

    private static RoleGroupOwnershipStrategy Strategy(bool withBrain = true, bool withMuscle = true)
    {
        var cache = new SimpleClusterStateCache();
        if (withMuscle)
            cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(SimHost), Role = NodeRole.MuscleGround | NodeRole.Perception | NodeRole.NavigationSolver });
        if (withBrain)
            cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(Cgf), Role = NodeRole.Brain });
        cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(Player), Role = NodeRole.Map2D });
        return new RoleGroupOwnershipStrategy(cache, HrotOwnershipGroups.Table, NedOwnershipGroupBinding.GroupDescriptors);
    }

    private static TkbTemplate Tank()
    {
        var t = new TkbTemplate("tank", 3);
        t.AddDescriptor(new BehaviorProfileDto { BrainTier = 1 });
        t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = 1000f });
        t.AddDescriptor(new VehicleParametersDto());
        return t;
    }

    private static long[] To(System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.NetworkSpawning.Events.DescriptorGrant> g, int node)
        => g.Where(x => x.NodeId == node).Select(x => x.DescriptorTypeId).OrderBy(x => x).ToArray();

    /// <summary>⭐ CE-500: SimHost creates a tank ⇒ the brain group goes to CGF; SimHost keeps what it serves.</summary>
    [Fact]
    public void SimHostCreatesATank_TheBrainGroupGoesToTheBrainNode()
    {
        var grants = Strategy().GetInitialGrants(new GrantRequest(default, Tank(), SimHost));

        Assert.Equal(Brain.OrderBy(x => x), To(grants, Cgf));
        Assert.Empty(To(grants, SimHost));   // G-5: Muscle and Perception are served by the creator itself
        Assert.Equal(Brain.Length, grants.Count);
    }

    [Fact]
    public void PlayerCreatesATank_EachGroupGoesToItsRole()
    {
        var grants = Strategy().GetInitialGrants(new GrantRequest(default, Tank(), Player));

        Assert.Equal(Brain.OrderBy(x => x), To(grants, Cgf));
        Assert.Equal(Muscle.Concat(Perception).OrderBy(x => x), To(grants, SimHost));
    }

    [Fact]
    public void CgfCreatesATank_KeepsTheBrain_GrantsKinematicsAndPerception()
    {
        var grants = Strategy().GetInitialGrants(new GrantRequest(default, Tank(), Cgf));

        Assert.Empty(To(grants, Cgf));
        Assert.Equal(Muscle.Concat(Perception).OrderBy(x => x), To(grants, SimHost));
    }

    /// <summary>⭐ R-175: no kinematics, no brain ⇒ no group applies; the creator owns it, position included.</summary>
    [Fact]
    public void ATacticalSymbol_GrantsNothing()
        => Assert.Empty(Strategy().GetInitialGrants(new GrantRequest(default, new TkbTemplate("area", 9), Cgf)));

    /// <summary>⭐ R-175: a composite unit has a brain but no kinematics ⇒ only the brain moves; the position stays.</summary>
    [Fact]
    public void ACompositeUnit_GrantsTheBrainOnly()
    {
        var platoon = new TkbTemplate("platoon", 10);
        platoon.AddDescriptor(new BehaviorProfileDto { BrainTier = 1 });

        var grants = Strategy().GetInitialGrants(new GrantRequest(default, platoon, Player));

        Assert.Equal(Brain.OrderBy(x => x), To(grants, Cgf));
        Assert.DoesNotContain(grants, g => g.DescriptorTypeId == D(EDescriptorType.dtWorldPos));
    }

    [Fact]
    public void ABrainlessVehicle_GrantsNoBrainGroup()
    {
        var truck = new TkbTemplate("truck", 11);
        truck.AddDescriptor(new BehaviorProfileDto { BrainTier = 0 });
        truck.AddDescriptor(new VehicleParametersDto());

        var grants = Strategy().GetInitialGrants(new GrantRequest(default, truck, Player));

        Assert.Empty(To(grants, Cgf));
        Assert.Equal(Muscle.OrderBy(x => x), To(grants, SimHost));
    }

    /// <summary>G-5: with no node serving a role, the creator keeps that group.</summary>
    [Fact]
    public void NoNodeServesTheRole_TheCreatorKeepsTheGroup()
    {
        var grants = Strategy(withBrain: false).GetInitialGrants(new GrantRequest(default, Tank(), SimHost));
        Assert.Empty(grants);
    }

    [Fact]
    public void NoTemplate_GrantsNothing()
        => Assert.Empty(Strategy().GetInitialGrants(new GrantRequest(default, null, Player)));

    /// <summary>
    /// ⭐ training stations §22.5 <b>M-5</b> (the replica weapon, RW-4 / §22.6 R-6) — the weapon the deploy server makes in a man's batch is owned,
    /// group by group, by the SAME nodes as the man: <c>DeployProcessorSystem</c>'s spawner publishes every item of the batch with the server's own node
    /// as owner (<c>GameplayServerPack.SpawnerOf</c>), each entity is then granted by THIS strategy from ITS template, and the pick of a role's node is
    /// the lowest node id carrying it (CE-4075) — a function of the cluster alone. So the man's brain (his weapon channel, his
    /// <c>WeaponDispatcherSystem</c> job, which claims the weapons he controls) runs on the node that owns his weapon's <c>WeaponState</c> (a Brain-group
    /// linked component), and the muscle that aims the weapon is the man's muscle. Two Brain nodes are present so the creator can be a Brain that is
    /// NOT the pick. Real catalogue templates stand in for the trainee body and the M4A1 (the infantry soldier 2002 and the pick-up rifle 616): the
    /// groups apply by DESCRIPTOR (a brain tier, kinematics, a combat platform), which the new types keep.
    /// </summary>
    [Fact]
    public void AManAndTheWeaponMadeInHisBatch_ShareTheirBrainNodeAndTheirMuscleNode_WhicheverNodeCreatesThem_M5()
    {
        const int Cgf2 = 410;   // a second Brain node whose id is not the lowest
        var cache = new SimpleClusterStateCache();
        cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(SimHost), Role = NodeRole.MuscleGround | NodeRole.Perception | NodeRole.NavigationSolver });
        cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(Cgf), Role = NodeRole.Brain });
        cache.UpdateNode(new NodeCapability { NodeId = (Fdp.Core.NodeId)(Cgf2), Role = NodeRole.Brain });
        var strategy = new RoleGroupOwnershipStrategy(cache, HrotOwnershipGroups.Table, NedOwnershipGroupBinding.GroupDescriptors);

        var tkb = HrotEnvironment.CreateTkb();
        var man = tkb.GetByType(2002)!;     // the infantry soldier
        var weapon = tkb.GetByType(616)!;   // the pick-up rifle (a weapon-system type carried in the HANDS station)
        long brainDescriptor = NedOwnershipGroupBinding.GroupDescriptors[NodeRole.Brain][0];
        long worldPos = D(EDescriptorType.dtWorldPos);

        static int NodeOf(System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.NetworkSpawning.Events.DescriptorGrant> grants, long descriptor, int creator)
        {
            foreach (var g in grants) if (g.DescriptorTypeId == descriptor) return (int)g.NodeId;
            return creator;   // G-5: not granted ⇒ the creator keeps it
        }

        foreach (int creator in new[] { Cgf, Cgf2, SimHost })
        {
            var manGrants = strategy.GetInitialGrants(new GrantRequest(default, man, creator));
            var weaponGrants = strategy.GetInitialGrants(new GrantRequest(default, weapon, creator));
            // the whole Brain group, descriptor by descriptor: one node, and the same one for the man and his weapon
            foreach (long d in NedOwnershipGroupBinding.GroupDescriptors[NodeRole.Brain])
                Assert.Equal(NodeOf(manGrants, d, creator), NodeOf(weaponGrants, d, creator));
            Assert.Equal(Cgf, NodeOf(weaponGrants, brainDescriptor, creator));   // not vacuous: the weapon IS in the group, on the lowest Brain id
            Assert.Equal(SimHost, NodeOf(weaponGrants, worldPos, creator));      // and its Muscle group (kinematics: WeaponSystemDto, WS-4) is the man's
            Assert.Equal(SimHost, NodeOf(manGrants, worldPos, creator));
        }
    }

    /// <summary>
    /// ⭐ CE-3538 (devices §3.8 LS-14, R7-8: "LaserSpot a muscle-owned group by a device descriptor") — a DEVICE (here the laser rangefinder) gets the Muscle group:
    /// its <c>dtLaserSpot</c> goes to the muscle node, which traces the beam (LaserSpotSystem) and writes the spot ON the device. ⛔ Before, a device carried no grant at all
    /// (measured on the split: no ownership map on the device), so its creator — the brain — owned the spot the muscle wrote, and the spot never left the muscle.
    /// Its pointing and pose (the Brain group) stay where the device's logic runs: the creator (no brain template ⇒ G-5, not granted).
    /// </summary>
    [Fact]
    public void CE3538_ADevice_GetsTheMuscleGroup_ItsLaserSpotGoesToTheMuscle_ItsPointingStaysWithTheBrain()
    {
        var strategy = Strategy();
        var device = HrotEnvironment.CreateTkb().GetByType(TkbEntityTypes.Device_LaserRangefinder)!;
        Assert.NotNull(device.GetDescriptor<DeviceDefDto>());
        var grants = strategy.GetInitialGrants(new GrantRequest(default, device, Cgf));
        static int NodeOf(System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.NetworkSpawning.Events.DescriptorGrant> g, long d, int creator)
        {
            foreach (var x in g) if (x.DescriptorTypeId == d) return (int)x.NodeId;
            return creator;
        }
        Assert.Equal(SimHost, NodeOf(grants, D(EDescriptorType.dtLaserSpot), Cgf));
        Assert.Equal(Cgf, NodeOf(grants, D(EDescriptorType.dtLaserPointing), Cgf));
        Assert.Equal(Cgf, NodeOf(grants, D(EDescriptorType.dtDevicePose), Cgf));
    }
}

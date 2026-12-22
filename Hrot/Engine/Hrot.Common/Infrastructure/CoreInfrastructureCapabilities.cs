#nullable enable
using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Hrot.Common.Systems;

namespace Hrot.Common.Infrastructure;

/// <summary>
/// Node infrastructure that answers to no role — <c>CE-221</c>.
/// </summary>
/// <remarks>
/// <para><b>Why this type exists.</b> A handful of systems are needed by a node because it is a NODE,
/// not because it plays a particular role. They were carried by the role packs instead, so every
/// composition root that fused a Brain with a Muscle registered each of them twice. Three roots
/// hand-rolled a de-duplication, a fourth forgot, <c>CE-165</c> added a shared helper and a
/// <c>[SingleInstance]</c> guard — and the guard then turned the remaining case into a hard boot
/// failure on the one host nobody could run (<c>CE-221</c>: the Stride editor died in
/// <c>BeginRun()</c>).</para>
///
/// <para>⭐⭐ <b>The fix is to stop duplicating, not to de-duplicate better.</b> A capability is declared
/// once per plan, and <see cref="NodeCompositionPlan.Resolve"/> already de-duplicates by
/// <see cref="INodeCapability.Key"/> in declaration order — the property
/// <c>NodeCompositionPlanRails</c> pins. So a host that declares this capability, and a muscle tier
/// injected from another host that also declares it, resolve to ONE instance, with the earlier
/// declaration winning. That is the same first-wins rule <c>DistinctByType(cgf…, muscle…)</c> already
/// encoded, expressed once instead of at every fusing root.</para>
///
/// <para>⛔ <b>Do not put a role-specific system in here.</b> The test is the one in the
/// <c>CE-221</c> analysis: every carrier appended these at the TAIL of the Simulation phase, never
/// positioned relative to its own systems. A system whose position depends on its pack belongs to
/// that pack.</para>
///
/// <para>⚠ <b>Execution-order note, and it is a deliberate behaviour change.</b> Declaring these last
/// puts them at the end of the Simulation phase, which is where every carrier already had them —
/// except the editor. There, <c>DistinctByType(cgfLogicPack…, muscle…)</c> kept CGF's copy, which sat
/// at the tail of CGF's list and therefore ahead of the whole muscle tier, so
/// <c>UnitHierarchySystem</c> consumed <c>CmdAssignSubordinate</c> (published by
/// <c>VehicleCommandSystem</c> in <c>GroundKinematicsModule</c>) one frame late. SimHost has always
/// consumed it the same frame. This change makes the editor agree with every other host; it is a
/// correction, not a preference, and it is argued in the batch report rather than taken silently.</para>
/// </remarks>
public static class CoreInfrastructureCapabilities
{
    /// <summary>
    /// ⭐⭐ <c>CE-2144</c> (R-2008) — THE way a host starts its plan: a new plan whose first declaration is <see cref="HealthApplication"/>,
    /// so damage is applied at the HEAD of Simulation on every live-simulation node (before the cognitive runtime and the dispatchers
    /// read the capabilities it strips). 📄 docs/DESIGN_Orders_Params_Entity_Classes.md §11.2.
    /// </summary>
    /// <remarks>⛔ A host never writes <c>new NodeCompositionPlan()</c> — a source rail pins that every production plan comes from here.
    /// 🔒 User, <c>2026-10-13</c>: "provided it runs unified on any ECS enabled node running live simulation - shared code, shared
    /// bootstrap".</remarks>
    public static NodeCompositionPlan LiveSimulationPlan(NodeRole role)
        => new NodeCompositionPlan().Capability(role, new HealthApplication());

    /// <summary>
    /// ⭐ <c>CE-2144</c> (R-2008) — <c>HealthApplicationSystem</c>, the owner side of damage: applies a <c>DamageAssessedEvent</c> where
    /// this node holds the entity's Health claim and strips <c>CanMove</c>/<c>CanShoot</c> at 0 HP. Cross-role because a passenger, a
    /// door or a soldier may be owned by a node of any role; inert where nothing publishes damage (an unregistered event reads empty).
    /// </summary>
    /// <remarks>⛔ Declared ONLY by <see cref="LiveSimulationPlan"/> — its position is load-bearing (§11.1): at the head it strips the
    /// capabilities before the cognitive runtime and the dispatchers of the same frame read them, as it did inside <c>CgfLogicPack</c>.</remarks>
    public sealed class HealthApplication : INodeCapability
    {
        private readonly Fdp.Toolkit.Combat.Systems.HealthApplicationSystem _system = new();
        // ⭐ CE-2155 (R-2011 I3) — an incapacitated person bleeds out where his Health is owned: the other Health writer, beside damage.
        private readonly Fdp.Toolkit.Combat.Systems.BleedOutSystem _bleedOut = new();
        // ⭐ CE-6003 (city battle O-1) — a destructible obstacle at 0 HP is removed by its Health owner, right after the damage that emptied it.
        private readonly Fdp.Toolkit.Combat.Systems.ObstacleRemovalSystem _obstacles = new();
        // ⭐ CE-4692 BL-9 — whoever stood on a laid bridge's span as it fell goes into the river (its Health owner, the frame its Health reaches 0, before the removal).
        private readonly Fdp.Toolkit.Combat.Systems.WaterFallSystem _waterFall = new();
        // ⭐ CE-6005 (city battle O-2) — a heavy vehicle's death leaves ONE wreck obstacle on the hulk, asked by its Health owner.
        private readonly Fdp.Toolkit.Combat.Systems.WreckObstacleSystem _wrecks = new();
        // ⭐ CE-4660 (thermal drivers TD-16) — a destroyed fuelled hull catches fire, and a fire burns the bodies in it, on the Health owner.
        // ⭐ CE-4635 FL-1 (flame weapons F-1, F-12) — a lit flame jet sets men and soft vehicles alight, on their Health owner — just before the burn.
        private readonly Fdp.Toolkit.Combat.Systems.FlameSystem _flame = new();
        private readonly Fdp.Toolkit.Combat.Systems.BurnSystem _burn = new();
        // ⭐ CE-4661 (thermal drivers TD-7) — LAST: the time the derived injury state changed (a body's time of death), stamped by the Health owner.
        private readonly Fdp.Toolkit.Combat.Systems.HealthStateSinceSystem _stateSince = new();

        public string Key => CapabilityKeys.HealthApplication;

        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

        /// <summary>The systems, for a hand-wired harness that must match production (CE-493); run them FIRST in its sim list.</summary>
        public IReadOnlyList<IEcsModuleSystem> Systems => new IEcsModuleSystem[] { _system, _bleedOut, _waterFall, _obstacles, _wrecks, _flame, _burn, _stateSince };

        public void PopulateSystems(
            HrotNodeContext context,
            List<IEcsModuleSystem> input,
            List<IEcsModuleSystem> simulation,
            List<IEcsModuleSystem> postSimulation)
        {
            if (simulation is null) throw new ArgumentNullException(nameof(simulation));
            simulation.Add(_system);
            simulation.Add(_bleedOut);
            simulation.Add(_waterFall);
            simulation.Add(_obstacles);
            simulation.Add(_wrecks);
            simulation.Add(_flame);
            simulation.Add(_burn);
            simulation.Add(_stateSince);
        }
    }

    /// <summary>
    /// Maintains the ECS commander/subordinate hierarchy (<c>CS016</c>).
    /// </summary>
    /// <remarks>
    /// <c>PopulateSystems</c> rather than <c>ProvideModules</c>, deliberately: contributing through the
    /// phase lists is what lets a host's ordering stay visible in one place. It was contribution
    /// through the <i>module</i> path — invisible to the host's de-duplication — that produced
    /// <c>CE-221</c>.
    /// </remarks>
    public sealed class UnitHierarchy : INodeCapability
    {
        private readonly UnitHierarchySystem _system = new();

        public string Key => CapabilityKeys.UnitHierarchy;

        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

        public void PopulateSystems(
            HrotNodeContext context,
            List<IEcsModuleSystem> input,
            List<IEcsModuleSystem> simulation,
            List<IEcsModuleSystem> postSimulation)
        {
            if (simulation is null) throw new ArgumentNullException(nameof(simulation));
            simulation.Add(_system);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3110</c> (R-221 / R-224) — entity interactions, the OWNER side, on EVERY node that can own a live entity:
    /// <c>DoorCommandSystem</c> (a door command applied where the door's <c>dtDoorState</c> is owned — 📄 DESIGN_Building_Interiors.md
    /// §3j 5d), <c>EmbarkationSystem</c> (a boarding applied where the vehicle's <c>dtPassengerBuffer</c> is owned) and
    /// <c>EmbarkedStateSystem</c> (the passenger side derived from the list each node holds). 📄 docs/DESIGN_Entity_Interactions.md §7.1d.
    /// </summary>
    /// <remarks>
    /// <para>⛔ <b>Why not in a role pack.</b> Ownership is per descriptor and push-only (the creator claims everything), so a door, a
    /// vehicle or a passenger can be owned by a node of any role — a role pack leaves every other host unable to apply the command it
    /// receives. Every system here gates itself on what this node owns or holds, so running everywhere costs nothing where there is
    /// nothing to do. ⭐ A new interaction kind adds its owner-side system HERE, never in a host or a pack.</para>
    /// <para>⭐ <b>Order inside its phase is free.</b> The appliers read commands published the frame before; <c>Embarkation.Board</c>
    /// writes the passenger's tag and strips its capabilities in one call, so <c>CognitiveInterruptSystem</c> sees the tag in whichever
    /// frame it notices the lost <c>CanMove</c>. ⇒ declared at the tail like <see cref="UnitHierarchy"/>.</para>
    /// </remarks>
    public sealed class Interactions : INodeCapability
    {
        private readonly Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem _passengerSide = new();
        private readonly Fdp.Toolkit.Terrain.DoorCommandSystem            _doors         = new();
        private readonly Fdp.Toolkit.Terrain.FrameDoorSpawnSystem         _frameDoors    = new();   // ⭐ CE-3609 (C5) — a moving building's doors are ordinary door entities
        private readonly Fdp.Toolkit.Behavior.Systems.EmbarkationSystem   _embarkation   = new();
        private readonly Fdp.Toolkit.Combat.WeaponDeploySystem            _deploy        = new();   // ⭐ Weapon systems WS-1 (W-C)
        private readonly Hrot.Common.EntityCreation.EjectionSystem        _ejection      = new();   // ⭐ Airborne insertion B-8 (§7d D-14)
        private readonly Fdp.Toolkit.Combat.Systems.AreaEffectCloudSystem _clouds    = new();   // ⭐ CE-3219 part 3 — the owner drifts, irritates, ends it
        private readonly Fdp.Toolkit.Ambient.AmbienceExpirySystem         _ambience  = new();   // ⭐ CE-11034 (R-11014) — the layer's owner ends it at its sim time
        private readonly Fdp.Toolkit.Combat.Systems.RoundPickUpSystem     _pickUp    = new();   // ⭐ CE-3235 — the round's flier grants, the brain owner receives
        private readonly Fdp.Toolkit.Combat.Systems.HandsFuzeSystem       _handsFuze = new();   // ⭐ CE-3235 — a live round burns in the hand
        private readonly Fdp.Toolkit.Behavior.CarryStationSystem          _stations  = new();   // ⭐ CE-3233 — draw / stow / conceal on the list owner
        private readonly Fdp.Toolkit.Combat.ChargeSystem                  _charges   = new();   // ⭐ CE-3233 (B-11b) — a charge set off on its position owner
        private readonly Fdp.Toolkit.Civilians.CustodySystem              _custody   = new();   // ⭐ CE-3256 (BR-4) — search / detain / restrain on the man's owner
        private readonly Fdp.Toolkit.Perception.Systems.SeedTargetSystem  _seed      = new();   // ⭐ B-5 S3 (R-4137) — a seeded target lands on the node that owns the perceiver's TargetMemory
        private readonly Fdp.Toolkit.Behavior.Systems.VehicleOpeningsSystem _openings = new();
        private readonly Fdp.Toolkit.Terrain.CarrySystem                  _carry     = new();   // ⭐ CE-3608 / CE-3719 — the ONE carry (seats, team carries, bodies in moving buildings), PostSimulation after every mover
        private readonly Fdp.Toolkit.Behavior.Systems.LightRuleSystem _lights = new();   // ⭐ CE-4670 (VA-S3) — the light rule, on the lights' owner (the Brain group)  // ⭐ CE-4670 (VA-S2) — hatches / doors / ramps follow the passenger list, on its owner (LAST: sees every boarding of the frame)

        public string Key => CapabilityKeys.Interactions;

        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

        /// <summary>The systems, for a hand-wired harness that must match production (CE-493).</summary>
        public IReadOnlyList<IEcsModuleSystem> Systems => new IEcsModuleSystem[] { _passengerSide, _frameDoors, _doors, _embarkation, _deploy, _ejection, _clouds, _ambience, _pickUp, _handsFuze, _stations, _charges, _custody, _seed, _openings, _lights, _carry };

        public void PopulateSystems(
            HrotNodeContext context,
            List<IEcsModuleSystem> input,
            List<IEcsModuleSystem> simulation,
            List<IEcsModuleSystem> postSimulation)
        {
            if (input is null) throw new ArgumentNullException(nameof(input));
            if (simulation is null) throw new ArgumentNullException(nameof(simulation));
            input.Add(_passengerSide);
            simulation.Add(_frameDoors);
            simulation.Add(_doors);
            simulation.Add(_embarkation);
            simulation.Add(_deploy);
            simulation.Add(_ejection);
            simulation.Add(_clouds);
            simulation.Add(_ambience);
            simulation.Add(_pickUp);
            simulation.Add(_handsFuze);
            simulation.Add(_stations);
            simulation.Add(_charges);
            simulation.Add(_custody);
            simulation.Add(_seed);
            simulation.Add(_openings);
            simulation.Add(_lights);
            // ⭐⭐ CE-3719 — the ONE carry, at the post-simulation TAIL (after every mover, [UpdateAfter] on each), on EVERY host as EmbarkedStateSystem is —
            //   the seat carry's own coverage; it places only what this node owns (in a cluster: the Muscle — bodies, weapons, charges, devices), a no-op elsewhere.
            postSimulation?.Add(_carry);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2301</c> ① (R-2058; 🔒 user, 2026-10-19: <i>"Have the report inbox fill the log on every node."</i>) — the squad report
    /// inbox for the plans with NO brain (SimHost, IG): it logs every <c>SquadReportNotification</c> this node sees (the ingress is in
    /// the shared translator pack, so every node sees them) and never folds a picture here — a commander's picture is folded only where
    /// his brain is owned. 📄 DESIGN_Command_Chain_Example.md §8b.
    /// </summary>
    /// <remarks>⛔ <b>Not the <c>CE-221</c> move.</b> A brain plan keeps <c>CgfLogicPack</c>'s own inbox, placed BEFORE the brain tick on
    /// purpose (<i>"this frame's guards see it"</i>) — at the tail the brain would read every report a frame late. ⇒ declare this ONLY in
    /// a plan without a brain: one inbox per node, never two. Order inside the phase is free (it only logs).</remarks>
    public sealed class ReportInbox : INodeCapability
    {
        private readonly Fdp.Toolkit.Squad.Command.StaffInboxSystem _inbox = Fdp.Toolkit.Squad.Command.StaffInboxSystem.ForNodeWithoutBrain();

        public string Key => CapabilityKeys.ReportInbox;

        public IReadOnlyList<string> Needs { get; } = Array.Empty<string>();

        /// <summary>The systems, for a hand-wired harness that must match production (CE-493).</summary>
        public IReadOnlyList<IEcsModuleSystem> Systems => new IEcsModuleSystem[] { _inbox };

        public void PopulateSystems(
            HrotNodeContext context,
            List<IEcsModuleSystem> input,
            List<IEcsModuleSystem> simulation,
            List<IEcsModuleSystem> postSimulation)
        {
            if (simulation is null) throw new ArgumentNullException(nameof(simulation));
            simulation.Add(_inbox);
        }
    }
}

using System;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

// ⭐ AQ85 (R-216) — the stance components live in the toolkit, beside StanceId, so the toolkit's hit model, its AI estimate and
//   perception can read the LOGICAL stance (the brain's StanceIntent.TargetStance, applied the tick it is ordered — DESIGN_Building_
//   Interiors.md §3f). ⚠ The namespace stays Hrot.MuscleCharacter.Animation.Components on purpose: every existing reference compiles
//   unchanged and the wire/replication contract (ComponentIds 222/223, sequential layout) is untouched. Moved from
//   Hrot.MuscleCharacter.Animation/Components/ReplicatedComponents.cs, as StanceId was (CE-145).
namespace Hrot.MuscleCharacter.Animation.Components
{
    /// <summary>
    /// Stance transition phase tracking for multi-frame blend sequences.
    /// Synchronizes between Brain intent and Muscle execution.
    /// </summary>
    [Serializable]
    public enum StanceTransitionPhase : byte
    {
        /// <summary>No active transition; current stance is stable.</summary>
        Idle = 0,

        /// <summary>Transition blend in progress.</summary>
        Transitioning = 1,

        /// <summary>Transition complete and locked (final state written).</summary>
        Locked = 2,
    }

    /// <summary>
    /// Brain-authored stance intention descriptor.
    /// Brain writes the target stance; Muscle initiates transition blend.
    /// Replicates from Brain → Muscle; Muscle writes back StanceStatus.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.StanceIntent)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ B-4 (Details forms D2, Q7): SAVED — a unit may start crouched / prone; at load the body is seeded IN it (StanceStatus is derived, NoScenario)
    public struct StanceIntent
    {
        /// <summary>Target stance (Standing, Crouched, Prone).</summary>
        public StanceId TargetStance;

        /// <summary>Blend duration in seconds for smooth transition (0 = immediate).</summary>
        public SimDuration BlendTime;

        /// <summary>Version counter; bumped each time intent changes (triggers Muscle transition).</summary>
        public uint Version;
    }

    /// <summary>
    /// Muscle-authored stance status descriptor.
    /// Tracks current stance and transition progress; replicates from Muscle → Brain.
    /// Brain observes this via ValueChanged to know when transitions are complete.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.StanceStatus)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct StanceStatus
    {
        /// <summary>Current stable stance (Standing, Crouched, Prone).</summary>
        public StanceId CurrentStance;

        /// <summary>Transition phase: Idle, Transitioning, Locked.</summary>
        public StanceTransitionPhase Phase;

        /// <summary>⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-8) — 1 when the muscle did NOT (or no longer does) perform the prone the brain
        /// asked for because the lying body would not fit where he stands (<c>ProneClearance</c> found no push back / turn): he stays crouched, and every reader of the
        /// LOGICAL stance (<see cref="LogicalStance"/>) sees him crouched. 0 otherwise. Sits in the padding after <see cref="Phase"/> (the struct stays 32 B); rides the wire in a byte of <c>DdsStanceStatus.Pad1</c>.</summary>
        public byte ProneBlocked;

        /// <summary>⭐ <c>CE-13095</c> (Water_And_Boats §5, NV-1) — 1 while he SWIMS (out of his depth: <c>Swim.Deep</c>), written by the muscle's walker step; he moves at
        /// swim speed on the water's surface and has no weapon. Sits in the last padding byte before <see cref="TransitionProgress"/> (the struct keeps its size);
        /// rides the wire in <c>DdsStanceStatus.Swimming</c> (the former <c>Pad1</c>).</summary>
        public byte Swimming;

        /// <summary>Progress of active transition blend (0.0 = start, 1.0 = complete).</summary>
        public float TransitionProgress;

        /// <summary>Version observed by Muscle (ack counter to Brain's StanceIntent.Version).</summary>
        public uint AckVersion;

        /// <summary>⭐ CE-11014 — the synced sim time the CURRENT (or last) body transition began, written by the muscle when it starts one and kept until the
        /// next. With <see cref="FromStance"/> and <see cref="TransitionSeconds"/> any reader, on any node or in a replay, computes the blend's progress at any
        /// instant (<see cref="StanceTiming.ProgressAt"/>) with no per-frame replication. ⚠ <see cref="TransitionProgress"/> is never advanced after its 0
        /// (the backend keeps its progress privately) — superseded by these.</summary>
        public SimInstant TransitionStartedAt;

        /// <summary>⭐ CE-11014 — the stance the transition leaves (the last FINISHED stance; a change mid-blend restarts from it, as the backends do).</summary>
        public StanceId FromStance;

        /// <summary>⭐ CE-11014 — the blend's duration as the muscle APPLIES it: <see cref="StanceTiming.Effective"/> of the intent's BlendTime (an unset
        /// BlendTime takes the per-pair default). 0 = no transition has run.</summary>
        public SimDuration TransitionSeconds;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-6, PC-7, PC-10) — how a man LIES where the terrain would not let his lying body lie
    /// where he stood: the muscle's <c>StanceTransitionSystem</c> writes it when a prone request needs a push back or a turn; <c>ProneClearanceSystem</c> slides
    /// the position from <see cref="From"/> to <see cref="To"/> over the transition; the two pose writers (<c>CarKinematicsSystem</c>, <c>BulletCharacterMotor</c>)
    /// face <see cref="Yaw"/> while <see cref="Active"/> (below the aim, above the look). UNMANAGED and RECORDED (replay plays the recorded lie); muscle-owned and
    /// never sent (the brain does not need it — measured: nothing off the muscle's node reads it; the position / yaw it produces travel in SimTransform).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ProneLie)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ProneLie
    {
        /// <summary>The yaw he lies along (radians about +Z, counter-clockwise from +X).</summary>
        public Angle Yaw;

        /// <summary>Where he was when the prone began, and where the lying body fits (the slide's ends).</summary>
        public System.Numerics.Vector3 From, To;

        /// <summary>The synced sim time the slide began.</summary>
        public SimInstant StartedAt;

        /// <summary>The slide's length (s); 0 once it has finished (the final position written).</summary>
        public SimDuration Seconds;

        /// <summary>1 while he lies by this record (the facing rung applies); 0 = none (rises, or no clearance was needed).</summary>
        public byte Active;

        /// <summary>The yaw (radians) the lying body was last checked CLEAR for — a prone man whose aim turns more than <c>ReAimDegrees</c> off it re-resolves (PC-9).
        /// Written on every prone request the muscle resolves (a Fits too, with <see cref="Active"/> 0).</summary>
        public Angle ClearedYaw;

        /// <summary>Where a prone request was BLOCKED (PC-8): the request is re-tried once he has moved more than <c>MoveRetryMetres</c> from here. Meaningful while <c>StanceStatus.ProneBlocked</c> is 1.</summary>
        public System.Numerics.Vector3 BlockedAt;
    }

    /// <summary>
    /// ⭐⭐ CE-11014 — THE body's stance-transition timing, ONE rule for the muscle (the duration it hands its backend and records), the map (its drawn
    /// blend) and any reader: an explicit <see cref="StanceIntent.BlendTime"/> wins; unset (≤ 0) ⇒ the per-pair default (crouch ↔ stand
    /// <see cref="CrouchSeconds"/>, into or out of prone <see cref="ProneSeconds"/> — the map's measured feel, R-11006). Pure.
    /// </summary>
    public static class StanceTiming
    {
        /// <summary>Standing ↔ crouched, and into or out of prone (s, sim time).</summary>
        public const float CrouchSeconds = 0.35f, ProneSeconds = 0.8f;

        /// <summary>The default duration between two stances (0 for the same one).</summary>
        public static float SecondsBetween(StanceId from, StanceId to)
            => from == to ? 0f : from == StanceId.Prone || to == StanceId.Prone ? ProneSeconds : CrouchSeconds;

        /// <summary>The duration the muscle applies: <paramref name="blendTime"/> when set, else <see cref="SecondsBetween"/>.</summary>
        public static float Effective(StanceId from, StanceId to, float blendTime) => blendTime > 0f ? blendTime : SecondsBetween(from, to);

        /// <summary>The transition's progress at sim time <paramref name="now"/>: clamp((now − started) / seconds, 0, 1); 1 when none has run.</summary>
        public static float ProgressAt(in StanceStatus s, double now)
        {
            float seconds = s.TransitionSeconds.Seconds;
            if (seconds <= 0f) return 1f;
            return (float)Math.Clamp((now - s.TransitionStartedAt.Seconds) / seconds, 0.0, 1.0);
        }
    }

    /// <summary>
    /// ⭐⭐ Buildings §3f / Stage 4 — THE stance rule every reader shares: a unit's LOGICAL stance is what its brain ordered
    /// (<see cref="StanceIntent.TargetStance"/>), in the tick it is ordered — an animation, where one runs, only shows it and never
    /// gates it (🔒 approved, §3f). No intent ⇒ Standing. Read by the hit model (σ), the fire chain (shot heights) and perception
    /// (eye heights, the target's body points), so the three cannot disagree.
    /// ⭐ <c>CE-2318</c> — a man DOWN (incapacitated or dead, <see cref="Fdp.Toolkit.Combat.Injury"/>) lies: Prone, whatever his brain
    /// last ordered, so aim, sight and the round's body band follow the lying body his hit boxes already take (<c>PersonBody.PoseOf</c>).
    /// </summary>
    public static class LogicalStance
    {
        /// <summary>The logical stance of <paramref name="e"/>; Prone when he is down; Standing when the type is not registered in that
        /// world or the unit has none.</summary>
        public static Fdp.Toolkit.Tkb.Domain.StanceId Of(Fdp.ModuleHost.Abstractions.ISimulationView view, Entity e)
        {
            if (IsDown(view, e)) return Fdp.Toolkit.Tkb.Domain.StanceId.Prone;
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<StanceIntent>()) return Fdp.Toolkit.Tkb.Domain.StanceId.Standing;
            if (!view.HasComponent<StanceIntent>(e)) return Fdp.Toolkit.Tkb.Domain.StanceId.Standing;
            var target = view.GetComponentRO<StanceIntent>(e).TargetStance;
            // ⭐ CE-3568 (PC-8) — a prone the muscle REFUSED (the lying body would not fit) is a man still crouched: the hit boxes, the eye and the fire chain read the truth
            if (target == Fdp.Toolkit.Tkb.Domain.StanceId.Prone && view is EntityRepository r && r.IsComponentTypeRegistered<StanceStatus>()
                && view.HasComponent<StanceStatus>(e) && view.GetComponentRO<StanceStatus>(e).ProneBlocked != 0)
                return Fdp.Toolkit.Tkb.Domain.StanceId.Crouched;
            return target;
        }

        /// <summary>
        /// ⭐ <c>CE-1297</c> — true when <paramref name="e"/> will IGNORE a stance order: it carries a <see cref="StanceIntent"/> and its
        /// capabilities say it cannot change stance (the Muscle's <c>StanceTransitionSystem</c> acknowledges such an order silently — one
        /// declared stance, or the capability lost). ⚠ False when the capabilities are not on this node (they are sim-side): a HUD then
        /// says nothing rather than a wrong thing.
        /// </summary>
        public static bool Refuses(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<StanceIntent>() && world.HasComponent<StanceIntent>(e)
               && world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>()
               && world.HasComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(e)
               && !world.GetComponentRO<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(e).Capabilities
                    .HasFlag(Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanChangeStance);

        private static bool IsDown(Fdp.ModuleHost.Abstractions.ISimulationView view, Entity e)
        {
            if (view is EntityRepository repo && !repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) return false;
            if (Fdp.Toolkit.Combat.Injury.StateOf(view, e) is Fdp.Toolkit.Combat.InjuryState.Incapacitated or Fdp.Toolkit.Combat.InjuryState.Dead) return true;
            // ⭐ CE-2571 (HS-5) — KNOCKED DOWN (a round's hit shock, a baton, a vehicle) he lies too, as the figure already draws him (Carriage)
            return view is EntityRepository r2 && r2.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EffectState>() && Fdp.Toolkit.Combat.Effects.IsKnockedDown(r2, e);
        }
    }

    /// <summary>
    /// ⭐ <c>AQ88</c> B (R-265) — how fast a person may move in a stance, as a fraction of the type's top speed: Standing 1.0 ·
    /// Crouched 0.5 · Prone 0.2 (📄 docs/designs/navig-2/Navigation_Design_v2_0.md §11 "default ratios"). Applied by the
    /// pedestrian mover to the LOGICAL stance (<see cref="LogicalStance"/>), so the mover joins the hit model, the fire chain and
    /// perception as a reader of the one stance rule.
    /// </summary>
    public static class StanceSpeed
    {
        /// <summary>The top-speed fraction for <paramref name="stance"/>; 1 for any stance not listed.</summary>
        public static float Factor(Fdp.Toolkit.Tkb.Domain.StanceId stance) => stance switch
        {
            Fdp.Toolkit.Tkb.Domain.StanceId.Crouched => 0.5f,
            Fdp.Toolkit.Tkb.Domain.StanceId.Prone    => 0.2f,
            _                                        => 1f,
        };
    }
}

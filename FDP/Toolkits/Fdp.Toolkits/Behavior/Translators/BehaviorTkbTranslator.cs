using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Blueprints.Partitioning;

namespace Fdp.Toolkit.Behavior.Translators
{
    /// <summary>
    /// Translates <see cref="BehaviorProfileDto"/> into AI / behavior ECS components.
    ///
    /// <para>⛔ <b><c>O7c</c>-④d (2026-09-23): there are no brain MEMORY COMPONENTS to select any
    /// more.</b> <c>BrainTier</c> still branches here, but only the BTree arm provisions anything —
    /// a root occurrence slot via <see cref="RootStateAccess.EnsureRootState"/>. 📄 §31.19.</para>
    /// </summary>
    public sealed class BehaviorTkbTranslator : ITkbEntityTranslator
    {
        /// <summary>⭐⭐ <c>CE-2596</c> (user 2026-12-21, point 1: "the body capabilities always come from the type") — what the BODY of
        /// <paramref name="template"/> can do, the ONE rule: ⭐ CE-2121 — more than one stance in its animation definition ⇒ it can change stance
        /// (without the flag StanceTransitionSystem acks every request and ignores it, 📄 DESIGN_Decision_Layer §3.3g); ⭐ CE-3252 (LD-F, G3) — an
        /// animation definition ⇒ it can be told where to look. These are never authored: a scenario's saved capability list gets them OR'd in
        /// at creation (CreateEntityRequestSystem), so a list saved before the type gained a body cannot freeze its men upright.</summary>
        public static ActorCapabilities BodyCapabilities(TkbTemplate template)
        {
            var anim = template.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CharacterAnimationDefDto>();
            if (anim == null) return ActorCapabilities.None;
            var caps = ActorCapabilities.CanAim;
            if (anim.SupportedStances.Count > 1) caps |= ActorCapabilities.CanChangeStance;
            return caps;
        }

        public IEnumerable<Type> GetConsumedDescriptors()
        {
            yield return typeof(BehaviorProfileDto);
            yield return typeof(TemperamentDto);   // ⭐ CE-2269 TS-3
        }

        /// <summary>
        /// ⚠ The branch-selected brain pair is no longer here at all — both roots are occurrence
        /// slots (<c>O7c</c>). ⭐ <see cref="EntityInfo"/> is the one entry carrying
        /// <c>[PerInstanceValue]</c>: its <c>ForceId</c> is a TEMPLATE default that a per-spawn faction
        /// must beat, which is exactly what the promotion gate protects.
        /// </summary>
        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(SimTier);
            yield return typeof(EntityInfo);
            yield return typeof(ActorCapabilityState);
            yield return typeof(PreviousCapabilities);
            yield return typeof(BehaviorState);
            yield return typeof(Roe);   // CE-2074
            yield return typeof(LocomotionChannel);
            yield return typeof(WeaponChannel);
            yield return typeof(InteractionChannel);
            yield return typeof(MissionPlanQueue);
            // ⛔ O7c-④d: BrainHsm128 is gone. There is no brain COMPONENT left to declare — both
            //   roots are occurrence slots, and the store's tier component is declared by the
            //   blueprint side, not here.
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            // ── Temperament (CE-2269 TS-3): the type's, with each man's own spread, in its OWN fields under an authored value ──
            if (template.GetDescriptor<TemperamentDto>() is { } temper) TemperamentOf.StampType(repo, entity, temper);

            var dto = template.GetDescriptor<BehaviorProfileDto>();
            if (dto == null) return;

            // ⭐⭐ Simulated devices S1e-1 (DESIGN_Simulated_Devices §3.1 R7-4) — a DEVICE type is not a unit: it gets its BRAIN only (BehaviorState with
            //   the type's tier — the device tick runs its logic on it, R5-8), ⛔ none of the tactical block (EntityInfo, capabilities, ROE, channels,
            //   mission queue, SOP, the journal) and ⛔ no default behaviour — the device tick starts DeviceInfo.Behavior (a default would be a second start).
            if (Fdp.Toolkit.Behavior.Devices.DeviceTkbTranslator.IsDeviceType(template))
            {
                if (repo.IsComponentTypeRegistered<BehaviorState>() && !repo.HasComponent<BehaviorState>(entity))
                    repo.AddComponent(entity, new BehaviorState { BrainTier = dto.BrainTier, InstanceId = 1 });
                return;
            }

            // ── Sim tier ──────────────────────────────────────────────────────────
            if (repo.IsComponentTypeRegistered<SimTier>() && !repo.HasComponent<SimTier>(entity))
                repo.AddComponent(entity, new SimTier { Value = dto.SimTier });

            // ── Force affiliation ─────────────────────────────────────────────────
            if (repo.IsComponentTypeRegistered<EntityInfo>() && !repo.HasComponent<EntityInfo>(entity))
                repo.AddComponent(entity, new EntityInfo { ForceId = dto.Faction });

            // ── Actor capabilities ────────────────────────────────────────────────
            var caps = ActorCapabilities.None;
            if (dto.CanMove)     caps |= ActorCapabilities.CanMove;
            if (dto.CanShoot)    caps |= ActorCapabilities.CanShoot;
            if (dto.CanInteract) caps |= ActorCapabilities.CanInteract;
            caps |= BodyCapabilities(template);   // ⭐ CE-2121 / CE-3252 — what the BODY can do (CE-2596: the ONE rule)

            if (repo.IsComponentTypeRegistered<ActorCapabilityState>() && !repo.HasComponent<ActorCapabilityState>(entity))
                repo.AddComponent(entity, new ActorCapabilityState { Capabilities = caps });

            if (repo.IsComponentTypeRegistered<PreviousCapabilities>() && !repo.HasComponent<PreviousCapabilities>(entity))
                repo.AddComponent(entity, new PreviousCapabilities { Capabilities = caps });
            // ⭐ CE-3559 — a civilian-class man is born with his Demeanour (the part of his mind other units read in the brain phase)
            if (Fdp.Toolkit.Combat.Armament.IsCivilianClass(template.DisType)) Fdp.Toolkit.Civilians.CivilianMind.Born(repo, entity);

            // ── Behavior state ────────────────────────────────────────────────────
            // Always stamped when a BehaviorProfileDto is present so that SpawnEntity
            // can unconditionally read/write BehaviorState regardless of brain tier.
            if (repo.IsComponentTypeRegistered<BehaviorState>() && !repo.HasComponent<BehaviorState>(entity))
            {
                // ⭐⭐ CE-3047 — the default behaviour STARTS THROUGH THE INGRESS, never stamped. 🔴 It used to write
                //   ActiveBehaviorHash here directly: a BTree default with params threw on its first tick (no root params
                //   slot), an HSM default never ran (no instance), and nothing recorded what it was started with. ⇒ the
                //   slot starts EMPTY and the ingress starts the default next frame like any other assignment — params
                //   parsed, HSM initialised, start record written — at origin Sop, the lowest rank (CE-3034), so a mission
                //   or an order published in the same frame wins. 📄 docs/DESIGN_Sensors_And_Doctrine.md §9 V5.
                //   ⚠ Only where the start event is registered (the hosts that run the ingress); elsewhere the unit has no
                //   running behaviour — nothing ticks it there anyway (BrainTickSystem skips a hash it cannot run).
                repo.AddComponent(entity, new BehaviorState
                {
                    BrainTier  = dto.BrainTier,
                    InstanceId = 1
                });
                //   ⭐ CE-4151 — a default TASK may carry its params like the SOP: by NAME + JSON through AssignBehaviorEvent (the event the
                //   scenario load uses); else the bare hash. ONE place decides.
                if (!string.IsNullOrEmpty(dto.DefaultBehavior) && repo.Bus.IsRegisteredManaged<AssignBehaviorEvent>())
                    repo.Bus.PublishManaged(new AssignBehaviorEvent
                    {
                        Entity       = entity,
                        BehaviorName = dto.DefaultBehavior!,
                        JsonParams   = dto.DefaultBehaviorParamsJson ?? "{}",
                        Origin       = BehaviorOrigin.Sop,
                    });
                else if (dto.DefaultBehaviorHash != BehaviorIds.None && repo.Bus.IsRegistered<AssignBehaviorHashEvent>())
                    repo.Bus.Publish(new AssignBehaviorHashEvent
                    {
                        Entity       = entity,
                        BehaviorHash = dto.DefaultBehaviorHash,
                        Origin       = BehaviorOrigin.Sop,
                    });
            }

            // ── SOP (CE-2077, R-198): the unit type's own logic, started through the ingress like the default behaviour ──
            if (!string.IsNullOrEmpty(dto.DefaultSop) && repo.IsComponentTypeRegistered<SopState>()
                && repo.Bus.IsRegisteredManaged<AssignSopEvent>())
            {
                if (!repo.HasComponent<SopState>(entity)) repo.AddComponent(entity, new SopState());
                repo.Bus.PublishManaged(new AssignSopEvent
                {
                    Entity       = entity,
                    BehaviorName = dto.DefaultSop!,
                    JsonParams   = dto.DefaultSopParamsJson ?? "{}",
                    Origin       = BehaviorOrigin.Sop,   // the template's default: any order may replace it
                });
            }

            // ── ROE (CE-2074, R-200): the unit type's default, set by nobody (Unmarked) so any order may change it ──
            if (repo.IsComponentTypeRegistered<Roe>() && !repo.HasComponent<Roe>(entity))
                repo.AddComponent(entity, new Roe { Fire = dto.DefaultRoeFire, Reactions = dto.DefaultRoeReactions,
                                                ReturnFireWindowSeconds = dto.DefaultRoeReturnFireWindowSeconds,
                                                ForceLevel = dto.DefaultRoeForceLevel,     // CE-2239 part 1
                                                Incendiary = dto.DefaultRoeIncendiary });  // CE-3486 (F-9)

            // ── Proficiency (CE-2273 DA-A): the type's default in its OWN field, so an authored or a unit value set before or after wins ──
            if (dto.DefaultProficiency > 0f && repo.IsComponentTypeRegistered<CombatProficiency>())
            {
                var p = repo.HasComponent<CombatProficiency>(entity) ? repo.GetComponentRO<CombatProficiency>(entity) : new CombatProficiency();
                p.TypeDefault = dto.DefaultProficiency;
                p.Set |= CombatProficiency.TypeDefaultSet;
                if (repo.HasComponent<CombatProficiency>(entity)) repo.SetComponent(entity, p);
                else repo.AddComponent(entity, p);
            }

            // ── LocomotionChannel: all moveable entities (including tier-0 civilians
            //    driven by TrafficBrainSystem) need a locomotion channel so the system
            //    can write ActiveAction = Flee / MoveTo each frame.
            if (dto.CanMove && repo.IsComponentTypeRegistered<LocomotionChannel>() && !repo.HasComponent<LocomotionChannel>(entity))
                repo.AddComponent(entity, new LocomotionChannel());

            // Only stamp high-fidelity tactical components when a brain tier is set.
            if (dto.BrainTier == 0) return;

            // ── Action channels (tactical only) ───────────────────────────────────
            // LocomotionChannel already added above for any CanMove entity;
            // add it again only when it was skipped (CanMove == false but BrainTier != 0).
            if (!dto.CanMove && repo.IsComponentTypeRegistered<LocomotionChannel>() && !repo.HasComponent<LocomotionChannel>(entity))
                repo.AddComponent(entity, new LocomotionChannel());

            if (repo.IsComponentTypeRegistered<WeaponChannel>() && !repo.HasComponent<WeaponChannel>(entity))
                repo.AddComponent(entity, new WeaponChannel());

            // ⭐ WL-6 (DESIGN_Weapon_Layers W-13c) — the weapon posture beside the weapon channel, at ease until the weapon brain says
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()
                && !repo.HasComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>(entity))
                repo.AddComponent(entity, new Fdp.Toolkit.Combat.Components.WeaponPosture());

            if (repo.IsComponentTypeRegistered<InteractionChannel>() && !repo.HasComponent<InteractionChannel>(entity))
                repo.AddComponent(entity, new InteractionChannel());

            // ⭐ CE-3136 (T2) — the channels' status, always present beside them: the executors write it, the map draws it
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>()
                && !repo.HasComponent<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(entity))
                repo.AddComponent(entity, new Fdp.Toolkit.Behavior.Diagnostics.ActionStatus());
            // ⭐ CE-1249 (BV-9, BV-16) — and the brain journal beside it: always on unless switched off at start
            Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Attach(repo, entity);

            // ── Mission and passenger buffers ─────────────────────────────────────
            if (repo.IsComponentTypeRegistered<MissionPlanQueue>() && !repo.HasComponent<MissionPlanQueue>(entity))
                repo.AddComponent(entity, new MissionPlanQueue());

            // ⛔ CE-2151 (R-2009 B3) — no PassengerBuffer here any more: only a type declaring Gen.Carrier carries (CarrierTkbTranslator).
            //   Before, every brained entity — soldiers too — got an empty 8-place buffer, so a soldier was a valid "vehicle".

            // ── Brain memory ──────────────────────────────────────────────────────
            if (dto.BrainTier == BehaviorConstants.BrainTierBTree)
            {
                // ⭐⭐⭐ O7c-② / CE-319 — PROVISION THE ROOT STATE SLOT AT SPAWN.
                //   🔴🔴 THIS IS THE LOAD-BEARING HALF OF THE MOVE, and it is NOT where the design put it.
                //   📐 Measured: this translator stamps BehaviorState.ActiveBehaviorHash from the
                //   template's DEFAULT behaviour and NO AssignBehaviorEvent is published at spawn — the
                //   assign path runs only from mission/intent (MissionDirectorSystem,
                //   TacticalIntentResolutionSystem, the maneuver mappers). ⇒ an entity that spawns with
                //   a default behaviour would reach the tick with NO root state slot, and
                //   RootStateAccess.RequireStateRef would throw where the component silently ticked
                //   from the root.
                //
                //   ⚠ THE ASYMMETRY WITH ROOT PARAMS IS WHY THIS BITES HERE AND NOT THERE: the params
                //   path is entered only when RootParamsBytes(def) > 0, so a params-less behaviour never
                //   touches it. EVERY BTree behaviour has a cursor. ⇒ the state slot must exist for a
                //   strictly larger set of entities than the params slot does.
                //
                //   🔒 "Before moving ANY state into an occurrence slot, name what will PROVISION the
                //   slot and what will WRITE its contents." The writer is BTreeTickSystem; the
                //   provisioner is THIS site at spawn and BehaviorIngressSystem on every assign after.
                // ⛔ CE-3047: no longer provisioned here — the default behaviour now starts through the ingress, whose start
                //   pipeline attaches the root state (and params, and HSM instance) like every other start.
            }
            // ⛔⛔ O7c-④d (2026-09-23) — THE HSM ARM IS GONE, AND IT HAS NO SLOT-BASED REPLACEMENT.
            //   📄 §31.15.1 measured why, and the answer is that the arm PROVISIONED NOTHING USABLE:
            //   it attached a ZEROED BrainHsm128, whose Header.MachineId is 0, and
            //   HsmKernelCore.ValidateInstance rejects exactly that by `continue`. ⇒ an entity that
            //   spawned with a default HSM behaviour and never received an assign carried a component
            //   the kernel refused to step — the attach bought reachability, not a running machine.
            //   ⛔ It cannot be ported: sizing the slot needs SelectTier(blob), the blob comes from
            //   the BehaviorRegistry, and TkbTranslatorSet.Base() holds no registry. ⭐ Provisioning
            //   an HSM instance is therefore BehaviorIngressSystem's alone — a faithful port of what
            //   this site actually achieved, not a narrowing.
            //   ⚠ The BTree arm above is NOT symmetric with this and must stay: every BTree behaviour
            //   has a cursor, and sizeof(BehaviorTreeState) is a compile-time constant.

            // ⛔⛔ P4 §2 ② (2026-09-22) — THE BrainBlackboard ATTACH IS GONE WITH THE COMPONENT.
            //   🔴 This was the ONLY site that attached it, and it attached an EMPTY one: nothing had
            //   filled BehaviorParameters since P3-C moved params to the root occurrence slot, so four
            //   debug surfaces rendered a permanently-zero region and StructEdit bound editable fields
            //   to it (CE-312). ⚠ Its absence is also what un-gates BTreeTickSystem's query (CE-315).

            // ⭐⭐ O2 (2026-09-20) — the entity-fact tail rides the fact that USED to carry the
            //   blackboard: "this template has a brain". ⛔ Hooked here rather than at a consumer —
            //   B1 learned that hooking a path instead of the fact leaves the component missing
            //   wherever a second path exists. This is the one production site that gives an entity a
            //   brain. ⚠ It now stands alone; the line it used to mirror is deleted above.
            if (repo.IsComponentTypeRegistered<BrainInterrupts>() && !repo.HasComponent<BrainInterrupts>(entity))
                repo.AddComponent(entity, new BrainInterrupts());
        }

    }
}

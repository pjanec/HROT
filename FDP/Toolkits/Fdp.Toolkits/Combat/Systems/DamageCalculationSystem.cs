using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// Consumes <see cref="DetonationNotification"/> events, computes the HP loss through <see cref="ArmorModel"/> (⭐ <c>CE-3071</c>; was flat)
    /// value and publishes a <see cref="DamageAssessedEvent"/> for the authoritative
    /// node to apply to the entity's <c>Health</c> component.
    ///
    /// <para>
    /// <b>No entity-ownership gate:</b> This system runs exclusively on the Muscle node.
    /// Because the Muscle is the designated damage-calculation authority for all detonations
    /// it observes (via <c>HitResolutionSystem</c> or <c>MunitionDetonationIngressTranslator</c>),
    /// the existence of a live target entity is sufficient to publish the verdict.
    /// Entity CQRS ownership (Brain vs. Muscle) is not checked here.
    /// </para>
    ///
    /// <para>
    /// <b>Execution phase:</b> <see cref="SimulationSystemGroup"/> — runs after ingress
    /// translators so that <see cref="DetonationNotification"/> events published by
    /// <c>MunitionDetonationIngressTranslator</c> in the same tick are available.
    /// </para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class DamageCalculationSystem : IEcsModuleSystem
    {
        public DamageCalculationSystem()
        {
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(DamageCalculationSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            var events = repo.ReadEvents<DetonationNotification>();
            if (events.Length == 0) return;

            for (int i = 0; i < events.Length; i++)
            {
                ref readonly var evt = ref events[i];
                if (evt.IsRemote) continue;

                // PACK-P003: evt.Target is already a local ECS Entity handle.
                // Skip if the entity is not alive on this node.
                var targetEntity = evt.Target;
                if (!repo.IsAlive(targetEntity)) continue;

                // No entity-ownership gate here: DamageCalculationSystem runs exclusively
                // on the Muscle node. The fact that a DetonationNotification was emitted
                // (by HitResolutionSystem or MunitionDetonationIngressTranslator) is
                // sufficient -- the Muscle is the designated damage-calculation authority for
                // all detonations it observes, regardless of which node owns the entity in
                // the CQRS ownership map.

                // ⭐⭐ CE-3071 (R-212) — ammunition vs armour, through the ONE model the AI also uses (ArmorModel): the
                //   face the shot came from (the shooter, or the hit point when the shooter is gone), that face's armour
                //   from the target's TKB type, and the round's penetration and damage the bullet carried. An unknown
                //   munition (an external detonation: penetration 0) keeps the flat default. Was: a flat 25 for every hit.
                //   ⭐ M1/M2 (DESIGN_Armour_Hit_Model §3) — the face from the way the ROUND was travelling (Top when it descends
                //   ≥ 45°), and the armour column its penetrator reads (a shaped charge: the …Ce column). A detonation with no
                //   travel (published by hand, ingress) keeps the legacy rule: the face from the shooter (or the hit point),
                //   horizontal, as before M1.
                float armour = 0f;
                if (evt.Penetration > 0f && repo.HasComponent<SimTransform>(targetEntity))
                {
                    var targetTf = repo.GetComponent<SimTransform>(targetEntity);
                    var travel = new Vector3(evt.TravelX, evt.TravelY, evt.TravelZ);
                    Facing facing;
                    // ⭐ CE-3209 (HL-5) — a round that met a body PART: the face it ENTERED (the part's side, in the body's frame)
                    if (evt.HasBodyPart != 0)
                        facing = (Facing)evt.Face;
                    else if (travel.LengthSquared() > 1e-8f)
                        facing = ArmorModel.FacingOfArrival(targetTf, travel);
                    else
                    {
                        var from = repo.IsAlive(evt.Shooter) && repo.HasComponent<SimTransform>(evt.Shooter)
                            ? repo.GetComponent<SimTransform>(evt.Shooter).Position
                            : new WorldPoint(evt.HitX, evt.HitY, evt.HitZ);
                        from.Z = targetTf.Position.Z;   // the legacy rule is horizontal
                        facing = ArmorModel.FacingOf(targetTf, from);
                    }
                    armour = ArmorModel.ArmourFor(CombatTkb.PlatformOf(repo, targetEntity), facing, CombatTkb.PenetratorOf(repo, evt.Ammo));
                }
                // ⭐⭐ CE-3210 (hit location HL-4, HL-12) — a round on a body PART: that zone's armour on the face entered (a helmet, a
                //   vest), its damage multiplier (the head ×4, a limb below 1). The type's zones resolve through its override, its own
                //   armour (the torso's), its DIS-class profile, the engine — BodyZones. ⛔ No part ⇒ the whole body, as before.
                float multiplier = 1f;
                Fdp.Toolkit.Physics.BodyParts.ResolvedZone? hitZone = null;   // ⭐ CE-2571 — the zone a PERSON's hit shock reads
                var body = evt.HasBodyPart != 0 ? Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(repo, targetEntity) : null;
                if (body?.ZoneOf(evt.BodyPart) is { } zone)
                {
                    if (body.Plan == Fdp.Toolkit.Physics.BodyParts.BodyPlan.Person) hitZone = zone;
                    // ⭐ CE-3211 (S2-7) — a vehicle zone with no number of its own (NaN) keeps the platform's armour on the face entered
                    if (evt.Penetration > 0f && !float.IsNaN(zone.ArmourOn((Facing)evt.Face))) armour = zone.ArmourOn((Facing)evt.Face);
                    multiplier = zone.Multiplier;
                }
                if (evt.Penetration > 0f) armour *= LethalityScales.Armour(repo);   // ⭐ CE-6016 (devices §3.13h LS-4) — the scenario's armour scale, after the zone override (a vest scales too)
                float damage = ArmorModel.HitDamage(evt.Penetration, evt.Damage, armour) * multiplier;
                // ⭐⭐ CE-3790 — a boat founders by flooding: a hull hole above its waterline costs it only a share (Flooding — the ONE rule)
                if (repo.HasComponent<SimTransform>(targetEntity)
                    && (body ?? Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(repo, targetEntity)) is { Plan: Fdp.Toolkit.Physics.BodyParts.BodyPlan.Watercraft } boat)
                    damage *= Fdp.Toolkit.Physics.BodyParts.Flooding.Share(boat.Plan, evt.HasBodyPart != 0, evt.BodyPart, evt.HitZ,
                        (float)repo.GetComponent<SimTransform>(targetEntity).Position.Z);

                // ⭐ CE-3219 (civilians B-1, CV-6) — a BLUNT round (a baton round, a thrown stone) knocks the man it hits down for its
                //   warhead's EffectSeconds; the Health owner stores it (EffectState). Every other round is Kinetic, as before.
                var effectWarhead = evt.Ammo != 0 ? CombatTkb.WarheadOf(repo, evt.Ammo) : null;
                bool blunt = effectWarhead is { Kind: Fdp.Toolkit.Tkb.Domain.WarheadKind.Blunt, EffectSeconds: > 0f };
                var effect = effectWarhead != null ? AreaEffectSystem.NonLethalEffectOf(effectWarhead.Kind) : HitEffect.Kinetic;
                float effectSeconds = blunt ? effectWarhead!.EffectSeconds : 0f;
                // ⭐⭐ CE-2571 (Injury States §10, HS-1…HS-6) — a lethal round on a PERSON's part knocks him down for the zone's hit-shock seconds
                //   (longer when it got through, shorter when the zone's armour took it), stored as the existing Impact knockdown. 🔒 User,
                //   2026-12-15: "he might be incapacitated for a while, falling down … a bulletproof vest … doesn't remove the energy of impact".
                if (effect == HitEffect.Kinetic && hitZone != null && evt.Penetration > 0f)
                {
                    float shock = HitShock.Seconds(hitZone, armour, evt.Penetration,
                        HitShock.SeedOf(targetEntity.Index, evt.Shooter.Index, evt.HitX, evt.HitY, evt.HitZ));
                    if (shock > 0f) { effect = HitEffect.Impact; effectSeconds = shock; }
                    // ⭐ CE-3931 — thrown down ⇒ UNSTEADY after the rise, as after a blast (CE-3930): the stun runs 2.6 s past the knockdown; a stagger has none
                    if (shock >= AreaEffectSystem.ShockRiseSeconds)
                        repo.Bus.Publish(new DamageAssessedEvent { HitEntity = targetEntity, TotalDamage = 0f, Effect = HitEffect.Stun,
                            EffectSeconds = (SimDuration)(shock + AreaEffectSystem.UnsteadySeconds), Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
                }

                repo.Bus.Publish(new DamageAssessedEvent
                {
                    HitEntity   = targetEntity,
                    TotalDamage = damage,
                    HasBodyPart = evt.HasBodyPart,   // ⭐ CE-3210 — the Health owner records it on the part
                    BodyPart    = evt.BodyPart,
                    // ⭐ R-2085 — any NON-LETHAL round carries its kind (the floor in HealthApplicationSystem: it never kills), its knock-down only with an effect time
                    Effect        = effect,
                    EffectSeconds = effectSeconds,
                    Source        = evt.Shooter,   // ⭐ CE-3237 (B-15, DS-1) — who fired it
                    OriginalSource = evt.OriginalShooter,   // ⭐ CE-4155 (SR-82) — the first thrower of a rethrown round (Null = the same)
                });
            }
        }
    }
}

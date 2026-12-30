using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Perception.LineOfSight;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.World;
using Fdp.Toolkit.Tkb.Parameters;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ Buildings programme Stage 6 (<c>CE-1032</c>, R-225 W-5) — the AREA effect of a detonation, beside the direct hit
    /// (<see cref="DamageCalculationSystem"/>, same module, same phase): for each local <see cref="DetonationNotification"/> whose
    /// munition has a warhead (<see cref="ParameterResolver.Warhead(ITkbDatabase?, long, Tkb.Reference.ReferenceLibrary?)"/>), every
    /// living <see cref="Health"/> entity in reach gets ONE <see cref="DamageAssessedEvent"/> — the existing pipeline to its owner
    /// (R-171); no new damage wire. Doors in the lethal radius with a clear line are breached (W-9). 📄 docs/DESIGN_Building_Interiors.md §3k.
    /// <para>Per target, per body point of its stance (<see cref="BodyProfile.Points"/>): FRAGMENTS through the terrain
    /// (<see cref="TerrainWorld.QueryFire(Vector3, Vector3, List{TerrainWorld.FireCrossing}, DoorStates?)"/> ×
    /// <see cref="AreaEffect.FragmentTransmission"/>) and the colliders (<see cref="ColliderOcclusion"/> — the test sight uses), exposure
    /// = the mean; BLAST (⭐ R-2019: every target, a hull × its <see cref="ArmorModel.BlastSusceptibility"/>) through closed barriers (the least-shielded point) and in the deepest diffraction
    /// shadow on the line to the highest point (terrain and colliders). Expected values (R-212).</para>
    /// <para>⚠ The entity the round struck is IN the burst too (at ~0 m; it is never its own cover) — its direct hit, from
    /// <see cref="DamageCalculationSystem"/>, comes on top: a warhead mount states no hit damage, so that is the flat default. A REMOTE detonation
    /// (<see cref="DetonationNotification.IsRemote"/>) gets no area effect here, as it gets no direct damage.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class AreaEffectSystem : IEcsModuleSystem
    {
        private readonly ColliderOcclusion _occlusion = new();
        [Fdp.Core.WorldDerived("scratch list refilled per use")]
        private readonly List<TerrainWorld.FireCrossing> _crossings = new();   // BreachDoors — the stand-in's door list (not on the seam yet)
        [Fdp.Core.WorldDerived("scratch trace results refilled per use")]
        private readonly List<TraceCrossing> _traces = new();                   // ⭐ CE-1035 Q1 — exposure, through IWorldQuery
        [Fdp.Core.WorldDerived("scratch refilled per target")]
        private readonly List<Vector3> _points = new(3);
        [Fdp.Core.FrameScratch("buildings near a burst: cleared at 591 before each use")]
        private readonly List<int> _buildings = new();                           // ⭐ CE-4391 S-2 — the buildings near a burst (the collapse test)
        [Fdp.Core.FrameScratch("buildings collapsed in this burst: cleared at 558 before each use")]
        private readonly List<int> _collapsedNow = new();
        [Fdp.Core.FrameScratch("panels near a burst: cleared at 561 before each use")]
        private readonly List<int> _panels = new();                              // ⭐ CE-4391 — BreachWalls: the building panels near a burst
        [Fdp.Core.WorldDerived("scratch array refilled per target")]
        private readonly float[] _shares = new float[Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts];       // ⭐ CE-3212
        [Fdp.Core.WorldDerived("scratch array cleared per target")]
        private readonly float[] _partDamage = new float[Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts];   // ⭐ CE-3212

        /// <summary>Detonations this system assessed (a rail and a diagnostics counter read it).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Assessed { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo) return;
            var events = repo.ReadEvents<DetonationNotification>();
            if (events.Length == 0) return;
            if (!repo.HasSingletonManaged<ITkbDatabase>() || !repo.IsComponentTypeRegistered<Health>()) return;
            var db = repo.GetSingletonManaged<ITkbDatabase>();

            bool built = false;
            TerrainWorld? terrain = null;
            DoorStates? doors = null;
            IWorldQuery? world = null;
            for (int i = 0; i < events.Length; i++)
            {
                ref readonly var evt = ref events[i];
                if (evt.IsRemote || evt.Ammo == 0) continue;
                if (evt.IsInnerPart) continue;   // ⭐⭐ CE-3802 — a part met inside is the same round, not another burst
                var (warhead, source, _) = ParameterResolver.Warhead(db, evt.Ammo);
                if (warhead == null) continue;
                if (warhead.HasCloud) RequestCloud(repo, in evt, warhead);   // ⭐ CE-3219 part 3 — tear gas / smoke: a cloud that drifts
                if (warhead.IgnitesWithinM > 0f) IgniteRooms(repo, in evt, warhead);   // ⭐ CE-13311 (IR-6)
                if (!warhead.HasAreaEffect) continue;
                if (!built)
                {
                    terrain = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
                    doors = terrain is { HasLiveState: true } ? DoorStates.Of(repo, terrain) : null;   // ⭐ CE-4391 — doors OR breachable buildings
                    world = WorldQuery.Of(repo);
                    bool bullets = repo.IsComponentTypeRegistered<BallisticProjectile>();
                    _occlusion.Build(repo, PhysicsColliderReaders.Radius, PhysicsColliderReaders.BlockerHeight,   // ⭐ CE-2340 — a man lying down shields only his lying height
                        bullets ? static (v, e) => !v.HasComponent<BallisticProjectile>(e) : null);   // a round in flight is not cover
                    built = true;
                }
                Assess(repo, view.GetCommandBuffer(), in evt, warhead, source, world, terrain, doors);
                Assessed++;
            }
        }

        /// <summary>⭐ <c>CE-13311</c> (Urban Incident §20.4) — a warhead with an ignition reach lights the burnable rooms near its burst (the one house-fire rule;
        /// the record's writer, <c>BuildingDamageSystem</c>, runs after this in the same module).</summary>
        private static void IgniteRooms(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w)
        {
            if (!repo.Bus.IsRegistered<BuildingFireEvent>() || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
            BuildingFires.IgniteWithin(terrain, new Vector3(evt.HitX, evt.HitY, evt.HitZ), w.IgnitesWithinM, Fdp.Toolkit.Time.SimClock.Of(repo).TotalTime, repo.Bus);
        }

        /// <summary>
        /// ⭐ <c>CE-3219</c> part 3 (docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b) — a tear-gas or smoke burst asks for a cloud where it
        /// burst (the entity-creation request on the FDP bus, owner 0: the system picks); its owner drifts it, irritates with it and ends it.
        /// </summary>
        /// <summary>⭐ <c>R-2085</c> — the hit kind a burst's DAMAGE carries: a non-lethal warhead's (the same four kinds <c>Armament.IsLethal</c>
        /// calls non-lethal), else Kinetic. Its effect time stays 0 here — the stun is its own event below.</summary>
        internal static HitEffect NonLethalEffectOf(Tkb.Domain.WarheadKind kind) => kind switch
        {
            Tkb.Domain.WarheadKind.Stun => HitEffect.Stun,
            Tkb.Domain.WarheadKind.Irritant or Tkb.Domain.WarheadKind.Smoke => HitEffect.Irritant,
            Tkb.Domain.WarheadKind.Blunt => HitEffect.Blunt,
            _ => HitEffect.Kinetic,
        };

        private static void RequestCloud(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w)
        {
            bool gas = w.Kind == Tkb.Domain.WarheadKind.Irritant;
            // ⭐ CE-3236 (B-14, §7.15 VC-2/VC-4) — a canister still lying where it burst is the cloud's SOURCE, and its burn is the cloud's time
            float seconds = w.CloudSeconds;
            int source = 0;
            if (!evt.Round.IsNull && repo.IsAlive(evt.Round) && repo.IsComponentTypeRegistered<BallisticProjectile>()
                && repo.HasComponent<BallisticProjectile>(evt.Round))
            {
                ref readonly var round = ref repo.GetComponentRO<BallisticProjectile>(evt.Round);
                if (round.BurnSeconds > 0f) seconds = round.BurnSeconds;
                if ((round.Warhead & (WarheadRound.Vents | WarheadRound.Landed)) == (WarheadRound.Vents | WarheadRound.Landed)
                    && repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
                    && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(evt.Round))
                    source = repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(evt.Round).Value;
            }
            AreaEffectClouds.Request(repo, new Vector3(evt.HitX, evt.HitY, evt.HitZ), new AreaEffectCloud
            {
                Kind = gas ? CloudKind.TearGas : CloudKind.Smoke,
                Radius = w.CloudRadiusM,
                Height = w.CloudHeightM > 0f ? w.CloudHeightM : 3f,
                SightTransmittance = gas ? 0.4f : 0.1f,
                IrritantSeconds = gas ? MathF.Max(w.EffectSeconds, (float)AreaEffectCloudSystem.StepSeconds + 0.5f) : 0f,
                BornAtSimSeconds = (SimInstant)(Fdp.Toolkit.Time.SimClock.Of(repo).TotalTime),
                Seconds = seconds,
                SourceNetworkId = source,
                // ⭐ CE-4155 (SR-82) — who threw it (and who threw it first): every pulse of the cloud names them
                CreatorNetworkId = NetworkIdOf(repo, evt.Shooter),
                OriginalCreatorNetworkId = NetworkIdOf(repo, evt.OriginalShooter),
                BlocksInfrared = (byte)(!gas && w.SmokeBlocksInfrared ? 1 : 0),   // ⭐ CE-4662 (TD-12) — the munition says; tear gas never
            });
        }

        /// <summary>⭐ <c>CE-4155</c> — <paramref name="e"/>'s network id, 0 when it has none (an offline world) or is null.</summary>
        internal static int NetworkIdOf(EntityRepository repo, Entity e)
            => !e.IsNull && repo.IsAlive(e) && repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
               && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e)
                ? repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(e).Value : 0;

        /// <summary>The point of segment <paramref name="a"/>–<paramref name="b"/> closest to <paramref name="q"/>.</summary>
        private static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 q)
        {
            var ab = b - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-8f ? Math.Clamp(Vector3.Dot(q - a, ab) / len2, 0f, 1f) : 0f;
            return a + ab * t;
        }

        private void Assess(EntityRepository repo, IEntityCommandBuffer cmd, in DetonationNotification evt, Tkb.Domain.WarheadDto w, string source,
            IWorldQuery? world, TerrainWorld? terrain, DoorStates? doors)
        {
            var burst = new Vector3(evt.HitX, evt.HitY, evt.HitZ);
            var struck = evt.Target.IsNull ? ColliderOcclusion.Nobody : evt.Target;   // ⚠ never skip "index 0" for a terrain burst
            float reach = MathF.Max(w.FragmentRadiusM, w.BlastInjuryRadiusM);
            // ⭐⭐ CE-4584 (AQ101 §R C, R-4227) — a burst is FIRE to every person within 2 × its blast INJURY radius (the field of that name: a few
            //   metres for a mortar bomb, so ~10–15 m): the ONE near miss a passing round gives (HitModel.NearMiss — the event the brain senses,
            //   and the under-fire stamp). ⛔ Not the fragment radius (2 × that reaches 40–70 m: a man that far is not shot at). Every person,
            //   either side and civilians (fire is fire); not the entity the round struck (that is a hit), not a hull or a piece of equipment.
            float nearMiss = 2f * w.BlastInjuryRadiusM;
            Vector3? origin = null;
            if (nearMiss > 0f && !evt.Round.IsNull && repo.IsAlive(evt.Round) && repo.IsComponentTypeRegistered<BallisticProjectile>()
                && repo.HasComponent<BallisticProjectile>(evt.Round) && (Vector3)repo.GetComponentRO<BallisticProjectile>(evt.Round).Muzzle is var muzzle
                && muzzle != Vector3.Zero)
                origin = muzzle;   // where it was fired from (CE-3262) — the mortar's tube, as a rifle's muzzle
            var log = DetonationLog.For(repo);
            var record = new DetonationRecord
            {
                Seq = log.NextSeq(), Tick = repo.HasSingleton<GlobalTime>() ? (uint)repo.GetSingleton<GlobalTime>().FrameNumber : 0u,
                Shooter = evt.Shooter, Struck = evt.Target, Burst = burst, Ammo = evt.Ammo,
                Warhead = $"{w.Kind}, {w.ExplosiveKg:0.###} kg", WarheadSource = source,
                FragmentRadius = w.FragmentRadiusM, BlastInjuryRadius = w.BlastInjuryRadiusM,
            };

            // ⭐⭐ CE-4654 D-3 (user 2026-11-18) — an anti-personnel mine MAIMS the man who stepped on it: his legs, not his whole body
            //   ⭐ the body the trigger NAMED (DetonationNotification.TriggeredBy); the nearest person only for a burst that names none (a scripted one)
            var triggerMan = evt.Ammo != Fdp.Toolkit.Terrain.Minefields.MunitionAntiPersonnel ? Entity.Null
                : !evt.TriggeredBy.IsNull && repo.IsAlive(evt.TriggeredBy) ? evt.TriggeredBy : TriggerManOf(repo, burst);

            foreach (var e in repo.Query().With<Health>().With<SimTransform>().Build())
            {
                if (!repo.IsAlive(e)) continue;   // ⚠ the STRUCK entity is included: it is at the burst (its direct hit is extra)
                if (e == triggerMan) { Maim(repo, in evt, e, record); continue; }
                if (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, e)) continue;   // ⭐ CE-3110 I-2c (R-271) — inside an enclosed hull
                if (repo.GetComponentRO<Health>(e).Current <= 0f) continue;
                var tf = repo.GetComponentRO<SimTransform>(e);
                if (nearMiss > 0f && e != evt.Target && Vector3.Distance(burst, tf.Position) <= nearMiss && IsPerson(repo, e))
                    HitModel.NearMiss(repo, cmd, e, burst, origin);
                Knockdown(repo, in evt, w, burst, e, in tf);   // ⭐ CE-3930 — before the damage reach: the knockdown ring is the wider one   // ⭐ CE-4584 — before the damage reach: the near-miss ring may be the wider one
                if (Vector2.Distance(new Vector2(burst.X, burst.Y), ReachPoint(repo, e, in tf, burst)) > reach + 2f) continue;
                // ⭐⭐ CE-6003 (city battle O-1, Peek and Fire §9.9) — a destructible OBSTACLE is terrain: blast by charge and closeness, never the
                //   person / hull law below (its own prism would shield its body points, and that law's blast is the same for every warhead)
                if (TerrainObstacles.IsObstacle(repo, e)) { AssessObstacle(repo, in evt, w, burst, e, in tf, world, record); continue; }

                var stance = HitModel.LogicalStance(repo, e);
                float hull = PhysicsColliderReaders.HullHeight(repo, e);
                BodyProfile.Points(repo, e, stance, hull, _points);
                float r = float.MaxValue;
                foreach (var p in _points) r = MathF.Min(r, Vector3.Distance(burst, p));

                float fragFall = AreaEffect.FragmentFalloff(r, w.FragmentRadiusM);
                // ⭐ R-2019 D-M2 — blast reaches hulls too, scaled by the hull's susceptibility (a soft skin ≈ 1, an MBT 0) after the SAME
                //   barrier and shadow a person gets (was: personnel only, v1)
                var platform = CombatTkb.PlatformOf(repo, e);
                float susceptibility = ArmorModel.BlastSusceptibility(platform, hull);
                float blastFall = susceptibility > 0f ? AreaEffect.BlastFalloff(r, w.BlastLethalRadiusM, w.BlastInjuryRadiusM) : 0f;
                if (fragFall <= 0f && blastFall <= 0f) continue;

                float exposure = 0f, barrier = 0f, shadow = 1f;
                string? shieldedBy = null;
                for (int i = 0; i < _points.Count; i++)
                {
                    var p = _points[i];
                    if (world != null) world.Trace(burst, p, TracePurpose.Fire, _traces); else _traces.Clear();
                    float ft = fragFall > 0f ? AreaEffect.FragmentTransmission(_traces, w.FragmentPenetrationMm) : 0f;
                    // ⭐ CE-3117 — the first obstacle on the ray, for the map: a terrain piece where the fragments enter it, or a collider
                    int firstSolid = 0;   // ⭐ CE-4369 — a wood (a stop share, no surface) is not where fragments enter an obstacle
                    while (firstSolid < _traces.Count && _traces[firstSolid].Stop > 0f) firstSolid++;
                    Vector3? stopAt = firstSolid < _traces.Count ? burst + (p - burst) * _traces[firstSolid].T : null;
                    if (ft > 0f && _occlusion.Blocking(burst, p, e, struck, out _) is { } blocker)
                    {
                        ft = 0f;
                        shieldedBy ??= $"entity #{blocker.Index}";
                        if (repo.HasComponent<SimTransform>(blocker))
                            stopAt = ClosestOnSegment(burst, p, repo.GetComponentRO<SimTransform>(blocker).Position);
                    }
                    else if (ft <= 0f && fragFall > 0f && firstSolid < _traces.Count)
                        shieldedBy ??= $"{_traces[firstSolid].Kind} {_traces[firstSolid].Label ?? _traces[firstSolid].Material}";
                    if (fragFall > 0f) record.Rays.Add(new DetonationRayRecord(p, ft, stopAt));
                    exposure += ft;
                    barrier = MathF.Max(barrier, AreaEffect.ClosedBarrierTransmission(_traces));
                    if (i == _points.Count - 1)   // the highest point (the fractions ascend)
                        shadow = AreaEffect.TerrainShadow(_traces, tf.Position.Z,
                            Vector2.Distance(new Vector2(burst.X, burst.Y), new Vector2(p.X, p.Y)));
                }
                exposure /= _points.Count;
                if (blastFall > 0f && _occlusion.Shadow(burst, _points[^1], e, struck, _points[^1].Z, tf.Position.Z,
                        AreaEffect.ShadowFactor, out float colliderShadow))
                    shadow = MathF.Min(shadow, colliderShadow);

                // ⭐ M1 — the face toward the burst in 3-D, at the hull's middle: a burst ABOVE a hull meets its roof. Fragments
                //   are kinetic (the jet of a shaped charge is its direct hit, not its fragments).
                // ⭐⭐ CE-3789 — a burst INSIDE the vehicle's own layout has no outside plate between it and the vehicle: its armour is 0 there (the bulkheads inside still
                //   shield each inner part — its line is traced through the layout, SplitInnerParts). 📐 A grenade in the LCM's engine house met the 6–10 mm hull and did nothing.
                float armour = BurstInsideOwnLayout(doors, e, burst) ? 0f
                    : ArmorModel.ArmourFor(platform, ArmorModel.FacingOf(tf, burst, hull * 0.5f)) * LethalityScales.Armour(repo);   // ⭐ CE-6016 (LS-4) — the scenario's armour scale
                // ⭐⭐ CE-3203 (Building Interiors §3k.1, W-6″) — ONE fragment law for a man, a hull (AE5) and a weapon: the fragments that
                //   strike it, the speed they keep, what one does to it. A warhead with no fragment count keeps the old dose.
                var (kind, area, atDistance) = FragmentTargetOf(repo, e, platform, hull, stance, r);
                var strike = AreaEffect.Fragments(w, kind, area, atDistance, armour, exposure);
                float armourChance = strike?.ArmourChance ?? ArmorModel.PenetrationChance(w.FragmentPenetrationMm, armour);
                float fragDamage = strike?.Damage ?? w.FragmentDamage * fragFall * exposure * armourChance;
                float blastDamage = w.BlastLethalDamage * blastFall * barrier * shadow * susceptibility;
                // ⭐⭐ CE-3212 (hit location §10) — a man with a body: the hits land on the parts that FACE the burst, each meeting its zone's
                //   armour (helmet, vest) and multiplier — one damage event per part struck, so PartDamage and the wounds follow. An
                //   unarmoured man's total is the calibrated law's (S3-3).
                bool split = kind == AreaEffect.FragmentTarget.Person && strike is { Hits: > 0f } st
                             && SplitOverParts(repo, e, tf, burst, w, atDistance, st.Hits, exposure, armour, out armourChance);
                var facing = ArmorModel.FacingOf(tf, burst, hull * 0.5f);
                // ⭐ R-2085 — a NON-LETHAL warhead's burst damage (a stun or gas grenade) carries its non-lethal kind, so the Health owner's
                //   floor applies (HealthApplicationSystem.NonLethalFloor): it never kills. Kinetic for every lethal warhead, as before.
                var dmgEffect = NonLethalEffectOf(w.Kind);
                if (split)
                {
                    fragDamage = 0f;
                    for (byte p = 0; p < _partDamage.Length; p++)
                    {
                        if (_partDamage[p] <= 0f) continue;
                        fragDamage += _partDamage[p];
                        repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = _partDamage[p], HasBodyPart = 1, BodyPart = p, Effect = dmgEffect, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
                    }
                    if (blastDamage > 0f) repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = blastDamage, Effect = dmgEffect, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
                }
                // ⭐⭐ CE-3751 slice 2 (Vehicles_With_Decks §3d ②) — a vehicle WITH A LAYOUT: its inner parts (the engine, the fuel, a magazine) take their share of the fragments by
                //   their area facing the burst, each share TRACED through the layout's walls (a bulkhead shields the engine; an open hatch does not); the hull keeps the rest — the same total
                //   ⭐ a part's dose is the FULLY exposed one (its own line decides what reaches it — the hull's exposure points are not its), times its area share and its line's transmission
                if (!split && fragFall > 0f && kind != AreaEffect.FragmentTarget.Person && world != null && Fdp.Toolkit.Terrain.TerrainObstacles.IsFramed(repo, e)
                    && SplitInnerParts(repo, e, in tf, burst, w, world))
                {
                    float full = AreaEffect.Fragments(w, kind, area, atDistance, armour, 1f)?.Damage ?? w.FragmentDamage * fragFall * armourChance;
                    float innerShare = 0f;
                    for (byte p = 0; p < _partDamage.Length; p++)
                    {
                        if (_partDamage[p] <= 0f) continue;
                        float d = full * _partDamage[p];
                        innerShare += _partDamage[p];
                        if (d > 0f) repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = d, HasBodyPart = 1, BodyPart = p, Effect = dmgEffect, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
                    }
                    fragDamage *= MathF.Max(0f, 1f - innerShare);   // the hull keeps the rest of its own dose, part-less with the blast below
                }
                float total = fragDamage + blastDamage;
                if (!split && total > 0f) repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = total, Effect = dmgEffect, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });   // ⭐ CE-3237 (B-15, DS-1) — every burst event names who fired it
                // ⭐ CE-13339 — a burst that HURT a HULL put it under fire (only a man in the near-miss ring was stamped): the stamp is how a
                //   sensed Hit is told from a bump (VehicleCrewNodes.SmokeByThreat) — a shell bursting beside a tank still makes its crew smoke.
                if (total > 0f && !split && !IsPerson(repo, e)) HitModel.StampUnderFire(repo, e, HitModel.Now(repo));   // a man: the near-miss ring above governs his suppression (CE-4584)
                // ⭐ CE-3219 (civilians B-1, CV-6) — a STUN burst stuns everyone its blast reaches, for its EffectSeconds scaled by the same blast
                //   fall-off, barrier and shadow (a wall between a man and the flash spares him). Health is untouched; the owner stores it.
                float stunSeconds = w.Kind == Fdp.Toolkit.Tkb.Domain.WarheadKind.Stun ? w.EffectSeconds * blastFall * barrier * shadow : 0f;
                if (stunSeconds > 0.05f)
                    repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = 0f, Effect = HitEffect.Stun, EffectSeconds = stunSeconds, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
                // ⭐ CE-3210 (HL-10) / CE-3212 (S3-5) — the marks the fragments leave on a man, as many as struck him (capped), seeded by the
                //   burst so every run draws the same; on the parts by their shares when he has a body.
                if (kind == AreaEffect.FragmentTarget.Person && strike is { Hits: >= 0.5f } s)
                    MarkFragments(repo, e, (int)MathF.Round(s.Hits), record.Seq, facing, split ? _shares : default);
                record.Effects.Add(new DetonationEffect(e, stance.ToString(), _points.Count, r, exposure, fragFall, armourChance, fragDamage,
                    blastFall, barrier, shadow, blastDamage, total, shieldedBy)
                    { At = tf.Position, BlastSusceptibility = susceptibility, FragmentHits = strike?.Hits ?? 0f, Target = kind });
            }

            BreachDoors(repo, in evt, w, burst, terrain, doors, record);
            BreachWalls(repo, in evt, w, burst, terrain, doors, record);   // ⭐ CE-4391 S-1 (B-5) — the walls, by the same detonation
            if (!_spentOnWall) MakeCrater(repo, in evt, w, burst, terrain, record);   // ⭐ CE-4591 (P-4) — the ground, by the same detonation
            else record.Crater = "none: spent on the wall it breached";   // ⭐ CE-5019 (R-5064) — a contact burst's energy went into the wall
            FellTrees(repo, in evt, w, burst, terrain, doors, record);     // ⭐ CE-4603 (B-6) — the lone trunks, by the same detonation
            TearNets(repo, in evt, w, burst, terrain, doors);               // ⭐ CE-13021 (NR-5) — a burst on an anti-drone net tears its bay
            CollapseSolids(repo, in evt, w, burst, terrain, doors, record);   // ⭐ CE-11116 (R-11025) — the solid buildings (garages, sheds), by the same detonation
            ShatterPanes(repo, in evt, w, burst, terrain, doors);          // ⭐ CE-5033 (GW-2, D-4) — the window panes, by the same detonation
            // ⭐ CE-8005 (R-171) — the STOCHASTIC units the burst reaches are NOT applied here: a hidden UnitEntity is skipped above, and
            //   Fdp.Toolkit.Aggregate.StochasticAreaEffectSystem applies the burst on the node that owns the unit (its slot table is the Brain's)
            log.Add(record);
        }

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-8 (📄 docs/designs/engineering/DESIGN_Bridge_Laying.md §3) — the plan point a burst's reach is measured to: the entity's position, except for a laid bridge's DECK
        /// (a WalkableDeck obstacle, up to tens of metres long), where it is the deck's nearest point — a charge at a span's far end must not be culled by the distance to its centre.
        /// </summary>
        private static Vector2 ReachPoint(EntityRepository repo, Entity e, in SimTransform tf, Vector3 burst)
        {
            if (repo.IsComponentTypeRegistered<StaticObstacle>() && repo.HasComponent<StaticObstacle>(e) && repo.GetComponentRO<StaticObstacle>(e).Kind == ObstacleKind.WalkableDeck
                && repo.HasComponent<ObstacleShape>(e))
            {
                var near = ObstacleDamage.NearestPoint(tf.Position, TerrainObstacles.Yaw(tf.Rotation), in repo.GetComponentRO<ObstacleShape>(e), burst);
                return new Vector2(near.X, near.Y);
            }
            return new Vector2(tf.Position.X, tf.Position.Y);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6003</c> (city battle O-1, 📄 docs/DESIGN_Peek_And_Fire.md §9.9) — a burst on a destructible static obstacle: <see cref="ObstacleDamage.BlastDamage"/>
        /// at the distance to the obstacle's NEAREST FACE (its box, not body points), through the closed barriers on the line to that face — traced to a
        /// point 2 cm outside it, so the obstacle's own prism is never crossed (as <see cref="LineClearToFace"/> does for a wall). A non-lethal warhead
        /// (stun, gas, smoke) or a kinetic round (no explosive) does nothing. ONE <see cref="DamageAssessedEvent"/> to its Health owner, as for everyone.
        /// </summary>
        private void AssessObstacle(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, Entity e,
            in SimTransform tf, IWorldQuery? world, DetonationRecord record)
        {
            if (NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || w.ExplosiveKg <= 0f || !repo.HasComponent<ObstacleShape>(e)) return;
            var near = ObstacleDamage.NearestPoint(tf.Position, TerrainObstacles.Yaw(tf.Rotation), in repo.GetComponentRO<ObstacleShape>(e), burst);
            if (world != null && repo.GetComponentRO<StaticObstacle>(e).Kind == ObstacleKind.WalkableDeck)
                near.Z = world.SurfaceZ(near.X, near.Y, burst.Z);   // ⭐ CE-4692 BL-8 — a deck's nearest point is ON the deck (the entity's base may be the river bed)
            float d = Vector3.Distance(burst, near);
            float raw = ObstacleDamage.BlastDamage(w.ExplosiveKg, d);
            if (raw <= 0f) return;
            float barrier = 1f;
            if (d > 0.05f && world != null)
            {
                world.Trace(burst, near + (burst - near) * (0.02f / d), TracePurpose.Fire, _traces);
                barrier = AreaEffect.ClosedBarrierTransmission(_traces);
            }
            float damage = raw * barrier;
            if (damage <= 0f) return;
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = damage, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
            record.Effects.Add(new DetonationEffect(e, "Obstacle", 0, d, 0f, 0f, 0f, 0f, raw / (ObstacleDamage.DamagePerKg * w.ExplosiveKg), barrier, 1f,
                damage, damage, barrier < 1f ? "a barrier" : null) { At = tf.Position });
        }

        /// <summary>⭐ <c>CE-3210</c> (HL-10) — at most this many fragment marks per man per burst (the ring holds 24).</summary>
        internal const int MaxFragmentMarks = 6;

        /// <summary>⭐ <c>CE-3210</c> (HL-10) — <paramref name="hits"/> fragment marks on <paramref name="body"/>'s parts, on the face toward the
        /// burst, at points drawn from a hash of the burst and the body (deterministic: a replay draws the same).</summary>
        internal static void MarkFragments(EntityRepository repo, Entity body, int hits, long burstSeq, Facing face,
                                           ReadOnlySpan<float> shares = default)
        {
            int n = Math.Min(hits, MaxFragmentMarks);
            uint h = (uint)(burstSeq * 2654435761L) ^ (uint)(body.Index * 40503);
            for (int i = 0; i < n; i++)
            {
                h = Next(h); byte part = shares.IsEmpty ? (byte)(h % Fdp.Toolkit.Physics.BodyParts.PersonPart.Count) : Draw(shares, (h % 10000) / 10000f);
                h = Next(h); float a = (h % 1000) / 1000f - 0.5f;
                h = Next(h); float b = (h % 1000) / 1000f - 0.5f;
                // the point lies on the face entered: front/rear on the part's x side, the side on its y, the top on its z
                var local = face switch
                {
                    Facing.Front => new Vector3(0.5f, a, b),
                    Facing.Rear  => new Vector3(-0.5f, a, b),
                    Facing.Side  => new Vector3(a, 0.5f, b),
                    Facing.Bottom => new Vector3(a, b, -0.5f),   // ⭐ CE-4624 MR-10
                    _            => new Vector3(a, b, 0.5f),
                };
                Fdp.Toolkit.Physics.BodyParts.HitMarksWriter.Mark(repo, body, part, local, (byte)face, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment);
            }
            static uint Next(uint x) { x ^= x << 13; x ^= x >> 17; x ^= x << 5; return x == 0 ? 2463534242u : x; }
            static byte Draw(ReadOnlySpan<float> w, float u)
            {
                byte last = 0;
                for (byte i = 0; i < w.Length; i++)
                {
                    if (w[i] <= 0f) continue;
                    last = i;
                    u -= w[i];
                    if (u < 0f) return i;
                }
                return last;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3212</c> (hit location §10 S3-1..S3-3) — spreads a man's expected fragment <paramref name="hits"/> over his parts by their
        /// area facing the burst (<see cref="Fdp.Toolkit.Physics.BodyParts.FragmentSplit"/>); each part's hits meet its zone's armour on that
        /// face (an inherited / unstated face keeps <paramref name="platformArmour"/>) and count by its multiplier over the area-weighted mean,
        /// so an unarmoured man's total is the law's. Fills <c>_shares</c> and <c>_partDamage</c>; false when he has no person body.
        /// </summary>
        private bool SplitOverParts(EntityRepository repo, Entity e, in SimTransform tf, Vector3 burst, Tkb.Domain.WarheadDto w, float distance,
                                    float hits, float exposure, float platformArmour, out float meanChance)
        {
            meanChance = 1f;
            Array.Clear(_partDamage);
            if (Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(repo, e) is not { Plan: Fdp.Toolkit.Physics.BodyParts.BodyPlan.Person } body) return false;
            var pose = Fdp.Toolkit.Physics.BodyParts.PersonBody.PoseOf(repo, e);
            float scale = Fdp.Toolkit.Physics.BodyParts.PersonBody.ScaleOf(
                repo.HasComponent<PhysicsCollider>(e) ? repo.GetComponentRO<PhysicsCollider>(e).Height : 0f);
            var (centre, _) = Fdp.Toolkit.Physics.BodyParts.PersonBody.Bound(pose);
            var toward = Vector3.Transform(burst - (tf.Position + Vector3.Transform(centre * scale, tf.Rotation)), Quaternion.Inverse(tf.Rotation));
            if (Fdp.Toolkit.Physics.BodyParts.FragmentSplit.Shares(Fdp.Toolkit.Physics.BodyParts.PersonBody.Boxes(pose), toward, _shares) <= 0f) return false;
            var face = Fdp.Toolkit.Physics.BodyParts.BodyPartHit.FaceOf(Vector3.Normalize(toward));
            var (perHit, penetration) = AreaEffect.FragmentHit(w, AreaEffect.FragmentTarget.Person, distance);
            float mean = 0f;
            for (byte p = 0; p < _shares.Length; p++)
                if (_shares[p] > 0f) mean += _shares[p] * (body.ZoneOf(p)?.Multiplier ?? 1f);
            if (mean <= 0f) return false;
            meanChance = 0f;
            for (byte p = 0; p < _shares.Length; p++)
            {
                if (_shares[p] <= 0f) continue;
                var zone = body.ZoneOf(p);
                float a = zone?.ArmourOn(face) ?? platformArmour;
                if (float.IsNaN(a)) a = platformArmour;
                float chance = ArmorModel.PenetrationChance(penetration, a);
                meanChance += _shares[p] * chance;
                _partDamage[p] = hits * _shares[p] * perHit * chance * ((zone?.Multiplier ?? 1f) / mean) * MathF.Max(exposure, 0f);
            }
            return true;
        }

        /// <summary>
        /// ⭐ CE-3751 slice 2 — fills <c>_partDamage</c> with each INNER part's fraction (0…1) of a framed vehicle's fragment damage: its posed boxes' area facing the burst over all of the kit's,
        /// times the fragments that get through on the line from the burst to the box's centre (the layout's walls in between, <c>FragmentTransmission</c>). Hull boxes get none here (the hull
        /// keeps the rest). False when the vehicle has no part kit or no inner part is reached.
        /// </summary>
        /// <summary>⭐ CE-3789 — is <paramref name="burst"/> inside <paramref name="e"/>'s own layout (a moving building it carries): within its template's box, in the frame's
        /// coordinates at its tick-start pose. False when it carries none or no world is posed. 0 B.</summary>
        private static bool BurstInsideOwnLayout(DoorStates? doors, Entity e, Vector3 burst)
        {
            if (doors?.Frames is not { } frames) return false;
            int i = frames.IndexOf(e);
            if (i < 0) return false;
            ref readonly var f = ref frames[i];
            if (f.Pieces == null) return false;
            var l = f.ToLocal(burst);
            return l.X >= f.Pieces.Min.X && l.X <= f.Pieces.Max.X && l.Y >= f.Pieces.Min.Y && l.Y <= f.Pieces.Max.Y && l.Z >= f.Pieces.Min.Z && l.Z <= f.Pieces.Max.Z;
        }

        private bool SplitInnerParts(EntityRepository repo, Entity e, in SimTransform tf, Vector3 burst, Tkb.Domain.WarheadDto w, IWorldQuery world)
        {
            Array.Clear(_partDamage);
            if (Fdp.Toolkit.Physics.BodyParts.VehicleBody.Of(repo, e) is not { } shape) return false;
            Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> boxes = stackalloc Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];
            int nb = Fdp.Toolkit.Physics.BodyParts.VehicleBody.Pose(shape, Fdp.Toolkit.Physics.BodyParts.VehicleBody.SizeOf(repo, e, shape), 0f, shape.Kit.RestElevation, boxes);
            var placed = Fdp.Toolkit.Physics.BodyParts.BodyPartHit.Placed(in tf);
            var d = Vector3.Transform(burst - placed.Position.AsVector3, Quaternion.Inverse(placed.Rotation));
            if (d.LengthSquared() < 1e-12f) return false;
            d = Vector3.Normalize(d);
            float total = 0f;
            bool any = false;
            for (int i = 0; i < nb; i++)
            {
                var b = boxes[i];
                var x = Vector3.Transform(Vector3.UnitX, b.Rotation); var y = Vector3.Transform(Vector3.UnitY, b.Rotation); var z = Vector3.Transform(Vector3.UnitZ, b.Rotation);
                float area = 4f * (b.Half.Y * b.Half.Z * MathF.Abs(Vector3.Dot(d, x)) + b.Half.X * b.Half.Z * MathF.Abs(Vector3.Dot(d, y)) + b.Half.X * b.Half.Y * MathF.Abs(Vector3.Dot(d, z)));
                total += area;
                byte part = Fdp.Toolkit.Physics.BodyParts.VehicleBody.PartOf(shape, b.Part, Vector3.Zero);
                if (part == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull || part >= _partDamage.Length) continue;
                var centre = placed.Position.AsVector3 + Vector3.Transform(b.Centre, placed.Rotation);
                world.Trace(burst, centre, TracePurpose.Fire, _traces);
                float ft = AreaEffect.FragmentTransmission(_traces, w.FragmentPenetrationMm);
                if (ft <= 0f) continue;
                _partDamage[part] += area * ft;
                any = true;
            }
            if (!any || total <= 0f) { Array.Clear(_partDamage); return false; }
            for (int p = 0; p < _partDamage.Length; p++) _partDamage[p] /= total;
            return true;
        }

        /// <summary>
        /// ⭐ W-9 — a door inside the lethal blast radius, with nothing but its own leaf between it and the burst, is breached: a
        /// <see cref="DoorCommandEvent"/> (<see cref="DoorVerb.Breach"/>) that its owner applies, as for any door command.
        /// </summary>
        private void BreachDoors(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst,
            TerrainWorld? terrain, DoorStates? doors, DetonationRecord record)
        {
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427 — it scans every door of the terrain per detonation
            BreachDoorsCore(repo, in evt, w, burst, terrain, doors, record);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_BreachDoors, t0);
        }
        private static readonly int S_BreachDoors = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("doors.BreachDoors");

        private void BreachDoorsCore(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst,
            TerrainWorld? terrain, DoorStates? doors, DetonationRecord record)
        {
            if (terrain == null || terrain.Doors.Count == 0 || w.BlastLethalRadiusM <= 0f || !repo.Bus.IsRegistered<DoorCommandEvent>()) return;
            for (int i = 0; i < terrain.Doors.Count; i++)
            {
                var d = terrain.Doors[i];
                var centre = new Vector3(d.Center.X, d.Center.Y, d.SillZ + DoorMidHeight);
                if (Vector3.Distance(burst, centre) > w.BlastLethalRadiusM) continue;
                var state = doors != null ? doors[i] : d.Initial;
                if (state == TerrainDoorState.Destroyed || state == TerrainDoorState.Open) continue;
                terrain.QueryFire(burst, centre, _crossings, doors);
                bool clear = true;
                foreach (var c in _crossings) if (c.Kind != "door" && c.Kind != TerrainWorld.PaneKind) { clear = false; break; }   // ⭐ CE-5032 — glass spares nothing
                if (!clear) continue;
                var door = TerrainObjects.Find(repo, d.Key);
                if (!repo.IsAlive(door)) continue;
                repo.Bus.Publish(new DoorCommandEvent { Door = door, Verb = DoorVerb.Breach, Actor = evt.Shooter });
                record.DoorsBreached.Add(d.Key);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4391</c> S-1 (docs/DESIGN_Terrain_Import_UTM.md §8 D-4, §8.2 B-5, B-6) — the walls of a building within reach of a burst with
        /// explosive in it are breached by <see cref="BreachRule"/> (scaled distance Z = d / ∛kg, the table's rows, the material's resistance), each as a
        /// <see cref="BuildingDamageEvent"/> its <see cref="BuildingDamageSystem"/> writes. The line from the burst to the panel's near face must be CLEAR
        /// (a wall behind another wall is spared). ⛔ A kinetic round (no explosive) makes none: a sabot's hole is too small to change sight or movement.
        /// <para>⭐ The deciding point is the detonation: a round that stops at a wall bursts <c>BurstStandOffMetres</c> back along its flight
        /// (<c>BallisticsSystem</c>), so d ≈ 0 against the wall it hit. ⭐ The panels come from <see cref="TerrainWorld.BuildingPanels"/>, never a scan of every panel.</para>
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-4591</c> (P-4; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7) — a burst with explosive in it on (or just above) open ground makes a
        /// crater (<see cref="CraterRule"/> + <c>craters.json</c>), published as a <see cref="CraterEvent"/> its <see cref="GroundDamageSystem"/> writes into this
        /// node's record. ⛔ A kinetic round or a non-lethal warhead makes none; ⛔ nor an air burst, a burst on water or on a building's floor.
        /// </summary>
        private static void MakeCrater(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, TerrainWorld? terrain, DetonationRecord record)
        {
            if (terrain == null || w.ExplosiveKg <= 0f || NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || !repo.Bus.IsRegistered<CraterEvent>()) return;
            var now = (SimInstant)Fdp.Toolkit.Time.SimClock.Of(repo).TotalTime;
            if (!CraterRule.TryDecide(CraterRuleTable.Shared, terrain, burst, w.ExplosiveKg, now, out var crater)) return;
            repo.Bus.Publish(CraterEvent.Of(in crater, evt.Shooter));
            record.Crater = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"crater r {crater.Radius:0.##} m, depth {crater.Depth:0.##} m at {crater.Centre.X:0.#}, {crater.Centre.Y:0.#}");
        }

        /// <summary>
        /// ⭐ <c>CE-4603</c> (B-6; 📄 docs/DESIGN_Vehicle_Breaching.md §7.7, UTM T-4 / T-6) — a burst with explosive in it fells every LONE trunk whose centre is within
        /// <c>trees.json</c>'s radius of it (<see cref="TreeFellTable"/>), each as a <see cref="TreeFellEvent"/> its <see cref="TreeDamageSystem"/> writes. A trunk already felled in
        /// this view is skipped. ⛔ A kinetic round or a non-lethal warhead fells none.
        /// </summary>
        private void FellTrees(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, TerrainWorld? terrain, DoorStates? doors, DetonationRecord record)
        {
            if (terrain == null || w.ExplosiveKg <= 0f || NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || !repo.Bus.IsRegistered<TreeFellEvent>()) return;
            float radius = TreeFellTable.Shared.Radius(w.ExplosiveKg);
            if (radius <= 0f) return;
            _trees.Clear();
            LoneTrees.Near(terrain, new Vector2(burst.X, burst.Y), radius, _trees);
            var felled = doors?.Trees;
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);   // ⭐ CE-11110 — the deciding tick
            var centre = new Vector2(burst.X, burst.Y);
            for (int i = 0; i < _trees.Count; i++)
            {
                var key = TreeDamages.KeyOf(terrain.Prisms[_trees[i]]);
                if (felled != null && felled.Contains(key)) continue;
                // ⭐ CE-11110 — the crown falls AWAY from the burst (a burst on the trunk itself: east, the convention's zero)
                float yaw = TreeDamages.YawOf(TreeDamages.CentreOf(key) - centre, Vector2.UnitX);
                repo.Bus.Publish(new TreeFellEvent { X = key.X, Y = key.Y, By = evt.Shooter, FallYaw = yaw, At = now });
                record.TreesFelled++;
            }
        }
        /// <summary>
        /// ⭐ <c>CE-13021</c> (NR-5; §4c-3) — a burst with explosive in it ON an anti-drone net (within <see cref="NetBays.TearRadius"/> of a bay's canopy centre) TEARS that bay: each prism of the bay is felled through the existing
        /// <see cref="TreeFellEvent"/> (the same record, replication and view as a felled trunk; <see cref="FelledTrees.Felled"/> accepts a catcher prism), so the bay catches nothing and reduces no sight from then on.
        /// A bay already torn in this view is skipped; a kinetic round or a non-lethal warhead tears none.
        /// </summary>
        private void TearNets(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, TerrainWorld? terrain, DoorStates? doors)
        {
            if (terrain == null || w.ExplosiveKg <= 0f || NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || !repo.Bus.IsRegistered<TreeFellEvent>()) return;
            var bays = NetBays.Of(terrain);
            if (bays == null) return;
            _torn.Clear();
            bays.Torn(burst, _torn);
            if (_torn.Count == 0) return;
            var felled = doors?.Trees;
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);
            for (int i = 0; i < _torn.Count; i++)
            {
                var key = TreeDamages.KeyOf(terrain.Prisms[_torn[i]]);
                if (felled != null && felled.Contains(key)) continue;
                repo.Bus.Publish(new TreeFellEvent { X = key.X, Y = key.Y, By = evt.Shooter, FallYaw = 0f, At = now });
            }
        }
        [Fdp.Core.FrameScratch("net prisms a burst tears: cleared before each use")]
        private readonly List<int> _torn = new();

        [Fdp.Core.FrameScratch("trees near a burst: cleared at 475 before each use")]
        private readonly List<int> _trees = new();

        /// <summary>
        /// ⭐⭐ <c>CE-11116</c> (R-11025, P-4; 📄 docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md §4.1) — a burst with explosive of at least <c>max(minKg, kgPerSquareMetre × footprint area)</c>
        /// inside a SOLID building's footprint, or within <c>reachZ × ∛kg</c> of it (<see cref="SolidBuildings.Collapses"/>, <c>solids.json</c>), collapses it: a <see cref="SolidCollapseEvent"/> its
        /// <see cref="SolidDamageSystem"/> writes. A solid already collapsed in this view is skipped. ⛔ A kinetic round or a non-lethal warhead collapses none.
        /// </summary>
        private void CollapseSolids(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, TerrainWorld? terrain, DoorStates? doors, DetonationRecord record)
        {
            if (terrain == null || w.ExplosiveKg <= 0f || NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || !repo.Bus.IsRegistered<SolidCollapseEvent>()) return;
            var table = SolidCollapseTable.Of(terrain);
            if (w.ExplosiveKg < table.MinKg) return;
            float reach = table.ReachZ * MathF.Cbrt(w.ExplosiveKg);
            _solids.Clear();
            SolidBuildings.Near(terrain, new Vector2(burst.X, burst.Y), reach, _solids);
            var collapsed = doors?.Solids;
            for (int i = 0; i < _solids.Count; i++)
            {
                var prism = terrain.Prisms[_solids[i]];
                var key = SolidBuildings.KeyOf(prism);
                if (collapsed != null && collapsed.Contains(key)) continue;
                if (!SolidBuildings.Collapses(table, prism, burst, w.ExplosiveKg)) continue;
                repo.Bus.Publish(new SolidCollapseEvent
                {
                    X = key.X, Y = key.Y, Cause = (byte)Terrain.BreachCause.Detonation, BlastX = burst.X, BlastY = burst.Y, BlastZ = burst.Z, ExplosiveKg = w.ExplosiveKg, By = evt.Shooter,
                });
                record.SolidsCollapsed++;
            }
        }
        [Fdp.Core.FrameScratch("solids near a burst: cleared before each use")]
        private readonly List<int> _solids = new();

        /// <summary>
        /// ⭐ <c>CE-5033</c> (glass windows GW-2, D-4; 📄 docs/DESIGN_Glass_Windows.md) — a burst SHATTERS every unbroken pane within EITHER radius of <c>glass.json</c>
        /// (<see cref="GlassShatterTable"/>): its PRESSURE (∛kg of its explosive — through walls), or its FRAGMENTS (a fragmenting warhead, with a clear line from the
        /// burst to the pane: nothing but glass between). Each as a <see cref="WindowHitEvent"/> (Shatter) its <see cref="BuildingDamageSystem"/> writes.
        /// ⚠ A loop over the world's panes per burst (bursts are rare; a pane is a centre test).
        /// </summary>
        private void ShatterPanes(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, TerrainWorld? terrain, DoorStates? doors)
        {
            if (terrain == null || (terrain.PaneLeaves.Count == 0 && doors?.Frames == null) || NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || !repo.Bus.IsRegistered<WindowHitEvent>()) return;
            var table = GlassShatterTable.Shared;
            float pressure = table.PressureRadius(w.ExplosiveKg);
            float fragments = w.FragmentRadiusM > 0f ? table.FragmentShatterM : 0f;
            float reach = MathF.Max(pressure, fragments);
            if (reach <= 0f) return;
            ShatterPanesOf(repo, in evt, burst, terrain, doors, doors?.Windows, frameId: 0, pressure, fragments, reach);
            if (doors?.Frames is not { Count: > 0 } frames || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) return;
            for (int fi = 0; fi < frames.Count; fi++)   // ⭐ CE-3754 — the glass of a moving building, asked in its own coordinates
            {
                ref readonly var f = ref frames[fi];
                if (f.Pieces.Local.PaneLeaves.Count == 0 || !repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity)) continue;
                int frameId = repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity).Value;
                if (frameId == 0) continue;
                ShatterPanesOf(repo, in evt, f.ToLocal(burst), f.Pieces.Local, f.Doors, f.Doors?.Windows, frameId, pressure, fragments, reach);
            }
        }

        private void ShatterPanesOf(EntityRepository repo, in DetonationNotification evt, Vector3 burst, TerrainWorld terrain, DoorStates? doors,
            WindowTable? windows, int frameId, float pressure, float fragments, float reach)
        {
            var panes = terrain.PaneLeaves;
            for (int i = 0; i < panes.Count; i++)
            {
                var pane = panes[i];
                if ((pane.Min.X - burst.X) > reach || (burst.X - pane.Max.X) > reach || (pane.Min.Y - burst.Y) > reach || (burst.Y - pane.Max.Y) > reach) continue;
                var (panel, opening) = terrain.Panes[i];
                if (pane.Building < 0 || (windows != null && windows.PaneBroken(panel, opening))) continue;
                var centre = new Vector3((pane.Min + pane.Max) * 0.5f, (pane.BaseZ + pane.TopZ) * 0.5f);
                float d = Vector3.Distance(burst, centre);
                bool shatter = d <= pressure;
                if (!shatter && d <= fragments)
                {
                    terrain.QueryFire(burst, centre, _crossings, doors);
                    shatter = true;
                    for (int k = 0; k < _crossings.Count && shatter; k++) shatter = _crossings[k].Kind == TerrainWorld.PaneKind;   // only glass between
                }
                if (shatter)
                    repo.Bus.Publish(new WindowHitEvent { Building = frameId != 0 ? 0 : pane.Building, FrameId = frameId, Panel = panel, Opening = opening, Shatter = 1, Source = evt.Shooter });
            }
        }

        /// <summary>
        /// ⭐ <c>CE-5019</c> (R-5064; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-7) — set by <see cref="BreachWalls"/> when this burst breached a wall it was
        /// TOUCHING (within <c>craters.json</c>'s <c>wallContactM</c> of the panel's face): a contact charge spends itself on the wall, so <see cref="MakeCrater"/>
        /// makes no pit at the wall's foot. 📐 Before: an 8 kg charge on House A's wall made the passage AND a 1.6 m × 0.7 m crater in front of it, and the
        /// breachers stood in the pit and never climbed onto the floor (bd-destruction).
        /// </summary>
        [Fdp.Core.FrameScratch("wall-contact flag reset at 545 at the start of each burst and read in the same call")]
        private bool _spentOnWall;

        /// <summary>The burst's horizontal distance to the panel's nearer face (0 when it is inside the wall's thickness).</summary>
        private static float FaceDistance(TerrainWallPanel panel, Vector3 burst)
        {
            var ab = panel.B - panel.A;
            float len2 = ab.LengthSquared();
            var p = new Vector2(burst.X, burst.Y);
            float t = len2 > 1e-8f ? Math.Clamp(Vector2.Dot(p - panel.A, ab) / len2, 0f, 1f) : 0f;
            return MathF.Max(0f, Vector2.Distance(p, panel.A + ab * t) - panel.Thickness * 0.5f);
        }

        private void BreachWalls(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst,
            TerrainWorld? terrain, DoorStates? doors, DetonationRecord record)
        {
            _spentOnWall = false;
            if (terrain == null || (terrain.Panels.Count == 0 && doors?.Frames == null) || w.ExplosiveKg <= 0f || !repo.Bus.IsRegistered<BuildingDamageEvent>()) return;   // ⭐ CE-3609 — a moving building's walls with no world wall
            var table = terrain.Breaches;
            if (w.ExplosiveKg < table.MinKg) return;
            long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
            BreachWallsCore(repo, in evt, w, burst, terrain, table, doors, record);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_BreachWalls, t0);
        }
        private static readonly int S_BreachWalls = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("buildings.BreachWalls");

        private void BreachWallsCore(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst,
            TerrainWorld terrain, BreachTable table, DoorStates? doors, DetonationRecord record)
        {
            _collapsedNow.Clear();
            if (w.ExplosiveKg >= table.CollapseMinKg) CollapseBuildings(repo, in evt, w, burst, terrain, table, doors, record);   // ⭐ S-2: a collapsed building's breaches are moot
            float reach = BreachRule.Reach(table, w.ExplosiveKg);
            _panels.Clear();
            terrain.BuildingPanels.Near(new Vector2(burst.X, burst.Y), reach + 1f, _panels);   // +1 m: a thick wall's face
            for (int k = 0; k < _panels.Count; k++)
            {
                int pi = _panels[k];
                var panel = terrain.Panels[pi];
                if (panel.Building >= 0 && (_collapsedNow.Contains(panel.Building) || doors?.Damage?.Collapsed(panel.Building) == true)) continue;
                int group = WallGroups.Of(terrain, pi);   // ⭐ CE-4599 (B-2, B-D7) — a building, or a free-wall line: blasts breach garden walls too
                if (!BreachRule.TryDecide(table, panel, pi, burst, w.ExplosiveKg, w.Fuze, out var breach)) continue;
                if (!LineClearToFace(terrain, doors, panel, burst)) continue;
                repo.Bus.Publish(new BuildingDamageEvent
                {
                    Building = group, Panel = pi, From = breach.From, To = breach.To, Bottom = breach.Bottom, Top = breach.Top,
                    Kind = (byte)breach.Kind, Shooter = evt.Shooter,
                    BlastX = burst.X, BlastY = burst.Y, BlastZ = burst.Z,   // ⭐ CE-11051 — the debris flies away from here
                    Cause = (byte)Terrain.BreachCause.Detonation, ExplosiveKg = w.ExplosiveKg,   // ⭐ CE-11054 — a blast, and the charge the breach rule used
                });
                if (FaceDistance(panel, burst) <= CraterRuleTable.Shared.WallContactM) _spentOnWall = true;   // ⭐ CE-5019 — a contact burst: no crater
                record.BuildingBreaches.Add($"{BuildingDamages.KeyOf(terrain, group)} panel {pi} {breach.Kind} " +
                    $"{breach.From:0.##}..{breach.To:0.##} m x z {breach.Bottom:0.##}..{breach.Top:0.##}");
            }
            if (doors?.Frames is { Count: > 0 } frames) BreachFrameWalls(repo, in evt, w, burst, table, frames, reach, record);
        }

        /// <summary>
        /// ⭐⭐ CE-3609 slice 2 (C5 ③) — a burst beside a MOVING building breaches ITS walls by the same rule (<c>BreachRule</c>), decided in the frame's coordinates on its template's panels;
        /// the breach is keyed by the frame (<c>BuildingDamageEvent.FrameId</c>, its network id) and recorded in its own damage record (<c>frame/&lt;id&gt;</c>). A frame without a network id is not breached.
        /// </summary>
        private void BreachFrameWalls(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, BreachTable table, FramePoses frames, float reach, DetonationRecord record)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) return;
            for (int fi = 0; fi < frames.Count; fi++)
            {
                ref readonly var f = ref frames[fi];
                var lo = Vector3.Min(f.WorldMin, f.WorldMax) - new Vector3(reach + 1f); var hi = Vector3.Max(f.WorldMin, f.WorldMax) + new Vector3(reach + 1f);
                if (burst.X < lo.X || burst.X > hi.X || burst.Y < lo.Y || burst.Y > hi.Y || burst.Z < lo.Z || burst.Z > hi.Z) continue;
                if (!repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity)) continue;
                int frameId = repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity).Value;
                var local = f.Pieces.Local;
                var lb = f.ToLocal(burst);
                _panels.Clear();
                local.BuildingPanels.Near(new Vector2(lb.X, lb.Y), reach + 1f, _panels);
                for (int k = 0; k < _panels.Count; k++)
                {
                    int pi = _panels[k];
                    var panel = local.Panels[pi];
                    if (!BreachRule.TryDecide(table, panel, pi, lb, w.ExplosiveKg, w.Fuze, out var breach)) continue;
                    if (!LineClearToFace(local, f.Doors, panel, lb)) continue;
                    repo.Bus.Publish(new BuildingDamageEvent
                    {
                        FrameId = frameId, Building = 0, Panel = pi, From = breach.From, To = breach.To, Bottom = breach.Bottom, Top = breach.Top,
                        Kind = (byte)breach.Kind, Shooter = evt.Shooter, BlastX = burst.X, BlastY = burst.Y, BlastZ = burst.Z,
                        Cause = (byte)Terrain.BreachCause.Detonation, ExplosiveKg = w.ExplosiveKg,
                    });
                    if (FaceDistance(panel, lb) <= CraterRuleTable.Shared.WallContactM) _spentOnWall = true;
                    record.BuildingBreaches.Add($"{BuildingDamageSystem.FrameKeyOf(frameId)} panel {pi} {breach.Kind} {breach.From:0.##}..{breach.To:0.##} m x z {breach.Bottom:0.##}..{breach.Top:0.##}");
                }
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4391</c> S-2 (UTM §8 D-7, §8.2 B-9) — a burst of at least <c>collapseMinKg</c> inside or beside a building (<see cref="BreachRule.Collapses"/>)
        /// COLLAPSES it: a collapse <see cref="BuildingDamageEvent"/> for <see cref="BuildingDamageSystem"/>, and — in this same assessment — every living
        /// <see cref="Health"/> entity inside its footprint, between its base and roof, takes lethal damage through the SAME <see cref="DamageAssessedEvent"/> path the
        /// blast uses for every victim (so its owner applies it, wherever it runs, R-171). An already-collapsed building is not collapsed twice.
        /// </summary>
        private void CollapseBuildings(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst,
            TerrainWorld terrain, BreachTable table, DoorStates? doors, DetonationRecord record)
        {
            _buildings.Clear();
            terrain.BuildingFootprints.Near(new Vector2(burst.X, burst.Y), table.CollapseZ * MathF.Cbrt(w.ExplosiveKg) + 1f, _buildings);
            for (int k = 0; k < _buildings.Count; k++)
            {
                int bi = _buildings[k];
                if (doors?.Damage?.Collapsed(bi) == true) continue;
                var building = terrain.Buildings[bi];
                if (!BreachRule.Collapses(table, building, burst, w.ExplosiveKg)) continue;
                _collapsedNow.Add(bi);
                repo.Bus.Publish(new BuildingDamageEvent { Building = bi, Panel = -1, Collapse = 1, Shooter = evt.Shooter, BlastX = burst.X, BlastY = burst.Y, BlastZ = burst.Z,
                    Cause = (byte)Terrain.BreachCause.Detonation, ExplosiveKg = w.ExplosiveKg });   // ⭐ CE-11054
                record.BuildingBreaches.Add($"{BuildingDamages.KeyOf(terrain, bi)} COLLAPSED");
                float baseZ = building.StoreyZ.Count > 0 ? building.StoreyZ[0] : building.BaseZ;
                float roofZ = building.StoreyZ.Count > 1 ? building.StoreyZ[building.StoreyZ.Count - 1] : baseZ + 3f;
                foreach (var e in repo.Query().With<Health>().With<SimTransform>().Build())
                {
                    if (!repo.IsAlive(e)) continue;
                    var hp = repo.GetComponentRO<Health>(e);
                    if (hp.Current <= 0f) continue;
                    var at = repo.GetComponentRO<SimTransform>(e).Position;
                    if (at.Z < baseZ - 0.5f || at.Z > roofZ + 0.5f || !PolygonMath.Contains(building.Footprint, new Vector2(at.X, at.Y))) continue;
                    repo.Bus.Publish(new DamageAssessedEvent
                    {
                        HitEntity = e, TotalDamage = MathF.Max(hp.Current, hp.Max) * 2f, Source = evt.Shooter, OriginalSource = evt.OriginalShooter,
                    });
                }
            }
        }

        /// <summary>
        /// True when nothing of the terrain stands between <paramref name="burst"/> and the panel's NEAR FACE: the trace ends just outside the face
        /// (so the panel's own pieces are never crossed — a <c>FireCrossing</c> names its building and storey, not its panel, so "only this panel" could
        /// not be tested by name). A burst already within the wall's thickness has nothing between it and the face.
        /// </summary>
        private bool LineClearToFace(TerrainWorld terrain, DoorStates? doors, TerrainWallPanel panel, Vector3 burst)
        {
            var ab = panel.B - panel.A;
            float len2 = ab.LengthSquared();
            var p = new Vector2(burst.X, burst.Y);
            float t = len2 > 1e-8f ? Math.Clamp(Vector2.Dot(p - panel.A, ab) / len2, 0f, 1f) : 0f;
            var onWall = panel.A + ab * t;
            var toward = p - onWall;
            float dh = toward.Length();
            float z = Math.Clamp(burst.Z, panel.BaseZ, panel.TopZ);
            if (dh <= panel.Thickness * 0.5f + 0.03f) return true;   // against (or inside) the wall
            var face = onWall + toward / dh * (panel.Thickness * 0.5f + 0.02f);
            terrain.QueryFire(burst, new Vector3(face, z), _crossings, doors);
            for (int i = 0; i < _crossings.Count; i++) if (_crossings[i].Kind != TerrainWorld.PaneKind) return false;   // ⭐ CE-5032 GW-1 — glass spares no wall
            return true;
        }

        /// <summary>
        /// ⭐ CE-3203 (§3k.1) — what the burst meets in <paramref name="e"/>: a WEAPON (equipment — its type states a presented area), a HULL
        /// (a collider with height: its silhouette, measured from its skin), or a MAN (his stance area). The distance a hull is measured at
        /// is never inside its own radius.
        /// </summary>
        internal static (AreaEffect.FragmentTarget Kind, float Area, float Distance) FragmentTargetOf(EntityRepository repo, Entity e,
            Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto? platform, float hullHeight, Fdp.Toolkit.Tkb.Domain.StanceId stance, float distance)
        {
            if (platform is { PresentedAreaM2: > 0f } stated) return (AreaEffect.FragmentTarget.Equipment, stated.PresentedAreaM2, distance);
            if (hullHeight > 0f)
            {
                float radius = PhysicsColliderReaders.Radius(repo, e);
                return (AreaEffect.FragmentTarget.Hull, ArmorModel.PresentedArea(radius, hullHeight), MathF.Max(distance, radius));
            }
            return (AreaEffect.FragmentTarget.Person, AreaEffect.PersonArea(stance), distance);
        }

        /// <summary>⭐ <c>CE-4654</c> D-3 — how close to an AP mine's burst (2-D, m) the man who set it off stands (the trigger tests his feet against
        /// the mine).</summary>
        internal const float TriggerManRadius = 1.5f;

        /// <summary>⭐ <c>CE-4654</c> D-3 — what share of his incapacitation line a maimed man is left at: under it (out of the fight, bleeding, carried),
        /// never dead.</summary>
        internal const float MaimedShareOfLine = 0.75f;

        /// <summary>⭐ <c>CE-4654</c> D-3 — the man an AP mine burst is under: the nearest living PERSON within <see cref="TriggerManRadius"/> of it
        /// (the lower index on a tie), else none.</summary>
        internal static Entity TriggerManOf(EntityRepository repo, Vector3 burst)
        {
            Entity best = Entity.Null;
            float bestD = TriggerManRadius;
            var at = new Vector2(burst.X, burst.Y);
            foreach (var e in repo.Query().With<Health>().With<SimTransform>().Build())
            {
                if (!repo.IsAlive(e) || repo.GetComponentRO<Health>(e).Current <= 0f || !IsPerson(repo, e)) continue;
                if (Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(repo, e)) continue;   // terrain's review #2 — a body inside a hull never stood on the mine
                var p = repo.GetComponentRO<SimTransform>(e).Position;
                float d = Vector2.Distance(at, new Vector2(p.X, p.Y));
                if (d < bestD || (d == bestD && !best.IsNull && e.Index < best.Index)) { best = e; bestD = d; }
            }
            return best;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4654</c> D-3 (user, `2026-11-18`: <i>"the trigger man is MAIMED, not killed"</i>; 📄 DESIGN_Minefields MF-5) — the burst's share on
        /// the man who stepped on the mine goes to his LEGS (both shins, half each), leaving him at <see cref="MaimedShareOfLine"/> of his
        /// incapacitation line: out of the fight, alive, bleeding — the squad's casualty drill carries him. ⛔ Not the whole-body blast law, which
        /// killed him outright.
        /// </summary>
        private static void Maim(EntityRepository repo, in DetonationNotification evt, Entity e, DetonationRecord record)
        {
            ref readonly var h = ref repo.GetComponentRO<Health>(e);
            float line = repo.IsComponentTypeRegistered<InjuryThresholds>() && repo.HasComponent<InjuryThresholds>(e)
                ? repo.GetComponentRO<InjuryThresholds>(e).IncapacitatedBelow * h.Max : 0.3f * h.Max;
            float left = MathF.Max(MaimedShareOfLine * line, 0.01f * h.Max);
            float damage = h.Current - left;
            if (damage <= 0f) return;
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = damage * 0.5f, HasBodyPart = 1, BodyPart = Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinL, Effect = HitEffect.Kinetic, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = damage * 0.5f, HasBodyPart = 1, BodyPart = Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinR, Effect = HitEffect.Kinetic, Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
            var tf = repo.GetComponentRO<SimTransform>(e);
            record.Effects.Add(new DetonationEffect(e, "maimed (the man on the mine)", 0, 0f, 1f, 0f, 1f, 0f, 0f, 1f, 1f, damage, damage, null) { At = tf.Position });
        }

        /// <summary>⭐ <c>CE-4584</c> — a person in the sense <see cref="FragmentTargetOf"/> uses: no stated presented area (equipment) and no hull,
        /// and not a destructible obstacle.</summary>
        /// <summary>⭐ <c>CE-3930</c> — the shocked rise (s): a man a burst threw down is ON HIS FEET only after this, whatever else (the IG's "Getting Up — shocked", 5.0 s).</summary>
        public const float ShockRiseSeconds = 5f;

        /// <summary>⭐ <c>CE-3930</c> — a lethal warhead's <see cref="Tkb.Domain.WarheadDto.KnockdownSeconds"/> when it names none (s).</summary>
        public const float DefaultKnockdownSeconds = 9f;

        /// <summary>
        /// ⭐⭐ <c>CE-3930</c> (unreal-ig's NOTE_UnrealIg_To_Backend_Blast_Knockdown; 🔒 user 2026-12-30) — A LETHAL BURST THROWS THE MEN NEAR IT DOWN: every person within the
        /// warhead's knockdown ring (<see cref="Tkb.Domain.WarheadDto.KnockdownRadiusM"/>, default the near-miss ring) is knocked down through the ONE rule that writes it
        /// (<see cref="HitEffect.Push"/> → <c>EffectState.KnockedDownUntil</c>, <c>Effects.Apply</c>), longer the closer — never shorter than the shocked rise. ⭐ Pure
        /// geometry: no draw, so a replay repeats it. ⛔ A non-lethal warhead keeps its own effect (a stun burst stuns); a hull or a hidden man is not thrown.
        /// 📐 Before: a survivor of an HE burst was hurt or untouched, never down and back up (and a bomb on living-town left everyone 12–26 m off standing).
        /// </summary>
        private static void Knockdown(EntityRepository repo, in DetonationNotification evt, Tkb.Domain.WarheadDto w, Vector3 burst, Entity e, in SimTransform tf)
        {
            if (NonLethalEffectOf(w.Kind) != HitEffect.Kinetic || w.ExplosiveKg <= 0f || !IsPerson(repo, e)) return;
            float ring = w.KnockdownRadiusM > 0f ? w.KnockdownRadiusM : 2f * w.BlastInjuryRadiusM;
            if (ring <= 0f) return;
            float d = Vector2.Distance(new Vector2(burst.X, burst.Y), new Vector2(tf.Position.X, tf.Position.Y));
            if (d > ring) return;
            float atCentre = w.KnockdownSeconds > 0f ? w.KnockdownSeconds : DefaultKnockdownSeconds;
            float seconds = MathF.Max(ShockRiseSeconds, atCentre * (1f - d / ring));
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = 0f, Effect = HitEffect.Push, EffectSeconds = (SimDuration)seconds,
                                                       Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
            // ⭐ and UNSTEADY on his feet after it (the clip's hand to the head, 2.6 s): the existing stun — no aimed fire, no move — running past the knockdown
            repo.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = 0f, Effect = HitEffect.Stun, EffectSeconds = (SimDuration)(seconds + UnsteadySeconds),
                                                       Source = evt.Shooter, OriginalSource = evt.OriginalShooter });
        }

        /// <summary>⭐ <c>CE-3930</c> — how long a man a burst threw down stays unsteady once on his feet (s): the IG's "Getting Up — shocked" from 5.0 to 7.6 s.</summary>
        public const float UnsteadySeconds = 2.6f;

        internal static bool IsPerson(EntityRepository repo, Entity e)
            => !TerrainObstacles.IsObstacle(repo, e)
               && PhysicsColliderReaders.HullHeight(repo, e) <= 0f
               && CombatTkb.PlatformOf(repo, e) is not { PresentedAreaM2: > 0f };

        /// <summary>The height above its sill a door is tested at (the middle of a standard leaf).</summary>
        private const float DoorMidHeight = 1.0f;
    }
}

using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts; // DEBT-031: HitEvent moved from Fdp.Core to Combat.Contracts
// BATCH-10: HitEvent moved from FDP.Toolkit.Combat.Events to Fdp.Core -- no extra using needed.
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Perception.Events;

namespace Fdp.Toolkit.Physics.Systems
{
    /// <summary>
    /// Main-thread system that iterates resolved <see cref="RaycastHit"/>s and emits
    /// the appropriate inter-toolkit event for each hit.
    /// <para>
    /// <b>Execution phase:</b> <see cref="SystemPhase.Input"/>, after
    /// <see cref="RaycastSolverSystem"/> (guaranteed by array position in the module).
    /// </para>
    /// <para>
    /// <b>Event routing:</b>
    /// <list type="bullet">
    ///   <item>
    ///     <term>Bullet ray (<see cref="PhysicsConstants.IsBulletRay"/> == true)</term>
    ///     <description>
    ///       Publishes <see cref="HitEvent"/> (owned by this assembly; consumed by Combat toolkit
    ///       when it is introduced in Phase 5) AND <see cref="DetonationNotification"/> carrying
    ///       the hit position and local ECS entity handles.
    ///     </description>
    ///   </item>
    ///   <item>
    ///     <term>Any other ray (<see cref="PhysicsConstants.IsBulletRay"/> == false)</term>
    ///     <description>
    ///       Nothing — the requester reads its own result (the EQS accurate-LOS test, the BTree raycast query).
    ///       ⛔ <c>CE-3052</c>: it used to publish <c>TargetVisibleEvent</c> for every such hit; with the toolkit's
    ///       LOS chain retired the only non-bullet rays left were EQS cover rays, where a hit means BLOCKED.
    ///     </description>
    ///   </item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Cross-toolkit dependency approach (BATCH-08 Q3):</b>
    /// <see cref="HitEvent"/> is now defined in <c>Fdp.Core</c> (BATCH-10: moved from
    /// <c>FDP.Toolkit.Combat.Events</c> to break the circular dependency introduced in
    /// BATCH-09 when Combat systems started needing Physics types).
    /// </para>
    /// <para>
    /// <b>PACK-P003:</b> <see cref="DetonationNotification"/> is always emitted for bullet
    /// impacts (previously gated on a <c>NetworkEntityMap</c> being injected).  The event
    /// now carries local ECS <see cref="Entity"/> handles directly.  In offline / AllInOne
    /// contexts with no <c>MunitionDetonationEgressTranslator</c> registered, the event is
    /// simply not consumed and causes no side-effects.  Network-ID resolution was moved to
    /// the egress translator layer.
    /// </para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public class HitResolutionSystem : IEcsModuleSystem
    {
        [Fdp.Core.FrameScratch("scratch — cleared at the top of each run and filled from this frame's world")]
        private readonly System.Collections.Generic.HashSet<Entity> _resolved = new();   // ⭐ CE-2204 — the rounds resolved this frame

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(HitResolutionSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            var events = view.ReadEvents<RaycastResultEvent>();
            if (events.IsEmpty) return;

            _resolved.Clear();
            for (int i = 0; i < events.Length; i++)
            {
                ref readonly var hit = ref events[i].Hit;
                if (hit.HasHit == 0) continue;

                if (PhysicsConstants.IsBulletRay(hit.RayId))
                {
                    // ⭐⭐ CE-2204 — a round hits ONCE: the bullet the ray names (index AND generation — a slot reused by a newer round is
                    //   not it), still in flight (not torn down by an earlier hit), and not already resolved this frame. Its other
                    //   segments' results (they often cross the same body) are dropped.
                    if (!PhysicsConstants.TryBulletOf(repo, hit.RayId, out var bulletEntity)) continue;
                    if (repo.IsAlive(bulletEntity)
                        && (repo.GetLifecycleState(bulletEntity) == EntityLifecycle.TearDown || !_resolved.Add(bulletEntity))) continue;

                    // ⭐⭐ CE-4649 part C ③ (AN-20b) — a round into a FLOCK (one entity drawn as N birds): a chance per bird it passes to hit ONE; the flock's own health is never touched.
                    //   A hit consumes the round (BallisticsSystem destroys a TearDown round); a miss lets it fly on to its next segment.
                    if (Fdp.Toolkit.Animals.FlockHits.IsFlock(repo, hit.HitEntity))
                    {
                        if (Fdp.Toolkit.Animals.FlockHits.TryHit(repo, hit.HitEntity, hit.Start, hit.End, hit.Start + hit.T * (hit.End - hit.Start), hit.RayId)
                            && repo.IsAlive(bulletEntity))
                            view.GetCommandBuffer().SetLifecycleState(bulletEntity, EntityLifecycle.TearDown);
                        continue;
                    }

                    // Bullet hit -> emit HitEvent (Combat toolkit will consume in Phase 5).
                    repo.Bus.Publish(new HitEvent
                    {
                        HitEntity    = hit.HitEntity,
                        BulletEntity = bulletEntity,
                        HitT         = hit.T,
                    });
                    // ⭐ AQ85 E (R-216) — a hit suppresses the unit struck (its own aim is spoiled for a while).
                    Fdp.Toolkit.Combat.HitModel.StampUnderFire(repo, hit.HitEntity, Fdp.Toolkit.Combat.HitModel.Now(repo));

                    // PACK-P003: Always emit DetonationNotification with local ECS Entity handles.
                    // The shooter entity is hit.IgnoreEntity (set to the bullet's Shooter by
                    // BallisticsSystem -- see BallisticsSystem.cs for the convention).
                    // Network-ID resolution is performed by MunitionDetonationEgressTranslator
                    // on the egress boundary; this system and FDP.Toolkit.Physics have zero
                    // NetworkEntityMap dependency.
                    var hitPos = hit.Start + hit.T * (hit.End - hit.Start);

                    // ⭐ CE-3071 — carry the bullet's munition to the damage step (same assembly; the bullet is still alive
                    //   here — its TearDown is queued below).
                    float penetration = 0f, damage = 0f;
                    long ammo = 0;   // ⭐ CE-1032 W-2 — the round's munition type, for the area effect
                    Entity originalShooter = Entity.Null;   // ⭐ CE-4155 (SR-82) — a rethrown round's first thrower
                    uint requestId = 0; byte burstIndex = 0;   // ⭐ CE-3533 — which shot struck
                    System.Numerics.Vector3? muzzle = null;   // ⭐ M1 — for a zero-length segment's travel
                    if (repo.IsAlive(bulletEntity)
                        && repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.BallisticProjectile>()
                        && repo.HasComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>(bulletEntity))
                    {
                        ref readonly var bp = ref repo.GetComponentRO<Fdp.Toolkit.Combat.Components.BallisticProjectile>(bulletEntity);
                        // ⭐ CE-1032 — a warhead round that already burst (a terrain stop) is kept only so late raycasts resolve; it
                        //   must not burst again on one of them.
                        if ((bp.Warhead & Fdp.Toolkit.Combat.Components.WarheadRound.Spent) != 0) continue;
                        penetration = bp.Penetration;
                        damage      = bp.Damage;
                        ammo        = bp.Ammo;
                        originalShooter = bp.OriginalShooter;
                        requestId = bp.RequestId; burstIndex = bp.BurstIndex;
                        if ((bp.TerrainFlags & 1) != 0) muzzle = bp.Muzzle;
                        // ⭐ Buildings §3d P2 (R-217) — the walls/fences/floors between the MUZZLE and the struck unit: the round is
                        //   carried from where it was fired (its Damage/Penetration are the muzzle values), so this is exact however many
                        //   ticks the segment's raycast took (three). A unit in FRONT of a fence takes the full round. A round built
                        //   without a muzzle (older tests, examples) is carried from this segment's start.
                        var shot = Fdp.Toolkit.Combat.ShotLog.Peek(repo)?.Of(bulletEntity);   // ⭐ T-4
                        if (Fdp.Toolkit.World.WorldQuery.Of(repo) is { } terrain)   // ⭐ CE-1035 Q1 — bound to this view's doors (R-219)
                        {
                            shot?.Crossings.Clear();
                            Fdp.Toolkit.Combat.TerrainPenetration.Carry(terrain, (bp.TerrainFlags & 1) != 0 ? bp.Muzzle : hit.Start, hitPos,
                                ref damage, ref penetration, out _, shot?.Crossings);
                        }
                        if (shot != null)
                        {
                            shot.HitEntity = hit.HitEntity;
                            if (hit.HasBodyPart != 0)   // ⭐ CE-3209 — the part and the face, for /combat/shots
                            {
                                shot.HitPart = Fdp.Toolkit.Physics.BodyParts.VehicleBody.Of(repo, hit.HitEntity) switch   // ⭐ CE-3211 — a vehicle's parts
                                {
                                    { Stowed: not null } => Fdp.Toolkit.Physics.BodyParts.WeaponPart.NameOf(hit.BodyPart),   // ⭐ CE-3214 — a weapon's
                                    { } air when Fdp.Toolkit.Physics.BodyParts.AircraftPart.IsAircraft(air.Plan)
                                        => Fdp.Toolkit.Physics.BodyParts.AircraftPart.NameOf(hit.BodyPart),   // ⭐ CE-3215 — an aircraft's
                                    not null => Fdp.Toolkit.Physics.BodyParts.VehiclePart.NameOf(hit.BodyPart),
                                    _ => Fdp.Toolkit.Physics.BodyParts.PersonPart.NameOf(hit.BodyPart),
                                };
                                shot.HitFace = ((Fdp.Toolkit.Combat.Facing)hit.Face).ToString();
                            }
                            shot.ArrivingDamage = damage;
                            shot.ArrivingPenetration = penetration;
                            Fdp.Toolkit.Combat.ShotLog.End(shot, Fdp.Toolkit.Combat.ShotOutcome.Hit,
                                repo.HasSingleton<GlobalTime>() ? (uint)repo.GetSingleton<GlobalTime>().FrameNumber : 0u, hitPos);
                        }
                    }

                    // ⭐ M1 (D-A) — the way the round was travelling: this swept segment (an arc's too); a zero-length first segment
                    //   falls back to the line from the muzzle. Born here, dies at the face choice — never stored on the round.
                    var travel = hit.End - hit.Start;
                    if (travel.LengthSquared() < 1e-8f && muzzle is { } m) travel = hitPos - m;

                    repo.Bus.Publish(new DetonationNotification
                    {
                        TravelX     = travel.X,
                        TravelY     = travel.Y,
                        TravelZ     = travel.Z,
                        Shooter     = hit.IgnoreEntity,
                        Round       = bulletEntity,   // ⭐ B-3 (CE-4799, B3-3) — the exact join of a strike to its round (the AimedShot record), even in a burst
                        Target      = hit.HitEntity,
                        HitX        = hitPos.X,
                        HitY        = hitPos.Y,
                        HitZ        = hitPos.Z,
                        Penetration = penetration,
                        Damage      = damage,
                        Ammo        = ammo,
                        OriginalShooter = originalShooter,   // ⭐ CE-4155
                        HasBodyPart = hit.HasBodyPart,   // ⭐ CE-3209 (HL-5) — the part met and the face entered
                        BodyPart    = hit.BodyPart,
                        Face        = hit.Face,
                        RequestId   = requestId, BurstIndex = burstIndex,   // ⭐ CE-3533 (§26 D-2) — the shot, for a node with no copy of the round
                    });

                    // ⭐⭐ CE-3791 (Vehicles_With_Decks §3d-1) — a round on a WATERCRAFT's hull box (a boat with no layout: the CB90) goes on inside: it crosses the hull's armour on the
                    //   face it entered (the carry's own plate rule, TerrainPenetration.Cross) and strikes the parts inside on its way (InnerParts.Walk — the one walk) — its magazine, its engine.
                    if (hit.HasBodyPart != 0 && hit.BodyPart == BodyParts.VehiclePart.Hull && penetration > 0f && travel.LengthSquared() > 1e-10f)
                        StrikeInnerParts(repo, in hit, hitPos, travel, penetration, damage, ammo, bulletEntity, originalShooter, requestId, burstIndex);

                    // ⭐ CE-3210 (HL-8) — the mark the round left on the part, written here because this node resolved the hit (the
                    //   Muscle owns HitMarks). Added on the first hit; a body never struck carries none.
                    //   ⭐ CE-4649 (bows BW-5) — an ARROW / a crossbow BOLT (a round whose look Sticks) leaves a mark of its own kind: the viewer draws the
                    //   shaft out of the part, in the part's frame, so it stays in him when he falls. An animal has no part boxes (R-3099): no mark.
                    if (hit.HasBodyPart != 0) BodyParts.HitMarksWriter.Mark(repo, hit.HitEntity, hit.BodyPart, hit.LocalPoint, hit.Face,
                        MarkKindOf(repo, ammo), hit.BodyBox, hit.BodyDir);   // ⭐ CE-11113 — and the box it entered

                    // Transition the bullet to TearDown so BallisticsSystem's Active-filtered
                    // query drops it (preventing further raycasts), while its component memory
                    // remains valid for DamageSystem to read BallisticProjectile.Damage on the
                    // next frame.  DamageSystem is responsible for the final DestroyEntity call.
                    if (repo.IsAlive(bulletEntity))
                    {
                        var cmd = view.GetCommandBuffer();
                        cmd.SetLifecycleState(bulletEntity, EntityLifecycle.TearDown);
                    }
                }
            }
        }

        /// <summary>⭐ <c>CE-4649</c> (BW-5) — the mark a round of munition <paramref name="ammo"/> leaves: Arrow / Bolt for a round that sticks, else Bullet.</summary>
        internal static BodyParts.HitMarkKind MarkKindOf(EntityRepository repo, long ammo)
            => Fdp.Toolkit.Combat.CombatTkb.VisualOf(repo, ammo) is { Sticks: true } v
                ? (v.Bolt ? BodyParts.HitMarkKind.Bolt : BodyParts.HitMarkKind.Arrow)
                : BodyParts.HitMarkKind.Bullet;

        /// <summary>⭐ CE-3791 — the inner walk of a round that struck a watercraft's hull box (see the call). 0 B (stack spans).</summary>
        private static void StrikeInnerParts(EntityRepository repo, in RaycastHit hit, Vector3 hitPos, Vector3 travel, float penetration, float damage, long ammo,
                                             Entity round, Entity originalShooter, uint requestId, byte burstIndex)
        {
            if (BodyParts.VehicleBody.Of(repo, hit.HitEntity) is not { Plan: BodyParts.BodyPlan.Watercraft }) return;
            float armour = Fdp.Toolkit.Combat.ArmorModel.ArmourFor(Fdp.Toolkit.Combat.CombatTkb.PlatformOf(repo, hit.HitEntity), (Fdp.Toolkit.Combat.Facing)hit.Face,
                Fdp.Toolkit.Combat.CombatTkb.PenetratorOf(repo, ammo)) * Fdp.Toolkit.Combat.LethalityScales.Armour(repo);
            if (!Fdp.Toolkit.Combat.TerrainPenetration.Cross(armour, ref damage, ref penetration)) return;   // the hull stopped it
            var dir = Vector3.Normalize(travel);
            System.Span<Fdp.Toolkit.Combat.InnerHit> hits = stackalloc Fdp.Toolkit.Combat.InnerHit[BodyParts.PartDamage.MaxParts];
            int n = Fdp.Toolkit.Combat.InnerParts.Walk(repo, hit.HitEntity, hitPos, hitPos, dir, damage, penetration, null, hits);
            for (int i = 0; i < n; i++)
                repo.Bus.Publish(new DetonationNotification
                {
                    TravelX = dir.X, TravelY = dir.Y, TravelZ = dir.Z,
                    Shooter = hit.IgnoreEntity, Round = round, Target = hit.HitEntity,
                    HitX = hits[i].At.X, HitY = hits[i].At.Y, HitZ = hits[i].At.Z,
                    Penetration = hits[i].Penetration, Damage = hits[i].Damage, Ammo = ammo,
                    OriginalShooter = originalShooter, HasBodyPart = DetonationNotification.OnInnerPart, BodyPart = hits[i].Part, Face = (byte)hits[i].Face,
                    RequestId = requestId, BurstIndex = burstIndex,
                });
        }
    }
}

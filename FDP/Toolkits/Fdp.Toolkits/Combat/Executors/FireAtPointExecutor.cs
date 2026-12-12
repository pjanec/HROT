using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;

namespace Fdp.Toolkit.Combat.Executors
{
    /// <summary>⭐ Stage 6 (<c>CE-1032</c>, W-8) — the params of <see cref="FireAtPointExecutor"/> (<see cref="WeaponChannel.Params"/>, 32 bytes).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FireAtPointParams
    {
        /// <summary>The ground point to fire at (world metres).</summary>
        public Vector3 Point;
        /// <summary>Seconds between rounds.</summary>
        public SimDuration CooldownSeconds;
        /// <summary>Rounds to fire; 0 = until the ammunition runs out.</summary>
        public int Rounds;
        /// <summary>The mount that fires (its index in the type's weapon suite); ⭐ IF-1 (I6) a CONTROLLED weapon system's index
        /// (<c>WeaponSystems.ControlledMountBase</c> + k) fires that weapon as itself; 0 on a unit with no weapon of its own = its primary.</summary>
        public byte Mount;
        /// <summary>⭐ Indirect fire IF-1 (I6, IF-C) — the arc a fire solution prefers (a mount that declares an <c>IndirectArc</c>).</summary>
        public ArcPreference Arc;
        /// <summary>⭐ <c>CE-2326</c> (R-3030; Peek and Fire §11.6a) — <see cref="Point"/> is the FEET of a body remembered in this stance
        /// (<c>StanceId + 1</c>): the muscle aims as at that body (<c>AimPoint.ForBodyAt</c>). <b>0 = a plain point</b>, as before. In the
        /// padding before <see cref="FireAt"/> — the params stay 32 bytes.</summary>
        public byte BodyStance;
        /// <summary>⭐ <c>CE-7025</c> (IF-5) — which round an INDIRECT mount with a loadout loads first: <see cref="RoundDefault"/> its first
        /// (the HE a plain mission fires), <see cref="RoundSmoke"/> its smoke. A change of round costs one reload (the weapon brain's switch).
        /// In the last padding byte before <see cref="FireAt"/> — the params stay 32 bytes.</summary>
        public byte Round;
        public const byte RoundDefault = 0, RoundSmoke = 1;
        /// <summary>⭐ IF-1 (I6, FM-4) — hold until this sim time (seconds; 0 = fire now): time on target fires each gun at T − its flight.</summary>
        public SimInstant FireAt;
    }

    /// <summary>
    /// ⭐⭐ Stage 6 (<c>CE-1032</c>, R-225 W-8) — fire at a ground POINT: a thrown grenade, a mortar. The sibling of
    /// <see cref="AimAndFireExecutor"/> on the same <see cref="WeaponChannel"/> (<see cref="CombatConstants.ActionIdFireAtPoint"/>),
    /// with the same per-shot rules — the mount's ammunition and cooldown, and the unit's ROE (<see cref="AimAndFireExecutor.RoePermitsFire"/>)
    /// — raising a <see cref="WeaponFireIntent"/> with <see cref="WeaponFireIntent.AtPoint"/>; <c>FireProcessingSystem</c> flies an
    /// indirect warhead on its arc. Success once <see cref="FireAtPointParams.Rounds"/> are fired; Failure when out of ammunition.
    /// <para>⚠ WHEN to throw or call fire is the behaviour's decision (the behaviors lane, §3k); this is only the mechanism.</para>
    /// </summary>
    public sealed class FireAtPointExecutor : IActionExecutor<WeaponChannel>
    {
        /// <summary>⭐ <c>CE-2173</c> slice 6c — the rounds the RUNNING action has fired so far (its state's first int): an air attack that
        /// breaks a burst off short still knows its pass fired (Air Operations §9e).</summary>
        public static unsafe int RoundsFired(ref WeaponChannel channel)
        {
            fixed (byte* st = channel.State) return *(int*)st;
        }

        public unsafe void OnEnter(Entity entity, ref WeaponChannel channel, EntityRepository world)
        {
            fixed (byte* dst = channel.State) *(int*)dst = 0;   // rounds fired
            channel.Status = NodeStatus.Running;
        }

        public unsafe void Execute(Entity entity, ref WeaponChannel channel, EntityRepository world, float dt)
        {
            FireAtPointParams p;
            fixed (byte* src = channel.Params) p = *(FireAtPointParams*)src;
            int fired;
            fixed (byte* st = channel.State) fired = *(int*)st;
            if (p.Rounds > 0 && fired >= p.Rounds) { channel.Status = NodeStatus.Success; Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Done); return; }

            // ⭐⭐ Indirect fire IF-1 (I6; WS-3's rule, as AimAndFireExecutor has it) — a CONTROLLED weapon system (the ground mortar its
            //   gunner mans) fires AS ITSELF: its own WeaponState, its own mount 0; this unit keeps the decision, the ROE and the status.
            //   Mount 0 on a unit with no weapon of its own is its primary (a gunner's tube). ⛔ Before, MountEntity fell back to the owner.
            // ⭐ CE-2278 (DA-12) — a SMOKE order to a man throws from whichever of his own mounts carries smoke (the grenade mount's second
            //   loadout entry): the squad that orders it does not read his mounts.
            if (p.Round == FireAtPointParams.RoundSmoke && !WeaponSystems.IsControlledIndex(p.Mount)
                && AmmoChoice.MountIndexWithKind(world, entity, Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke) is var smokeMount && smokeMount > 0)
                p.Mount = (byte)smokeMount;
            Entity shooter = entity;
            int fireIndex = p.Mount;
            Entity mountEntity;
            int controlledIndex = WeaponSystems.IsControlledIndex(p.Mount) ? p.Mount
                                : p.Mount == 0 && (!world.HasComponent<WeaponState>(entity) || Countermeasures.DispenserOnly(world, entity)   // ⛔ CE-2188
                                                   // ⭐ CE-2239 part 3 — nor EMPTY hands: a civilian's mount 0 is his hands; with nothing in them his
                                                   //   primary is the weapon he carries (it failed at once, no round — ua-armed-celebration's volley)
                                                   || PersonHands.HandsOnly(world, entity) && world.GetComponentRO<WeaponState>(entity).Ammo == 0)
                                    ? WeaponSystems.PrimaryMount(world, entity, out _) : -1;
            // ⭐ ui handoff P4 (DESIGN_Weapon_Layers W-13e) — the weapon in his hands, on the wire (also while a hold keeps it silent)
            WeaponPostureOf.SetActiveMount(world, entity, controlledIndex >= 0 && WeaponSystems.IsControlledIndex(controlledIndex) ? controlledIndex : p.Mount);
            if (controlledIndex >= 0 && WeaponSystems.IsControlledIndex(controlledIndex))
            {
                shooter = WeaponSystems.ControlledAt(world, entity, controlledIndex);
                if (shooter.IsNull || !world.HasComponent<WeaponState>(shooter)) { channel.Status = NodeStatus.Failure; Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Failed); return; }
                fireIndex = 0;
                mountEntity = shooter;
                var systemHold = AimAndFireExecutor.SystemHold(world, entity, shooter, Entity.Null)
                                 ?? (WeaponSystems.InStationArc(world, shooter, p.Point) ? null : Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfArc);
                if (systemHold is { } hold)
                {
                    channel.Status = NodeStatus.Running;
                    Say(world, entity, p.Point, hold);
                    return;
                }
            }
            else mountEntity = MountEntity(world, entity, p.Mount);
            if (!world.HasComponent<WeaponState>(mountEntity)) { channel.Status = NodeStatus.Failure; return; }
            // ⭐ CE-3232 (B-10, §7.11 LD-3) — a LAID-DOWN built-in mount throws / fires nothing: held, "not deployed"
            if (shooter == entity && WeaponLaying.IsLaidDown(world, entity, fireIndex))
            {
                channel.Status = NodeStatus.Running;
                Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.NotDeployed);
                return;
            }
            // ⛔ CE-2188 (BS-1-DESIGN §5.4c) — a flare / chaff DISPENSER is not a weapon: it is released (Countermeasures.Release), never
            //   fired at a point
            if (Countermeasures.IsDispenser(world, shooter, fireIndex))
            { channel.Status = NodeStatus.Failure; Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Failed); return; }
            ref var weapon = ref world.GetComponentRW<WeaponState>(mountEntity);
            if (weapon.Ammo == 0) { channel.Status = fired > 0 ? NodeStatus.Success : NodeStatus.Failure; Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfAmmo); return; }
            var mountDto = CombatTkb.MountOf(world, shooter, fireIndex);
            bool bomb = mountDto?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb;
            // ⭐ CE-7025 (IF-5) — an indirect mount with a loadout loads the round the mission asked for (its first, or its smoke): a change
            //   holds one reload, as the weapon brain's switch does; no smoke left ⇒ the action fails, out of ammunition.
            if (mountDto != null && (mountDto.Arc != Fdp.Toolkit.Tkb.Domain.IndirectArc.Unset || Thrown(mountDto)) && !PersonHands.IsHands(mountDto))   // ⭐ CE-2278 — a grenade mount too
            {
                int want = p.Round == FireAtPointParams.RoundSmoke ? AmmoChoice.IndexOfKind(world, mountEntity, Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke) : 0;
                if (want < 0) { channel.Status = NodeStatus.Failure; Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfAmmo); return; }
                if (AmmoChoice.LoadIndex(world, mountEntity, want, mountDto.ReloadSeconds))
                {
                    channel.Status = NodeStatus.Running;
                    Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Reloading);
                    return;
                }
            }
            // ⭐⭐ CE-3230 (H-5; Civilians §7.9) — the LOADED round is the one that flies, is spent and decides "arc or straight". A hand has
            //   no breech: a spent kind gives way to the next one at once. (Before, a loadout thrown at a point flew its mount's default.)
            long loadedAmmo = PersonHands.IsHands(mountDto) ? PersonHands.ReadyNext(world, mountEntity) : AmmoChoice.LoadedAmmo(world, mountEntity);
            // ⭐⭐ IF-1 (I1, I3) — a mount that declares an indirect arc gets a FIRE SOLUTION: the lowest charge that reaches, low or high
            //   (FireSolution.For). No solution ⇒ the action fails with why.
            //   ⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — solved BEFORE the fire-time hold, so the gun is LAID while it waits.
            //   ⭐⭐ CE-3269 A-5 (Q94, R-3018, R-2037) — solved here WITHOUT the terrain (reach and arc: what the gun is laid on); the intent
            //   asks the MUSCLE to solve (FireSolution.SolveHere) on its live terrain, and a refusal (masked, too close, out of reach) fails
            //   the action one answer later. ⛔ SUPERSEDED: the brain solved with its own terrain and the muscle flew that charge blind.
            byte charge = 0, high = 0;
            Laying lay = Laying.NoTurret;
            if (mountDto != null && mountDto.Arc != Fdp.Toolkit.Tkb.Domain.IndirectArc.Unset && world.HasComponent<SimTransform>(shooter))
            {
                var db = world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
                long ammo = AmmoChoice.LoadedAmmo(world, mountEntity);
                if (ammo == 0) ammo = unchecked((long)mountDto.AmmoGuid);
                var solution = FireSolution.For(null, world.GetComponentRO<SimTransform>(shooter).Position, p.Point,
                                                mountDto, FireSolution.ChargesOf(db, mountDto, ammo), p.Arc);
                if (!solution.Ok)
                {
                    channel.Status = NodeStatus.Failure;
                    Say(world, entity, p.Point, solution.Refusal switch
                    {
                        FireRefusal.TooClose => Fdp.Toolkit.Behavior.Diagnostics.ActionReason.TooClose,
                        FireRefusal.Masked => Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Masked,
                        _ => Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfRange,
                    });
                    return;
                }
                charge = FireSolution.SolveHere;   // ⭐ CE-3269 A-5 — the muscle solves; HighArc carries the preference
                high = (byte)p.Arc;
                lay = Lay(world, shooter, fireIndex, mountDto, p.Point, solution.High ? ArcPreference.High : ArcPreference.Low, ammo);
                if (lay == Laying.OutOfArc)
                {
                    AimAndFireExecutor.ReleaseTurrets(world, entity);
                    channel.Status = NodeStatus.Failure;
                    Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfArc);
                    return;
                }
            }
            // ⭐ IF-1 (I6, FM-4) — laid and waiting: nothing leaves before FireAt (time on target)
            if (p.FireAt > 0d && HitModel.Now(world) < p.FireAt)
            {
                channel.Status = NodeStatus.Running;
                Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.AwaitingFireTime);
                return;
            }
            // ⭐ ui handoff P2 — a laid gun fires once its turret reports OnTarget for this order (the muscle's own report, per epoch)
            if (lay == Laying.Slewing)
            {
                channel.Status = NodeStatus.Running;
                Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Slewing);
                return;
            }
            // ⭐ CE-2173 slice 5 (Air Ops §8 A6, the backend's E4 report) — a BOMB on a point waits for the release cue, as the aimed path
            //   does (AimAndFireExecutor.HoldOf): where a bomb dropped now lands must have reached the point. The aircraft flies; the
            //   weapon releases. No body turn for a bomb (a person's arc rule).
            if (bomb && !AimAndFireExecutor.ReleaseCue(world, entity, p.Point))
            {
                channel.Status = NodeStatus.Running;
                Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.AwaitingRelease);
                return;
            }
            // ⭐ CE-2538 (R-2156) — blind fire too: a man rushing between covers holds it (he fires once there)
            if (Fdp.Toolkit.Behavior.Components.RushFire.HoldsFire(world, entity))
            {
                channel.Status = NodeStatus.Running;
                Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldMoving);
                return;
            }
            var reason = ShootAtPoint(world, entity, fireIndex, ref weapon, p.Point, p.CooldownSeconds, dt, obeyRoe: true, obeyArc: !bomb,
                                      ammo: loadedAmmo, weaponEntity: shooter, charge: charge, highArc: high,
                                      raisedAt: bomb ? AimAndFireExecutor.ReleaseAt(world, entity, p.Point) : 0d,   // ⭐ CE-2180
                                      fuzeSeconds: PersonHands.IsHands(mountDto) ? RoundPickUp.FuzeLeft(world, entity, loadedAmmo) : 0f,   // ⭐ CE-3235
                                      burnSeconds: PersonHands.IsHands(mountDto) ? RoundPickUp.BurnLeft(world, entity, loadedAmmo) : 0f,   // ⭐ CE-3236 (VC-7)
                                      originalShooter: PersonHands.IsHands(mountDto) ? RoundPickUp.OriginalShooterOf(world, entity, loadedAmmo) : Entity.Null,   // ⭐ CE-4155 (SR-82)
                                      bodyStance: p.BodyStance);   // ⭐ CE-2326
            if (reason != Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Firing)
            {
                // ⭐ CE-3269 A-5 — the muscle's solve refused the round: the point does not move, so the action FAILS with why (not a hold)
                if (charge == FireSolution.SolveHere && reason is Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Masked
                        or Fdp.Toolkit.Behavior.Diagnostics.ActionReason.TooClose or Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfRange)
                {
                    AimAndFireExecutor.ReleaseTurrets(world, entity);
                    channel.Status = NodeStatus.Failure;
                    Say(world, entity, p.Point, reason);
                    return;
                }
                channel.Status = NodeStatus.Running;
                SayHeld(world, entity, p.Point, reason, in weapon);
                return;
            }
            // ⭐ CE-3230 (H-5) / Q94 A-3 — that kind's count is spent by the muscle's answer (ShotLedger.Answer), with the total
            if (PersonHands.IsHands(mountDto)) RoundPickUp.Thrown(world, entity, loadedAmmo);   // ⭐ CE-3235 (PU-6) — the live round left his hand
            fixed (byte* st = channel.State) *(int*)st = fired + 1;
            channel.Status = p.Rounds > 0 && fired + 1 >= p.Rounds ? NodeStatus.Success : NodeStatus.Running;
            // ⭐ CE-2278 — the last smoke grenade of the order gone, the M67 goes back in his hand (entry 0) for the weapon brain's own throws
            if (channel.Status == NodeStatus.Success && p.Round == FireAtPointParams.RoundSmoke && Thrown(mountDto))
                AmmoChoice.LoadIndex(world, mountEntity, 0, mountDto!.ReloadSeconds);
            Say(world, entity, p.Point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Firing, fired + 1, p.Rounds);   // ⭐ CE-3136 — blind fire: no aim, no sight gate
        }

        /// <summary>⭐ ui handoff P2 — a laid turret is released (Idle: it HOLDS the laid pose, the muscle stops ordering it).</summary>
        public void OnExit(Entity entity, ref WeaponChannel channel, EntityRepository world) => AimAndFireExecutor.ReleaseTurrets(world, entity);

        /// <summary>⭐ ui handoff P2 — where laying an indirect mount's turret stands this frame.</summary>
        internal enum Laying : byte { NoTurret, Slewing, OnTarget, OutOfArc }

        /// <summary>
        /// ⭐⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — lays turret <see cref="Fdp.Toolkit.Tkb.Domain.WeaponMountDto.TurretIndex"/> of
        /// <paramref name="weapon"/> on <paramref name="point"/>: a <see cref="WeaponTaskMode.Track"/> order carrying the resolved arc and the
        /// round (a NEW epoch only when the point, the arc, the mount or the round changes), read back from the muscle's
        /// <see cref="WeaponTaskStatus"/> under that epoch. The brain names the point; the muscle solves the angle (M24). A mount with no
        /// turret part ⇒ <see cref="Laying.NoTurret"/> — it fires as before.
        /// </summary>
        internal static Laying Lay(EntityRepository world, Entity weapon, int mountIndex, Fdp.Toolkit.Tkb.Domain.WeaponMountDto mount,
                                   Vector3 point, ArcPreference arc, long ammo)
        {
            if (mount.TurretIndex < 0 || !world.IsComponentTypeRegistered<WeaponTask>() || !world.IsComponentTypeRegistered<TurretPose>())
                return Laying.NoTurret;
            var part = TurretParts.Find(world, weapon, mount.TurretIndex);
            if (part.IsNull) return Laying.NoTurret;
            var current = world.HasComponent<WeaponTask>(part) ? world.GetComponent<WeaponTask>(part) : default;
            bool same = current.Mode == WeaponTaskMode.Track && current.Target.IsNull && current.Point == point && current.Arc == arc
                        && current.MountIndex == mountIndex && current.AmmoGuid == unchecked((ulong)ammo);
            if (!same)
            {
                world.SetComponent(part, new WeaponTask
                {
                    Mode = WeaponTaskMode.Track, Target = Entity.Null, Point = point, MountIndex = (byte)mountIndex,
                    AmmoGuid = unchecked((ulong)ammo), Arc = arc, Epoch = current.Epoch + 1,
                });
                return Laying.Slewing;
            }
            var status = world.IsComponentTypeRegistered<WeaponTaskStatus>() && world.HasComponent<WeaponTaskStatus>(part)
                ? world.GetComponent<WeaponTaskStatus>(part) : default;
            if (status.Epoch != current.Epoch) return Laying.Slewing;
            return status.State switch
            {
                WeaponTaskState.OnTarget => Laying.OnTarget,
                WeaponTaskState.Failed when status.Reason == WeaponTaskFailure.OutOfArc => Laying.OutOfArc,
                _ => Laying.Slewing,
            };
        }

        /// <summary>
        /// ⭐ The ONE per-shot round at a point (shared with <see cref="AimAndFireExecutor"/>'s operator fire, <c>CE-3172</c> S4d):
        /// the mount's cooldown, the person's fire arc (when <paramref name="obeyArc"/> — the AI's, <c>CE-3195</c>), the unit's ROE (unless <paramref name="obeyRoe"/> is false — an operator overrides it, C-2), a
        /// DIRECT burst never through a friend (an indirect warhead arcs over — exempt), the magazine; then a
        /// <see cref="WeaponFireIntent"/> at the point and the round ASKED (⭐ Q94 A-3 — spent when the muscle answers it fired). Returns <c>Firing</c> when a round left, otherwise why
        /// not (the round is held, nothing spent). The caller has checked the ammunition.
        /// </summary>
        public static Fdp.Toolkit.Behavior.Diagnostics.ActionReason ShootAtPoint(EntityRepository world, Entity unit, int mountIndex,
            ref WeaponState weapon, Vector3 point, float cooldownSeconds, float dt, bool obeyRoe, bool obeyArc, long ammo = 0L,
            Entity weaponEntity = default, byte charge = 0, byte highArc = 0, double raisedAt = 0d, float fuzeSeconds = 0f, float burnSeconds = 0f,
            byte bodyStance = 0, Entity originalShooter = default, byte human = 0)
        {
            // ⭐ IF-1 (I6) — a controlled weapon system fires as itself (its mount 0); the unit keeps the ROE and the line-of-fire check
            var firing = weaponEntity.IsNull ? unit : weaponEntity;
            // ⭐ CE-2166 — read, never drained here: WeaponDispatcherSystem drains every weapon and mount once a frame
            if (weapon.CooldownSecondsRemaining > 0f) return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Cooldown;
            // ⭐⭐ Q94 A (R-3018) — the muscle refused this weapon's last round (masked by the wall at the muzzle, …): held a moment, its reason
            if (ShotLedger.Held(in weapon, out var refused)) return AimAndFireExecutor.HoldReasonOf(refused);
            // ⭐ CE-3195 (W-14a) — a person's round at a point waits for his body to face it (the AI's; an operator turns himself)
            if (obeyArc && BodyAim.HoldsFire(world, unit, point)) return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Turning;
            // ⭐ Air Ops slice 6a (AW-1, §7a) — the AI's fixed gun / rocket pod: only inside its nose cone (the operator points it himself)
            if (obeyArc && BodyAim.OutsideFixedCone(world, unit, CombatTkb.MountOf(world, firing, mountIndex), point))
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.OutOfArc;
            // ⭐ CE-1960 — the operator's round from a fixed mount goes along the bore when he aims outside its cone (never behind the nose)
            if (!obeyArc && firing == unit) point = BodyAim.IntoFixedCone(world, unit, CombatTkb.MountOf(world, firing, mountIndex), point);
            // ⭐ CE-4670 (VA-S5) — smoke dischargers (a self-protection mount) are no engagement: hold fire / the force level never hold them
            bool selfProtection = CombatTkb.MountOf(world, firing, mountIndex) is { } own && Fdp.Toolkit.Tkb.Domain.WeaponCategories.IsSelfProtection(own.Category);
            if (obeyRoe && !selfProtection && !AimAndFireExecutor.RoePermitsFire(world, unit)) return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldRoe;
            // ⭐ CE-3255 (BR-2) — a stunned man fires nothing at a point either (the AI's; an operator's own stun is his screen's, not this gate)
            if (obeyRoe && Effects.IsStunned(world, unit)) return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldStunned;
            if (obeyRoe && Fdp.Toolkit.Civilians.CustodyRules.IsRestrained(world, unit)) return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldRestrained;   // ⭐ CE-3256
            // ⭐ CE-2239 part 1 (CV-8, §5j FL-2) — the FORCE LEVEL, for a round at a point (no target ⇒ no self-defence lift); an operator decides himself
            if (obeyRoe && !selfProtection && !ForceLevels.Permits(world, unit, Entity.Null, ammo, CombatTkb.MountOf(world, firing, mountIndex)))
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldForceLevel;
            // ⭐ CE-3486 (flame F-9) — and the ROE's incendiary rule (an operator decides himself)
            if (obeyRoe && !ForceLevels.IncendiaryPermits(world, unit, ammo, CombatTkb.MountOf(world, firing, mountIndex)))
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldIncendiary;
            // ⭐ CE-3487 (flame FL-3 N-7) — nor a napalm bomb with a neutral person inside the ellipse it would lay at the point
            if (obeyRoe && LineOfFire.NeutralInNapalm(world, unit, CombatTkb.MountOf(world, firing, mountIndex), ammo, point))
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldNeutralOnLine;
            // ⭐ CE-3158 G3 — a DIRECT burst never flies through a friend (CE-321's rule, to a point); held like the aimed guard
            //   (Running, no round spent). An INDIRECT warhead (a mortar, a thrown grenade) arcs over them — exempt.
            //   ⭐ CE-3230 (H-5) — the warhead of the round that flies: the loaded one when there is one, else the mount's own
            var roundWarhead = ammo != 0 ? CombatTkb.WarheadOf(world, ammo) : CombatTkb.WarheadOf(world, CombatTkb.MountOf(world, firing, mountIndex));
            //   ⭐ R-11024 (user, 2026-12-02: "Player's shot should ignore friends in the line") — the AI's round only: an OPERATOR (obeyRoe false)
            //   fires where he aims, a friend under or before his crosshair included (DESIGN_Entity_Control §13.7; AW-23 handles what follows).
            if (obeyRoe && roundWarhead is not { Indirect: true }
                && LineOfFire.BlockedByFriendly(world, unit, point, HitModel.Sigma(world, firing, CombatTkb.MountOf(world, firing, mountIndex), HitModel.Now(world))))   // ⭐ CE-8308 — and its spread
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldFriendlyOnLine;
            // ⭐ AW-20 (R-2026) — the AI's direct round neither, while a NEUTRAL person is on the line or in the spread (an operator — obeyRoe
            //   false — decides himself, as for the neutral target, CE-2233)
            if (obeyRoe && CombatTkb.MountOf(world, firing, mountIndex) is var aimed && roundWarhead is not { Indirect: true }
                && (LineOfFire.BlockedByNeutral(world, unit, point, HitModel.Sigma(world, firing, aimed, HitModel.Now(world)))
                    || LineOfFire.NeutralInFlame(world, unit, mountIndex, aimed, ammo, point)))   // ⭐ CE-3486 (flame F-9) — a flame: its whole cone
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldNeutralOnLine;
            // ⭐ CE-2282 DA-L — the AI's round never ends inside a NoFire area of its chain (an operator — obeyRoe false — decides himself)
            if (obeyRoe && Fdp.Toolkit.Behavior.Components.EngagementAreas.IsNoFire(world, unit, point))
                return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldNoFireArea;
            // ⭐ CE-3136 P-5 (D9) — an empty magazine reloads (held, Running) instead of ending the burst
            if (!Magazine.Ready(weapon))
            {
                Magazine.StartIfEmpty(ref weapon);
                return BarrelHeat.IsOverheated(weapon) ? Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Overheated   // ⭐ CE-1358 (§5k)
                                                       : Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Reloading;
            }
            world.Bus.Publish(new WeaponFireIntent
            {
                Shooter = firing, Target = Entity.Null, WeaponIndex = mountIndex, AtPoint = true, TargetPoint = point,
                AmmoGuid = ammo,   // ⭐ CE-1079 — the loaded round (0 = the mount's own)
                Charge = charge, HighArc = highArc,   // ⭐ IF-1 (I3) — the brain's fire solution
                RaisedAt = (SimInstant)(raisedAt > 0d ? raisedAt : HitModel.Now(world)),   // ⭐ CE-2180 — when it was raised (a bomb: its cue's moment)
                FuzeSeconds = fuzeSeconds,   // ⭐ CE-3235 (PU-6) — a thrown-back live round's fuze left (0 = its own)
                BurnSeconds = burnSeconds,   // ⭐ CE-3236 (B-14, VC-7) — a thrown-back canister's burn left (0 = its own)
                OriginalShooter = originalShooter,   // ⭐ CE-4155 (SR-82) — a thrown-back round's first thrower (Null = a first throw)
                RequestId = ShotLedger.Ask(ref weapon),   // ⭐⭐ Q94 A-3 (R-3018) — asked; the muscle's answer spends it (CE-3136 P-5's magazine too)
                BodyStance = bodyStance,   // ⭐ CE-2326 — the point is a remembered body's feet (0 = a plain point)
                Human = human,   // ⭐ SD-S7 R-1 (D-193) — a rifle device's shot: no spread
            });
            weapon.CooldownSecondsRemaining = cooldownSeconds;
            return Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Firing;
        }

        private static void SayHeld(EntityRepository world, Entity unit, Vector3 point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason reason,
            in WeaponState weapon)
        {
            switch (reason)
            {
                case Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Cooldown:
                    Say(world, unit, point, reason, weapon.CooldownSecondsRemaining); break;
                case Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Reloading:
                    Say(world, unit, point, reason, weapon.ReloadSeconds - weapon.ReloadSecondsRemaining, weapon.ReloadSeconds); break;
                case Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Overheated:   // ⭐ CE-1358 — the heat, and the share it fires again at
                    Say(world, unit, point, reason, weapon.Heat, BarrelHeat.ResumeFraction); break;
                default:
                    Say(world, unit, point, reason); break;
            }
        }

        // ⭐ CE-3136 (T1) — the weapon row of the unit's ActionStatus (no target: a point).
        //   ⭐ WL-6 (DESIGN_Weapon_Layers W-13b) — and the weapon posture, aimed at the point.
        private static void Say(EntityRepository world, Entity unit, Vector3 point, Fdp.Toolkit.Behavior.Diagnostics.ActionReason reason,
            float progress = 0f, float needed = 0f)
        {
            Fdp.Toolkit.Behavior.Diagnostics.ActionStatusOf.Weapon(world, unit, CombatConstants.ActionIdFireAtPoint, reason,
                Entity.Null, progress, needed);
            WeaponPostureOf.Report(world, unit, reason, Entity.Null, point);
        }

        /// <summary>The entity holding mount <paramref name="index"/>'s <see cref="WeaponState"/>: the owner for mount 0, the mount
        /// child otherwise (<see cref="WeaponMountQuery"/>, as <see cref="AimAndFireExecutor"/> finds it).</summary>
        private static Entity MountEntity(EntityRepository world, Entity owner, int index) => WeaponMountQuery.MountEntity(world, owner, index);

        /// <summary>⭐ <c>CE-2278</c> — a mount thrown by hand (a grenade): it switches rounds as an indirect mount does.</summary>
        private static bool Thrown(Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount) => mount?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Grenade;
    }
}

namespace Fdp.Toolkit.Combat
{
    /// <summary>⭐ Stage 6 (<c>CE-1032</c>, W-8) — the params of the shared <see cref="FireAtPointNodes.FireAtPoint"/> node.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FireAtPointNodeParams
    {
        public Vector3 Point;
        public SimDuration CooldownSeconds;
        /// <summary>Rounds to fire; 0 = until the ammunition runs out.</summary>
        public int Rounds;
        public byte Mount;
        /// <summary>⭐ <c>CE-2326</c> (R-3030) — the point is a remembered body's FEET, seen in this stance (<c>StanceId + 1</c>): the muscle
        /// aims each round as at that body. 0 = a plain point. (Fits the padding after <see cref="Mount"/>: the layout is unchanged.)</summary>
        public byte BodyStance;
        [System.Text.Json.Serialization.JsonIgnore] public uint Started;
        /// <summary>⭐ Indirect fire IF-2 (FM-2, IF-C) — the arc a fire solution prefers (Auto: low when it clears, else high).</summary>
        public ArcPreference Arc;
        /// <summary>⭐ Indirect fire IF-2 (FM-4) — sim time (s) before which nothing leaves (time on target); 0 = now.</summary>
        public SimInstant FireAt;
        /// <summary>⭐ <c>CE-7025</c> — the round an indirect mount loads (<see cref="Executors.FireAtPointParams.RoundDefault"/> /
        /// <see cref="Executors.FireAtPointParams.RoundSmoke"/>).</summary>
        public byte Round;
    }

    /// <summary>
    /// ⭐⭐ Stage 6 (<c>CE-1032</c>, R-225 W-8) — <c>FireAtPoint</c>, a SHARED action node (<see cref="Fbt.Kernel.SharedAiActionAttribute"/>:
    /// BTree, HSM and Blueprint all reach it): starts <see cref="Executors.FireAtPointExecutor"/> on the unit's
    /// <see cref="WeaponChannel"/> and reports its answer once — the shape of the door nodes (<c>DoorNodes.OperateDoor</c>).
    /// </summary>
    public static class FireAtPointNodes
    {
        [Fbt.Kernel.SharedAiAction]
        public static unsafe NodeStatus FireAtPoint(ref FireAtPointNodeParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<WeaponChannel>(self)) return NodeStatus.Failure;
            ref var channel = ref world.GetComponentRW<WeaponChannel>(self);
            if (p.Started != 0 && channel.ActionInstanceId == p.Started && channel.ActiveAction == CombatConstants.ActionIdFireAtPoint)
            {
                if (channel.Status == NodeStatus.Running) return NodeStatus.Running;
                var done = channel.Status;   // the executor's answer — reported ONCE, then the node may run again
                p.Started = 0;
                channel.ActiveAction = 0;
                unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
                return done;
            }
            if (world.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(self))
                channel.BehaviorInstanceId = world.GetComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(self).InstanceId;
            unchecked { channel.ActionInstanceId++; if (channel.ActionInstanceId == 0) channel.ActionInstanceId = 1; }
            channel.ActiveAction = CombatConstants.ActionIdFireAtPoint;
            channel.Status = NodeStatus.Running;
            System.Runtime.CompilerServices.Unsafe.As<byte, Executors.FireAtPointParams>(ref channel.Params[0]) = new Executors.FireAtPointParams
            {
                Point = p.Point, CooldownSeconds = p.CooldownSeconds, Rounds = p.Rounds, Mount = p.Mount,
                Arc = p.Arc, FireAt = p.FireAt,   // ⭐ IF-2 (FM-2, FM-4)
                BodyStance = p.BodyStance,        // ⭐ CE-2326
                Round = p.Round,                  // ⭐ CE-7025
            };
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }
    }
}

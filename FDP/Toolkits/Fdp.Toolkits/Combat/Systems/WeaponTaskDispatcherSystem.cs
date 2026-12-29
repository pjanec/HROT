using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐ WL-2 (docs/DESIGN_Weapon_Layers.md §5c, W-1, W-3, W-8, W-11 / R-267) — <b>the weapon muscle.</b> For every turret part with a
    /// <see cref="WeaponTask"/>: <c>Idle</c> holds the pose; <c>Track</c> (and, until WL-3 fires, <c>Engage</c>) solves the aim with
    /// <see cref="BallisticAim"/> and slews the <see cref="TurretPose"/> toward it at the turret's TKB rates and inside its limits
    /// (<see cref="TurretSlew"/>), reporting <see cref="WeaponTaskStatus"/> — Slewing, OnTarget, or Failed (OutOfArc / NoTarget /
    /// NoTurret) — under the task's epoch.
    /// <para>⛔ No authority gate, by design (the <see cref="FireProcessingSystem"/> CE-198 rule): only the node composing the combat
    /// capability (<c>CombatModule</c> — the Muscle, or the editor as its one node) schedules this system.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class WeaponTaskDispatcherSystem : IEcsModuleSystem
    {
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo)
                throw new InvalidOperationException($"{nameof(WeaponTaskDispatcherSystem)} requires direct EntityRepository access.");
            if (!repo.IsComponentTypeRegistered<WeaponTask>() || !repo.IsComponentTypeRegistered<TurretPose>()) return;

            foreach (var part in repo.Query().With<WeaponTask>().With<TurretPose>().With<PartMetadata>().Build())
            {
                var task = repo.GetComponent<WeaponTask>(part);
                var report = Run(repo, part, task, deltaTime);
                Store(repo, part, report);
            }
        }

        private static WeaponTaskStatus Run(EntityRepository repo, Entity part, in WeaponTask task, float dt)
        {
            var status = new WeaponTaskStatus { Epoch = task.Epoch, RoundsFired = PreviousRounds(repo, part, task.Epoch) };
            // ⭐ WL-3 — the fire clock runs in every mode, so a Track → Engage switch finds it already drained.
            if (repo.IsComponentTypeRegistered<WeaponMuscleState>() && repo.HasComponent<WeaponMuscleState>(part))
            {
                ref var clock = ref repo.GetComponentRW<WeaponMuscleState>(part);
                if (clock.CooldownRemaining > 0f) clock.CooldownRemaining = System.MathF.Max(0f, clock.CooldownRemaining - dt);
            }
            if (task.Mode == WeaponTaskMode.Idle) return status;   // State None: the turret holds its pose

            var meta = repo.GetComponent<PartMetadata>(part);
            var hull = meta.ParentEntity;
            int index = TurretParts.IndexOf(meta.InstanceId);
            var turret = index >= 0 && repo.IsAlive(hull) && repo.HasComponent<SimTransform>(hull)
                ? CombatTkb.TurretOf(repo, hull, index) : null;
            if (turret == null) return Failed(status, WeaponTaskFailure.NoTurret);

            System.Numerics.Vector3 aim;
            float measured = 0f;
            if (task.AimMode == AimModes.Line)
            {
                // SD-S4c (D-181) - a sight LINE: the muscle ranges it (the SAME trace the laser rangefinder uses) and aims at the point at that range
                if (!LinePoint(repo, hull, task, out aim, out measured, out var sightHit)) return Failed(status, WeaponTaskFailure.NoTarget);
                // SD-S4d (D-174) - and names the body it met: the candidate a console's TRACK designates (a network id - the device never traces)
                if (!sightHit.IsNull) status.SightHit = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(repo, sightHit);
            }
            else if (task.Target.IsNull)
                aim = task.Point;
            else if (repo.IsAlive(task.Target) && repo.HasComponent<SimTransform>(task.Target))
            {
                aim = AimPoint.Middle(repo, task.Target, out _, out _);
                if (task.AimMode == AimModes.Led) aim = Led(repo, hull, task, aim);   // SD-S4c (D-175) - where it will be when the round arrives
            }
            else
                return Failed(status, WeaponTaskFailure.NoTarget);
            if (task.AimMode != AimModes.Middle)
            {
                status.AimPoint = Rounded(aim);   // the aim in use, 1 m - for the HUD only (D-175): the muscle writes it, nothing flows back to the weapon
                status.MeasuredRange = MathF.Round(measured);
            }

            var (azimuth, elevation) = BallisticAim.Solve(repo, hull, turret, CombatTkb.MountOf(repo, hull, task.MountIndex), aim,
                                                          task.Arc, unchecked((long)task.AmmoGuid));   // ⭐ ui handoff P2 — the laid gun
            if (!TurretSlew.InArc(turret, azimuth, elevation)) return Failed(status, WeaponTaskFailure.OutOfArc);

            ref var pose = ref repo.GetComponentRW<TurretPose>(part);
            pose = TurretSlew.Step(pose, azimuth, elevation, turret, dt);
            status.State = TurretSlew.OnTarget(pose, azimuth, elevation) ? WeaponTaskState.OnTarget : WeaponTaskState.Slewing;
            // ⭐⭐ CE-2635 (CE-13337) — EVERY tick, tracking or engaging: does the crest in front of the bore mask the target? Reported as the Reason beside
            //   a live State (not a failure), so the brain's lane run creeps on until the bore CLEARS and stops right there — hull down — while the
            //   gunner's lay runs from the first sight. 📐 ua-hill-attack: the commander sees over the ridge ~5 m before the gun can.
            if (!task.Target.IsNull && LineOfFire.CrestMasked(repo, hull, task.MountIndex, aim)) status.Reason = WeaponTaskFailure.Masked;
            if (task.Mode == WeaponTaskMode.Engage) Engage(repo, part, hull, task, ref status, task.AimMode == AimModes.Line ? aim : task.Point);
            return status;
        }

        /// <summary>⭐ CE-4143 — the shortest distance at which a barrel-direction point is placed ahead of the muzzle (metres).</summary>
        private const float MinAlongBarrelRange = 50f;

        /// <summary>
        /// ⭐ WL-3 (§5e, W-4, W-7) — on target, with a granted round left and the fire clock run down, the round leaves through the
        /// ordinary path (a <see cref="Fdp.Toolkit.Combat.Events.WeaponFireIntent"/> that <see cref="FireProcessingSystem"/> turns
        /// into a bullet), unless a friendly is on the line at that moment (<see cref="LineOfFire.BlockedByFriendly"/> — the ONE
        /// check, which the per-shot path calls too). All granted rounds fired ⇒ Done (the brain may grant more under the same epoch).
        /// </summary>
        private static void Engage(EntityRepository repo, Entity part, Entity hull, in WeaponTask task, ref WeaponTaskStatus status, Vector3 orderPoint)
        {
            // ⭐⭐ CE-4698 (found on ua-tank-ammo) — a hull OUT OF THE FIGHT (destroyed, knocked out, incapacitated) or whose gun is gone (a
            //   firepower kill) releases no more of its granted rounds: the brain stops, but the turret's task outlives it. 📐 The T-72, destroyed
            //   (Catastrophic) at 30.6 s, kept firing its granted rounds at 35.4 / 41.7 / 48.4 / 55.5 s and knocked the M1 out.
            if (!Injury.IsInTheFight(repo, hull) || Fdp.Toolkit.Physics.BodyParts.Wounds.Has(repo, hull, Fdp.Toolkit.Tkb.Domain.WoundEffect.Firepower)) return;
            if (status.RoundsFired >= task.RoundsGranted)
            {
                if (task.RoundsGranted > 0) status.State = WeaponTaskState.Done;
                return;
            }
            // ⭐ CE-4143 (§8r R-4) — a player's SIGHT shot (AlongBarrel) needs no on-target gate: the round leaves along the barrel as it
            //   points NOW (a fast sweep shows the gun lagging). A mount with no muzzle data keeps the gate.
            Vector3 point = orderPoint;   // SD-S4c - the order's point; for a sight LINE the point the muscle ranged
            bool along = false;
            if (task.AlongBarrel != 0 && Muzzle.TryOf(repo, hull, task.MountIndex, out var muzzle, out var forward))
            {
                point = muzzle + forward * MathF.Max(MinAlongBarrelRange, Vector3.Distance(muzzle, task.Point));
                along = true;
            }
            if ((!along && status.State != WeaponTaskState.OnTarget) || !repo.IsComponentTypeRegistered<WeaponMuscleState>()) return;
            if (!repo.HasComponent<WeaponMuscleState>(part)) repo.AddComponent(part, default(WeaponMuscleState));
            ref var clock = ref repo.GetComponentRW<WeaponMuscleState>(part);
            if (clock.CooldownRemaining > 0f) return;
            if (!task.Target.IsNull && LineOfFire.BlockedByFriendly(repo, hull, task.Target,
                    HitModel.Sigma(repo, hull, CombatTkb.MountOf(repo, hull, task.MountIndex), HitModel.Now(repo)))) return;   // ⭐ CE-8308 — and its spread
            // ⭐ AW-20 (R-2026; DESIGN_Civilians_And_Crowd_Control §5h) — nor while a NEUTRAL person is on the line or in the spread (the
            //   turret's direct rounds; an indirect warhead arcs over, as for the friendly check at a point)
            if (CombatTkb.WarheadOf(repo, unchecked((long)task.AmmoGuid)) is not { Indirect: true })
            {
                float sigma = HitModel.Sigma(repo, hull, CombatTkb.MountOf(repo, hull, task.MountIndex), HitModel.Now(repo));
                if (task.Target.IsNull ? LineOfFire.BlockedByNeutral(repo, hull, point, sigma)
                                       : LineOfFire.BlockedByNeutral(repo, hull, task.Target, sigma)) return;
            }

            // ⭐⭐ CE-13337 (R-4457) — nor into the CREST in front of the bore: the commander sees over the ridge before the gun can, and a round laid on the
            //   target from there meets the ground short of it (📐 ua-hill-attack: every round went into the crest). The muscle holds it and says why —
            //   the brain's run steps on to hull down. ⛔ Before: the task fired it and only the (untracked) refusal of FireProcessingSystem knew.
            if (status.Reason == WeaponTaskFailure.Masked)   // judged once this tick in Run (CE-2635)
            {
                status.State = WeaponTaskState.Failed;
                status.Reason = WeaponTaskFailure.Masked;
                return;
            }

            repo.Bus.Publish(new Fdp.Toolkit.Combat.Events.WeaponFireIntent
            {
                Shooter     = hull,
                Target      = task.Target,
                WeaponIndex = task.MountIndex,
                // ⭐ Already AT the muscle: never forwarded as a WeaponFireRequest (the only reader of this flag on a fire intent is
                //   WeaponFireIntentEgressTranslator), so a Brain+Muscle node cannot fire the round twice.
                IsRemote    = true,
                AtPoint     = task.Target.IsNull,
                AimMode     = task.AimMode,   // SD-S4c (D-175) - the round leads the target the way the pose does
                Device      = DeviceOf(repo, in task),   // SD-S4b (D-95) - the fire-control device this order fires for, resolved on THIS node
                DeviceSeq   = task.DeviceLaunchSeq,
                TargetPoint = point,
                AmmoGuid    = unchecked((long)task.AmmoGuid),   // ⭐ M8 — the round the weapon brain loaded
                RequestId   = TaskShotId(task.Epoch, status.RoundsFired),   // ⭐ CE-6514 — the round's identity across nodes (below)
            });
            // ⭐ CE-2323 (R-2063) — the turret's own gap per round (an automatic weapon's cyclic rate too), so two guns never stay in step
            clock.CooldownRemaining = FirePacing.Gap(task.CooldownSeconds, part, status.RoundsFired, task.Epoch);
            status.RoundsFired++;
            status.State = WeaponTaskState.Firing;
        }

        /// <summary>
        /// ⭐ <c>CE-6514</c> — the identity of a round a weapon TASK fires on the muscle (a console's burst, a turret's granted rounds): the top bit marks it MUSCLE-minted,
        /// then the task's epoch and the round's number in it. 📌 Measured on the split (`fc-debrief-c6`): these rounds carried request id 0, so on the brain — where the
        /// round is remote — <c>AimedShotSystem.OnFire</c> dropped every one as "no identity" and the console's debrief read 0 rounds. ⭐ Never a brain ask: those count up
        /// from 1 per mount (<c>ShotLedger.Ask</c>), so <c>ShotLedger.Answer</c> sees a top-bit id as "never asked" and changes nothing.
        /// </summary>
        public static uint TaskShotId(uint epoch, int round) => 0x8000_0000u | ((epoch & 0x7FFFu) << 16) | ((uint)round & 0xFFFFu);

        /// <summary>SD-S4c (D-175) - the turret's aim point led: <see cref="LeadAim.For"/> from the shot's origin, the same function the round uses at fire time.</summary>
        private static Vector3 Led(EntityRepository repo, Entity hull, in WeaponTask task, Vector3 middle)
        {
            var eye = ShotOrigin.Eye(repo, hull, out _);
            var origin = ShotOrigin.From(repo, hull, task.MountIndex, eye, middle, out _);
            float muzzle = repo.HasComponent<Fdp.Toolkit.Combat.Components.WeaponState>(hull) ? repo.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponState>(hull).MuzzleVelocity : 0f;
            return LeadAim.For(repo, hull, task.Target, task.MountIndex, unchecked((long)task.AmmoGuid), origin, middle, muzzle, task.AimMode);
        }

        /// <summary>A sight line that meets nothing within its reach aims at the horizon this far out (m) - a direct round only needs the direction.</summary>
        private const float LineMissRangeM = 1000f;

        [Fdp.Core.FrameScratch("per-thread scratch list the line-of-fire trace fills and the same call reads (the world query clears it into each trace)")]
        [ThreadStatic] private static List<Fdp.Toolkit.World.TraceCrossing>? s_crossings;

        /// <summary>
        /// SD-S4c (D-181) - a sight LINE ranged: from the sight's place (the weapon's fire-control device's published guide origin, else the weapon's eye) along
        /// <see cref="WeaponTask.Direction"/>; <see cref="WeaponTask.RangeM"/> 0 = the muscle MEASURES the range (the one <see cref="SightTrace"/> the laser uses - never the weapon's
        /// own carrier group), &gt; 0 = a held range. The point goes to the weapon as an operator point and <c>BallisticAim.Solve</c> lays it from the barrel's own pivot - so the offset
        /// between sight and barrel (parallax) is solved, not ignored. False when the order has no direction.
        /// </summary>
        private static bool LinePoint(EntityRepository repo, Entity hull, in WeaponTask task, out Vector3 point, out float range, out Entity hit)
        {
            point = default; range = 0f; hit = Entity.Null;
            if (task.Direction.LengthSquared() < 0.25f) return false;
            var dir = Vector3.Normalize(task.Direction);
            var origin = Fdp.Toolkit.Behavior.Devices.FireControls.GuideLine(repo, DeviceOf(repo, in task), out var from, out _)
                ? from : ShotOrigin.Eye(repo, hull, out _);
            var end = origin + dir * Fdp.Toolkit.Behavior.Devices.LaserSpots.MaxRangeM;
            var crossings = s_crossings ??= new List<Fdp.Toolkit.World.TraceCrossing>(32);
            // the line is always traced: a held range keeps the aim point where it was held, but TRACK still needs to know what the cross is on (SD-S4d)
            bool met = Fdp.Toolkit.Behavior.Devices.SightTrace.Trace(repo, Fdp.Toolkit.World.WorldQuery.Of(repo), hull, origin, end, crossings, out float t, out var body, out _);
            if (met) hit = body;
            if (task.RangeM > 0f) { range = task.RangeM; point = origin + dir * range; return true; }
            if (met)
            {
                range = t * Fdp.Toolkit.Behavior.Devices.LaserSpots.MaxRangeM;
                point = origin + dir * range;
            }
            else point = origin + dir * LineMissRangeM;   // nothing met: range stays 0 (the HUD's "no return")
            return true;
        }

        /// <summary>SD-S4b (D-95) - the fire-control device an operator order names (its network id), as this node knows it; null for an AI order. The muscle never searches for a device: it has no brain-side index.</summary>
        private static Entity DeviceOf(EntityRepository repo, in WeaponTask task)
            => task.DeviceNetworkId == 0 ? Entity.Null : new Fdp.Toolkit.Replication.EntityRef(task.DeviceNetworkId).Resolve(repo);

        private static Vector3 Rounded(Vector3 v) => new(MathF.Round(v.X), MathF.Round(v.Y), MathF.Round(v.Z));
        private static WeaponTaskStatus Failed(WeaponTaskStatus status, WeaponTaskFailure reason)
        {
            status.State = WeaponTaskState.Failed;
            status.Reason = reason;
            return status;
        }

        /// <summary>Rounds already fired under this epoch (a new epoch starts from 0).</summary>
        private static ushort PreviousRounds(EntityRepository repo, Entity part, uint epoch)
            => repo.IsComponentTypeRegistered<WeaponTaskStatus>() && repo.HasComponent<WeaponTaskStatus>(part)
               && repo.GetComponent<WeaponTaskStatus>(part).Epoch == epoch
                ? repo.GetComponent<WeaponTaskStatus>(part).RoundsFired : (ushort)0;

        /// <summary>Writes the report when it changed; adds the component on first use.</summary>
        private static void Store(EntityRepository repo, Entity part, WeaponTaskStatus report)
        {
            if (!repo.IsComponentTypeRegistered<WeaponTaskStatus>()) return;
            if (!repo.HasComponent<WeaponTaskStatus>(part)) { repo.AddComponent(part, report); return; }
            ref var current = ref repo.GetComponentRW<WeaponTaskStatus>(part);
            if (!current.Equals(report)) current = report;
        }
    }
}

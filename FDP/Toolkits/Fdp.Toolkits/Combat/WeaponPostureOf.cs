using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ WL-6 (docs/DESIGN_Weapon_Layers.md W-13b, R-272) — the ONE write path into <see cref="WeaponPosture"/>. The weapon brain's
    /// executors <see cref="Report"/> at the points they already decide "aiming / firing / holding" (beside their status row); the
    /// dispatcher calls <see cref="Idle"/> for a unit with no running weapon action, which lowers Aimed to Ready at once and Ready to
    /// AtEase after <see cref="LowerAfterSeconds"/>. A no-op where the unit or the world has none.
    /// </summary>
    public static class WeaponPostureOf
    {
        /// <summary>How long a unit keeps its weapon Ready after its last weapon action before carrying it at ease.</summary>
        public const float LowerAfterSeconds = 5f;

        /// <summary>The posture a weapon-brain status means; null = it says nothing about the weapon (None, Moving).</summary>
        public static WeaponPostureKind? For(ActionReason reason) => reason switch
        {
            ActionReason.Aiming or ActionReason.Firing or ActionReason.Cooldown or ActionReason.BlindFire
                or ActionReason.HoldFriendlyOnLine or ActionReason.HoldRoe or ActionReason.Slewing or ActionReason.Guiding
                or ActionReason.Turning   // ⭐ CE-3195 — held while the body turns, still aimed (the gait turns him toward it)
                or ActionReason.HoldNeutralOnLine   // ⭐ AW-20 — still aimed, waiting for a civilian to clear the line
                or ActionReason.Overheated   // ⭐ CE-1358 (§5k) — still aimed, waiting for the barrel to cool
                or ActionReason.AwaitingRelease   // ⭐ Air Ops slice 4 — a bomb on the run-in, waiting for its cue
                or ActionReason.AwaitingFireTime  // ⭐ IF-1 — laid, waiting for the time on target
                => WeaponPostureKind.Aimed,
            ActionReason.HoldNotSeen or ActionReason.Reloading or ActionReason.Throwing or ActionReason.OutOfArc
                or ActionReason.Done or ActionReason.Failed or ActionReason.OutOfAmmo
                or ActionReason.TooClose or ActionReason.HoldMoving   // ⭐ M4 / D-L — held, weapon ready
                or ActionReason.NotControlled or ActionReason.NoGunner or ActionReason.NotDeployed   // ⭐ WS-3 — the weapon system holds
                or ActionReason.OutOfRange or ActionReason.Masked   // ⭐ IF-1 — no fire solution
                or ActionReason.WrongDomain   // ⭐ CE-2187 — a SAM held at a truck: the weapon stays ready
                or ActionReason.HoldNeutral   // ⭐ CE-2233 — a civilian: the weapon stays ready, never fired
                or ActionReason.HoldSurrender // ⭐ CV-13a — hands up: covered, ready, never fired
                or ActionReason.HoldForceLevel // ⭐ CE-2239 — the ROE caps the force: covered, ready, never fired
                or ActionReason.HoldIncendiary // ⭐ CE-3486 — the ROE forbids a flame: covered, ready, never fired
                or ActionReason.HoldConduct   // ⭐ CE-2238 part 4 — an unarmed civilian: covered, ready, never fired
                or ActionReason.HoldWarn      // ⭐ CE-2239 part 3 — warned, covered, ready, never fired
                or ActionReason.HoldStunned   // ⭐ CE-3255 (BR-2) — stunned: the weapon stays ready, never fired
                or ActionReason.HoldRestrained // ⭐ CE-3256 (BR-4) — hands tied: never fired
                or ActionReason.HoldNoFireArea // ⭐ CE-2282 (DA-L) — a NoFire area: covered, ready, never fired
                => WeaponPostureKind.Ready,
            _ => null,
        };

        /// <summary>The weapon brain reports <paramref name="reason"/> about <paramref name="target"/> (or <paramref name="point"/>).</summary>
        public static void Report(EntityRepository world, Entity unit, ActionReason reason, Entity target, Vector3 point = default)
        {
            if (For(reason) is not { } kind || !world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit))
                return;
            // ⛔ CE-2538 — REMOVED the same day: on a rush an Aimed report was turned to Ready. A man whose fire is HELD is Ready already (HoldMoving);
            //   so the line only touched a man ALLOWED to fire on the move (alone, the assault, close quarters) — and Ready means the gait never turns
            //   his body to the target, so his aim waited on "Turning" for ever and he never fired (📐 bc-room-clear: the insurgents lived).
            ref var p = ref world.GetComponentRW<WeaponPosture>(unit);
            p.Kind = kind;
            p.Target = target;
            p.Point = target.IsNull ? point : default;
            p.IdleSeconds = 0f;
            if (kind == WeaponPostureKind.Aimed) AimedAtTheForces(world, unit, target);
        }

        /// <summary>
        /// ⭐ <c>CE-2238</c> part 4 (AW-16, CO-1; docs/DESIGN_Civilians_And_Crowd_Control.md §5h.7) — AIMING at the forces is the hostile act
        /// (drawing is not): a unit that is not a combatant (a civilian, a neutral — <see cref="Armament.IsCombatant"/>) whose weapon goes
        /// Aimed at a forces person (Friend, a combatant) commits a LETHAL act, once — his side flips (B-16). Here, in the one writer of an
        /// aimed posture, so every behaviour that aims commits it the same way.
        /// </summary>
        private static void AimedAtTheForces(EntityRepository world, Entity unit, Entity target)
        {
            if (target.IsNull || !world.IsAlive(target) || !world.IsComponentTypeRegistered<EntityInfo>() || !world.HasComponent<EntityInfo>(target)
                || world.GetComponentRO<EntityInfo>(target).ForceId != ForceId.Friend || !Armament.IsCombatant(world, target)) return;
            // ⭐⭐ CE-13391 — a fighter is judged by his status, except by the POLICE: a gangster who aimed at an officer did a lethal act, and they need not wait until he aims again.
            //   📐 s6-armed-response: the team could fire only in the moments he had his sights on somebody; four officers fell for one gangster
            if (Armament.IsCombatant(world, unit) && !Armament.IsSecurityForce(world, target)
                || Fdp.Toolkit.Civilians.HostileActs.Of(world, unit) == Fdp.Toolkit.Civilians.HostileActKind.Lethal) return;
            Fdp.Toolkit.Civilians.HostileActs.Commit(world, unit, Fdp.Toolkit.Civilians.HostileActKind.Lethal);
        }

        /// <summary>
        /// ⭐ Initial state S2 (📄 docs/UX/DESIGN_Initial_State.md §3, R-4137) — an AUTHORED posture (the <c>Weapon.Posture</c> attribute, on the brain's
        /// node): the kind, the idle clock restarted so the brain does not lower it at once. ⛔ Not a hostile act (an author sets the start, the
        /// brain's own aim commits one through <see cref="Report"/>). Aiming keeps the authored target / point.
        /// </summary>
        public static void Author(EntityRepository world, Entity unit, WeaponPostureKind kind)
        {
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit)) return;
            ref var p = ref world.GetComponentRW<WeaponPosture>(unit);
            p.Kind = kind;
            p.IdleSeconds = 0f;
        }

        /// <summary>⭐ S2 — the authored aim POINT, one axis (0 x · 1 y · 2 z, world metres): aims at a point, not a unit.</summary>
        public static void AuthorAimPoint(ref WeaponPosture p, int axis, float value)
        {
            if (axis < 0 || axis > 2) return;
            var pt = p.Point;
            if (axis == 0) pt.X = value; else if (axis == 1) pt.Y = value; else pt.Z = value;
            p.Point = pt;
            p.Target = Entity.Null;
        }

        /// <summary>⭐ S2 — the authored aim TARGET (a unit): aims at it, not at a point. <see cref="Entity.Null"/> clears it.</summary>
        public static void AuthorAimTarget(EntityRepository world, Entity unit, Entity target)
        {
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit) || target == unit) return;
            ref var p = ref world.GetComponentRW<WeaponPosture>(unit);
            p.Target = target;
            if (!target.IsNull) p.Point = default;
        }

        /// <summary>⭐ ui handoff P4 (W-13e) — the weapon brain names the mount it fires with this frame (written only when it changes).</summary>
        public static void SetActiveMount(EntityRepository world, Entity unit, int mountIndex)
        {
            if (mountIndex < 0 || mountIndex > byte.MaxValue || !world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit))
                return;
            if (world.GetComponentRO<WeaponPosture>(unit).ActiveMount == (byte)mountIndex) return;
            world.GetComponentRW<WeaponPosture>(unit).ActiveMount = (byte)mountIndex;
        }

        /// <summary>
        /// ⭐ <c>CE-3195</c> (W-14b) — where an AIMED <paramref name="unit"/> points (world metres): its target's chest (1 m above its
        /// position) or its aim point. False when it is not Aimed or aims at nothing it can place. The ONE reading of the posture's aim,
        /// shared by the drawn twist (<c>EntityBodyLayer3D</c>), the person gait (<c>CarKinematicsSystem</c>) and the Stride motor.
        /// </summary>
        public static bool TryAimPoint(EntityRepository world, Entity unit, out Vector3 at)
        {
            at = default;
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit)) return false;
            ref readonly var posture = ref world.GetComponentRO<WeaponPosture>(unit);
            if (posture.Kind != WeaponPostureKind.Aimed) return false;
            if (!posture.Target.IsNull && world.IsAlive(posture.Target) && world.HasComponent<SimTransform>(posture.Target))
            {
                at = world.GetComponentRO<SimTransform>(posture.Target).Position + new Vector3(0f, 0f, 1.0f);
                return true;
            }
            if (posture.Target.IsNull && posture.Point != Vector3.Zero) { at = posture.Point; return true; }
            return false;
        }

        /// <summary>⭐ CE-2583 — how near a heard enemy must be for an idle man to turn his weapon on it (m).</summary>
        public const float HeardCloseMetres = 8f;
        /// <summary>⭐ CE-2583 — how recently it must have been heard (s): he turns on what he hears NOW, not on a memory.</summary>
        public const float HeardCloseSeconds = 1f;
        /// <summary>⭐ CE-2583 — how sure the estimate must be (its radius, m): a close footstep (2 m) or the room alert, never a far guess.</summary>
        public const float HeardCloseRadius = 3f;

        /// <summary>
        /// ⭐⭐ <c>CE-2583</c> (RESUME_Sixth_Sense_Room_Alert §4; user <c>2026-12-15</c>: "enemy entering the room is quite high priority") — a man with
        /// NO weapon action and no fight of his own (<see cref="Fighting"/>) who HEARS an enemy close and clearly (an anonymous contact within <see cref="HeardCloseMetres"/>, heard within
        /// <see cref="HeardCloseSeconds"/>, radius ≤ <see cref="HeardCloseRadius"/>, ⛔ not heard through an opening — that point is the way in, not
        /// the man, D-8 — ⛔ not a burst) raises his weapon AIMED at it, so his body turns to face it (<see cref="TryAimPoint"/>, the gait). Here, in
        /// the weapon brain's idle step, so every behaviour gets it and none can forget it. 📐 tut-1-house-duel: the defender heard the attacker at the
        /// stair foot 3 m below (radius 0.7 m) and stood at his window with his weapon at ease until shot. Returns true when it aimed.
        /// </summary>
        public static unsafe bool FaceHeard(EntityRepository world, Entity unit)
        {
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit)) return false;
            // ⭐⭐ CE-13358 (Trench Fighting §9.3a) — ⛔ TRENCH ONLY (user, 2026-12-30): a man holding a TRENCH fighting position turns on a man who lands
            //   within BesideMetres EVEN IN A FIGHT (the man behind him beats the one in front), and aims at the corner an enemy will come round
            //   (TrenchAlert's round-a-corner contact) out to its reach. Anyone else — every man in a building — runs exactly the rule above.
            // ⭐⭐ CE-13491 (CE-13472's rule, for the weapon) — a POLICEMAN who knows of no enemy does not aim at the people he hears round him. 📐 s6-stolen-car-searched: the man he had just taken out of the car
            //   fell beside him, unseen for a moment, and he put his pistol on the noise
            if (Armament.IsSecurityForce(world, unit) && !KnowsAnEnemy(world, unit)) return false;
            bool trench = InTrenchPosition(world, unit);
            Vector3 at;
            if (!(trench && HeardBeside(world, unit, out at)) && (Fighting(world, unit) || !HeardClose(world, unit, out at, trench))) return false;
            ref var p = ref world.GetComponentRW<WeaponPosture>(unit);
            p.Kind = WeaponPostureKind.Aimed;
            p.Target = Entity.Null;
            p.Point = at + new Vector3(0f, 0f, 1.0f);   // his chest, as TryAimPoint aims at a unit
            p.IdleSeconds = 0f;
            return true;
        }

        /// <summary>⭐ CE-2583 — is <paramref name="unit"/> already in a fight: an IDENTIFIED enemy in his memory that is still his engagement
        /// (<see cref="Fdp.Toolkit.Perception.ThreatFreshness.IsEngaged"/> — held over a peek cycle)? Then his own fight drives the weapon, not a
        /// sound. 📐 pc-defend-house: Red window men between peeks turned to Blue heard below and fired fewer rounds.</summary>
        public static unsafe bool Fighting(EntityRepository world, Entity unit)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(unit)) return false;
            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(unit);
            for (int i = 0; i < mem.Count; i++)
            {
                if (Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in mem, i)) continue;
                var him = new Entity((ulong)mem.EntityIds[i]);
                if (Fdp.Toolkit.Perception.ThreatFreshness.IsEngaged(world, unit, in mem, i)
                    && !Fdp.Toolkit.Perception.ThreatDanger.IsOutOfTheFight(world, him)
                    && !Fdp.Toolkit.Perception.ThreatDanger.IsNeutralFor(world, unit, him)) return true;
            }
            return false;
        }

        /// <summary>⭐ CE-13358 — within this (m) a man in a trench turns on a clearly heard man even while he fights (TrenchAlert's B).</summary>
        public const float BesideMetres = 4f;

        /// <summary>⭐ CE-13358 — <paramref name="unit"/> holds a TRENCH fighting position (the replicated <see cref="Fdp.Toolkit.Terrain.FightingPositionOccupant"/>).</summary>
        public static bool InTrenchPosition(EntityRepository world, Entity unit)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>() && world.HasComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(unit)
               && world.GetComponentRO<Fdp.Toolkit.Terrain.FightingPositionOccupant>(unit).Kind == Fdp.Toolkit.Terrain.FightingPositionKind.Trench;

        /// <summary>⭐ CE-13358 — a clear, fresh, STRAIGHT heard contact within <see cref="BesideMetres"/> (the man who landed beside him).</summary>
        public static bool HeardBeside(EntityRepository world, Entity unit, out Vector3 at)
            => Nearest(world, unit, BesideMetres, aroundCorners: 0f, out at);

        /// <summary>⭐ CE-2583 — the nearest clear, close, fresh heard contact of <paramref name="unit"/> (<see cref="FaceHeard"/>'s test).</summary>
        public static bool HeardClose(EntityRepository world, Entity unit, out Vector3 at) => HeardClose(world, unit, out at, trench: false);

        /// <summary>⭐ CE-13358 — the same; <paramref name="trench"/> (he holds a trench position) also takes a contact heard ROUND A CORNER out to
        /// <see cref="Fdp.Toolkit.Perception.Sensors.TrenchAlert.ReachMetres"/>: the corner an enemy will come round (TrenchAlert's A).</summary>
        public static bool HeardClose(EntityRepository world, Entity unit, out Vector3 at, bool trench)
            => Nearest(world, unit, HeardCloseMetres, trench ? Fdp.Toolkit.Perception.Sensors.TrenchAlert.ReachMetres : 0f, out at);

        /// <summary>He remembers a man in the fight who is not neutral. No allocation.</summary>
        private static unsafe bool KnowsAnEnemy(EntityRepository world, Entity unit)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>() || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(unit)) return false;
            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(unit);
            for (int i = 0; i < mem.Count; i++)
            {
                if (Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in mem, i)) continue;
                var e = new Entity((ulong)mem.EntityIds[i]);
                if (Injury.IsInTheFight(world, e) && !Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(world, e)) return true;
            }
            return false;
        }

        private static unsafe bool Nearest(EntityRepository world, Entity unit, float straightMetres, float aroundCorners, out Vector3 at)
        {
            at = default;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.TargetMemory>()
                || !world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(unit) || !world.HasComponent<SimTransform>(unit)) return false;
            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(unit);
            var me = world.GetComponentRO<SimTransform>(unit).Position;
            uint now = Fdp.Toolkit.Perception.PerceptionClock.Now(world);
            double spf = 1.0 / 60.0;
            if (world.HasSingleton<GlobalTime>())
            {
                var t = world.GetSingleton<GlobalTime>();
                if (t.FrameNumber > 0 && t.TotalTime > 0) spf = t.TotalTime / t.FrameNumber;
            }
            float best = float.MaxValue;
            int found = -1;
            for (int i = 0; i < mem.Count; i++)
            {
                bool viaCorner = Fdp.Toolkit.Perception.Components.TargetMemory.IsHeardThroughAnOpening(in mem, i);
                if (!Fdp.Toolkit.Perception.Components.TargetMemory.IsAnonymous(in mem, i)
                    || (viaCorner && aroundCorners <= 0f)
                    || Fdp.Toolkit.Perception.Components.TargetMemory.IsBurst(in mem, i)
                    || mem.Radius[i] > HeardCloseRadius) continue;
                uint seen = mem.LastSeenTick[i];
                if (seen < now && (now - seen) * spf > HeardCloseSeconds) continue;
                var pos = new Vector3(mem.PositionsX[i], mem.PositionsY[i], mem.PositionsZ[i]);
                float d2 = Vector3.DistanceSquared(pos, me);
                float reach = viaCorner ? aroundCorners : straightMetres;
                if (d2 > reach * reach || d2 > best) continue;
                best = d2; found = i; at = pos;
            }
            return found >= 0;
        }

        /// <summary><paramref name="unit"/> runs no weapon action this frame (<paramref name="dt"/> seconds).</summary>
        public static void Idle(EntityRepository world, Entity unit, float dt)
        {
            if (!world.IsComponentTypeRegistered<WeaponPosture>() || !world.HasComponent<WeaponPosture>(unit)) return;
            ref var p = ref world.GetComponentRW<WeaponPosture>(unit);
            if (p.Kind == WeaponPostureKind.AtEase) return;
            p.IdleSeconds += dt;
            if (p.Kind == WeaponPostureKind.Aimed) p.Kind = WeaponPostureKind.Ready;
            if (p.IdleSeconds >= LowerAfterSeconds) { p.Kind = WeaponPostureKind.AtEase; p.Target = Entity.Null; p.Point = default; }
        }
    }
}

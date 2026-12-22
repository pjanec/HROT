using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>AQ85</c> (R-216) — WHETHER A ROUND HITS: a deterministic aim deflection at spawn. The bullet's direction is rotated by
    /// <c>θ = σ · d(k)</c> (σ = <see cref="Sigma"/>, d(k) a fixed golden-ratio sequence over the shooter's shot count) and the
    /// EXISTING physics decides the hit, the near miss and the bystander. No dice: the same scenario gives the same hits every run.
    /// <para>⭐ ONE function family for the shot (<c>FireProcessingSystem</c>) and the AI's estimate (<see cref="HitChance"/> in
    /// <c>WeaponEffectivenessVsTarget</c>) — the R-212 A1 shape, beside <see cref="ArmorModel"/>.</para>
    /// 📄 docs/blueprints/Architect_Question_85_Hit_Chance.md §3 A–F.
    /// </summary>
    public static class HitModel
    {
        /// <summary>Above this speed (m/s) the shooter is MOVING: σ × <see cref="MovingFactor"/>.</summary>
        public const float MovingSpeed = 0.5f;
        public const float MovingFactor = 2f;
        /// <summary>For this long after a hit or near miss the shooter is SUPPRESSED: σ × <see cref="UnderFireFactor"/>.</summary>
        public const double UnderFireSeconds = 5.0;
        public const float UnderFireFactor = 2f;
        /// <summary>⭐ CE-2566 (R-2171, user 2026-12-14: <i>"They fire with extreme precision … like if they were snipers"</i>) — prone steadies the
        /// rifle, but in a fight the shooter's breathing, haste and fear dominate: × 0.7 (⛔ was 0.5); crouched × 0.85 (⛔ was 0.75) so it stays
        /// between prone and standing.</summary>
        public const float ProneFactor = 0.7f;
        public const float CrouchedFactor = 0.85f;
        /// <summary>The target circle the AI assumes when the target has no collider (a soldier, m).</summary>
        public const float DefaultTargetRadius = 0.3f;

        private const double GoldenFraction = 0.6180339887498949;

        /// <summary>True when <paramref name="unit"/> moves faster than <see cref="MovingSpeed"/> — the one test both the spread
        /// (× <see cref="MovingFactor"/>) and the fire-on-the-move gate (D-L) read.</summary>
        public static bool IsMoving(EntityRepository repo, Entity unit)
            => repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(unit)
               && repo.GetComponentRO<SimVelocity>(unit).Linear.Length() > MovingSpeed;

        /// <summary>
        /// σ (radians, the half-width of a uniform spread) of <paramref name="shooter"/> firing <paramref name="mount"/>: the mount's
        /// <see cref="WeaponMountDto.DispersionMils"/> (0 = exact aim ⇒ 0) × 2 moving × 2 under fire × stance (prone 0.5, crouched 0.75)
        /// × a wounded arm × ⭐ the shooter's proficiency (<c>CE-3259</c>, DA-2 — 1.0 at Regular and with none).
        /// ⭐ The stance is the LOGICAL one — the brain's <see cref="StanceIntent.TargetStance"/>, applied the tick it is ordered
        /// (DESIGN_Building_Interiors.md §3f); no stance component ⇒ standing. Range is NOT a factor (it comes from geometry).
        /// </summary>
        public static float Sigma(EntityRepository repo, Entity shooter, WeaponMountDto? mount, double now)
        {
            float mils = mount?.DispersionMils ?? 0f;
            if (mils <= 0f) return 0f;
            float sigma = mils / 1000f;

            var body = BodyOf(repo, shooter);   // ⭐ WS-3 — a station / carried weapon system shakes with its carrier
            if (IsMoving(repo, body) && !MadeToFireOnTheMove(mount))
                sigma *= MovingFactor;
            if (repo.HasComponent<UnderFire>(body) && now - repo.GetComponentRO<UnderFire>(body).LastTime < UnderFireSeconds)
                sigma *= UnderFireFactor;
            sigma *= StanceFactor(LogicalStance(repo, body));
            sigma *= Fdp.Toolkit.Physics.BodyParts.Wounds.AimFactor(repo, body);   // ⭐ CE-3210 (HL-7) — a wounded arm aims worse
            // ⭐ CE-3259 (BR-6, DA-2) — the shooter's PROFICIENCY: Untrained 2.5 … Regular 1.0 (bit-identical) … Elite 0.65. Read on the node
            //   resolving the shot (the muscle) — CombatProficiency is replicated (dtCombatProficiency), so the authored value reaches it
            sigma *= Fdp.Toolkit.Behavior.Components.ProficiencyOf.SpreadFactor(repo, body);
            return sigma;
        }

        /// <summary>
        /// ⭐ <c>CE-2597</c> (user, `2026-12-21`: <i>"remove the moving-factor doubling for the rocket pod"</i>) — a ROCKET mount marked to fire
        /// on the move (<see cref="CombatTkb.FiresOnTheMove"/>: an aircraft's pod) is made to be fired from a moving carrier: its rated spread
        /// already IS its spread in flight, so <see cref="MovingFactor"/> (a man firing as he walks) is not applied. 📐 The Apache's Hydra pod
        /// (10 mils) fired at 20 because the helicopter was moving.
        /// </summary>
        public static bool MadeToFireOnTheMove(WeaponMountDto? mount)
            => mount != null && mount.Category == WeaponCategory.Rocket && CombatTkb.FiresOnTheMove(mount);

        /// <summary>
        /// ⭐ Weapon systems WS-3 (DESIGN_Weapon_Systems §6) — the body a round's spread is judged on: for a WEAPON SYSTEM aboard a host (an
        /// M2 in a pickup's station, a Javelin on a soldier) its host — the pickup moves and is fired at, the soldier kneels — and the
        /// shooter itself otherwise. The weapon entity fires the round; its carrier's motion, fire and stance shake it.
        /// </summary>
        public static Entity BodyOf(EntityRepository repo, Entity shooter)
        {
            if (!Items.IsMountable(repo, shooter) || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()
                || !repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(shooter)) return shooter;
            var host = repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(shooter).VehicleEntity;
            return repo.IsAlive(host) ? host : shooter;
        }

        /// <summary>The stance factor on σ.</summary>
        public static float StanceFactor(StanceId stance) => stance switch
        {
            StanceId.Prone    => ProneFactor,
            StanceId.Crouched => CrouchedFactor,
            _                 => 1f,
        };

        /// <summary>The unit's LOGICAL stance: what its brain ordered (<see cref="StanceIntent"/>); standing when none.</summary>
        public static StanceId LogicalStance(EntityRepository repo, Entity e) => Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of(repo, e);

        /// <summary><c>d(k) = 2·frac(k·φ⁻¹) − 1</c> ∈ [−1, 1): a low-discrepancy sequence, so any run of shots covers the spread evenly.</summary>
        public static float Sequence(uint k)
        {
            double f = (k * GoldenFraction) % 1.0;
            return (float)(2.0 * f - 1.0);
        }

        /// <summary>⭐ Indirect fire IF-1 (I4, IF-F) — the SECOND stream for an arc round's range error: <c>2·frac(k·(√2 − 1)) − 1</c>, a
        /// Weyl sequence on another irrational, so azimuth (<see cref="Sequence"/>) and range spread independently over a 2-D pattern —
        /// still no random source, still the same on every run.</summary>
        public static float RangeSequence(uint k)
        {
            double f = (k * RangeFraction) % 1.0;
            return (float)(2.0 * f - 1.0);
        }

        private const double RangeFraction = 0.41421356237309515;   // √2 − 1

        /// <summary>The deflection angle (radians) of the shooter's <paramref name="ordinal"/>-th shot.</summary>
        public static float Deflection(float sigma, uint ordinal) => sigma <= 0f ? 0f : sigma * Sequence(ordinal);

        /// <summary><paramref name="direction"/> turned by <paramref name="angle"/> radians about the vertical (hits are 2-D circles).</summary>
        public static Vector3 Rotate(Vector3 direction, float angle)
        {
            if (angle == 0f) return direction;
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            return new Vector3(direction.X * c - direction.Y * s, direction.X * s + direction.Y * c, direction.Z);
        }

        /// <summary>
        /// The chance a round hits a circle of <paramref name="radius"/> at <paramref name="range"/> for a uniform spread of half-width
        /// <paramref name="sigma"/>: <c>clamp(atan(r / range) / σ, 0, 1)</c>; σ = 0 ⇒ 1 (exact aim, today's behaviour).
        /// </summary>
        public static float HitChance(float sigma, float range, float radius)
        {
            if (sigma <= 0f) return 1f;
            if (range <= radius) return 1f;
            return Math.Clamp(MathF.Atan(radius / range) / sigma, 0f, 1f);
        }

        // ── ⭐⭐ CE-2436 AU-7 (A-10; R-2110) — fire at a target in the AIR, and the shotgun's pellets ─────────────────────────────

        /// <summary>A target in the air moving this fast (m/s) widens the aim error by one more × (1 + speed / this): a 30 m/s drone ⇒ × 4.</summary>
        public const float AirSpeedPerFactor = 10f;

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 (R-2110) — the aim error's factor on a target in the AIR: <c>1 + speed / </c><see cref="AirSpeedPerFactor"/>
        /// (a hovering drone 1, a 30 m/s one 4 — tracking a small, fast target is the hard part, not killing it); 1 for a ground target.
        /// The speed is the target's as this node knows it (<see cref="Fdp.Toolkit.Replication.ReplicatedMotion"/>).
        /// </summary>
        public static float AirFactor(EntityRepository repo, Entity target)
        {
            if (target.IsNull || !repo.IsAlive(target) || !Fdp.Toolkit.Motion.Locomotions.InAir(repo, target)) return 1f;
            if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(repo, target, out _, out var v)) return 1f;
            return 1f + v.Length() / AirSpeedPerFactor;
        }

        /// <summary><paramref name="direction"/> pitched by <paramref name="angle"/> radians up (positive) or down, about the horizontal axis
        /// across it — the second axis of a 2-D spread (a target in the air, a pellet pattern). Straight up / down ⇒ unchanged.</summary>
        public static Vector3 Pitch(Vector3 direction, float angle)
        {
            float length = direction.Length();
            if (angle == 0f || length <= 0f) return direction;
            var d = direction / length;   // a velocity keeps its speed
            var up = Vector3.UnitZ - d * Vector3.Dot(d, Vector3.UnitZ);
            if (up.LengthSquared() < 1e-8f) return direction;
            up = Vector3.Normalize(up);
            return (d * MathF.Cos(angle) + up * MathF.Sin(angle)) * length;
        }

        /// <summary>A pellet's place in the pattern, two streams: pellet <paramref name="i"/> of shot <paramref name="ordinal"/> of
        /// <paramref name="pellets"/> ⇒ (azimuth, elevation) in [−1, 1)². Deterministic, as every round.</summary>
        public static (float Az, float El) PelletOffset(uint ordinal, int pellets, int i)
        {
            uint k = ordinal * (uint)pellets + (uint)i + 1u;
            return (Sequence(k), RangeSequence(k));
        }

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 — the chance ONE SHOT hits a circle of <paramref name="radius"/> at <paramref name="range"/>: the aim error σ
        /// (in both axes when <paramref name="air"/>, else across only, as <see cref="HitChance"/>), and for a shotgun
        /// (<paramref name="pellets"/> &gt; 1) its pattern of half-width <paramref name="patternMils"/> around the aim — the aim must fall
        /// within the pattern, and the pellets landing on the circle are N × its share of the pattern. Beyond <paramref name="pelletRange"/>
        /// a pellet is spent ⇒ 0. One round at a ground target = <see cref="HitChance"/>, unchanged.
        /// </summary>
        public static float ShotHitChance(float sigma, float range, float radius, bool air, int pellets, float patternMils, float pelletRange)
        {
            if (pellets <= 1)
            {
                float one = HitChance(sigma, range, radius);
                return air ? one * one : one;
            }
            if (pelletRange > 0f && range > pelletRange) return 0f;
            float pattern = MathF.Max(patternMils, 0.1f) / 1000f;
            float a = range <= radius ? MathF.PI * 0.5f : MathF.Atan(radius / range);
            float caught = sigma <= 0f ? 1f : Math.Clamp((pattern + a) / sigma, 0f, 1f);   // the aim falls where the pattern still covers the target
            if (air) caught *= caught;
            float share = MathF.PI * a * a / (4f * pattern * pattern);                      // the target's share of the 2-D pattern
            float onTarget = pellets * MathF.Min(share, 1f);
            return caught * (1f - MathF.Exp(-onTarget));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4584</c> (AQ101 §R C, R-4227) — <b>the ONE near miss</b>: <paramref name="unit"/> is being fired at, close by — it gets a
        /// <see cref="Events.NearMissEvent"/> (which the brain's <c>NearMissSensingSystem</c> turns into <c>SensorChange.NearMiss</c>, here or across
        /// the DDS <c>NearMiss</c> topic on a split cluster) and is stamped <see cref="UnderFire"/> (its aim spoiled). Both callers use it: a round
        /// passing (<c>BallisticsSystem</c>) and a shell bursting within 2 × its injury radius (<c>AreaEffectSystem</c>). ⛔ Never a copy of these
        /// two calls. <paramref name="at"/> is the closest point of the fire to the unit; <paramref name="origin"/> where it was fired from, when
        /// known (no shooter identity — a man under fire knows where from, not by whom).
        /// </summary>
        public static void NearMiss(EntityRepository repo, Fdp.Interfaces.IEntityCommandBuffer cmd, Entity unit, Vector3 at, Vector3? origin)
        {
            cmd.PublishEvent(new Events.NearMissEvent
            {
                Unit = unit, X = at.X, Y = at.Y, Z = at.Z,
                OriginX = origin?.X ?? 0f, OriginY = origin?.Y ?? 0f, OriginZ = origin?.Z ?? 0f, HasOrigin = origin.HasValue,
            });
            StampUnderFire(repo, unit, Now(repo));   // ⭐ AQ85 E — a near miss suppresses (spoils its aim)
        }

        /// <summary>⭐ E — stamps <see cref="UnderFire"/> on <paramref name="unit"/> at <paramref name="now"/> (no-op when unregistered).</summary>
        public static void StampUnderFire(EntityRepository repo, Entity unit, double now)
        {
            if (!repo.IsComponentTypeRegistered<UnderFire>() || !repo.IsAlive(unit)) return;
            if (repo.HasComponent<UnderFire>(unit)) repo.GetComponentRW<UnderFire>(unit).LastTime = (SimInstant)now;
            else repo.AddComponent(unit, new UnderFire { LastTime = (SimInstant)now });
        }

        /// <summary>
        /// The shooter's next shot ordinal k = 1, 2, 3 … (k = 0 would be d = −1, the very edge of the spread, for every unit's first
        /// round). 1 every time when the component is unregistered.
        /// </summary>
        public static uint NextOrdinal(EntityRepository repo, Entity shooter)
        {
            if (!repo.IsComponentTypeRegistered<ShotOrdinal>()) return 1u;
            if (!repo.HasComponent<ShotOrdinal>(shooter)) { // N-11 (CE-4473) — added with its final value: inside the brains' parallel phase an add is deferred
                repo.AddComponent(shooter, new ShotOrdinal { Count = 1 }); return 1u; }
            ref var o = ref repo.GetComponentRW<ShotOrdinal>(shooter);
            return ++o.Count;
        }

        /// <summary>The sim time (s) of <paramref name="repo"/>, 0 without a clock.</summary>
        public static double Now(EntityRepository repo)
            => repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
    }
}

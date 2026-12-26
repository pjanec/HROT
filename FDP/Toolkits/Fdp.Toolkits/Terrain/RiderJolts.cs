using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3763</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5o) — THE CARRY MEETS THE WORLD: a man STANDING on a moving frame is knocked down when
    /// the frame stops hard (③ its <c>VehicleState.Accel</c> ≤ −<see cref="HardStopMs2"/>; crouched at −<see cref="CrouchedHardStopMs2"/>) or when a world solid is where his
    /// head is (① a low bridge: <see cref="TerrainWorld.SegmentBlocked"/> from his chest to the top of his head, the world only — never his own frame). Lying or seated, never.
    /// <para>⭐ It adds NO owner: it PUBLISHES the ordinary knock-down (<see cref="DamageAssessedEvent"/>, as <c>FrameContacts.Crush</c>, <c>VehicleImpactSystem</c> and
    /// <c>Melee</c> do), which the man's Health owner applies (<c>HealthApplicationSystem</c> → <c>EffectState.KnockedDownUntil</c>). Down, he lies on the deck — under the
    /// bridge — and a man down at a low rail over water goes over it (CE-16001, unchanged).</para>
    /// <para>⭐ Called by <see cref="CarrySystem"/> (serial) for the bodies it places. Once per jolt: a man already down, or jolted less than <see cref="KnockdownSeconds"/> ago
    /// (the event lands a frame later), is left alone. ⚠ Boats carry no <c>Accel</c> (the naval mover does not write it) ⇒ no hard-stop jolt on a boat yet.</para>
    /// </summary>
    public sealed class RiderJolts
    {
        /// <summary>The braking (m/s²) that throws a STANDING rider off his feet — 0.4 g, hard braking (ordinary braking is ~2–3).</summary>
        public const float HardStopMs2 = 4f;
        /// <summary>The braking (m/s²) that throws a CROUCHED rider (lower, braced).</summary>
        public const float CrouchedHardStopMs2 = 8f;
        /// <summary>A standing man's chest and the top of his head over his feet (m): what a low bridge strikes.</summary>
        public const float ChestM = 1.0f, HeadM = 1.75f;
        /// <summary>How long a jolt keeps him down (s), and the share of his Health a low bridge's blow costs.</summary>
        public const float KnockdownSeconds = 1.5f, StrikeFraction = 0.05f;

        private readonly Dictionary<int, double> _lastJolt = new();

        /// <summary>Riders knocked down by a hard stop / struck by a low bridge (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Stopped { get; private set; }
        [field: Fdp.Core.WorldDerived("diagnostic counter")]
        public long Struck { get; private set; }

        /// <summary>⭐ Checks one man just placed at <paramref name="feet"/> on <paramref name="frame"/>; true when it published a knock-down. 0 B in the steady state.</summary>
        public bool Check(EntityRepository repo, TerrainWorld? world, Entity man, Entity frame, Vector3 feet, double now)
        {
            if (!repo.HasComponent<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man)) return false;
            var stance = repo.GetComponentRO<global::Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).CurrentStance;
            bool standing = stance == Fdp.Toolkit.Tkb.Domain.StanceId.Standing, crouched = stance == Fdp.Toolkit.Tkb.Domain.StanceId.Crouched;
            if (!standing && !crouched) return false;
            if (repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.HasComponent<IsEmbarkedTag>(man)) return false;   // seated: the seat holds him
            if (!repo.Bus.IsRegistered<DamageAssessedEvent>()) return false;
            if (repo.IsComponentTypeRegistered<EffectState>() && Effects.IsKnockedDown(repo, man)) return false;
            if (_lastJolt.TryGetValue(man.Index, out double last) && now - last < KnockdownSeconds) return false;

            // ① a low bridge: something solid of the WORLD between his chest and the top of his head
            if (standing && world != null && world.SegmentBlocked(feet + new Vector3(0f, 0f, ChestM), feet + new Vector3(0f, 0f, HeadM)))
            {
                float max = repo.HasComponent<Health>(man) ? MathF.Max(1f, repo.GetComponentRO<Health>(man).Max) : 0f;
                Publish(repo, man, frame, StrikeFraction * max, HitEffect.Impact, now);
                Struck++;
                return true;
            }
            // ③ a hard stop
            if (repo.HasComponent<global::CarKinem.Core.VehicleState>(frame)
                && repo.GetComponentRO<global::CarKinem.Core.VehicleState>(frame).Accel <= -(standing ? HardStopMs2 : CrouchedHardStopMs2))
            {
                Publish(repo, man, frame, 0f, HitEffect.Push, now);
                Stopped++;
                return true;
            }
            return false;
        }

        private void Publish(EntityRepository repo, Entity man, Entity frame, float damage, HitEffect effect, double now)
        {
            _lastJolt[man.Index] = now;
            repo.Bus.Publish(new DamageAssessedEvent
            {
                HitEntity = man, TotalDamage = damage, Effect = effect, EffectSeconds = (SimDuration)KnockdownSeconds, Source = frame,
            });
        }
    }
}

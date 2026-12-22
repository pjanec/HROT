using System;
using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3195</c> (R-3003, docs/DESIGN_Weapon_Layers.md W-14a) — the FIRE ARC of a person: an aimed round leaves only while what it
    /// is aimed at lies within <see cref="CarKinem.Controllers.HumanGait.MaxAimTwist"/> of his heading (a snap shot up to the twist);
    /// beyond it the weapon brain holds the round (<c>ActionReason.Turning</c>, which keeps the posture Aimed) and the Muscle's gait turns
    /// him (W-14b). 📌 Before it a soldier walking away from his target kept shooting at it — behind his own back.
    /// <para>Not held: a non-person (a vehicle's fixed gun; a turret has its own arc, W-8), an embarked passenger (he sits at the
    /// vehicle's heading — the gait does not turn him), and a unit with no transform. The operator's fire never asks (M-2: he turns the
    /// body himself).</para>
    /// </summary>
    public static class BodyAim
    {
        /// <summary>How far (rad, 0..π, horizontal) <paramref name="at"/> lies off <paramref name="unit"/>'s heading; 0 when it has no transform
        /// or the point is under him.</summary>
        public static float OffBody(EntityRepository world, Entity unit, Vector3 at)
        {
            if (!world.HasComponent<SimTransform>(unit)) return 0f;
            ref readonly var tf = ref world.GetComponentRO<SimTransform>(unit);
            var to = new Vector2(at.X - tf.Position.X, at.Y - tf.Position.Y);
            if (to.LengthSquared() < 0.01f) return 0f;
            var fwd3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var fwd = new Vector2(fwd3.X, fwd3.Y);
            if (fwd.LengthSquared() < 1e-6f) return 0f;
            return MathF.Abs(global::CarKinem.Controllers.HumanGait.SignedAngle(Vector2.Normalize(fwd), to));
        }

        /// <summary>True when <paramref name="shooter"/> is a person who must turn before an aimed round at <paramref name="at"/> may
        /// leave (W-14a).</summary>
        public static bool HoldsFire(EntityRepository world, Entity shooter, Vector3 at)
            => Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(world, shooter)
               && !(world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()
                    && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(shooter))
               && OffBody(world, shooter, at) > global::CarKinem.Controllers.HumanGait.MaxAimTwist;

        /// <summary>
        /// ⭐ Air Ops slice 6a (AW-1; docs/designs/air-attack/DESIGN_Air_Operations.md §7a) — true when <paramref name="mount"/> is a FIXED
        /// mount with a nose cone (<see cref="Fdp.Toolkit.Tkb.Domain.WeaponMountDto.FixedConeDeg"/> &gt; 0, no turret) and
        /// <paramref name="at"/> lies outside it: more than the cone off <paramref name="unit"/>'s 3-D forward (its pitch included — a plane
        /// dives its gun onto the target) — ⭐ CE-2597: off its <see cref="Bore"/>, the forward turned down by the mount's <c>BoreDownDeg</c>.
        /// False with no cone, a turret, no transform, or the point at the body.
        /// </summary>
        public static bool OutsideFixedCone(EntityRepository world, Entity unit, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, Vector3 at)
        {
            if (mount == null || mount.FixedConeDeg <= 0f || mount.TurretIndex >= 0 || !world.HasComponent<SimTransform>(unit)) return false;
            ref readonly var tf = ref world.GetComponentRO<SimTransform>(unit);
            var to = at - tf.Position;
            if (to.LengthSquared() < 0.01f) return false;
            float cos = Vector3.Dot(Bore(tf.Rotation, mount), Vector3.Normalize(to));
            return cos < MathF.Cos(mount.FixedConeDeg * MathF.PI / 180f);
        }

        /// <summary>
        /// ⭐ <c>CE-2597</c> — the line a FIXED mount points along (unit): the body's 3-D nose turned DOWN by
        /// <see cref="Fdp.Toolkit.Tkb.Domain.WeaponMountDto.BoreDownDeg"/> in the body's own vertical plane (a helicopter's rocket pylons). 0 ⇒ the nose.
        /// </summary>
        public static Vector3 Bore(Quaternion bodyRotation, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount)
        {
            float down = (mount?.BoreDownDeg ?? 0f) * MathF.PI / 180f;
            var local = down == 0f ? Vector3.UnitX : new Vector3(MathF.Cos(down), 0f, -MathF.Sin(down));
            return Vector3.Normalize(Vector3.Transform(local, bodyRotation));
        }

        /// <summary>
        /// ⭐ <c>CE-1960</c> — where an OPERATOR's round from a fixed mount (a fighter's gun, a rocket pod) goes when his aim point lies outside its nose cone
        /// (<see cref="OutsideFixedCone"/>): along the bore (<paramref name="unit"/>'s 3-D forward) at the aim's distance — a fixed gun cannot fire anywhere
        /// else. Inside the cone, or with no cone, the point is unchanged. 🔒 User, 2026-11-17: "the tracers and the fire is directed behind the aircraft".
        /// 📐 Reproduced: possessed Viper (ac-guns-drone), aim 800 m behind ⇒ every round left the nose toward the tail.
        /// </summary>
        public static Vector3 IntoFixedCone(EntityRepository world, Entity unit, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount, Vector3 at)
        {
            if (!OutsideFixedCone(world, unit, mount, at)) return at;
            ref readonly var tf = ref world.GetComponentRO<SimTransform>(unit);
            return tf.Position + Bore(tf.Rotation, mount) * MathF.Max(1f, Vector3.Distance(at, tf.Position));   // ⭐ CE-2597 — along the bore, which may point below the nose
        }

        /// <summary>The point an aimed round at <paramref name="target"/> flies to, for <see cref="HoldsFire"/>: its position; false when
        /// it has none (then nothing is held).</summary>
        public static bool TargetPoint(EntityRepository world, Entity target, out Vector3 at)
        {
            at = default;
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)) return false;
            at = world.GetComponentRO<SimTransform>(target).Position;
            return true;
        }
    }
}

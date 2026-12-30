using System;
using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-14006</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R3, §13) — THE ONE marker that puts
    /// <see cref="Aboard"/> on a body standing on a moving building's floor, and takes it off when it is not.
    /// <para>⭐ Lifted out of <c>CarKinematicsSystem.MarkAboard</c> (<c>CE-3607</c> C3) so the AIR step can mark an aircraft parked on a
    /// carrier's flight deck with the SAME code rather than a second copy (ruling 9: one implementation per concept). ⛔ Before, nothing in
    /// the air path wrote <see cref="Aboard"/> at all — only the walk / drive step and the put-down systems did — so a UH-60 on the carrier's
    /// deck stayed at its world point while the ship sailed out from under it (<c>CE-3819</c>).</para>
    /// <para>⚠ <paramref name="restsAt"/> is THE POINT THE BODY RESTS ON, not the body's position. A man's feet are his position; an
    /// aircraft's reference point sits on its gear — a UH-60's is 1.75 m above the deck — and the frame floor tolerance is 5 cm
    /// (<c>CarKinematicsSystem.AboardFloorTolerance</c>, "the floor tolerance of a man's step"), so probing at an aircraft's own position
    /// would never find the deck under it. ⛔ Widening the tolerance instead would make a man aboard a deck he stands well above.</para>
    /// <para>⚠ <paramref name="frames"/> null (or no frame under <paramref name="restsAt"/>) REMOVES the component: the caller passes null
    /// for a body that is airborne, so taking off un-boards it by the same call.</para>
    /// <para>⭐ A carrier never boards itself: <see cref="TerrainWorld.FloorFrameAt"/> skips the frame whose entity is
    /// <c>TerrainWorld.Asker</c> (<c>CE-3753</c> H-5), which the callers already set around their step (<c>CE-13162</c>).</para>
    /// <para>⭐ Writes only the body's OWN entity, so it is legal in a per-entity parallel phase; the structural add / remove goes through
    /// <paramref name="ctx"/>'s command buffer when the caller has one, and straight to the world when it does not.</para>
    /// </summary>
    public static class AboardMarking
    {
        /// <summary>⭐ CE-3763 ② (R-4446) — a frame moving faster than this (m/s) gives a PERSON who steps off it its speed (<see cref="FrameMomentum"/>), fading over
        /// <see cref="MomentumFadeSeconds"/>; faster than <see cref="KnocksDownAboveMs"/> he lands knocked down.</summary>
        public const float KeepsSpeedAboveMs = 0.5f, KnocksDownAboveMs = 3f, MomentumFadeSeconds = 1f, KnockdownSeconds = 1.5f;

        /// <summary>⭐ CE-3763 ② — the frame's speed (its pose in the snapshot — no read of the frame's own components) carried by a person who leaves it. Writes only his OWN
        /// entity (added with its value through the batch's buffer); the knock-down is a follow-up on the ordinary knock-down event.</summary>
        private static void KeepTheSpeed(EntityRepository repo, Entity entity, FramePoses? frames, Fdp.Core.Jobs.BatchContext? ctx)
        {
            if (frames == null || !repo.IsComponentTypeRegistered<FrameMomentum>()) return;
            if (!repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>() || !repo.HasComponent<global::CarKinem.Core.VehicleParams>(entity)
                || repo.GetComponentRO<global::CarKinem.Core.VehicleParams>(entity).Class != global::CarKinem.Core.VehicleClass.Pedestrian) return;   // a person
            var frame = repo.GetComponentRO<Aboard>(entity).Frame.Resolve(repo);
            Vector3 v = default;
            bool found = false;
            for (int k = 0; k < frames.Count; k++) if (frames[k].Entity == frame) { v = frames[k].Velocity; found = true; break; }
            var flat = new Vector2(v.X, v.Y);
            if (!found || flat.Length() <= KeepsSpeedAboveMs) return;
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : repo.SimulationTime;
            var m = new FrameMomentum { Velocity = flat, Until = (SimInstant)(now + MomentumFadeSeconds) };
            if (repo.HasComponent<FrameMomentum>(entity)) repo.GetComponentRW<FrameMomentum>(entity) = m;
            else if (ctx is { } c) c.Commands.AddComponent(entity, in m);
            else repo.AddComponent(entity, m);
            if (flat.Length() > KnocksDownAboveMs)
            {
                if (ctx is { } c2) c2.Later(KnockDownLater.Instance, entity, 0, (long)frame.PackedValue);
                else KnockDownLater.Instance.Apply(repo, entity, 0, (long)frame.PackedValue);
            }
        }

        /// <summary>⭐ CE-3763 ② ④ — a man off a frame faster than <see cref="KnocksDownAboveMs"/> lands knocked down: the ordinary knock-down event (his Health owner applies it).</summary>
        private sealed class KnockDownLater : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly KnockDownLater Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
            {
                if (!repo.IsAlive(e) || !repo.Bus.IsRegistered<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) return;
                repo.Bus.Publish(new Fdp.Toolkit.Combat.Events.DamageAssessedEvent
                {
                    HitEntity = e, TotalDamage = 0f, Effect = Fdp.Toolkit.Combat.HitEffect.Push, EffectSeconds = (SimDuration)KnockdownSeconds,
                    Source = new Entity((ulong)arg),
                });
            }
        }

        /// <summary>A move this small in one tick (m; rad) is rounding, not a step (0.1 mm at 60 Hz is 6 mm/s).</summary>
        private const float StillM = 0.0001f, StillRad = 0.00002f;

        /// <param name="anchorAt">
        /// ⭐⭐ <c>CE-3819</c> (aero, 2026-12-30; unreal-ig's NOTE — a carrier jet sent with a ~100 m/s VERTICAL velocity) — WHERE THE BODY IS,
        /// when that is not where it RESTS. ⛔ They are the same for a man or a car, whose reference point is on the floor, and that stays the
        /// default. ⭐ They are NOT the same for an aircraft: its reference point sits on its GEAR, 1.75 m above the deck (the rule this file's
        /// own caller states), so anchoring it at the floor made <see cref="CarrySystem"/> put it back down 1.75 m every frame while its own
        /// model seated it on its gear — and <c>StepVelocity</c> turned that fight into a vertical velocity of 1.75 ÷ dt (≈105 m/s at 60 Hz).
        /// ⚠ The FLOOR TEST still uses <paramref name="restsAt"/>: an aircraft probed at its own height is 1.75 m off a 5 cm tolerance and
        /// would never be found aboard at all.
        /// </param>
        public static void Mark(EntityRepository repo, Entity entity, FramePoses? frames, Vector3 restsAt, float yaw, float tolerance,
                                Fdp.Core.Jobs.BatchContext? ctx = null, Vector3? anchorAt = null)
        {
            var anchor = anchorAt ?? restsAt;
            int i = frames == null ? -1 : TerrainWorld.FloorFrameAt(frames, restsAt, tolerance);
            bool has = repo.HasComponent<Aboard>(entity);
            if (i < 0)
            {
                if (!has) return;
                KeepTheSpeed(repo, entity, frames, ctx);   // ⭐ CE-3763 ② — he steps off a moving frame with its speed
                if (ctx is { } c0) c0.Commands.RemoveComponent<Aboard>(entity); else repo.RemoveComponent<Aboard>(entity);
                return;
            }
            ref readonly var f = ref frames![i];
            float local = MathF.IEEERemainder(yaw - f.Yaw, 2f * MathF.PI);
            var value = new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, f.Entity), Local = f.ToLocal(anchor), LocalYaw = local };
            if (has)
            {
                // ⭐⭐ CE-5123 (Vehicles_With_Decks §5n) — WHO DID NOT MOVE HIMSELF KEEPS HIS PLACE: the carry put him at frame × Local, so reading Local back from that rounded world position adds a rounding
                //   error every tick. 📐 nv-ferry-jeep-round-trip: a parked jeep crept 7 cm on the ferry's deck in two minutes. Within the rounding (a few float steps of the coordinates) ⇒ nothing to write
                var was = repo.GetComponentRO<Aboard>(entity);
                float noise = MathF.Max(StillM, 4f * 1.2e-7f * (MathF.Abs(anchor.X) + MathF.Abs(anchor.Y)));
                bool still = was.Frame == value.Frame && Vector3.DistanceSquared(was.Local, value.Local) <= noise * noise;
                bool faces = still && MathF.Abs(MathF.IEEERemainder(local - was.LocalYaw, 2f * MathF.PI)) <= StillRad;
                if (faces) return;
                if (still) value.Local = was.Local;
                repo.SetComponent(entity, value);
            }
            else if (ctx is { } c) c.Commands.AddComponent(entity, in value);
            else repo.AddComponent(entity, value);
        }
    }
}

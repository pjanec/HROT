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
        public static void Mark(EntityRepository repo, Entity entity, FramePoses? frames, Vector3 restsAt, float yaw, float tolerance,
                                Fdp.Core.Jobs.BatchContext? ctx = null)
        {
            int i = frames == null ? -1 : TerrainWorld.FloorFrameAt(frames, restsAt, tolerance);
            bool has = repo.HasComponent<Aboard>(entity);
            if (i < 0)
            {
                if (!has) return;
                if (ctx is { } c0) c0.Commands.RemoveComponent<Aboard>(entity); else repo.RemoveComponent<Aboard>(entity);
                return;
            }
            ref readonly var f = ref frames![i];
            float local = MathF.IEEERemainder(yaw - f.Yaw, 2f * MathF.PI);
            var value = new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, f.Entity), Local = f.ToLocal(restsAt), LocalYaw = local };
            if (has) repo.SetComponent(entity, value);
            else if (ctx is { } c) c.Commands.AddComponent(entity, in value);
            else repo.AddComponent(entity, value);
        }
    }
}

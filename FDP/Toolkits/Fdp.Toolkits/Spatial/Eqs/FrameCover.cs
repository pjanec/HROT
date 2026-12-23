using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-3627</c> (C9; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.12; 🔒 user: <i>"looking from cover inside a moving platform is only
    /// okay as a last resort if there is no other cover around"</i>) — the cover points of the MOVING buildings near a query: each template's points
    /// (<see cref="FramePieces.Cover"/>) placed by this view's pose of the frame, read live like a standing vehicle's (CE-3142). A man ABOARD the frame is offered
    /// them as normal cover; anybody else only while the frame STANDS (<see cref="VehicleCover.StandingSpeed"/>), and then as a last resort
    /// (<see cref="LastResortPenalty"/>). ⛔ No allocation in the steady state; reads only this view.
    /// </summary>
    public static class FrameCover
    {
        /// <summary>Taken off the score of a frame point offered to a man not aboard it: more than the whole spread of a static point's scores
        /// (quality 1 + distance 1 + height 0.5 + hidden 3 + path 1), so a static or vehicle point in reach always wins.</summary>
        public const float LastResortPenalty = 10f;

        /// <summary>The frame <paramref name="man"/> is aboard (walking in it, or seated in it), else <see cref="Entity.Null"/>.</summary>
        public static Entity FrameOf(EntityRepository repo, Entity man)
        {
            if (man.IsNull || !repo.IsAlive(man)) return Entity.Null;
            var frame = Fdp.Toolkit.Behavior.VehicleCabins.StandsIn(repo, man);
            if (!frame.IsNull) return frame;
            return repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man)
                ? repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(man).VehicleEntity : Entity.Null;
        }

        /// <summary>
        /// ⭐ <c>CE-3627</c> — the frame point under the world answer <paramref name="world"/> that was right <paramref name="ageSeconds"/> ago, in <paramref name="frame"/>'s
        /// own coordinates: the point is moved on with the frame before it is taken into it (the answer is a world one; the frame has sailed since).
        /// </summary>
        public static Vector3 ToLocal(EntityRepository repo, Entity frame, Vector3 world, float ageSeconds)
        {
            var t = repo.GetComponentRO<SimTransform>(frame);
            var velocity = Fdp.Toolkit.Replication.ReplicatedMotion.Of(repo, frame, out _, out var v) ? v : Vector3.Zero;
            Quaternion r = t.Rotation;
            var q = r.LengthSquared() > 1e-12f ? Quaternion.Normalize(r) : Quaternion.Identity;
            return Vector3.Transform(world + velocity * Math.Clamp(ageSeconds, 0f, 1f) - t.Position.AsVector3, Quaternion.Conjugate(q));
        }

        /// <summary>Appends to <paramref name="into"/> the frame points of <paramref name="kind"/> within <paramref name="radius"/> (plan) of
        /// <paramref name="center"/> that <paramref name="self"/> may be offered: in the world's coordinates, each with its frame's <see cref="CoverPoint.FrameId"/>.
        /// Returns the network id of the frame he is aboard (0: none — a returned point with another id is a last resort).</summary>
        public static int Append(EntityRepository repo, Entity self, Vector2 center, float radius, CoverKind kind, List<CoverPoint> into)
        {
            if (!repo.IsComponentTypeRegistered<FramedBuilding>() || !repo.HasSingletonManaged<TerrainWorld>()
                || repo.GetSingletonManaged<TerrainWorld>() is not { } world || DoorStates.Of(repo, world).Frames is not { Count: > 0 } frames) return 0;
            var own = FrameOf(repo, self);
            int ownId = 0;
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                bool aboard = f.Entity == own;
                int id = repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity)
                    ? (int)repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Entity).Value : -1;
                if (aboard) ownId = id;
                if (f.Pieces == null || f.Pieces.Cover.Length == 0) continue;
                if (center.X < f.WorldMin.X - radius || center.X > f.WorldMax.X + radius || center.Y < f.WorldMin.Y - radius || center.Y > f.WorldMax.Y + radius) continue;
                if (!aboard && Fdp.Toolkit.Motion.Locomotions.SpeedOf(repo, f.Entity) >= VehicleCover.StandingSpeed) continue;   // ⛔ a moving frame is nobody else's cover
                var cover = f.Pieces.Cover;
                for (int k = 0; k < cover.Length; k++)
                {
                    if (cover[k].Kind != kind) continue;
                    var at = f.ToWorld(new Vector3(cover[k].PositionX, cover[k].PositionY, cover[k].PositionZ));
                    if (Vector2.DistanceSquared(center, new Vector2(at.X, at.Y)) > radius * radius) continue;
                    var dir = Vector3.Transform(new Vector3(cover[k].DirectionX, cover[k].DirectionY, 0f), f.Rotation);
                    var flat = new Vector2(dir.X, dir.Y);
                    flat = flat.LengthSquared() > 1e-8f ? Vector2.Normalize(flat) : new Vector2(cover[k].DirectionX, cover[k].DirectionY);
                    var p = cover[k];
                    p.PositionX = at.X; p.PositionY = at.Y; p.PositionZ = at.Z; p.DirectionX = flat.X; p.DirectionY = flat.Y; p.FrameId = id;
                    into.Add(p);
                }
            }
            return ownId;
        }
    }
}

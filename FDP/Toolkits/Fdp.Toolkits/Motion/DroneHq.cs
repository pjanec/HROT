using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ <c>CE-13027</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.2 slice ②) — the drone HQ this drone belongs to (a drone team post, later a launcher —
    /// §14.10): the station its radio links to when no device flies it. Authored in a scenario today; set by the strike group's creation later (CE-13088). Unmanaged, recorded.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [DataPolicy(DataPolicy.Default)]   // world state: recorded, saved (authored in a scenario — its design, CE-13027) — K-11
    [ComponentId(GlobalComponentIds.DroneHqLink)]
    public struct DroneHqLink
    {
        public EntityLink Hq;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13027</c> (§12.2) — THE drone-HQ rules, pure: where a drone's link ends (<see cref="StationOf"/> — the device flying it, else its HQ) and whether an HQ stands.
    /// One station rule for the trainee's drone and an AI drone (both through <see cref="RadioLinkSystem"/>, CE-13077). Loops only, no allocation.
    /// </summary>
    public static class DroneHqs
    {
        /// <summary>The HQ <paramref name="drone"/> names on this node, or <see cref="Entity.Null"/>.</summary>
        public static Entity HqOf(EntityRepository w, Entity drone)
            => !drone.IsNull && w.IsComponentTypeRegistered<DroneHqLink>() && w.HasComponent<DroneHqLink>(drone)
                ? w.GetComponentRO<DroneHqLink>(drone).Hq.Ref.Resolve(w) : Entity.Null;

        /// <summary>Does <paramref name="hq"/> still stand (alive, and not destroyed: no health, or health above 0)?</summary>
        public static bool Stands(EntityRepository w, Entity hq)
            => !hq.IsNull && w.IsAlive(hq)
               && !(w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(hq)
                    && w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(hq).Current <= 0f);

        /// <summary>
        /// ⭐ The ONE station rule: the device flying <paramref name="drone"/> this frame (<see cref="ControlledBy"/>; its radio where the device is, none while it is off),
        /// else its HQ while it stands (its position). <c>Station</c> is the device or the HQ (null: none); <c>At</c> null ⇒ no link end.
        /// </summary>
        /// <summary>⭐ <c>CE-13027</c> — an HQ named by <paramref name="drone"/> but not (yet) on this node — a load still arriving — is UNKNOWN, not gone: no link is written for it
        /// (📐 front-team-post: lost on the first frame); an HQ this node knew and lost (removed) IS gone (<c>NetworkIdResolver.IsKnownDeadAnchor</c>, the gizmo anchors'
        /// distinction). ⭐ CE-13077 — moved here from the retired brain <c>DroneLinkSystem</c> for the radio model (<see cref="RadioLinkSystem"/>).</summary>
        public static bool HqUnresolved(EntityRepository repo, Entity drone)
        {
            if (!repo.IsComponentTypeRegistered<DroneHqLink>() || !repo.HasComponent<DroneHqLink>(drone)) return false;
            int nid = repo.GetComponentRO<DroneHqLink>(drone).Hq.Ref.NetworkId;
            return nid != 0 && HqOf(repo, drone).IsNull && !Fdp.Toolkit.Replication.Services.NetworkIdResolver.IsKnownDeadAnchor(repo, nid);
        }

        /// <summary>
        /// ⭐ <c>CE-13088</c> (§12.2 slice ③, moved here from CE-13027; DroneHqDto.RepairSeconds) — may <paramref name="hq"/> launch now? It stands, and it is not damaged —
        /// or it was first damaged at least <c>RepairSeconds</c> ago (the injury state's own time, <c>Health.StateSince</c>: a later hit does not restart it). A type with no
        /// <see cref="Fdp.Toolkit.Tkb.Domain.DroneHqDto"/> (a launcher truck) launches while it stands.
        /// </summary>
        public static bool CanLaunch(EntityRepository w, Entity hq, double now, Fdp.Toolkit.Tkb.Domain.DroneHqDto? type)
        {
            if (!Stands(w, hq) || Dives.DepthOf(w, hq) > 1f) return false;   // ⭐ CE-19048 — nothing leaves a dived hull
            if (type == null || !w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(hq)) return true;
            ref readonly var h = ref w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(hq);
            return h.Current >= h.Max || now - h.StateSince >= type.RepairSeconds;
        }

        /// <summary>
        /// ⭐ Is this type a military DRONE POST (what a target picker and a support dispatcher take for one)? It carries <c>DroneHqDto</c> and is not an emergency
        /// STATION: a station (<c>StationDto</c>, CE-13294) carries the launch offsets only so its vehicles leave its bay — never a drone cell. ⛔ The launch path reads
        /// <c>DroneHqDto</c> itself, stations included.
        /// </summary>
        public static bool IsDronePost(Fdp.Interfaces.TkbTemplate type)
            => type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() != null && type.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>() == null;

        /// <summary>⭐ <c>CE-2624</c> — the ONE bay point of <paramref name="hq"/>: its type's launch offsets (<c>DroneHqDto.LaunchForwardM</c> / <c>LaunchSideM</c>; 6 m ahead
        /// without one) through <see cref="LaunchPointOf"/>. Where a station's vehicle leaves and is taken back, and which Garage door shuts it.</summary>
        public static Vector3 BayPointOf(EntityRepository w, Entity hq)
        {
            float fwd = 6f, aside = 0f;
            if (Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(w, hq, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneHqDto>() is { } dto) { fwd = dto.LaunchForwardM; aside = dto.LaunchSideM; }
            return LaunchPointOf(w, hq, fwd, aside);
        }

        /// <summary>⭐ <c>CE-13088</c> — where <paramref name="hq"/>'s drones launch and land: <paramref name="forwardM"/> ahead of it on its heading, at its height.</summary>
        public static Vector3 LaunchPointOf(EntityRepository w, Entity hq, float forwardM, float sideM = 0f)
            => LaunchPointOf(w.GetComponentRO<SimTransform>(hq), forwardM, sideM);

        /// <summary>The same point from a pose — for code on a read view (the EQS solver's <c>PadSurfaceGenerator</c>, CE-3922).</summary>
        public static Vector3 LaunchPointOf(in SimTransform tf, float forwardM, float sideM = 0f)
        {
            var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            fwd.Z = 0f;
            if (fwd.LengthSquared() < 1e-6f) fwd = Vector3.UnitX; else fwd = Vector3.Normalize(fwd);
            return (Vector3)tf.Position + fwd * forwardM + new Vector3(-fwd.Y, fwd.X, 0f) * sideM;   // ⭐ CE-19048 — to its left
        }

        public static (Entity Station, Vector3? At) StationOf(EntityRepository w, Entity drone)
        {
            var device = ControlledBy.Of(w, drone);
            if (!device.IsNull)
            {
                Vector3? at = null;
                if (w.IsAlive(device) && w.IsComponentTypeRegistered<RemoteControl>() && w.HasComponent<RemoteControl>(device)
                    && w.GetComponentRO<RemoteControl>(device).Mode != RemoteMode.Off && w.HasComponent<SimTransform>(device))
                    at = w.GetComponentRO<SimTransform>(device).Position;
                return (device, at);
            }
            var hq = HqOf(w, drone);
            if (Stands(w, hq) && w.HasComponent<SimTransform>(hq)) return (hq, w.GetComponentRO<SimTransform>(hq).Position);
            return (hq, null);
        }
    }
}

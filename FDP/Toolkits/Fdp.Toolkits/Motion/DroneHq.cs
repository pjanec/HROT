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
    [ComponentId(GlobalComponentIds.DroneHqLink)]
    public struct DroneHqLink
    {
        public EntityLink Hq;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13027</c> (§12.2) — THE drone-HQ rules, pure: where a drone's link ends (<see cref="StationOf"/> — the device flying it, else its HQ) and whether an HQ stands.
    /// One station rule for the trainee's drone (<c>RemotePilotBehavior</c>) and an AI drone (<see cref="DroneLinkSystem"/>). Loops only, no allocation.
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

    /// <summary>
    /// ⭐ <c>CE-13027</c> (§12.2 slice ②) — an AI drone's LINK to its HQ: each drone with a <see cref="DroneHqLink"/> that no device flies gets its <see cref="DroneLink"/>
    /// from <see cref="DroneHqs.StationOf"/> and <see cref="RemoteLinks.Of"/> (the range is its type's <c>RemoteLinkDto</c>, the trainee's drone's rule) — lost out of range,
    /// jammed, or when its HQ is destroyed. A device-flown drone is <c>RemotePilotBehavior</c>'s (the one writer of its link). Serial: it reads the HQ's pose (another
    /// entity) and writes only the drone's own link. ⛔⛔ Hot path (R-2084): the query is built once, a steady frame allocates nothing.
    /// Registered by the CGF pack (every brain host), beside <see cref="DroneBatterySystem"/>.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class DroneLinkSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private EntityQuery? _drones;

        /// <param name="gateOnAuthority">Write only the links this node owns (the brain group's owner) — a cluster's CGF node.</param>
        public DroneLinkSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<DroneHqLink>() || !repo.IsComponentTypeRegistered<DroneLink>()) return;
            _drones ??= repo.Query().With<DroneHqLink>().With<SimTransform>().Build();
            foreach (var e in _drones) Update(repo, e, _gateOnAuthority);
        }

        private static bool Unresolved(EntityRepository repo, Entity drone)
        {
            int nid = repo.GetComponentRO<DroneHqLink>(drone).Hq.Ref.NetworkId;
            return nid != 0 && DroneHqs.HqOf(repo, drone).IsNull && !Fdp.Toolkit.Replication.Services.NetworkIdResolver.IsKnownDeadAnchor(repo, nid);
        }

        /// <summary>One drone's link (public for the rails).</summary>
        public static void Update(EntityRepository repo, Entity drone, bool gateOnAuthority = false)
        {
            if (gateOnAuthority && repo.HasComponent<DroneLink>(drone) && !repo.HasAuthority<DroneLink>(drone)) return;
            if (!ControlledBy.Of(repo, drone).IsNull) return;   // a device flies it: RemotePilotBehavior writes its link
            // ⭐ an HQ named but not (yet) on this node — a load still arriving — is UNKNOWN, not gone: no link written (📐 front-team-post: lost on the first frame);
            //   an HQ this node knew and lost (removed) IS gone ⇒ lost below (NetworkIdResolver.IsKnownDeadAnchor — the same distinction the gizmo anchors draw)
            if (Unresolved(repo, drone)) return;
            var (_, at) = DroneHqs.StationOf(repo, drone);
            var link = RemoteLinks.Of(repo, drone, repo.GetComponentRO<SimTransform>(drone).Position, at, RemoteLinks.RangeOf(repo, drone));
            RemoteLinks.Write(repo, drone, in link);
        }
    }
}

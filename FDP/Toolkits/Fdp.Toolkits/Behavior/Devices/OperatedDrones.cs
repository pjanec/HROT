using System;
using Fdp.Core;
using Fdp.Toolkit.Motion;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐ CE-2512 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9 DR-8, MD-7) — the ONE path from a trainee to the drone he flies: the subject itself when it is a remotely
    /// flown drone (it carries <see cref="DroneLink"/>), else the drone a device operated by his station controls (<see cref="OperatedDevices.StationOf"/> → <see cref="OperatedDevices.Of"/> →
    /// a device's <see cref="ControlledEntities"/> slot 0 that carries <see cref="DroneLink"/>). Every drone measure and input reads through it. ⚠ Inside the brain phase its reads
    /// (<c>PossessedBy</c>, <c>DeviceInfo</c>, <c>NetworkIdentity</c>, <c>ControlledEntities</c>) are declared tick-start reads (<c>BrainReads</c>). 0 B.
    /// </summary>
    public static class OperatedDrones
    {
        /// <summary>⭐ CE-2519 (§9.2c DC-14) — the drone a measure watches: the one it NAMES (a kit's own drone — found whether or not the man is at his station yet), else the one
        /// <paramref name="subject"/> flies.</summary>
        public static Entity Of(EntityRepository w, Entity subject, in Fdp.Toolkit.Replication.EntityLink named)
        {
            if (named.IsNone) return Of(w, subject);
            var d = named.Ref.Resolve(w);
            return !d.IsNull && w.IsAlive(d) && w.IsComponentTypeRegistered<DroneLink>() && w.HasComponent<DroneLink>(d) ? d : Entity.Null;
        }

        /// <summary>The drone <paramref name="subject"/> flies, or null.</summary>
        public static Entity Of(EntityRepository w, Entity subject)
        {
            if (subject.IsNull || !w.IsAlive(subject) || !w.IsComponentTypeRegistered<DroneLink>()) return Entity.Null;
            if (w.HasComponent<DroneLink>(subject)) return subject;
            if (OperatedDevices.StationOf(w, subject, null) is not { } station || !w.IsComponentTypeRegistered<ControlledEntities>()) return Entity.Null;
            Span<Entity> devices = stackalloc Entity[8];
            int n = OperatedDevices.Of(w, station, devices);
            for (int i = 0; i < n; i++)
            {
                if (!w.HasComponent<ControlledEntities>(devices[i])) continue;
                var d = w.GetComponentRO<ControlledEntities>(devices[i]).Resolve(w, 0);
                if (!d.IsNull && w.IsAlive(d) && w.HasComponent<DroneLink>(d)) return d;
            }
            return Entity.Null;
        }
    }
}

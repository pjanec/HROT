using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>⭐ CE-2509 — what a drone's live malfunction rows ask of it this tick (<see cref="DroneMalfunctions.Of"/>): read ONCE per tick by its own pilot.</summary>
    public struct DroneFaults
    {
        /// <summary><c>drone.link-loss</c>: its radio is down (<c>RemoteLinks.Of</c>'s <c>linkFault</c>).</summary>
        public bool LinkFault;
        /// <summary><c>drone.gps-loss</c>: no position — ATTI forced, RTH and the failsafe's return refused, <c>GpsSats</c> 0.</summary>
        public bool GpsLost;
        /// <summary><c>drone.motor-failure</c> / <c>drone.wind-gust</c>, as the physical condition the muscle applies.</summary>
        public AirframeCondition Airframe;
        /// <summary>The warnings it sends down the link.</summary>
        public DroneAlerts Alerts;
        /// <summary>The gust it reports (m/s, rounded) while <see cref="DroneAlerts.Wind"/>.</summary>
        public byte WindMps;
    }

    /// <summary>
    /// ⭐⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §10.2, §13.3 MD-1 – MD-3, MF-3) — what the five DRONE malfunctions DO. Each acts in the ONE writer of
    /// the thing it breaks, on the drone itself: the LINK and GPS kinds in its pilot's tick (<c>RemotePilotBehavior</c> reads <see cref="Of"/> once), the DRAIN in the battery's one
    /// writer (<see cref="DrainFactor"/> from <c>DroneBatterySystem</c>), the MOTOR and GUST kinds as an <see cref="AirframeCondition"/> the pilot writes and the muscle's motion model
    /// applies (it never reads the registry — §13.10). The station learns of any of them only through <see cref="DroneLink"/> (D-106). Reads its own entity only; 0 B.
    /// <para>Severity, per kind (the type's <c>Gen.Malfunctions</c> bounds it): link / GPS — none; fast drain — the drain's multiplier; motor failure — the share of its thrust
    /// lost (and <see cref="MotorYawDegS"/> × it of yaw); wind gust — the gust's speed, m/s, blowing the way the wind blows where it is (calm: from the west).</para>
    /// </summary>
    public static class DroneMalfunctions
    {
        public static readonly int LinkLoss = MalfunctionKinds.HashOf("drone.link-loss");
        public static readonly int GpsLoss = MalfunctionKinds.HashOf("drone.gps-loss");
        public static readonly int FastDrain = MalfunctionKinds.HashOf("drone.fast-drain");
        public static readonly int MotorFailure = MalfunctionKinds.HashOf("drone.motor-failure");
        public static readonly int WindGust = MalfunctionKinds.HashOf("drone.wind-gust");

        /// <summary>The yaw a motor failure of severity 1 (all its thrust lost) drifts by, °/s.</summary>
        public const float MotorYawDegS = 40f;

        /// <summary>A gust at or above this (m/s) is reported as <see cref="DroneAlerts.Wind"/>.</summary>
        public const float WindAlertMps = 1f;

        /// <summary>
        /// The faults of <paramref name="self"/>'s live rows, the drone at <paramref name="at"/>. A gust blows the way the wind blows there (read only while a gust is live —
        /// the weather is a stable read: nothing writes it in the brain phase); calm ⇒ east. Two rows of one kind: the strongest acts.
        /// </summary>
        public static DroneFaults Of(EntityRepository w, Entity self, Vector3 at)
        {
            var f = new DroneFaults { Airframe = AirframeCondition.Healthy };
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return f;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(self);
            if (m.Count == 0) return f;
            float lost = 0f, gust = 0f;
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.State != MalfunctionState.Active) continue;
                if (r.Kind == LinkLoss) f.LinkFault = true;
                else if (r.Kind == GpsLoss) f.GpsLost = true;
                else if (r.Kind == MotorFailure) lost = MathF.Max(lost, Math.Clamp(r.Severity, 0f, 1f));
                else if (r.Kind == WindGust) gust = MathF.Max(gust, MathF.Max(0f, r.Severity));
            }
            if (f.GpsLost) f.Alerts |= DroneAlerts.Gps;
            // ⭐ CE-13077 (Drone_War §13.9b) — the radio, the GPS and the battery are the MOTION node's models now: it learns this drone's faults from its airframe condition
            //   (the muscle never reads a malfunction row, marksmanship §26)
            f.Airframe.RadioFault = f.LinkFault ? (byte)1 : (byte)0;
            f.Airframe.GpsLost = f.GpsLost ? (byte)1 : (byte)0;
            f.Airframe.DrainFactor = DrainFactor(w, self);
            if (lost > 0f)
            {
                f.Alerts |= DroneAlerts.Motor;
                f.Airframe.ThrustFactor = 1f - lost;
                f.Airframe.YawDriftDegS = MotorYawDegS * lost;
            }
            if (gust > 0f)
            {
                var downwind = Fdp.Toolkit.Weather.WeatherField.WindAt(w, at, at.Z);
                var dir = downwind.LengthSquared() > 1e-6f ? Vector2.Normalize(downwind) : Vector2.UnitX;
                f.Airframe.GustMps = dir * gust;
                if (gust >= WindAlertMps) { f.Alerts |= DroneAlerts.Wind; f.WindMps = (byte)Math.Min(255, (int)MathF.Round(gust)); }
            }
            return f;
        }

        /// <summary>The battery's drain multiplier: a live <c>drone.fast-drain</c>'s severity (the strongest), else 1.</summary>
        public static float DrainFactor(EntityRepository w, Entity self)
        {
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return 1f;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(self);
            if (m.Count == 0) return 1f;
            float k = 1f;
            for (int i = 0; i < Malfunctions.Capacity; i++)
            {
                var r = m.Rows[i];
                if (r.State == MalfunctionState.Active && r.Kind == FastDrain) k = MathF.Max(k, r.Severity);
            }
            return k;
        }

        /// <summary>Writes <paramref name="self"/>'s airframe condition ON CHANGE — added WITH its value; a healthy airframe with no component stays without one.</summary>
        public static void WriteAirframe(EntityRepository w, Entity self, in AirframeCondition next)
        {
            if (!w.IsComponentTypeRegistered<AirframeCondition>()) return;
            if (w.HasComponent<AirframeCondition>(self))
            {
                ref readonly var now = ref w.GetComponentRO<AirframeCondition>(self);
                if (now.ThrustFactor == next.ThrustFactor && now.YawDriftDegS == next.YawDriftDegS && now.GustMps == next.GustMps
                    && now.RadioFault == next.RadioFault && now.GpsLost == next.GpsLost && now.DrainFactor == next.DrainFactor) return;   // ⭐ CE-13077
                w.SetComponent(self, next);
            }
            else if (!next.IsHealthy) w.AddComponent(self, next);
        }
    }
}

using System;
using System.Numerics;
using CarKinem.Core;

namespace CarKinem.Controllers
{
    /// <summary>
    /// ⭐⭐ <c>CE-3173</c> (M-2, M-3; <c>docs/DESIGN_Entity_Control.md</c> §6, §8b) — the MANUAL integrators: what an operator's
    /// <c>ManualDrive</c> does to a body in <see cref="KinematicsMode.Manual"/>. Their own functions, so the autonomous models
    /// (<see cref="HumanGait"/>, <see cref="BicycleModel"/>) are untouched — ⚠ both clamp speed ≥ 0, and a manual body reverses.
    /// </summary>
    public static class ManualMotion
    {
        /// <summary>M-2 — backwards and sideways a person moves at this share of his forward speed.</summary>
        public const float BackAndStrafeFactor = 0.6f;

        /// <summary>
        /// A PERSON: <paramref name="forward"/> / <paramref name="lateral"/> ∈ [−1, 1] in his body frame (lateral + = left), his body
        /// turned toward the absolute <paramref name="yaw"/> at <see cref="HumanGait.TurnRate"/> (on the spot when no axis is held).
        /// Back and strafe run at <see cref="BackAndStrafeFactor"/>. The velocity approaches the wanted one at
        /// <paramref name="accel"/>. Returns the yaw rate; <paramref name="velocity"/> is the world velocity (with its lateral part).
        /// </summary>
        public static float Person(ref Vector2 pos, ref Vector2 fwd, ref Vector2 velocity, ref VehicleState state,
            float forward, float lateral, float yaw, float topSpeed, float accel, float dt)
        {
            if (dt <= 0f) return 0f;
            // turn toward the asked yaw
            var wantedFwd = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
            float error = SignedAngle(fwd, wantedFwd);
            float most = HumanGait.TurnRate * dt;
            float turned = Math.Clamp(error, -most, most);
            fwd = Rotate(fwd, turned);

            // the wanted velocity in the body frame, then in the world
            forward = Math.Clamp(forward, -1f, 1f);
            lateral = Math.Clamp(lateral, -1f, 1f);
            var body = new Vector2(forward >= 0f ? forward : forward * BackAndStrafeFactor, lateral * BackAndStrafeFactor) * topSpeed;
            if (body.Length() > topSpeed) body = Vector2.Normalize(body) * topSpeed;
            var left = new Vector2(-fwd.Y, fwd.X);
            var wanted = fwd * body.X + left * body.Y;

            var change = wanted - velocity;
            float step = MathF.Max(accel, 0f) * dt;
            velocity = change.Length() <= step ? wanted : velocity + Vector2.Normalize(change) * step;

            pos += velocity * dt;
            state.Speed = Vector2.Dot(velocity, fwd);   // signed: backwards is negative
            state.SteerAngle = (Fdp.Core.Angle)(0f);
            state.Accel = 0f;
            return turned / dt;
        }

        /// <summary>Within this horizontal distance a projection counts as "on the mesh" (m).</summary>
        public const float OnMeshTolerance = 0.05f;

        /// <summary>
        /// ⭐ <c>CE-3181</c> (M-5, <c>docs/DESIGN_Entity_Control.md</c> §6) — a manual PERSON's step may not leave the walkable navmesh.
        /// The step's end is projected onto the mesh: within <see cref="OnMeshTolerance"/> it stands; further, it SLIDES to the
        /// projection (the nearest mesh point — along a wall) when that is no further from the start than the step itself; with no
        /// projection at all it is refused and the body stays. ⛔ <c>IsWalkable</c> is not the test: it only asks whether some polygon
        /// lies within the query extent, so a point just inside a wall passes it. A body that is OFF the mesh already (no projection
        /// of its start) moves freely — refusing it every step would trap it. Returns true when the step was changed.
        /// </summary>
        public static bool KeepOnNavmesh(Fdp.Toolkit.Navigation.INavmeshProvider navmesh, uint layerMask, Vector2 before, ref Vector2 pos, float z)
        {
            if (Vector2.DistanceSquared(before, pos) < 1e-10f) return false;
            if (!OnMesh(navmesh, layerMask, before, z, out _)) return false;          // off the mesh already: free
            if (OnMesh(navmesh, layerMask, pos, z, out var snapped)) return false;     // the step stays on it
            if (snapped is { } slide && Vector2.Distance(before, slide) <= Vector2.Distance(before, pos) + OnMeshTolerance)
            {
                pos = slide;
                return true;
            }
            pos = before;
            return true;
        }

        /// <summary>⭐ AQ99 C — <paramref name="at"/> stands on the walkable mesh (its projection within <see cref="OnMeshTolerance"/>).</summary>
        public static bool IsOnMesh(Fdp.Toolkit.Navigation.INavmeshProvider navmesh, uint layerMask, Vector2 at, float z) => OnMesh(navmesh, layerMask, at, z, out _);

        private static bool OnMesh(Fdp.Toolkit.Navigation.INavmeshProvider navmesh, uint layerMask, Vector2 at, float z, out Vector2? snapped)
        {
            snapped = null;
            if (!navmesh.ProjectToNavmesh(new Vector3(at.X, at.Y, z), out var s, layerMask)) return false;
            snapped = new Vector2(s.X, s.Y);
            return Vector2.Distance(at, snapped.Value) <= OnMeshTolerance;
        }

        /// <summary>
        /// A GROUND VEHICLE: <paramref name="throttle"/> ∈ [−1, 1] (− brakes, and once stopped reverses), <paramref name="steer"/> ∈
        /// [−1, 1] of <see cref="VehicleParams.MaxSteerAngle"/>, the wheel turned toward it at <see cref="VehicleParams.MaxSteerRate"/>
        /// (instant when the TKB sets none). The bicycle model's geometry, with reverse. Returns the yaw rate.
        /// </summary>
        /// <param name="brake">⭐ CE-4747 — the brake pedal ∈ [0, 1] of <see cref="VehicleParams.MaxDecel"/>, added to the drive's own acceleration toward a stop (never through it); 0 = as before.</param>
        /// <param name="gear">⭐ CE-4747 — <c>ManualDrive.Gear</c>: 0 = automatic (as before), −1 = reverse, −2 = neutral, 1…n = forward.</param>
        public static float Vehicle(ref Vector2 pos, ref Vector2 fwd, ref VehicleState state, in VehicleParams p,
            float throttle, float steer, float dt, float brake = 0f, sbyte gear = 0)
        {
            if (dt <= 0f) return 0f;
            throttle = Math.Clamp(throttle, -1f, 1f);
            steer = Math.Clamp(steer, -1f, 1f);

            float wantedSteer = steer * p.MaxSteerAngle;
            float slew = p.MaxSteerRate > 0f ? p.MaxSteerRate * dt : float.MaxValue;
            state.SteerAngle = (Fdp.Core.Angle)(state.SteerAngle + Math.Clamp(wantedSteer - state.SteerAngle, -slew, slew));

            float accel;
            float coast = Toward(state.Speed, 0f, p.MaxDecel * 0.25f, dt);   // coasting rolls to a stop
            if (gear == 0)
            {
                if (throttle > 0f)
                    accel = state.Speed < 0f ? p.MaxDecel : Toward(state.Speed, throttle * p.MaxSpeedFwd, p.MaxAccel, dt);
                else if (throttle < 0f)
                    accel = state.Speed > 0.05f ? -p.MaxDecel : Toward(state.Speed, throttle * p.MaxSpeedRev, p.MaxAccel, dt);
                else
                    accel = coast;
            }
            else
            {
                // ⭐ CE-4747 (TST-10) — a GEAR picks the direction; the throttle (its positive half) only says how much. Against the gear's direction it pulls back
                //   to a stop at the drive's acceleration first (no gearbox model: a clutch and ratios are later)
                float t = MathF.Max(throttle, 0f);
                if (gear == -2 || t <= 0f) accel = coast;
                else if (gear < 0) accel = Toward(state.Speed, -t * p.MaxSpeedRev, p.MaxAccel, dt);
                else accel = Toward(state.Speed, t * p.MaxSpeedFwd, p.MaxAccel, dt);
            }
            brake = Math.Clamp(brake, 0f, 1f);
            if (brake > 0f && MathF.Abs(state.Speed) > 0f)
            {
                // ⭐ CE-4747 — the brake opposes the motion on top of the drive, and stops at zero (never reverses the car)
                float total = accel - MathF.Sign(state.Speed) * brake * p.MaxDecel;
                float stop = -state.Speed / dt;   // the acceleration that ends exactly at zero this step
                accel = state.Speed > 0f ? MathF.Max(total, MathF.Min(stop, accel)) : MathF.Min(total, MathF.Max(stop, accel));
            }
            else if (brake > 0f)
                accel = state.Speed == 0f ? MathF.Abs(accel) <= brake * p.MaxDecel ? 0f : accel - MathF.Sign(accel) * brake * p.MaxDecel : accel;   // standing: the brake holds against the drive

            // ⚠ held back, braking runs on through zero into reverse — that IS "brake, then reverse" (M-3); coasting cannot
            //   cross zero (Toward never overshoots)
            // ⭐ CE-4345 — ONE motion model: the operator's wheel goes through the AI's integrator, so the turn falls with speed for both
            return BicycleModel.Integrate(ref pos, ref fwd, ref state, state.SteerAngle, accel, dt, p.WheelBase,
                p.MaxSpeedRev, p.MaxSpeedFwd, p.MaxLatAccel);
        }

        /// <summary>The acceleration that brings <paramref name="speed"/> toward <paramref name="target"/>, at most
        /// <paramref name="max"/> (and no overshoot in one step).</summary>
        private static float Toward(float speed, float target, float max, float dt)
        {
            float need = (target - speed) / dt;
            return Math.Clamp(need, -MathF.Abs(max), MathF.Abs(max));
        }

        private static Vector2 Rotate(Vector2 v, float angle)
        {
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            return VectorMath.SafeNormalize(new Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c), v);
        }

        private static float SignedAngle(Vector2 from, Vector2 to)
            => MathF.Atan2(from.X * to.Y - from.Y * to.X, Vector2.Dot(from, to));
    }
}

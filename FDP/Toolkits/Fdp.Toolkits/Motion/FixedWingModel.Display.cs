using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐⭐ <c>CE-19000</c> (📄 docs/designs/air-show/DESIGN_Air_Show.md §2) — flying a display line (<see cref="DisplayFigures"/>): alone, or in a slot beside it.</summary>
    public sealed partial class FixedWingModel
    {
        /// <summary>An aircraft off its place on the line closes on it over this time (s), no faster than <see cref="JoinMps"/> beside its own speed.</summary>
        public const float JoinSeconds = 3f, JoinMps = 40f;

        private static void FlyDisplay(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, AirPath path, float dt)
        {
            ref var fol = ref AirFollowers.Of(ref f);
            var slot = f.World.IsComponentTypeRegistered<DisplaySlot>() && f.World.HasComponent<DisplaySlot>(f.Self) ? f.World.GetComponentRO<DisplaySlot>(f.Self) : default;
            double now = DescentRules.Now(f.World);
            if (fol.Stage == AirStage.Start)
            {
                fol.Stage = AirStage.Flying;
                fol.Progress = path.LeadIn != null ? -path.LeadIn.Length : path.StartAt > 0 ? MathF.Max(0f, (float)(now - path.StartAt)) * path.Speed[0] : 0f;
                fol.SpeedNow = HorizontalSpeed(f);
            }
            if (fol.Progress < 0f && path.LeadIn is { } way)
            {
                if (now + 0.5 * dt >= path.StartAt) fol.Progress = 0f;   // the clock starts the display, for all of them in the same step; what it is off its place it closes
                else { FlyIn(ref f, in intent, in p, path, way, ref fol, now, dt); return; }
            }
            float speed = DisplayFigures.Sample(path, fol.Progress).Speed;
            if (fol.Stage == AirStage.Done)
            {
                Orbit(ref f, in p, ref fol, Math.Clamp(HorizontalSpeed(f), Stall(in p), Top(in p)), dt);
                Report(ref f, intent, NavigationResult.Arrived, NavigationPhase.Completed, fol.Progress);
                return;
            }
            fol.SpeedNow = speed;
            float before = fol.Progress, after = before + speed * dt;
            Smoke(ref f, path, before - slot.BackM, after - slot.BackM);

            // where it should have been, so how far off it is; the rest of that is what is left to close
            Vector3 off = (Vector3)f.Transform.Position - Place(path, before, in slot, out _, out _, out _);
            float left = off.Length() is var d && d > 1e-3f ? MathF.Max(MathF.Exp(-dt / JoinSeconds), 1f - JoinMps * dt / d) : 0f;
            if (after >= path.Length + slot.BackM)
            {
                if (path.Loop && path.Length > 0f) after -= path.Length;
                else { End(ref f, in intent, in p, ref fol, path, in slot, off * left, speed, dt); return; }
            }
            fol.Progress = after;
            var next = Place(path, after, in slot, out var nose, out var up, out float g) + off * left;
            Put(ref f, next, nose, up, dt);
            Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Following, after);
            Track(ref f, ref PilotOf(ref f), g, dt);
        }

        /// <summary>⭐ CE-19004 — on the way in: as fast as it takes to be there on time, within a fifth of the display's speed.</summary>
        private static void FlyIn(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, AirPath path, AirPath way, ref AirFollower fol, double now, float dt)
        {
            float v = path.Speed[0], left = -fol.Progress, time = MathF.Max(dt, (float)(path.StartAt - now));
            float want = Math.Clamp(2f * left / time - v, MathF.Max(0.8f * v, Stall(in p)), MathF.Min(1.2f * v, Top(in p)));   // evenly from this speed to the display's
            fol.SpeedNow += Math.Clamp(want - fol.SpeedNow, -6f * dt, 6f * dt);
            fol.Progress = MathF.Min(-0.01f, fol.Progress + fol.SpeedNow * dt);
            var (at, nose, up, _, g) = DisplayFigures.Sample(way, way.Length + fol.Progress);
            Put(ref f, at, nose, up, dt);
            Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Following, 0f);
            Track(ref f, ref PilotOf(ref f), g, dt);
        }

        /// <summary>The fastest an attitude is taken up (rad/s): quicker than any figure's roll, so it only softens joining one.</summary>
        private const float TurnRate = 4.5f;

        private static void Put(ref MotionFrame f, Vector3 next, Vector3 nose, Vector3 up, float dt)
        {
            Quaternion was = f.Transform.Rotation, rot = Steer3D.FromBasis(nose, up);
            float turn = 2f * MathF.Acos(Math.Clamp(MathF.Abs(Quaternion.Dot(was, rot)), 0f, 1f));
            if (turn > TurnRate * dt) rot = Quaternion.Slerp(was, rot, TurnRate * dt / turn);
            if (dt >= StepVelocity.MinDtSeconds) f.Velocity.Angular = Spin(was, rot, dt);
            f.Velocity.Linear = StepVelocity.Of(f.Transform.Position, next, dt, f.Velocity.Linear);
            f.Transform.Position = next;
            f.Transform.Rotation = rot;
            if (f.World.IsComponentTypeRegistered<FlightState>() && f.World.HasComponent<FlightState>(f.Self)) f.World.GetComponentRW<FlightState>(f.Self).VerticalSpeed = f.Velocity.Linear.Z;
        }

        /// <summary>A slot's place when the line's leader is <paramref name="s"/> metres along: on the line behind it, then to the side in the line's frame there.</summary>
        internal static Vector3 Place(AirPath path, float s, in DisplaySlot slot, out Vector3 nose, out Vector3 up, out float g)
        {
            float own = s - slot.BackM;
            if (path.Loop && own < 0f && s >= path.Length) own += path.Length;
            return DisplayFigures.Place(path, own, slot.LeftM, slot.UpM, out nose, out up, out g);
        }

        private static void Smoke(ref MotionFrame f, AirPath path, float from, float to)
        {
            var at = path.Smoke;
            for (int i = 0; i < at.Length; i++)
            {
                float s = at[i].S;
                if (s >= from && s < to || path.Loop && s + path.Length >= from && s + path.Length < to) DisplaySmoke.Switch(f.World, f.Self, at[i].On, at[i].Rgba, DescentRules.Now(f.World));
            }
        }

        /// <summary>The line is flown: on in a level left-hand circle, as after any route. ⭐ What is left of the step is flown on the circle: standing still for it let the next in line fly into it (16 m at a 0.1 s step; lost an aircraft of <c>as-full-show</c> on a cluster).</summary>
        private static void End(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, ref AirFollower fol, AirPath path, in DisplaySlot slot, Vector3 off, float speed, float dt)
        {
            float end = path.Length + slot.BackM, rest = Math.Clamp(fol.Progress + speed * dt - end, 0f, speed * dt);
            var was = f.Transform.Position; var at = Place(path, end, in slot, out var v, out _, out _) + off;
            f.Transform.Position = at;
            float yaw = MathF.Atan2(v.Y, v.X), r = MathF.Max(1f, p.TurnRadius);
            fol.Progress = path.Length; fol.Stage = AirStage.Done;
            fol.OrbitCenter = new Vector2(f.Transform.Position.X - MathF.Sin(yaw) * r, f.Transform.Position.Y + MathF.Cos(yaw) * r);
            fol.OrbitAngle = yaw - MathF.PI / 2f;
            fol.Roll = default;
            Orbit(ref f, in p, ref fol, Math.Clamp(speed, Stall(in p), Top(in p)), speed > 0f ? rest / speed : 0f);
            f.Velocity.Linear = StepVelocity.Of(was, f.Transform.Position, dt, f.Velocity.Linear);
            f.Velocity.Angular = Vector3.Zero;
            Report(ref f, intent, NavigationResult.Arrived, NavigationPhase.Completed, fol.Progress);
        }

        /// <summary>The rotation from one attitude to the next, as an angular velocity in world axes (rad/s): what other nodes turn the aircraft by between two samples.</summary>
        internal static Vector3 Spin(Quaternion from, Quaternion to, float dt)
        {
            var d = to * Quaternion.Conjugate(from);
            if (d.W < 0f) d = -d;
            var axis = new Vector3(d.X, d.Y, d.Z); float sin = axis.Length();
            return sin < 1e-6f ? Vector3.Zero : axis / sin * (2f * MathF.Atan2(sin, d.W) / dt);
        }
    }
}

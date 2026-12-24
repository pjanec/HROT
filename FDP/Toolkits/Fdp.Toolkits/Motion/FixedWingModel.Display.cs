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
            float speed = DisplayFigures.Sample(path, fol.Progress).Speed;
            if (fol.Stage == AirStage.Start) fol.Stage = AirStage.Flying;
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
                else { End(ref f, in intent, in p, ref fol, path); return; }
            }
            fol.Progress = after;
            var next = Place(path, after, in slot, out var nose, out var up, out float g) + off * left;
            var rot = Steer3D.FromBasis(nose, up);
            if (dt >= StepVelocity.MinDtSeconds) f.Velocity.Angular = Spin(f.Transform.Rotation, rot, dt);
            f.Velocity.Linear = StepVelocity.Of(f.Transform.Position, next, dt, f.Velocity.Linear);
            f.Transform.Position = next;
            f.Transform.Rotation = rot;
            if (f.World.IsComponentTypeRegistered<FlightState>() && f.World.HasComponent<FlightState>(f.Self)) f.World.GetComponentRW<FlightState>(f.Self).VerticalSpeed = f.Velocity.Linear.Z;
            Report(ref f, intent, NavigationResult.InProgress, NavigationPhase.Following, after);
            Track(ref f, ref PilotOf(ref f), g, dt);
        }

        /// <summary>A slot's place when the line's leader is <paramref name="s"/> metres along: on the line behind it, then to the side in the line's frame there.</summary>
        internal static Vector3 Place(AirPath path, float s, in DisplaySlot slot, out Vector3 nose, out Vector3 up, out float g)
        {
            float own = s - slot.BackM;
            if (path.Loop && own < 0f && s >= path.Length) own += path.Length;
            Vector3 at; (at, nose, up, _, g) = DisplayFigures.Sample(path, own);
            return at + Vector3.Cross(up, nose) * slot.LeftM + up * slot.UpM;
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

        /// <summary>The line is flown: on in a level left-hand circle, as after any route.</summary>
        private static void End(ref MotionFrame f, in NavigationIntent intent, in FlightParams p, ref AirFollower fol, AirPath path)
        {
            var v = f.Velocity.Linear; float yaw = MathF.Atan2(v.Y, v.X), r = MathF.Max(1f, p.TurnRadius);
            fol.Progress = path.Length; fol.Stage = AirStage.Done;
            fol.OrbitCenter = new Vector2(f.Transform.Position.X - MathF.Sin(yaw) * r, f.Transform.Position.Y + MathF.Cos(yaw) * r);
            fol.OrbitAngle = yaw - MathF.PI / 2f;
            fol.Roll = default;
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

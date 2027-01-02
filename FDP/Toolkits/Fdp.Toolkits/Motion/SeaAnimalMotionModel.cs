using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13481</c> (📄 docs/designs/animals/DESIGN_Sea_Animals.md SA-3) — THE LEAP of a travelling dolphin: when it leaps, how high, and where in the leap it is, from its id and the sim time alone. The same on every
    /// node, in a replay and on a second run; nothing is kept. One leap per <see cref="PeriodSeconds"/>, at its own moment in it. Pure, no allocation.
    /// </summary>
    public static class PodLeap
    {
        /// <summary>It leaps once in so many seconds; the swimming depth it leaps from (m); the leap's height over the water (m).</summary>
        public const float PeriodSeconds = 9f, FromDepthM = 0.7f, MinHeightM = 1.1f, MaxHeightM = 1.9f;
        /// <summary>From under the surface and back under it (s): at 4 m/s it is out of the water for 3–5 m.</summary>
        public const float SecondsM = 1.5f;

        /// <summary>Its depth-and-height at <paramref name="time"/> while it leaps (m over the surface, negative below), and how fast that changes (m/s). False: it is between two leaps.</summary>
        public static bool At(int id, double time, out float height, out float rate)
        {
            height = -FromDepthM; rate = 0f;
            long k = (long)Math.Floor(time / PeriodSeconds);
            uint h = Hash((uint)id, (uint)k);
            double start = k * (double)PeriodSeconds + (h & 0xFFFF) / 65535.0 * (PeriodSeconds - SecondsM);
            float s = (float)((time - start) / SecondsM);
            if (s is < 0f or > 1f) return false;
            float top = FromDepthM + MinHeightM + (h >> 16) / 65535f * (MaxHeightM - MinHeightM), sin = MathF.Sin(MathF.PI * s);
            height = -FromDepthM + top * sin * sin;                                  // ⭐ sin²: it leaves and meets its swimming depth smoothly, nose level
            rate = top * MathF.PI / SecondsM * MathF.Sin(2f * MathF.PI * s);
            return true;
        }

        private static uint Hash(uint a, uint b)
        {
            uint x = a * 2654435761u ^ (b + 0x9E3779B9u) * 2246822519u;
            x ^= x >> 15; x *= 3266489917u; x ^= x >> 13; x *= 668265263u; x ^= x >> 16;
            return x;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13481</c> (SA-2) — an ANIMAL in the water: swims to its intent's point at its speed, at the point's own depth (its Z, under the water's surface where it is), turning on a circle, nose along its way, rolled into
    /// its turn. It keeps to water deep enough for it and clear of every hull (the smallest turn off its way that does). A porpoising dolphin leaps (<see cref="PodLeap"/>). Dead, it floats up, belly up. With no intent it glides to a stop.
    /// ⛔ Never a vessel: no route, no hull, no wake.
    /// </summary>
    public sealed class SeaAnimalMotionModel : IMotionModel
    {
        public LocomotionClass Class => LocomotionClass.SeaAnimal;

        /// <summary>Speeding up and slowing down (m/s²); the turning rate (rad/s) and the sideways pull it turns at (m/s²); how fast it climbs and dives at most (m/s) and how soon it is at its depth (s).</summary>
        public const float AccelMps2 = 5f, MaxYawRate = 1.8f, TurnMps2 = 12f, MaxVerticalMps = 3f, DepthSeconds = 0.6f;
        /// <summary>The least water under it (m), the least depth it swims at, the room it keeps off a hull (m), and how far ahead it looks for both (s of its way, at least <see cref="LookMinM"/>).</summary>
        public const float MinWaterM = 1.6f, MinDepthM = 0.3f, HullRoomM = 1f, LookSeconds = 2.5f, LookMinM = 7f;
        /// <summary>The most it pitches and rolls while it swims (degrees).</summary>
        public const float MaxPitchDeg = 55f, MaxRollDeg = 35f;
        public const float DefaultSpeedMps = 2f, DefaultArrivalM = 2f;

        /// <summary>The turns off its way it tries, in order (degrees).</summary>
        private static readonly float[] Turns = { 0f, 20f, -20f, 40f, -40f, 65f, -65f, 95f, -95f, 130f, -130f, 180f };

        public void Autonomous(ref MotionFrame f, in NavigationIntent intent, float dt)
        {
            if (dt <= 0f) return;
            Vector3 here = f.Transform.Position;
            float surface = SurfaceAt(in f, here.X, here.Y);
            var v0 = f.Velocity.Linear;
            float speed = MathF.Sqrt(v0.X * v0.X + v0.Y * v0.Y), yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            if (Dead(in f)) { Float(ref f, here, surface, speed, yaw, dt); return; }

            bool moves = intent.Mode is not (NavigationMode.None or NavigationMode.Manual);
            Vector3 target = moves ? (Vector3)intent.FinalDestination : here;
            var line = new Vector2(target.X - here.X, target.Y - here.Y);
            float dist = line.Length(), arrive = intent.ArrivalRadius > 0f ? intent.ArrivalRadius : DefaultArrivalM;
            bool there = moves && dist <= arrive;
            float want = moves && !there ? (intent.TargetSpeed > 0f ? intent.TargetSpeed : DefaultSpeedMps) : 0f;
            speed = Math.Clamp(want, speed - AccelMps2 * dt, speed + AccelMps2 * dt);

            float turn = 0f;
            if (moves && !there && dist > 1e-3f)
            {
                float way = ClearWay(in f, new Vector2(here.X, here.Y), here.Z, MathF.Atan2(line.Y, line.X), speed);
                float most = MathF.Min(MaxYawRate, TurnMps2 / MathF.Max(speed, 0.5f)) * dt;
                turn = Math.Clamp(MathF.IEEERemainder(way - yaw, 2f * MathF.PI), -most, most);
                yaw += turn;
            }
            var fwd = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw));
            var next = new Vector2(here.X, here.Y) + fwd * (speed * dt);
            float bed = f.Ground(next.X, next.Y), top = SurfaceAt(in f, next.X, next.Y);
            if (!Swimmable(in f, next) && Swimmable(in f, new Vector2(here.X, here.Y))) { next = new Vector2(here.X, here.Y); speed = 0f; top = surface; bed = f.Ground(here.X, here.Y); }   // ⛔ never onto a beach

            float z, rate;
            if (Leaps(in f, here.Z - surface, out float height, out float climbs)) { z = top + height; rate = climbs; }
            else
            {
                // its depth is measured from the water where it IS: it goes up and down with the swell
                float still = f.Water != null ? StillLevel(in f, next) : 0f, deep = moves ? target.Z - still : here.Z - surface;
                float wantZ = MathF.Max(top + MathF.Min(deep, -MinDepthM), bed + 0.5f);
                rate = Math.Clamp((wantZ - here.Z) / DepthSeconds, -MaxVerticalMps, MaxVerticalMps);
                if (here.Z > top + 0.05f) rate = MathF.Min(v0.Z, 0f) - RotorcraftModel.Gravity * dt;   // out of the water (a leap broken off): it falls
                z = here.Z + rate * dt;
            }
            f.Transform.Position = new Vector3(next, z);
            f.Velocity.Linear = new Vector3(fwd * speed, rate);
            float pitch = Math.Clamp(MathF.Atan2(rate, MathF.Max(speed, 1f)), -MaxPitchDeg * Rad, MaxPitchDeg * Rad);
            float roll = Math.Clamp(-turn / dt * speed / 9.81f, -MaxRollDeg * Rad, MaxRollDeg * Rad);
            f.Transform.Rotation = Attitude(yaw, pitch, Ease(RollOf(f.Transform.Rotation), roll, dt));
            if (moves) Report(ref f, in intent, there ? NavigationResult.Arrived : NavigationResult.InProgress, there ? NavigationPhase.Completed : NavigationPhase.Following);
        }

        /// <summary>A sea animal is never driven by hand.</summary>
        public void Manual(ref MotionFrame f, in ManualDrive drive, float dt) { var none = default(NavigationIntent); Autonomous(ref f, in none, dt); }

        private const float Rad = MathF.PI / 180f;

        /// <summary>Nose at <paramref name="yaw"/>, up by <paramref name="pitch"/>, rolled by <paramref name="roll"/> (right side down positive), radians.</summary>
        public static Quaternion Attitude(float yaw, float pitch, float roll)
            => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -pitch) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, roll);

        private static float RollOf(Quaternion q)
        {
            var left = Vector3.Transform(Vector3.UnitY, q); var up = Vector3.Transform(Vector3.UnitZ, q);
            return MathF.Atan2(left.Z, up.Z);
        }

        private static float Ease(float was, float want, float dt) => was + (want - was) * MathF.Min(1f, dt * 3f);

        /// <summary>The way it takes: the smallest turn off <paramref name="way"/> that has water enough under it and no hull across it, as far as it looks.</summary>
        private static float ClearWay(in MotionFrame f, Vector2 here, float z, float way, float speed)
        {
            float look = MathF.Max(LookMinM, speed * LookSeconds);
            for (int i = 0; i < Turns.Length; i++)
            {
                float a = way + Turns[i] * Rad;
                var d = new Vector2(MathF.Cos(a), MathF.Sin(a));
                if (Swimmable(in f, here + d * look) && Swimmable(in f, here + d * (look * 0.5f)) && !HullAcross(in f, here, here + d * look)) return a;
            }
            return way;
        }

        private static bool Swimmable(in MotionFrame f, Vector2 at)
            => f.Water == null || TerrainWater.Of(f.Water) is { Any: true } water && water.DepthAt(f.Water, at) >= MinWaterM;

        private static bool HullAcross(in MotionFrame f, Vector2 a, Vector2 b)
        {
            if (f.Vessels == null) return false;
            var boxes = f.Vessels.Boxes;
            for (int i = 0; i < boxes.Length; i++)
            {
                ref readonly var box = ref boxes[i];
                Vector2 p = Local(in box, a), q = Local(in box, b);
                var half = new Vector2(box.HalfLength + HullRoomM, box.HalfWidth + HullRoomM);
                if (MathF.Abs(p.X) < half.X && MathF.Abs(p.Y) < half.Y)   // beside it already (riding its bow): only not further in
                {
                    if (MathF.Abs(q.X) < half.X && MathF.Abs(q.Y) < MathF.Min(half.Y, MathF.Abs(p.Y))) return true;
                    continue;
                }
                float t0 = 0f, t1 = 1f;
                if (Slab(p.X, q.X - p.X, half.X, ref t0, ref t1) && Slab(p.Y, q.Y - p.Y, half.Y, ref t0, ref t1)) return true;
            }
            return false;
        }

        private static Vector2 Local(in VesselBox box, Vector2 p) { var d = p - box.Centre; return new Vector2(Vector2.Dot(d, box.Axis), d.Y * box.Axis.X - d.X * box.Axis.Y); }

        private static bool Slab(float o, float d, float h, ref float t0, ref float t1)
        {
            if (MathF.Abs(d) < 1e-6f) return MathF.Abs(o) < h;
            float a = (-h - o) / d, b = (h - o) / d;
            if (a > b) (a, b) = (b, a);
            t0 = MathF.Max(t0, a); t1 = MathF.Min(t1, b);
            return t0 < t1;
        }

        /// <summary>A porpoising dolphin in its leap — ⛔ not one that would have to jump to it (deep down when the leap begins, or told to porpoise in the middle of one).</summary>
        private static bool Leaps(in MotionFrame f, float over, out float height, out float rate)
        {
            height = rate = 0f;
            var w = f.World;
            if (!w.IsComponentTypeRegistered<AnimalState>() || !w.HasComponent<AnimalState>(f.Self)) return false;
            if (w.GetComponentRO<AnimalState>(f.Self).Mode != AnimalMode.Porpoise && over < 0f) return false;   // one in the air comes down on its arc whatever it was told meanwhile
            return PodLeap.At(IdOf(in f), f.Time, out height, out rate) && MathF.Abs(height - over) < 0.5f;
        }

        private static int IdOf(in MotionFrame f)
            => f.World.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() && f.World.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Self)
                ? (int)f.World.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(f.Self).Value : (int)f.Self.Index;

        /// <summary>The water's surface with its waves; no water here: the height it is at counts as the surface.</summary>
        private static float SurfaceAt(in MotionFrame f, float x, float y)
        {
            if (f.Water == null) return 0f;
            float h = WaterSurface.HeightAt(f.Water, in f.Sea, x, y, f.Time);
            return float.IsNaN(h) ? StillLevel(in f, new Vector2(x, y)) : h;
        }

        private static float StillLevel(in MotionFrame f, Vector2 at)
        {
            float l = TerrainWater.Of(f.Water!).LevelAt(f.Water!, at);
            return float.IsNaN(l) ? 0f : l;
        }

        private static bool Dead(in MotionFrame f)
        {
            var w = f.World;
            return w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(f.Self)
                   && w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(f.Self).Current <= 0f;
        }

        private static void Float(ref MotionFrame f, Vector3 here, float surface, float speed, float yaw, float dt)
        {
            speed = MathF.Max(0f, speed - dt);
            var d = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)) * speed;
            float rate = here.Z > surface + 0.05f ? f.Velocity.Linear.Z - RotorcraftModel.Gravity * dt : Math.Clamp(surface - 0.1f - here.Z, -0.5f, 0.5f);
            f.Transform.Position = new Vector3(here.X + d.X * dt, here.Y + d.Y * dt, here.Z + rate * dt);
            f.Velocity.Linear = new Vector3(d, rate);
            float roll = RollOf(f.Transform.Rotation), step = 1f * dt;
            f.Transform.Rotation = Attitude(yaw, 0f, MathF.Abs(roll) + step >= MathF.PI ? MathF.PI : roll < 0f ? roll - step : roll + step);
        }

        private static void Report(ref MotionFrame f, in NavigationIntent intent, NavigationResult result, NavigationPhase phase)
        {
            if (!f.World.IsComponentTypeRegistered<NavigationStatus>() || !f.World.HasComponent<NavigationStatus>(f.Self)) return;
            ref var s = ref f.World.GetComponentRW<NavigationStatus>(f.Self);
            s.IntentId = intent.IntentId;
            s.Result = result;
            s.Phase = phase;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (NV-5, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §4, §9b) — THE one way a floating hull is placed: the water surface
    /// (<see cref="WaterSurface.HeightAt"/>) sampled at the bow, the stern, port and starboard ⇒ the water line's height, the pitch and the roll — the way
    /// the ground clamps a vehicle. Pure and allocation-free; a sample over dry land (NaN) takes the centre's water, so a hull half on a beach stays level.
    /// </summary>
    public static class HullFloat
    {
        /// <summary>The pose of a hull <paramref name="length"/> × <paramref name="beam"/> with its water line centre at (x, y), heading
        /// <paramref name="yaw"/> (rad), at sim time <paramref name="t"/>; false when the centre is not over water (the caller keeps its z).</summary>
        public static bool Place(TerrainWorld world, in SeaState sea, float x, float y, float yaw, float length, float beam, double t,
                                 out float z, out float pitch, out float roll)
        {
            z = 0f; pitch = 0f; roll = 0f;
            float centre = WaterSurface.HeightAt(world, sea, x, y, t);
            if (float.IsNaN(centre)) return false;
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float hl = MathF.Max(0.5f, length) * 0.5f, hb = MathF.Max(0.5f, beam) * 0.5f;
            float bow = Sample(world, sea, x + c * hl, y + s * hl, t, centre);
            float stern = Sample(world, sea, x - c * hl, y - s * hl, t, centre);
            float port = Sample(world, sea, x - s * hb, y + c * hb, t, centre);        // left of the heading
            float starboard = Sample(world, sea, x + s * hb, y - c * hb, t, centre);
            z = (bow + stern + port + starboard) * 0.25f;
            pitch = MathF.Atan2(bow - stern, 2f * hl);                                  // nose up +
            roll = MathF.Atan2(port - starboard, 2f * hb);                              // left side up +
            return true;
        }

        private static float Sample(TerrainWorld world, in SeaState sea, float x, float y, double t, float centre)
        {
            float h = WaterSurface.HeightAt(world, sea, x, y, t);
            return float.IsNaN(h) ? centre : h;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (NV-5, NV-8; MD-C's <see cref="LocomotionClass.Surface"/> row) — a boat: it turns toward the ordered point at its rudder's
    /// rate (less as it slows — no turning on the spot), gathers way and brakes at its acceleration, arrives within the intent's radius (else
    /// <see cref="DefaultArrivalRadiusM"/>), and every tick its hull is placed on the water (<see cref="HullFloat"/>). ⛔ It never enters water shallower than
    /// its draught or dry land: the bow meeting the bed stops it AGROUND (<see cref="NavigationPhase.Aground"/>, <see cref="NavigationResult.FailedBlocked"/>).
    /// Its parameters are the type's <c>Gen.Hull</c> and body (length, beam), read from the TKB.
    /// </summary>
    public sealed class NavalMotionModel : IMotionModel
    {
        /// <summary>An order that states no arrival radius arrives this close (m) — about a hull's length.</summary>
        public const float DefaultArrivalRadiusM = 12f;
        /// <summary>The rudder bites fully from this speed (m/s); below it the turn rate falls with speed.</summary>
        public const float FullRudderMps = 2f;
        /// <summary>The hull's length and beam when the type states no body.</summary>
        public const float DefaultLengthM = 8f, DefaultBeamM = 3f;

        private static readonly HullParamsDto Defaults = new();

        public LocomotionClass Class => LocomotionClass.Surface;

        public void Autonomous(ref MotionFrame f, in NavigationIntent intent, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            bool ordered = intent.Mode is not (NavigationMode.None or NavigationMode.Manual);
            float want = 0f;
            if (ordered)
            {
                var to = intent.FinalDestination - f.Transform.Position;
                var flat = new Vector2(to.X, to.Y);
                float dist = flat.Length();
                float arrive = intent.ArrivalRadius > 0f ? intent.ArrivalRadius : DefaultArrivalRadiusM;
                if (dist <= arrive)
                {
                    speed = Ease(speed, 0f, p.AccelMps2, dt);
                    Move(ref f, yaw, speed, p, length, beam, dt);
                    Report(ref f, in intent, NavigationResult.Arrived, NavigationPhase.Completed);
                    return;
                }
                yaw = Turn(yaw, MathF.Atan2(flat.Y, flat.X), p.TurnRateDeg, speed, dt);
                float top = intent.TargetSpeed > 0f ? MathF.Min(intent.TargetSpeed, p.MaxSpeedMps) : p.MaxSpeedMps;
                want = MathF.Min(top, MathF.Sqrt(2f * MathF.Max(0.1f, p.AccelMps2) * MathF.Max(0f, dist - arrive * 0.5f)));
            }
            speed = Ease(speed, want, p.AccelMps2, dt);
            bool aground = !Move(ref f, yaw, speed, p, length, beam, dt);
            if (ordered) Report(ref f, in intent, aground ? NavigationResult.FailedBlocked : NavigationResult.InProgress,
                                aground ? NavigationPhase.Aground : NavigationPhase.Following);
        }

        /// <summary>The operator's axes: <c>Forward</c> = the throttle (−1 astern … 1 ahead), <c>Yaw</c> = the rudder.</summary>
        public void Manual(ref MotionFrame f, in ManualDrive d, float dt)
        {
            Read(f, out var p, out float length, out float beam);
            float yaw = RotorcraftModel.YawOf(f.Transform.Rotation);
            float speed = Speed(f, yaw);
            float rudder = Math.Clamp(d.Yaw, -1f, 1f);
            float rate = p.TurnRateDeg * MathF.PI / 180f * MathF.Min(1f, MathF.Abs(speed) / FullRudderMps);
            yaw += rudder * rate * dt;
            speed = Ease(speed, Math.Clamp(d.Forward, -0.3f, 1f) * p.MaxSpeedMps, p.AccelMps2, dt);
            Move(ref f, yaw, speed, p, length, beam, dt);
        }

        /// <summary>One step along the heading at <paramref name="speed"/>, the hull put on the water; false (and held, stopped) when the bow would meet
        /// water shallower than the draught or dry land.</summary>
        private static bool Move(ref MotionFrame f, float yaw, float speed, in HullParamsDto p, float length, float beam, float dt)
        {
            var at = f.Transform.Position;
            float flooding = Flood(ref f, in p, dt, out float settled);   // ⭐ CE-13096 (NV-10)
            if (flooding > 0f) speed *= 1f - flooding;                       // waterlogged: slower, stopped when full
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float nx = at.X + c * speed * dt, ny = at.Y + s * speed * dt;
            bool clear = true;
            if (f.Water != null && MathF.Abs(speed) > 1e-4f)
            {
                float lead = MathF.Sign(speed) * length * 0.5f;     // the bow ahead, the stern astern
                if (!Floats(f.Water, nx + c * lead, ny + s * lead, p.DraughtM) || !Floats(f.Water, nx, ny, p.DraughtM))
                {
                    clear = false;
                    nx = at.X; ny = at.Y; speed = 0f;
                }
            }
            float z = at.Z, pitch = 0f, roll = 0f;
            if (f.Water != null && HullFloat.Place(f.Water, f.Sea, nx, ny, yaw, length, beam, f.Time, out float wz, out float wp, out float wr))
            {
                z = wz; pitch = wp; roll = wr;
                if (flooding > 0f)
                {
                    // ⭐ CE-13096 — lower as it floods; full, it goes to the BED (keel on it) at its sink rate, listing; never a fall in one frame
                    float target = flooding < 1f ? flooding * p.FreeboardM : MathF.Max(0f, wz - (f.Water.GroundHeightAt(nx, ny) + p.DraughtM));
                    float rate = flooding < 1f ? MathF.Max(p.FreeboardM / MathF.Max(1f, p.FloodSeconds), 0.02f) : p.SinkRateMps;
                    settled += Math.Clamp(target - settled, -rate * dt, rate * dt);
                    ref var h = ref f.World.GetComponentRW<HullFlooding>(f.Self);
                    h.Settled = settled;
                    z = wz - settled;
                    roll += flooding * p.ListDegrees * (MathF.PI / 180f);
                }
            }
            float vz = dt > 0f ? (z - at.Z) / dt : 0f;
            f.Velocity.Linear = new Vector3(c * speed, s * speed, vz);
            f.Transform.Position = new WorldPoint(nx, ny, z);
            f.Transform.Rotation = BodyGeometry.Rotation(yaw, new RestingPose(0f, new Angle(pitch), new Angle(roll)));
            return clear;
        }

        /// <summary>Whether a hull drawing <paramref name="draught"/> floats at (x, y): water at least that deep.</summary>
        /// <summary>
        /// ⭐⭐ CE-13096 (Water_And_Boats §9f, NV-10) — the hull's water this tick: it floods at <c>(1 − Health/Max) / FloodSeconds</c> per second (a wreck in
        /// <c>FloodSeconds</c>, a scratched hull slowly; nothing pumps it out), its <see cref="HullFlooding"/> added the first time it takes water. Returns the
        /// flooding (0 dry) and how far it had settled.
        /// </summary>
        private static float Flood(ref MotionFrame f, in HullParamsDto p, float dt, out float settled)
        {
            settled = 0f;
            var w = f.World;
            if (!w.IsComponentTypeRegistered<HullFlooding>()) return 0f;
            bool has = w.HasComponent<HullFlooding>(f.Self);
            float flooding = has ? w.GetComponentRO<HullFlooding>(f.Self).Flooding : 0f;
            if (has) settled = w.GetComponentRO<HullFlooding>(f.Self).Settled;
            if (w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(f.Self))
            {
                ref readonly var hp = ref w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(f.Self);
                float lost = hp.Max > 0f ? Math.Clamp(1f - hp.Current / hp.Max, 0f, 1f) : 0f;
                if (lost > 0f) flooding = MathF.Min(1f, flooding + lost / MathF.Max(1f, p.FloodSeconds) * dt);
            }
            if (flooding <= 0f) return 0f;
            if (!has) w.AddComponent(f.Self, new HullFlooding { Flooding = flooding });
            else w.GetComponentRW<HullFlooding>(f.Self).Flooding = flooding;
            return flooding;
        }

        public static bool Floats(TerrainWorld world, float x, float y, float draught)
        {
            var w = TerrainWater.Of(world);
            var pt = new Vector2(x, y);
            return w.Contains(pt) && w.DepthAt(world, pt) >= draught;
        }

        private static float Speed(in MotionFrame f, float yaw)
        {
            var v = f.Velocity.Linear;
            return v.X * MathF.Cos(yaw) + v.Y * MathF.Sin(yaw);   // the way along the heading (astern < 0)
        }

        private static float Ease(float now, float want, float accel, float dt)
        {
            float step = MathF.Max(0.05f, accel) * dt;
            return now + Math.Clamp(want - now, -step, step);
        }

        private static float Turn(float yaw, float toward, float rateDeg, float speed, float dt)
        {
            float rate = rateDeg * MathF.PI / 180f * MathF.Min(1f, MathF.Abs(speed) / FullRudderMps);
            float d = MathF.IEEERemainder(toward - yaw, 2f * MathF.PI);
            return yaw + Math.Clamp(d, -rate * dt, rate * dt);
        }

        private static void Read(in MotionFrame f, out HullParamsDto p, out float length, out float beam)
        {
            p = Defaults; length = DefaultLengthM; beam = DefaultBeamM;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(f.World, f.Self, out var t)) return;
            p = t.GetDescriptor<HullParamsDto>() ?? Defaults;
            if (t.GetDescriptor<BodyGeometryDto>() is { Length: > 0f, Width: > 0f } g) { length = g.Length; beam = g.Width; }
        }

        private static void Report(ref MotionFrame f, in NavigationIntent intent, NavigationResult result, NavigationPhase phase)
        {
            if (!f.World.IsComponentTypeRegistered<NavigationStatus>() || !f.World.HasComponent<NavigationStatus>(f.Self)) return;
            ref var s = ref f.World.GetComponentRW<NavigationStatus>(f.Self);
            s.IntentId = intent.IntentId;
            s.Result = result;
            s.Phase = phase;
            s.ProgressS = 0f;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13094</c> part 2 (MD-B) — moves every SURFACE body this node owns the position of, through its class's model
    /// (<see cref="MotionModelTable"/>) — the Naval domain's twin of <see cref="AirMotionSystem"/>: <c>Mode = Manual</c> with a <see cref="ManualDrive"/> through
    /// <see cref="IMotionModel.Manual"/>, anything else through <see cref="IMotionModel.Autonomous"/> (an idle boat still rides the waves). The water
    /// (terrain, sea state from the global weather, sim time) is read once per tick.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class NavalMotionSystem : IEcsModuleSystem
    {
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<Locomotion>()) return;
            bool intents = repo.IsComponentTypeRegistered<NavigationIntent>();
            bool drives = repo.IsComponentTypeRegistered<ManualDrive>();
            var world = repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            var sea = SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(repo, out _));
            double t = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);
            var query = repo.Query().With<Locomotion>().With<SimTransform>().WithOwned<SimTransform>().With<SimVelocity>().Build();
            foreach (var e in query)
            {
                var cls = repo.GetComponentRO<Locomotion>(e).Class;
                if (Locomotions.DomainOf(cls) != MotionDomain.Naval) continue;
                var model = MotionModelTable.Model(cls);
                if (model == null) continue;
                var intent = intents && repo.HasComponent<NavigationIntent>(e) ? repo.GetComponentRO<NavigationIntent>(e) : default;
                var frame = new MotionFrame(repo, e, ref repo.GetComponentRW<SimTransform>(e), ref repo.GetComponentRW<SimVelocity>(e))
                    { Terrain = terrain, Water = world, Sea = sea, Time = t };
                if (intent.Mode == NavigationMode.Manual && drives && repo.HasComponent<ManualDrive>(e))
                    model.Manual(ref frame, in repo.GetComponentRO<ManualDrive>(e), deltaTime);
                else
                    model.Autonomous(ref frame, in intent, deltaTime);
            }
        }
    }

    /// <summary>⭐ <c>CE-13094</c> part 2 (MD-B) — the NAVAL domain's module, beside <c>GroundKinematicsModule</c> and <see cref="AirMotionModule"/>
    /// (<c>SimHostCoreLogicPack</c>: the SimHost and the editor's Muscle).</summary>
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class NavalMotionModule
    {
        public NavalMotionModule() => PostSimulationSystems = new IEcsModuleSystem[] { new NavalMotionSystem() };

        /// <summary>Systems that run in the PostSimulation phase, in order.</summary>
        public IReadOnlyList<IEcsModuleSystem> PostSimulationSystems { get; }
    }

    /// <summary>
    /// ⭐ <c>CE-13094</c> part 2 — projects <c>Gen.Hull</c>: the navigation contract a behaviour's <c>MoveTo</c> writes and reads
    /// (<see cref="NavigationIntent"/>, <see cref="NavigationStatus"/>), which only ground physics (<c>VehicleKinematicsTkbTranslator</c>) and flight
    /// (<see cref="FlightTkbTranslator"/>) gave until now. The hull's parameters stay in the TKB (read by the model) — no component.
    /// </summary>
    public sealed class HullTkbTranslator : ITkbEntityTranslator
    {
        public IEnumerable<Type> GetConsumedDescriptors() { yield return typeof(HullParamsDto); }

        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(NavigationIntent);
            yield return typeof(NavigationStatus);
        }

        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (template.GetDescriptor<HullParamsDto>() == null) return;
            if (repo.IsComponentTypeRegistered<NavigationIntent>() && !repo.HasComponent<NavigationIntent>(entity)) repo.AddComponent(entity, default(NavigationIntent));
            if (repo.IsComponentTypeRegistered<NavigationStatus>() && !repo.HasComponent<NavigationStatus>(entity)) repo.AddComponent(entity, default(NavigationStatus));
        }
    }
}

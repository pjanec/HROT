using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13161</c> (📄 docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.12; HD-2, HD-5) — a vehicle rigged for an AIRDROP: lashed to its platform under a cluster of three round cargo canopies. Its canopies' figures, how hard it hit,
    /// and how far it is de-rigged. While it is rigged it cannot move (<see cref="Holds"/>). Written by the node that owns its position alone (Muscle group), read everywhere. 0 in a figure = the default.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [DataPolicy(DataPolicy.Default)]   // world state: recorded, and saved (a rigged vehicle is authored; a save mid-drop keeps its de-rig) — CE-13161, K-11
    [ComponentId(GlobalComponentIds.CargoRig)]
    public struct CargoRig
    {
        /// <summary>Its sink under all three canopies · the touchdown speed its platform is rated for (m/s).</summary>
        public float SinkMps, RatedMps;
        /// <summary>How long two men take to free it (s): 600 by default; a demo states less.</summary>
        public float DeRigSeconds;
        /// <summary>0 rigged … 1 free.</summary>
        public float DeRigged01;
        /// <summary>The vertical speed it touched down with (m/s; 0 = not dropped yet).</summary>
        public float TouchdownMps;
        /// <summary>Of its three canopies, those that do not open.</summary>
        public byte FailedCanopies;

        public const float DefaultSinkMps = 8f, DefaultRatedMps = 8.5f, DefaultDeRigSeconds = 600f;
        public const int Canopies = 3;

        public readonly float Sink => SinkMps > 0f ? SinkMps : DefaultSinkMps;
        public readonly float Rated => RatedMps > 0f ? RatedMps : DefaultRatedMps;
        public readonly float Seconds => DeRigSeconds > 0f ? DeRigSeconds : DefaultDeRigSeconds;

        /// <summary>Is <paramref name="vehicle"/> still lashed to its platform? It does not move then, whoever drives it.</summary>
        public static bool Holds(EntityRepository world, Entity vehicle)
            => world.IsComponentTypeRegistered<CargoRig>() && world.HasComponent<CargoRig>(vehicle) && world.GetComponentRO<CargoRig>(vehicle).DeRigged01 < 1f;
    }

    /// <summary>⭐⭐ <c>CE-13161</c> — a rigged vehicle's descent (<see cref="DescentKind.CargoDrop"/>), part of <see cref="ParachuteModel"/>: pulled aft over the ramp, the canopies opening, down with the wind. Nobody steers it (§11.8 A6).</summary>
    public static class CargoDrop
    {
        /// <summary>The extraction: how hard the drogue pulls it aft (m/s²) · how long the canopies take to open (s) · the terminal speed with none open (m/s) · how long a landed load still counts as a descent (s).</summary>
        public const float ExtractionMps2 = 6f, OpenSeconds = 4f, FreeFallMps = 60f, LandingSeconds = 2f;

        /// <summary>⭐ <c>CE-13162</c> (§11.8 A4) — releases <paramref name="vehicle"/> from the hold it stands in: it is no longer <c>Aboard</c>, and starts its descent from its place there. Refused for one that is not in
        /// <paramref name="carrier"/>'s hold, not rigged, or coming down already.</summary>
        public static bool Release(EntityRepository world, Entity vehicle, Entity carrier, double at)
        {
            if (!world.IsAlive(vehicle) || !world.IsAlive(carrier) || !CargoRig.Holds(world, vehicle)) return false;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() || !world.HasComponent<Fdp.Toolkit.Terrain.Aboard>(vehicle)) return false;
            var place = world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(vehicle);
            if (place.Frame.Resolve(world) != carrier || world.HasComponent<Descent>(vehicle)) return false;
            world.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(vehicle);
            return Start(world, vehicle, carrier, place.Local, at);
        }

        /// <summary>The release of a load standing at <paramref name="local"/> in <paramref name="carrier"/>'s frame. ⛔ Only on the node that owns the vehicle's position.</summary>
        public static bool Start(EntityRepository world, Entity vehicle, Entity carrier, Vector3 local, double at)
        {
            if (!world.IsAlive(vehicle) || !world.IsComponentTypeRegistered<Descent>()) return false;
            var d = new Descent { Kind = DescentKind.CargoDrop, Phase = DescentPhase.Exit, Canopy = CanopyKind.Round, Anchor = carrier, PhaseSince = (SimInstant)at, Target = local };
            if (world.HasComponent<Descent>(vehicle)) world.GetComponentRW<Descent>(vehicle) = d; else world.AddComponent(vehicle, d);
            return true;
        }

        public static void Step(ref MotionFrame f, ref Descent d, double now, Vector2 wind, float surface, float dt)
        {
            var world = f.World;
            var rig = world.IsComponentTypeRegistered<CargoRig>() && world.HasComponent<CargoRig>(f.Self) ? world.GetComponentRO<CargoRig>(f.Self) : default;
            var v = f.Velocity.Linear;
            switch (d.Phase)
            {
                case DescentPhase.Landed:
                    f.Velocity.Linear = Vector3.Zero;
                    return;
                case DescentPhase.Exit when Carrier(world, d.Anchor, out var at, out var rot, out var carrierV):
                {
                    // on its rollers down the hold: it keeps its place across and its height, and goes aft in the CARRIER's frame until it is clear of the ramp's lip
                    //   (its start there is remembered: measured each frame against a carrier that has moved, or not yet, it would slip a metre a frame at 67 m/s)
                    float t = (float)(now - (double)d.PhaseSince), aft = ExtractionMps2 * t;
                    var local = d.Target - new Vector3(0.5f * aft * t, 0f, 0f);
                    f.Transform.Position = at + Vector3.Transform(local, rot);
                    f.Transform.Rotation = rot;
                    f.Velocity.Linear = carrierV + Vector3.Transform(new Vector3(-aft, 0f, 0f), rot);
                    if (local.X <= LipX(world, d.Anchor)) DescentRules.SetPhase(ref d, DescentPhase.Deploying, now);
                    return;
                }
                case DescentPhase.Exit:                                      // its aircraft is gone: it falls out of it
                    DescentRules.SetPhase(ref d, DescentPhase.Deploying, now);
                    break;
            }

            int open = CargoRig.Canopies - Math.Min((int)rig.FailedCanopies, CargoRig.Canopies);
            float sink = open == 0 ? FreeFallMps : rig.Sink * MathF.Sqrt(CargoRig.Canopies / (float)open);   // the drag is the canopies' area
            float full = open == 0 ? 0f : d.Phase == DescentPhase.Deploying ? Math.Clamp((float)(now - (double)d.PhaseSince) / OpenSeconds, 0f, 1f) : 1f;
            float k = MathF.Min(1f, 3f * full * dt / (OpenSeconds * 0.5f));
            float fall = DescentRules.Gravity * (1f - MathF.Min(1f, v.Z * v.Z / (FreeFallMps * FreeFallMps)));
            float vz = v.Z < -sink ? v.Z + (-sink - v.Z) * k - fall * (1f - full) * dt : MathF.Max(-sink, v.Z - fall * dt);
            float drift = MathF.Min(1f, (0.3f + 3f * full) * dt / OpenSeconds);
            var h = new Vector2(v.X, v.Y) + (wind - new Vector2(v.X, v.Y)) * drift;
            if (d.Phase == DescentPhase.Deploying && now - (double)d.PhaseSince >= OpenSeconds) DescentRules.SetPhase(ref d, DescentPhase.Canopy, now);
            f.Transform.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, RotorcraftModel.YawOf(f.Transform.Rotation));   // it hangs level

            var p = f.Transform.Position + new Vector3(h, vz) * dt;
            if (p.Z > surface) { f.Transform.Position = p; f.Velocity.Linear = new Vector3(h, vz); return; }
            f.Transform.Position = new Vector3(p.X, p.Y, surface);
            f.Velocity.Linear = Vector3.Zero;
            DescentRules.SetPhase(ref d, DescentPhase.Landed, now);
            TouchDown(world, f.Self, rig, -vz);
        }

        /// <summary>⭐ §11.8 A7 — the platform takes a touchdown up to its rating; above it the vehicle is damaged: at least half its health (it will not drive), all of it at one and a half times the rating.</summary>
        public static float DamageShare(float touchdown, float rated) => touchdown <= rated ? 0f : MathF.Min(1f, 0.5f + (touchdown - rated) / rated);

        private static void TouchDown(EntityRepository world, Entity vehicle, in CargoRig rig, float speed)
        {
            if (world.IsComponentTypeRegistered<CargoRig>() && world.HasComponent<CargoRig>(vehicle)) world.GetComponentRW<CargoRig>(vehicle).TouchdownMps = speed;
            float share = DamageShare(speed, rig.Rated);
            if (share <= 0f || !world.Bus.IsRegistered<DamageAssessedEvent>() || !world.IsComponentTypeRegistered<Health>() || !world.HasComponent<Health>(vehicle)) return;
            world.Bus.Publish(new DamageAssessedEvent { HitEntity = vehicle, TotalDamage = share * world.GetComponentRO<Health>(vehicle).Max });
        }

        private static bool Carrier(EntityRepository world, Entity carrier, out Vector3 at, out Quaternion rotation, out Vector3 velocity)
        {
            at = velocity = default; rotation = Quaternion.Identity;
            if (carrier.IsNull || !world.IsAlive(carrier) || !world.HasComponent<SimTransform>(carrier)) return false;
            ref readonly var t = ref world.GetComponentRO<SimTransform>(carrier);
            at = t.Position; rotation = t.Rotation;
            if (world.HasComponent<SimVelocity>(carrier)) velocity = world.GetComponentRO<SimVelocity>(carrier).Linear;
            return true;
        }

        /// <summary>Where, along the carrier, a load is clear of it: its rear ramp's lip (<see cref="VehicleOpeningsDto"/>), else 10 m behind its origin.</summary>
        private static float LipX(EntityRepository world, Entity carrier)
        {
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, carrier, out var t) || t.GetDescriptor<VehicleOpeningsDto>() is not { } ways) return -10f;
            for (int i = 0; i < ways.Openings.Count; i++)
                if (ways.Openings[i] is { Kind: OpeningKind.Ramp, LengthM: > 0f } ramp && MathF.Abs(ramp.FacingDegrees - 180f) < 1f) return ramp.HingeX - ramp.LengthM;
            return -10f;
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13161</c> (HD-5, §11.8 B6) — frees a dropped vehicle: while at least <see cref="Men"/> living men of its side stand within <see cref="ReachM"/> of it, on the ground, its <see cref="CargoRig.DeRigged01"/> rises to 1 over its time.
    /// On the node that owns its position, so one writer. A steady frame allocates nothing; with no rigged vehicle on the ground it reads nobody.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class CargoRigSystem : IEcsModuleSystem
    {
        public const int Men = 2;
        public const float ReachM = 5f;
        private EntityQuery? _rigs, _people;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (deltaTime <= 0f || view is not EntityRepository repo || !repo.IsComponentTypeRegistered<CargoRig>() || !repo.IsComponentTypeRegistered<EntityInfo>()) return;
            _rigs ??= repo.Query().With<CargoRig>().With<SimTransform>().WithOwned<SimTransform>().Build();
            foreach (var e in _rigs)
            {
                if (repo.GetComponentRO<CargoRig>(e) is { DeRigged01: >= 1f } or { TouchdownMps: <= 0f }) continue;   // free already, or not down yet
                if (repo.IsComponentTypeRegistered<Descent>() && repo.HasComponent<Descent>(e)) continue;
                if (MenBeside(repo, e) < Men) continue;
                ref var rig = ref repo.GetComponentRW<CargoRig>(e);
                rig.DeRigged01 = MathF.Min(1f, rig.DeRigged01 + deltaTime / rig.Seconds);
            }
        }

        private int MenBeside(EntityRepository repo, Entity vehicle)
        {
            var at = repo.GetComponentRO<SimTransform>(vehicle).Position.AsVector3;
            var side = repo.HasComponent<EntityInfo>(vehicle) ? repo.GetComponentRO<EntityInfo>(vehicle).ForceId : default;
            _people ??= repo.Query().With<EntityInfo>().With<SimTransform>().With<Health>().Build();
            int n = 0;
            foreach (var m in _people)
            {
                if (m == vehicle || Vector3.DistanceSquared(repo.GetComponentRO<SimTransform>(m).Position.AsVector3, at) > ReachM * ReachM) continue;
                if (Locomotions.Of(repo, m) != LocomotionClass.Pedestrian || repo.GetComponentRO<Health>(m).Current <= 0f || repo.GetComponentRO<EntityInfo>(m).ForceId != side) continue;
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(m)) continue;
                if (++n >= Men) break;
            }
            return n;
        }
    }
}

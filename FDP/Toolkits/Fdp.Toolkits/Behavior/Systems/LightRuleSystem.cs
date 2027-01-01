using System;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-4670</c> (VA-S3, VA-3; 📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §3 VA-3, §4) — THE light rule, on the node owning a
    /// vehicle's <c>dtVehicleLights</c> (its Brain group — the crew decides): each light group of its type (<see cref="VehicleLightsCatalog"/>) is on by
    /// discipline × darkness × engine — road lights (head / tail) under <see cref="LightDiscipline.Normal"/> when it is DARK (the weather's relative light below
    /// <see cref="DarkBelow"/>, the CE-3229 curve's full-light point, R-3017) and the engine runs (<see cref="HeatSource"/> Idle / Running); the convoy marker
    /// instead under <see cref="LightDiscipline.Convoy"/>; an aircraft's nav + anti-collision whenever its engine runs, day or night, unless blacked out / off.
    /// ⛔ Brake lights are never stored (a reader derives them from deceleration); ⏳ interior, searchlight (an order) and landing (near the ground) are not
    /// switched yet; ⏳ the discipline from an SOP / ROE / order (behaviors) — today it is authored, or ⭐ switched by a station (<see cref="LightsRequestEvent"/>, a
    /// request to this owner — applied at once, the mask with it). Evaluated every <see cref="StepSeconds"/>; writes only on a
    /// change. First sight ADDS the component with its final value (D-31). ⭐ Parallel contract: serial; writes only vehicles whose lights this node owns. 0 B
    /// per steady frame.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class LightRuleSystem : IEcsModuleSystem
    {
        /// <summary>NED's <c>dtVehicleLights</c> — the lights are published under this key (the Brain group). ⚠ The wire states it too (a rail pins both).</summary>
        public const long DescriptorOrdinal = 244;

        /// <summary>Relative light below which road lights go on (the CE-3229 curve is full at 0.3 — R-3017).</summary>
        public const float DarkBelow = 0.3f;

        /// <summary>The rule is evaluated this often (s of sim time).</summary>
        public const double StepSeconds = 0.5;

        /// <summary>⭐ CE-13297 — the siren sounds only while the vehicle moves faster than this (m/s).</summary>
        public const float SirenMovingMps = 0.5f;
        /// <summary>⭐ CE-3936 — once sounding it KEEPS down to this speed: hysteresis, so stop-and-go in a jam does not wail on-off every few seconds.</summary>
        public const float SirenKeepMps = 0.2f;
        /// <summary>⭐ CE-3936 — a responding car that stops mid-drive (pulling out of its bay, a red light, the jam) keeps its siren this long; standing longer is
        /// being STUCK: beacon only. An arrived car (its drive done) is silent at once.</summary>
        public const double SirenQuietAfterSeconds = 8d;

        private static readonly long LightsKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(DescriptorOrdinal, 0);

        /// <summary>Light switches this node applied (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of light requests applied")]
        public long Requests { get; private set; }

        /// <summary>True when this node writes <paramref name="vehicle"/>'s lights (the <c>dtVehicleLights</c> owner) — the transport's owner test too. ⛔ A ghost
        /// (a replica whose master has not arrived) is never ours.</summary>
        public static bool OwnsLights(EntityRepository repo, Entity vehicle)
        {
            if (!repo.IsAlive(vehicle)) return false;
            if (!(repo.IsComponentTypeRegistered<NetworkAuthority>() && repo.HasComponent<NetworkAuthority>(vehicle))
                && repo.GetLifecycleState(vehicle) == EntityLifecycle.Ghost) return false;
            return Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, vehicle, LightsKey);
        }
        private EntityQuery? _vehicles;
        private EntityRepository? _for;
        [Fdp.Core.WorldDerived("step-gate reset on world change (63); derived from sim time")]
        private long _lastStep = long.MinValue;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<VehicleLights>() || !repo.IsComponentTypeRegistered<TkbIdentity>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return;   // the recording holds what the owner wrote
            if (!ReferenceEquals(repo, _for) || _vehicles == null)
            {
                _for = repo;
                _vehicles = repo.Query().With<TkbIdentity>().With<SimTransform>().Build();
                _lastStep = long.MinValue;
            }
            if (!repo.HasSingletonUnmanaged<GlobalTime>() || !repo.HasSingletonManaged<ITkbDatabase>() || repo.GetSingletonManaged<ITkbDatabase>() is not { } tkb) return;
            double now = repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime;
            bool sources = repo.IsComponentTypeRegistered<HeatSource>();
            if (repo.Bus.IsRegistered<LightsRequestEvent>()) ApplyRequests(repo, tkb, now, sources);
            long step = (long)Math.Floor(now / StepSeconds);
            if (step == _lastStep) return;
            _lastStep = step;

            foreach (var v in _vehicles!)
            {
                if (!tkb.TryGetByType(repo.GetComponentRO<TkbIdentity>(v).TkbType, out var type)) continue;
                var lights = VehicleLightsCatalog.Of(type);
                if (lights.Length == 0 || !Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(repo, v, LightsKey)) continue;
                bool has = repo.HasComponent<VehicleLights>(v);
                var discipline = has ? repo.GetComponentRO<VehicleLights>(v).Discipline : LightDiscipline.Normal;
                byte emergency = EmergencyOf(repo, v, type, discipline, has ? repo.GetComponentRO<VehicleLights>(v).Emergency : (byte)0,
                                             has ? repo.GetComponentRO<VehicleLights>(v).SirenHeldSince : 0d, now, out double held);
                uint mask = Evaluate(repo, v, lights, discipline, sources, emergency);
                if (has) mask |= Searchlights.Kept(repo, v, lights, discipline, repo.GetComponentRO<VehicleLights>(v).OnMask);   // ⭐ CE-13411 — a searchlight is the crew's switch

                if (!has)
                {
                    repo.AddComponent(v, new VehicleLights { OnMask = mask, Discipline = discipline, Since = now, Emergency = emergency });   // its final value (D-31)
                    continue;
                }
                ref readonly var cur = ref repo.GetComponentRO<VehicleLights>(v);
                if (cur.OnMask == mask && cur.Emergency == emergency && cur.SirenHeldSince == held) continue;
                bool masked = cur.OnMask != mask;
                ref var rw = ref repo.GetComponentRW<VehicleLights>(v);
                rw.Emergency = emergency;
                rw.SirenHeldSince = held;
                if (masked) { rw.OnMask = mask; rw.Since = now; }
            }
        }

        /// <summary>⭐ CE-13297 (§6g) — the emergency byte of a vehicle: only a type carrying <c>Gen.EmergencyService</c>; beacon = the crew's switch OR a priority
        /// drive; siren = the beacon AND moving with priority. A blackout (or switched off) shows and sounds nothing; the switch is kept.</summary>
        private static byte EmergencyOf(EntityRepository repo, Entity v, TkbTemplate type, LightDiscipline discipline, byte previous, double heldSince, double now, out double held)
        {
            held = 0d;
            if (type.GetDescriptor<EmergencyServiceDto>() == null) return 0;
            byte result = (byte)(previous & (VehicleLights.BeaconSwitchBit | VehicleLights.SirenSwitchBit));   // ⭐ CE-3936 — both crew switches are kept
            if (discipline is LightDiscipline.Blackout or LightDiscipline.Off) return result;
            bool priority = DrivingWithPriority(repo, v);
            if (result != 0 || priority) result |= VehicleLights.BeaconBit;
            bool responding = priority || (result & VehicleLights.SirenSwitchBit) != 0;   // ⭐ CE-3936 — a priority move, or a crew responding (its siren switch)
            if (responding && repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(v))
            {
                var velocity = repo.GetComponentRO<SimVelocity>(v).Linear;
                bool was = (previous & VehicleLights.SirenBit) != 0;
                float v2 = velocity.X * velocity.X + velocity.Y * velocity.Y, at = was ? SirenKeepMps : SirenMovingMps;
                if (v2 > at * at) result |= VehicleLights.SirenBit;
                else if (was && DriveInProgress(repo, v))   // ⭐ CE-3936 — a stop mid-drive: held, until it is being stuck
                {
                    held = heldSince > 0d ? heldSince : Math.Max(now, 1e-6);
                    if (now - held < SirenQuietAfterSeconds) result |= VehicleLights.SirenBit;
                }
            }
            return result;
        }

        /// <summary>⭐ CE-3936 — a move of any road use that is not finished (the car is on its way, only stopped).</summary>
        private static bool DriveInProgress(EntityRepository repo, Entity v)
        {
            if (!repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.HasComponent<NavigationIntent>(v)) return false;
            ref readonly var intent = ref repo.GetComponentRO<NavigationIntent>(v);
            if (intent.Mode == NavigationMode.None) return false;
            if (!repo.IsComponentTypeRegistered<NavigationStatus>() || !repo.HasComponent<NavigationStatus>(v)) return true;
            ref readonly var status = ref repo.GetComponentRO<NavigationStatus>(v);
            return status.IntentId != intent.IntentId || status.Result == NavigationResult.InProgress;
        }

        /// <summary>A move with <see cref="RoadUse.InTrafficPriority"/> that is not finished.</summary>
        private static bool DrivingWithPriority(EntityRepository repo, Entity v)
        {
            if (!repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.HasComponent<NavigationIntent>(v)) return false;
            ref readonly var intent = ref repo.GetComponentRO<NavigationIntent>(v);
            if (intent.Mode == NavigationMode.None || NavigationConstants.RoadUseOf(intent.Flags) != RoadUse.InTrafficPriority) return false;
            if (!repo.IsComponentTypeRegistered<NavigationStatus>() || !repo.HasComponent<NavigationStatus>(v)) return true;
            ref readonly var status = ref repo.GetComponentRO<NavigationStatus>(v);
            return status.IntentId != intent.IntentId || status.Result == NavigationResult.InProgress;
        }

        /// <summary>⭐ <c>CE-13411</c> — is it dark where <paramref name="v"/> is: the light rule's own darkness.</summary>
        public static bool Dark(EntityRepository repo, Entity v)
            => Fdp.Toolkit.Perception.Sensors.PerceptionWeather.TrySample(repo, v, out var w) && w.RelativeLight < DarkBelow;

        private static uint Evaluate(EntityRepository repo, Entity v, LightDto[] lights, LightDiscipline discipline, bool sources, byte emergency)
        {
            bool engine = sources && repo.HasComponent<HeatSource>(v) && repo.GetComponentRO<HeatSource>(v).State is HeatSourceState.Idle or HeatSourceState.Running;
            bool dark = Dark(repo, v);
            return MaskOf(lights, discipline, dark, engine, (emergency & VehicleLights.BeaconBit) != 0, Fdp.Toolkit.Civilians.TaxiJob.FreeAt(repo, v));
        }

        /// <summary>⭐ VA-3 — a station's switch: set the discipline of a vehicle whose lights this node owns, and its mask by the rule at once (added with its
        /// final value when the vehicle has no lights yet, D-31). Others' requests were carried to their owner by the transport.</summary>
        private void ApplyRequests(EntityRepository repo, ITkbDatabase tkb, double now, bool sources)
        {
            var events = repo.ReadEvents<LightsRequestEvent>();
            for (int e = 0; e < events.Length; e++)
            {
                ref readonly var req = ref events[e];
                var v = req.Vehicle;
                if (!OwnsLights(repo, v) || !repo.HasComponent<TkbIdentity>(v) || !tkb.TryGetByType(repo.GetComponentRO<TkbIdentity>(v).TkbType, out var type)) continue;
                var lights = VehicleLightsCatalog.Of(type);
                if (lights.Length == 0) continue;
                bool has = repo.HasComponent<VehicleLights>(v);
                var discipline = has ? repo.GetComponentRO<VehicleLights>(v).Discipline : LightDiscipline.Normal;
                byte previous = has ? repo.GetComponentRO<VehicleLights>(v).Emergency : (byte)0;
                if (req.Beacon == BeaconSwitch.Keep) discipline = req.Discipline;
                else
                {
                    if (type.GetDescriptor<EmergencyServiceDto>() == null) continue;
                    previous = (byte)(req.Beacon == BeaconSwitch.On ? previous | VehicleLights.BeaconSwitchBit : previous & ~VehicleLights.BeaconSwitchBit);
                }
                byte emergency = EmergencyOf(repo, v, type, discipline, previous, has ? repo.GetComponentRO<VehicleLights>(v).SirenHeldSince : 0d, now, out double held);
                uint mask = Evaluate(repo, v, lights, discipline, sources, emergency);
                if (has) mask |= Searchlights.Kept(repo, v, lights, discipline, repo.GetComponentRO<VehicleLights>(v).OnMask);
                Requests++;
                if (!has)
                {
                    repo.AddComponent(v, new VehicleLights { OnMask = mask, Discipline = discipline, Since = now, Emergency = emergency });
                    continue;
                }
                ref var rw = ref repo.GetComponentRW<VehicleLights>(v);
                rw.Discipline = discipline;
                rw.Emergency = emergency;
                rw.SirenHeldSince = held;
                if (rw.OnMask != mask) { rw.OnMask = mask; rw.Since = now; }
            }
        }

        /// <summary>⭐ The rule, pure (the test seam): which of <paramref name="lights"/> are on under <paramref name="discipline"/>, darkness and the engine.</summary>
        /// <param name="beacon">⭐ CE-13297 — the emergency beacon is lit: its group is on with the engine off too.</param>
        /// <param name="free">⭐ CE-13444 (T-7) — a taxi with no fare: its roof sign is lit, day and night.</param>
        public static uint MaskOf(LightDto[] lights, LightDiscipline discipline, bool dark, bool engine, bool beacon = false, bool free = false)
        {
            uint mask = 0;
            if (discipline is LightDiscipline.Blackout or LightDiscipline.Off) return 0;
            for (int i = 0; i < lights.Length && i < 32; i++)
            {
                bool on = lights[i].Kind switch
                {
                    LightKind.EmergencyBeacon => beacon,
                    LightKind.TaxiSign => free,
                    LightKind.Head or LightKind.Tail => engine && dark && discipline == LightDiscipline.Normal,
                    LightKind.Convoy => engine && dark && discipline == LightDiscipline.Convoy,
                    LightKind.Nav or LightKind.AntiCollision => engine,
                    _ => false,   // brake derived; the searchlight is its crew's (Searchlights, CE-13411); interior, landing ⏳
                };
                if (on) mask |= 1u << i;
            }
            return mask;
        }
    }
}

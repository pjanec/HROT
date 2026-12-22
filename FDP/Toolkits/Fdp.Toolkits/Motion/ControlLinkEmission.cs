using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Radar;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13068</c> slice 2 (📄 docs/designs/modern-front/DESIGN_Combat_Ugv.md UG-11, R-4415's rule) — A ROBOT'S CONTROL LINK IS AN EMITTER: while a ground robot
    /// on a RADIO link (not a fibre) is DRIVEN — moving with its link up — its operator's STATION (the device flying it, else its drone HQ: the cell, R-4409;
    /// <see cref="DroneHqs.StationOf"/>) radiates a <see cref="RadarEmission"/> (<see cref="RadarMode.Link"/>, <see cref="RadarEmitterClass.ControlLink"/>), so the ONE
    /// direction finding (<c>EmitterLocatingSystem</c>, 30 s continuous) fixes the CELL. Stopped, lost or no robot driven ⇒ the station goes quiet (its clock restarts).
    /// ⚠ "driven" = moving with a live link until the ground remote-pilot mode (UG-6, behaviors' CE-13069) gives an explicit one. Air drones' links are not emitters (UG-11 is the robots').
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class ControlLinkEmissionSystem : IEcsModuleSystem
    {
        /// <summary>Faster than this (m/s) a robot is being driven.</summary>
        public const float DrivenMps = 0.5f;

        private readonly bool _gateOnAuthority;
        private EntityQuery? _robots, _emitters;
        private EntityRepository? _queryFor;
        [Fdp.Core.FrameScratch("the stations driven this tick: cleared and refilled each tick")]
        private readonly List<(Entity Station, float RangeM)> _on = new();

        public ControlLinkEmissionSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<RadarEmission>() || !repo.IsComponentTypeRegistered<DroneLink>()
                || !repo.IsComponentTypeRegistered<RadioLink>()) return;
            if (!ReferenceEquals(_queryFor, repo))
            {
                _robots = repo.Query().With<DroneLink>().With<RadioLink>().With<SimTransform>().Build();
                _emitters = repo.Query().With<RadarEmission>().Build();
                _queryFor = repo;
            }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            bool velocities = repo.IsComponentTypeRegistered<SimVelocity>();
            DroneJamming.PrepareFrame(repo);   // the fibre share this frame (IsFibre reads it; none prepared ⇒ every link reads as fibre)
            _on.Clear();
            foreach (var r in _robots!)
            {
                if (Locomotions.IsAircraft(repo, r) || repo.GetComponentRO<RadioLink>(r).Lost != 0) continue;   // UG-11 is the robots'; a lost link carries nothing
                if (!velocities || !repo.HasComponent<SimVelocity>(r) || repo.GetComponentRO<SimVelocity>(r).Linear.LengthSquared() <= DrivenMps * DrivenMps) continue;
                if (DroneJamming.IsFibre(repo, r)) continue;   // a fibre radiates nothing
                var (station, at) = DroneHqs.StationOf(repo, r);
                if (station.IsNull || at == null) continue;
                bool known = false;
                for (int i = 0; i < _on.Count; i++) if (_on[i].Station == station) { known = true; break; }
                if (!known) _on.Add((station, RemoteLinks.RangeOf(repo, r)));
            }
            for (int i = 0; i < _on.Count; i++)
            {
                var (station, range) = _on[i];
                if (repo.HasComponent<RadarEmission>(station))
                {
                    var was = repo.GetComponentRO<RadarEmission>(station);
                    if (was.EmitterClass != RadarEmitterClass.ControlLink && was.Mode != RadarMode.Off) continue;   // its own radar / jammer: never overwritten
                    if (_gateOnAuthority && !repo.HasAuthority<RadarEmission>(station)) continue;
                }
                RadarEmissions.Set(repo, station, RadarMode.Link, Entity.Null, RadarEmitterClass.ControlLink, range, now);
            }
            foreach (var e in _emitters!)
            {
                var em = repo.GetComponentRO<RadarEmission>(e);
                if (em.EmitterClass != RadarEmitterClass.ControlLink || em.Mode != RadarMode.Link) continue;
                bool driven = false;
                for (int i = 0; i < _on.Count; i++) if (_on[i].Station == e) { driven = true; break; }
                if (driven || (_gateOnAuthority && !repo.HasAuthority<RadarEmission>(e))) continue;
                RadarEmissions.Set(repo, e, RadarMode.Off, Entity.Null, RadarEmitterClass.ControlLink, em.RangeM, now);
            }
        }
    }
}

using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Perception.Radar
{
    /// <summary>
    /// ⭐ <c>CE-5109</c> — a SURVEILLANCE radar radiates: a unit whose type carries a radar and no weapon (only countermeasures) — a search radar truck, a ship's
    /// radar — starts in <see cref="RadarMode.Search"/> (📐 found by <c>sp-radar-horizon</c>: the only writers of the record were the radar SAM's and the fighter's
    /// behaviours, so a radar truck never saw anything). A type with a weapon mount manages its own emissions (the SAM's EMCON and relocation, the fighter's
    /// track) and is left alone; so is any unit that already has a record — a radar switched off by a behaviour stays off. On the node that owns the record
    /// (<c>gateOnAuthority</c>), like the jammer that starts on (<c>JammerEmissionSystem</c>). Serial (it adds a component); a steady frame allocates nothing.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class SurveillanceRadarSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private readonly Dictionary<long, float> _rangeOfType = new();   // 0 = not a surveillance radar
        private EntityQuery? _typed;
        private EntityRepository? _queryFor;

        public SurveillanceRadarSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<RadarEmission>() || !repo.IsComponentTypeRegistered<TkbIdentity>()
                || !repo.HasSingletonManaged<ITkbDatabase>() || repo.GetSingletonManaged<ITkbDatabase>() is not { } db) return;
            if (!ReferenceEquals(_queryFor, repo)) { _typed = repo.Query().With<TkbIdentity>().With<SimTransform>().Build(); _queryFor = repo; }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            foreach (var e in _typed!)
            {
                long type = (long)repo.GetComponentRO<TkbIdentity>(e).TkbType;
                if (!_rangeOfType.TryGetValue(type, out float range))
                    _rangeOfType[type] = range = db.TryGetByType(type, out var t) && t != null ? SurveillanceRange(t) : 0f;
                if (range <= 0f || repo.HasComponent<RadarEmission>(e)) continue;
                if (_gateOnAuthority && !repo.HasAuthority<RadarEmission>(e)) continue;
                RadarEmissions.Set(repo, e, RadarMode.Search, Entity.Null, RadarEmitterClass.Unknown, range, now);
            }
        }

        /// <summary>The type's radar range when it is a surveillance radar (a radar, and no mount that is a weapon), else 0.</summary>
        public static float SurveillanceRange(TkbTemplate template)
        {
            var sensors = template.GetDescriptor<SensorCapabilitiesDto>()?.Sensors;
            if (sensors == null) return 0f;
            float range = 0f;
            for (int i = 0; i < sensors.Count; i++)
                if (sensors[i].Kind == Components.SensorModality.Radar && sensors[i].Radar is { } radar) range = radar.Range;
            if (range <= 0f) return 0f;
            var mounts = template.GetDescriptor<WeaponSuiteDto>()?.Mounts;
            if (mounts != null)
                for (int i = 0; i < mounts.Count; i++)
                    if (mounts[i].Category != WeaponCategory.Countermeasure) return 0f;
            return range;
        }
    }
}

using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Radar;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13044</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §6, §11 R-1 / R-5 / U-2) — a jammer TRANSMITS through the ONE emission record
    /// (<see cref="RadarEmission"/>, <see cref="RadarMode.Jam"/>, <see cref="RadarEmitterClass.Jammer"/>), so the ONE direction finding (<c>EmitterLocatingSystem</c>)
    /// locates it after 30 s like a radar, and <see cref="DroneJamming"/> counts it only while it transmits. ⛔ No second state (<c>JammerState</c> / <c>EmitterFix</c>
    /// were dropped by R-1). <see cref="Switch"/> is SERIAL: a behaviour calls it from a follow-up (<c>BatchContext.Later</c>, R-5).
    /// </summary>
    public static class JammerEmissions
    {
        /// <summary>Is <paramref name="jammer"/> transmitting (its record says <see cref="RadarMode.Jam"/>)? False with no record. Reads its own component only.</summary>
        public static bool Transmits(EntityRepository repo, Entity jammer)
            => repo.HasComponent<RadarEmission>(jammer) && repo.GetComponentRO<RadarEmission>(jammer).Mode == RadarMode.Jam;

        /// <summary>
        /// Switches <paramref name="jammer"/> on or off (its TKB <see cref="JammerDto.RadiusM"/> is the record's range). ⛔ SERIAL only — it writes the jammer's record;
        /// switched on, the direction finding's clock starts again (<see cref="RadarEmission.OnSince"/>). False when the world has no record or it is no jammer.
        /// </summary>
        public static bool Switch(EntityRepository repo, Entity jammer, bool on, double now)
        {
            if (!repo.IsComponentTypeRegistered<RadarEmission>() || jammer.IsNull || !repo.IsAlive(jammer)) return false;
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, jammer, out var t) || t.GetDescriptor<JammerDto>() is not { } dto) return false;
            return RadarEmissions.Set(repo, jammer, on ? RadarMode.Jam : RadarMode.Off, Entity.Null, RadarEmitterClass.Jammer, dto.RadiusM, now);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13044</c> — on the node that owns the record (the brain group, <c>gateOnAuthority</c>): a live jammer whose type <see cref="JammerDto.StartsOn"/> (a vehicle's, the
    /// post's) and that has NO record yet starts transmitting — once; a record already there (switched off by a behaviour) is never overridden. A hand-held jammer starts
    /// silent. Serial (it adds a component). ⛔⛔ Hot path (R-2084): the query is built once, the type cache fills once, a steady frame allocates nothing.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class JammerEmissionSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;
        private readonly Dictionary<long, bool> _startsOnOfType = new();   // the type is a jammer that starts on
        private EntityQuery? _typed;
        private EntityRepository? _queryFor;

        public JammerEmissionSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<RadarEmission>() || !repo.IsComponentTypeRegistered<TkbIdentity>()
                || !repo.HasSingletonManaged<ITkbDatabase>() || repo.GetSingletonManaged<ITkbDatabase>() is not { } db) return;
            if (!ReferenceEquals(_queryFor, repo)) { _typed = repo.Query().With<TkbIdentity>().With<SimTransform>().Build(); _queryFor = repo; }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0;
            foreach (var e in _typed!)
            {
                long type = (long)repo.GetComponentRO<TkbIdentity>(e).TkbType;
                if (!_startsOnOfType.TryGetValue(type, out bool starts))
                {
                    starts = db.TryGetByType(type, out var t) && t?.GetDescriptor<JammerDto>() is { StartsOn: true };
                    _startsOnOfType[type] = starts;
                }
                if (!starts || repo.HasComponent<RadarEmission>(e)) continue;
                if (_gateOnAuthority && !repo.HasAuthority<RadarEmission>(e)) continue;
                JammerEmissions.Switch(repo, e, on: true, now);
            }
        }
    }
}

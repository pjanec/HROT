using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3901</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-3, W-5, W-6) — where each lit WATER stream lands, on the node that writes the fire
    /// records (SimHost's <c>DamageAssessmentModule</c>, before <see cref="FireDouseSystem"/>): the stream (<see cref="FlameJets.TryGetStream"/>, the one reader) is
    /// thrown on its <see cref="StreamArc"/> from the nozzle (<see cref="FlameJets.Origin"/>) at the aim; the first wall / the ground stops it. There it publishes
    /// ONE <see cref="Fdp.Toolkit.Terrain.FireDouseEvent"/> — the stream's flow × the tick, over its splash — and puts out a burning MAN standing in the splash
    /// (W-6, on his Health owner). ⛔ It writes no fire record (the owner-local rule: the douse consumer does). ⛔ Never in a replay. 0 B per steady frame.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class WaterJetSystem : IEcsModuleSystem
    {
        /// <summary>Water landings published (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of water landings")]
        public long Landings { get; private set; }

        /// <summary>Burning men the water put out (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of burning men put out")]
        public long MenPutOut { get; private set; }

        private EntityQuery? _throwers, _bodies;
        private EntityRepository? _repo;

        /// <summary>The line test the arc asks of each piece: the terrain's sight line (a wall, the ground); none ⇒ every piece is clear.</summary>
        private struct SightLine : StreamArc.ILine
        {
            public Fdp.Toolkit.Spatial.Eqs.ILosService? Sight;
            public bool Clear(Vector3 a, Vector3 b) => Sight == null || Sight.HasLineOfSight(a, b);
        }

        /// <summary>⭐ §9.7 V-1 — one stream's flight: from <see cref="Origin"/> at <see cref="Velocity"/>, down at <see cref="Landing"/> after <see cref="FlightSeconds"/>.</summary>
        public readonly record struct StreamTrace(Vector3 Origin, Vector3 Velocity, float FlightSeconds, Vector3 Landing);

        /// <summary>
        /// ⭐ W-3 / §9.7 V-1 — where a stream from <paramref name="origin"/> at <paramref name="aim"/> comes down: the low arc, stopped by the first wall or the ground
        /// (<paramref name="sight"/>, null ⇒ nothing stops it). THE one trace — the sim's landing and the renderers' arc both call it.
        /// </summary>
        public static StreamTrace Trace(Vector3 origin, Vector3 aim, float speed, Fdp.Toolkit.Spatial.Eqs.ILosService? sight)
        {
            StreamArc.Launch(origin, aim, speed, out var velocity, out float time);
            var line = new SightLine { Sight = sight };
            var at = StreamArc.Landing(origin, velocity, time, ref line, out _, out int pieces);
            return new StreamTrace(origin, velocity, time * pieces / StreamArc.Segments, at);
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || Fdp.Toolkit.Replay.ReplayState.IsActive(view) || deltaTime <= 0f) return;
            if (!repo.IsComponentTypeRegistered<WeaponPosture>() || !repo.IsComponentTypeRegistered<WeaponAmmo>()) return;
            if (!ReferenceEquals(repo, _repo))
            {
                _throwers = repo.Query().With<WeaponPosture>().With<WeaponAmmo>().With<SimTransform>().Build();
                _bodies = repo.IsComponentTypeRegistered<EffectState>() ? repo.Query().With<EffectState>().With<SimTransform>().Build() : null;
                _repo = repo;
            }
            bool douses = repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.FireDouseEvent>();
            double now = HitModel.Now(repo);
            Fdp.Toolkit.Spatial.Eqs.ILosService? sight = null;
            bool sightAsked = false;
            foreach (var thrower in _throwers!)
            {
                if (!FlameJets.TryGetStream(repo, thrower, now, out var jet) || jet.Kind != FlameJets.StreamKind.Water) continue;
                if (!sightAsked) { sight = Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.Sight(repo, null); sightAsked = true; }
                var at = Trace(FlameJets.Origin(repo, thrower, in jet), (Vector3)jet.AimPoint, jet.StreamSpeedMps, sight).Landing;
                if (douses)
                    repo.Bus.Publish(new Fdp.Toolkit.Terrain.FireDouseEvent { X = at.X, Y = at.Y, Z = at.Z, Radius = jet.SplashRadiusM, Litres = jet.FlowLps * deltaTime });
                Landings++;
                if (_bodies != null) PutOutMen(repo, at, MathF.Max(jet.SplashRadiusM, 0.5f), now);
            }
        }

        /// <summary>⭐ W-6 — a man burning in the splash is put out (his burning ends now), on his Health owner.</summary>
        private void PutOutMen(EntityRepository repo, Vector3 at, float radius, double now)
        {
            float r2 = radius * radius;
            foreach (var body in _bodies!)
            {
                ref readonly var fx = ref repo.GetComponentRO<EffectState>(body);
                if (!(fx.BurningUntil.Seconds > now)) continue;
                var p = repo.GetComponentRO<SimTransform>(body).Position;
                float dx = p.X - at.X, dy = p.Y - at.Y;
                if (dx * dx + dy * dy > r2 || !HealthOwnership.AppliesHere(repo, body)) continue;
                repo.GetComponentRW<EffectState>(body).BurningUntil = (SimInstant)now;
                MenPutOut++;
            }
        }
    }
}

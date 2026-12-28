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
        public readonly record struct StreamTrace(Vector3 Origin, Vector3 Velocity, float FlightSeconds, Vector3 Landing);

        /// <summary>⭐ The trace a renderer with no <see cref="LiquidStream"/> may ask for (an old recording) — <see cref="LiquidStreams.Trace"/>, the one law.</summary>
        public static StreamTrace Trace(Vector3 origin, Vector3 aim, float speed, Fdp.Toolkit.Spatial.Eqs.ILosService? sight)
        {
            var t = LiquidStreams.Trace(origin, aim, speed, sight);
            return new StreamTrace(origin, t.Velocity, t.FlightSeconds, t.Landing);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3909</c> (R-3136) — the water that lands: every unit's ACTIVE water <see cref="LiquidStream"/> (the owner traced it once; replicated) douses at its
        /// <see cref="LiquidStream.Landing"/> — flow × tick over its splash — and puts out a burning man there. ⛔ No trace of its own (SUPERSEDED: it re-traced each stream
        /// on every node, each tick).
        /// </summary>
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || Fdp.Toolkit.Replay.ReplayState.IsActive(view) || deltaTime <= 0f) return;
            if (!repo.IsComponentTypeRegistered<LiquidStream>()) return;
            if (!ReferenceEquals(repo, _repo))
            {
                _throwers = repo.Query().With<LiquidStream>().Build();
                _bodies = repo.IsComponentTypeRegistered<EffectState>() ? repo.Query().With<EffectState>().With<SimTransform>().Build() : null;
                _repo = repo;
            }
            bool douses = repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.FireDouseEvent>();
            double now = HitModel.Now(repo);
            foreach (var thrower in _throwers!)
            {
                ref readonly var s = ref repo.GetComponentRO<LiquidStream>(thrower);
                if (!s.IsActive || !s.IsWater) continue;
                var at = (Vector3)s.Landing;
                if (douses)
                    repo.Bus.Publish(new Fdp.Toolkit.Terrain.FireDouseEvent
                    {
                        X = at.X, Y = at.Y, Z = at.Z, Radius = s.SplashRadiusM, Litres = s.FlowLps * deltaTime,
                        Footprint = s.LandedOn is (byte)StreamLanding.Inside or (byte)StreamLanding.Wall && s.Building >= 0 ? s.Building + 1 : 0, Inside = (byte)(s.LandedOn == (byte)StreamLanding.Inside ? 1 : 0),
                    });
                Landings++;
                if (_bodies != null) PutOutMen(repo, at, MathF.Max(s.SplashRadiusM, 0.5f), now);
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

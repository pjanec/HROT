using System.Numerics;
using Fdp.Core;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ <c>CE-1216</c> (docs/DESIGN_Entity_Control.md §8k S-2; extracted from <see cref="SoundSources"/>, A2) — ROUNDS PASSING AN EAR:
    /// each round in flight (a <c>BallisticProjectile</c> or a replicated <c>LightweightRound</c>) whose path between two frames comes within
    /// <see cref="PassDistance"/> of the ear passes it ONCE; the ear's own rounds, and a round born beside the ear (a muzzle), never do. The
    /// audio plays the crack from it; the first-person station darkens the screen's edges from it — one rule, two listeners, each with its
    /// own instance (each remembers the rounds it has seen).
    /// </summary>
    public sealed class RoundPasses
    {
        /// <summary>How near a round must pass the ear (m).</summary>
        public const float PassDistance = 5f;

        private readonly Dictionary<Entity, Vector3> _last = new();
        private readonly HashSet<Entity> _passed = new();
        // ⭐ hot path (R-2084): everything a frame needs is kept — the seen set, the list of the gone, the two queries of the world they were built for
        private readonly HashSet<Entity> _seen = new();
        private readonly List<Entity> _gone = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _ballisticQuery, _lightQuery;

        /// <summary>Forgets every round.</summary>
        public void Clear() { _last.Clear(); _passed.Clear(); _queryWorld = null; }

        /// <summary>One frame: <paramref name="onPass"/> (the closest point, the distance) for each round that passes <paramref name="ear"/>
        /// now; <paramref name="own"/>'s rounds are skipped. Returns how many passed.</summary>
        public int Scan(EntityRepository w, Entity own, Vector3 ear, Action<Vector3, float>? onPass = null)
        {
            bool ballistic = w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            bool light = w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.LightweightRound>();
            if (!ballistic && !light) { Clear(); return 0; }
            if (!ReferenceEquals(w, _queryWorld)) { _queryWorld = w; _ballisticQuery = null; _lightQuery = null; }
            if (ballistic && _ballisticQuery == null) _ballisticQuery = w.Query().With<Fdp.Toolkit.Combat.Components.BallisticProjectile>().With<SimTransform>().Build();   // built once per world
            if (light && _lightQuery == null) _lightQuery = w.Query().With<Fdp.Toolkit.Replication.Components.LightweightRound>().With<SimTransform>().Build();
            var seen = _seen;
            seen.Clear();
            int passes = 0;
            if (ballistic) foreach (var e in _ballisticQuery!)
                {
                    if (w.GetComponentRO<Fdp.Toolkit.Combat.Components.BallisticProjectile>(e).Shooter == own && !own.IsNull) continue;   // his own rounds leave him
                    passes += Round(w, e, ear, seen, onPass);
                }
            if (light) foreach (var e in _lightQuery!)
                    passes += Round(w, e, ear, seen, onPass);
            if (_last.Count > 0)
            {
                _gone.Clear();
                foreach (var key in _last.Keys) if (!seen.Contains(key)) _gone.Add(key);
                foreach (var gone in _gone) { _last.Remove(gone); _passed.Remove(gone); }
            }
            return passes;
        }

        private int Round(EntityRepository w, Entity e, Vector3 ear, HashSet<Entity> seen, Action<Vector3, float>? onPass)
        {
            seen.Add(e);
            var at = w.GetComponentRO<SimTransform>(e).Position;
            if (!_last.TryGetValue(e, out var before))
            {
                _last[e] = at;
                if (Vector3.Distance(at, ear) < PassDistance) _passed.Add(e);   // born at the ear: his own, or a muzzle beside him
                return 0;
            }
            _last[e] = at;
            if (_passed.Contains(e)) return 0;
            var (point, d) = Spatializer.Closest(before, at, ear);
            if (d >= PassDistance) return 0;
            _passed.Add(e);
            onPass?.Invoke(point, d);
            return 1;
        }
    }
}

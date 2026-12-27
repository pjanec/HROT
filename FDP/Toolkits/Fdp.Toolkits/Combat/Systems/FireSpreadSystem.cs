using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Signatures;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-3903</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-8) — does the GROUND burn at a point, and for how long: by the thermal class of the surface
    /// polygon that covers it (<c>materials.json surfaceThermalClasses</c>: open / scrub → grass, forest → dense vegetation, … → <see cref="TerrainBurn.SecondsOf"/>).
    /// ⭐ No surface polygon = BARE ground (<c>ground</c> → soil): it does not burn — ⛔ never <see cref="TerrainWorld.SurfaceTypeAt"/>'s "Open by default", which would
    /// set every desert alight. The last-listed surface wins on overlap (as <c>SurfaceTypeAt</c>).
    /// </summary>
    public static class GroundBurn
    {
        public static float SecondsAt(TerrainWorld terrain, float x, float y)
        {
            var p = new Vector2(x, y);
            TerrainSurface? found = null;
            var surfaces = terrain.Surfaces;
            for (int i = 0; i < surfaces.Count; i++)
            {
                var s = surfaces[i];
                if (p.X >= s.Min.X && p.X <= s.Max.X && p.Y >= s.Min.Y && p.Y <= s.Max.Y && PolygonMath.Contains(s.Polygon, p)) found = s;
            }
            string name = found is { } f ? SurfaceName(f.Type) : "ground";
            return TerrainBurn.SecondsOf(terrain.Materials.SurfaceThermalClass(name));
        }

        private static string SurfaceName(TerrainSurfaceType t) => t switch
        {
            TerrainSurfaceType.Open => "open",
            TerrainSurfaceType.Forest => "forest",
            TerrainSurfaceType.Water => "water",
            TerrainSurfaceType.Scrub => "scrub",
            TerrainSurfaceType.Paved => "paved",
            TerrainSurfaceType.Sand => "sand",
            _ => "ground",
        };
    }
}

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3903</c> (§9 W-9, W-10) — FIRE SPREADS. Every whole second, each burning spot this node writes (<see cref="FireDousing.WritesHere"/>: a ground record, a
    /// building record, a wreck) lights the burnable ground <see cref="ReachM"/> away in each of 8 directions — a <see cref="ChildRadiusM"/> spot burning the ground's own
    /// time (<see cref="Fdp.Toolkit.Terrain.GroundBurn"/>) at the parent's intensity, through the cell-record writer (<see cref="Fdp.Toolkit.Terrain.GroundFireEvent"/>) —
    /// and a burnable building whose footprint it reaches (<see cref="Fdp.Toolkit.Terrain.BuildingFireEvent"/>, the one building rule). A direction is lit when
    /// <c>age × intensity × wind ≥ <see cref="DelaySeconds"/></c> and no spot, burning or burnt, already lies there — ⭐ stateless and deterministic at any thread count
    /// (no dice, R-212); a doused (cooler) spot spreads slower, so a hose holds a line. Wind: <see cref="WindFactor"/>. ⛔ Never in a replay. 0 B per steady second.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class FireSpreadSystem : IEcsModuleSystem
    {
        /// <summary>How far a spot reaches to light the next (m): centre to centre.</summary>
        public const float ReachM = 8f;
        /// <summary>The radius of a spot fire lights by spreading (m).</summary>
        public const float ChildRadiusM = 5f;
        /// <summary>age × intensity × wind a spot needs before it lights the next (s): ~0.4 m/s in still grass at intensity 1 (real grass fires: 0.1–1+ m/s).</summary>
        public const float DelaySeconds = 20f;
        /// <summary>A place already holding a spot within this of its centre is never lit again (m) — the burnt stays burnt.</summary>
        public const float TakenM = ReachM * 0.75f;
        /// <summary>The height the spread reads the wind at (m above the spot): a grass fire's flame.</summary>
        public const float WindHeightM = 2f;

        private static readonly Vector2[] Directions = Build();

        /// <summary>Spots and buildings this node lit by spreading (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of spread ignitions")]
        public long Spread { get; private set; }

        [Fdp.Core.WorldDerived("every spot's place, scratch reused per step")]
        private readonly List<Vector3> _taken = new();
        [Fdp.Core.WorldDerived("the burning spots that may spread, scratch reused per step")]
        private readonly List<(Vector3 Centre, float Intensity, float Age)> _sources = new();
        private EntityQuery? _holders;
        private EntityRepository? _repo;
        [Fdp.Core.WorldDerived("the whole second last stepped")]
        private long _lastStep = long.MinValue;

        private static Vector2[] Build()
        {
            var d = new Vector2[8];
            for (int k = 0; k < 8; k++) d[k] = new Vector2(MathF.Cos(k * MathF.PI / 4f), MathF.Sin(k * MathF.PI / 4f));
            return d;
        }

        /// <summary>⭐ W-9 — how much faster a fire runs in <paramref name="direction"/> with the wind blowing TOWARD <paramref name="windTo"/> (m/s): downwind faster,
        /// upwind slower, clamped to [0.25, 4].</summary>
        public static float WindFactor(Vector2 direction, Vector2 windTo)
            => Math.Clamp(1f + 0.15f * Vector2.Dot(direction, windTo), 0.25f, 4f);

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (!repo.IsComponentTypeRegistered<FireState>() || !repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.GroundFireEvent>()) return;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain) return;
            double now = FireZones.NowOf(repo);
            long step = (long)Math.Floor(now);
            if (step == _lastStep) return;
            _lastStep = step;
            if (!ReferenceEquals(repo, _repo)) { _holders = repo.Query().With<FireState>().With<SimTransform>().Build(); _repo = repo; }

            // ① every spot's place (burning or burnt — the burnt stays burnt), and the burning spots this node writes
            _taken.Clear();
            _sources.Clear();
            foreach (var e in _holders!)
            {
                ref readonly var fire = ref repo.GetComponentRO<FireState>(e);
                ref readonly var xf = ref repo.GetComponentRO<SimTransform>(e);
                bool mine = fire.IsBurning(now) && FireDousing.WritesHere(repo, e);
                for (int i = 0; i < fire.Count; i++)
                {
                    var s = fire.Get(i);
                    if (!(s.Radius > 0f)) continue;
                    var c = FireZones.Centre(in xf, in s);
                    _taken.Add(new Vector3(c.X, c.Y, s.Radius));
                    if (mine && s.IsBurning(now)) _sources.Add((c, s.Intensity, (float)(now - s.Since.Seconds)));
                }
            }
            if (_sources.Count == 0) return;

            // ② each source, 8 directions
            bool buildings = repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.BuildingFireEvent>();
            for (int n = 0; n < _sources.Count; n++)
            {
                var (centre, intensity, age) = _sources[n];
                var windTo = Fdp.Toolkit.Weather.WeatherField.WindAt(repo, centre + new Vector3(0f, 0f, WindHeightM));   // the wind at flame height (the log profile is 0 at the ground)
                for (int k = 0; k < Directions.Length; k++)
                {
                    var u = Directions[k];
                    if (age * intensity * WindFactor(u, windTo) < DelaySeconds) continue;
                    var p = new Vector2(centre.X + u.X * ReachM, centre.Y + u.Y * ReachM);
                    if (Taken(p.X, p.Y)) continue;
                    if (buildings && LightBuilding(repo, terrain, p, now, intensity)) { Spread++; continue; }
                    float seconds = Fdp.Toolkit.Terrain.GroundBurn.SecondsAt(terrain, p.X, p.Y);
                    if (!(seconds > 0f)) continue;
                    float z = terrain.GroundHeightAt(p.X, p.Y);
                    repo.Bus.Publish(Fdp.Toolkit.Terrain.GroundFireEvent.Of(new FireSpot(p.X, p.Y, z, ChildRadiusM, (SimInstant)now, seconds, intensity)));
                    _taken.Add(new Vector3(p.X, p.Y, ChildRadiusM));
                    Spread++;
                }
            }
        }

        private bool Taken(float x, float y)
        {
            for (int i = 0; i < _taken.Count; i++)
            {
                float dx = _taken[i].X - x, dy = _taken[i].Y - y;
                if (dx * dx + dy * dy < TakenM * TakenM) return true;
            }
            return false;
        }

        /// <summary>⭐ A burnable building at the new spot's place (<c>BuildingFires.BurnableAt</c>, the one rule, within 0 m: its footprint holds the point, else its circle
        /// does) is lit through the building record's writer instead of the ground. A building that already holds a fire (or held one) is never lit again, and the ground
        /// over its footprint is never lit either; beside its footprint the ground decides (📌 the burning house's own circle must not hide the grass beside it).</summary>
        private bool LightBuilding(EntityRepository repo, Fdp.Toolkit.Terrain.TerrainWorld terrain, Vector2 p, double now, float intensity)
        {
            int building = Fdp.Toolkit.Terrain.BuildingFires.BurnableAt(terrain, p, 0f);
            if (building < 0) return false;
            var b = terrain.Buildings[building];
            var (c, r) = Fdp.Toolkit.Terrain.BuildingFires.Extent(b);
            if (Taken(c.X, c.Y)) return b.Footprint.Length >= 3 && Fdp.Toolkit.Terrain.PolygonMath.Contains(b.Footprint, p);
            if (Fdp.Toolkit.Terrain.BuildingFires.TryOf(terrain, building, now, intensity, out var fire)) repo.Bus.Publish(fire);
            _taken.Add(new Vector3(c.X, c.Y, r));
            return true;
        }
    }
}

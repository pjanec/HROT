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
        [Fdp.Core.WorldDerived("the burning ROOMS that may spread, scratch reused per step")]
        private readonly List<(Vector3 Centre, float Intensity, float Age, int Building)> _rooms = new();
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
            _rooms.Clear();
            bool records = repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.BuildingDamage>();
            foreach (var e in _holders!)
            {
                ref readonly var fire = ref repo.GetComponentRO<FireState>(e);
                ref readonly var xf = ref repo.GetComponentRO<SimTransform>(e);
                bool mine = fire.IsBurning(now) && FireDousing.WritesHere(repo, e);
                // ⭐ CE-3906 (§10 W-13 / W-14) — a building record's spots are ROOMS: they spread through the portals, never by the 8-way ground probe
                int building = records && repo.HasComponent<Fdp.Toolkit.Terrain.BuildingDamage>(e) ? repo.GetComponentRO<Fdp.Toolkit.Terrain.BuildingDamage>(e).Building : -1;
                for (int i = 0; i < fire.Count; i++)
                {
                    var s = fire.Get(i);
                    if (!(s.Radius > 0f)) continue;
                    var c = FireZones.Centre(in xf, in s);
                    if (building >= 0)
                    {
                        if (!(mine && s.IsBurning(now))) continue;
                        _rooms.Add((c, s.Intensity, (float)(now - s.Since.Seconds), building));
                        // ⭐ CE-3906 (§10 W-14) — a house whose WALLS burn (a timber shell) burns through them too: its rooms also light the ground around them, as a ground spot does
                        if ((uint)building < (uint)terrain.Buildings.Count && Fdp.Toolkit.Terrain.BuildingFires.BurnSecondsOf(terrain, building) > 0f)
                            _sources.Add((c, s.Intensity, (float)(now - s.Since.Seconds)));
                        continue;
                    }
                    _taken.Add(new Vector3(c.X, c.Y, s.Radius));
                    if (mine && s.IsBurning(now)) _sources.Add((c, s.Intensity, (float)(now - s.Since.Seconds)));
                }
            }
            if (_sources.Count == 0 && _rooms.Count == 0) return;
            bool buildings = repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.BuildingFireEvent>();
            if (buildings && _rooms.Count > 0) SpreadRooms(repo, terrain, now);

            // ② each ground / wreck source, 8 directions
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

        /// <summary>⭐ <c>CE-3906</c> (§10 W-14 / W-15) — the ground probe reached a HOUSE (its footprint holds <paramref name="p"/>): the room there is lit (the building
        /// writer keeps one fire per room), and the ground over a footprint is never lit. False when <paramref name="p"/> is in no house.</summary>
        private bool LightBuilding(EntityRepository repo, Fdp.Toolkit.Terrain.TerrainWorld terrain, Vector2 p, double now, float intensity)
        {
            int building = Fdp.Toolkit.Terrain.BuildingFires.BurnableAt(terrain, p, 0f);
            if (building < 0) return false;
            var b = terrain.Buildings[building];
            if (b.Footprint.Length < 3 || !Fdp.Toolkit.Terrain.PolygonMath.Contains(b.Footprint, p)) return false;   // beside a house: the ground decides
            if (Fdp.Toolkit.Terrain.BuildingFires.TryOf(terrain, building, now, intensity, out var fire, new Vector3(p, b.BaseZ + 1f))) repo.Bus.Publish(fire);
            return true;
        }

        /// <summary>A portal's delay (s, × intensity) before the fire crosses it from <paramref name="from"/> (W-13): an open door / a gap 60 · a shut or locked door 600 ·
        /// a stair up 30, down 180; −1 = never (a window is a way out, not into another room).</summary>
        public static float PortalDelay(in Fdp.Toolkit.Terrain.BuildingPortal portal, Fdp.Toolkit.Terrain.TerrainDoorState door, bool upward)
            => portal.Kind switch
            {
                Fdp.Toolkit.Terrain.BuildingPortalKind.Stair => upward ? StairUpSeconds : StairDownSeconds,
                Fdp.Toolkit.Terrain.BuildingPortalKind.Window => -1f,
                Fdp.Toolkit.Terrain.BuildingPortalKind.Door => door is Fdp.Toolkit.Terrain.TerrainDoorState.Open or Fdp.Toolkit.Terrain.TerrainDoorState.Destroyed ? OpenDoorSeconds : ShutDoorSeconds,
                _ => OpenDoorSeconds,
            };

        /// <summary>⭐ W-13 — the delays (age × intensity, s).</summary>
        public const float OpenDoorSeconds = 60f, ShutDoorSeconds = 600f, StairUpSeconds = 30f, StairDownSeconds = 180f, VentSeconds = 90f, VentOutM = 3f;

        /// <summary>
        /// ⭐⭐ <c>CE-3906</c> (§10 W-13, W-14) — each burning ROOM this node writes crosses its portals: into the room beyond (a door by its LIVE state, a stair faster up
        /// than down) once <c>age × intensity ≥</c> its delay; out of the house through a window, a gap or an open door after <see cref="VentSeconds"/>, lighting the ground
        /// <see cref="VentOutM"/> beyond it through the ground rule (<c>GroundBurn</c>). The building writer keeps one fire per room, so a room already lit takes nothing.
        /// </summary>
        private void SpreadRooms(EntityRepository repo, Fdp.Toolkit.Terrain.TerrainWorld terrain, double now)
        {
            var doors = Fdp.Toolkit.Terrain.DoorStates.Of(repo, terrain);
            for (int n = 0; n < _rooms.Count; n++)
            {
                var (centre, intensity, age, building) = _rooms[n];
                if ((uint)building >= (uint)terrain.Buildings.Count) continue;
                var layout = Fdp.Toolkit.Terrain.BuildingLayoutCache.Of(terrain, building);
                int room = Fdp.Toolkit.Terrain.BuildingFires.RoomOf(layout, centre);
                if (room < 0) continue;
                float heat = age * intensity;
                var portals = layout.Portals;
                for (int k = 0; k < portals.Count; k++)
                {
                    var portal = portals[k];
                    if (portal.RoomA != room && portal.RoomB != room) continue;
                    int other = portal.RoomA == room ? portal.RoomB : portal.RoomA;
                    var state = portal.Door >= 0 && doors != null && portal.Door < doors.Count ? doors[portal.Door] : Fdp.Toolkit.Terrain.TerrainDoorState.Open;
                    if (other >= 0)
                    {
                        bool up = layout.Rooms[other].Level > layout.Rooms[room].Level;
                        float delay = PortalDelay(in portal, state, up);
                        if (delay < 0f || heat < delay) continue;
                        if (Fdp.Toolkit.Terrain.BuildingFires.TryOfRoom(terrain, building, layout, other, now, intensity, out var fire)) { repo.Bus.Publish(fire); Spread++; }
                        continue;
                    }
                    // ⭐ W-14 — out of the house: a window, a gap, an open door vents the fire onto the ground beyond
                    if (portal.Kind == Fdp.Toolkit.Terrain.BuildingPortalKind.Stair || heat < VentSeconds) continue;
                    if (portal.Kind == Fdp.Toolkit.Terrain.BuildingPortalKind.Door && state is Fdp.Toolkit.Terrain.TerrainDoorState.Closed or Fdp.Toolkit.Terrain.TerrainDoorState.Locked) continue;
                    var outward = portal.Face >= 0 && portal.Face < layout.Faces.Count ? layout.Faces[portal.Face].Outward
                                : Vector2.Normalize(new Vector2(portal.Centre.X - centre.X, portal.Centre.Y - centre.Y) + new Vector2(1e-4f, 0f));
                    var g = new Vector2(portal.Centre.X, portal.Centre.Y) + outward * VentOutM;
                    if (Taken(g.X, g.Y)) continue;
                    float seconds = Fdp.Toolkit.Terrain.GroundBurn.SecondsAt(terrain, g.X, g.Y);
                    if (!(seconds > 0f)) continue;
                    repo.Bus.Publish(Fdp.Toolkit.Terrain.GroundFireEvent.Of(new FireSpot(g.X, g.Y, terrain.GroundHeightAt(g.X, g.Y), ChildRadiusM, (SimInstant)now, seconds, intensity)));
                    _taken.Add(new Vector3(g.X, g.Y, ChildRadiusM));
                    Spread++;
                }
            }
        }
    }
}

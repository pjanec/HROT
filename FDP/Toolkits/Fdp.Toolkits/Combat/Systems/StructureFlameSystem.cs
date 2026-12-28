using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Perception.Signatures;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3488</c> (flame FL-4 B-2; 📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §7c; F-3 "a building panel of a burning material: 2 s") — what a lit flame jet
    /// sets alight among the BUILDINGS: for each unit whose jet is lit (<see cref="FlameJets.TryGet"/>, replicated), each burnable wall panel
    /// (<see cref="BuildingFires.BurnablePanels"/>) whose nearest point to the jet's axis lies in the <see cref="FlameCone"/>, with a clear sight line from the shooter's
    /// eye to just short of it, adds exposure to its building; at <see cref="Ignition.BuildingSeconds"/> the building is set alight (a <see cref="BuildingFireEvent"/>, the
    /// shared <see cref="BuildingFires"/> rule). Registered where the building record's writer runs (SimHost's <c>DamageAssessmentModule</c>), so the event never has to
    /// cross a node. ⛔ Never in a replay. Exposure is this system's own buffer (cleared on a new world, not recorded — as <see cref="FlameSystem"/>'s, F-12).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class StructureFlameSystem : IEcsModuleSystem
    {
        /// <summary>How far short of the wall the sight line ends (m) — the wall's own thickness would hide itself.</summary>
        public const float ShortOfWallM = 0.4f;

        private struct Exposure { public float Seconds; public double Last; }

        [Fdp.Core.WorldDerived("per-building flame exposure, cleared on a new world; not recorded by design (DESIGN_Flame_Weapons F-12, B-2)")]
        private readonly Dictionary<long, Exposure> _exposure = new();   // ⭐ CE-3906 — keyed by (building, room)
        private EntityQuery? _throwers;
        [Fdp.Core.WorldDerived("the world epoch last seen")]
        private int _epoch = -1;

        /// <summary>Buildings this node set alight (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of buildings set alight")]
        public long Ignited { get; private set; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<WeaponPosture>() || !repo.IsComponentTypeRegistered<WeaponAmmo>()) return;
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch) || _throwers == null)
            {
                _throwers = repo.Query().With<WeaponPosture>().With<WeaponAmmo>().With<SimTransform>().Build();
                _exposure.Clear();
            }
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view) || deltaTime <= 0f) return;
            if (!repo.Bus.IsRegistered<BuildingFireEvent>() || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
            double now = HitModel.Now(repo);

            // ⭐⭐ CE-3909 (flame §9.8, R-3136; SUPERSEDES the cone over burnable panels and CE-3906's "aim inside + clear line") — the flame lights where its STREAM ENDS,
            //   as the weapon's owner traced it once (LiquidStream: the arc through the world's live doors and openings): INSIDE a house ⇒ that room's contents; against a
            //   burnable WALL ⇒ the room behind it; on the ground ⇒ a pool of burning fuel (F-3). Exposure per target, 2 s (F-3's building threshold)
            bool streams = repo.IsComponentTypeRegistered<LiquidStream>();
            bool ground = repo.Bus.IsRegistered<GroundFireEvent>();
            foreach (var thrower in _throwers)
            {
                if (!streams || !repo.HasComponent<LiquidStream>(thrower)) continue;
                ref readonly var s = ref repo.GetComponentRO<LiquidStream>(thrower);
                if (!s.IsActive || !s.IsFlame) continue;
                var at = (Vector3)s.Landing;
                var dir = s.Velocity.LengthSquared() > 1e-6f ? Vector3.Normalize(s.At(s.FlightSeconds) - s.At(MathF.Max(0f, s.FlightSeconds - 0.05f))) : Vector3.UnitX;
                switch ((StreamLanding)s.LandedOn)
                {
                    case StreamLanding.Inside when s.Building >= 0 && s.Room >= 0:
                    {
                        long key = Key(s.Building, s.Room);
                        if (Expose(key, deltaTime * s.Intensity, now) < Ignition.BuildingSeconds) break;
                        var layout = Fdp.Toolkit.Terrain.BuildingLayoutCache.Of(terrain, s.Building);
                        if (BuildingFires.TryOfRoom(terrain, s.Building, layout, s.Room, now, s.Intensity, out var roomFire)) { repo.Bus.Publish(roomFire); Ignited++; }
                        _exposure.Remove(key);
                        break;
                    }
                    case StreamLanding.Wall when s.Building >= 0 && BuildingFires.BurnSecondsOf(terrain, s.Building) > 0f:
                    {
                        long key = Key(s.Building, -1);
                        if (Expose(key, deltaTime * s.Intensity, now) < Ignition.BuildingSeconds) break;
                        if (BuildingFires.TryOf(terrain, s.Building, now, s.Intensity, out var wallFire, at + dir * 0.8f)) { repo.Bus.Publish(wallFire); Ignited++; }   // the room behind the wall
                        _exposure.Remove(key);
                        break;
                    }
                    case StreamLanding.Ground or StreamLanding.Aim when ground:
                    {
                        long key = PoolKey;
                        if (Expose(key ^ thrower.Index, deltaTime * s.Intensity, now) < PoolSeconds) break;
                        _exposure.Remove(key ^ thrower.Index);
                        if (HasFireNear(repo, at, PoolRadiusM, now)) break;
                        repo.Bus.Publish(GroundFireEvent.Of(new FireSpot(at.X, at.Y, at.Z, MathF.Max(PoolRadiusM, s.SplashRadiusM), (SimInstant)now,
                            s.BurnSeconds > 0f ? s.BurnSeconds : PoolBurnSeconds, s.Intensity)));
                        Ignited++;
                        break;
                    }
                }
            }
        }

        /// <summary>The point of panel <paramref name="p"/> nearest the jet's axis (on the ground plane), at the axis's height there, clamped into the wall's height.</summary>
        public static Vector3 NearestToAxis(TerrainWallPanel p, Vector3 origin, Vector3 dir)
        {
            var o = new Vector2(origin.X, origin.Y);
            var d2 = new Vector2(dir.X, dir.Y);
            float dl = d2.Length();
            var ab = p.B - p.A;
            float s = 0f;
            if (dl > 1e-6f && ab.LengthSquared() > 1e-9f)
            {
                var u = d2 / dl;
                var n = new Vector2(-u.Y, u.X);   // the axis's normal: the panel point whose offset from the axis is least
                float da = Vector2.Dot(p.A - o, n), db = Vector2.Dot(p.B - o, n);
                s = MathF.Abs(da - db) > 1e-6f ? Math.Clamp(da / (da - db), 0f, 1f) : 0f;
            }
            var q = p.A + ab * s;
            float along = dl > 1e-6f ? Vector2.Dot(q - o, d2 / dl) : 0f;
            float z = origin.Z + (dl > 1e-6f ? dir.Z / dl * along : 0f);
            return new Vector3(q, Math.Clamp(z, p.BaseZ + 0.1f, p.TopZ - 0.1f));
        }

        /// <summary>⭐ CE-3909 (F-3) — the burning-fuel pool a flame leaves where it lands on the ground: after this many seconds of stream there (× intensity), radius (m), burn (s).</summary>
        public const float PoolSeconds = 0.5f, PoolRadiusM = 1.5f, PoolBurnSeconds = 30f;
        private const long PoolKey = 0x7F00_0000_0000;

        [ThreadStatic] private static System.Collections.Generic.List<Vector3>? t_near;

        private static bool HasFireNear(EntityRepository repo, Vector3 at, float r, double now)
        {
            var list = t_near ??= new System.Collections.Generic.List<Vector3>();
            list.Clear();
            FireZones.Collect(repo, now, list);
            for (int i = 0; i < list.Count; i++)
            {
                float dx = list[i].X - at.X, dy = list[i].Y - at.Y;
                if (dx * dx + dy * dy < r * r) return true;
            }
            return false;
        }

        /// <summary>⭐ CE-3906 — how far inside a footprint a flame's aim must be to reach a room's contents (m).</summary>
        public const float InsideM = 0.5f;

        /// <summary>Is <paramref name="p"/> inside <paramref name="footprint"/> by at least <paramref name="by"/> from every edge?</summary>
        public static bool InsideBy(Vector2[] footprint, Vector2 p, float by)
        {
            if (footprint.Length < 3 || !Fdp.Toolkit.Terrain.PolygonMath.Contains(footprint, p)) return false;
            for (int i = 0; i < footprint.Length; i++)
            {
                var a = footprint[i]; var b = footprint[(i + 1) % footprint.Length];
                var ab = b - a; float l2 = ab.LengthSquared();
                float k = l2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f) : 0f;
                if (Vector2.DistanceSquared(p, a + ab * k) < by * by) return false;
            }
            return true;
        }

        private static long Key(int building, int room) => ((long)building << 16) | (uint)(room + 1);

        private float Expose(long building, float amount, double now)
        {
            _exposure.TryGetValue(building, out var e);
            if (now - e.Last > Ignition.ExposureGapSeconds) e.Seconds = 0f;   // a new stay
            e.Seconds += amount;
            e.Last = now;
            _exposure[building] = e;
            return e.Seconds;
        }
    }
}

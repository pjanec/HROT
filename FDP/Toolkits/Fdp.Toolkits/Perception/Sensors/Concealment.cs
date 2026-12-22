using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Perception.Sensors
{
    /// <summary>
    /// ⭐⭐ <c>CE-13025</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §9.1 DW-8; R-4408) — the CONCEALMENT factor: ONE × on the ONE acquisition
    /// delay (<see cref="Acquisition"/>), never a second detection rule. A man who keeps STILL is harder to pick out — more in the open, much more camouflaged
    /// (daylight eyes and cameras only), in a hole, under leaves — CAPPED, so an observer that lingers still finds him. Moving cancels it (× 1). FIRING gives
    /// him away: the position is known, the dwell is 0 (the contact is kept, L171). ⚠ Design values, to tune.
    /// <para>Inputs, all the target's OWN replicated state (no terrain read but the woods' density): his speed (<see cref="SimVelocity"/>), his type's
    /// <see cref="Fdp.Toolkit.Tkb.Domain.CamouflageDto"/>, <see cref="Fdp.Toolkit.Terrain.FightingPositionOccupant"/>, his weapons' last shot
    /// (<see cref="Fdp.Toolkit.Combat.Components.WeaponAmmo"/>). ⚠ "still" is "not moving now" — no still-for-N-seconds clock exists.</para>
    /// <para>⛔⛔ Hot path (R-2084): no allocation once warm; the type cache is per thread (the perception phase is parallel).</para>
    /// </summary>
    public static class Concealment
    {
        /// <summary>Faster than this (m/s) he is moving: no concealment.</summary>
        public const float MovingMps = 0.5f;
        /// <summary>Still, in the open.</summary>
        public const float StillOpen = 1.25f;
        /// <summary>× in a foxhole or a trench.</summary>
        public const float InHole = 1.5f;
        /// <summary>The cap on the whole factor.</summary>
        public const float MaxFactor = 4f;
        /// <summary>A shot this recent (s) gives him away (the dwell 0).</summary>
        public const float FiredGivesAwayS = 10f;

        [ThreadStatic] private static Dictionary<long, float>? t_camoOfType;
        [ThreadStatic] private static ITkbDatabase? t_db;

        /// <summary>
        /// The × on <paramref name="target"/>'s acquisition delay for a sensor of <paramref name="modality"/> at sim time <paramref name="now"/>: 0 when he fired
        /// in the last <see cref="FiredGivesAwayS"/>; 1 when he moves; else still-open × camouflage (visual only) × hole × (1 + the woods' density), capped.
        /// </summary>
        public static float FactorOf(ISimulationView view, Entity target, SensorModality modality, double now)
        {
            var repo = view as EntityRepository;
            var db = repo != null && repo.HasSingletonManaged<ITkbDatabase>() ? repo.GetSingletonManaged<ITkbDatabase>() : null;
            bool holes = repo != null && repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            return FactorOf(view, target, modality, now, db, holes);
        }

        /// <summary>
        /// ⭐⭐ CE-13025 fix (found by <c>front-still-vs-recon</c>) — the factor on a SNAPSHOT view too: perception observes on the module's snapshot, which has no
        /// singletons ⇒ the camouflage (a TKB read) and the fighting-position test silently read "none" (📐 the camouflaged sniper took 1.25×, not 2.5×). The
        /// stage hands in the live TKB and whether occupancy is registered (<c>SensorMemoryStage.Begin</c> holds the live repository); the target's own
        /// components are read through the view.
        /// </summary>
        public static float FactorOf(ISimulationView view, Entity target, SensorModality modality, double now, ITkbDatabase? db, bool holes)
        {
            if (!view.IsAlive(target)) return 1f;
            if (FiredWithin(view, target, now, FiredGivesAwayS)) return 0f;
            // his speed must be KNOWN to call him still: no velocity ⇒ treated as moving (× 1), so a body with no motion state keeps its old delay
            if (view is EntityRepository vr && !vr.IsComponentTypeRegistered<SimVelocity>()) return 1f;
            if (!view.HasComponent<SimVelocity>(target) || view.GetComponentRO<SimVelocity>(target).Linear.LengthSquared() > MovingMps * MovingMps) return 1f;
            float f = StillOpen;
            if (modality == SensorModality.Visual) f *= CamouflageOf(view, target, db);
            if (holes && view.HasComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(target)) f *= InHole;
            if (view.HasComponent<SimTransform>(target) && Fdp.Toolkit.World.WorldQuery.Of(view) is Fdp.Toolkit.Terrain.TerrainWorldQuery q)
            {
                var at = view.GetComponentRO<SimTransform>(target).Position;
                f *= 1f + Math.Clamp(q.WoodDensityAt(at.X, at.Y), 0f, 1f);   // leaves
            }
            return MathF.Min(f, MaxFactor);
        }

        /// <summary>Did <paramref name="target"/> fire any mount within <paramref name="seconds"/> of <paramref name="now"/>?</summary>
        public static bool FiredWithin(ISimulationView view, Entity target, double now, float seconds)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponAmmo>()) return false;
            if (!view.HasComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>(target)) return false;
            ref readonly var a = ref view.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponAmmo>(target);
            for (int m = 0; m < a.Count && m < 4; m++)
            {
                double last = a.LastShotAtOf(m);
                if (last > 0 && now - last <= seconds) return true;
            }
            return false;
        }

        /// <summary>His type's camouflage factor (1 = none), cached per type per thread.</summary>
        public static float CamouflageOf(ISimulationView view, Entity target)
            => CamouflageOf(view, target, view is EntityRepository r && r.HasSingletonManaged<ITkbDatabase>() ? r.GetSingletonManaged<ITkbDatabase>() : null);

        /// <summary>⭐ CE-13025 fix — the camouflage with the TKB handed in (a snapshot view has none of its own).</summary>
        public static float CamouflageOf(ISimulationView view, Entity target, ITkbDatabase? db)
        {
            if (db == null || (view is EntityRepository r && !r.IsComponentTypeRegistered<TkbIdentity>()) || !view.HasComponent<TkbIdentity>(target)) return 1f;
            var cache = t_camoOfType ??= new Dictionary<long, float>();
            if (!ReferenceEquals(t_db, db)) { cache.Clear(); t_db = db; }
            long type = (long)view.GetComponentRO<TkbIdentity>(target).TkbType;
            if (!cache.TryGetValue(type, out float f))
            {
                f = db.TryGetByType(type, out var t) && t?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CamouflageDto>() is { } c ? MathF.Max(1f, c.Factor) : 1f;
                cache[type] = f;
            }
            return f;
        }
    }
}

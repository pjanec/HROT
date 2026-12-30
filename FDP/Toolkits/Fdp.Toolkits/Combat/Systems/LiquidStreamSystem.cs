using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3909</c> (DESIGN_Flame_Weapons §9.8; R-3136; user: <i>"hose weapon = intent on brain, arc &amp; landing point calculation is on muscle"</i>) — THE writer of
    /// <see cref="LiquidStream"/>, a MUSCLE system (<c>DamageAssessmentModule</c>, Simulation, before its readers): the brain sets only the intent — the active mount and aim
    /// (<c>WeaponPosture</c>) and the trigger (the shots in <c>WeaponAmmo</c>); on the node owning the unit's <c>dtLiquidStream</c> (the muscle group), every unit with a stream
    /// mount gets its stream traced ONCE per tick while it flows
    /// (<see cref="LiquidStreams.Of"/> — the arc and where it ends, through the world's live doors and openings) and flipped off when it stops. A SELF-write (each unit its
    /// own component); added the first time with its final value (D-31), never removed; set only when it changed. ⛔ Never in a replay. 0 B per steady frame.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class LiquidStreamSystem : IEcsModuleSystem
    {
        [Fdp.Core.WorldDerived("per-TKB-type: does it carry a stream mount — derived from the TKB, rebuilt on a new world")]
        private readonly Dictionary<long, bool> _streamType = new();
        private EntityQuery? _units;
        private EntityRepository? _repo;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (!repo.IsComponentTypeRegistered<WeaponAmmo>() || !repo.IsComponentTypeRegistered<WeaponPosture>() || !repo.IsComponentTypeRegistered<TkbIdentity>()) return;
            if (!repo.IsComponentTypeRegistered<LiquidStream>()) repo.RegisterComponent<LiquidStream>();
            if (!ReferenceEquals(repo, _repo)) { _units = repo.Query().With<WeaponAmmo>().With<WeaponPosture>().With<TkbIdentity>().With<SimTransform>().Build(); _streamType.Clear(); _repo = repo; }
            double now = HitModel.Now(repo);
            bool owned = repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
            var terrain = repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
            Fdp.Toolkit.Spatial.Eqs.ILosService? sight = null;
            bool sightAsked = false;
            foreach (var unit in _units!)
            {
                if (owned && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>(unit) && !repo.HasAuthority<SimTransform>(unit)) continue;   // its MUSCLE writes it: the node moving the unit (the muscle group — a component not yet added carries no claim, so the group's always-present SimTransform decides)
                bool had = repo.HasComponent<LiquidStream>(unit);
                if (!had && !CarriesStream(repo, unit)) continue;
                LiquidStream next;
                if (FlameJets.TryGetStream(repo, unit, now, out var jet) && jet.Arcs)
                {
                    if (!sightAsked) { sight = Fdp.Toolkit.Spatial.Eqs.EqsTerrainSight.Sight(repo, null); sightAsked = true; }
                    next = LiquidStreams.Of(repo, unit, in jet, sight, terrain);
                }
                else
                {
                    if (!had) continue;   // added the first time it flows, with its final value
                    next = repo.GetComponentRO<LiquidStream>(unit);
                    if (next.Active == 0) continue;
                    next.Active = 0;
                }
                if (!had) repo.AddComponent(unit, next);
                else if (!repo.GetComponentRO<LiquidStream>(unit).SameAs(in next)) repo.SetComponent(unit, next);
            }
        }

        private bool CarriesStream(EntityRepository repo, Entity unit)
        {
            long type = (long)repo.GetComponentRO<TkbIdentity>(unit).TkbType;
            if (_streamType.TryGetValue(type, out bool has)) return has;
            has = false;
            for (int m = 0; m < WeaponAmmo.MaxMounts && !has; m++)
                if (CombatTkb.MountOf(repo, unit, m) is { } dto && Fdp.Toolkit.Tkb.Domain.WeaponCategories.IsStream(dto.Category)) has = true;
            return _streamType[type] = has;
        }
    }
}

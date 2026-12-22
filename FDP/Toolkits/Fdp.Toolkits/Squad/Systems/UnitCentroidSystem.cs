using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Squad.Components;

namespace Fdp.Toolkit.Squad.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-2125</c> / <c>CE-514</c> (R-272, R-175) — a unit's body-less commander stands at the CENTROID of its LIVE members (the
    /// leader soldier included). Runs on the unit's OWNER (the creator — CGF on a scenario load): only an OWNED
    /// <see cref="SimTransform"/> is written, and the owner's egress carries it to every other node. No live member ⇒ it stays where
    /// it is. ⭐ CE-13110: a STOWED unit (men still aboard) stands at its ship instead (naval §10.10). 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §7.1 C-3.
    /// </summary>
    /// <remarks>
    /// ⭐ CE-3293 S5 (R-3036 §1b, approved "split") — <see cref="TickPolicy.EveryFrame"/>: its whole work is the paused-time duty
    /// (a commander follows his members when one is DRAGGED while paused), and it reads no event and keeps no state, so a paused
    /// frame computes exactly what the next step would — the split has no step half.
    /// ⭐⭐ F-3 (CE-4503) — and that claim is now TRUE, by two rules. ① ONE PASS IS EXACT: a unit's owned sub-units are placed first
    /// (bottom-up, once per pass), so a platoon never averages last frame's squad centres. ② INPUT PHASE: it runs before anything of
    /// the frame reads a unit's position. 📐 Measured before: a step read the centres a paused frame had refreshed (another pass up the
    /// echelons, and the members' moves of the step before) or had not — the number of paused frames between two steps is the wall
    /// clock's, so the stepped 1 000-man world depended on the thread count (the force and platoon HQs parted first).
    /// ⛔ SUPERSEDED: Simulation phase, mid-way through the CGF pack, units in query order ("run twice so the platoon reads fresh squad
    /// centres").
    /// </remarks>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class UnitCentroidSystem : IEcsModuleSystem
    {
        private EntityQuery? _units;
        private EntityQuery? _stowed;
        [Fdp.Core.FrameScratch("entity-index to pass stamp: valid only for the current _pass, grown never shrunk")]
        private int[] _placed = Array.Empty<int>();   // entity index → the pass that placed it (grown, never shrunk)
        [Fdp.Core.FrameScratch("pass counter that invalidates _placed each run")]
        private int _pass;

        /// <summary>Echelons below a unit placed first, at most this deep (a malformed cycle stops here).</summary>
        private const int MaxDepth = 16;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo) return;
            if (!repo.IsComponentTypeRegistered<UnitEntity>() || !repo.IsComponentTypeRegistered<UnitRoster>()) return;
            _units ??= repo.Query().With<UnitEntity>().With<UnitRoster>().WithOwned<SimTransform>().Build();
            if (++_pass == int.MaxValue) { Array.Clear(_placed); _pass = 1; }
            // ⭐ CE-13110 (naval §10.10) — a STOWED squad stands where its ship is. Placed FIRST (it depends on no unit), so a platoon
            // reads it of THIS pass; it has no men, usually no roster at all, so it is outside the query below.
            if (repo.IsComponentTypeRegistered<StowedAboard>())
            {
                _stowed ??= repo.Query().With<UnitEntity>().With<StowedAboard>().WithOwned<SimTransform>().Build();
                foreach (var unit in _stowed) PlaceOnShip(repo, unit);
            }
            foreach (var unit in _units) Place(repo, unit, 0);
        }

        // A stowed unit at its ship's position. An unresolved ship (not yet on this node, or gone) ⇒ it stays where it is.
        private void PlaceOnShip(EntityRepository repo, Entity unit)
        {
            var ship = repo.GetComponentRO<StowedAboard>(unit).Ship.Ref.Resolve(repo);
            if (ship.IsNull || !repo.IsAlive(ship) || !repo.HasComponent<SimTransform>(ship)) return;
            if (unit.Index >= _placed.Length) Array.Resize(ref _placed, Math.Max(unit.Index + 1, _placed.Length * 2));
            _placed[unit.Index] = _pass;   // the roster pass must not overwrite it
            var at = repo.GetComponentRO<SimTransform>(ship).Position;
            if (repo.GetComponentRO<SimTransform>(unit).Position != at)
                repo.GetComponentRW<SimTransform>(unit).Position = at;
        }

        // The unit at its live members' centroid — its owned sub-units placed first (the query's rule: a UnitEntity with a roster and an
        // OWNED SimTransform), so this pass reads their positions of THIS pass.
        private void Place(EntityRepository repo, Entity unit, int depth)
        {
            if (unit.Index >= _placed.Length) Array.Resize(ref _placed, Math.Max(unit.Index + 1, _placed.Length * 2));
            if (_placed[unit.Index] == _pass) return;
            _placed[unit.Index] = _pass;

            ref readonly var roster = ref repo.GetComponentRO<UnitRoster>(unit);
            if (depth < MaxDepth)
                for (int i = 0; i < roster.Count; i++)
                {
                    var m = roster.SubordinateEntities[i];
                    if (repo.IsAlive(m) && repo.HasComponent<UnitEntity>(m) && repo.HasComponent<UnitRoster>(m)
                        && repo.HasComponent<SimTransform>(m) && repo.HasAuthority<SimTransform>(m))
                        Place(repo, m, depth + 1);
                }

            var sum = Vector3.Zero;
            int live = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var m = roster.SubordinateEntities[i];
                bool counts = Fdp.Toolkit.Squad.CombatEffective.IsUnit(repo, m)
                    ? Fdp.Toolkit.Squad.CombatEffective.IsInTheFight(repo, m)
                    : Fdp.Toolkit.Combat.CombatLife.IsAlive(repo, m);
                if (!counts || !repo.HasComponent<SimTransform>(m)) continue;
                sum += repo.GetComponentRO<SimTransform>(m).Position;
                live++;
            }
            if (live == 0) return;
            var centre = sum / live;
            if (repo.GetComponentRO<SimTransform>(unit).Position != centre)
                repo.GetComponentRW<SimTransform>(unit).Position = centre;
        }
    }
}

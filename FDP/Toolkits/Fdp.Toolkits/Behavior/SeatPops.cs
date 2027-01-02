using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13447</c> (📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6h.3) — WHO POPPED: a man on his feet who was seated in a vehicle with a door or a ramp for him the frame before and now stands
    /// outside with no crossing begun, or the other way round. ⛔ A watcher for checks (the scenarios' <c>pops</c> cue), not a part of the simulation: it reads the world once a frame and changes nothing.
    /// </summary>
    public sealed class SeatPops
    {
        private Dictionary<Entity, (Entity Vehicle, int Seat)> _was = new(), _is = new();
        private bool _seen;
        private Dictionary<Entity, int> _looks = new(), _looksNow = new();
        /// <summary>A man created into his seat (a crew with its vehicle) stands in the world for a frame or two first: he must have been seen out of a seat this often before getting in counts.</summary>
        public const int StoodLooks = 10;

        /// <summary>Looks at the world of this frame; the men who popped since the last one go into <paramref name="popped"/> (out of a vehicle, or into it).</summary>
        public void Note(EntityRepository repo, List<(Entity Man, Entity Vehicle, bool Out)> popped)
        {
            popped.Clear();
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>()) return;
            _is.Clear();
            _looksNow.Clear();
            foreach (var e in repo.Query().With<SimTransform>().Without<IsEmbarkedTag>().Build()) _looksNow[e] = _looks.TryGetValue(e, out int n) ? Math.Min(n + 1, StoodLooks) : 1;
            foreach (var man in repo.Query().With<IsEmbarkedTag>().Build())
            {
                ref readonly var tag = ref repo.GetComponentRO<IsEmbarkedTag>(man);
                _is[man] = (tag.VehicleEntity, tag.Seat);
                if (_seen && !_was.ContainsKey(man) && _looks.TryGetValue(man, out int stood) && stood >= StoodLooks && !Crossing(repo, man) && BoardingDoors.Crosses(repo, man, tag.VehicleEntity, tag.Seat)) popped.Add((man, tag.VehicleEntity, false));
            }
            foreach (var (man, seat) in _was)
                if (!_is.ContainsKey(man) && repo.IsAlive(man) && !Crossing(repo, man) && BoardingDoors.Crosses(repo, man, seat.Vehicle, seat.Seat)) popped.Add((man, seat.Vehicle, true));
            (_was, _is) = (_is, _was);
            (_looks, _looksNow) = (_looksNow, _looks);
            _seen = true;
        }

        /// <summary>⭐ <c>CE-13470</c> — a vehicle that covers ground faster than this (m/s) while a man is in its doorway, or as he begins, moves.</summary>
        public const float MovesMps = 0.3f;
        private readonly Dictionary<Entity, System.Numerics.Vector3> _where = new();
        private double _whereAt = double.NaN;

        /// <summary>
        /// ⭐ <c>CE-13470</c> — the men getting in or out of a vehicle that MOVES, by the ground it covered since the last look (its speed on record may say otherwise). Call it every frame beside <see cref="Note"/>.
        /// </summary>
        public void NoteMoving(EntityRepository repo, double now, List<(Entity Man, Entity Vehicle)> moving)
        {
            moving.Clear();
            float dt = (float)(now - _whereAt);
            if (repo.IsComponentTypeRegistered<LinkTraversal>() && dt > 1e-4f)
                foreach (var man in repo.Query().With<LinkTraversal>().Build())
                    if (repo.GetComponentRO<LinkTraversal>(man) is { Kind: TraversalKind.EnterVehicle or TraversalKind.ExitVehicle } c && repo.IsAlive(c.Vehicle)
                        && _where.TryGetValue(c.Vehicle, out var was) && System.Numerics.Vector3.Distance(was, repo.GetComponentRO<SimTransform>(c.Vehicle).Position.AsVector3) > MovesMps * dt) moving.Add((man, c.Vehicle));
            if (dt == 0f || !repo.IsComponentTypeRegistered<PassengerBuffer>()) return;
            _where.Clear();
            foreach (var v in repo.Query().With<PassengerBuffer>().With<SimTransform>().Build()) _where[v] = repo.GetComponentRO<SimTransform>(v).Position.AsVector3;
            _whereAt = now;
        }

        private static bool Crossing(EntityRepository repo, Entity man) => repo.IsComponentTypeRegistered<LinkTraversal>() && repo.HasComponent<LinkTraversal>(man);
    }
}

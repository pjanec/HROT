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

        /// <summary>Looks at the world of this frame; the men who popped since the last one go into <paramref name="popped"/> (out of a vehicle, or into it).</summary>
        public void Note(EntityRepository repo, List<(Entity Man, Entity Vehicle, bool Out)> popped)
        {
            popped.Clear();
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>()) return;
            _is.Clear();
            foreach (var man in repo.Query().With<IsEmbarkedTag>().Build())
            {
                ref readonly var tag = ref repo.GetComponentRO<IsEmbarkedTag>(man);
                _is[man] = (tag.VehicleEntity, tag.Seat);
                if (_seen && !_was.ContainsKey(man) && !Crossing(repo, man) && BoardingDoors.Crosses(repo, man, tag.VehicleEntity, tag.Seat)) popped.Add((man, tag.VehicleEntity, false));
            }
            foreach (var (man, seat) in _was)
                if (!_is.ContainsKey(man) && repo.IsAlive(man) && !Crossing(repo, man) && BoardingDoors.Crosses(repo, man, seat.Vehicle, seat.Seat)) popped.Add((man, seat.Vehicle, true));
            (_was, _is) = (_is, _was);
            _seen = true;
        }

        private static bool Crossing(EntityRepository repo, Entity man) => repo.IsComponentTypeRegistered<LinkTraversal>() && repo.HasComponent<LinkTraversal>(man);
    }
}

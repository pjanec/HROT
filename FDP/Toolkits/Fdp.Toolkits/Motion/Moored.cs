using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>⭐ CE-5087 — what a ship at (or leaving) its berth is doing.</summary>
    public enum MooredState : byte { Moored = 0, Releasing = 1, BackingOut = 2 }

    /// <summary>
    /// ⭐⭐ <c>CE-5087</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R5…R7) — a ship at its BERTH (a route's Moor waypoint) and its leaving: held exactly
    /// while <see cref="MooredState.Moored"/>, then its ramps waited shut, then backed out along the berth's axis to the approach point. Written by the naval mover on
    /// the hull's owner; unmanaged and recorded. ⭐ A ramp of an open-sea hull opens only while <see cref="MooredState.Moored"/> (<see cref="MayOpenRamps"/>).
    /// </summary>
    [ComponentId(GlobalComponentIds.Moored)]
    [StructLayout(LayoutKind.Sequential)]
    public struct Moored
    {
        public MooredState State;
        public byte Stop;
        public byte Last;
        public byte ReleaseArmed;
        public RouteHold Hold;
        /// <summary>The order that moored it (a new one releases it).</summary>
        public uint IntentId;
        public float BerthX, BerthY;
        /// <summary>The berth's heading (rad): the leg into the Moor waypoint.</summary>
        public float Yaw;
        /// <summary>The approach leg's length (m): how far it backs out.</summary>
        public float LegM;
        public float HoldLeft;

        /// <summary>May this body open its ramps? Every body but an OPEN-SEA hull (deeper than the ships' class) may; an open-sea hull only while moored —
        /// its ramp has no quay to meet anywhere else (OS-R6). A releasing one may not (its ramps close before it backs out).</summary>
        public static bool MayOpenRamps(EntityRepository repo, Entity body)
        {
            if (!Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, body, out var t)
                || t.GetDescriptor<HullParamsDto>() is not { } hull || hull.DraughtM <= NavalClasses.ShipDraughtM) return true;
            return repo.IsComponentTypeRegistered<Moored>() && repo.HasComponent<Moored>(body) && repo.GetComponentRO<Moored>(body).State == MooredState.Moored;
        }

        /// <summary>Is any ramp of <paramref name="body"/> open or moving (a releasing ship waits for them to shut)?</summary>
        public static bool RampsDown(EntityRepository repo, Entity body)
        {
            if (!repo.IsComponentTypeRegistered<VehicleOpenings>() || !repo.HasComponent<VehicleOpenings>(body)
                || !Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, body, out var t)) return false;
            var openings = VehicleOpeningsCatalog.Of(t);
            ref readonly var state = ref repo.GetComponentRO<VehicleOpenings>(body);
            for (int i = 0; i < openings.Length && i < state.Count; i++)
                if (openings[i].Kind == OpeningKind.Ramp && state.Slots[i].State != OpeningState.Closed) return true;
            return false;
        }
    }
}

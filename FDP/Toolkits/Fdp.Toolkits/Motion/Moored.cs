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
    /// while <see cref="MooredState.Moored"/>, then its ramps waited shut, then taken out (astern; ahead when moored stern-to) along the berth's axis to the approach point. Written by the naval mover on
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
        /// <summary>⭐ CE-5132 — 1: moored STERN to the quay (a stern ramp, <see cref="SternRamp"/>): she leaves ahead, not astern.</summary>
        public byte Astern;
        /// <summary>The order that moored it (a new one releases it).</summary>
        public uint IntentId;
        public float BerthX, BerthY;
        /// <summary>The HULL's heading at the berth (rad): the leg into the Moor waypoint, or its reverse when <see cref="Astern"/>.</summary>
        public float Yaw;
        /// <summary>The approach leg's length (m): how far it goes out.</summary>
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
            // ⭐ CE-5132 — by its PROGRESS (sim time): a ramp that has shut stays in the state Closing. 📐 os-carrier-sails: the first ship to leave a berth after using its ramp waited for Closed for good
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
            for (int i = 0; i < openings.Length && i < state.Count; i++)
                if (openings[i].Kind == OpeningKind.Ramp && (state.IsOpenOrOpening(i) || state.ProgressAt(i, openings[i].OpenSeconds, now) > 0f)) return true;
            return false;
        }
    }

    /// <summary>⭐ <c>CE-5132</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md OS-R5a) — which end of a ship meets the quay, from its type.</summary>
    public static class SternRamp
    {
        /// <summary>True when the type has a ramp facing aft and none facing forward: it berths stern-first.</summary>
        public static bool Has(Fdp.Interfaces.TkbTemplate? type)
        {
            if (type == null) return false;
            var openings = VehicleOpeningsCatalog.Of(type);
            bool aft = false;
            for (int i = 0; i < openings.Length; i++)
            {
                if (openings[i].Kind != OpeningKind.Ramp) continue;
                float c = System.MathF.Cos(openings[i].FacingDegrees * (System.MathF.PI / 180f));
                if (c > 0.5f) return false;
                aft |= c < -0.5f;
            }
            return aft;
        }

        /// <summary><see cref="Has(Fdp.Interfaces.TkbTemplate?)"/> for an entity.</summary>
        public static bool Has(EntityRepository repo, Entity ship)
            => Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, ship, out var t) && Has(t);
    }
}

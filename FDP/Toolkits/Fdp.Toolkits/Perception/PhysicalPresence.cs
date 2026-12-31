using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Perception
{
    /// <summary>
    /// ⭐⭐ <c>CE-2125</c> (R-272) / <c>CE-3110</c> I-2c (R-271) — the ONE answer to "is this entity a physical actor that can be seen,
    /// heard, found, targeted or hit?". Hidden: a body-less unit commander (<see cref="UnitEntity"/>) and a passenger inside an ENCLOSED
    /// vehicle (its own <see cref="IsEmbarkedTag"/> with <c>Exposed = 0</c> — the passenger answers from its own tag, never a passenger list).
    /// ⭐ <c>CE-2163</c> — and a ROUND IN FLIGHT (<see cref="Fdp.Toolkit.Combat.Components.BallisticProjectile"/>): it has a collider so
    /// the ballistics can carry it, but it is the thing that searches, never a thing found. 📌 In the collider hash a fresh round 1 m in
    /// front of the muzzle sat inside the shooter's avoidance shell: every shot shoved him back (−6 m/s for a frame), and a man who
    /// only suppressed crept backwards ~5 m a minute — fire and movement lost a fifth of its gain.
    /// ⭐ Every door that gathers candidates calls it per entity: the perception grid (<c>LocalGridBuilderSystem</c> — visual, thermal,
    /// acoustic), the EQS area search (<c>EntitiesInAreaGenerator</c>), the collider hash (<c>SpatialHashSystem</c> — bullets, near misses,
    /// the radius search, network raycasts, avoidance), the blast (<c>AreaEffectSystem</c>) and the line-of-sight occluder lists.
    /// ⭐ <c>CE-2324</c> — and a MAP GRAPHIC (<see cref="MapGraphic"/>): a route the insurgents shot at.
    /// ⛔ The query filter <c>ExcludeHidden</c> was removed: a filter cannot read <c>Exposed</c>, and two halves of one rule rot apart.
    /// 📄 docs/DESIGN_Entity_Interactions.md §7.2a · docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §7.1 C-2.
    /// </summary>
    public static class PhysicalPresence
    {
        /// <summary>True when <paramref name="entity"/> must not be sensed, found, targeted or hit.</summary>
        public static bool IsHidden(ISimulationView view, Entity entity)
            => view.HasComponent<UnitEntity>(entity) || IsEnclosedPassenger(view, entity)
               || view.HasComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>(entity)
               || view.HasComponent<MapGraphic>(entity)   // ⭐ CE-2324 — a route, an area: drawn, not a body (§7.2c)
               || view.HasComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>(entity)   // ⭐ CE-2525 — a macro's instance: the container of what it inserted, not a body. 📐 city-battle: every defender's TargetMemory held the macro anchors (a company, a roadblock, a militia platoon) at freshness ≈ 500.
               //   The UNMANAGED marker the expander puts on every instance (and strips from every child, MacroExpander.cs:136): a managed MacroInstance test re-resolves its type id
               //   whenever the registry grows, which allocated in this per-candidate rule (📐 the B-4 zero-bytes rail, red in a suite run)
               || IsLoweredPopUp(view, entity);            // ⭐ B-4 (CE-4802, §17 B4-3) — a pop-up target that is DOWN

        /// <summary>⭐ B-4 — a <see cref="Fdp.Toolkit.Combat.TargetMechanism"/> of kind PopUp that is down (<c>Up == 0</c>): not sensed, not found, not targeted, not hit — ONE case in the one rule, so no round hits it and no AI sees it. A check after the cheap fast cases; 0 B.</summary>
        public static bool IsLoweredPopUp(ISimulationView view, Entity entity)
            => view.HasComponent<Fdp.Toolkit.Combat.TargetMechanism>(entity) && view.GetComponentRO<Fdp.Toolkit.Combat.TargetMechanism>(entity) is { Kind: Fdp.Toolkit.Combat.TargetMechanism.PopUp, Up: 0 };

        /// <summary>⭐ <c>CE-1058</c> — the passenger half of <see cref="IsHidden"/>: aboard a vehicle whose cabin is ENCLOSED (its own
        /// <see cref="IsEmbarkedTag"/> with <c>Exposed = 0</c>). An exposed rider (a motorcycle, a bike, a helicopter with its side door
        /// off — the TKB's <c>PassengerExposure = Open</c>) is not. ⭐ The maps (2-D symbol and card, 3-D body, pick and selection box)
        /// draw nothing for it, by this one rule, while a body-less unit keeps its 2-D unit symbol.</summary>
        public static bool IsEnclosedPassenger(ISimulationView view, Entity entity)
            => view.HasComponent<IsEmbarkedTag>(entity) && view.GetComponentRO<IsEmbarkedTag>(entity).Exposed == 0
               && !Fdp.Toolkit.Behavior.BoardingDoors.On(view, entity, Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle);   // ⭐ CE-13409 (DB-5) — still getting in: seen and hit until he sits

        /// <summary>⭐ CE-18039 (found walking tutorial T34) — a DEVICE a person carries (binoculars, a drone station in his kit): it stands exactly where he stands, so on the 2-D map its
        /// symbol and pick box took his clicks. It has none while he carries it — as the 3-D map already has it (<c>EntityBodyLayer3D</c>, SD-S5d / D-64) — and is reached from his Kit list
        /// or the ORBAT. A device at a vehicle's station, stacked, or lying loose keeps its own. ⛔ A map rule only: it is not part of <see cref="IsHidden"/>. 0 B.</summary>
        public static bool IsCarriedDevice(ISimulationView view, Entity entity)
        {
            if (view is EntityRepository repo && !(repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>()
                && repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.IsComponentTypeRegistered<PersonCarrier>())) return false;
            if (!view.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(entity) || !view.HasComponent<IsEmbarkedTag>(entity)) return false;
            var holder = view.GetComponentRO<IsEmbarkedTag>(entity).VehicleEntity;
            return !holder.IsNull && view.IsAlive(holder) && view.HasComponent<PersonCarrier>(holder);
        }
    }
}

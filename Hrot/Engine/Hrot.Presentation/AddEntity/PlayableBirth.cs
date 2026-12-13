using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Common;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ <c>CE-11098</c> (docs/DESIGN_Player_Join.md D-9; user, <c>2026-12-11</c>: <i>"yes, build all three"</i> on "HROT's Add new marks soldiers, ground vehicles and aircraft playable, with their own side and name as the slot
/// name") — what a placed PERSON, GROUND VEHICLE or AIRCRAFT is BORN with, in ONE place (the sibling of <see cref="GameplayBirth"/>): <see cref="Playable"/> with the unit's own side and name, so a Player may deploy into it and a
/// linked client's <c>PlayerSlot.Offers</c> lists it. The same component and fields the Details' <i>Playable</i> toggle writes (<c>PlayableOps</c>), added WITH its value at creation (the parallel rule: one structural add, no write
/// after it); the author can still untick it, and it is recorded and saved as any authored one. Called by <c>ScenarioSpawnAdapter.ArmPlacement</c> after the unit is named — the point commit every host passes.
/// <para>The class of the type is its TKB <see cref="LocomotionDto.Class"/> — the very value the body's <c>Locomotion</c> is stamped from (so the rule agrees with <c>Locomotions.IsVehicle</c> / <c>IsAircraft</c> on the spawned
/// unit) — split ground / air as those two do (they take an entity, and none exists yet); a person is the existing <c>StochasticUnitFill.IsPerson</c>. Rounds, effects, devices, buildings, rules, animals, birds and vessels have no such class and get none.</para>
/// </summary>
public static class PlayableBirth
{
    /// <summary>True when <paramref name="tkbType"/> is a person, a ground vehicle (wheeled, tracked, amphibious) or an aircraft (rotorcraft, fixed wing).</summary>
    public static bool IsPlayableType(ITkbDatabase? db, long tkbType)
    {
        if (db is null || !db.TryGetByType((TkbTypeId)tkbType, out var t) || t is null) return false;
        if (Hrot.Core.Tkb.StochasticUnitFill.IsPerson(db, (TkbTypeId)tkbType)) return true;   // the existing classifier: walks (Pedestrian), else a life form by its DIS kind (an animal is a Quadruped, so not)
        if (t.GetDescriptor<LocomotionDto>() is not { } loco) return false;
        return loco.Class switch
        {
            LocomotionClass.Wheeled or LocomotionClass.Tracked or LocomotionClass.Amphibious => true,
            LocomotionClass.Rotorcraft or LocomotionClass.FixedWing => true,
            _ => false,
        };
    }

    /// <summary>Adds <see cref="Playable"/> (the <see cref="EntityInfo"/>'s side and name) to <paramref name="components"/> when <paramref name="tkbType"/> is playable; never twice, never over an authored one.</summary>
    public static void BornWith(ITkbDatabase? db, long tkbType, List<object> components)
    {
        if (components.Exists(c => c is Playable) || !IsPlayableType(db, tkbType)) return;
        var info = components.Find(c => c is EntityInfo) is EntityInfo i ? i : default;
        components.Add(new Playable { Side = info.ForceId, SlotName = new FixedString32(info.Name.ToString()) });
    }
}

using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Hrot.Common;
using Hrot.Map.Common;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐⭐ <c>CE-11098</c> (DESIGN_Player_Join D-9) — what <see cref="PlayableBirth"/> makes of the REAL catalogue: a person, a ground vehicle (wheeled, tracked, amphibious) and an aircraft (rotorcraft, fixed wing) are
/// playable types; a weapon system, an animal, a bird, a round, an air arena and a deploy role are not; it adds <see cref="Playable"/> once, with the unit's own side and name, and never over one the author gave.
/// 🔴 Mutations: <c>IsPlayableType</c> true for every type ⇒ the non-unit rows red; the aircraft arm dropped ⇒ the aircraft row red.
/// </summary>
public sealed class PlayableBirthTests
{
    private readonly Fdp.Interfaces.ITkbDatabase _tkb = HrotEnvironment.CreateTkb();

    [Fact]
    public void PersonsGroundVehiclesAndAircraft_AreBornPlayable_AndNoOtherTypeIs()
    {
        foreach (long type in new[] { TkbEntityTypes.Infantry_Rifleman, TkbEntityTypes.Truck_HMMWV, TkbEntityTypes.Tank_M1Abrams })
            Assert.True(PlayableBirth.IsPlayableType(_tkb, type), $"type {type}");
        // every rotorcraft / fixed-wing type of the catalogue (found by its locomotion, as the rule reads it) — and at least one of each kind exists
        var air = _tkb.GetAll().Where(t => t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.LocomotionDto>() is { Class: Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft or Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing }).ToList();
        Assert.NotEmpty(air);
        Assert.All(air, t => Assert.True(PlayableBirth.IsPlayableType(_tkb, t.TkbType.Value), t.Name));

        foreach (long type in new[] { TkbEntityTypes.WeaponSystem_M2Hmg, TkbEntityTypes.Animal_Cattle, TkbEntityTypes.Animal_Bird, TkbEntityTypes.AirArena, TkbEntityTypes.DeployRole,
                                      Hrot.Core.Tkb.MunitionTkbCatalog.Tkb120mmApfsds })
            Assert.False(PlayableBirth.IsPlayableType(_tkb, type), $"type {type}");
        Assert.False(PlayableBirth.IsPlayableType(null, TkbEntityTypes.Infantry_Rifleman));   // no catalogue: nothing is guessed
    }

    [Fact]
    public void BornWith_AddsPlayableOnce_WithTheUnitsOwnSideAndName_AndKeepsAnAuthoredOne()
    {
        var comps = new List<object> { new EntityInfo { Name = new FixedString64("Rifleman 3"), ForceId = ForceId.Hostile } };
        PlayableBirth.BornWith(_tkb, TkbEntityTypes.Infantry_Rifleman, comps);
        PlayableBirth.BornWith(_tkb, TkbEntityTypes.Infantry_Rifleman, comps);
        var p = Assert.Single(comps.OfType<Playable>());
        Assert.Equal((ForceId.Hostile, "Rifleman 3"), (p.Side, p.SlotName.ToString()));

        var authored = new List<object> { new EntityInfo { Name = new FixedString64("X"), ForceId = ForceId.Friend }, new Playable { Side = ForceId.Neutral, SlotName = new FixedString32("Mine") } };
        PlayableBirth.BornWith(_tkb, TkbEntityTypes.Infantry_Rifleman, authored);
        Assert.Equal("Mine", Assert.Single(authored.OfType<Playable>()).SlotName.ToString());

        var round = new List<object> { new EntityInfo { Name = new FixedString64("Cow"), ForceId = ForceId.Neutral } };
        PlayableBirth.BornWith(_tkb, TkbEntityTypes.Animal_Cattle, round);
        Assert.DoesNotContain(round, c => c is Playable);
    }
}

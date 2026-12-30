using Fdp.Core;
using Hrot.Common.Actions;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ CE-6592 (walking T12 ⑨ and T17) — THE one actor test: a map graphic (a placed house, an area) and a car on a track are not actors; a soldier is. The map menu of a non-actor
/// offers none of a unit's own items (orders, Embark…, Copy / Paste plan, Add rule about this unit…). 🔴 Red-proof (compiles): <c>Actors.IsActor</c> ignoring the Track ⇒ the lift car is an actor ⇒ red.
/// </summary>
public sealed class ActorsTests
{
    [Fact]
    public void CE6592_AHouseAndALiftCar_AreNotActors_ASoldierIs_AndTheHousesMenuHasNoUnitItems()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<EntityInfo>(); w.RegisterComponent<Fdp.Toolkit.Perception.MapGraphic>(); w.RegisterComponent<Fdp.Toolkit.Terrain.Track>();
        var house = w.CreateEntity(); w.AddComponent(house, new Fdp.Toolkit.Perception.MapGraphic());
        var lift = w.CreateEntity(); w.AddComponent(lift, new Fdp.Toolkit.Terrain.Track { Kind = Fdp.Toolkit.Terrain.TrackKind.Vertical, Speed = 1.5f });
        var man = w.CreateEntity(); w.AddComponent(man, new EntityInfo { Name = new FixedString64("Rifleman") });

        Assert.False(Actors.IsActor(w, house));
        Assert.False(Actors.IsActor(w, lift));
        Assert.True(Actors.IsActor(w, man));

        var ctx = MapMenuActions.ContextFor(w, house);
        Assert.Equal(ActionTarget.Unit, ctx.Target);
        Assert.True(ctx.Unit.NotActor);
        Assert.False(ctx.Unit.Orders);
        Assert.Equal(EmbarkOffer.None, ctx.Unit.Embark);
        Assert.False(MapMenuActions.ContextFor(w, man).Unit.NotActor);
    }

    /// <summary>⭐ CE-18096 (tutorial T88) — a rule and a placed macro have no body: no weapon, no seat, no orders. 🔴 Red-proof: the test left out ⇒ a rule is an actor.</summary>
    [Fact]
    public void CE18096_ARuleAndAMacro_AreNotActors()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        Entity Of(long type) { var e = w.CreateEntity(); w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type }); return e; }
        Assert.False(Actors.IsActor(w, Of(Hrot.Map.Common.TkbEntityTypes.Trigger)));
        Assert.False(Actors.IsActor(w, Of(Hrot.Map.Common.TkbEntityTypes.Objective)));
        Assert.False(Actors.IsActor(w, Of(Hrot.Map.Common.TkbEntityTypes.ScenarioMacro)));
        Assert.False(Actors.IsActor(w, Of(Hrot.Map.Common.TkbEntityTypes.AnimalArea)));
        Assert.True(Actors.IsActor(w, Of(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman)));
    }
}

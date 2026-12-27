using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Squad.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.Presentation.Forms;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>
/// ⭐ <c>CE-13114</c> (docs/designs/naval/DESIGN_Water_And_Boats.md §10.12; found walking tutorial T65) — a landing force set up in the editor: a squad's <i>Stowed aboard</i>
/// row writes and clears the marker the ship's launch reads, and a ship with landing boats may command the force. The types are the built-in catalogue's.
/// </summary>
public sealed class LandingForceTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private int _nid = 100;

    public LandingForceTests()
    {
        _w.RegisterComponent<EntityInfo>();
        _w.RegisterComponent<NetworkIdentity>();
        _w.RegisterComponent<TkbIdentity>();
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<DroneStock>();
        _w.RegisterComponent<StowedAboard>();
        _w.RegisterComponent<UnitEntity>();
        _w.RegisterComponent<UnitRoster>();
        _w.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        NedTkbCatalog.RegisterAll(db);
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
    }

    public void Dispose() => _w.Dispose();

    private Entity Make(string name, long type, bool unit = false, ForceId side = ForceId.Hostile)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side });
        _w.AddComponent(e, new NetworkIdentity(++_nid));
        _w.AddComponent(e, new TkbIdentity { TkbType = new TkbTypeId(type) });
        _w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        _w.AddComponent(e, new Fdp.Toolkit.Scenario.EntityGuid { Value = Guid.NewGuid() });
        if (unit) _w.AddComponent(e, new UnitEntity());
        if (_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!.TryGetByType(type, out var t) && t?.GetDescriptor<DroneStockDto>() is { } stock) _w.AddComponent(e, DroneStocks.From(stock));
        return e;
    }

    private List<FormListItem> Rows(Entity squad) { var l = new List<FormListItem>(); LandingForce.Fill(_w, squad, l); return l; }

    /// <summary>🔴 Red-proofs (compile): <c>CarriesBoats</c> accepting any stock ⇒ the drone boat takes the squad ⇒ red; the roster not asked ⇒ a squad whose men stand on the map is stowed ⇒ red.</summary>
    [Fact]
    public void CE13114_ASquadIsStowedAboardAShipWithBoats_AndTakenOff_AndEveryOtherAskIsRefused()
    {
        var sub = Make("Submarine", TkbEntityTypes.Sub_Type209);
        var droneBoat = Make("Drone Boat", TkbEntityTypes.Usv_MaguraV5Carrier);
        var squad = Make("Raid 1", TkbEntityTypes.Unit_InfantrySquad, unit: true);
        Assert.True(LandingForce.IsSquad(_w, squad));
        Assert.False(LandingForce.IsSquad(_w, Make("Raid Platoon", TkbEntityTypes.Unit_InfantryPlatoon, unit: true)));
        Assert.False(LandingForce.IsSquad(_w, sub));

        Assert.Null(LandingForce.Stow(_w, squad, sub));
        Assert.Equal(sub, LandingForce.ShipOf(_w, squad));
        Assert.False(_w.GetComponentRO<StowedAboard>(squad).Ship.Spec.IsNone, "saved by the ship's permanent id, not by its network id of today");
        Assert.Equal("Submarine", Assert.Single(Rows(squad)).Who.ToString());
        LandingForce.TakeOff(_w, squad);
        Assert.False(_w.HasComponent<StowedAboard>(squad));
        Assert.Empty(Rows(squad));

        Assert.Contains("landing boats", LandingForce.Stow(_w, squad, droneBoat));
        Assert.NotNull(LandingForce.Stow(_w, Make("Blue Squad", TkbEntityTypes.Unit_InfantrySquad, unit: true, side: ForceId.Friend), sub));
        var placed = Make("Placed", TkbEntityTypes.Unit_InfantrySquad, unit: true);
        var roster = new UnitRoster();
        UnitRoster.Add(ref roster, Make("Rifleman", TkbEntityTypes.Infantry_Rifleman));
        _w.AddComponent(placed, roster);
        Assert.Contains("already on the map", LandingForce.Stow(_w, placed, sub));
        Assert.False(_w.HasComponent<StowedAboard>(placed));
    }

    /// <summary>D-1: the force's top unit is under its ship. 🔴 Red-proof (compiles): <c>TakesMembers</c> without the ship ⇒ red.</summary>
    [Fact]
    public void CE13114_AShipWithLandingBoats_MayCommandAUnit_AnOrdinaryVehicleMayNot()
    {
        Assert.True(UnitFacts.TakesMembers(_w, Make("Submarine", TkbEntityTypes.Sub_Type209)));
        Assert.False(UnitFacts.TakesMembers(_w, Make("Drone Boat", TkbEntityTypes.Usv_MaguraV5Carrier)));
        Assert.False(UnitFacts.TakesMembers(_w, Make("Rifleman", TkbEntityTypes.Infantry_Rifleman)));
    }
}

using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Squad.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ <c>CE-13114</c> (docs/designs/naval/DESIGN_Water_And_Boats.md §10.12; found walking tutorial T65) — the Unit form's half of a LANDING FORCE: a squad's
/// <i>Stowed aboard</i> list (the ship its men wait in, not on the map until the ship launches them — <see cref="StowedAboard"/>), and the one test for a ship
/// that can carry such a squad (<see cref="CarriesBoats"/>), which also lets that ship COMMAND the force (D-1: the force's top unit is under its ship).
/// ⛔ Hot path: the row is read every frame — nothing is allocated when it is unchanged.
/// </summary>
public static class LandingForce
{
    /// <summary>Does <paramref name="ship"/>'s stock hold a BOAT (a type that moves on the water)? A drone carrier's stock holds drones: no.</summary>
    public static bool CarriesBoats(EntityRepository w, Entity ship)
    {
        if (!DroneStocks.TryRead(w, ship, out var stock) || !w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
            || w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is not { } db) return false;
        for (int i = 0; i < DroneStock.Slots; i++)
            if (stock.TypeAt(i) != 0 && db.TryGetByType(stock.TypeAt(i), out var type) && type?.GetDescriptor<LocomotionDto>() is { Class: LocomotionClass.Surface }) return true;
        return false;
    }

    /// <summary>A squad by its type: a unit made of men, the only thing a wave puts in a boat.</summary>
    public static bool IsSquad(EntityRepository w, Entity e)
        => w.IsAlive(e) && w.IsComponentTypeRegistered<StowedAboard>() && UnitFacts.TakesMembers(w, e) && CombatTkb.TryGetTemplate(w, e, out var t)
           && t.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>() is { Echelon: "Squad" };

    /// <summary>The ship <paramref name="squad"/> is stowed aboard, or <see cref="Entity.Null"/>.</summary>
    public static Entity ShipOf(EntityRepository w, Entity squad)
    {
        if (!w.IsComponentTypeRegistered<StowedAboard>() || !w.HasComponent<StowedAboard>(squad)) return Entity.Null;
        var ship = w.GetComponentRO<StowedAboard>(squad).Ship.Ref.Resolve(w);
        return !ship.IsNull && w.IsAlive(ship) ? ship : Entity.Null;
    }

    /// <summary>One row: the ship's name; the row's item is the SQUAD (Take off acts on it).</summary>
    public static void Fill(EntityRepository w, Entity squad, List<FormListItem> into)
    {
        var ship = ShipOf(w, squad);
        if (!ship.IsNull) into.Add(new FormListItem("Ship", HrotForms.NameOf(w, ship, "(a ship)"), squad));
    }

    /// <summary><i>Stow aboard…</i>: null when done, else the whole reason it was not.</summary>
    public static string? Stow(EntityRepository w, Entity squad, Entity ship)
    {
        if (!CarriesBoats(w, ship)) return "only a ship that carries landing boats takes a squad aboard this way";
        if (UnitFacts.SideRefusal(w, squad, ship) is { } side) return side;
        if (w.IsComponentTypeRegistered<UnitRoster>() && w.HasComponent<UnitRoster>(squad) && w.GetComponentRO<UnitRoster>(squad).Count > 0)
            return "its men are already on the map — add the squad without its men";   // the wave CREATES the men: they would stand on the map twice
        int nid = Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(w, ship);
        if (nid == 0) return "that ship has no network id yet";
        // ⭐ by its permanent id (PickToLink): a bare network id is renumbered on the next load — the saved squad would wait aboard whatever got the number
        var value = new StowedAboard { Ship = Fdp.Presentation.Editing.ReferenceLeafDrawers.PickToLink(new EntityRef(nid), Fdp.Toolkit.Scenario.LiveRefScope.Of(w)) };
        EditSteps.Run(w, squad, "Stow aboard a ship", (sim, e) =>
        {
            if (sim.HasComponent<StowedAboard>(e)) sim.GetComponentRW<StowedAboard>(e) = value;
            else sim.AddComponent(e, value);
        });
        return null;
    }

    /// <summary><i>Take off</i>: the squad is an ordinary squad again (its men are not made).</summary>
    public static void TakeOff(EntityRepository w, Entity squad)
        => EditSteps.Run(w, squad, "Take a squad off its ship", (sim, e) => { if (sim.HasComponent<StowedAboard>(e)) sim.RemoveComponent<StowedAboard>(e); });
}

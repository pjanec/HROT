using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Interfaces;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Aggregate;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using NodeEditor.Core.Widgets;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ CE-4951 (Lifecycle Review LC-23; docs/UX/DESIGN_Details_Forms.md §7, mockup docs/UX/unit-role-visual.svg) — a man's ROLE in his squad: the words and the grouped menu of the Unit form's
/// <i>Role</i> row, the role he ARRIVES with when he is attached (read from his kit), and the one write — the role rides <c>EditOp.SetCommander</c> (the ORBAT's drop path), never a second path.
/// ⭐ The kit is read through the ONE classifier of what a man carries — <c>StochasticUnitFill.RoleOf</c> (a stochastic unit's slot table is built from it) — refined by the two facts it
/// cannot say (an automatic rifleman vs a machine gunner: the type; a marksman: a scoped primary weapon). Nothing here allocates per frame: the words and the menu are built once.
/// </summary>
public static class MemberRoles
{
    /// <summary>The role words, indexed by the <see cref="TacticalDesignation"/> value (Undefined reads <i>Rifleman (no special role)</i>).</summary>
    public static readonly string[] Words =
    {
        "Rifleman (no special role)",   // Undefined
        "Commander",                    // Commander
        "Squad leader",                 // SquadLeader
        "Wingman",                      // Wingman
        "Support",                      // Support — nothing reads it: not offered, but a saved value still reads as its word
        "Team leader",                  // TeamLeader
        "Medic",                        // Medic
        "Automatic rifleman",           // AutomaticRifleman
        "Machine gunner",               // MachineGunner
        "Grenadier",                    // Grenadier
        "Marksman",                     // Marksman
        "Anti-tank",                    // AntiTank
    };

    /// <summary>⭐ The Role row's ⓘ: what the squad's plays read the role for.</summary>
    public const string InfoTip =
        "What the squad's plays read: the machine gunner goes first into the base of fire, the team leader takes over when the squad leader falls, the medic is sent for a man who is down.";

    private static IconGlyph Key(string key) => Icons.Get(key);

    /// <summary>
    /// The grouped menu (mockup): <b>Leads</b> (Squad leader · Team leader · Commander) · <b>Fights as</b> (Rifleman · Automatic rifleman · Machine gunner · Grenadier · Marksman · Anti-tank) · support (Medic · Wingman).
    /// ⭐ <i>Commander</i> is offered because something reads it (<c>HeldItems</c>: a commander holds binoculars; the slot table counts him a leader); <i>Support</i> is not — nothing reads it, so it is
    /// only SHOWN when a saved scenario holds it.
    /// </summary>
    public static readonly IReadOnlyList<ChoiceMenuItem> Menu = new[]
    {
        new ChoiceMenuItem((int)TacticalDesignation.SquadLeader, Key("role/squad-leader"), "Leads"),
        new ChoiceMenuItem((int)TacticalDesignation.TeamLeader, Key("role/team-leader")),
        new ChoiceMenuItem((int)TacticalDesignation.Commander, Key("role/commander")),
        new ChoiceMenuItem((int)TacticalDesignation.Undefined, Key("role/rifleman"), "Fights as"),
        new ChoiceMenuItem((int)TacticalDesignation.AutomaticRifleman, Key("role/automatic-rifleman")),
        new ChoiceMenuItem((int)TacticalDesignation.MachineGunner, Key("role/machine-gunner")),
        new ChoiceMenuItem((int)TacticalDesignation.Grenadier, Key("role/grenadier")),
        new ChoiceMenuItem((int)TacticalDesignation.Marksman, Key("role/marksman")),
        new ChoiceMenuItem((int)TacticalDesignation.AntiTank, Key("role/anti-tank")),
        new ChoiceMenuItem((int)TacticalDesignation.Medic, Key("role/medic"), ""),
        new ChoiceMenuItem((int)TacticalDesignation.Wingman, Key("role/wingman")),
    };

    /// <summary>His role now (<c>UnitSubordinate.Designation</c>), or <c>Undefined</c> when he has no commander.</summary>
    public static TacticalDesignation RoleOf(EntityRepository w, Entity man)
        => w.IsComponentTypeRegistered<UnitSubordinate>() && w.HasComponent<UnitSubordinate>(man) ? w.GetComponentRO<UnitSubordinate>(man).Designation : TacticalDesignation.Undefined;

    /// <summary>
    /// The role a man ARRIVES with when he is attached to <paramref name="commander"/> (<i>Commander…</i> and an ORBAT drop both call this — one function): ① already under THIS commander ⇒ the role he has
    /// (a re-drop never resets it) · ② a unit (a squad dropped into a platoon) ⇒ none · ③ his kit (<see cref="KitRoleOf"/>) · ④ the first man into a unit that has no men ⇒ <i>Squad leader</i> · ⑤ a rifleman.
    /// </summary>
    public static TacticalDesignation DefaultFor(EntityRepository w, Entity man, Entity commander)
    {
        if (w.IsComponentTypeRegistered<UnitSubordinate>() && w.HasComponent<UnitSubordinate>(man) && w.GetComponentRO<UnitSubordinate>(man).Commander == commander)
            return w.GetComponentRO<UnitSubordinate>(man).Designation;
        if (UnitFacts.TakesMembers(w, man)) return TacticalDesignation.Undefined;
        var kit = KitRoleOf(w, man);
        if (kit != TacticalDesignation.Undefined) return kit;
        return !HasMen(w, commander) ? TacticalDesignation.SquadLeader : TacticalDesignation.Undefined;
    }

    /// <summary>Does the unit already have a roster of men (a member alive and under it)? A unit with none takes its first man as its leader.</summary>
    private static bool HasMen(EntityRepository w, Entity unit)
    {
        if (!w.IsComponentTypeRegistered<UnitRoster>() || !w.HasComponent<UnitRoster>(unit)) return false;
        var roster = w.GetComponentRO<UnitRoster>(unit);
        for (int i = 0; i < roster.Count; i++) if (w.IsAlive(roster.SubordinateEntities[i])) return true;
        return false;
    }

    /// <summary>
    /// ⭐ The role his KIT gives him: first his own TKB type (<see cref="OfType"/> — a machine gun in his suite, a scoped rifle), then a WEAPON he carries in a station (an ATGM / LAW launcher is a weapon entity of its own:
    /// the carried weapon's category — ATGM ⇒ <i>Anti-tank</i>, grenade ⇒ <i>Grenadier</i>, machine gun ⇒ <i>Machine gunner</i>); else <c>Undefined</c>.
    /// ⛔ Not <i>Medic</i>: the catalogue has no medic kit to read (no medkit item, no medic type) — a medic is chosen on the Role row.
    /// </summary>
    public static TacticalDesignation KitRoleOf(EntityRepository w, Entity man)
    {
        if (!w.HasSingletonManaged<ITkbDatabase>()) return TacticalDesignation.Undefined;
        var db = w.GetSingletonManaged<ITkbDatabase>()!;
        if (w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(man) && OfType(db, w.GetComponentRO<TkbIdentity>(man).TkbType) is var own && own != TacticalDesignation.Undefined) return own;
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man)
            || !w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierStations>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>(man)
            || !w.IsComponentTypeRegistered<TkbIdentity>()) return TacticalDesignation.Undefined;
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man);
        ref readonly var stations = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierStations>(man);
        for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
        {
            if (!stations.IsStation(i)) continue;
            var weapon = buf.Passengers[i];
            if (weapon.IsNull || !w.IsAlive(weapon) || !w.HasComponent<TkbIdentity>(weapon)) continue;
            var role = OfType(db, w.GetComponentRO<TkbIdentity>(weapon).TkbType);
            if (role != TacticalDesignation.Undefined) return role;
        }
        return TacticalDesignation.Undefined;
    }

    /// <summary>The role a TKB type's weapon suite gives: <c>StochasticUnitFill.RoleOf</c> (the one classifier a stochastic unit's slot table is built from) — machine gun ⇒ <i>Machine gunner</i> (the M249 type ⇒ <i>Automatic rifleman</i>),
    /// ATGM ⇒ <i>Anti-tank</i>, grenade ⇒ <i>Grenadier</i> — plus the one fact it cannot say: a scoped primary weapon (sniper, DMR) ⇒ <i>Marksman</i>.</summary>
    public static TacticalDesignation OfType(ITkbDatabase db, Fdp.Core.TkbTypeId type)
    {
        switch (Hrot.Core.Tkb.StochasticUnitFill.RoleOf(db, new Hrot.Core.Tkb.StochasticUnitFill.Leaf(type, TacticalDesignation.Undefined)))
        {
            case SlotRole.MachineGunner: return (long)type == Hrot.Map.Common.TkbEntityTypes.Infantry_AutomaticRifleman ? TacticalDesignation.AutomaticRifleman : TacticalDesignation.MachineGunner;
            case SlotRole.AntiTank: return TacticalDesignation.AntiTank;
            case SlotRole.Grenadier: return TacticalDesignation.Grenadier;
        }
        if (db.TryGetByType((long)type, out var t) && t?.GetDescriptor<WeaponSuiteDto>() is { Mounts.Count: > 0 } suite && suite.Mounts[0].ScopeMagnification > 1f)
            return TacticalDesignation.Marksman;
        return TacticalDesignation.Undefined;
    }

    /// <summary>⭐ The Role row's write: the SAME commander, the new role, through the one path (<c>EditOp.SetCommander</c> — the owner re-assigns in place, a non-owner is asked). Returns the refusal, or null when sent.</summary>
    public static string? SetRole(EntityRepository w, Entity man, TacticalDesignation role)
    {
        var commander = HrotForms.CommanderOf(w, man);
        if (commander.IsNull) return "he has no commander — attach him to a unit first";
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.SetCommander(man, commander, "Set role", role));
        return null;
    }

    /// <summary>⭐ CE-18048 — the <i>Fire team</i> row's words, indexed by the <see cref="FireTeam"/> value.</summary>
    public static readonly string[] TeamWords = { "None", "A", "B", "C", "D" };

    /// <summary>⭐ CE-18048 — his fire team now; <c>None</c> without a commander.</summary>
    public static FireTeam TeamOf(EntityRepository w, Entity man)
        => w.IsComponentTypeRegistered<UnitSubordinate>() && w.HasComponent<UnitSubordinate>(man) ? w.GetComponentRO<UnitSubordinate>(man).FireTeam : FireTeam.None;

    /// <summary>⭐ CE-18048 — the <i>Fire team</i> row's write: the same commander and role, the new team, through the one path <see cref="SetRole"/> uses. Returns the refusal, or null when sent.</summary>
    public static string? SetTeam(EntityRepository w, Entity man, FireTeam team)
    {
        var commander = HrotForms.CommanderOf(w, man);
        if (commander.IsNull) return "he has no commander — attach him to a unit first";
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.SetCommander(man, commander, "Set fire team", RoleOf(w, man), team));
        return null;
    }
}

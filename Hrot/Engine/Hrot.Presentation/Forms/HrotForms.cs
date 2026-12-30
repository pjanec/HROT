using System;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Common.EntityCreation;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ U-23 (docs/UX/DESIGN_Details_Forms.md §3, D3) — the engine's DECLARED forms, registered once into the one <see cref="FormCatalogue"/>; the Details bundle
/// draws a tab per form an entity is offered (every host, read-only on a recording — §2.4). ⛔ No form writes a component: each field names its attribute.
/// </summary>
public static class HrotForms
{
    private static bool _registered;
    private static readonly object Gate = new();

    /// <summary>Registers the forms (idempotent; the bundle calls it before it lists them).</summary>
    public static void EnsureRegistered()
    {
        lock (Gate)
        {
            if (_registered) return;
            _registered = true;
            FormCatalogue.Register(Unit);
            FormCatalogue.Register(SlotsForm.Decl);   // ⭐ CE-8612 (UI-7) — a stochastic unit's slot table
            FormCatalogue.Register(CrewAndCargo);
            FormCatalogue.Register(DeviceForm.Decl);   // ⭐ SD-S5e (D-175) — a device's links, stacking and what it controls
            FormCatalogue.Register(Shape);
            FormCatalogue.Register(DoorEdits.Decl);   // ⭐ CE-6641 — a terrain door's state (Building Interiors §3j 5f)
            FormCatalogue.Register(Weather);   // ⭐ CE-6602
            FormCatalogue.Register(Scenario);
        }
    }

    // ── the side: Blue / Red / Neutral (ForceId 1 / 2 / 0) ──────────────────────────────────────────────────────────────────

    private static readonly string[] Sides = { "Blue", "Red", "Neutral" };
    private static readonly string[] Affiliations = { "FORCE_FRIENDLY", "FORCE_OPPOSING", "FORCE_NEUTRAL" };   // what the Affiliation attribute takes (AttributeCompilerFactory)

    /// <summary>⭐ R-2 — what the three side fields (Affiliation, Playable.Side, SpawnArea.Side) write for a choice: the force TOKEN. The default read (<see cref="FormField.TryReadNumber"/>) maps the reader's token
    /// back to the choice index through this very function — ONE place, no per-field mapping. (Was an int ForceId on two of them; the setters take the token everywhere.)</summary>
    private static AttributeValue SideChoiceValue(int i) => AttributeValue.FromString(i >= 0 && i < Affiliations.Length ? Affiliations[i] : null);

    private static readonly string[] Stances = { "Standing", "Crouched", "Prone" };

    private static readonly string[] SpawnModes = { "Anywhere in the area", "This point, one man" };

    // ⭐ CE-8614 (UI-1) — the Resolution section's closed sets (AggregateComponents' enums, in their order)
    private static readonly string[] Resolutions = { "Physical", "Stochastic" };   // ⛔ R-8008: Fusion is never offered (the enum value 2 stays, recorded and on the wire)
    private static readonly string[] Formations = { "None", "Column", "Line", "Assault" };
    private static readonly NodeEditor.Core.Widgets.IconGlyph[] ResolutionIcons =
    {
        new("\uf0c0", NodeEditor.Core.Widgets.IconPalette.Blue),     // Users — physical: every man an entity
        new("\uf522", NodeEditor.Core.Widgets.IconPalette.Violet),   // Dice — stochastic
    };
    private static readonly string[] PreparedLevels = { "Unprepared", "Hasty", "Prepared", "Fortified" };

    // ⭐ before Unit: static fields initialise in textual order
    private static readonly string[] WeaponPostures = { "At ease", "Ready", "Aimed" };
    private static readonly string[] Disciplines = { "Normal", "Convoy", "Blackout" };
    private static readonly string[] OffOn = { "Off", "On" };
    private static readonly string[] PilotSkills = { "Rookie", "Veteran", "Ace" };   // ⭐ CE-18067 — PilotSkill's order
    private static readonly string[] HeldItems = { "Nothing", "Weapon", "Throwable", "Phone", "Binoculars" };
    private static readonly string[] CarriedAsWords = { "Carried", "Dragged", "Stretcher" };   // CarryMode.Carried / Dragged / Stretcher, minus the Seated offset
    private static readonly string[] SeedWords = { "Pending", "Applied", "Refused", "Sent" };   // by outcome; "Sent" = the journal no longer holds the request
    private static readonly string[] RoleWords = { "Passenger", "Driver", "Gunner", "Commander", "Weapon station" };

    // ── ⭐ U-24 / S5 (DESIGN_Initial_State §4.2) — Damage: one number row per PART of his body (Damage.Part.*, attribute 85, the part id as the sub-index) and the mobility kill as a switch (86) ─────────────

    // ── ⭐ CE-11061 (docs/DESIGN_Injury_States.md §9, mockup UX/revive-visual.svg) — Revive: the Strength row's trailing action ─────────────

    /// <summary>The Strength row's action: one edit-framework <c>Revive</c> to the node that applies his Health.</summary>
    private static readonly FieldAction Revive = new()
    {
        Icon = new NodeEditor.Core.Widgets.IconGlyph(Fdp.Presentation.Fonts.IconsFontAwesome6.HeartPulse, NodeEditor.Core.Widgets.IconPalette.Green),
        Tip = "Revive — back in the fight: full health, wounds and stun cleared, can move and fire. His brain starts idle and takes orders again.",
        Offered = ReviveOffered,
        Op = e => Fdp.Toolkit.Replication.Edits.EditOp.Revive(e),
    };

    /// <summary>RV-2 — offered while he is not whole: below full health, or a wounded body part (a man at full health with a wound is not Ok).</summary>
    public static bool ReviveOffered(EntityRepository w, Entity e)
    {
        if (!w.IsComponentTypeRegistered<Health>() || !w.HasComponent<Health>(e)) return false;
        ref readonly var h = ref w.GetComponentRO<Health>(e);
        if (h.Max <= 0f) return false;
        if (h.Current < h.Max) return true;
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.BodyParts.PartDamage>() || !w.HasComponent<Fdp.Toolkit.Physics.BodyParts.PartDamage>(e)) return false;
        ref readonly var d = ref w.GetComponentRO<Fdp.Toolkit.Physics.BodyParts.PartDamage>(e);
        for (byte p = 0; p < Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts; p++) if (d.LevelOf(p) != 0) return true;
        return false;
    }

    private static bool HasBody(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.BodyParts.PartDamage>() && w.IsComponentTypeRegistered<Health>() && w.HasComponent<Health>(e)
           && Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(w, e) != null;   // a unit that can be damaged: PartDamage is added by the owner on the first write

    private static bool HasPart(EntityRepository w, Entity e, int part)
    {
        if (!HasBody(w, e)) return false;
        var zones = Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(w, e)!.Zones;
        for (int k = 0; k < zones.Count; k++) if (zones[k].Has((byte)part)) return true;
        return false;
    }

    private static string PartName(EntityRepository w, Entity e, int part)
    {
        var plan = Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(w, e)?.Plan ?? Fdp.Toolkit.Physics.BodyParts.BodyPlan.None;
        byte p = (byte)part;
        return plan switch
        {
            Fdp.Toolkit.Physics.BodyParts.BodyPlan.Person => Fdp.Toolkit.Physics.BodyParts.PersonPart.NameOf(p),
            Fdp.Toolkit.Physics.BodyParts.BodyPlan.TrackedVehicle or Fdp.Toolkit.Physics.BodyParts.BodyPlan.WheeledVehicle or Fdp.Toolkit.Physics.BodyParts.BodyPlan.Watercraft => Fdp.Toolkit.Physics.BodyParts.VehiclePart.NameOf(p),
            Fdp.Toolkit.Physics.BodyParts.BodyPlan.Rotorcraft or Fdp.Toolkit.Physics.BodyParts.BodyPlan.FixedWing => Fdp.Toolkit.Physics.BodyParts.AircraftPart.NameOf(p),
            Fdp.Toolkit.Physics.BodyParts.BodyPlan.WeaponSystem => Fdp.Toolkit.Physics.BodyParts.WeaponPart.NameOf(p),
            _ => PartWords[part],
        };
    }
    private static readonly string[] PartWords = BuildPartWords();
    private static string[] BuildPartWords() { var a = new string[Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts]; for (int i = 0; i < a.Length; i++) a[i] = "Damage " + i; return a; }

    private static FormField DamagePart(int part) => new()
    {
        Label = PartWords[part], Expert = true, Attribute = "Damage.Part.*", SubIndex = (short)part, Min = 0, Max = 255,
        Has = (w, e) => HasPart(w, e, part),
        LabelFor = (w, e) => PartName(w, e, part),
    };

    private static bool HasMobilityZone(EntityRepository w, Entity e)
    {
        if (!HasBody(w, e)) return false;
        var zones = Fdp.Toolkit.Physics.BodyParts.BodyZones.Of(w, e)!.Zones;
        for (int k = 0; k < zones.Count; k++) if (zones[k].Effect == WoundEffect.Mobility) return true;
        return false;
    }

    /// <summary>⭐ CE-18068 — it carries a weapon that holds rounds, and it is no unit (a unit shows its men's ammunition as a gauge).</summary>
    private static bool HasRounds(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<WeaponState>() && w.HasComponent<WeaponState>(e) && w.GetComponentRO<WeaponState>(e).MaxAmmo > 0 && !UnitFacts.IsUnit(w, e);

    private static readonly FormField[] DamageFields = BuildDamageFields();
    private static FormField[] BuildDamageFields()
    {
        var f = new FormField[Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts + 1];
        for (int i = 0; i < Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts; i++) f[i] = DamagePart(i);
        f[^1] = new FormField { Label = "Mobility kill", Kind = FieldKind.Toggle, Expert = true, Attribute = "Damage.MobilityKill", Has = HasMobilityZone };
        return f;
    }


    // ⚠ The row words a declaration reads are declared ABOVE it: static initialisers run in file order, so a word array below `Unit` was still null when
    //   its lists were built (measured: Carried by / Carries / Second man / Kit had no RowLabels — their words were missing from the label column).
    private static readonly string[] CarryWords = { "Carried", "Carried", "Dragged", "Stretcher", "Second man" };   // by CarryMode (Seated reads as Carried), then the assistant
    private static readonly string[] StationWords = { "Hands", "Back", "Hidden" };
    /// <summary>⭐ SD-S5e — the Kit list's row words, by the row's place (static: the label column lines up).</summary>
    private static readonly string[] KitWords = { "Kit 1", "Kit 2", "Kit 3", "Kit 4", "Kit 5", "Kit 6", "Kit 7", "Kit 8", "Kit 9", "Kit 10", "Kit 11", "Kit 12" };

    /// <summary>The key as the row shows it, with no string made (the form reads it every frame).</summary>
    private static FixedString64 KeyText(FixedString32 key)
    {
        Span<char> chars = stackalloc char[32];
        return new FixedString64(chars.Slice(0, key.CopyTo(chars)));
    }

    /// <summary>⭐ CE-18095 — writes the unit's <c>RefKey</c> as one undo step; a duplicate or a key that is too long is refused with the reason, an empty text takes it away.</summary>
    internal static string? SetRefKey(EntityRepository w, Entity e, string text)
    {
        var scope = Hrot.UI.Common.Rules.AuthoredRules.ScopeOf(w);
        scope.Invalidate();   // a key given a moment ago counts
        var current = w.HasComponent<Fdp.Toolkit.Scenario.RefKey>(e) ? w.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(e) : default;
        if (!Fdp.Presentation.Editing.ReferenceLeafDrawers.TryApplyRefKey(text, current, scope, out var key, out var problem)) return problem;
        Fdp.Toolkit.Replication.Edits.EditSteps.Run(w, e, "Set the key", (sim, x) =>
        {
            bool has = sim.HasComponent<Fdp.Toolkit.Scenario.RefKey>(x);
            if (key.Value.IsEmpty) { if (has) sim.RemoveComponent<Fdp.Toolkit.Scenario.RefKey>(x); }
            else if (has) sim.SetComponent(x, key);
            else sim.AddComponent(x, key);
        });
        return null;
    }

    /// <summary>
    /// ⭐ D3 — the <b>Unit</b> form (§3): name · side · posture · strength · playable side / slot; ⚙ the entity's network id and TKB template.
    /// ⏳ Not yet (each needs a field kind or an attribute this commit does not add): the type's name (a derived, cached text), rounds of mounts 1–3 (<c>Ammo.*</c>
    /// with a sub-index; not saved with a scenario yet, CE-18069), the owner node, the loaded round.
    /// </summary>
    public static readonly FormDecl Unit = new()
    {
        Id = "form.unit", Title = "Unit", Order = 10, Requires = new[] { typeof(EntityInfo) },
        Fields = Concat(new[]
        {
            new FormField { Label = "Name", Section = "Identity", Kind = FieldKind.Text, Attribute = "Name" },
            new FormField
            {
                Label = "Side", Kind = FieldKind.Choice, Attribute = "Affiliation", Choices = Sides,
                ChoiceValue = SideChoiceValue,
            },
            // ⭐ CE-8614 (exp/agg-ui, DESIGN_Stochastic_Unit_UI §4 UI-1; the attribute rows are agg-backend's CE-8015, NOTE_AggBackend_To_Agg_Contract §3e) — the
            //   RESOLUTION section of a unit that carries AggregateUnit: its AUTHORED start resolution (saved; live, the instructor changes it through the Pin —
            //   UI-9), the echelon (read-only), the formation, the frontage × depth and heading (read-only: no attribute rows yet), the prepared level. Each row patches through the ONE attribute path (component + wire).
            new FormField
            {
                Label = "Resolution", Section = "Resolution", Kind = FieldKind.Choice, Attribute = "Aggregate.Resolution", Choices = Resolutions,
                Has = UnitFacts.IsAggregate,
                ReadNumber = (w, e) => w.GetComponentRO<Fdp.Toolkit.Aggregate.AggregateUnit>(e).Effective is Fdp.Toolkit.Aggregate.AggregateResolution.Physical ? 0 : 1,   // unset reads as Physical; a (never requested) Fusion unit shows as Stochastic (R-8008)
                ChoiceValue = i => AttributeValue.FromInt(i == 0 ? (int)Fdp.Toolkit.Aggregate.AggregateResolution.Physical : (int)Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic),
                ChoiceIcons = ResolutionIcons,   // mockup ①: two glyph toggles (R-8008: no Fusion), the chosen word after them
                ChoiceNote = UnitFacts.ResolutionNote,
            },
            new FormField { Label = "Echelon", Kind = FieldKind.Text, Has = UnitFacts.IsAggregate, ReadText = UnitFacts.EchelonText },
            new FormField { Label = "Formation", Kind = FieldKind.Choice, Attribute = "Aggregate.Formation", Choices = Formations, Has = UnitFacts.IsAggregate, ChoiceValue = i => AttributeValue.FromInt(i) },
            // ⭐ CE-8022 ① — editable through the attribute path (agg-backend's Aggregate.Width / Depth / Heading rows, 87e90046f)
            new FormField { Label = "Frontage", Attribute = "Aggregate.Width", Min = 0, Has = UnitFacts.IsAggregate },
            new FormField { Label = "Depth", Attribute = "Aggregate.Depth", Min = 0, Has = UnitFacts.IsAggregate },
            new FormField { Label = "Heading", Attribute = "Aggregate.Heading", Min = 0, Max = 360, Has = UnitFacts.IsAggregate },
            new FormField { Label = "Prepared", Kind = FieldKind.Choice, Attribute = "Aggregate.Prepared", Choices = PreparedLevels, Has = UnitFacts.IsAggregate, ChoiceValue = i => AttributeValue.FromInt(i) },
            // ⭐ CE-18087 (tutorial T73) — the rounds its men start with: one share for the whole unit (a stochastic unit has no weapon of its own, so the Rounds row below never shows)
            new FormField { Label = "Ammunition (%)", Min = 0, Max = 1, Slider = true, Percent = true, Has = static (w, e) => UnitFacts.IsAggregate(w, e) && Hrot.Core.Tkb.StochasticUnitFill.TryAmmunition(w, e, out _),
                            ReadNumber = static (w, e) => Hrot.Core.Tkb.StochasticUnitFill.TryAmmunition(w, e, out float share) ? share : 0.0,
                            Apply = static (w, e, v, _) => { Fdp.Toolkit.Replication.Edits.EditSteps.Run(w, e, "Set the unit's ammunition", (sim, x) => Hrot.Core.Tkb.StochasticUnitFill.SetAmmunition(sim, x, (float)v)); return null; },
                            InfoTip = "What every man starts with, as a part of his full load. They fire it off and then stop." },
            // ⭐ CE-8615 (UI-9, mockup ⑤) — while the unit CHANGES resolution: what to what and who asked, the stage in thirds, the men created and the deadline
            new FormField { Label = "Changing", Kind = FieldKind.Text, Has = SplitProgress.IsChanging, ReadText = SplitProgress.ChangeText },
            new FormField { Label = "Stage", Kind = FieldKind.Gauge, Has = SplitProgress.IsChanging, ReadText = (w, e) => SplitProgress.StageGauge(w, e).Text, ReadGauge = SplitProgress.StageGauge },
            new FormField { Label = "Progress", Kind = FieldKind.Text, Has = SplitProgress.IsChanging, ReadText = SplitProgress.ProgressText },
            new FormField
            {
                Label = "Posture", Section = "State", Kind = FieldKind.Choice, Attribute = "Stance", Choices = Stances,
                ChoiceValue = i => AttributeValue.FromInt(i),
            },
            // ⭐ CE-4961 (LC-34, Add Entity D6c; mockup docs/UX/floor-3d-visual.svg) — Level: the floors of the building a man stands in, top first; ONLY while the terrain stacks more than one level at his feet.
            //   A pick is the SAME command as PgUp / PgDn on the map (FloorOps.MoveTo → EditOp.MoveToSurfaceLevel, owner-routed, one undo step).
            new FormField
            {
                Label = "Level", Kind = FieldKind.ListChoice,
                Has = LevelFacts.Has, ReadText = LevelFacts.Text, ListChoices = LevelFacts.Items, ListChoiceApply = LevelFacts.Apply,
            },
            // ⭐ U-24 / S5 (DESIGN_Initial_State §3) — the weapon's start state: posture and what is in hand (B-5 S2 attributes 70 / 73; the brain's owner applies them)
            new FormField
            {
                Label = "Weapon", Kind = FieldKind.Choice, Attribute = "Weapon.Posture", Choices = WeaponPostures,
                Has = IsMan,   // ⭐ CE-4973 (LC-47) — a man's row: a squad's Unit tab showed a soldier's rows
            },
            // ⭐ U-24 / S5 (details-forms-visual.svg) — Weapon [Aimed ▾] at [pick] on ONE row: the unit his weapon points at (Weapon.AimTarget, 72 — the target's network id, 0 clears; resolved on the applying node)
            new FormField
            {
                Label = "Aimed at", Kind = FieldKind.Pick, Inline = true, InlineCaption = "at",
                Has = HasWeaponPosture,
                ReadText = AimTargetName,   // derived: the picked unit's NAME — the attribute (Weapon.AimTarget) reads a network id
                PickApply = AimAt,
                Apply = (w, e, v, _) => { WriteAimTarget(w, e, 0, "Clear the aim"); return null; },
            },
            new FormField
            {
                Label = "In hand", Kind = FieldKind.Choice, Attribute = "Weapon.HeldItem", Choices = HeldItems,
                Has = IsMan,   // ⭐ CE-4973
            },
            // ⭐ CE-6639 — a vehicle's light discipline (authored state, Vehicle Appearance §6b): only a type with light groups has lights to discipline
            new FormField
            {
                Label = "Lights", Kind = FieldKind.Choice, Attribute = "Lights.Discipline", Choices = Disciplines,
                Has = HasLights,
                ReadNumber = ReadDiscipline,   // a vehicle the light rule has not judged yet has no component: it is Normal
                ChoiceValue = i => AttributeValue.FromInt(i),
            },
            // ⭐ CE-6703 (found walking T118) — the crew's emergency BEACON switch: the ONE request (VehicleRequests.SwitchBeacon); only the
            //   scenario runner had it. A running world applies it (the lights rule); the box shows the switch.
            new FormField
            {
                Label = "Beacon", Kind = FieldKind.Choice, Choices = OffOn,
                Has = HasBeacon,
                ReadNumber = ReadBeaconSwitch,
                Apply = static (w, e, v, _) => Fdp.Toolkit.Behavior.VehicleRequests.SwitchBeacon(w, e, v > 0.5) ? null : "this world takes no light requests",
                InfoTip = "The emergency beacon switch. It lights in a running preview.",
            },
            new FormField
            {
                Label = "Strength", Attribute = "Health.Current", Min = 0,
                MaxOf = (w, e) => w.GetComponentRO<Health>(e).Max,   // derived: the max — no attribute reads it   // reads "80 / 100"; the write stays Health.Current
                Action = Revive,   // ⭐ CE-11061 (Injury States §9) — the trailing Revive; the number above sets ONLY the number (R-11021)
            },
            // ⭐ CE-18068 (tutorial T52; DESIGN_Details_Forms §3 "rounds per mount") — the FIRST weapon's rounds. Mounts 1–3 live on child parts a scenario does not save, so they are not offered.
            new FormField { Label = "Rounds", Attribute = "Ammo.*", SubIndex = 0, Min = 0, Has = HasRounds, MaxOf = static (w, e) => w.GetComponentRO<WeaponState>(e).MaxAmmo,
                            InfoTip = "For its first weapon: a man's rifle, a tank's main gun, a jet's cannon. Missiles and other mounts start full." },
            // ⭐ CE-18051 (tutorial T34; mockup blueprints/img/drone-battery-row.svg) — what a drone or a plane has left to fly on: ONE state (DroneBattery), named by what it is on this type
            new FormField { Label = "Battery (%)", Attribute = "Energy.Left", Min = 0, Max = 1, Slider = true, Percent = true, Has = static (w, e) => HasEnergy(w, e) && Fdp.Toolkit.Motion.DroneBatteries.IsUnmannedAir(w.GetDisType(e)),
                            InfoTip = "What the drone starts with. It drains in the air; empty, it comes down where it is." },
            new FormField { Label = "Fuel (%)", Attribute = "Energy.Left", Min = 0, Max = 1, Slider = true, Percent = true, Has = static (w, e) => HasEnergy(w, e) && !Fdp.Toolkit.Motion.DroneBatteries.IsUnmannedAir(w.GetDisType(e)),
                            InfoTip = "What the plane starts with. It drains in the air; a turnaround fills it." },
            // ⭐ CE-18066 / CE-18067 (tutorial T52) — how an aircraft starts: the height a type is placed at (300 m for a jet) was fixed, and a pilot's skill had no control
            new FormField { Label = "Height above ground", Has = AircraftStart.Flies, ReadNumber = AircraftStart.HeightAboveGround, Apply = AircraftStart.SetHeight, Min = 0, Max = 15000, Unit = "m",
                            InfoTip = "Where it starts, over the ground under it. 0 is parked." },
            // ⭐ CE-6706 — a plane's start attitude and speed
            new FormField { Label = "Start speed", Has = AircraftStart.IsPlane, ReadNumber = AircraftStart.StartSpeed, Apply = AircraftStart.SetStartSpeed, Min = 0, Max = 700, Unit = "m/s",
                            InfoTip = "Along the nose. 0: the flight model gives it its own speed." },
            new FormField { Label = "Dive angle", Has = AircraftStart.IsPlane, ReadNumber = AircraftStart.DiveDeg, Apply = AircraftStart.SetDive, Min = -89, Max = 89, Unit = "deg",
                            InfoTip = "Nose down at the start; negative climbs." },
            new FormField { Label = "Inverted", Kind = FieldKind.Choice, Choices = OffOn, Has = AircraftStart.IsPlane, ReadNumber = AircraftStart.Inverted, Apply = AircraftStart.SetInverted,
                            InfoTip = "Starts upside down." },
            new FormField { Label = "Pilot", Kind = FieldKind.Choice, Choices = PilotSkills, Has = Fdp.Toolkit.Motion.Fighters.Is, ReadNumber = AircraftStart.Skill, Apply = AircraftStart.SetSkill,
                            InfoTip = "How fast he reacts, how hard he turns and how well he decides in an air fight." },
            // ⭐ CE-18061 (tutorial T10b) — a vehicle rigged for an airdrop (Crew & cargo ▸ Cargo hold of the aircraft rigs it): how long its men take to free it once it is down
            new FormField { Label = "Time to free it", Attribute = "Cargo.DeRigSeconds", Min = 1, Max = 3600, InfoTip = "It is lashed to a platform for the drop. Two men beside it free it in this time; until then it cannot move." },
            // ⭐ CE-6501 (DESIGN_Bridge_Laying §13, mockup ③) — a bridge engineer: what it does with its span, and the last refusal in its own words (read-only)
            new FormField { Label = "Bridge", Kind = FieldKind.Text, Has = BridgeFacts.IsBridgeLayer, ReadText = BridgeFacts.StateText },
            new FormField { Label = "Refused", Kind = FieldKind.Text, Has = BridgeFacts.IsRefused, ReadText = BridgeFacts.RefusalText },
            // ⭐ CE-8601 (exp/agg-ui, DESIGN_Stochastic_Unit_UI §4 UI-3) — a UNIT's strength and ammunition: men present / authorized + the SITREP colour (UnitStrength,
            //   the ONE strength seam) and its rounds (the staff's RoundsOf / AmmoOf). Read-only, derived; a man keeps his Health row below.
            //   ⭐ CE-8606 (UI-10) — drawn as GAUGES: the bar in the SITREP colour with the numbers on it, the thresholds as ticks, the word + glyph chip
            new FormField
            {
                Label = "Strength", Kind = FieldKind.Gauge,
                Has = UnitFacts.IsUnit,
                ReadText = UnitFacts.StrengthText,
                ReadGauge = UnitFacts.StrengthGauge,
            },
            new FormField
            {
                Label = "Ammunition", Kind = FieldKind.Gauge,
                Has = (w, e) => UnitFacts.IsUnit(w, e) && !UnitFacts.AmmoText(w, e).IsEmpty,
                ReadText = UnitFacts.AmmoText,
                ReadGauge = UnitFacts.AmmoGauge,
            },
            new FormField
            {
                Label = "Vehicles", Kind = FieldKind.Gauge,
                Has = UnitFacts.HasVehicles,
                ReadText = UnitFacts.VehiclesText,
                ReadGauge = UnitFacts.VehiclesGauge,
            },
            new FormField
            {
                // ⭐ CE-15017 (found walking tutorial T69) — an aircraft's height above the ground: where a flight, or a jump, starts
                Label = "Height", Unit = "m", Min = 0, InfoTip = "above the ground under it; 0 = parked, on its wheels",
                Has = FlightHeight.Has,
                ReadNumber = FlightHeight.Read,
                Apply = (w, e, v, _) => FlightHeight.Set(w, e, v),
            },
            new FormField
            {
                // ⭐ CE-15015 (found walking tutorial T68) — a drawn route could not be CLOSED: a plane's racetrack, a patrol's round
                Label = "Closed loop", Kind = FieldKind.Toggle, InfoTip = "a line from the last waypoint back to the first, round and round",
                Has = (w, e) => w.HasManagedComponent<Hrot.Map.Common.Components.RoutePlan>(e),
                ReadNumber = (w, e) => ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<Hrot.Map.Common.Components.RoutePlan>(e) is { IsLoop: true } ? 1 : 0,
                Apply = (w, e, v, _) =>
                {
                    Fdp.Toolkit.Replication.Edits.EditSteps.Run(w, e, "Route loop", (sim, x) =>
                    {
                        if (((Fdp.ModuleHost.Abstractions.ISimulationView)sim).GetManagedComponentRO<Hrot.Map.Common.Components.RoutePlan>(x) is { } plan) sim.SetManagedComponent(x, plan with { IsLoop = v != 0, Version = plan.Version + 1 });
                    });
                    return null;
                },
            },
            new FormField
            {
                // ⭐ U-23 part 5 — the make-playable toggle (was the Playable tab's): an owner-side add / remove, the ONE op (PlayableOps)
                Label = "Playable", Kind = FieldKind.Toggle,
                Has = (w, e) => w.IsComponentTypeRegistered<Hrot.Common.Playable>() && IsActor(w, e),   // ⭐ CE-6592 ⑨ — not a map graphic
                ReadNumber = (w, e) => w.HasComponent<Hrot.Common.Playable>(e) ? 1 : 0,   // derived: the PRESENCE of the component — no attribute reads that
                Apply = (w, e, v, _) => PlayableOps.SetPlayable(w, e, v != 0) ? null : "not available",
            },
            new FormField
            {
                Label = "Slot", Kind = FieldKind.Text, Inline = true, InlineCaption = "slot", Attribute = "Playable.SlotName",
            },
            new FormField
            {
                Label = "Playable for", Kind = FieldKind.Choice, Attribute = "Playable.Side", Choices = Sides,
                ChoiceValue = SideChoiceValue,
            },
            // ⭐ U-24 / S5 (DESIGN_Initial_State §4.2) — Carried as: HOW the soldier carries him (Carried · Dragged · Stretcher). Shown only for a man a PERSON carries. Not an attribute: it re-issues the ONE embark
            //   (EmbarkOrders.Embark) with the new mode — Embarkation.TryEmbark re-carries a man already in his seat (backend NOTE_Backend_To_Ui_Carry_Mode_And_Damage_Built ①).
            new FormField
            {
                Label = "Carried as", Kind = FieldKind.Choice, Choices = CarriedAsWords,
                Has = IsCarried,
                ReadNumber = (w, e) => CarriedAsIndex(w, e),   // derived: the carry mode of the carrier's seat — no attribute
                Apply = (w, e, v, _) => CarriedAs(w, e, (int)v),
            },
            // ⭐ CE-6673 — Stowed in: WHICH of his carrier's stations a carried WEAPON sits in (Hands · Back · Hidden — a hidden one arms nobody and nobody sees it). Not an attribute: the ONE restation
            //   (CarryStations.Move on the node that owns the man's list, else asked of it)
            new FormField
            {
                Label = "Stowed in", Kind = FieldKind.Choice, Choices = StationWords,
                Has = IsStationWeapon,
                ReadNumber = (w, e) => StationIndex(w, e),
                Apply = (w, e, v, _) => Stow(w, e, (int)v),
            },
            // ⭐ CE-4951 (LC-23, docs/UX/DESIGN_Details_Forms.md §7, mockup unit-role-visual.svg) — the ROLE row, drawn right under the Commander list and only while he HAS a commander: a combo of the TacticalDesignation
            //   words the squad's plays read (grouped Leads · Fights as · support, each glyph in its colour), the ⓘ says what they read it for. Not an attribute: it re-sends the SAME commander with the new role
            //   through the ORBAT's one write (EditOp.SetCommander) — the owner re-assigns in place.
            new FormField
            {
                Label = "Role", Kind = FieldKind.Choice, Choices = MemberRoles.Words, ChoiceMenu = MemberRoles.Menu, InfoTip = MemberRoles.InfoTip, AfterList = "Commander",
                Has = (w, e) => !CommanderOf(w, e).IsNull,
                ReadNumber = (w, e) => (double)(ushort)MemberRoles.RoleOf(w, e),   // derived: UnitSubordinate.Designation — no attribute
                Apply = (w, e, v, _) => MemberRoles.SetRole(w, e, (Fdp.Core.CommandHierarchy.TacticalDesignation)(ushort)v),
            },
            // ⭐ CE-18048 (user, D-2's second step; mockup docs/blueprints/img/fire-team-rows.svg) — his FIRE TEAM under his role, for a man in a unit (a squad in a platoon has none): what From the ORBAT… lists
            //   and the squad's own drills split by. Sent as the role is.
            new FormField
            {
                Label = "Fire team", Kind = FieldKind.Choice, Choices = MemberRoles.TeamWords, AfterList = "Commander",
                Has = (w, e) => !CommanderOf(w, e).IsNull && !IsUnitEntity(w, e),
                ReadNumber = (w, e) => (double)(byte)MemberRoles.TeamOf(w, e),   // derived: UnitSubordinate.FireTeam — no attribute
                Apply = (w, e, v, _) => MemberRoles.SetTeam(w, e, (Fdp.Core.CommandHierarchy.FireTeam)(byte)v),
            },
            // ⭐ U-24 / S6 (DESIGN_Initial_State §4.2) — the Character section: the EFFECTIVE value shown, a blue reset arrow when an authored value differs from the type's (a NEGATIVE write clears the authored bit)
            Character<Fdp.Toolkit.Behavior.Components.CombatProficiency>("Skill", "Proficiency", "Character",
                effective: static (w, e) => Fdp.Toolkit.Behavior.Components.ProficiencyOf.Value(w, e),
                type: (w, e) =>   // derived: the TYPE's value (the reader gives the effective one)
                {
                    if (!w.HasComponent<Fdp.Toolkit.Behavior.Components.CombatProficiency>(e)) return null;
                    var p = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CombatProficiency>(e);
                    if ((p.Set & Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet) == 0) return null;
                    return (p.Set & Fdp.Toolkit.Behavior.Components.CombatProficiency.UnitSet) != 0 ? p.Unit
                         : (p.Set & Fdp.Toolkit.Behavior.Components.CombatProficiency.TypeDefaultSet) != 0 ? p.TypeDefault : Fdp.Toolkit.Behavior.Components.ProficiencyOf.Regular;
                }),
            Trait("Bravery", "Temperament.RiskAcceptance", static (w, e) => Fdp.Toolkit.Behavior.Components.TemperamentOf.RiskAcceptance(w, e), Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet,
                Fdp.Toolkit.Behavior.Components.TemperamentOf.DefaultRiskAcceptance, t => t.TypeRiskAcceptance),
            Trait("Obedience", "Temperament.Obedience", static (w, e) => Fdp.Toolkit.Behavior.Components.TemperamentOf.Obedience(w, e), Fdp.Toolkit.Behavior.Components.CombatTemperament.ObedienceSet,
                Fdp.Toolkit.Behavior.Components.TemperamentOf.DefaultObedience, t => t.TypeObedience),
            Trait("Nerve", "Temperament.Nerve", static (w, e) => Fdp.Toolkit.Behavior.Components.TemperamentOf.Nerve(w, e), Fdp.Toolkit.Behavior.Components.CombatTemperament.NerveSet,
                Fdp.Toolkit.Behavior.Components.TemperamentOf.DefaultNerve, t => t.TypeNerve),
            Trait("Resolve", "Temperament.Resolve", static (w, e) => Fdp.Toolkit.Behavior.Components.TemperamentOf.Resolve(w, e), Fdp.Toolkit.Behavior.Components.CombatTemperament.ResolveSet,
                Fdp.Toolkit.Behavior.Components.TemperamentOf.DefaultResolve, t => t.TypeResolve),
            // ⭐ U-23 part 5 — what the Summary tab showed (read-only, expert): position (rebuilt only after a move > 5 cm), kind, the DIS type (the colon form), the style's affiliation where it differs
            new FormField
            {
                Label = "Position", Kind = FieldKind.Text, Expert = true,
                Has = EntityFacts.HasPosition,
                ReadText = EntityFacts.PositionFixed,
            },
            new FormField
            {
                Label = "Kind", Kind = FieldKind.Text, Expert = true,
                Has = (w, e) => !EntityFacts.KindFixed(w, e).IsEmpty,
                ReadText = EntityFacts.KindFixed,
            },
            new FormField
            {
                Label = "DIS type", Kind = FieldKind.Text, Expert = true,
                Has = (w, e) => !EntityFacts.DisFixed(w, e).IsEmpty,
                ReadText = EntityFacts.DisFixed,
            },
            new FormField
            {
                Label = "Shown as", Kind = FieldKind.Text, Expert = true,
                Has = (w, e) => !EntityFacts.ShownAsFixed(w, e).IsEmpty,
                ReadText = EntityFacts.ShownAsFixed,
            },
            // ⭐ CE-18095 (tutorial T88) — his authored name for references (RefKey, Scenario Rules SR-63): a rule, an order or a macro finds him as "@Key". Nothing in the editor could write it.
            new FormField
            {
                Label = "Key", Kind = FieldKind.Text, Expert = true, Has = static (w, _) => w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.RefKey>(),
                ReadText = static (w, e) => w.HasComponent<Fdp.Toolkit.Scenario.RefKey>(e) ? KeyText(w.GetComponentRO<Fdp.Toolkit.Scenario.RefKey>(e).Value) : default,
                Apply = static (w, e, _, text) => SetRefKey(w, e, text ?? ""),
                InfoTip = "The name rules, orders and macros find this one by, written @Key there. Empty = none.",
            },
            new FormField
            {
                Label = "Entity id", Expert = true,
                Has = (w, e) => w.IsComponentTypeRegistered<NetworkIdentity>() && w.HasComponent<NetworkIdentity>(e),
                ReadNumber = (w, e) => w.GetComponentRO<NetworkIdentity>(e).Value,
            },
            new FormField
            {
                Label = "TKB template", Expert = true,
                Has = (w, e) => w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(e),
                ReadNumber = (w, e) => (long)w.GetComponentRO<TkbIdentity>(e).TkbType,
            },
            // ⭐ CE-6624 (moving rooms §7.13 TE-6) — a CAR on a track (a lift car, a train car): what it is, read-only (from its type and its coupling); its Coupled behind list is below
            new FormField { Label = "Kind", Section = "Track", Kind = FieldKind.Text, Has = TrackCars.Is, ReadText = TrackCars.KindText },
            new FormField { Label = "Speed", Kind = FieldKind.Text, Has = TrackCars.Is, ReadText = TrackCars.SpeedText },
            new FormField { Label = "Route", Kind = FieldKind.Text, Has = TrackCars.IsPath, ReadText = TrackCars.RouteText },
        }, DamageFields),
        // ⭐ U-24 / S5 — Aboard: the vehicle and seat he rides in, Take off; Board… picks a vehicle — the ONE embark path (EmbarkOrders), as Crew & cargo
        Lists = new[]
        {
            // ⭐ CE-6624 (moving rooms §7.13 TE-4, TE-5) — COUPLED BEHIND: the car in front of a train car, how far behind. Couple behind… → the ONE attribute (Track.CoupleTo, applied
            //   on the owner, Behind measured there — WYSIWYG); Uncouple → remove the coupling. Refusals: itself · not a train car · a loop · already coupled.
            new FormList
            {
                Label = "Coupled behind",
                Has = TrackCars.IsPath,
                Fill = TrackCars.FillCoupled,
                Footer = (w, e) => TrackCars.IsCoupled(w, e) ? null : "leads — runs its own route",
                RemoveLabel = "Uncouple",
                Remove = (w, it) => TrackCars.Uncouple(w, it.Item),
                AddLabel = "Couple behind...",
                Add = TrackCars.CoupleBehind,
            },
            new FormList
            {
                Label = "Aboard", RowLabels = RoleWords,
                Has = IsMan,   // ⭐ CE-4973 — a man's list, not a unit's
                Fill = FillAboard,
                Footer = (w, e) => IsAboard(w, e) ? null : "not aboard",
                RemoveLabel = "Take off",
                Remove = (w, it) => TakeOff(w, it.Item),   // ⭐ CE-18022 — a unit takes its men off
                AddLabel = "Board...",
                Add = (w, unit, vehicle) => IsAboard(w, unit) ? "already aboard — take him off first" : PutAboard(w, vehicle, unit),
            },
            // ⭐ U-24 / S5 + R-4157 — knows about: the SEEDS this station sent for him (Add… seeds a target through the ONE order, KnowledgeOrders.SeedTarget → Edits.Submit(Interact), applied on the node that runs his brain), each with its
            //   outcome — pending · applied · refused. ⛔ Not what he knows NOW: that is TargetMemory, shown on the Brain tab where the brain runs. ⛔ no Remove: nothing in the engine forgets a target on request.
            new FormList
            {
                Label = "Knows about", RowLabels = SeedWords,
                Has = IsActor,   // ⭐ CE-6592 ⑨ — not a map graphic
                Fill = FillSeeds,
                Footer = SeedsFooter,
                AddLabel = "Add...",
                Add = SeedKnown,
            },
            // ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-173 ①, mockup devices-equip.svg 28) — KIT: the devices in his kit stations (DeviceEquip.KitOf), Take away → the ONE
            //   DeviceEquip.TakeAway; the footer counts the free kit stations. Equip… opens the ONE type picker on Devices (mockup 29) and the chosen type goes to the ONE
            //   DeviceEquip.Equip — the same action as the map's Equip ▸ (D-173: three ways in, one action). Shown only for a man with a kit station.
            new FormList
            {
                Label = "Kit", RowLabels = KitWords,
                Has = HasDeviceStations,
                Fill = FillKit,
                Open = SelectItem,   // ⭐ CE-18038 — D-175: the Device form is opened by selecting a Kit row
                Footer = KitFooter,
                RemoveLabel = "Take away",
                Remove = TakeAwayDevice,
                AddLabel = "Equip...", TypeGroup = DevicesGroup, TypeTitle = "Equip a device", TypeAction = "Equip",
                AddType = (w, unit, type) => Hrot.Common.EntityCreation.DeviceEquip.Equip(w, unit, type),
            },
            // ⭐ L-13 / CE-4313 (Scenario lifecycle LC-5) — the COMMANDER row: who he answers to (the ORBAT's Command relation). Commander… → the ONE write path the
            //   ORBAT's drop takes (`Edits.Submit(EditOp.SetCommander)`), refused by the ORBAT's own rule (`CommandHierarchyAdapter.ReparentRefusal`); Detach → no commander.
            new FormList
            {
                Label = "Commander",
                Has = IsActor,   // ⭐ CE-6592 ⑨ — not a map graphic
                Fill = FillCommander,
                Footer = (w, e) => CommanderOf(w, e).IsNull ? "no commander" : null,
                RemoveLabel = "Detach",
                Remove = (w, it) => { Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.SetCommander(it.Item, Entity.Null, "Detach from its commander")); },
                AddLabel = "Commander...",
                Add = AssignCommander,
            },
            // ⭐ CE-13114 (Water & Boats §10.12) — STOWED ABOARD: the ship a squad's men wait in until it launches them in its boats. Only for a squad.
            new FormList
            {
                Label = "Stowed aboard",
                Has = LandingForce.IsSquad,
                Fill = LandingForce.Fill,
                Footer = (w, e) => LandingForce.ShipOf(w, e).IsNull ? "not aboard a ship" : "its men appear when the ship launches its boats",
                RemoveLabel = "Take off",
                Remove = (w, it) => LandingForce.TakeOff(w, it.Item),
                AddLabel = "Stow aboard...",
                Add = LandingForce.Stow,
            },
            // ⭐ U-24 / S5 — carried by: a soldier carries him (Carried · Dragged · Stretcher + the second man of a stretcher). Put down → the ONE disembark; Carried by… → the ONE embark with a carry mode.
            //   how he is carried is the Carried as field; the second man of a stretcher is the Second man list
            new FormList
            {
                Label = "Carried by", RowLabels = CarryWords,
                Has = IsMan,   // ⭐ CE-4973 — a man's list, not a unit's
                Fill = FillCarried,
                Footer = (w, e) => IsCarried(w, e) ? null : "not carried",
                RemoveLabel = "Put down",
                Remove = (w, it) => Hrot.Common.Orders.EmbarkOrders.Disembark(w, it.Item),
                AddLabel = "Carried by...",
                Add = CarriedBy,
            },
            // ⭐ U-24 / S5 — carries: one line per weapon in a station of HIS carrier buffer — in his Hands, on his Back, or Hidden. Drop → the ONE disembark; Add… → the ONE embark (the owner puts it in the FIRST free
            //   station that accepts it — `Embarkation.FreeStation`). WHICH station is the weapon's *Stowed in* field (CE-6673)
            new FormList
            {
                Label = "Carries", RowLabels = StationWords,
                Has = IsMan,   // ⭐ CE-4973 — a man's list, not a unit's
                Fill = FillCarries,
                Footer = (w, e) => HasStations(w, e) ? null : "carries nothing",
                RemoveLabel = "Drop",
                Remove = (w, it) => Hrot.Common.Orders.EmbarkOrders.Disembark(w, it.Item),
                AddLabel = "Add...",
                Add = AddWeapon,
            },
            // ⭐ U-24 / S5 — second man: the man at the other end of a stretcher. Add… re-carries him as a stretcher with that man (the ONE embark); Let go → carried by one man again. Only for a man a person carries.
            new FormList
            {
                Label = "Second man", RowLabels = CarryWords,
                Has = IsMan,   // ⭐ CE-4973 — a man's list, not a unit's
                Fill = FillSecondMan,
                Footer = (w, e) => IsCarried(w, e) ? null : "not carried",
                RemoveLabel = "Let go",
                Remove = (w, it) => CarriedAs(w, it.Item, 0),
                AddLabel = "Second man...",
                Add = SecondMan,
            },
        },
    };

    private static FormField[] Concat(FormField[] a, FormField[] b) { var r = new FormField[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }

    private static readonly string[] UnitWords = { "Unit" };


    private static bool HasStations(EntityRepository w, Entity e)
        => w.IsAlive(e) && w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierStations>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>(e)
           && w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e);

    /// <summary>One row per WEAPON in one of his stations: <i>Hands</i> (an open station), <i>Back</i> (stowed), <i>Hidden</i> (stowed and concealed); the row's item is the WEAPON (Drop disembarks it).</summary>
    private static void FillCarries(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        if (!HasStations(w, e)) return;
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e);
        ref readonly var stations = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierStations>(e);
        for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
        {
            if (!stations.IsStation(i)) continue;
            var weapon = buf.Passengers[i];
            if (weapon.IsNull || !w.IsAlive(weapon) || !Fdp.Toolkit.Combat.Items.IsMountable(w, weapon)) continue;
            if (Hrot.Common.EntityCreation.DeviceEquip.IsDevice(w, weapon)) continue;   // ⭐ SD-S5e — a device in a kit station is the Kit list's row, not a carried weapon
            into.Add(new FormListItem(stations.IsConcealed(i) ? StationWords[2] : stations.IsStowed(i) ? StationWords[1] : StationWords[0], NameOf(w, weapon, "(a weapon)"), weapon));
        }
    }

    /// <summary>⭐ CE-6673 — a weapon (not a kit device) sitting in one of its carrier's stations.</summary>
    private static bool IsStationWeapon(EntityRepository w, Entity e)
    {
        if (!w.IsAlive(e) || !Fdp.Toolkit.Combat.Items.IsMountable(w, e) || Hrot.Common.EntityCreation.DeviceEquip.IsDevice(w, e)) return false;
        int seat = Fdp.Toolkit.Behavior.CarryStations.SeatOf(w, e, out var man);
        return seat >= 0 && HasStations(w, man) && w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierStations>(man).IsStation(seat);
    }

    private static int StationIndex(EntityRepository w, Entity e)
        => Fdp.Toolkit.Behavior.CarryStations.IsConcealed(w, e) ? 2 : Fdp.Toolkit.Behavior.CarryStations.IsStowed(w, e) ? 1 : 0;

    private static string? Stow(EntityRepository w, Entity weapon, int index)
    {
        int from = Fdp.Toolkit.Behavior.CarryStations.SeatOf(w, weapon, out var man);
        if (from < 0) return "nobody carries it";
        int seat = index == 0 ? Fdp.Toolkit.Behavior.CarryStations.Hands(w, man) : index == 1 ? Fdp.Toolkit.Behavior.CarryStations.Back(w, man) : Fdp.Toolkit.Behavior.CarryStations.Hidden(w, man);
        if (seat < 0) return "he has no such station";
        if (seat == from) return null;
        if (w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man).Passengers[seat] is { IsNull: false }) return "that station is taken";
        // asked, never written here: the man's list is applied by CarryStationSystem where it is owned (the staged editor forwards the event to the sim world)
        return Fdp.Toolkit.Behavior.CarryStations.Ask(w, man, weapon, seat) ? null : "not sent";
    }

    private static string? AddWeapon(EntityRepository w, Entity man, Entity weapon)
    {
        if (!HasStations(w, man)) return "he has nowhere to carry a weapon";
        if (!Fdp.Toolkit.Combat.Items.IsMountable(w, weapon)) return "that is not a weapon";
        return Fdp.Toolkit.Behavior.Embarkation.CanEmbark(w, weapon, man) switch
        {
            Fdp.Toolkit.Behavior.EmbarkResult.Applied => Hrot.Common.Orders.EmbarkOrders.Embark(w, weapon, man) ? null : "not sent",
            Fdp.Toolkit.Behavior.EmbarkResult.AlreadyAboard => "he already carries it",
            Fdp.Toolkit.Behavior.EmbarkResult.Full => "his hands and back are full",
            Fdp.Toolkit.Behavior.EmbarkResult.TooDeep => "it would nest more than 4 carriers deep",
            _ => "he cannot carry that (no station of his takes it, it is a fixed weapon, or he is not in the fight)",
        };
    }

    /// <summary>⭐ CE-4973 (LC-47) — a soldier's rows (his weapon, what is in hand, aboard, carried, carries, second man) are not a UNIT's (a squad, a platoon: <see cref="UnitFacts.IsUnit"/>).</summary>
    private static bool IsMan(EntityRepository w, Entity e) => !UnitFacts.IsUnit(w, e) && !UnitFacts.IsUnitType(w, e) && IsActor(w, e);   // ⭐ CE-4973 / CE-6592 — a man's rows: not a unit, and an actor

    /// <summary>⭐ CE-6592 ⑨ (ui; found walking tutorial T12) — a MAP GRAPHIC (a route, an area, a minefield, a weather region — <see cref="Fdp.Toolkit.Perception.MapGraphic"/>,
    /// the ONE marker <see cref="Fdp.Toolkit.Perception.PhysicalPresence.IsHidden"/> reads) is not an actor: it boards nothing, knows nothing, answers to no commander, is not
    /// playable. 📌 A weather region's Unit tab offered Board…, Knows about, Commander…, Carried by… — every actor row.</summary>
    private static bool IsGraphic(EntityRepository w, Entity e) => Hrot.Presentation.Forms.EntityFacts.IsMapGraphic(w, e);

    private static bool IsActor(EntityRepository w, Entity e) => Hrot.Common.Actions.Actors.IsActor(w, e);   // ⭐ CE-6592 / CE-6624 — THE one test (a map graphic or a car on a track is not an actor)

    private static bool IsPersonCarrier(EntityRepository w, Entity v)
        => w.IsAlive(v) && w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(v);

    private static bool IsCarried(EntityRepository w, Entity e)
        => IsAboard(w, e) && IsPersonCarrier(w, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e).VehicleEntity);

    /// <summary>One row when a PERSON carries him: how (the carry mode), the carrier's name; a second row for his stretcher's second man (no action of its own). The row's item is HIM (Put down disembarks him).</summary>
    private static void FillCarried(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        if (!IsCarried(w, e)) return;
        ref readonly var tag = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e);
        var carrier = tag.VehicleEntity;
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier)) return;
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier);
        int seat = tag.Seat;
        int mode = seat < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity ? (int)buf.ModeOf(seat) : 0;
        into.Add(new FormListItem(CarryWords[mode], NameOf(w, carrier, "(a soldier)"), e));
    }

    private static Entity CarrierOf(EntityRepository w, Entity e) => IsCarried(w, e) ? w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e).VehicleEntity : Entity.Null;

    private static int CarriedAsIndex(EntityRepository w, Entity e)
    {
        var carrier = CarrierOf(w, e);
        if (carrier.IsNull || !w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier)) return 0;
        int seat = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e).Seat;
        if (seat >= Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity) return 0;
        int mode = (int)w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier).ModeOf(seat);
        return mode <= 1 ? 0 : mode - 1;   // Seated reads as Carried
    }

    private static Entity AssistantOf(EntityRepository w, Entity carrier)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier)) return Entity.Null;
        var a = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carrier).Assistant;
        return !a.IsNull && w.IsAlive(a) ? a : Entity.Null;
    }

    /// <summary>Re-carries <paramref name="unit"/> in the way <paramref name="index"/> (<see cref="CarriedAsWords"/>) names — the ONE embark, asked first (<c>CanEmbark</c> predicts the re-carry without writing). A stretcher keeps the second man he has.</summary>
    private static string? CarriedAs(EntityRepository w, Entity unit, int index)
    {
        var carrier = CarrierOf(w, unit);
        if (carrier.IsNull) return "he is not carried";
        if (index < 0 || index >= CarriedAsWords.Length) return "not a way to carry him";
        var mode = (Fdp.Toolkit.Behavior.Components.CarryMode)(index + 1);
        var assistant = mode == Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher ? AssistantOf(w, carrier) : Entity.Null;
        if (mode == Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher && assistant.IsNull) return "a stretcher needs a fit second man — add the second man first";
        return Fdp.Toolkit.Behavior.Embarkation.CanEmbark(w, unit, carrier, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, mode, assistant) switch
        {
            Fdp.Toolkit.Behavior.EmbarkResult.Applied => Hrot.Common.Orders.EmbarkOrders.Embark(w, unit, carrier, mode, assistant) ? null : "not sent",
            Fdp.Toolkit.Behavior.EmbarkResult.AlreadyAboard => null,   // already carried that way
            Fdp.Toolkit.Behavior.EmbarkResult.TooDeep => "it would nest more than 4 carriers deep",
            _ => "he cannot be carried that way (a stretcher needs a fit second man beside the carrier; one man carries or drags alone)",
        };
    }

    /// <summary>The second man of a stretcher: <paramref name="helper"/> takes the rear — the same re-carry, as a stretcher.</summary>
    private static string? SecondMan(EntityRepository w, Entity unit, Entity helper)
    {
        var carrier = CarrierOf(w, unit);
        if (carrier.IsNull) return "he is not carried";
        if (helper == unit || helper == carrier) return "that man cannot hold the other end";
        if (!IsPersonCarrier(w, helper)) return "only a soldier holds the other end";
        const Fdp.Toolkit.Behavior.Components.CarryMode m = Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher;
        return Fdp.Toolkit.Behavior.Embarkation.CanEmbark(w, unit, carrier, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, m, helper) switch
        {
            Fdp.Toolkit.Behavior.EmbarkResult.Applied => Hrot.Common.Orders.EmbarkOrders.Embark(w, unit, carrier, m, helper) ? null : "not sent",
            Fdp.Toolkit.Behavior.EmbarkResult.AlreadyAboard => "he already holds that end",
            Fdp.Toolkit.Behavior.EmbarkResult.TooDeep => "it would nest more than 4 carriers deep",
            _ => "he cannot hold the other end (he must be fit, and not busy)",
        };
    }

    private static void FillSecondMan(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        var carrier = CarrierOf(w, e);
        if (carrier.IsNull) return;
        var a = AssistantOf(w, carrier);
        if (!a.IsNull) into.Add(new FormListItem(CarryWords[4], NameOf(w, a, "(a soldier)"), e));
    }

    internal static FixedString64 NameOf(EntityRepository w, Entity e, string fallback)
        => w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(e) ? w.GetComponentRO<EntityInfo>(e).Name : new FixedString64(fallback);

    /// <summary>⭐ L-13 — his commander (<c>UnitSubordinate.Commander</c>, alive and not himself), or <see cref="Entity.Null"/>.</summary>
    public static Entity CommanderOf(EntityRepository w, Entity e)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>() || !w.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(e)) return Entity.Null;
        var c = w.GetComponentRO<Fdp.Core.CommandHierarchy.UnitSubordinate>(e).Commander;
        return !c.IsNull && c != e && w.IsAlive(c) ? c : Entity.Null;
    }

    /// <summary>One row: the commander's name; the row's item is HIM (Detach detaches him).</summary>
    private static void FillCommander(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        var c = CommanderOf(w, e);
        if (!c.IsNull) into.Add(new FormListItem("Commander", NameOf(w, c, "(a unit)"), e));
    }

    /// <summary>⭐ L-13 — <i>Commander…</i>: a unit that takes subordinates (<see cref="UnitFacts.TakesMembers"/> — the ORBAT's drop rule, one predicate), refused by the ORBAT's own rule, sent through the ONE write path.</summary>
    public static string? AssignCommander(EntityRepository w, Entity unit, Entity commander)
    {
        if (unit == commander) return "he cannot command himself";
        if (!UnitFacts.TakesMembers(w, commander)) return "only a unit commands (a platoon, a squad, an HQ)";
        if (((Fdp.Toolkit.Vis2D.Abstractions.IHierarchyAdapter)new Hrot.UI.Common.Adapters.CommandHierarchyAdapter()).ReparentRefusal(w, unit, commander) is { } why) return why;
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.SetCommander(unit, commander, "Assign to a commander", MemberRoles.DefaultFor(w, unit, commander)));   // ⭐ CE-4951 — he arrives with the role his kit gives him
        return null;
    }

    private static string? CarriedBy(EntityRepository w, Entity unit, Entity carrier)
    {
        if (unit == carrier) return "he cannot carry himself";
        if (!IsPersonCarrier(w, carrier)) return "only a soldier carries a man";
        if (IsAboard(w, unit)) return "already aboard — put him down first";
        return Fdp.Toolkit.Behavior.Embarkation.CanEmbark(w, unit, carrier, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, Fdp.Toolkit.Behavior.Components.CarryMode.Carried) switch
        {
            Fdp.Toolkit.Behavior.EmbarkResult.Applied => Hrot.Common.Orders.EmbarkOrders.Embark(w, unit, carrier, Fdp.Toolkit.Behavior.Components.CarryMode.Carried) ? null : "not sent",
            Fdp.Toolkit.Behavior.EmbarkResult.Full => "his arms are full",
            Fdp.Toolkit.Behavior.EmbarkResult.TooDeep => "it would nest more than 4 carriers deep",
            _ => "he can only carry a man who is down, while he is himself in the fight",
        };
    }
    private const int KnowsCap = 8;
    private static readonly string[] MoreWords = BuildMoreWords();
    private static string[] BuildMoreWords() { var w = new string[Hrot.Common.Orders.Seeds.Capacity + 1]; for (int i = 0; i < w.Length; i++) w[i] = "+" + i + " more"; return w; }
    private static readonly FixedString64 UnknownName = new("(unknown)");
    private const string WhereKnownNote = "what he knows now: the Brain tab, where his brain runs";

    private static int SeedWord(EntityRepository w, in Hrot.Common.Orders.SeededTarget s, out string? reason)
    {
        reason = null;
        var entry = Fdp.Toolkit.Replication.Edits.EditJournal.Of(w).Find(s.RequestId);
        if (entry == null) return 3;
        if (entry.Status is Fdp.Toolkit.Replication.Edits.EditStatus.Refused or Fdp.Toolkit.Replication.Edits.EditStatus.Conflict or Fdp.Toolkit.Replication.Edits.EditStatus.Lost) { reason = entry.Reason.Length > 0 ? entry.Reason : entry.Status.ToString(); return 2; }
        return entry.Status == Fdp.Toolkit.Replication.Edits.EditStatus.Applied ? 1 : 0;
    }

    /// <summary>One row per seed THIS station sent for him (the newest <see cref="KnowsCap"/>, oldest first): the outcome, the target's name; the row's item is the TARGET. No LINQ, no per-frame string.</summary>
    private static void FillSeeds(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        var seeds = Hrot.Common.Orders.KnowledgeOrders.SeedsOf(w);
        if (seeds.Count == 0) return;
        Fdp.Toolkit.Replication.Edits.EditJournal.Of(w).Refresh(w);   // fold in the outcomes that arrived (idempotent, 0 B)
        int mine = 0;
        for (int i = 0; i < seeds.Count; i++) if (seeds[i].Perceiver == e) mine++;
        int skip = Math.Max(0, mine - KnowsCap);
        for (int i = 0; i < seeds.Count; i++)
        {
            var s = seeds[i];
            if (s.Perceiver != e) continue;
            if (skip > 0) { skip--; continue; }
            var name = w.IsAlive(s.Target) && w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(s.Target) ? w.GetComponentRO<EntityInfo>(s.Target).Name : UnknownName;
            into.Add(new FormListItem(SeedWords[SeedWord(w, in s, out _)], name, s.Target));
        }
    }

    /// <summary>The footer: the last refusal's reason when a seed was refused, else <i>+N more</i> past the cap, else where what he knows NOW is shown.</summary>
    private static string? SeedsFooter(EntityRepository w, Entity e)
    {
        var seeds = Hrot.Common.Orders.KnowledgeOrders.SeedsOf(w);
        int mine = 0; string? refusal = null;
        for (int i = 0; i < seeds.Count; i++)
        {
            var s = seeds[i];
            if (s.Perceiver != e) continue;
            mine++;
            if (SeedWord(w, in s, out var why) == 2) refusal = why;
        }
        if (refusal != null) return refusal;
        return mine > KnowsCap ? MoreWords[Math.Min(mine - KnowsCap, MoreWords.Length - 1)] : WhereKnownNote;
    }

    private static string? SeedKnown(EntityRepository w, Entity unit, Entity target)
        => unit == target ? "he cannot know of himself" : Hrot.Common.Orders.KnowledgeOrders.SeedTarget(w, unit, target) ? null : "not sent";

    /// <summary>The name of the unit his weapon points at, or empty (none / dead): the <i>Aimed at</i> pick's shown text. 0 B.</summary>
    private static FixedString64 AimTargetName(EntityRepository w, Entity e)
    {
        var t = w.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponPosture>(e).Target;
        if (t.IsNull || !w.IsAlive(t)) return default;
        return w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(t) ? w.GetComponentRO<EntityInfo>(t).Name : AUnitName;
    }
    private static readonly FixedString64 AUnitName = new("(a unit)");

    private static string? AimAt(EntityRepository w, Entity unit, Entity target)
    {
        if (!HasWeaponPosture(w, unit)) return "he has no weapon posture";
        if (target == unit) return "he cannot aim at himself";
        int net = Fdp.Toolkit.Replication.EntityRef.Of(w, target).NetworkId;
        if (net == 0) return "that has no network identity — pick a unit";
        WriteAimTarget(w, unit, net, "Aim at");
        return null;
    }

    private static void WriteAimTarget(EntityRepository w, Entity unit, int networkId, string label)
        => Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.Write(unit,
               new EntityAttributeChange { AttributeId = AttributeIds.WeaponAimTarget, Value = AttributeValue.FromInt(networkId) }, label));

    private static bool HasWeaponPosture(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>() && w.HasComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>(e) && IsActor(w, e);   // ⭐ CE-18096 — a rule carries one too

    private static bool IsAboard(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e);

    /// <summary>One row when he is aboard: the seat's role, the vehicle's name; the row's item is HIM (Take off disembarks him).</summary>

    /// <summary>⭐ SD-S5e (D-173 ①) — his kit's devices, in seat order (DeviceEquip.KitOf — 0 B); none for a man with no device station.</summary>
    private static void FillKit(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        Span<Hrot.Common.EntityCreation.DeviceEquip.KitSeat> kit = stackalloc Hrot.Common.EntityCreation.DeviceEquip.KitSeat[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity];
        int n = Hrot.Common.EntityCreation.DeviceEquip.KitOf(w, e, kit);
        for (int i = 0; i < n && i < KitWords.Length; i++) into.Add(new FormListItem(KitWords[i], DeviceName(w, kit[i].Device), kit[i].Device));
    }

    /// <summary>⭐ SD-S5e — <i>2 of 4 kit stations free</i>; null for a man with no device station (the list then shows nothing).</summary>
    private static string? KitFooter(EntityRepository w, Entity e)
    {
        int free = Hrot.Common.EntityCreation.DeviceEquip.FreeKitSeats(w, e, out int total);
        if (total <= 0) return null;
        if (free != _kitFree || total != _kitTotal) { _kitFree = free; _kitTotal = total; _kitText = $"{free} of {total} kit stations free"; }   // rebuilt only on a change (0 B steady)
        return _kitText;
    }
    [ThreadStatic] private static int _kitFree, _kitTotal;
    [ThreadStatic] private static string? _kitText;

    /// <summary>⭐ SD-S5e — the gallery group a Kit / Device stations list's type picker opens on (the shipped <c>groups.json</c> name, GalleryGroups.DevicesName).</summary>
    internal const string DevicesGroup = "Devices";

    /// <summary>⭐ SD-S5e — a host with at least one device station (a man's kit, a vehicle's device station): only then its Kit / Device stations list.</summary>
    private static bool HasDeviceStations(EntityRepository w, Entity e)
    {
        Hrot.Common.EntityCreation.DeviceEquip.FreeKitSeats(w, e, out int total);
        return total > 0;
    }

    /// <summary>⭐ CE-18038 (found walking tutorial T34) — a clicked row SELECTS its entity through the one selection command, as an ORBAT row does: a carried device has no body
    /// on the map, so its row is where a person opens its form (DESIGN_Simulated_Devices §3.10b D-175).</summary>
    internal static void SelectItem(EntityRepository w, FormListItem it)
    {
        if (it.Item.IsNull || !w.IsAlive(it.Item) || !w.IsComponentTypeRegistered<NetworkIdentity>() || !w.HasComponent<NetworkIdentity>(it.Item)) return;
        if (w.Bus.IsRegistered<Hrot.Common.Events.SelectEntityCommand>())
            w.Bus.Publish(new Hrot.Common.Events.SelectEntityCommand { NetworkId = w.GetComponentRO<NetworkIdentity>(it.Item).Value });
    }

    private static void TakeAwayDevice(EntityRepository w, FormListItem it)
    {
        if (Hrot.Common.EntityCreation.DeviceEquip.TakeAway(w, it.Item) is { } why) Fdp.Core.Logging.FdpLog<FormDecl>.Warn("[Kit] Take away refused: {0}", why);
    }

    private static readonly string[] StationNumberWords = { "Station 1", "Station 2", "Station 3", "Station 4", "Station 5", "Station 6", "Station 7", "Station 8", "Station 9", "Station 10", "Station 11", "Station 12" };

    /// <summary>⭐ SD-S5e (D-173 ②) — the devices on a vehicle's device stations, in station order (0 B).</summary>
    private static void FillMounted(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        Span<Hrot.Common.EntityCreation.DeviceEquip.KitSeat> kit = stackalloc Hrot.Common.EntityCreation.DeviceEquip.KitSeat[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity];
        int n = Hrot.Common.EntityCreation.DeviceEquip.KitOf(w, e, kit);
        for (int i = 0; i < n && i < StationNumberWords.Length; i++) into.Add(new FormListItem(StationNumberWords[i], DeviceName(w, kit[i].Device), kit[i].Device));
    }

    /// <summary>⭐ SD-S5e — <i>1 of 2 device stations free</i> (rebuilt only on a change).</summary>
    private static string? MountedFooter(EntityRepository w, Entity e)
    {
        int free = Hrot.Common.EntityCreation.DeviceEquip.FreeKitSeats(w, e, out int total);
        if (total <= 0) return null;
        if (free != _mountFree || total != _mountTotal) { _mountFree = free; _mountTotal = total; _mountText = $"{free} of {total} device stations free"; }
        return _mountText;
    }
    [ThreadStatic] private static int _mountFree, _mountTotal;
    [ThreadStatic] private static string? _mountText;

    /// <summary>A device's name: its own (EntityInfo), else its type's (the TKB).</summary>
    private static FixedString64 DeviceName(EntityRepository w, Entity d)
    {
        if (w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(d) && w.GetComponentRO<EntityInfo>(d).Name.Length > 0) return w.GetComponentRO<EntityInfo>(d).Name;
        if (w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()
            && w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(d)
            && w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!.GetByType((long)w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(d).TkbType) is { } t)
            return DeviceNames.TryGetValue(t, out var cached) ? cached : DeviceNames[t] = new FixedString64(t.Name);
        return new FixedString64("(a device)");
    }
    [ThreadStatic] private static System.Collections.Generic.Dictionary<Fdp.Interfaces.TkbTemplate, FixedString64>? _deviceNames;
    private static System.Collections.Generic.Dictionary<Fdp.Interfaces.TkbTemplate, FixedString64> DeviceNames => _deviceNames ??= new();

    private static void FillAboard(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        if (!IsAboard(w, e)) return;
        ref readonly var tag = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e);
        var v = tag.VehicleEntity;
        if (v.IsNull || !w.IsAlive(v) || IsPersonCarrier(w, v)) return;   // ⭐ a person carrying him is the Carried by list's row, not a vehicle seat
        var name = w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(v) ? w.GetComponentRO<EntityInfo>(v).Name : new FixedString64("(a vehicle)");
        int seat = tag.Seat;
        into.Add(new FormListItem(seat < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity ? RoleOf(w, v, seat) : RoleWords[0], name, e));
    }

    private static bool HasSpawn(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<Hrot.Common.SpawnArea>() && w.HasComponent<Hrot.Common.SpawnArea>(e);
    private static bool HasWeather(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<Fdp.Toolkit.Weather.WeatherConditions>() && w.HasComponent<Fdp.Toolkit.Weather.WeatherConditions>(e);

    private static readonly string[] Precipitations = { "None", "Drizzle", "Rain", "Snow", "Sleet", "Hail" };   // Weather.PrecipitationKind

    private static FormField WeatherNumber(string label, string attribute, double min = double.MinValue, double max = double.MaxValue, bool expert = false, string? section = null)
        => new() { Label = label, Attribute = attribute, Min = min, Max = max, Expert = expert, Section = section };

    /// <summary>
    /// ⭐ D4 — the <b>Crew &amp; cargo</b> form (§3; §4.0a part 4): offered for a carrier (<c>PassengerBuffer</c>). One row per OCCUPIED seat — its role
    /// (Driver · Gunner · Commander · Weapon station · Passenger) and who sits there, with <i>Take off</i>; then the free seats as a count; <i>Put aboard…</i>
    /// picks a unit. ⭐ Both actions are <see cref="Hrot.Common.Orders.EmbarkOrders"/> — the ONE embark path (the map menu, the ORBAT drag): the vehicle's owner
    /// answers. ⛔ No write path of its own.
    /// </summary>
    public static readonly FormDecl CrewAndCargo = new()
    {
        Id = "form.crew", Title = "Crew & cargo", Order = 20,
        Requires = new[] { typeof(Fdp.Toolkit.Behavior.Components.PassengerBuffer) },
        // ⭐ CE-4958 (U-7, LC-30) — a MAN has a passenger buffer too (he carries a wounded comrade) but no seat an author can fill: "8 seats free" on a rifleman
        //   was the undeclared default. His carrying is the Unit form's Kit / Carried by rows, so this form is for a carrier that is not a person.
        Offers = (w, e) => w.IsAlive(e) && w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e) && !IsPersonCarrier(w, e),
        Fields = Array.Empty<FormField>(),
        Lists = new[]
        {
            new FormList
            {
                Label = "Seats", RowLabels = RoleWords,
                Fill = FillSeats,
                Footer = FreeSeatsText,
                RemoveLabel = "Take off",
                Remove = (w, it) => TakeOff(w, it.Item),   // ⭐ CE-18022 — a unit takes its men off
                AddLabel = "Put aboard...",
                ListLabel = "From the ORBAT...",   // ⭐ CE-18022 — a UNIT has no body to click, so naming it from the list is the ONLY way to put a whole squad aboard
                Add = PutAboard,
                AddMany = PutMenAboard,   // ⭐ CE-18047 — a fire team
            },
            // ⭐ CE-18061 (tutorial T10b; DESIGN_Airborne_Insertion §11.15, mockup blueprints/img/cargo-hold.svg) — an aircraft's CARGO HOLD: the vehicles rigged for a drop that stand in it, ramp first
            new FormList
            {
                Label = "Cargo hold",
                Has = CargoHoldOps.HasHold,
                Fill = CargoHoldOps.Fill,
                Footer = CargoHoldOps.FreeText,
                Open = SelectItem,
                RemoveLabel = "Unload",
                Remove = (w, it) => CargoHoldOps.Unload(w, it.Item),
                AddLabel = "Load a vehicle...",
                ListLabel = "From the ORBAT...",
                Add = CargoHoldOps.Load,
            },
            // ⭐ CE-15032 (found walking tutorial T83) — an EMPTY crew seat its type declares, one line each: 📐 "Put aboard..." always asks for a passenger's seat, so nothing in the editor could
            //   put a man at the wheel of a bus. Once taken, the line goes and the Seats list says who sits there.
            CrewSeat("Driver's seat", "Put at the wheel...", Fdp.Toolkit.Behavior.Components.SeatRole.Driver),
            CrewSeat("Gunner's seat", "Put at the gun...", Fdp.Toolkit.Behavior.Components.SeatRole.Gunner),
            CrewSeat("Commander's seat", "Put in command...", Fdp.Toolkit.Behavior.Components.SeatRole.Commander),
            // ⭐ SD-S5e (D-173 ②) — the vehicle's DEVICE STATIONS: what is mounted on them (DeviceEquip.KitOf), Take away; Mount device… opens the ONE type picker on Devices
            //   and the chosen type goes to the ONE DeviceEquip.Equip (its first free station that takes it). Shown only for a host with a device station.
            new FormList
            {
                Label = "Device stations", RowLabels = StationNumberWords,
                Has = HasDeviceStations,
                Fill = FillMounted,
                Open = SelectItem,   // ⭐ CE-18038
                Footer = MountedFooter,
                RemoveLabel = "Take away",
                Remove = TakeAwayDevice,
                AddLabel = "Mount device...", TypeGroup = DevicesGroup, TypeTitle = "Mount a device", TypeAction = "Mount",
                AddType = (w, host, type) => Hrot.Common.EntityCreation.DeviceEquip.Equip(w, host, type),
            },
        },
    };

    private static FormList CrewSeat(string label, string add, Fdp.Toolkit.Behavior.Components.SeatRole role) => new()
    {
        Label = label, RowLabels = RoleWords,
        Has = (w, e) => HasFreeSeat(w, e, role),
        Fill = static (_, _, _) => { },
        Footer = static (_, _) => "empty",
        AddLabel = add, ListLabel = "From the ORBAT...",
        Add = (w, vehicle, man) => PutInCrew(w, vehicle, man, role),
    };

    private static bool HasFreeSeat(EntityRepository w, Entity e, Fdp.Toolkit.Behavior.Components.SeatRole role)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e)) return false;
        ref readonly var seats = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e);
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e);
        for (int i = 0; i < SeatCountOf(w, e); i++) if (seats.Roles[i] == role && buf.Passengers[i].IsNull) return true;
        return false;
    }

    private static string? PutInCrew(EntityRepository w, Entity vehicle, Entity man, Fdp.Toolkit.Behavior.Components.SeatRole role)
    {
        if (man == vehicle) return "a vehicle cannot board itself";
        if (IsUnitEntity(w, man)) return "one man sits there: pick him, not his unit";
        if (!Hrot.Common.Orders.EmbarkOrders.CanOffer(w, man)) return "this cannot be put aboard (already aboard, a vehicle or a weapon)";
        return Hrot.Common.Orders.EmbarkOrders.Embark(w, man, vehicle, role) ? null : "not sent";
    }

    private static bool HasEnergy(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.DroneBattery>() && w.HasComponent<Fdp.Toolkit.Motion.DroneBattery>(e);   // ⭐ CE-18051

    private static readonly string[] FreeWords = BuildFreeWords();
    private static string[] BuildFreeWords()
    {
        var w = new string[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity + 1];
        w[0] = "no seat free";
        for (int i = 1; i < w.Length; i++) w[i] = i == 1 ? "1 seat free" : i + " seats free";
        return w;
    }

    private static int SeatCountOf(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e)
            ? Math.Min((int)w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e).SeatCount, Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity)
            : Fdp.Toolkit.Behavior.Components.PassengerBuffer.UndeclaredSeats;

    private static string RoleOf(EntityRepository w, Entity e, int seat)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e)) return RoleWords[0];
        int r = (int)w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e).Roles[seat];
        return r >= 0 && r < RoleWords.Length ? RoleWords[r] : RoleWords[0];
    }

    private static void FillSeats(EntityRepository w, Entity e, System.Collections.Generic.List<FormListItem> into)
    {
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e);
        int seats = SeatCountOf(w, e);
        bool named = w.IsComponentTypeRegistered<EntityInfo>();
        for (int i = 0; i < seats; i++)
        {
            var p = buf.Passengers[i];
            if (p.IsNull || !w.IsAlive(p)) continue;
            var who = named && w.HasComponent<EntityInfo>(p) ? w.GetComponentRO<EntityInfo>(p).Name : new FixedString64("(unnamed)");
            into.Add(new FormListItem(RoleOf(w, e, i), who, p));
        }
    }

    private static string? FreeSeatsText(EntityRepository w, Entity e) => FreeWords[Math.Min(FreeSeatsOf(w, e), FreeWords.Length - 1)];   // ⭐ CE-18042 — men's seats only, never a cargo station

    /// <summary>
    /// ⭐⭐ <c>CE-18022</c> (R-4440, D-1 option A) — <i>Put aboard…</i> on a UNIT puts its MEN aboard, never the unit entity.
    /// ⛔ **Was:** the squad entity itself went into the carrier's <see cref="Fdp.Toolkit.Behavior.Components.PassengerBuffer"/> (and it saved), so at run time the nine men
    /// stayed on the ground and walked — the squad rode on paper only (tut-8a: 118.5 s on foot, the APC at the drop at 6.6 s).
    /// ⭐ <c>R-272</c> is the rule it broke: <i>"a unit never boards — its soldiers do"</i> (<c>SquadManeuverRunner.Dismount</c>), which the DISMOUNT side already obeyed.
    /// ⭐ The fan-out goes through the ONE embark seam (<see cref="Hrot.Common.Orders.EmbarkOrders.Embark"/>) — ⛔ no second path (ruling 9).
    /// ⚠ Seats are checked FIRST and the whole thing is refused with the count when they are short — ⛔ never a silent partial embark.
    /// </summary>
    private static string? PutAboard(EntityRepository w, Entity vehicle, Entity unit)
    {
        if (unit == vehicle) return "a vehicle cannot board itself";
        if (IsUnitEntity(w, unit))
        {
            var all = new List<Entity>();
            CollectMen(w, unit, all, 0);
            return PutMenAboard(w, vehicle, all);
        }
        if (!Hrot.Common.Orders.EmbarkOrders.CanOffer(w, unit)) return "this cannot be put aboard (already aboard, a vehicle or a weapon)";
        Span<Fdp.Toolkit.Behavior.Components.SeatRole> one = stackalloc Fdp.Toolkit.Behavior.Components.SeatRole[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity];
        if (FreeSeatRoles(w, vehicle, one) == 0) return "no seat free";
        return Hrot.Common.Orders.EmbarkOrders.Embark(w, unit, vehicle, Fdp.Toolkit.Behavior.Components.CarryMode.Seated, default, one[0]) ? null : "not sent";
    }

    /// <summary>⭐ CE-18047 — these men aboard, all or none: a whole unit's (<see cref="PutAboard"/>) or one fire team's. One ordinary boarding each.</summary>
    private static string? PutMenAboard(EntityRepository w, Entity vehicle, IReadOnlyList<Entity> all)
    {
        var men = new List<Entity>();
        foreach (var m in all) if (Hrot.Common.Orders.EmbarkOrders.CanOffer(w, m)) men.Add(m);   // ⭐ those that can still board (one already aboard is simply left)
        if (men.Count == 0) return all.Count == 0 ? "no men to put aboard" : "its men cannot be put aboard (already aboard?)";
        int free = FreeSeatsOf(w, vehicle);
        if (men.Count > free) return $"{men.Count} men, {free} free seat{(free == 1 ? "" : "s")}";
        Span<Fdp.Toolkit.Behavior.Components.SeatRole> seats = stackalloc Fdp.Toolkit.Behavior.Components.SeatRole[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity];
        FreeSeatRoles(w, vehicle, seats);
        for (int i = 0; i < men.Count; i++) Hrot.Common.Orders.EmbarkOrders.Embark(w, men[i], vehicle, Fdp.Toolkit.Behavior.Components.CarryMode.Seated, default, seats[i]);
        return null;
    }

    /// <summary>
    /// ⭐ CE-18042 (found walking tutorial T37) — the seats a MAN can still take, in the order <i>Put aboard…</i> fills them: the passenger seats, then the crew seats, each by its own role
    /// (Entity Interactions B4: a crew seat takes only its role, so a plain boarding never filled a motorcycle's rider seat and the second man was dropped without a word). A station holds a
    /// thing, never a man: not a seat here. Returns how many. 0 B.
    /// </summary>
    private static int FreeSeatRoles(EntityRepository w, Entity e, Span<Fdp.Toolkit.Behavior.Components.SeatRole> into)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() || !w.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e)) return 0;
        ref readonly var buf = ref w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e);
        bool declared = w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CarrierSeats>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e);
        var roles = declared ? w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierSeats>(e) : default;
        int seats = SeatCountOf(w, e), n = 0;
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < seats && n < into.Length; i++)
            {
                var role = declared ? roles.Roles[i] : Fdp.Toolkit.Behavior.Components.SeatRole.Passenger;
                if (!buf.Passengers[i].IsNull || role == Fdp.Toolkit.Behavior.Components.SeatRole.Station) continue;
                if ((role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger) == (pass == 0)) into[n++] = role;
            }
        return n;
    }

    /// <summary>⭐ CE-18022 — <i>Take off</i> on a UNIT takes its MEN off (the reverse of <see cref="PutAboard"/>); on anything else, that one passenger.</summary>
    private static bool TakeOff(EntityRepository w, Entity who)
    {
        if (!IsUnitEntity(w, who)) return Hrot.Common.Orders.EmbarkOrders.Disembark(w, who);
        var men = new List<Entity>();
        CollectMen(w, who, men, 0);
        bool any = false;
        foreach (var man in men)
            if (Hrot.Common.Orders.EmbarkOrders.IsAboard(w, man)) any |= Hrot.Common.Orders.EmbarkOrders.Disembark(w, man);
        return any;
    }

    /// <summary>⭐ CE-18022 — a body-less commander with a roster (<see cref="Fdp.Toolkit.Squad.CombatEffective.IsUnit"/>, the ONE copy of that test).</summary>
    private static bool HasLights(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>() && w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)
           && w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } tkb
           && tkb.TryGetByType(w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var type)
           && Fdp.Toolkit.Behavior.VehicleLightsCatalog.Of(type).Length > 0;

    private static bool HasBeacon(EntityRepository w, Entity e)
    {
        if (!HasLights(w, e)) return false;
        var tkb = w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
        tkb.TryGetByType(w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType, out var type);
        var lights = Fdp.Toolkit.Behavior.VehicleLightsCatalog.Of(type);
        for (int i = 0; i < lights.Length; i++)
            if (lights[i].Kind == Fdp.Toolkit.Tkb.Domain.LightKind.EmergencyBeacon) return true;
        return false;
    }

    private static double ReadBeaconSwitch(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.VehicleLights>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>(e)
           && (w.GetComponentRO<Fdp.Toolkit.Behavior.Components.VehicleLights>(e).Emergency
               & (Fdp.Toolkit.Behavior.Components.VehicleLights.BeaconBit | Fdp.Toolkit.Behavior.Components.VehicleLights.BeaconSwitchBit)) != 0 ? 1 : 0;

    private static double ReadDiscipline(EntityRepository w, Entity e)
        => w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.VehicleLights>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>(e)
            ? (byte)w.GetComponentRO<Fdp.Toolkit.Behavior.Components.VehicleLights>(e).Discipline : 0;

    private static bool IsUnitEntity(EntityRepository w, Entity e) => Fdp.Toolkit.Squad.CombatEffective.IsUnit(w, e);

    /// <summary>
    /// ⭐ CE-18022 — the MEN under <paramref name="unit"/>, depth-first: a member that is itself a unit is walked into (R-272 again — only soldiers board),
    /// a dead one is skipped. ⚠ The CALLER filters: <see cref="PutAboard"/> takes those that <c>CanOffer</c>, <see cref="TakeOff"/> those that are aboard —
    /// ⛔ never the same test, since a man already aboard is precisely not offerable. ⚠ Depth is capped like the roster walks in `CombatEffective`.
    /// </summary>
    private static void CollectMen(EntityRepository w, Entity unit, List<Entity> into, int depth)
    {
        if (depth > 4 || !w.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitRoster>() || !w.HasComponent<Fdp.Core.CommandHierarchy.UnitRoster>(unit)) return;
        ref readonly var roster = ref w.GetComponentRO<Fdp.Core.CommandHierarchy.UnitRoster>(unit);
        for (int i = 0; i < roster.Count; i++)
        {
            var m = roster.SubordinateEntities[i];
            if (m.IsNull || !w.IsAlive(m)) continue;
            if (IsUnitEntity(w, m)) { CollectMen(w, m, into, depth + 1); continue; }
            if (!into.Contains(m)) into.Add(m);   // ⚠ no filter here: boarding wants CanOffer, taking off wants IsAboard — they are OPPOSITE (a man aboard is not "offerable")
        }
    }

    /// <summary>⭐ CE-18022 — the carrier's free seats (the count <see cref="FreeSeatsText"/> words).</summary>
    private static int FreeSeatsOf(EntityRepository w, Entity e)
        => FreeSeatRoles(w, e, stackalloc Fdp.Toolkit.Behavior.Components.SeatRole[Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity]);

    /// <summary>
    /// ⭐ D5 — the <b>Shape</b> form (§3): offered for a spawn area — side, facing. ⏳ Not yet: kind / name / point count / length (read-only), a route's legs
    /// (CE-4284, a list — not a scalar attribute).
    /// ⭐ CE-6602 (ui; found walking tutorial T12) — a weather region's weather moved to its own <see cref="Weather"/> tab: on <i>Shape</i> nobody looking for the
    /// fog found it (the walk concluded it could not be set at all).
    /// </summary>
    public static readonly FormDecl Shape = new()
    {
        Id = "form.shape", Title = "Shape", Order = 30,
        Offers = HasSpawn,
        Fields = new[]
        {
            new FormField
            {
                Label = "Spawn side", Kind = FieldKind.Choice, Attribute = "SpawnArea.Side", Choices = Sides,
                ChoiceValue = SideChoiceValue,
            },
            new FormField { Label = "Facing", Attribute = "SpawnArea.FacingDeg", Min = 0, Max = 360 },
            // ⭐ CE-6662 (ui; tutorial T46) — a spawn AREA picks a free point inside the outline; a spawn POINT puts the man exactly there, one at a time (stations TST-1), and
            //   is what refuses a second trainee. ⛔ Without this row no editor surface could make a point.
            new FormField { Label = "Spawn at", Kind = FieldKind.Choice, Attribute = "SpawnArea.Mode", Choices = SpawnModes, ChoiceValue = i => AttributeValue.FromInt(i) },
            // ⭐ CE-6657 (ui; tutorial T40) — the lane this spawn point belongs to: a trainee spawned here is associated with it (stations E-20 / E-23); episodes and
            //   fire-control figures are the site's. ⛔ Without this row no editor surface could set it (the Components tab only reads).
            new FormField
            {
                Label = "Training site", Kind = FieldKind.EntityChoice, Attribute = "SpawnArea.Site", NoneWord = "— none —",
                ReadText = SiteName, EntityChoices = SiteCandidates, EntityChoiceApply = SetSite,
            },
        },
    };

    /// <summary>A lane is a named place: an Area or a Point map graphic.</summary>
    private static int SiteCandidates(EntityRepository w, Entity e, Span<Entity> into)
    {
        if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>() || !w.IsComponentTypeRegistered<TkbIdentity>()) return 0;
        int n = 0;
        foreach (var candidate in w.Query().With<TkbIdentity>().With<Fdp.Toolkit.Replication.Components.NetworkIdentity>().Build())
        {
            long type = (long)w.GetComponentRO<TkbIdentity>(candidate).TkbType;
            if (type != 8803 && type != 8816) continue;   // TacGraphic area / point (CommandGazetteer's two)
            if (n < into.Length) into[n++] = candidate;
        }
        return n;
    }

    /// <summary>The chosen site's name, or empty (none). 0 B.</summary>
    private static FixedString64 SiteName(EntityRepository w, Entity e)
    {
        int net = w.GetComponentRO<Hrot.Common.SpawnArea>(e).Site.Ref.NetworkId;
        var t = net == 0 ? Entity.Null : Fdp.Toolkit.Replication.Services.NetworkIdResolver.FindEntityByNetworkId(w, net);
        if (t.IsNull) return default;
        return w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(t) ? w.GetComponentRO<EntityInfo>(t).Name : AUnitName;
    }

    private static string? SetSite(EntityRepository w, Entity area, Entity site)
    {
        int net = site.IsNull ? 0 : Fdp.Toolkit.Replication.EntityRef.Of(w, site).NetworkId;
        if (!site.IsNull && net == 0) return "that has no network identity";
        Fdp.Toolkit.Replication.Edits.Edits.Submit(w, Fdp.Toolkit.Replication.Edits.EditOp.Write(area,
            new EntityAttributeChange { AttributeId = AttributeIds.SpawnAreaSite, Value = AttributeValue.FromLong(net) }, "Set training site"));
        return null;
    }

    /// <summary>
    /// ⭐ CE-6602 (ui; found walking tutorial T12; Weather &amp; Time §7 E-3) — the <b>Weather</b> form: a weather region's authored <c>WeatherConditions</c> —
    /// the ONE weather row set (<see cref="WeatherRows"/>) and the ONE levels / layers editor, both shared with the Scenario form's Global weather (ruling 9:
    /// the same fields, not a second editor). Was the second half of the Shape form.
    /// </summary>
    public static readonly FormDecl Weather = new()
    {
        Id = "form.weather", Title = "Weather", Order = 31,
        Offers = HasWeather,
        Fields = WeatherRows(),
        After = Hrot.UI.Common.Weather.WeatherLayersEditor.Draw,   // ⭐ CE-4346 — the region's levels / layers: the same editor as the global weather
    };

    /// <summary>The authored weather scalars as form rows — ONE set, used by the Shape form (a weather region) and the Scenario form (the global weather).</summary>
    private static FormField[] WeatherRows(string? section = null) => new[]
    {
            WeatherNumber("Temperature", "Weather.GroundTemperatureC", -80, 70, section: section),
            WeatherNumber("Pressure", "Weather.SeaLevelPressureHpa", 800, 1100),
            WeatherNumber("Humidity", "Weather.RelativeHumidity", 0, 1),   // stored 0…1 (W-7)
            WeatherNumber("Visibility", "Weather.VisibilityM", 0),
            new FormField
            {
                Label = "Precipitation", Kind = FieldKind.Choice, Attribute = "Weather.Precipitation", Choices = Precipitations,
                ChoiceValue = i => AttributeValue.FromInt(i),
            },
            WeatherNumber("Rate", "Weather.PrecipitationMmPerHour", 0),
            WeatherNumber("Fog top", "Weather.FogTopM", 0),
            WeatherNumber("Fog visibility", "Weather.FogVisibilityM", 0),
            WeatherNumber("Edge fade", "Weather.FeatherM", 0),
            WeatherNumber("Lapse rate", "Weather.LapseRateKPerKm", expert: true),
    };

    // ⭐ CE-18107 (DESIGN_Weather_Presets_And_Sea) — the preset combo (a wand in the preview and each entry) and the sea rows
    private static readonly string[] PresetWords = BuildPresetWords();
    private static readonly ChoiceMenuItem[] PresetMenu = BuildPresetMenu();

    private static string[] BuildPresetWords()
    {
        var r = new string[Hrot.UI.Common.Weather.WeatherPresets.Names.Length + 1];
        Hrot.UI.Common.Weather.WeatherPresets.Names.CopyTo(r, 0);
        r[^1] = "Custom";   // read when the values match no preset; not offered
        return r;
    }

    private static ChoiceMenuItem[] BuildPresetMenu()
    {
        var icon = NodeEditor.Core.Widgets.Icons.Get("weather/preset");
        var r = new ChoiceMenuItem[Hrot.UI.Common.Weather.WeatherPresets.Names.Length];
        for (int i = 0; i < r.Length; i++) r[i] = new ChoiceMenuItem(i, icon);
        return r;
    }

    private static readonly FormField PresetRow = new()
    {
        Label = "Preset", Section = "Global weather", Kind = FieldKind.Choice, Choices = PresetWords, ChoiceMenu = PresetMenu, Has = static (w, e) => HasWeather(w, e),
        ReadNumber = static (w, e) => Hrot.UI.Common.Weather.WeatherPresets.Match(w.GetComponentRO<Fdp.Toolkit.Weather.WeatherConditions>(e)) is var i and >= 0 ? i : PresetWords.Length - 1,
        // ⭐ WX-1 / WX-2 — ONE edit of the whole weather, on the world that owns it; never re-applied
        Apply = static (w, e, v, _) => { Fdp.Toolkit.Replication.Edits.EditSteps.Run(w, e, "Weather preset", (sim, at) => Hrot.UI.Common.Weather.WeatherPresets.Apply(sim, at, (int)v)); return null; },
    };

    /// <summary>⭐ WX-3 — the terrain holds water (no sea rows on a landlocked one).</summary>
    private static bool HasWater(EntityRepository w, Entity e)
        => w.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() && w.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } t && Fdp.Toolkit.Terrain.TerrainWater.Of(t).Any;

    private static FormField SeaNumber(string label, string attribute, string? section = null, double max = double.MaxValue)
        => new() { Label = label, Attribute = attribute, Min = 0, Max = max, Section = section, Has = HasWater };

    private static FormField[] SeaRows() => new[]
    {
        SeaNumber("Wave height", "Weather.WaveHeightM", "Sea"),
        SeaNumber("Wave period", "Weather.WavePeriodS"),
        SeaNumber("Waves from", "Weather.WaveFromDeg", max: 360),
    };

    private static FormField[] Join(FormField[] a, FormField[] b)
    {
        var r = new FormField[a.Length + b.Length];
        a.CopyTo(r, 0); b.CopyTo(r, a.Length);
        return r;
    }

    // ── the Scenario form: nothing selected — the World Environment (its clock and the global weather) ───────────────────────

    private static Entity WorldEnvironment(EntityRepository w)
    {
        Fdp.Toolkit.Weather.WeatherField.GlobalOf(w, out var env);
        return env;
    }

    private static long _startTicks = long.MinValue;
    private static FixedString64 _startText;

    /// <summary>The start as people read it (<c>2026-06-01 06:00 UTC</c>), cached by its ticks — a frame reading it allocates nothing.</summary>
    private static FixedString64 StartText(long ticks)
    {
        if (ticks != _startTicks)
        {
            _startTicks = ticks;
            _startText = new FixedString64(ticks <= 0 ? "(not set)" : new DateTime(ticks, DateTimeKind.Utc).ToString("yyyy-MM-dd HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture));
        }
        return _startText;
    }

    /// <summary>⭐ CE-4346 — the Start row's write: the shown text (<c>2026-06-01 06:00 UTC</c>, the trailing <c>UTC</c> optional) parsed by the ONE parser
    /// (<see cref="Hrot.UI.Common.Weather.ScenarioClockEdit.TryParse"/>) and written through its one edit; returns the refusal, or null.</summary>
    internal static string? ApplyStart(EntityRepository w, string? text)
    {
        var t = (text ?? "").Trim();
        if (t.EndsWith("UTC", StringComparison.OrdinalIgnoreCase)) t = t[..^3].TrimEnd();
        if (!Hrot.UI.Common.Weather.ScenarioClockEdit.TryParse(t, out var utc))
            return $"Write the start as {Hrot.UI.Common.Weather.ScenarioClockEdit.Format} (UTC)";
        return Hrot.UI.Common.Weather.ScenarioClockEdit.SetStartUtc(w, utc) ? null : "The start time could not be written";
    }

    private static string? _terrainName;
    private static FixedString64 _terrainText;

    /// <summary>⭐ N4 — the loaded terrain's name: the ONE reader, <see cref="Fdp.Toolkit.Terrain.TerrainDefinition.LoadedName"/> (the window title uses it too).</summary>
    public static string? TerrainNameOf(EntityRepository w) => Fdp.Toolkit.Terrain.TerrainDefinition.LoadedName(w);

    private static bool HasTerrain(EntityRepository w, Entity e) => TerrainNameOf(w) != null;

    /// <summary>The terrain row's text, cached by the name — a frame reading it allocates nothing.</summary>
    private static FixedString64 TerrainText(EntityRepository w)
    {
        var name = TerrainNameOf(w);
        if (!ReferenceEquals(name, _terrainName)) { _terrainName = name; _terrainText = new FixedString64(name ?? ""); }
        return _terrainText;
    }

    private static readonly FixedString64 NoTrafficNet = new("(" + TrafficSettings.NoNet + ")");

    private static bool HasTraffic(EntityRepository w) => !TrafficSettings.Find(w).IsNull;

    /// <summary>⭐ CE-18040 — one value of the traffic settings entity, shown only while the scenario has it.</summary>
    private static FormField Traffic(string label, ushort attribute, double max, Func<Fdp.Toolkit.Traffic.TrafficDemand, double> read, bool expert = false, string? unit = null, string? tip = null, double min = 0)
        => new()
        {
            Label = label, Min = min, Max = max, Expert = expert, Unit = unit, InfoTip = tip, Has = static (w, _) => HasTraffic(w),
            ReadNumber = (w, _) => read(w.GetComponentRO<Fdp.Toolkit.Traffic.TrafficDemand>(TrafficSettings.Find(w))),
            Apply = (w, _, v, _) => TrafficSettings.Write(w, attribute, v, label),
        };

    private static bool HasClock(EntityRepository w, Entity e) => w.IsComponentTypeRegistered<Fdp.Toolkit.Weather.ScenarioClock>() && w.HasComponent<Fdp.Toolkit.Weather.ScenarioClock>(e);

    /// <summary>
    /// ⭐ D5 — the <b>Scenario</b> form (§3), drawn when nothing is selected: Time (the start, read-only here; the display offset) and the GLOBAL weather (the
    /// same rows as a region's). ⏳ Not yet: name / description (the file header — a document step, not an attribute), *Capture picture*, editing the start
    /// (a date field kind), Parameters. ✅ Terrain (read-only, N4).
    /// </summary>
    public static readonly FormDecl Scenario = new()
    {
        Id = "form.scenario", Title = "Scenario", Order = 5,
        WorldTarget = WorldEnvironment,
        Fields = Join(new[]
        {
            // ⭐ CE-4346 (X-3) — the start is EDITABLE: it was greyed because a text row with no attribute and no Apply is read-only (FormField.ReadOnly). It writes
            //   through the existing ScenarioStartUtcTicks attribute (ScenarioClockEdit.SetStartUtc — the router writes on the owner, asks it elsewhere).
            new FormField { Label = "Start", Section = "Scenario time", Kind = FieldKind.Text, Has = HasClock, ReadText = (w, e) => StartText(w.GetComponentRO<Fdp.Toolkit.Weather.ScenarioClock>(e).StartUtcTicks),
                            Apply = (w, _, _, text) => ApplyStart(w, text) },
            // ⭐ CE-4346 — the user's name for ScenarioClock.DisplayUtcOffsetMinutes ("Clock offset" meant nothing to a user): the theatre's LOCAL time, minutes from UTC; display only.
            new FormField { Label = "Local time offset", Attribute = "ScenarioUtcOffsetMinutes", Min = -720, Max = 840 },
            // ⭐ New scenario N4 (📄 docs/UX/DESIGN_New_Scenario_And_Recipe.md §4, R-4124 / R-4135) — the terrain, READ-ONLY (no attribute): chosen when the
            //   scenario was created, never changed. Read from the TerrainDefinition singleton every host's terrain commit publishes (the name the scenario resolved by).
            new FormField { Label = "Terrain", Section = "Terrain", Kind = FieldKind.Text, Has = HasTerrain, ReadText = (w, _) => TerrainText(w) },
            // ⭐ CE-13022 (FS-5; NOTE_Backend_To_Ui_Fibre_Optic_Share_Form) — the share of drones guided by fibre (a jammer cannot down those); an absent component reads 100 %
            new FormField { Label = "Fibre-optic drones (%)", Section = "Drones", Attribute = "World.FibreOpticShare", Min = 0, Max = 1, Slider = true, Percent = true,
                            ReadNumber = static (w, e) => w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.FibreOpticShare>() && w.HasComponent<Fdp.Toolkit.Motion.FibreOpticShare>(e) ? w.GetComponentRO<Fdp.Toolkit.Motion.FibreOpticShare>(e).Share : 1.0,   // absent = 1
                            InfoTip = "Share of drones guided by fibre - a jammer cannot down those. 100 % = no drone is jammable; 0 % = every drone is radio-guided." },
            // ⭐ CE-6677 (NOTE_Backend_To_Ui_Gameplay_Settings_Descriptor) — how long a dead Player waits to deploy again; an absent component reads the default
            new FormField { Label = "Respawn delay (s)", Section = "Gameplay", Attribute = "World.RespawnDelaySeconds", Min = 0, Max = Fdp.Toolkit.Replication.Attributes.FormAttributes.MaxRespawnDelaySeconds,
                            ReadNumber = static (w, e) => w.IsComponentTypeRegistered<Hrot.Common.GameplaySettings>() && w.HasComponent<Hrot.Common.GameplaySettings>(e) ? w.GetComponentRO<Hrot.Common.GameplaySettings>(e).RespawnDelaySeconds.Seconds : Hrot.Common.GameplaySettings.DefaultRespawnDelaySeconds,
                            InfoTip = "How long a killed Player waits before he may deploy again (default 10 s). 0 = he does not come back: he observes for good." },
            // ⭐ CE-18040 (AQ93 §16, mockup blueprints/img/traffic-form.svg) — civilian traffic: the rows read and write the ONE settings entity, not the World Environment this form is for
            new FormField { Label = "Civilian traffic", Section = "Traffic", Kind = FieldKind.Toggle, Has = static (w, _) => TrafficSettings.HasNet(w) || HasTraffic(w),
                            ReadNumber = static (w, _) => HasTraffic(w) ? 1 : 0, Apply = static (w, _, on, _) => TrafficSettings.Set(w, on != 0),
                            InfoTip = "Cars and pedestrians on the terrain's own streets. They run in Preview and Live." },
            new FormField { Label = "Civilian traffic (none)", Section = "Traffic", Kind = FieldKind.Text, Has = static (w, _) => HasTerrain(w, default) && !TrafficSettings.HasNet(w) && !HasTraffic(w),
                            LabelFor = static (_, _) => "Civilian traffic", ReadText = static (_, _) => NoTrafficNet },
            Traffic("Cars", AttributeIds.TrafficCars, 20000, static d => d.TargetCars),
            Traffic("Pedestrians", AttributeIds.TrafficPedestrians, 20000, static d => d.TargetPedestrians),
            Traffic("Seed", AttributeIds.TrafficSeed, uint.MaxValue, static d => d.Seed, tip: "The same seed gives the same traffic."),
            Traffic("Cars added per step", AttributeIds.TrafficCarsPerStep, 1000, static d => d.CarSpawnPerStep, expert: true, tip: "How fast the streets fill; 0 = the default."),
            Traffic("Shot panic radius", AttributeIds.TrafficShotPanicRadius, 5000, static d => d.ShotRadius, expert: true, unit: "m"),
            Traffic("Blast panic radius", AttributeIds.TrafficBlastPanicRadius, 5000, static d => d.BlastRadius, expert: true, unit: "m"),
            Traffic("Most pedestrians converted", AttributeIds.TrafficMaxConverted, 1000, static d => d.ConversionCap, expert: true, tip: "At most this many panicking pedestrians become civilians of the scenario."),
            Traffic("Traffic step", AttributeIds.TrafficStepSeconds, 1, static d => d.StepSeconds, expert: true, unit: "s", min: 0.1),
        }, Join(new[] { PresetRow }, Join(WeatherRows(), SeaRows()))),
        // ⭐ CE-4346 — the global weather's wind levels and cloud layers, each with its own editor (lists travel whole: Hrot.UI.Common.Weather.WeatherEdit)
        After = Hrot.UI.Common.Weather.WeatherLayersEditor.Draw,
    };

    /// <summary>⭐ CE-6687 — a Character row is offered to every unit that THINKS (a <c>BehaviorState</c>, as the Brain tab's settings), whether or not it carries the component yet: the value is the
    /// EFFECTIVE one (authored, else unit, type, default), and the owner's handler adds the component on the first write.</summary>
    private static FormField Character<T>(string label, string attribute, string? section, Func<EntityRepository, Entity, float> effective, Func<EntityRepository, Entity, double?> type) where T : unmanaged
        => new FormField { Label = label, Section = section, Attribute = attribute, Min = 0, Max = 1, Slider = true, TypeValue = type, Has = static (w, e) => HasCharacter<T>(w, e),
                           ReadNumber = (w, e) => effective(w, e) };

    private static bool HasCharacter<T>(EntityRepository w, Entity e) where T : unmanaged
        => w.IsComponentTypeRegistered<T>()
           && (w.HasComponent<T>(e) || (w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>() && w.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(e)));

    private static FormField Trait(string label, string attribute, Func<EntityRepository, Entity, float> effective, byte bit, float dflt, Func<Fdp.Toolkit.Behavior.Components.CombatTemperament, float> typeOf)
        => Character<Fdp.Toolkit.Behavior.Components.CombatTemperament>(label, attribute, null, effective,
            (w, e) =>
            {
                if (!w.HasComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>(e)) return null;
                var t = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.CombatTemperament>(e);
                if ((t.Set & bit) == 0) return null;                          // nothing authored over the type ⇒ no mark
                return (t.TypeSet & bit) != 0 ? typeOf(t) : dflt;             // the type's value (with its spread), else the default
            });
}

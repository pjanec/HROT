using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Toolkit.Replication.Patching;

namespace Fdp.Presentation.Forms;

/// <summary>⭐ SD-S5e — the candidates of an <see cref="FieldKind.EntityChoice"/> row for <paramref name="entity"/>, into <paramref name="into"/>; returns how many (0 B).</summary>
public delegate int EntityCandidates(EntityRepository world, Entity entity, Span<Entity> into);

/// <summary>
/// ⭐ CE-4951 (LC-23, docs/UX/unit-role-visual.svg) — one entry of a GROUPED, GLYPHED choice menu (<see cref="FormField.ChoiceMenu"/>): the choice index it writes, its glyph in its colour
/// (Colour Icons — an <c>Icons.Get</c> key's glyph), and — when not null — the group caption drawn before it (<c>""</c> = just the rule between groups; the first entry's is the first caption).
/// </summary>
public readonly record struct ChoiceMenuItem(int Choice, NodeEditor.Core.Widgets.IconGlyph Icon, string? Group = null);

/// <summary>How a field's value is read, shown and edited.</summary>
public enum FieldKind : byte { Number, Text, Choice, Toggle, Pick, Gauge,
    /// <summary>⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-175 / D-182) — a combo of ENTITIES computed for the entity (<see cref="FormField.EntityChoices"/>): the candidates a
    /// map pick cannot reach (a device in a man's kit is not on the map) — <i>Sends to</i>, <i>Stacked on</i>.</summary>
    EntityChoice,
    /// <summary>⭐ CE-4961 (LC-34, Add Entity D6c) — a combo of LABELLED numbers computed for the entity (<see cref="FormField.ListChoices"/>) — the <i>Level</i> row: the floors of the building a man stands in, top first.
    /// The row SHOWS a text (<see cref="FormField.ReadText"/>); a pick applies through <see cref="FormField.ListChoiceApply"/> (the domain's one path).</summary>
    ListChoice }

/// <summary>⭐ CE-4961 — one item of a <see cref="FieldKind.ListChoice"/> combo: the words shown and the number it applies.</summary>
public readonly record struct ListChoiceItem(string Label, int Value);

/// <summary>
/// ⭐ <c>CE-8606</c> (docs/designs/aggregate-units/DESIGN_Stochastic_Unit_UI.md §4 UI-10) — what a <see cref="FieldKind.Gauge"/> row draws (read-only): a BAR
/// <see cref="Fraction"/> full in <see cref="Fill"/> with <see cref="Text"/> on it and up to two threshold ticks, then a CHIP — the status word
/// (<see cref="Chip"/>) with its glyph, in <see cref="ChipColour"/> (never colour alone, Details forms §6.3). Or, with <see cref="Icons"/> &gt; 0, a row of
/// <see cref="IconGlyph"/> icons — the first <see cref="IconsOk"/> in <see cref="Fill"/>, the rest lost (red, crossed) — then <see cref="Text"/>.
/// A struct of fixed strings and numbers: built per frame, 0 B.
/// </summary>
public struct FormGauge
{
    public float Fraction;
    public System.Numerics.Vector4 Fill;
    /// <summary>Threshold ticks as fractions of the bar; NaN = none.</summary>
    public float TickA, TickB;
    public FixedString64 Text;
    public FixedString32 Chip;
    public System.Numerics.Vector4 ChipColour;
    /// <summary>The chip's glyph (a FontAwesome code point string from <c>IconsFontAwesome6</c>); null = none.</summary>
    public string? ChipGlyph;
    public int Icons, IconsOk;
    public string? IconGlyph;
}

/// <summary>
/// ⭐ U-12 / D1 (docs/UX/DESIGN_Details_Forms.md §2.1 — the design's <i>FormRow</i>; named <c>FormField</c> here because D0's row DRAWER already owns the name
/// <see cref="FormRow"/>) — ONE declared field: its label, the attribute it writes (a vocabulary path — ⛔ a form writes no component directly, §2.3), how it reads
/// the world (allocation-free: a number, or a fixed string), its unit and range, and whether it is an expert row. Built ONCE, never per frame.
/// </summary>
public sealed class FormField
{
    public required string Label { get; init; }
    public FieldKind Kind { get; init; } = FieldKind.Number;
    /// <summary>The attribute this field writes, by its vocabulary path (<c>Health.Current</c>); null = read-only (a derived or file-header value).</summary>
    public string? Attribute { get; init; }
    /// <summary>A number / a choice's index / a toggle (0 or 1): read from the world, 0 B. Null for a text field. ⭐ R-2 (AR-4): leave it null on a field that sets <see cref="Attribute"/> and the form reads the
    /// vocabulary's reader (<see cref="AttributeReaders"/>) — set it only for a DERIVED value the vocabulary cannot read (a type default, a count, a text built from several components).</summary>
    public Func<EntityRepository, Entity, double>? ReadNumber { get; init; }
    /// <summary>A text field's value as a fixed string (a struct — comparing it allocates nothing). ⭐ R-2: null on a field with an <see cref="Attribute"/> = the reader's text.</summary>
    public Func<EntityRepository, Entity, FixedString64>? ReadText { get; init; }
    /// <summary>⭐ <c>CE-8606</c> — a <see cref="FieldKind.Gauge"/> row's picture (read-only); the row's text (<see cref="ReadText"/>) is what the form's rows and tests read.</summary>
    public Func<EntityRepository, Entity, FormGauge>? ReadGauge { get; init; }
    /// <summary>Whether this entity has the value at all (a component missing ⇒ the row is not drawn for it); null = always — ⭐ R-2: a field read through its attribute is drawn only where the reader has a value.</summary>
    public Func<EntityRepository, Entity, bool>? Has { get; init; }
    /// <summary>The unit the number is written in (<c>s</c>, <c>m</c>, <c>%</c> …). ⭐ R-2 (AR-7): when the field sets none, a plain number takes its attribute's own unit
    /// (<see cref="AttributeDefinition.Unit"/>); a slider (the Character rows) shows none.</summary>
    public string? Unit { get => _unit ?? (Kind == FieldKind.Number && !Slider ? Definition?.Unit : null); init => _unit = value; }
    private readonly string? _unit;
    public double Min { get; init; } = double.MinValue;
    public double Max { get; init; } = double.MaxValue;
    /// <summary>A choice's options, in index order (the shown words).</summary>
    public IReadOnlyList<string>? Choices { get; init; }
    /// <summary>The attribute value a choice writes for an index (default: the index as an int, or the option's word for a string attribute).</summary>
    public Func<int, AttributeValue>? ChoiceValue { get; init; }
    /// <summary>⭐ CE-8614 (DESIGN_Stochastic_Unit_UI UI-1) — a choice drawn as GLYPH TOGGLES (one per choice, the chosen word after them) instead of a combo; null = a combo.</summary>
    public IReadOnlyList<NodeEditor.Core.Widgets.IconGlyph>? ChoiceIcons { get; init; }
    /// <summary>⭐ CE-4951 (LC-23) — a <see cref="FieldKind.Choice"/> drawn as ONE combo whose open menu is GROUPED and GLYPHED: these entries, in this order (a choice index in <see cref="Choices"/> that no entry names is
    /// not offered — it still READS as its word when the world holds it, so a saved value is never hidden); the combo's preview carries the chosen entry's glyph. Null = the plain combo.</summary>
    public IReadOnlyList<ChoiceMenuItem>? ChoiceMenu { get; init; }
    /// <summary>⭐ CE-4951 — an ⓘ after the control with this hover text (what the value is READ for), drawn in the row's control column; null = none.</summary>
    public string? InfoTip { get; init; }
    /// <summary>⭐ CE-4951 — this field is drawn right AFTER the list of this label (the Role row under the Commander list), in its own grid on the form's label column; null = with the other rows.</summary>
    public string? AfterList { get; init; }
    /// <summary>⭐ CE-8614 — a dim note after the choice (e.g. what an unset value reads as); null = none.</summary>
    public Func<EntityRepository, Entity, string?>? ChoiceNote { get; init; }
    /// <summary>A row for experts: drawn inside <i>Details for experts</i> (§2.3).</summary>
    public bool Expert { get; init; }
    /// <summary>⭐ U-23 fidelity (details-forms-visual.svg) — this field STARTS a captioned section (<i>Identity</i>, <i>State</i>, <i>Character</i>); null = continues the current one.</summary>
    public string? Section { get; init; }
    /// <summary>⭐ U-24 / S6 — the value this field's TYPE gives the entity, or null when nothing is authored over it (no mark): when it differs from the shown value the row's status slot shows the blue reset arrow
    /// (<see cref="FormMark.DiffersFromType"/>, the tooltip <i>type 0.50 — reset</i>) and a click writes <see cref="ResetValue"/> through <see cref="ChangeFor"/>. Called per entity per frame: 0 B.</summary>
    public Func<EntityRepository, Entity, double?>? TypeValue { get; init; }
    /// <summary>What the reset writes (the attribute's own "back to the type" value — the Character attributes: a NEGATIVE number clears the authored bit). ⛔ Not range-checked: it is not a typed value.</summary>
    public double ResetValue { get; init; } = -1;
    /// <summary>⭐ U-23 part 5 — a number shown as <i>value / max</i> (Strength: <c>80 / 100</c>); the write stays on <see cref="Attribute"/>. Single selection only (a multi-selection shows the plain value / <i>mixed</i>). Cached per change: 0 B.</summary>
    public Func<EntityRepository, Entity, double>? MaxOf { get; init; }
    /// <summary>⭐ U-24 / S5 — the attribute's SUB-INDEX this field writes (<c>Damage.Part.*</c>: the part id; <c>Ammo.*</c>: the mount): carried into <see cref="EntityAttributeChange.SubIndex1"/> by <see cref="ChangeFor"/>. 0 = none.</summary>
    public short SubIndex { get; init; }
    /// <summary>⭐ U-24 / S5 — the label SHOWN for the first selected entity when it depends on the entity (the damage rows name the PART of this body: <i>Torso</i>, <i>Hull</i>); null = <see cref="Label"/>.
    /// Must return a cached string (called per frame: 0 B). <see cref="Label"/> stays the declaration's key and the label column's width.</summary>
    public Func<EntityRepository, Entity, string>? LabelFor { get; init; }
    /// <summary>⭐ U-24 / S5 (details-forms-visual.svg) — this field is drawn on the SAME row as the one before it, after a small <see cref="InlineCaption"/> (<i>Weapon</i> [Aimed] <i>at</i> [pick]; <i>Playable</i> ☑ <i>slot</i> [..]):
    /// generic — the view knows no field by label. The row's mark slot, label and status belong to the first field.</summary>
    public bool Inline { get; init; }
    /// <summary>⭐ U-24 / S5 — a <see cref="FieldKind.Pick"/> field's picked entity (map pick or the entity list, through the form's one pick context): returns the refusal, or null. The field shows <see cref="ReadText"/> (the picked one's name; empty = none, the button reads <i>Pick on map…</i>) and clears through <see cref="Apply"/>.</summary>
    public Func<EntityRepository, Entity, Entity, string?>? PickApply { get; init; }
    /// <summary>⭐ SD-S5e — an <see cref="FieldKind.EntityChoice"/> row's candidates for the entity, into the caller's span; returns how many. 0 B (called only while the combo is open).</summary>
    public EntityCandidates? EntityChoices { get; init; }
    /// <summary>⭐ SD-S5e — the chosen candidate (<see cref="Entity.Null"/> = the <see cref="NoneWord"/> row) applied through the domain's one path; the refusal, or null when sent.</summary>
    public Func<EntityRepository, Entity, Entity, string?>? EntityChoiceApply { get; init; }
    /// <summary>⭐ SD-S5e — how a candidate is named in the open combo (allocates: only while open); null = its <c>EntityInfo</c> name.</summary>
    public Func<EntityRepository, Entity, string>? EntityChoiceName { get; init; }
    /// <summary>⭐ SD-S5e — the first row of an <see cref="FieldKind.EntityChoice"/> combo, choosing none (<i>— none —</i>, <i>— not stacked —</i>); null = no such row.</summary>
    public string? NoneWord { get; init; }

    /// <summary>⭐ CE-4961 — a <see cref="FieldKind.ListChoice"/> row's items for the entity, in the order shown (read only while the combo is open — it may allocate).</summary>
    public Func<EntityRepository, Entity, IReadOnlyList<ListChoiceItem>>? ListChoices { get; init; }
    /// <summary>⭐ CE-4961 — a picked item's value applied through the domain's one path; the refusal, or null when sent.</summary>
    public Func<EntityRepository, Entity, int, string?>? ListChoiceApply { get; init; }

    /// <summary>The small caption drawn before an <see cref="Inline"/> field (<i>at</i>, <i>slot</i>).</summary>
    public string? InlineCaption { get; init; }

    /// <summary>A bounded number drawn as a slider (the mockup's Character rows) instead of an input; written when the drag ends.</summary>
    public bool Slider { get; init; }

    /// <summary>⭐ CE-18052 — a <see cref="Slider"/> whose stored value is a fraction (<see cref="Min"/> 0 … <see cref="Max"/> 1) but which a person reads and types in PER CENT: 3 means 3 %. Only what is drawn and typed
    /// is scaled; the attribute, the range and every reader keep the fraction.</summary>
    public bool Percent { get; init; }

    /// <summary>The vocabulary row this field writes (resolved once), or null for a read-only field.</summary>
    public AttributeDefinition? Definition => _definition ??= Attribute == null ? null : FormCatalogue.AttributeOf(Attribute);
    private AttributeDefinition? _definition;
    public bool ReadOnly => Definition == null && Apply == null && EntityChoiceApply == null && PickApply == null && ListChoiceApply == null;   // ⭐ SD-S5e — a row that applies through its own path is editable

    // ── ⭐ R-2 (AR-4, docs/UX/DESIGN_Review_Perspective.md §6.13a) — the ONE default read: a field with an Attribute and no explicit delegate reads through the vocabulary's reader ──

    private ushort _attributeId; private bool _attributeResolved;
    private FixedString64[]? _choiceTokens;

    private bool TryReadAttribute(EntityRepository w, Entity e, out AttributeValue value)
    {
        if (!_attributeResolved)
        {
            _attributeResolved = true;
            if (Attribute == null || !AttributeReaders.TryResolve(Attribute, out _attributeId, out _)) _attributeId = 0;
        }
        if (_attributeId == 0) { value = default; return false; }
        return AttributeReaders.TryRead(w, e, _attributeId, SubIndex, out value);
    }

    /// <summary>The value as the number this field shows: explicit <see cref="ReadNumber"/>, else the attribute's reader (a text attribute of a Choice — a side's <c>FORCE_*</c> token — becomes the index of the choice
    /// whose <see cref="ChoiceValue"/> writes it). <c>false</c> = the entity has no such value. 0 B.</summary>
    public bool TryReadNumber(EntityRepository w, Entity e, out double number)
    {
        if (ReadNumber != null) { number = ReadNumber(w, e); return true; }
        number = 0;
        if (!TryReadAttribute(w, e, out var v)) return false;
        number = v.Kind switch
        {
            AttributeValueKind.CsInt32 => v.IntValue,
            AttributeValueKind.CsInt64 => v.LongValue,
            AttributeValueKind.CsFloat32 => v.FloatValue,
            AttributeValueKind.CsFloat64 => v.DoubleValue,
            AttributeValueKind.Bool => v.BoolValue ? 1 : 0,
            AttributeValueKind.CsString => ChoiceIndexOf(v.Text),
            _ => 0,
        };
        return true;
    }

    /// <summary>The text this field shows: explicit <see cref="ReadText"/>, else the attribute's reader. 0 B.</summary>
    public bool TryReadText(EntityRepository w, Entity e, out FixedString64 text)
    {
        if (ReadText != null) { text = ReadText(w, e); return true; }
        text = default;
        if (!TryReadAttribute(w, e, out var v)) return false;
        text = v.Text;
        return true;
    }

    /// <summary>The index of the choice that writes <paramref name="token"/> (its <see cref="ChoiceValue"/>'s string, else its word); -1 = none. The tokens are built once.</summary>
    private int ChoiceIndexOf(in FixedString64 token)
    {
        if (Choices == null) return -1;
        if (_choiceTokens == null)
        {
            var t = new FixedString64[Choices.Count];
            for (int i = 0; i < t.Length; i++)
            {
                var cv = ChoiceValue != null ? ChoiceValue(i) : default;
                t[i] = new FixedString64(cv.Kind == AttributeValueKind.CsString && cv.StringValue != null ? cv.StringValue : Choices[i]);
            }
            _choiceTokens = t;
        }
        for (int i = 0; i < _choiceTokens.Length; i++) if (_choiceTokens[i].Equals(token)) return i;
        return -1;
    }

    /// <summary>⭐ U-23 part 5 (docs/UX/DESIGN_Details_Forms.md §4.0a) — a field whose write is a DOMAIN op instead of an attribute (the Unit form's <i>Playable</i>
    /// toggle = the edit framework's owner-side add / remove of the component): called per selected entity with the new value; returns the refusal, or null.
    /// ⛔ Only for a value no attribute can carry — an attribute field writes through <see cref="ChangeFor"/>.</summary>
    public Func<EntityRepository, Entity, double, string?, string?>? Apply { get; init; }

    /// <summary>⭐ CE-11061 (docs/DESIGN_Injury_States.md §9; mockup UX/revive-visual.svg) — an ACTION button trailing the row's control (the Strength row's
    /// Revive): drawn while the form is editable and <see cref="FieldAction.Offered"/> holds for a selected entity; a click submits its op for each such entity
    /// through the ONE write seam, and the row's mark follows the outcome like any write. ⛔ It never changes what the field's own control writes (R-11021).</summary>
    public FieldAction? Action { get; init; }

    /// <summary>The change this field writes for <paramref name="number"/> / <paramref name="text"/> — by the attribute's declared kind (§2.1: "the attribute already knows").</summary>
    public EntityAttributeChange? ChangeFor(double number, string? text)
    {
        var d = Definition;
        if (d == null) return null;
        AttributeValue v = Kind switch
        {
            FieldKind.Text => AttributeValue.FromString(text),
            FieldKind.Choice when ChoiceValue != null => ChoiceValue((int)number),
            FieldKind.Choice when d.Kind == AttributeValueKind.CsString => AttributeValue.FromString(Choices != null && (int)number >= 0 && (int)number < Choices.Count ? Choices[(int)number] : null),
            FieldKind.Toggle => d.Kind == AttributeValueKind.CsInt32 ? AttributeValue.FromInt(number != 0 ? 1 : 0) : AttributeValue.FromBool(number != 0),   // a switch attribute declared Int32 (1 / 0) takes the int
            _ => d.Kind switch
            {
                AttributeValueKind.CsInt32 => AttributeValue.FromInt((int)Math.Round(number)),
                AttributeValueKind.CsInt64 => AttributeValue.FromLong((long)Math.Round(number)),
                AttributeValueKind.CsString => AttributeValue.FromString(number.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                _ => AttributeValue.FromDouble(number),
            },
        };
        return new EntityAttributeChange { AttributeId = d.AttributeId, SubIndex1 = SubIndex, Value = v };
    }

    /// <summary>Out of range ⇒ the reason (§2.3: red with the reason, ⛔ never silently clamped); null = fine.</summary>
    public string? RangeProblem(double v)
        => Percent && (v < Min || v > Max) ? $"{Min * 100:0.##} to {Max * 100:0.##} %"   // ⭐ CE-18052
         : v < Min ? $"at least {Min:0.##}{(Unit == null ? "" : " " + Unit)}" : v > Max ? $"at most {Max:0.##}{(Unit == null ? "" : " " + Unit)}" : null;
}

/// <summary>⭐ U-23 / D4 — one row of a <see cref="FormList"/>: the item's role word (cached by the declarer), who it is, and the entity the row's action acts on.</summary>
public readonly record struct FormListItem(string Role, FixedString64 Who, Entity Item, bool Passive = false);

/// <summary>
/// ⭐ U-23 / D4 (docs/UX/DESIGN_Details_Forms.md §4.0a part 4) — a form's LIST of things with actions (the Crew &amp; cargo form's seats): <see cref="Fill"/> writes
/// this frame's rows into a reused buffer (0 B), each row carries <see cref="RemoveLabel"/>; <see cref="AddLabel"/> picks an entity through the one pick context
/// and hands it to <see cref="Add"/>. ⛔ A list declares no write path of its own — its actions call the domain's one path (the embark orders).
/// </summary>
public sealed class FormList
{
    public required string Label { get; init; }
    /// <summary>Every label a row of this list can carry (static) — folded into the form's label column so the rows line up with the fields.</summary>
    public IReadOnlyList<string>? RowLabels { get; init; }
    /// <summary>This frame's rows for <c>entity</c>, into the caller's reused list (cleared by the caller).</summary>
    public required Action<EntityRepository, Entity, List<FormListItem>> Fill { get; init; }
    /// <summary>A line under the rows (e.g. <i>3 passenger seats free</i>), or null.</summary>
    public Func<EntityRepository, Entity, string?>? Footer { get; init; }
    public string? RemoveLabel { get; init; }
    /// <summary>The row's action (e.g. take the item off); null = no per-row action.</summary>
    public Action<EntityRepository, FormListItem>? Remove { get; init; }
    /// <summary>⭐ CE-18038 — a click on a row opens the thing it names (a Kit row selects the device, so its own form shows); null ⇒ the row only highlights.
    /// ⚠ A read-only form (a replay) is disabled whole, its rows too: there the ORBAT selects it.</summary>
    public Action<EntityRepository, FormListItem>? Open { get; init; }
    public string? AddLabel { get; init; }

    /// <summary>
    /// ⭐⭐ <c>CE-18022</c> (user, `2026-12-24`: *"let the unit be named from the orbat"*) — the label of the button that fills this list from the searchable
    /// ENTITY LIST (<c>EntityListSource</c>, named as the ORBAT names them) instead of a map click. Null ⇒ <c>"List..."</c>.
    /// ⚠ It matters where a map click CANNOT reach the thing being named: a UNIT has no body to click, so *Put aboard…* on the map could only ever reach a MAN
    /// (measured by the tutorial lane: clicking a team leader boarded that one man, 2 → 3, never his team). ⇒ the seats say *"From the ORBAT…"* so the one
    /// affordance that can name a squad is the one a person sees.
    /// </summary>
    public string? ListLabel { get; init; }
    /// <summary>The add action for a picked entity; returns the refusal reason, or null when sent.</summary>
    public Func<EntityRepository, Entity, Entity, string?>? Add { get; init; }
    /// <summary>⭐ CE-18047 (R-4440's follow-up, D-2 option A) — the add for SEVERAL entities chosen as one row (a squad's fire team): set ⇒ the <see cref="ListLabel"/> button also offers such parts
    /// (<see cref="Fdp.Presentation.Editing.IMapPickContext.PartsPreset"/>). All or none: the refusal reason, or null when sent.</summary>
    public Func<EntityRepository, Entity, IReadOnlyList<Entity>, string?>? AddMany { get; init; }
    /// <summary>⭐ SD-S5e (D-174) — a TYPE add: <see cref="AddLabel"/> opens the ONE type picker (the Add Entity gallery, on <see cref="TypeGroup"/>) instead of a map pick,
    /// and the chosen type goes here; returns the refusal reason, or null when sent. ⛔ Its own write path is still the domain's (<c>DeviceEquip.Equip</c>).</summary>
    public Func<EntityRepository, Entity, long, string?>? AddType { get; init; }
    /// <summary>The gallery group the type picker opens on (e.g. <i>Devices</i>); null ⇒ All.</summary>
    public string? TypeGroup { get; init; }
    /// <summary>The type picker's title (e.g. <i>Equip a device</i>).</summary>
    public string? TypeTitle { get; init; }
    /// <summary>The type picker's footer action (e.g. <i>Equip</i>).</summary>
    public string? TypeAction { get; init; }
    /// <summary>⭐ SD-S5e — whether the list is shown for this entity at all (a man with no kit station has no Kit list); null ⇒ always.</summary>
    public Func<EntityRepository, Entity, bool>? Has { get; init; }
}

/// <summary>⭐ CE-6672 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10c P-5) — what a form's own block (<see cref="FormDecl.After"/>) may do.</summary>
public enum FormAccess
{
    /// <summary>A recording, or a seat that may not write: draw, never write.</summary>
    ReadOnly,
    /// <summary>Editable, the simulation not running.</summary>
    Edit,
    /// <summary>Editable, but a live run is going (<see cref="FormView.Running"/>): a block whose value is taken at a behaviour's START shows it read-only.</summary>
    Running,
}

/// <summary>⭐ U-12 / D1 — one form: a title, what an entity must carry to be offered it, and its fields (common first, experts last). A declaration, like an ActionDecl.</summary>
public sealed class FormDecl
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public int Order { get; init; }
    /// <summary>The components an entity must carry for this form to be offered (§3 <i>Requires</i>); empty = the world form (nothing selected).</summary>
    public IReadOnlyList<Type> Requires { get; init; } = Array.Empty<Type>();
    public required IReadOnlyList<FormField> Fields { get; init; }
    /// <summary>⭐ U-23 / D4 — the form's lists with actions, drawn after the rows (empty for most forms).</summary>
    public IReadOnlyList<FormList> Lists { get; init; } = Array.Empty<FormList>();
    /// <summary>When the form is offered for an entity, if not by <see cref="Requires"/> alone (an any-of: the Shape form is offered for a spawn area OR a weather region).</summary>
    public Func<EntityRepository, Entity, bool>? Offers { get; init; }
    /// <summary>A WORLD form (the Scenario form): drawn when NOTHING is selected, for the entity this returns (<see cref="Entity.Null"/> = not offered).</summary>
    public Func<EntityRepository, Entity>? WorldTarget { get; init; }
    /// <summary>⭐ CE-4346 — the form's own block, drawn after its rows and lists for a single target (the Scenario form's wind levels and cloud layers:
    /// list values that travel WHOLE, Details forms Q8, so they are not attribute rows). Gets the world, the entity and its <see cref="FormAccess"/> (read-only,
    /// editable, or the simulation is running — CE-6672).</summary>
    public Action<EntityRepository, Entity, FormAccess>? After { get; init; }

    /// <summary>The labels of the common rows, then the expert rows (built once — the label column's widest).</summary>
    public string[] Labels => _labels ??= BuildLabels();
    private string[]? _labels;
    private string[] BuildLabels()
    {
        var l = new List<string>(Fields.Count);
        for (int i = 0; i < Fields.Count; i++) l.Add(Fields[i].Label);
        for (int i = 0; i < Lists.Count; i++) if (Lists[i].RowLabels is { } rl) for (int j = 0; j < rl.Count; j++) l.Add(rl[j]);
        return l.ToArray();
    }

    public bool OffersFor(EntityRepository world, Entity e)
    {
        if (Offers != null) return world.IsAlive(e) && Offers(world, e);
        for (int i = 0; i < Requires.Count; i++)
        {
            int id = ComponentTypeRegistry.GetId(Requires[i]);
            if (id < 0 || !world.HasComponentByTypeId(e, id)) return false;
        }
        return Requires.Count > 0;
    }
}

/// <summary>
/// ⭐ U-12 / D1 — THE forms: <see cref="Register"/> by the host that declares them (Unit, Crew &amp; cargo, Shape, Scenario — U-23), read by the Details bundle
/// (a tab per offered form). Resolves a field's attribute in the ONE vocabulary.
/// </summary>
public static class FormCatalogue
{
    private static readonly List<FormDecl> _forms = new();
    private static Dictionary<string, AttributeDefinition>? _attributes;

    public static IReadOnlyList<FormDecl> All => _forms;

    public static void Register(FormDecl form)
    {
        for (int i = 0; i < _forms.Count; i++)
            if (_forms[i].Id == form.Id) { _forms[i] = form; return; }
        _forms.Add(form);
        _forms.Sort(static (a, b) => a.Order.CompareTo(b.Order));
    }

    /// <summary>The forms offered for <paramref name="e"/>, in order (into a caller's reused list — 0 B).</summary>
    public static void OfferedFor(EntityRepository world, Entity e, List<FormDecl> into)
    {
        into.Clear();
        for (int i = 0; i < _forms.Count; i++) if (_forms[i].OffersFor(world, e)) into.Add(_forms[i]);
    }

    /// <summary>The vocabulary row of <paramref name="jsonPath"/>; throws for an unknown path — a field naming no attribute is a declaration error (§2.3, Q59's rule).</summary>
    public static AttributeDefinition AttributeOf(string jsonPath)
    {
        if (_attributes == null)
        {
            var d = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);
            foreach (var a in AttributeVocabulary.All) d[a.JsonPath] = a;
            _attributes = d;
        }
        return _attributes.TryGetValue(jsonPath, out var def) ? def
             : throw new ArgumentException($"A form field writes '{jsonPath}', which is no attribute of the vocabulary — add the vocabulary row, its setter and its handler first.");
    }
}

/// <summary>
/// ⭐ CE-11061 — a row's trailing action (<see cref="FormField.Action"/>): a coloured glyph button (Colour Icons §2) with a tooltip, offered per entity, whose
/// click is one edit-framework op per offered entity. Built once per form declaration; drawing it allocates nothing.
/// </summary>
public sealed class FieldAction
{
    /// <summary>The glyph and its colour (a font glyph — the caller's icon constant).</summary>
    public required NodeEditor.Core.Widgets.IconGlyph Icon { get; init; }
    /// <summary>What the click does, in the user's words (the tooltip).</summary>
    public required string Tip { get; init; }
    /// <summary>Is the action offered for this entity now?</summary>
    public required Func<EntityRepository, Entity, bool> Offered { get; init; }
    /// <summary>The op one click submits for one offered entity.</summary>
    public required Func<Entity, Fdp.Toolkit.Replication.Edits.EditOp> Op { get; init; }
}

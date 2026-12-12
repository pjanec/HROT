using System.Globalization;
using System.Text.Json;

namespace Hrot.Training.Web.Shared;

public enum RuleKind { Always, StepPassed, Proficiency, LevelHeld, PartComplete, Released, MetMalfunctions }

/// <summary>One leaf rule row of the unlock form (§50 PE-9). Only the fields of its <see cref="Kind"/> are used.</summary>
public sealed class RuleRow
{
    public RuleKind Kind { get; set; } = RuleKind.Always;
    /// <summary>stepPassed: the step · proficiency: the step whose skills count (empty = use <see cref="Skills"/>).</summary>
    public string Step { get; set; } = "";
    public string Part { get; set; } = "";
    /// <summary>proficiency: skill ids, comma separated (used when <see cref="Step"/> is empty).</summary>
    public string Skills { get; set; } = "";
    /// <summary>proficiency: <c>ready</c> · <c>nearly</c> · a number 0…1 as typed.</summary>
    public string AtLeast { get; set; } = "ready";
    public string Area { get; set; } = "";
    public int Level { get; set; } = 1;
    /// <summary>metMalfunctions: kind names, comma separated.</summary>
    public string Kinds { get; set; } = "";
}

/// <summary>
/// ⭐ CE-3567 PE-9 — the unlock FORM's model: a combinator (just one / any of / all of) over leaf rows. <see cref="From"/> returns null for a clause the form cannot show (nesting, an unknown key):
/// the editor then offers the JSON text, checked by the same parser through the plan check. <see cref="ToJson"/> writes the clause the offer's parser reads.
/// Pure and culture-invariant.
/// </summary>
public sealed class UnlockModel
{
    public const string Single = "single", AnyOf = "anyOf", AllOf = "allOf";
    public string Combinator { get; set; } = Single;
    public List<RuleRow> Rows { get; } = new() { new RuleRow() };

    public static UnlockModel? From(JsonElement? clause)
    {
        var m = new UnlockModel();
        m.Rows.Clear();
        if (clause is null || clause.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) { m.Rows.Add(new RuleRow()); return m; }
        var e = clause.Value;
        if (e.ValueKind != JsonValueKind.Object) return null;
        var props = e.EnumerateObject().ToList();
        if (props.Count != 1) return null;
        string name = props[0].Name;
        if (name is AnyOf or AllOf)
        {
            if (props[0].Value.ValueKind != JsonValueKind.Array) return null;
            m.Combinator = name;
            foreach (var item in props[0].Value.EnumerateArray())
            {
                var row = Leaf(item);
                if (row is null) return null;
                m.Rows.Add(row);
            }
            return m;
        }
        var one = Leaf(e);
        if (one is null) return null;
        m.Rows.Add(one);
        return m;
    }

    private static RuleRow? Leaf(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) return null;
        var props = e.EnumerateObject().ToList();
        if (props.Count != 1) return null;
        var (name, v) = (props[0].Name, props[0].Value);
        static string? Str(JsonElement x) => x.ValueKind == JsonValueKind.String ? x.GetString() : null;
        switch (name)
        {
            case "always": return v.ValueKind == JsonValueKind.True ? new RuleRow { Kind = RuleKind.Always } : null;
            case "released": return v.ValueKind == JsonValueKind.True ? new RuleRow { Kind = RuleKind.Released } : null;
            case "stepPassed": return Str(v) is { } s ? new RuleRow { Kind = RuleKind.StepPassed, Step = s } : null;
            case "partComplete": return Str(v) is { } p ? new RuleRow { Kind = RuleKind.PartComplete, Part = p } : null;
            case "metMalfunctions":
                return v.ValueKind == JsonValueKind.Array && v.EnumerateArray().All(x => x.ValueKind == JsonValueKind.String)
                    ? new RuleRow { Kind = RuleKind.MetMalfunctions, Kinds = string.Join(", ", v.EnumerateArray().Select(x => x.GetString())) } : null;
            case "levelHeld":
                return v.ValueKind == JsonValueKind.Object && v.EnumerateObject().Count() == 2 && v.TryGetProperty("area", out var a) && Str(a) is { } area
                       && v.TryGetProperty("level", out var l) && l.ValueKind == JsonValueKind.Number && l.TryGetInt32(out int level)
                    ? new RuleRow { Kind = RuleKind.LevelHeld, Area = area, Level = level } : null;
            case "proficiency":
            {
                if (v.ValueKind != JsonValueKind.Object) return null;
                var row = new RuleRow { Kind = RuleKind.Proficiency };
                foreach (var q in v.EnumerateObject())
                    switch (q.Name)
                    {
                        case "skillsOf": if (Str(q.Value) is not { } so) return null; row.Step = so; break;
                        case "skills":
                            if (q.Value.ValueKind != JsonValueKind.Array || q.Value.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String)) return null;
                            row.Skills = string.Join(", ", q.Value.EnumerateArray().Select(x => x.GetString())); break;
                        case "atLeast":
                            if (q.Value.ValueKind == JsonValueKind.String) row.AtLeast = q.Value.GetString() ?? "ready";
                            else if (q.Value.ValueKind == JsonValueKind.Number && q.Value.TryGetDouble(out double d)) row.AtLeast = d.ToString("0.###", CultureInfo.InvariantCulture);
                            else return null;
                            break;
                        default: return null;
                    }
                return row;
            }
            default: return null;
        }
    }

    /// <summary>The clause: a single row's own, or <c>{ "anyOf" | "allOf": [ … ] }</c>. A row the form cannot complete (an empty step, a number that is not one) is written as typed — the plan check names it.</summary>
    public JsonElement ToJson()
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            if (Combinator == Single) WriteRow(w, Rows.FirstOrDefault() ?? new RuleRow());
            else
            {
                w.WriteStartObject(); w.WritePropertyName(Combinator); w.WriteStartArray();
                foreach (var r in Rows) WriteRow(w, r);
                w.WriteEndArray(); w.WriteEndObject();
            }
        }
        using var doc = JsonDocument.Parse(ms.ToArray());
        return doc.RootElement.Clone();
    }

    private static string[] Split(string csv) => csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void WriteRow(Utf8JsonWriter w, RuleRow r)
    {
        w.WriteStartObject();
        switch (r.Kind)
        {
            case RuleKind.Always: w.WriteBoolean("always", true); break;
            case RuleKind.Released: w.WriteBoolean("released", true); break;
            case RuleKind.StepPassed: w.WriteString("stepPassed", r.Step); break;
            case RuleKind.PartComplete: w.WriteString("partComplete", r.Part); break;
            case RuleKind.MetMalfunctions:
                w.WriteStartArray("metMalfunctions"); foreach (string k in Split(r.Kinds)) w.WriteStringValue(k); w.WriteEndArray(); break;
            case RuleKind.LevelHeld:
                w.WriteStartObject("levelHeld"); w.WriteString("area", r.Area); w.WriteNumber("level", r.Level); w.WriteEndObject(); break;
            case RuleKind.Proficiency:
                w.WriteStartObject("proficiency");
                if (r.Step.Length > 0) w.WriteString("skillsOf", r.Step);
                else { w.WriteStartArray("skills"); foreach (string k in Split(r.Skills)) w.WriteStringValue(k); w.WriteEndArray(); }
                if (double.TryParse(r.AtLeast, NumberStyles.Float, CultureInfo.InvariantCulture, out double d)) w.WriteNumber("atLeast", d); else w.WriteString("atLeast", r.AtLeast);
                w.WriteEndObject(); break;
        }
        w.WriteEndObject();
    }

    /// <summary>The unlock in words, as the tree's second line (W6): "always" · "any of 2" · "level 1 held" · "step passed".</summary>
    public string Describe()
    {
        if (Combinator != Single) return (Combinator == AnyOf ? "any of " : "all of ") + Rows.Count.ToString(CultureInfo.InvariantCulture);
        return (Rows.FirstOrDefault()?.Kind ?? RuleKind.Always) switch
        {
            RuleKind.Always => "always", RuleKind.StepPassed => "step passed", RuleKind.Proficiency => "proficiency", RuleKind.PartComplete => "part complete",
            RuleKind.Released => "released", RuleKind.MetMalfunctions => "faults met",
            RuleKind.LevelHeld => "level " + (Rows[0].Level.ToString(CultureInfo.InvariantCulture)) + " held", _ => "",
        };
    }
}

/// <summary>An unlock the editor holds: the form's model, or — when the form cannot show it — the JSON text (EDIT AS JSON). <see cref="Json"/> is what the text box edits.</summary>
public sealed class RuleSet
{
    public UnlockModel? Model { get; set; } = new();
    public string Json { get; set; } = "";
    public bool AsJson => Model is null;

    public static RuleSet From(JsonElement? clause)
    {
        var m = UnlockModel.From(clause);
        return m is not null ? new RuleSet { Model = m } : new RuleSet { Model = null, Json = JsonSerializer.Serialize(clause, new JsonSerializerOptions { WriteIndented = true }) };
    }

    /// <summary>Switch to the JSON text (the form's current clause) — or back to the form when the text is one it can show.</summary>
    public void ToJsonMode() { if (Model is not null) { Json = JsonSerializer.Serialize(Model.ToJson(), new JsonSerializerOptions { WriteIndented = true }); Model = null; } }
    public bool TryToForm()
    {
        if (!TryParse(out var e)) return false;
        var m = UnlockModel.From(e);
        if (m is null) return false;
        Model = m; return true;
    }

    public bool TryParse(out JsonElement? clause)
    {
        clause = null;
        if (Model is not null) { clause = Model.ToJson(); return true; }
        try { using var d = JsonDocument.Parse(Json); clause = d.RootElement.Clone(); return true; }
        catch (JsonException) { return false; }
    }

    public string Describe() => Model?.Describe() ?? "custom JSON";
}

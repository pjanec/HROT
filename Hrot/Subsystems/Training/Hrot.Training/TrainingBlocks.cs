using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>One indicator row of an evaluation macro's <c>Training.indicators</c> (§3 / §10): the objective's entity key, the skill it trains, and the display marks.</summary>
public sealed record MacroIndicator(string Id, string Name, string Objective, string Skill, string Icon, string Unit, double Good, double Bad, string Pass, bool Hud);

/// <summary>§27 HB-2 — a scenario header's <c>Training</c> block, parsed. <see cref="Role"/> / <see cref="Start"/> are kept as written: their checks need the spawn (H-3).</summary>
public sealed record ScenarioTraining(int Version, string Area, int Level, string Kind, string? Debrief, string? Role, JsonElement? Start, string Evaluation, double? TimeLimitSeconds)
{
    /// <summary>⭐ CE-2514 (Q-4, drone design §3) — the flight mode the step is flown in, as written (<c>training.mode</c>, lower-cased): <c>"manual"</c> marks a manual (ATTI) step, which the
    /// keyboard may not fly; absent = <c>""</c> (assisted).</summary>
    public string Mode { get; init; } = "";
}

/// <summary>§27 HB-2 — an evaluation macro header's <c>Training</c> block: the composite objective and the indicators.</summary>
public sealed record MacroTraining(string? Root, MacroIndicator[] Indicators)
{
    /// <summary>⭐ CE-4726b — the macro file's entity keys (<c>RefKey</c>) → the entity's id INSIDE the macro file: what an expanded child's <c>MacroOrigin.Local</c> is, so the station flow finds an indicator's objective in HIS instance. Empty when the macro names none.</summary>
    public IReadOnlyDictionary<string, Guid> Keys { get; init; } = new Dictionary<string, Guid>();
}

/// <summary>
/// ⭐ §27 HB-2 — the ONE interpreter of the scenario / macro <c>Training</c> blocks (FDP only carries them, HB-1). A missing or malformed required field is a
/// refusal (a value, §12 A-1) naming the FILE and the FIELD, so an author sees which line of which file to fix. Keys read in either case. Pure: no IO.
/// </summary>
public static class TrainingBlocks
{
    public static Result<ScenarioTraining> ParseScenario(JsonElement? block, string file)
    {
        if (block is not { ValueKind: JsonValueKind.Object } b) return Bad<ScenarioTraining>(file, "training", "the scenario header has no training block");
        if (!Str(b, "area", true, out string? area, out var e1)) return Bad<ScenarioTraining>(file, "training.area", e1!);
        if (!Int(b, "level", true, out int? level, out var e2)) return Bad<ScenarioTraining>(file, "training.level", e2!);
        if (!Str(b, "kind", true, out string? kind, out var e3)) return Bad<ScenarioTraining>(file, "training.kind", e3!);
        if (!string.Equals(kind, "training", StringComparison.OrdinalIgnoreCase) && !string.Equals(kind, "rehearsal", StringComparison.OrdinalIgnoreCase))
            return Bad<ScenarioTraining>(file, "training.kind", $"must be \"training\" or \"rehearsal\", not \"{kind}\"");
        if (!Str(b, "evaluation", true, out string? evaluation, out var e4)) return Bad<ScenarioTraining>(file, "training.evaluation", e4!);
        if (!Int(b, "version", false, out int? version, out var e5)) return Bad<ScenarioTraining>(file, "training.version", e5!);
        if (!Num(b, "timeLimitSeconds", false, out double? limit, out var e6)) return Bad<ScenarioTraining>(file, "training.timeLimitSeconds", e6!);
        string? debrief = Prop(b, "debrief") is { ValueKind: JsonValueKind.String } d ? d.GetString() : null;
        string? role = Prop(b, "role") is { ValueKind: JsonValueKind.String } r ? r.GetString() : null;
        JsonElement? start = Prop(b, "start") is { ValueKind: not (JsonValueKind.Null or JsonValueKind.Undefined) } s ? s.Clone() : null;
        string mode = Prop(b, "mode") is { ValueKind: JsonValueKind.String } m ? (m.GetString() ?? "").ToLowerInvariant() : "";   // CE-2514 — optional
        return Result<ScenarioTraining>.Success(new ScenarioTraining(version ?? 1, area!, level!.Value, kind!.ToLowerInvariant(), debrief, role, start, evaluation!, limit) { Mode = mode });
    }

    /// <summary>
    /// ⭐ CE-4726b / CE-4754 — a whole evaluation-macro FILE: its header's <c>Training</c> block (<see cref="ParseMacro"/>) plus <see cref="MacroTraining.Keys"/> (each entity's
    /// <c>RefKey</c> → its id in the file — what an expanded child's <c>MacroOrigin.Local</c> is). The ONE reader: the step catalogue and the HUD's indicator marks share it.
    /// </summary>
    public static Result<MacroTraining> ParseMacroDocument(string file, byte[] bytes)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); }
        catch (JsonException ex) { return Result<MacroTraining>.Fail(RefusalCode.InvalidInput, $"{file}: not valid JSON ({ex.Message})."); }
        using (doc)
        {
            var header = Prop(doc.RootElement, "header");
            var parsed = ParseMacro(header is { } h ? Prop(h, "training") : null, file);
            if (!parsed.Ok) return parsed;
            var keys = new Dictionary<string, Guid>(StringComparer.Ordinal);   // CE-4726b — RefKey → the entity's id in the macro file
            if (Prop(doc.RootElement, "entities") is { ValueKind: JsonValueKind.Object } entities)
                foreach (var e in entities.EnumerateObject())
                    if (Guid.TryParse(e.Name, out var id) && Prop(e.Value, "RefKey") is { } rk && Prop(rk, "Value") is { ValueKind: JsonValueKind.String } kv && kv.GetString() is { Length: > 0 } key)
                        keys[key] = id;
            return Result<MacroTraining>.Success(parsed.Value! with { Keys = keys });
        }
    }

    public static Result<MacroTraining> ParseMacro(JsonElement? block, string file)
    {
        if (block is not { ValueKind: JsonValueKind.Object } b) return Bad<MacroTraining>(file, "training", "the macro header has no training block");
        string? root = Prop(b, "root") is { ValueKind: JsonValueKind.String } rt ? rt.GetString() : null;
        if (Prop(b, "indicators") is not { ValueKind: JsonValueKind.Array } rows) return Bad<MacroTraining>(file, "training.indicators", "is required (an array)");
        var list = new List<MacroIndicator>();
        int i = 0;
        foreach (var row in rows.EnumerateArray())
        {
            string at = $"training.indicators[{i++}]";
            if (row.ValueKind != JsonValueKind.Object) return Bad<MacroTraining>(file, at, "must be an object");
            if (!Str(row, "id", true, out string? id, out var ei)) return Bad<MacroTraining>(file, at + ".id", ei!);
            if (!Str(row, "skill", true, out string? skill, out var es)) return Bad<MacroTraining>(file, at + ".skill", es!);
            if (!Num(row, "good", false, out double? good, out var eg)) return Bad<MacroTraining>(file, at + ".good", eg!);
            if (!Num(row, "bad", false, out double? bad, out var eb)) return Bad<MacroTraining>(file, at + ".bad", eb!);
            string Opt(string k) => Prop(row, k) is { ValueKind: JsonValueKind.String } v ? v.GetString() ?? "" : "";
            bool hud = Prop(row, "hud") is { ValueKind: JsonValueKind.True };
            string name = Opt("name");
            list.Add(new MacroIndicator(id!, name.Length > 0 ? name : id!, Opt("objective"), skill!, Opt("icon"), Opt("unit"), good ?? 0, bad ?? 0, Opt("pass"), hud));
        }
        return Result<MacroTraining>.Success(new MacroTraining(root, list.ToArray()));
    }

    /// <summary>A property by name, either key case; null when absent.</summary>
    public static JsonElement? Prop(JsonElement o, string name)
    {
        if (o.ValueKind != JsonValueKind.Object) return null;
        foreach (var p in o.EnumerateObject())
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
        return null;
    }

    private static Result<T> Bad<T>(string file, string field, string why) => Result<T>.Fail(RefusalCode.InvalidInput, $"{file}: {field} {why}.");

    // each returns false with the reason set when the value is missing (and required) or malformed; an absent optional value is true with null
    private static bool Str(JsonElement o, string name, bool required, out string? value, out string? error)
    {
        value = null; error = null;
        var p = Prop(o, name);
        if (p is null || p.Value.ValueKind == JsonValueKind.Null) { if (!required) return true; error = "is required"; return false; }
        if (p.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(p.Value.GetString())) { error = "must be a non-empty string"; return false; }
        value = p.Value.GetString();
        return true;
    }

    private static bool Int(JsonElement o, string name, bool required, out int? value, out string? error)
    {
        value = null; error = null;
        var p = Prop(o, name);
        if (p is null || p.Value.ValueKind == JsonValueKind.Null) { if (!required) return true; error = "is required"; return false; }
        if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out int n)) { error = "must be a whole number"; return false; }
        value = n;
        return true;
    }

    private static bool Num(JsonElement o, string name, bool required, out double? value, out string? error)
    {
        value = null; error = null;
        var p = Prop(o, name);
        if (p is null || p.Value.ValueKind == JsonValueKind.Null) { if (!required) return true; error = "is required"; return false; }
        if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetDouble(out double n)) { error = "must be a number"; return false; }
        value = n;
        return true;
    }
}

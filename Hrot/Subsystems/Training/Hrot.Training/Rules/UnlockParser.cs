using System.Globalization;
using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>RE-6: JSON → <see cref="UnlockClause"/>, once per plan read. A bad clause is a refusal naming it (load time).</summary>
public static class UnlockParser
{
    public static Result<UnlockClause> Parse(JsonElement e)
    {
        var err = new List<string>();
        var c = Clause(e, "unlock", err);
        return err.Count > 0 ? Result<UnlockClause>.Fail(RefusalCode.InvalidInput, err[0]) : Result<UnlockClause>.Success(c!);
    }

    /// <summary>An absent <c>unlock</c> is <see cref="Always"/> (§15.1: a step may omit it).</summary>
    public static Result<UnlockClause> ParseOptional(JsonElement? e) =>
        e is null || e.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? Result<UnlockClause>.Success(new Always()) : Parse(e.Value);

    private static UnlockClause? Bad(List<string> err, string path, string why) { err.Add($"Bad unlock clause at {path}: {why}."); return null; }

    private static UnlockClause? Clause(JsonElement e, string path, List<string> err)
    {
        if (e.ValueKind != JsonValueKind.Object) return Bad(err, path, "a clause is an object");
        var props = e.EnumerateObject().ToList();
        if (props.Count != 1) return Bad(err, path, $"a clause has exactly one key (found {props.Count})");
        var (name, v) = (props[0].Name, props[0].Value);
        string at = path + "." + name;
        switch (name)
        {
            case "always":
                return v.ValueKind == JsonValueKind.True ? new Always() : Bad(err, at, "must be true");
            case "released":
                return v.ValueKind == JsonValueKind.True ? new Released() : Bad(err, at, "must be true");
            case "stepPassed":
                return Str(v) is { } s ? new StepPassed(s) : Bad(err, at, "a step id (string) is expected");
            case "partComplete":
                return Str(v) is { } p ? new PartComplete(p) : Bad(err, at, "a part id (string) is expected");
            case "metMalfunctions":
                if (v.ValueKind != JsonValueKind.Array || v.GetArrayLength() == 0 || v.EnumerateArray().Any(x => Str(x) is null))
                    return Bad(err, at, "a non-empty array of malfunction kind names (strings) is expected");
                return new MetMalfunctions(v.EnumerateArray().Select(x => x.GetString()!).ToArray());
            case "levelHeld":
                if (v.ValueKind != JsonValueKind.Object || !v.TryGetProperty("area", out var a) || Str(a) is not { } area
                    || !v.TryGetProperty("level", out var l) || l.ValueKind != JsonValueKind.Number || !l.TryGetInt32(out int level))
                    return Bad(err, at, "{ \"area\": string, \"level\": integer } is expected");
                return new LevelHeld(area, level);
            case "proficiency":
                return Proficiency(v, at, err);
            case "allOf":
            case "anyOf":
                if (v.ValueKind != JsonValueKind.Array) return Bad(err, at, "an array of clauses is expected");
                var list = new List<UnlockClause>(); int i = 0;
                foreach (var item in v.EnumerateArray())
                {
                    var child = Clause(item, $"{at}[{i++}]", err);
                    if (child is null) return null;
                    list.Add(child);
                }
                return name == "allOf" ? new AllOf(list.ToArray()) : new AnyOf(list.ToArray());
            default:
                return Bad(err, at, $"unknown clause '{name}'");
        }
    }

    private static UnlockClause? Proficiency(JsonElement v, string at, List<string> err)
    {
        if (v.ValueKind != JsonValueKind.Object) return Bad(err, at, "{ \"skillsOf\" | \"skills\", \"atLeast\" } is expected");
        string? skillsOf = null; string[] skills = Array.Empty<string>(); ProficiencyMark? mark = null;
        foreach (var p in v.EnumerateObject())
        {
            switch (p.Name)
            {
                case "skillsOf":
                    skillsOf = Str(p.Value);
                    if (skillsOf is null) return Bad(err, at, "skillsOf must be a step id");
                    break;
                case "skills":
                    if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() == 0 || p.Value.EnumerateArray().Any(x => Str(x) is null))
                        return Bad(err, at, "skills must be a non-empty array of skill ids");
                    skills = p.Value.EnumerateArray().Select(x => x.GetString()!).ToArray();
                    break;
                case "atLeast":
                    if (p.Value.ValueKind == JsonValueKind.String && p.Value.GetString() is "ready" or "nearly") mark = new ProficiencyMark(p.Value.GetString(), null);
                    else if (p.Value.ValueKind == JsonValueKind.Number && p.Value.TryGetDouble(out double d) && d is >= 0 and <= 1) mark = new ProficiencyMark(null, d);
                    else return Bad(err, at, "atLeast must be \"ready\", \"nearly\" or a number from 0 to 1");
                    break;
                default:
                    return Bad(err, at, $"unknown key '{p.Name}'");
            }
        }
        if (mark is null) return Bad(err, at, "atLeast is required");
        if ((skillsOf is null) == (skills.Length == 0)) return Bad(err, at, "give exactly one of skillsOf and skills");
        return new ProficiencyAtLeast(skillsOf, skills, mark);
    }

    private static string? Str(JsonElement e) => e.ValueKind == JsonValueKind.String && !string.IsNullOrEmpty(e.GetString()) ? e.GetString() : null;
}

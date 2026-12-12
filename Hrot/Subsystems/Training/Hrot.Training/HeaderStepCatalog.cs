using System.Security.Cryptography;
using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// ⭐ §27 HB-3 — the step catalogue read from CONTENT: a plan step's scenario → <c>&lt;scenariosRoot&gt;/&lt;path&gt;/scenario.json</c> → its header's <c>Training</c> block →
/// the evaluation entity (<c>Training.evaluation</c> = an entity key, found by its <c>RefKey</c> in the scenario's <c>entities</c>) → that entity's
/// <c>Behavior.Params.library</c> → the macro's <c>Default/scenario.json</c> header <c>Training.indicators[].skill</c>. Read-only: it never touches the training store
/// (HB-5, §9 G-2); a file is re-read when its write time or size changes. An unreadable or malformed file is a refusal (<see cref="Resolve"/>) and the catalogue
/// answers null for it — the composite then falls back.
/// </summary>
public sealed class HeaderStepCatalog : IStepCatalog
{
    private readonly string _scenariosRoot;
    private readonly string _macrosRoot;
    private readonly Func<string, string, string?>? _stepScenario, _stepEpisode;
    private readonly object _gate = new();
    private readonly Dictionary<string, (long Ticks, long Length, object Parsed)> _cache = new(StringComparer.Ordinal);

    /// <param name="scenariosRoot">The folder holding <c>&lt;path&gt;/scenario.json</c> (the NAS <c>scenarios</c>).</param>
    /// <param name="macrosRoot">The folder a <c>macros/…</c> library path is relative to (the NAS <c>macros</c>).</param>
    /// <param name="stepScenario">(plan, step) → the step's scenario path from the plan definition; null/absent ⇒ <see cref="Step"/> answers null (the host passes the store's plan).</param>
    public HeaderStepCatalog(string scenariosRoot, string macrosRoot, Func<string, string, string?>? stepScenario = null, Func<string, string, string?>? stepEpisode = null)
    {
        _scenariosRoot = scenariosRoot;
        _macrosRoot = macrosRoot;
        _stepScenario = stepScenario;
        _stepEpisode = stepEpisode;   // ⭐ CE-4776 — (plan, step) → the step's COURSE macro path (run.episode)
    }

    /// <summary>What a resolved scenario says, with the macro's indicators.</summary>
    public sealed record Resolved(ScenarioTraining Block, MacroTraining Macro, string Title, string What, string Judge, string ContentHash);

    private sealed record ScenarioDoc(ScenarioTraining Block, string Library, string Description, string Hash);

    public StepInfo? Step(string plan, string step)
    {
        string? path = _stepScenario?.Invoke(plan, step);
        if (string.IsNullOrEmpty(path)) return _stepEpisode?.Invoke(plan, step) is { Length: > 0 } course ? EpisodeStep(plan, step, course) : null;
        var r = Resolve(path);
        if (!r.Ok) return null;
        var skills = r.Value!.Macro.Indicators.Select(i => i.Skill).Distinct(StringComparer.Ordinal).ToArray();
        return new StepInfo(plan, step, r.Value.Block.Area, r.Value.Block.Level, r.Value.Block.Kind, skills);
    }

    public ScenarioInfo? Scenario(string path)
    {
        var r = Resolve(path);
        if (!r.Ok) return null;
        var v = r.Value!;
        var ind = v.Macro.Indicators.Select(i => new IndicatorInfo(i.Id, i.Name, i.Icon, i.Unit, i.Good, i.Bad, i.Pass, i.Hud)).ToArray();
        return new ScenarioInfo(path, v.Title, v.What, "", ind, v.Block.Version, v.ContentHash);
    }

    /// <summary>The whole resolution with its refusal (the sentence names the file and the field) — what the catalogue interface cannot say.</summary>
    public Result<Resolved> Resolve(string scenarioPath)
    {
        if (!SafeRelative(scenarioPath)) return Result<Resolved>.Fail(RefusalCode.InvalidInput, $"'{scenarioPath}' is not a scenario path.");
        string file = Path.Combine(_scenariosRoot, scenarioPath.Replace('/', Path.DirectorySeparatorChar), "scenario.json");
        var sc = Cached(file, ParseScenarioFile);
        if (!sc.Ok) return Result<Resolved>.Fail(sc.Refusal!);
        var doc = sc.Value!;

        var macro = ReadMacro(doc.Library, file);
        if (!macro.Ok) return Result<Resolved>.Fail(macro.Refusal!);

        SplitDescription(doc.Description, out string what, out string judge);
        return Result<Resolved>.Success(new Resolved(doc.Block, macro.Value!, TitleOf(what), what, judge, doc.Hash));
    }

    /// <summary>⭐ CE-4776 (§43 OS-3) — the training block of the macro at <paramref name="library"/> (a path under <c>macros/</c>): an episode's per-trainee evaluation macro, whose indicators the flow reads.</summary>
    public Result<MacroTraining> Macro(string library)
    {
        // an INSTANCE names its macro with the variant segment (<c>test/tr-late-steps/Default</c>, what MemberEvaluation inserts); the header read takes the library folder
        string lib = library.Replace('\\', '/').TrimEnd('/');
        if (lib.EndsWith("/Default", StringComparison.OrdinalIgnoreCase)) lib = lib.Substring(0, lib.Length - "/Default".Length);
        return ReadMacro(lib, "(an episode's evaluation macro)");
    }

    /// <summary>⭐ CE-4776 (§43 OS-3) — an EPISODE step's info from the course macro's header <c>training</c> block (<c>scope: "episode"</c>, <c>area</c>, <c>level</c>, <c>kind</c>; design §10): null when the macro has none (the step is then "not in the catalogue").
    /// ⚠ Skills stay empty: a course's own indicators are not read yet (the member evaluation's are, at the attempt).</summary>
    private StepInfo? EpisodeStep(string plan, string step, string course)
    {
        string? file = MacroFile(course);
        if (file is null) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(file), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (TrainingBlocks.Prop(doc.RootElement, "header") is not { } h || TrainingBlocks.Prop(h, "training") is not { } t) return null;
            string area = TrainingBlocks.Prop(t, "area") is { ValueKind: JsonValueKind.String } a ? a.GetString() ?? "" : "";
            int level = TrainingBlocks.Prop(t, "level") is { ValueKind: JsonValueKind.Number } l && l.TryGetInt32(out int lv) ? lv : 0;
            string kind = TrainingBlocks.Prop(t, "kind") is { ValueKind: JsonValueKind.String } k ? k.GetString() ?? "training" : "training";
            // ⭐ CE-3566 — the skills a course trains are its per-trainee evaluation's indicators' (as a scenario step's are its evaluation library's). 🔴 They were always empty: a
            //   "skillsOf" unlock on an episode step answered "trains no skills" (only a release could open M-6 / M-9 / M-11), the recommender saw no skill, and a history attempt had no indicator
            var skills = EpisodeEvaluation(course) is { Ok: true } eval ? eval.Value!.Indicators.Select(i => i.Skill).Distinct(StringComparer.Ordinal).ToArray() : Array.Empty<string>();
            return area.Length == 0 ? null : new StepInfo(plan, step, area, level, kind, skills);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// ⭐ CE-3566 — a COURSE's per-trainee evaluation: the library its <c>MemberEvaluation</c> entity names (<c>Behavior.Params.library</c>, the macro the episode inserts per trainee —
    /// the flow reads the same macro's indicators from <c>MemberMacro</c>), read through the one macro reader. A refusal names the course file when it names no such library.
    /// </summary>
    public Result<MacroTraining> EpisodeEvaluation(string course)
    {
        string? file = MacroFile(course);
        if (file is null) return Result<MacroTraining>.Fail(RefusalCode.NotFound, $"the course '{course}' has no macro file.");
        var lib = Cached(file, ParseCourseLibrary);
        return lib.Ok ? ReadMacro(lib.Value!, file) : Result<MacroTraining>.Fail(lib.Refusal!);
    }

    private static Result<string> ParseCourseLibrary(string file, byte[] bytes)
    {
        using var doc = ParseJson(file, bytes, out var fail);
        if (doc is null) return Result<string>.Fail(fail!);
        if (TrainingBlocks.Prop(doc.RootElement, "entities") is { ValueKind: JsonValueKind.Object } entities)
            foreach (var e in entities.EnumerateObject())
                if (TrainingBlocks.Prop(e.Value, "Behavior") is { } b && TrainingBlocks.Prop(b, "Name") is { ValueKind: JsonValueKind.String } n && n.GetString() == "MemberEvaluation"
                    && LibraryOf(e.Value) is { Length: > 0 } lib)
                    return Result<string>.Success(lib);
        return Result<string>.Fail(RefusalCode.InvalidInput, $"{file}: the course names no MemberEvaluation entity with a Behavior.Params.library.");
    }

    private string? MacroFile(string macroPath)
    {
        string rel = macroPath.Replace('\\', '/').Trim('/');
        if (rel.StartsWith("macros/", StringComparison.OrdinalIgnoreCase)) rel = rel.Substring("macros/".Length);
        if (!SafeRelative(rel)) return null;
        string folder = Path.Combine(_macrosRoot, rel.Replace('/', Path.DirectorySeparatorChar));
        foreach (string f in new[] { Path.Combine(folder, "scenario.json"), Path.Combine(folder, "Default", "scenario.json"), folder + ".json" })
            if (File.Exists(f)) return f;
        return null;
    }

    /// <summary>⭐ CE-4776 (§43 OS-3) — the content reference of a COURSE macro (<c>macros/&lt;path&gt;/scenario.json</c>): its path and the hash of its file. ⚠ Defaulted: <c>TrainingVersion</c> 0 (a course macro carries no
    /// training version yet); a missing file gives an empty hash.</summary>
    public ContentRef Course(string macroPath) =>
        MacroFile(macroPath) is { } file ? new ContentRef(macroPath, 0, "sha256:" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant()) : new ContentRef(macroPath, 0, "");

    private Result<MacroTraining> ReadMacro(string library, string scenarioFile)
    {
        string rel = library.Replace('\\', '/').Trim('/');
        if (rel.StartsWith("macros/", StringComparison.OrdinalIgnoreCase)) rel = rel.Substring("macros/".Length);
        if (!SafeRelative(rel)) return Result<MacroTraining>.Fail(RefusalCode.InvalidInput, $"{scenarioFile}: the evaluation library '{library}' is not a macro path.");
        string folder = Path.Combine(_macrosRoot, rel.Replace('/', Path.DirectorySeparatorChar));
        string file = Path.Combine(folder, "Default", "scenario.json");   // a macro's default variant is a folder (the library layout)
        if (!File.Exists(file)) file = Path.Combine(folder, "Default.json");
        return Cached(file, ParseMacroFile);
    }

    private static Result<ScenarioDoc> ParseScenarioFile(string file, byte[] bytes)
    {
        using var doc = ParseJson(file, bytes, out var fail);
        if (doc is null) return Result<ScenarioDoc>.Fail(fail!);
        var root = doc.RootElement;
        var header = TrainingBlocks.Prop(root, "header");
        var block = TrainingBlocks.ParseScenario(header is { } h ? TrainingBlocks.Prop(h, "training") : null, file);
        if (!block.Ok) return Result<ScenarioDoc>.Fail(block.Refusal!);

        // the evaluation entity: Training.evaluation is an entity KEY ("@TraineeEvaluation") = the entity carrying RefKey { Value: "TraineeEvaluation" }
        string key = block.Value!.Evaluation.TrimStart('@');
        string? library = null;
        if (TrainingBlocks.Prop(root, "entities") is { ValueKind: JsonValueKind.Object } entities)
            foreach (var e in entities.EnumerateObject())
            {
                if (TrainingBlocks.Prop(e.Value, "RefKey") is not { } rk || TrainingBlocks.Prop(rk, "Value") is not { ValueKind: JsonValueKind.String } kv || kv.GetString() != key) continue;
                library = LibraryOf(e.Value);
                break;
            }
        if (library is null)
            return Result<ScenarioDoc>.Fail(RefusalCode.InvalidInput, $"{file}: training.evaluation '{block.Value.Evaluation}' names no entity with that RefKey and a Behavior.Params.library.");
        string desc = header is { } hh && TrainingBlocks.Prop(hh, "description") is { ValueKind: JsonValueKind.String } d ? d.GetString() ?? "" : "";
        return Result<ScenarioDoc>.Success(new ScenarioDoc(block.Value, library, desc, "sha256:" + Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));
    }

    private static string? LibraryOf(JsonElement entity)
    {
        if (TrainingBlocks.Prop(entity, "Behavior") is not { } b || TrainingBlocks.Prop(b, "Params") is not { } p) return null;
        if (p.ValueKind == JsonValueKind.String)   // params may be stored as a JSON string
        {
            try { using var inner = JsonDocument.Parse(p.GetString() ?? ""); return TrainingBlocks.Prop(inner.RootElement, "library") is { ValueKind: JsonValueKind.String } s ? s.GetString() : null; }
            catch (JsonException) { return null; }
        }
        return TrainingBlocks.Prop(p, "library") is { ValueKind: JsonValueKind.String } l ? l.GetString() : null;
    }

    private static Result<MacroTraining> ParseMacroFile(string file, byte[] bytes) => TrainingBlocks.ParseMacroDocument(file, bytes);   // ⭐ CE-4754 — the ONE macro-file reader (the HUD's marks read it too)

    private static JsonDocument? ParseJson(string file, byte[] bytes, out Refusal? fail)
    {
        fail = null;
        try { return JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }); }
        catch (JsonException ex) { fail = new Refusal(RefusalCode.InvalidInput, $"{file}: not valid JSON ({ex.Message})."); return null; }
    }

    /// <summary>Reads and parses a file once per (write time, size); a changed file is re-read (HB-3).</summary>
    private Result<T> Cached<T>(string file, Func<string, byte[], Result<T>> parse)
    {
        FileInfo fi;
        try { fi = new FileInfo(file); if (!fi.Exists) return Result<T>.Fail(RefusalCode.NotFound, $"{file}: not found."); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Result<T>.Fail(RefusalCode.Unavailable, $"{file}: {ex.Message}"); }
        lock (_gate)
        {
            if (_cache.TryGetValue(file, out var c) && c.Ticks == fi.LastWriteTimeUtc.Ticks && c.Length == fi.Length) return (Result<T>)c.Parsed;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(file); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Result<T>.Fail(RefusalCode.Unavailable, $"{file}: {ex.Message}"); }
            var r = parse(file, bytes);
            _cache[file] = (fi.LastWriteTimeUtc.Ticks, fi.Length, r);
            return r;
        }
    }

    private static bool SafeRelative(string p)
    {
        if (string.IsNullOrWhiteSpace(p) || p.Contains('\\') || p.Contains(':') || p.Contains('\0') || p.StartsWith('/')) return false;
        foreach (string seg in p.Split('/')) if (seg.Length == 0 || seg == "." || seg == "..") return false;
        return true;
    }

    /// <summary>"What: … · Judge: …" (the scenario description convention) → the two parts; a description without the markers is all <c>what</c>.</summary>
    private static void SplitDescription(string d, out string what, out string judge)
    {
        what = d.Trim(); judge = "";
        int j = d.IndexOf("Judge:", StringComparison.Ordinal);
        if (j >= 0) { judge = d.Substring(j + "Judge:".Length).Trim(); what = d.Substring(0, j).Trim().TrimEnd('·').Trim(); }
        if (what.StartsWith("What:", StringComparison.Ordinal)) what = what.Substring("What:".Length).Trim();
    }

    private static string TitleOf(string what)
    {
        int end = what.Length;
        foreach (string stop in new[] { ". ", "; ", " - " }) { int i = what.IndexOf(stop, StringComparison.Ordinal); if (i > 0 && i < end) end = i; }
        string t = what.Substring(0, end).Trim().TrimEnd('.');
        return t.Length > 80 ? t.Substring(0, 80).TrimEnd() + "…" : t;
    }
}

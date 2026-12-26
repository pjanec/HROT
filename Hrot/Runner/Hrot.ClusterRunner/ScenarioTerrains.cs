using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

namespace Hrot.ClusterRunner;

/// <summary>
/// ⭐ <c>CE-3881</c> (zones handoff ②; docs/DESIGN_Scenario_Regression.md §3 "generate-if-missing") — before a verify run, a scenario whose terrain's INPUT SET is
/// missing (<c>assets/terrain-input/&lt;terrain&gt;/manifest.json</c>) and whose terrain has a committed RECIPE (<c>assets/terrain-input/&lt;terrain&gt;.synth.json</c>:
/// <c>{"preset": "opensea", "args": ["--sparse"]}</c>) gets it generated, deterministically, through the ONE preset list (<see cref="Hrot.Tools.TerrainSynth.SynthPresets"/>).
/// The run's first use then imports it (R-5079: an import is not limited; CE-3876: it counts as progress). ⛔ The generated set is never committed (<c>.gitignore</c>
/// ignores <c>assets/terrain-input/*</c> but the whitelisted sets and the recipes). Generated into a temporary folder and moved into place under a lock, so parallel
/// suites (JOBS) and a child after its parent never see half a set.
/// </summary>
public static class ScenarioTerrains
{
    public const string RecipeSuffix = ".synth.json";
    public delegate IReadOnlyList<string> Writer(string preset, string dir, IReadOnlyList<string> args, TextWriter log);

    /// <summary>For every scenario named, its terrain made present when a recipe says how. Returns the problems (a scenario's run then fails on its own load, as before).</summary>
    public static IReadOnlyList<string> EnsureGenerated(IEnumerable<string> scenarios, TextWriter log)
    {
        var problems = new List<string>();
        var root = Hrot.ScenarioEditor.Services.CuratedScenarios.TryFindSourceScenariosDirectory();
        if (root is null) return problems;
        string inputRoot = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(root.TrimEnd('/', '\\')))!, "assets", Hrot.Terrain.Import.SourceImport.InputDirectoryName);
        var folders = Fdp.Toolkit.Orchestration.ScenarioFolderIndex.Enumerate(root);
        foreach (var terrain in scenarios.Select(s => TerrainOf(folders, s)).Where(t => t != null).Distinct(StringComparer.Ordinal))
        {
            var (_, problem) = EnsureOne(terrain!, inputRoot, Hrot.Tools.TerrainSynth.SynthPresets.Write, log);
            if (problem != null) problems.Add(problem);
        }
        return problems;
    }

    private static string? TerrainOf(IReadOnlyList<Fdp.Toolkit.Orchestration.ScenarioFolder> folders, string scenario)
    {
        var f = folders.FirstOrDefault(x => string.Equals(x.Name, scenario, StringComparison.Ordinal));
        string? path = f.Directory is null ? null : Path.Combine(f.Directory, "scenario.json");
        if (path is null || !File.Exists(path)) return null;
        return TerrainNameOf(File.ReadAllText(path));
    }

    /// <summary>The terrain a <c>scenario.json</c> names: its header's <c>terrainName</c> (⚠ a top-level read found none in every real scenario, so nothing was ever generated).</summary>
    public static string? TerrainNameOf(string scenarioJson)
    {
        try { return JsonNode.Parse(scenarioJson)?["header"]?["terrainName"]?.GetValue<string>(); }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or IOException) { return null; }
    }

    /// <summary>present (the set is there) · no-recipe (nothing to do) · generated · or a problem.</summary>
    public static (string Status, string? Problem) EnsureOne(string terrain, string inputRoot, Writer write, TextWriter log)
    {
        string set = Path.Combine(inputRoot, terrain), recipePath = Path.Combine(inputRoot, terrain + RecipeSuffix);
        if (File.Exists(Path.Combine(set, "manifest.json"))) return ("present", null);
        if (!File.Exists(recipePath)) return ("no-recipe", null);
        JsonObject recipe;
        try { recipe = JsonNode.Parse(File.ReadAllText(recipePath)) as JsonObject ?? throw new System.Text.Json.JsonException("not an object"); }
        catch (System.Text.Json.JsonException e) { return ("problem", $"{recipePath}: {e.Message}"); }
        string? preset = recipe["preset"] is JsonValue pv && pv.TryGetValue<string>(out var ps) ? ps : null;
        var args = recipe["args"] is JsonArray a ? a.Select(x => x?.ToString() ?? "").ToList() : new List<string>();
        foreach (var (k, _) in recipe) if (k is not ("$doc" or "preset" or "args")) return ("problem", $"{recipePath}: unknown key '{k}'");
        if (string.IsNullOrEmpty(preset)) return ("problem", $"{recipePath}: preset is required");

        Directory.CreateDirectory(inputRoot);
        using var gate = Lock(Path.Combine(inputRoot, "." + terrain + ".generate.lock"));
        if (File.Exists(Path.Combine(set, "manifest.json"))) return ("present", null);   // another suite generated it while this one waited
        string temp = set + ".generating-" + Environment.ProcessId;
        if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        var w = System.Diagnostics.Stopwatch.StartNew();
        log.WriteLine($"[Verify] terrain '{terrain}' is not generated — hrot-terrain-synth --preset {preset} {string.Join(" ", args)} (recipe {recipePath})");
        var problems = write(preset, temp, args, log);
        if (problems.Count > 0 || !File.Exists(Path.Combine(temp, "manifest.json")))
        {
            try { Directory.Delete(temp, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            return ("problem", $"terrain '{terrain}': the preset '{preset}' did not write an input set ({(problems.Count > 0 ? string.Join("; ", problems) : "no manifest.json")})");
        }
        if (Directory.Exists(set)) Directory.Delete(set, recursive: true);   // a half set from a killed run (no manifest)
        Directory.Move(temp, set);
        log.WriteLine($"[Verify] terrain '{terrain}' generated in {w.Elapsed.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} s → {set} (imported on first use)");
        return ("generated", null);
    }

    private static FileStream Lock(string path)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try { return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); }
            catch (IOException) when (waited.Elapsed < TimeSpan.FromMinutes(30)) { System.Threading.Thread.Sleep(500); }
        }
    }
}

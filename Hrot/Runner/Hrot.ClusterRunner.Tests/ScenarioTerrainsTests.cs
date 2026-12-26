using System;
using System.Collections.Generic;
using System.IO;
using Hrot.ClusterRunner;
using Xunit;

namespace Hrot.ClusterRunner.Tests;

/// <summary>
/// ⭐ <c>CE-3881</c> (zones handoff ②; docs/DESIGN_Scenario_Regression.md §3) — a verify run generates a scenario's terrain input set when it is MISSING and a committed
/// recipe (<c>&lt;terrain&gt;.synth.json</c>) names a designed preset: once, into place whole, never over a set that is there; a terrain with no recipe is left to its load, as before.
/// </summary>
public sealed class ScenarioTerrainsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ce3881-" + Guid.NewGuid().ToString("N"));
    private readonly StringWriter _log = new();
    private int _writes;

    public void Dispose() { try { Directory.Delete(_root, recursive: true); } catch (IOException) { } }

    private IReadOnlyList<string> Fake(string preset, string dir, IReadOnlyList<string> args, TextWriter log)
    {
        _writes++;
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "manifest.json"), $"{{\"preset\":\"{preset}\",\"args\":\"{string.Join(" ", args)}\"}}");
        return Array.Empty<string>();
    }

    private void Recipe(string terrain, string json) { Directory.CreateDirectory(_root); File.WriteAllText(Path.Combine(_root, terrain + ScenarioTerrains.RecipeSuffix), json); }

    /// <summary>🔴 Red-proof: the "present" check removed ⇒ the second call writes again (2 writes).</summary>
    [Fact]
    public void CE3881_AMissingSetWithARecipe_IsGeneratedOnce_IntoPlace_WithTheRecipesPresetAndArgs()
    {
        Recipe("big-sea", """{"$doc":"40 km","preset":"opensea","args":["--sparse"]}""");
        Assert.Equal(("generated", (string?)null), ScenarioTerrains.EnsureOne("big-sea", _root, Fake, _log));
        Assert.Equal("""{"preset":"opensea","args":"--sparse"}""", File.ReadAllText(Path.Combine(_root, "big-sea", "manifest.json")));
        Assert.Empty(Directory.GetDirectories(_root, "big-sea.generating-*"));   // moved into place, no temporary left
        Assert.Equal(("present", (string?)null), ScenarioTerrains.EnsureOne("big-sea", _root, Fake, _log));
        Assert.Equal(1, _writes);
    }

    /// <summary>🔴 Red-proof: the recipe check removed ⇒ a terrain without one throws / writes.</summary>
    [Fact]
    public void CE3881_NoRecipe_OrASetThatIsThere_IsLeftAlone_AndABadRecipeOrAFailedPresetIsNamed()
    {
        Assert.Equal("no-recipe", ScenarioTerrains.EnsureOne("berlin", _root, Fake, _log).Status);
        Directory.CreateDirectory(Path.Combine(_root, "coast"));
        File.WriteAllText(Path.Combine(_root, "coast", "manifest.json"), "{}");
        Recipe("coast", """{"preset":"coast"}""");
        Assert.Equal("present", ScenarioTerrains.EnsureOne("coast", _root, Fake, _log).Status);
        Assert.Equal(0, _writes);

        Recipe("bad", """{"preset":"x","seed":3}""");
        Assert.Contains("unknown key 'seed'", ScenarioTerrains.EnsureOne("bad", _root, Fake, _log).Problem);
        Recipe("failing", """{"preset":"nope"}""");
        var (status, problem) = ScenarioTerrains.EnsureOne("failing", _root, (p, d, a, l) => new[] { "boom" }, _log);
        Assert.Equal("problem", status);
        Assert.Contains("boom", problem);
        Assert.False(Directory.Exists(Path.Combine(_root, "failing")));
        Assert.Empty(Directory.GetDirectories(_root, "failing.generating-*"));
    }

    /// <summary>🔴 Red-proof: the terrain read from the top level of the file ⇒ null.</summary>
    [Fact]
    public void CE3881_TheTerrain_IsReadFromTheScenariosHeader()
    {
        var real = Directory.GetParent(AppContext.BaseDirectory)!;
        while (!File.Exists(Path.Combine(real.FullName, "scenarios", "demos", "sparse", "sp-big-land-town-to-town", "scenario.json"))) real = real.Parent!;
        Assert.Equal("bigland", ScenarioTerrains.TerrainNameOf(File.ReadAllText(Path.Combine(real.FullName, "scenarios", "demos", "sparse", "sp-big-land-town-to-town", "scenario.json"))));
        Assert.Null(ScenarioTerrains.TerrainNameOf("{}"));
    }

    /// <summary>⭐ The REAL preset list: a recipe naming the smallest designed preset writes a whole input set (what the run then imports on first use).
    /// 🔴 Red-proof: <c>SynthPresets.Write</c>'s <c>sparse-sea-tiny</c> arm removed ⇒ "not a designed preset".</summary>
    [Fact]
    public void CE3881_ARecipe_GeneratesThroughTheOnePresetList()
    {
        Recipe("tiny", """{"preset":"sparse-sea-tiny"}""");
        Assert.Equal(("generated", (string?)null), ScenarioTerrains.EnsureOne("tiny", _root, Hrot.Tools.TerrainSynth.SynthPresets.Write, _log));
        Assert.True(File.Exists(Path.Combine(_root, "tiny", "manifest.json")));
        Assert.True(Hrot.Tools.TerrainSynth.SynthPresets.IsDesigned("opensea"));
        Assert.False(Hrot.Tools.TerrainSynth.SynthPresets.IsDesigned("full"));   // a profile preset, not a designed layout
    }
}

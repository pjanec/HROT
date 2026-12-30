using Fdp.Core;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Weather;
using Hrot.UI.Common.Weather;
using Xunit;

namespace Hrot.Presentation.Tests.Weather;

/// <summary>⭐ <c>CE-18107</c> (📄 docs/designs/weather/DESIGN_Weather_Presets_And_Sea.md §6) — the presets cover EVERYTHING, are one edit, are never re-applied, and the combo names what the values state.</summary>
public sealed class WeatherPresetTests
{
    private sealed class Steps : IEditStepRecorder
    {
        public int Begins, Ends;
        public void Begin(EntityRepository repo, string label) => Begins++;
        public void End(EntityRepository repo) => Ends++;
        public void Cancel(EntityRepository repo) { }
    }

    private static (EntityRepository World, Entity Env) World()
    {
        var w = new EntityRepository();
        w.RegisterComponent<WeatherConditions>();
        var env = w.CreateEntity();
        w.AddComponent(env, WeatherConditions.Standard);
        return (w, env);
    }

    private static Fdp.Presentation.Forms.FormField PresetRow()
    {
        foreach (var f in Hrot.Presentation.Forms.HrotForms.Scenario.Fields) if (f.Label == "Preset") return f;
        throw new Xunit.Sdk.XunitException("no Preset row");
    }

    /// <summary>🔴 Red-proof (compiles): <c>Build</c> leaving the sea out ⇒ the wave assert red; <c>Match</c> skipping the wave fields (SameWeatherAs) ⇒ the edited-wave assert red.</summary>
    [Fact]
    public void CE18107_EveryPreset_WritesTheWholeWeather_AndTheComboNamesIt()
    {
        var (w, env) = World();
        using var _ = w;
        var row = PresetRow();
        for (int i = 0; i < WeatherPresets.All.Length; i++)
        {
            var p = WeatherPresets.All[i];
            Assert.Null(row.Apply!(w, env, i, null));
            var got = w.GetComponentRO<WeatherConditions>(env);
            Assert.Equal((p.WaveHeightM, p.WavePeriodS, p.WaveFromDeg), (got.WaveHeightM, got.WavePeriodS, got.WaveFromDeg));
            Assert.Equal((p.Winds.Length, p.Clouds.Length, p.TemperatureC, p.PressureHpa), ((int)got.WindCount, (int)got.CloudCount, got.GroundTemperatureC, got.SeaLevelPressureHpa));
            Assert.Equal(6.5f, got.LapseRateKPerKm);
            Assert.True(got.SameWeatherAs(WeatherPresets.Build(p)), p.Name);
            Assert.Equal(i, (int)row.ReadNumber!(w, env));
        }
    }

    /// <summary>🔴 Red-proof (compiles): the preset row writing without <c>EditSteps.Run</c> ⇒ no step ⇒ red.</summary>
    [Fact]
    public void CE18107_APreset_IsOneEditStep_AndAnEditAfterItStays_ReadingCustom()
    {
        var (w, env) = World();
        using var _ = w;
        var steps = new Steps();
        EditSteps.Install(w, steps);
        var row = PresetRow();
        row.Apply!(w, env, 3, null);
        Assert.Equal((1, 1), (steps.Begins, steps.Ends));

        var c = w.GetComponentRO<WeatherConditions>(env);
        c.WaveHeightM = 1.8f;                       // the author types a wave height
        Assert.True(WeatherEdit.Set(w, env, c));
        Assert.Equal(1.8f, w.GetComponentRO<WeatherConditions>(env).WaveHeightM);   // never re-applied (WX-2)
        Assert.Equal("Custom", row.Choices![(int)row.ReadNumber!(w, env)]);
        EditSteps.Uninstall(w);
    }

    /// <summary>⭐ A change of the SEA alone is a change of weather: it starts now (CE-4662, TD-8). 🔴 Red-proof: the wave fields out of <c>SameWeatherAs</c> ⇒ equal ⇒ red.</summary>
    [Fact]
    public void CE18107_TheSeaAlone_IsADifferentWeather()
    {
        var a = WeatherConditions.Standard;
        var b = a;
        b.WaveHeightM = 2f;
        Assert.False(a.SameWeatherAs(b));
    }
}

using System;
using Fdp.Core;
using Fdp.Toolkit.Weather;

namespace Hrot.UI.Common.Weather;

/// <summary>
/// ⭐⭐⭐ <c>CE-18107</c> (📄 docs/designs/weather/DESIGN_Weather_Presets_And_Sea.md, WX-1 / WX-5 / WX-6) — <b>the named weather
/// presets of the Scenario form's <i>Global weather</i> section</b>.
///
/// <para>🔒 User, <c>2026-12-28</c>: <i>"what we are missing is also some weather presets picker, UI only, to set various
/// predefined weather conditions"</i> · <i>"weather preset should cover everything"</i> · <i>"plain words are fine"</i>.</para>
///
/// <para>⭐⭐ <b>A preset writes the WHOLE <see cref="WeatherConditions"/></b> — the scalars, the SEA, the wind levels and the
/// cloud layers — through the one writer the layer editor already uses (<see cref="WeatherEdit.Set"/>), so a preset cannot
/// drift from hand editing (WX-1). ⭐ <b>It is applied once and never re-applied</b>: every row stays an ordinary editable row
/// afterwards, and the combo only labels what was last picked (WX-2).</para>
///
/// <para>⭐ <b>The list is DATA</b> (WX-5): one table, no code per preset, so re-cutting or renaming it is a one-file edit.
/// The names are plain words rather than Beaufort numbers (WX-6, D-4) — a person says "make it a gale"; the Beaufort figures
/// are the VALUES below.</para>
///
/// <para>⚠ NOT a hot path: a preset is applied on a user action, so the per-apply copy is deliberate.</para>
/// </summary>
public static class WeatherPresets
{
    /// <summary>One wind level of a preset: altitude (m), the direction it comes FROM (deg), speed and gust (m/s).</summary>
    public readonly record struct WindLevel(float AltitudeM, float FromDeg, float SpeedMps, float GustMps);

    /// <summary>One cloud layer of a preset: base and thickness (m), cover in octas, and the kind.</summary>
    public readonly record struct CloudLayer(float BaseM, float ThicknessM, byte Octas, CloudKind Kind);

    /// <summary>
    /// A named weather. ⭐ Everything a scenario's weather holds, so <see cref="Build"/> can fill the component whole —
    /// that is what "covers everything" means (WX-1).
    /// </summary>
    public readonly record struct Preset(
        string Name,
        float TemperatureC,
        float PressureHpa,
        float Humidity,
        float VisibilityM,
        PrecipitationKind Precipitation,
        float PrecipitationMmPerHour,
        float FogTopM,
        float FogVisibilityM,
        float WaveHeightM,
        float WavePeriodS,
        float WaveFromDeg,
        WindLevel[] Winds,
        CloudLayer[] Clouds);

    private const float Clear = 20000f;

    /// <summary>
    /// ⭐⭐ The presets, in the order the combo offers them. ⭐ Read this table as the specification: each row is one
    /// weather a person can ask for, and the sea, the wind and the sky in a row are meant to agree with each other —
    /// that is the whole reason a preset beats three raw wave boxes.
    /// </summary>
    public static readonly Preset[] All =
    {
        new("Calm", 18f, 1020f, 0.55f, Clear, PrecipitationKind.None, 0f, 0f, 200f,
            0.1f, 2.0f, 0f,
            new[] { new WindLevel(0f, 0f, 0.5f, 1.0f) },
            Array.Empty<CloudLayer>()),

        new("Light airs", 17f, 1018f, 0.60f, Clear, PrecipitationKind.None, 0f, 0f, 200f,
            0.3f, 3.0f, 200f,
            new[] { new WindLevel(0f, 200f, 2.5f, 3.5f), new WindLevel(1000f, 210f, 5.0f, 6.0f) },
            new[] { new CloudLayer(1800f, 300f, 2, CloudKind.Cumulus) }),

        new("Fresh breeze", 14.5f, 1013.25f, 0.60f, 15000f, PrecipitationKind.None, 0f, 0f, 200f,
            1.25f, 6.0f, 215f,
            new[] { new WindLevel(0f, 215f, 8.0f, 11.0f), new WindLevel(500f, 220f, 12.0f, 16.0f) },
            new[] { new CloudLayer(1200f, 500f, 4, CloudKind.Cumulus) }),

        new("Gale", 11f, 1000f, 0.80f, 8000f, PrecipitationKind.Rain, 3.0f, 0f, 200f,
            5.5f, 9.0f, 240f,
            new[] { new WindLevel(0f, 240f, 19.0f, 26.0f), new WindLevel(600f, 245f, 24.0f, 32.0f) },
            new[] { new CloudLayer(600f, 1500f, 6, CloudKind.Stratocumulus) }),

        new("Storm", 9f, 985f, 0.90f, 3000f, PrecipitationKind.Rain, 12.0f, 0f, 200f,
            9.0f, 12.0f, 250f,
            new[] { new WindLevel(0f, 250f, 26.0f, 36.0f), new WindLevel(600f, 255f, 32.0f, 44.0f) },
            new[] { new CloudLayer(300f, 3000f, 8, CloudKind.Cumulonimbus) }),

        // ⚠ Fog and Overcast rain vary VISIBILITY rather than the sea (D-4): their seas are deliberately modest.
        new("Fog", 8f, 1016f, 0.98f, 200f, PrecipitationKind.None, 0f, 120f, 150f,
            0.2f, 3.0f, 0f,
            new[] { new WindLevel(0f, 0f, 1.0f, 1.5f) },
            new[] { new CloudLayer(150f, 400f, 8, CloudKind.Stratus) }),

        new("Overcast rain", 12f, 1006f, 0.88f, 6000f, PrecipitationKind.Rain, 4.0f, 0f, 200f,
            1.0f, 5.0f, 190f,
            new[] { new WindLevel(0f, 190f, 7.0f, 10.0f) },
            new[] { new CloudLayer(700f, 1800f, 8, CloudKind.Stratus) }),
    };

    private static readonly WeatherConditions[] Built = Array.ConvertAll(All, static p => Build(p));

    /// <summary>⭐ The index of the preset <paramref name="weather"/> states, or −1 (the combo reads <i>Custom</i>). 0 B: the presets are built once.</summary>
    public static int Match(in WeatherConditions weather)
    {
        for (int i = 0; i < Built.Length; i++)
            if (weather.SameWeatherAs(Built[i])) return i;
        return -1;
    }

    /// <summary>The preset names, for the combo (built once).</summary>
    public static readonly string[] Names = Array.ConvertAll(All, p => p.Name);

    /// <summary>
    /// ⭐ The whole <see cref="WeatherConditions"/> <paramref name="preset"/> states. ⚠ <c>Since</c> is left at default:
    /// <see cref="WeatherEdit.Set"/> restamps it from the previous weather (CE-4662), so a preset never rewrites the clock.
    /// </summary>
    public static unsafe WeatherConditions Build(in Preset preset)
    {
        var w = default(WeatherConditions);
        w.GroundTemperatureC = preset.TemperatureC;
        w.LapseRateKPerKm = 6.5f;   // the standard atmosphere's (the built-in weather's): a preset states a sky, not a lapse
        w.SeaLevelPressureHpa = preset.PressureHpa;
        w.RelativeHumidity = preset.Humidity;
        w.VisibilityM = preset.VisibilityM;
        w.Precipitation = (byte)preset.Precipitation;
        w.PrecipitationMmPerHour = preset.PrecipitationMmPerHour;
        w.FogTopM = preset.FogTopM;
        w.FogVisibilityM = preset.FogVisibilityM;

        // ⭐ the sea — the half that had no UI at all before this row
        w.WaveHeightM = preset.WaveHeightM;
        w.WavePeriodS = preset.WavePeriodS;
        w.WaveFromDeg = preset.WaveFromDeg;

        int winds = Math.Min(preset.Winds.Length, WeatherConditions.MaxWindLevels);
        w.WindCount = (byte)winds;
        for (int i = 0; i < winds; i++)
        {
            w.WindAltitudeM[i] = preset.Winds[i].AltitudeM;
            w.WindFromDeg[i] = preset.Winds[i].FromDeg;
            w.WindSpeedMps[i] = preset.Winds[i].SpeedMps;
            w.WindGustMps[i] = preset.Winds[i].GustMps;
        }

        int clouds = Math.Min(preset.Clouds.Length, WeatherConditions.MaxCloudLayers);
        w.CloudCount = (byte)clouds;
        for (int i = 0; i < clouds; i++)
        {
            w.CloudBaseM[i] = preset.Clouds[i].BaseM;
            w.CloudThicknessM[i] = preset.Clouds[i].ThicknessM;
            w.CloudOctas[i] = preset.Clouds[i].Octas;
            w.CloudKind[i] = (byte)preset.Clouds[i].Kind;
        }
        return w;
    }

    /// <summary>
    /// ⭐ Applies preset <paramref name="index"/> to <paramref name="e"/>'s weather, as ONE edit through
    /// <see cref="WeatherEdit.Set"/>. False when the index is out of range or the entity has no weather.
    /// </summary>
    public static bool Apply(EntityRepository world, Entity e, int index)
    {
        if (index < 0 || index >= All.Length) return false;
        return WeatherEdit.Set(world, e, Build(All[index]));
    }
}

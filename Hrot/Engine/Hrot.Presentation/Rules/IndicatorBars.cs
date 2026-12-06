using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Hrot.Training;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Rules;

/// <summary>
/// ⭐ CE-4754 (trainee design §17.4, §19 T5 / T8, §19a SS-2) — one indicator's display marks, from the scenario's evaluation MACRO (<see cref="MacroIndicator"/>):
/// its icon, its unit and where GOOD and BAD sit. ⛔ Not on the wire: every node reads the macro the expander read.
/// </summary>
public sealed record IndicatorMark(string Id, string Name, string Icon, string Unit, float Good, float Bad, bool Hud);

/// <summary>One HUD indicator bar, as data (§19 T5): ICON · name · a fill toward GOOD in the ramp colour · the value.</summary>
public readonly record struct IndicatorBar(string Glyph, uint IconRgb, float Fill, uint BarRgb, string ValueText);

/// <summary>
/// ⭐⭐ CE-4754 — THE bar rule (§17.4, mockup T8), shared by the HUD (T5) and the station screens (T2 / T6 / T7): the fill runs from the BAD mark (0) to the GOOD mark (1),
/// whichever way round they are; the colour is a continuous ramp green (good) → orange (the midpoint) → red (bad). Pure, allocation-free except the value text.
/// </summary>
public static class IndicatorBars
{
    /// <summary>The mockup's colours (scripts/mockup_kit.py C.GREEN / C.ORANGE / C.RED).</summary>
    public const uint Green = 0x5BD06A, Orange = 0xF29B38, Red = 0xE65555;

    /// <summary>How far <paramref name="value"/> is from BAD toward GOOD, 0..1. GOOD == BAD ⇒ 1 at or past it, else 0.</summary>
    public static float Fill(float value, float good, float bad)
    {
        if (float.IsNaN(value)) return 0f;
        if (good == bad) return (good >= 0f ? value >= good : value <= good) ? 1f : 0f;
        return Math.Clamp((value - bad) / (good - bad), 0f, 1f);
    }

    /// <summary>The ramp colour (0xRRGGBB) at <paramref name="fill"/> (1 = at GOOD): green → orange → red — the mockup's <c>ramp(1 − fill)</c>.</summary>
    public static uint Ramp(float fill)
    {
        float t = 1f - Math.Clamp(fill, 0f, 1f);
        return t < 0.5f ? Mix(Green, Orange, t * 2f) : Mix(Orange, Red, (t - 0.5f) * 2f);
    }

    private static uint Mix(uint a, uint b, float k)
    {
        static uint C(uint x, int s) => (x >> s) & 0xFF;
        uint M(int s) => (uint)Math.Round(C(a, s) + ((float)C(b, s) - C(a, s)) * k) & 0xFF;
        return (M(16) << 16) | (M(8) << 8) | M(0);
    }

    /// <summary>The value in the indicator's unit, culture-invariant (R-4221): <c>ratio</c> as a percentage, <c>s</c> as m:ss, else the number and its unit.</summary>
    public static string ValueText(float value, string unit) => unit switch
    {
        "ratio" => (Math.Clamp(value, 0f, 1f) * 100f).ToString("0", CultureInfo.InvariantCulture) + " %",
        "s" => Clock(value),
        "" => value.ToString("0.##", CultureInfo.InvariantCulture),
        _ => value.ToString("0.##", CultureInfo.InvariantCulture) + " " + unit,
    };

    private static string Clock(float seconds)
    {
        int s = (int)MathF.Round(MathF.Max(0f, seconds));
        return (s / 60).ToString(CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>The bar of a measure whose value is <paramref name="value"/>, by its <paramref name="mark"/>.</summary>
    public static IndicatorBar Of(IndicatorMark mark, float value)
    {
        float fill = Fill(value, mark.Good, mark.Bad);
        return new IndicatorBar(IndicatorIcons.Glyph(mark.Icon), IndicatorIcons.Rgb(mark.Icon), fill, Ramp(fill), ValueText(value, mark.Unit));
    }
}

/// <summary>
/// ⭐ CE-4754 (§19 T-23, R-4139) — an indicator's icon by its FontAwesome NAME (as the macro writes it): the glyph and the colour of its meaning. One table for the
/// HUD and the screens; an unknown name ⇒ a neutral dot.
/// </summary>
public static class IndicatorIcons
{
    private static readonly Dictionary<string, (string Glyph, uint Rgb)> Table = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hand"] = (Fa.Hand, 0x3EC6B0),                // steadiness — teal
        ["arrows-to-dot"] = (Fa.ArrowsToDot, 0x5AA9FF),// group size — blue
        ["bullseye"] = (Fa.Bullseye, 0xE65555),        // score — red
        ["circle-dot"] = (Fa.CircleDot, 0x5BD06A),     // hits — green
        ["stopwatch"] = (Fa.Stopwatch, 0xF2C033),      // a time — amber
        ["compass"] = (Fa.Compass, 0xB07CF0),          // miss bias — violet
        ["heart-pulse"] = (Fa.HeartPulse, 0xE8A0C8),   // heart rate — pink
        ["location-dot"] = (Fa.LocationDot, 0x5AA9FF), // a place reached — blue
        // ⭐ the skill-area icons of the trainee station (training/areas.json `icon`) — ONE table with the indicators
        ["person-rifle"] = (Fa.PersonRifle, 0xE65555), // marksmanship — red
        ["binoculars"] = (Fa.Binoculars, 0x3EC6B0),    // observation — teal
        ["video"] = (Fa.Video, 0x5AA9FF),              // drone operation — blue
        ["battery"] = (Fa.BatteryFull, 0x5BD06A),      // ⭐ CE-2512 — a drone's battery margin — green (mockup drone-training D1 / D3)
        ["signal"] = (Fa.Signal, 0x3EC6B0),            // ⭐ CE-2512 — link losses — teal
        ["plane-arrival"] = (Fa.PlaneArrival, 0xB07CF0), // ⭐ CE-2512 — landing accuracy — violet
        ["route"] = (Fa.Route, 0xF29B38),              // navigation — orange
        // ⭐ trainee §19a.3 RP-6 — the kinds of a station's rack replicas (binoculars above): the T1 rack list and the T4 weapon line
        ["rifle"] = (Fa.PersonRifle, 0xE65555),        // a rifle replica — red
        ["pistol"] = (Fa.Gun, 0xF29B38),               // a pistol replica — orange
        ["rangefinder"] = (Fa.RulerHorizontal, 0x5AA9FF), // a rangefinder replica — blue
    };

    /// <summary>The glyphs the HUD's icon font must bake.</summary>
    public static IEnumerable<string> Glyphs { get { foreach (var v in Table.Values) yield return v.Glyph; } }

    public static string Glyph(string name) => Table.TryGetValue(name ?? "", out var v) ? v.Glyph : Fa.CircleDot;
    public static uint Rgb(string name) => Table.TryGetValue(name ?? "", out var v) ? v.Rgb : 0xA0A0AA;
}

/// <summary>
/// ⭐⭐ CE-4754 (§19a SS-2) — which measure is which INDICATOR, on any node: the measure's <see cref="MacroOrigin"/> names its macro instance and its key in the macro file;
/// the instance's <see cref="MacroInstance.Macro"/> is read through the world's <see cref="IMacroLibrary"/> (the file the expander read) and parsed by THE reader
/// (<see cref="TrainingBlocks.ParseMacroDocument"/>); the indicator whose objective key maps to that local id is the mark. The SAME chain the station flow uses
/// (<c>TrainingFlow.ReadIndicators</c>). Cached per world: a macro is read once, a measure looked up once; steady state is dictionary reads.
/// </summary>
public sealed class IndicatorMarks
{
    private static readonly ConditionalWeakTable<EntityRepository, IndicatorMarks> PerWorld = new();
    private readonly Dictionary<string, Dictionary<Guid, IndicatorMark>?> _byMacro = new(StringComparer.Ordinal);
    private readonly Dictionary<Entity, IndicatorMark?> _byMeasure = new();   // by the entity (index + generation): a later load's reused network ids never read a stale mark

    /// <summary>⭐ CE-4817 — a rail's way to say which measure is which indicator without a macro library on the world (the cache the lookup reads first).</summary>
    internal void Seed(Entity measure, IndicatorMark mark) => _byMeasure[measure] = mark;

    public static IndicatorMarks Of(EntityRepository world) => PerWorld.GetValue(world, _ => new IndicatorMarks());

    /// <summary>The mark of the measure <paramref name="measure"/>, or null when it is no indicator of a training macro.</summary>
    public IndicatorMark? For(EntityRepository w, Entity measure)
    {
        if (_byMeasure.TryGetValue(measure, out var known)) return known;
        var mark = Resolve(w, measure);
        _byMeasure[measure] = mark;
        return mark;
    }

    private IndicatorMark? Resolve(EntityRepository w, Entity measure)
    {
        if (!w.IsComponentTypeRegistered<MacroOrigin>() || !w.HasComponent<MacroOrigin>(measure)) return null;
        var origin = w.GetComponentRO<MacroOrigin>(measure);
        if (!origin.Instance.TryResolve(w, out var instance) || !w.HasManagedComponent<MacroInstance>(instance)) return null;
        string macro = ((Fdp.ModuleHost.Abstractions.ISimulationView)w).GetManagedComponentRO<MacroInstance>(instance).Macro;
        if (!_byMacro.TryGetValue(macro, out var map)) _byMacro[macro] = map = Read(w, macro);
        return map is not null && map.TryGetValue(origin.Local, out var m) ? m : null;
    }

    private static Dictionary<Guid, IndicatorMark>? Read(EntityRepository w, string macro)
    {
        if (w.GetSingletonManaged<IMacroLibrary>() is not { } library || !library.TryRead(macro, out var json, out _)) return null;
        var parsed = TrainingBlocks.ParseMacroDocument(macro, Encoding.UTF8.GetBytes(json));
        if (!parsed.Ok) return null;
        var map = new Dictionary<Guid, IndicatorMark>();
        foreach (var i in parsed.Value!.Indicators)
            if (parsed.Value.Keys.TryGetValue(i.Objective.TrimStart('@'), out var local))
                map[local] = new IndicatorMark(i.Id, i.Name, i.Icon, i.Unit, (float)i.Good, (float)i.Bad, i.Hud);
        return map;
    }

    /// <summary>Forgets what it read (a new load: the measures' network ids are reused).</summary>
    public void Clear() { _byMacro.Clear(); _byMeasure.Clear(); }
}

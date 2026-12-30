using System;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Events;
using Fdp.Toolkit.Weather;
using Hrot.UI.Common.Weather;
using Xunit;

namespace Hrot.Presentation.Tests.Weather;

/// <summary>
/// ⭐ CE-1161 (docs/designs/weather/DESIGN_Weather_And_Time.md §7 E-2) — the scenario start time is written DIRECTLY by the World
/// Environment's owner (the networkless editor always is) and asked of the owner otherwise. 📐 The JSON patch alone does nothing in the
/// networkless editor: no system there applies it.
/// </summary>
public sealed class ScenarioClockEditTests : IDisposable
{
    private readonly EntityRepository _w = new();

    public ScenarioClockEditTests()
    {
        _w.RegisterComponent<ScenarioClock>();
        _w.RegisterComponent<NetworkAuthority>();
        _w.RegisterComponent<NetworkIdentity>();
    }

    public void Dispose() => _w.Dispose();

    private Entity Environment()
    {
        var env = _w.CreateEntity();
        _w.AddComponent(env, ScenarioClock.Default);
        _w.AddComponent(env, new NetworkIdentity(5));
        return env;
    }

    [Fact]
    public void CE1161_TheOwner_WritesTheStartTimeAndOffset_Directly_AsTyped()
    {
        var env = Environment();
        _w.SetAuthority<ScenarioClock>(env, true);   // ⭐ edit framework F1: the router applies where this world owns the COMPONENT (the ownership systems set it in production)
        Assert.True(ScenarioClockEdit.TryParse("2025-10-01 05:30", out var utc));
        Assert.True(ScenarioClockEdit.SetStartUtc(_w, utc));
        Assert.True(ScenarioClockEdit.SetOffsetMinutes(_w, 120));

        var clock = _w.GetComponentRO<ScenarioClock>(env);
        Assert.Equal(new DateTime(2025, 10, 1, 5, 30, 0, DateTimeKind.Utc), clock.StartUtc);
        Assert.Equal(120, clock.DisplayUtcOffsetMinutes);
        Assert.True(ScenarioClockEdit.TryRead(_w, out var s) && s.Direct);
        Assert.Equal(new DateTime(2025, 10, 1, 7, 30, 0), s.StartLocal);
    }

    [Fact]
    public void CE1161_ANonOwner_AsksTheOwner_AndLeavesItsCopyAlone()
    {
        var env = Environment();
        _w.AddComponent(env, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));

        Assert.True(ScenarioClockEdit.SetStartUtc(_w, new DateTime(2025, 10, 1, 5, 30, 0, DateTimeKind.Utc)));

        Assert.Equal(ScenarioClock.Default.StartUtcTicks, _w.GetComponentRO<ScenarioClock>(env).StartUtcTicks);
        _w.Bus.SwapBuffers();
        var ask = Assert.Single(_w.Bus.ReadManaged<UpdateEntityAttributeCommand>());
        Assert.Equal(5, ask.NetworkId);
        // ⭐ edit framework F1 — a BINARY attribute write with a request id and an outcome wanted (was: an id-less JSON patch)
        var change = Assert.Single(ask.AttributeChanges!);
        Assert.Equal((Fdp.Toolkit.Replication.Patching.AttributeIds.ScenarioStartUtcTicks, new DateTime(2025, 10, 1, 5, 30, 0, DateTimeKind.Utc).Ticks),
                     (change.AttributeId, change.Value.LongValue));
        Assert.True(ask.WantOutcome);
        Assert.NotEqual(Guid.Empty, ask.RequestId);
    }

    /// <summary>
    /// ⭐ CE-4346 (X-3) — the Scenario form's <i>Start</i> row is EDITABLE (it was greyed: a text row with no attribute and no Apply): it takes the text it
    /// shows (<c>… UTC</c>) or the bare format, writes the start through the one edit, and refuses anything else with the format named.
    /// 🔴 Mutation: drop the Start field's <c>Apply</c> ⇒ the row is ReadOnly ⇒ red.
    /// </summary>
    [Fact]
    public void CE4346_TheScenarioFormsStart_IsEditable_AndTakesTheTextItShows()
    {
        var env = Environment();
        _w.SetAuthority<ScenarioClock>(env, true);   // the owner: the edit lands here (a non-owner's asks the owner — CE1161_ANonOwner_*)
        var start = Hrot.Presentation.Forms.HrotForms.Scenario.Fields.First(f => f.Label == "Start");
        Assert.False(start.ReadOnly);
        Assert.Contains(Hrot.Presentation.Forms.HrotForms.Scenario.Fields, f => f.Label == "Local time offset");

        Assert.Null(start.Apply!(_w, env, 0, "2026-03-04 05:06 UTC"));
        Assert.Equal(new DateTime(2026, 3, 4, 5, 6, 0, DateTimeKind.Utc), _w.GetComponentRO<ScenarioClock>(env).StartUtc);
        Assert.Null(start.Apply!(_w, env, 0, "2026-03-04 07:00"));
        Assert.Equal(new DateTime(2026, 3, 4, 7, 0, 0, DateTimeKind.Utc), _w.GetComponentRO<ScenarioClock>(env).StartUtc);
        Assert.Contains("yyyy-MM-dd HH:mm", start.Apply!(_w, env, 0, "tomorrow"));
        Assert.Equal(new DateTime(2026, 3, 4, 7, 0, 0, DateTimeKind.Utc), _w.GetComponentRO<ScenarioClock>(env).StartUtc);   // a refused text writes nothing
    }

    [Fact]
    public void CE1161_OnlyTheExactFormat_Parses_AndNoEnvironmentMeansNothingToEdit()
    {
        Assert.False(ScenarioClockEdit.TryParse("1.10.2025 5:30", out _));
        Assert.False(ScenarioClockEdit.TryParse("", out _));
        Assert.False(ScenarioClockEdit.TryRead(_w, out _));
        Assert.False(ScenarioClockEdit.SetStartUtc(_w, DateTime.UtcNow));
    }

    /// <summary>
    /// ⭐ <c>CE-13022</c> (FS-5) — the Scenario form's <i>Fibre-optic drones (%)</i> row: in the Drones section, a 0–1 slider on the attribute the vocabulary declares, and a World Environment with NO <c>FibreOpticShare</c> reads 1 (100 %), not 0.
    /// 🔴 Red-proof: the row's <c>ReadNumber</c> removed ⇒ an absent component shows 0 % (every drone radio-guided), red.
    /// </summary>
    [Fact]
    public void CE13022_TheScenarioForm_HasTheFibreShareRow_AnAbsentComponentReadsOneHundredPercent()
    {
        var row = Hrot.Presentation.Forms.HrotForms.Scenario.Fields.Single(f => f.Label == "Fibre-optic drones (%)");
        Assert.Equal("Drones", row.Section);
        Assert.Equal("World.FibreOpticShare", row.Attribute);
        Assert.NotNull(row.Definition);
        Assert.True(row.Slider && row.Min == 0 && row.Max == 1);
        Assert.NotNull(row.ReadNumber);
        using var w = new EntityRepository();
        var e = w.CreateEntity();
        Assert.Equal(1.0, row.ReadNumber!(w, e));
    }

    /// <summary>
    /// ⭐ <c>CE-6677</c> — the Scenario form's <i>Respawn delay (s)</i> row: in the Gameplay section, on the attribute the vocabulary declares, its tooltip saying what 0 means, and a World Environment with NO
    /// <c>GameplaySettings</c> reads the default 10 s. 🔴 Red-proof: the row's <c>ReadNumber</c> removed ⇒ an absent component shows 0 (observe for good), red.
    /// </summary>
    [Fact]
    public void CE6677_TheScenarioForm_HasTheRespawnDelayRow_AnAbsentComponentReadsTenSeconds()
    {
        var row = Hrot.Presentation.Forms.HrotForms.Scenario.Fields.Single(f => f.Label == "Respawn delay (s)");
        Assert.Equal("Gameplay", row.Section);
        Assert.Equal("World.RespawnDelaySeconds", row.Attribute);
        Assert.NotNull(row.Definition);
        Assert.True(row.Min == 0 && row.Max == 3600);
        Assert.Contains("observes for good", row.InfoTip);
        Assert.NotNull(row.ReadNumber);
        using var w = new EntityRepository();
        var e = w.CreateEntity();
        Assert.Equal(10.0, row.ReadNumber!(w, e));
    }

    private static Fdp.Presentation.Forms.FormField Row(string label) => Hrot.Presentation.Forms.HrotForms.Scenario.Fields.Single(f => f.Label == label);

    /// <summary>
    /// ⭐ CE-18040 (AQ93 §16) — the Scenario form's <b>Traffic</b> section: on a terrain with a traffic net the tick reads off and adds the ONE settings entity through a creation request
    /// (type 8850, the default values); with the settings there the rows read THEM and a value is written to THEM, not to the World Environment the form is for; the tick takes them out;
    /// on a terrain without a net it says why and refuses. 🔴 Red-proof: <c>TrafficSettings.HasNet</c> answering true, or the write aimed at the form's entity ⇒ red.
    /// </summary>
    [Fact]
    public void CE18040_TheTrafficSection_AddsReadsWritesAndRemoves_TheOneSettingsEntity()
    {
        _w.RegisterComponent<Fdp.Toolkit.Traffic.TrafficDemand>();
        _w.RegisterComponent<TkbIdentity>();
        var env = Environment();
        var tick = Row("Civilian traffic"); var none = Row("Civilian traffic (none)"); var cars = Row("Cars");
        _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { Name = "plain" });
        Assert.False(tick.Has!(_w, env)); Assert.True(none.Has!(_w, env));
        Assert.Equal(Hrot.Common.EntityCreation.TrafficSettings.NoNet, Hrot.Common.EntityCreation.TrafficSettings.Set(_w, true));

        _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { Name = "city", SumoNet = new Fdp.Toolkit.Terrain.TerrainSumoNet("a.net.xml", 0, 0) });
        Assert.True(tick.Has!(_w, env)); Assert.False(none.Has!(_w, env)); Assert.False(cars.Has!(_w, env));
        Assert.Equal(0, tick.ReadNumber!(_w, env));
        Assert.Null(tick.Apply!(_w, env, 1, null));
        _w.Bus.SwapBuffers();
        var asked = Assert.Single(_w.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>());
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.TrafficDemand, (long)asked.TkbType);
        Assert.Equal(200, Assert.IsType<Fdp.Toolkit.Traffic.TrafficDemand>(Assert.Single(asked.InitialComponents!)).TargetCars);

        var t = _w.CreateEntity();   // what the request creates
        _w.AddComponent(t, Fdp.Toolkit.Traffic.TrafficDemand.Default); _w.AddComponent(t, new NetworkIdentity(9)); _w.SetAuthority<Fdp.Toolkit.Traffic.TrafficDemand>(t, true);
        Assert.Equal(1, tick.ReadNumber!(_w, env)); Assert.True(cars.Has!(_w, env)); Assert.Equal(200, cars.ReadNumber!(_w, env));
        Assert.Null(cars.Apply!(_w, env, 60, null));
        Assert.Equal(60, _w.GetComponentRO<Fdp.Toolkit.Traffic.TrafficDemand>(t).TargetCars);
        Assert.False(_w.HasComponent<Fdp.Toolkit.Traffic.TrafficDemand>(env));
        long before = GC.GetAllocatedBytesForCurrentThread();   // R-2084 — the rows are read every frame of an open form
        for (int i = 0; i < 50; i++) { _ = tick.Has!(_w, env); _ = tick.ReadNumber!(_w, env); _ = cars.ReadNumber!(_w, env); }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}

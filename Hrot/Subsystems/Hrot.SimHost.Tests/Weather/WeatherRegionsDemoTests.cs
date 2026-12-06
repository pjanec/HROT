using Fdp.Testing;
using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Weather;
using Hrot.SimHost;
using Hrot.SimHost.Serializers;
using Xunit;

namespace Hrot.SimHost.Tests.Weather;

/// <summary>
/// ⭐ CE-1159 — the demo <c>scenarios/ua-weather-regions</c> (🔒 user, 2026-10-16: <i>"record a task to build such a demo"</i>), loaded
/// through the PRODUCTION scenario serializer (<see cref="HrotScenarioSerializerFactory"/>, strict about unknown components) into the
/// SimHost's component set: a clear evening west of the regions, the fog bank's centre at its own visibility, and between the fog and
/// the overcast regions a blend of the two (each region weighs 1 at its centroid and 0 at its edge, W-2).
/// 🔴 Red-proof: drop either region's outline from the file ⇒ the matching assertion fails.
/// </summary>
public sealed class WeatherRegionsDemoTests
{

    [Fact]
    public void CE1159_TheWeatherRegionsDemo_IsClearWest_FogInTheBank_AndBlendedBetween()
    {
        using var w = new EntityRepository();
        SimHostComponentRegistry.RegisterAll(w);
        HrotScenarioSerializerFactory.Build(new Fdp.Toolkit.Behavior.BehaviorRegistry())
            // ⭐ CE-4154 — as the load does (ScenarioLoadStep): Header.World becomes the World Environment entity (the clock lives there) BEFORE the entities are read
            .Deserialize(w, Fdp.Toolkit.Scenario.ScenarioWorldSection.InjectEntity(
                File.ReadAllText(TestRepo.ScenarioFile("ua-weather-regions")), Hrot.Map.Common.TkbEntityTypes.WorldEnvironment));

        int regions = 0, outlined = 0;
        foreach (var e in w.Query().With<WeatherConditions>().With<SimTransform>().Build())
        {
            regions++;
            if (WeatherField.TryOutline(w, e, out _)) outlined++;
        }
        Assert.True(regions == 2 && outlined == 2, $"two Weather Regions with outlines: {regions} with weather + position, {outlined} outlined");
        Assert.True(ScenarioTime.TryClock(w, out var clock));
        Assert.Equal(new DateTime(2025, 6, 21, 19, 5, 0, DateTimeKind.Utc), clock.StartUtc);   // dusk at the terrain's origin

        var clear = WeatherField.At(w, new Vector3(60f, 300f, 2f));
        var fog = WeatherField.At(w, new Vector3(250f, 300f, 2f));
        var between = WeatherField.At(w, new Vector3(325f, 300f, 2f));
        Assert.True(clear.VisibilityM > 10000f, $"clear west of the regions: {clear.VisibilityM} m");
        Assert.True(fog.VisibilityM < 1000f, $"inside the fog bank: {fog.VisibilityM} m");
        Assert.InRange(between.VisibilityM, fog.VisibilityM, clear.VisibilityM);
        Assert.True(between.CloudOctas > clear.CloudOctas, $"the overcast darkens the blend: {between.CloudOctas} vs {clear.CloudOctas} octas");
    }

    /// <summary>⭐ CE-3537 — a scenario whose header carries WEATHER and no clock, loaded as the load does (InjectEntity, then the production
    /// serializer): the wind it authored is the wind <see cref="WeatherField.WindAt(EntityRepository, Vector3, float)"/> answers. The shipped
    /// <c>ua-weather-regions</c> with its header clock removed and a 6 m/s wind from the west at every height. 🔴 Red before the fix: the
    /// environment had no <c>ScenarioClock</c>, <c>GlobalOf</c> passed it over, and the wind read calm (measured in dt-atti-wind).</summary>
    [Fact]
    public void CE3537_HeaderWeatherWithoutAClock_IsTheWeatherTheWorldReads()
    {
        var dom = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(TestRepo.ScenarioFile("ua-weather-regions")))!;
        var world = Fdp.Toolkit.Scenario.ScenarioWorldSection.Of(dom)!;
        Assert.True(world.Remove("ScenarioClock"));
        var weather = (System.Text.Json.Nodes.JsonObject)world["WeatherConditions"]!;
        weather["WindCount"] = 1;
        weather["WindAltitudeM"] = new System.Text.Json.Nodes.JsonArray(-1000, 0, 0, 0, 0, 0, 0, 0);
        weather["WindFromDeg"] = new System.Text.Json.Nodes.JsonArray(270, 0, 0, 0, 0, 0, 0, 0);
        weather["WindSpeedMps"] = new System.Text.Json.Nodes.JsonArray(6, 0, 0, 0, 0, 0, 0, 0);
        weather["WindGustMps"] = new System.Text.Json.Nodes.JsonArray(0, 0, 0, 0, 0, 0, 0, 0);

        using var w = new EntityRepository();
        SimHostComponentRegistry.RegisterAll(w);
        HrotScenarioSerializerFactory.Build(new Fdp.Toolkit.Behavior.BehaviorRegistry())
            .Deserialize(w, Fdp.Toolkit.Scenario.ScenarioWorldSection.InjectEntity(dom.ToJsonString(), Hrot.Map.Common.TkbEntityTypes.WorldEnvironment));

        Assert.True(ScenarioTime.TryClock(w, out var clock), "the World Environment carries a clock");
        Assert.Equal(ScenarioClock.DefaultStartUtc, clock.StartUtc);
        var wind = WeatherField.WindAt(w, new Vector3(60f, 300f, 20f), 0f);   // clear west of the regions: the global weather alone
        Assert.True(MathF.Abs(wind.X - 6f) < 0.01f && MathF.Abs(wind.Y) < 0.01f, $"a 6 m/s wind from the west blows east: {wind}");
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-13305</c> (📄 docs/DESIGN_Add_Entity_Picker.md §2l; Urban Incident §19.1) — a STATION is placed in one click as TWO entities: its BUILDING (a house, its building label
/// = the key) and its station POST (TKB 660–663) just outside the building's bay door, facing out, carrying <c>@Key</c> = the same key (D-3, <see cref="StationSites"/>).
/// </summary>
public static class StationBirth
{
    /// <summary>One station kind: the building template (also the key's stem), its post's TKB type and its palette words.</summary>
    public sealed record Station(string Template, long TkbType, string Name, string Line);

    public static readonly IReadOnlyList<Station> All = new Station[]
    {
        new("hospital",       TkbEntityTypes.Station_Hospital, "Hospital",       "beds, ambulances"),
        new("fire-station",   TkbEntityTypes.Station_Fire,     "Fire station",   "fire engines"),
        new("police-station", TkbEntityTypes.Station_Police,   "Police station", "patrol cars, helicopter"),
        new("news-station",   TkbEntityTypes.Station_News,     "News station",   "news vans, helicopter"),
        new("taxi-station",   TkbEntityTypes.Station_Taxi,     "Taxi station",   "taxis"),   // ⭐ CE-13444
    };

    /// <summary>How far outside the bay door the post stands (m). Its vehicles appear <c>BayForwardM</c> further out, in the street.</summary>
    public const float PostOutside = 1f;

    public static Station? Of(string template)
    {
        foreach (var s in All) if (s.Template == template) return s;
        return null;
    }

    /// <summary>
    /// ⭐ <c>CE-6695</c> (LP-4) — adds to <paramref name="into"/> the station post(s) of <paramref name="house"/>: the entities of a station TYPE whose <c>@Key</c> is the house's label
    /// (<see cref="TerrainFeature.Target"/>). Moving or deleting the building takes them along. ⚠ Walks the world — a user action, never per frame.
    /// </summary>
    public static void PostsOf(EntityRepository world, Entity house, List<Entity> into)
    {
        if (!world.IsAlive(house) || !world.IsComponentTypeRegistered<TerrainFeature>() || !world.IsComponentTypeRegistered<RefKey>() || !world.HasComponent<TerrainFeature>(house)) return;
        var feature = world.GetComponentRO<TerrainFeature>(house);
        if (feature.Kind != TerrainFeature.House || feature.Target.IsEmpty) return;
        string key = feature.Target.ToString();
        foreach (var e in world.Query().With<RefKey>().Build())
            if (world.GetComponentRO<RefKey>(e).Value.ToString() == key
                && Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(world, e, out var t) && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.StationDto>() is not null) into.Add(e);
    }

    /// <summary>The first free key <c>&lt;template&gt;-&lt;n&gt;</c>: no entity's <c>@Key</c>, no placed house's label, no baked building's label, not handed out this arming.</summary>
    public static string NewKey(EntityRepository world, TerrainWorld? baseWorld, string template, ISet<string> handedOut)
    {
        var taken = new HashSet<string>(handedOut, StringComparer.Ordinal);
        if (world.IsComponentTypeRegistered<RefKey>())
            foreach (var e in world.Query().With<RefKey>().Build()) taken.Add(world.GetComponentRO<RefKey>(e).Value.ToString());
        if (world.IsComponentTypeRegistered<TerrainFeature>())
            foreach (var e in world.Query().With<TerrainFeature>().Build()) taken.Add(world.GetComponentRO<TerrainFeature>(e).Target.ToString());
        for (int n = 1; ; n++)
        {
            string key = template + "-" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (!taken.Contains(key) && (baseWorld is null || StationSites.BuildingByLabel(baseWorld, key) < 0)) return key;
        }
    }

    /// <summary>
    /// Where the post of a building of <paramref name="template"/> placed at <paramref name="at"/> turned <paramref name="headingDeg"/> stands, and the outward direction it faces:
    /// <see cref="PostOutside"/> in front of the centre of the first ground-storey GARAGE door whose id starts <c>bay</c>. False when the template has no such door.
    /// </summary>
    public static bool TryBay(TerrainAssets assets, string template, Vector2 at, float headingDeg, out Vector2 post, out Vector2 outward)
    {
        post = default; outward = default;
        if (assets.Templates?.Invoke(template) is not { } text || JsonNode.Parse(text) is not JsonObject json) return false;
        if (json["footprint"] is not JsonArray footprint || json["storeys"] is not JsonArray { Count: > 0 } storeys || storeys[0]?["walls"] is not JsonArray walls) return false;
        var centre = Vector2.Zero;
        foreach (var p in footprint) centre += Point(p!);
        centre /= footprint.Count;
        foreach (var w in walls)
        {
            if (w?["openings"] is not JsonArray openings) continue;
            foreach (var o in openings)
            {
                if ((string?)o?["doorKind"] != "Garage" || (string?)o["doorId"] is not { } id || !id.StartsWith("bay", StringComparison.Ordinal)) continue;
                Vector2 a = Point(w["from"]!), b = Point(w["to"]!), along = Vector2.Normalize(b - a);
                var door = a + along * (o["at"]!.GetValue<float>() + o["width"]!.GetValue<float>() * 0.5f);
                var n = new Vector2(-along.Y, along.X);
                if (Vector2.Dot(n, door - centre) < 0f) n = -n;
                float r = headingDeg * MathF.PI / 180f, c = MathF.Cos(r), s = MathF.Sin(r);
                Vector2 Turn(Vector2 v) => new(v.X * c - v.Y * s, v.X * s + v.Y * c);   // the expander's own placement: entity position + the turned template point
                post = at + Turn(door + n * PostOutside);
                outward = Turn(n);
                return true;
            }
        }
        return false;
    }

    private static Vector2 Point(JsonNode p) => new(p[0]!.GetValue<float>(), p[1]!.GetValue<float>());
}

using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Weather;
using Hrot.Common;

namespace Hrot.Gameplay;

/// <summary>
/// ⭐ Player Join S2-c (D-11, <c>docs/DESIGN_Player_Join.md</c> §10) — the FREE POINT a role's man spawns at: a random <see cref="SpawnArea"/> of the side, then up to <see cref="Tries"/> random points of its outline's
/// bounding box that pass the ONE area-entity containment (<see cref="WeatherField.AreaEntityContains"/> — the test <c>ItemSources</c> reads too), the ground height from the world (<c>WorldQuery</c>, the area's own Z when
/// the host has no terrain) and not within <see cref="ClearanceM"/> of any alive entity that has a position. ⛔ No navmesh here: the server (CGF) has none — SimHost's crowd snaps a created man's start onto its own.
/// ⭐ S3: with <c>only</c> the point comes from THAT area alone. A direct scan is fine — a spawn is a user action, never per frame.
/// </summary>
public static class SpawnPoints
{
    public const int Tries = 20;
    public const float ClearanceM = 3f;

    /// <summary>The refusal when the side has no area.</summary>
    public static string NoArea(ForceId side) => $"no spawn area for {side}";

    public const string NoFreePoint = "no free point";
    public const string NoSuchArea = "NoSuchArea";
    public const string WrongSide = "WrongSide";
    /// <summary>⭐ CE-4728 — a spawn POINT another man spawned for still stands on (TST-1); the reason names him.</summary>
    public const string SpawnTaken = "SpawnTaken";
    /// <summary>⭐ CE-4728 — a spawn POINT that accepts another role (stations E-25).</summary>
    public const string SpawnRefusesRole = "SpawnRefusesRole";

    /// <summary>⭐ CE-4728 (TST-1) — a POINT is held while a man spawned for it is alive within this many metres of it; he walks off ⇒ it is free.</summary>
    public const float PointHoldM = 1.5f;

    /// <summary>True when <paramref name="e"/> is a spawn POINT (<see cref="SpawnAreaMode.Point"/>).</summary>
    public static bool IsPoint(EntityRepository world, Entity e)
        => world.IsComponentTypeRegistered<SpawnArea>() && world.HasComponent<SpawnArea>(e) && world.GetComponentRO<SpawnArea>(e).Mode == SpawnAreaMode.Point;

    /// <summary>
    /// ⭐ CE-4728 (stations §19 TST-1) — the EXACT-POINT branch: the man stands at <paramref name="point"/>'s position (the ground there, the point's own Z without terrain), facing its
    /// <see cref="SpawnArea.FacingDeg"/>. Refused <see cref="NoSuchArea"/> (not a live spawn point), <see cref="WrongSide"/>, <see cref="SpawnRefusesRole"/> (the point names another role:
    /// <paramref name="roleNetId"/> is the request's role — a <c>DeployRole</c>'s network id, or negative for an implicit role) or <see cref="SpawnTaken"/>: one of <paramref name="menSpawnedForIt"/>
    /// (the network ids of the men the server made for this point) is alive within <see cref="PointHoldM"/> of it — ⛔ never the 3 m crowd rule, so two lanes a metre apart never refuse each other.
    /// </summary>
    public static bool PickPoint(EntityRepository world, Entity point, ForceId side, int roleNetId, IReadOnlyList<int>? menSpawnedForIt, out Vector3 pos, out float yawDeg, out string reason)
    {
        pos = default; yawDeg = 0f; reason = "";
        if (point.IsNull || !world.IsAlive(point) || !IsPoint(world, point) || !world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(point)) { reason = NoSuchArea; return false; }
        var sp = world.GetComponentRO<SpawnArea>(point);
        if (sp.Side != side) { reason = WrongSide; return false; }
        if (!sp.Role.IsNone && sp.Role.NetworkId != roleNetId) { reason = SpawnRefusesRole + ": " + NameOf(world, point) + " accepts another role"; return false; }
        var at = world.GetComponentRO<SimTransform>(point).Position;
        if (menSpawnedForIt is not null)
            for (int i = 0; i < menSpawnedForIt.Count; i++)
            {
                var man = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, menSpawnedForIt[i]);
                if (man.IsNull || !world.IsAlive(man) || !world.HasComponent<SimTransform>(man)) continue;
                if (!Fdp.Toolkit.Behavior.Possession.PossessionSystem.Alive(world, man)) continue;   // a dead man holds nothing
                var m = world.GetComponentRO<SimTransform>(man).Position;
                float dx = m.X - at.X, dy = m.Y - at.Y;
                if (dx * dx + dy * dy <= PointHoldM * PointHoldM) { reason = SpawnTaken + ": " + NameOf(world, point) + " is taken by " + NameOf(world, man); return false; }
            }
        pos = PlaceOf(world, point, out yawDeg);
        return true;
    }

    /// <summary>
    /// ⭐ CE-6512 (training §48 LR-2) — where a spawn POINT puts a man: its position on the ground there (the point's own Z without terrain) and its facing in degrees. The ONE place the spawn
    /// (<see cref="PickPoint"/>) and the lane reset between two courses (<c>TrainingFlow</c>'s Resetting step) read it from — no checks: the caller has them (side, role, held).
    /// </summary>
    public static Vector3 PlaceOf(EntityRepository world, Entity point, out float yawDeg)
    {
        var at = world.GetComponentRO<SimTransform>(point).Position;
        var tq = Fdp.Toolkit.World.WorldQuery.Of(world);
        float z = tq == null ? at.Z : tq.HasBuried ? tq.SurfaceZ(at.X, at.Y, at.Z) : tq.GroundHeightAt(at.X, at.Y);   // ⭐ CE-3598 (underground A6) — a point in a BURIED room stands on its floor (the surface within reach of the point's own z); every other world: the ground, as ever
        yawDeg = world.GetComponentRO<SpawnArea>(point).FacingDeg;
        return new Vector3(at.X, at.Y, z);
    }

    private static string NameOf(EntityRepository world, Entity e)
        => world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) && world.GetComponentRO<EntityInfo>(e).Name.ToString() is { Length: > 0 } n
            ? n : "#" + Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, e);

    /// <summary>Picks a point; false with <paramref name="reason"/> when the side has no area or 20 tries found no free point inside it.</summary>
    public static bool Pick(EntityRepository world, ForceId side, Random rng, out Vector3 pos, out float yawDeg, out string reason, Entity? only = null)
    {
        pos = default; yawDeg = 0f; reason = "";
        var areas = new List<Entity>();
        if (only is { } named)
        {
            // ⭐ S3-c — the NAMED area only: it must be a spawn area with an outline (else NoSuchArea) of THIS side (else WrongSide)
            if (named.IsNull || !world.IsAlive(named) || !world.IsComponentTypeRegistered<SpawnArea>() || !world.HasComponent<SpawnArea>(named)
                || !world.IsComponentTypeRegistered<SimTransform>() || !world.HasComponent<SimTransform>(named) || !WeatherField.TryOutline(world, named, out _)) { reason = NoSuchArea; return false; }
            if (world.GetComponentRO<SpawnArea>(named).Side != side) { reason = WrongSide; return false; }
            areas.Add(named);
        }
        else if (world.IsComponentTypeRegistered<SpawnArea>() && world.IsComponentTypeRegistered<SimTransform>())
            foreach (var e in world.Query().With<SpawnArea>().With<SimTransform>().Build())
                if (world.IsAlive(e) && world.GetComponentRO<SpawnArea>(e) is { Mode: SpawnAreaMode.Area } a && a.Side == side && WeatherField.TryOutline(world, e, out _)) areas.Add(e);   // ⭐ CE-4728 — a POINT is only ever named, never drawn at random
        if (areas.Count == 0) { reason = NoArea(side); return false; }

        var area = areas[rng.Next(areas.Count)];
        WeatherField.TryOutline(world, area, out var outline);
        var origin = world.GetComponentRO<SimTransform>(area).Position;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        foreach (var p in outline.Points)
        {
            minX = MathF.Min(minX, p.X); maxX = MathF.Max(maxX, p.X); minY = MathF.Min(minY, p.Y); maxY = MathF.Max(maxY, p.Y);
        }
        float facing = world.GetComponentRO<SpawnArea>(area).FacingDeg;
        var terrain = Fdp.Toolkit.World.WorldQuery.Of(world);
        for (int i = 0; i < Tries; i++)
        {
            var p = new Vector2(origin.X + minX + (float)rng.NextDouble() * (maxX - minX), origin.Y + minY + (float)rng.NextDouble() * (maxY - minY));
            if (!WeatherField.AreaEntityContains(world, area, p)) continue;
            if (Crowded(world, p)) continue;
            float z = terrain == null ? origin.Z : terrain.HasBuried ? terrain.SurfaceZ(p.X, p.Y, origin.Z) : terrain.GroundHeightAt(p.X, p.Y);   // ⭐ CE-3598 (A6) — the floor the area's own height names, in a world with buried rooms
            pos = new Vector3(p.X, p.Y, z); yawDeg = facing;
            return true;
        }
        reason = NoFreePoint;
        return false;
    }

    private static bool Crowded(EntityRepository world, Vector2 p)
    {
        float r2 = ClearanceM * ClearanceM;
        foreach (var e in world.Query().With<SimTransform>().Build())
        {
            if (!world.IsAlive(e) || WeatherField.TryOutline(world, e, out _)) continue;   // an area's own anchor is no one standing there
            if (world.IsComponentTypeRegistered<SpawnArea>() && world.HasComponent<SpawnArea>(e)) continue;   // ⭐ CE-4728 — nor is a spawn POINT's (it has no outline)
            var t = world.GetComponentRO<SimTransform>(e).Position;
            float dx = t.X - p.X, dy = t.Y - p.Y;
            if (dx * dx + dy * dy < r2) return true;
        }
        return false;
    }
}

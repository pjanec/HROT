using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common.Components;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-1262</c> (AV-1) — what one map canvas shows this frame: the mode, the camera (with its vertical field of view), the 2-D view
/// rectangle, the possessed unit and what its crosshair rests on. 📄 docs/DESIGN_Agent_Shared_View.md §6a.
/// </summary>
public sealed record ViewSnapshot(
    string Mode,
    Vector3 Eye,
    Vector3 Forward,
    float YawDeg,
    float PitchDeg,
    float Distance,
    float FovyDeg,
    Vector2 Viewport,
    Vector2? Rect2DMin,
    Vector2? Rect2DMax,
    Entity Possessed,
    long AimTarget,
    float? ZoomFovDeg,
    double PublishedAtSeconds,
    bool Pending3D = false,
    string? Pending3DFailure = null,
    bool? MapBuilt = null,
    string? MapBuildStep = null,
    bool? MapSettled = null);   // ⭐ CE-4863 — built AND caught up (Map3DBuild.IsSettled)

/// <summary>
/// ⭐ <c>CE-1262</c> (AV-1) — the per-frame view publish, keyed by the WORLD the canvas draws, so two canvases in one process (the editor
/// map and the replay browser's) never overwrite each other and the debug API reads the camera of the world it serves. Written by
/// <see cref="MapStatsOverlay"/> each drawn frame (every map host composes it), read from any thread.
/// </summary>
public static class ViewTelemetry
{
    private sealed class Box { public ViewSnapshot? Value; }
    private static readonly ConditionalWeakTable<EntityRepository, Box> ByWorld = new();

    public static void Publish(EntityRepository world, ViewSnapshot snapshot)
    {
        var box = ByWorld.GetOrCreateValue(world);
        System.Threading.Volatile.Write(ref box.Value, snapshot);
    }

    /// <summary>The last view drawn of <paramref name="world"/>, or null when no canvas draws it (a headless host).</summary>
    public static ViewSnapshot? Of(EntityRepository world)
        => ByWorld.TryGetValue(world, out var box) ? System.Threading.Volatile.Read(ref box.Value) : null;
}

/// <summary>
/// ⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-10) — the map that draws a world, keyed by that world like <see cref="ViewTelemetry"/>,
/// so the debug API can act on its camera (<c>POST /view/follow</c>). Registered by <see cref="MapViewModeLayer"/>; main thread only.
/// </summary>
public static class ViewControl
{
    private static readonly ConditionalWeakTable<EntityRepository, MapViewModeLayer> ByWorld = new();

    public static void Register(EntityRepository world, MapViewModeLayer layer) => ByWorld.AddOrUpdate(world, layer);

    /// <summary>The view-mode layer of the map drawing <paramref name="world"/>, or null when none does (a headless host).</summary>
    public static MapViewModeLayer? Of(EntityRepository world) => ByWorld.TryGetValue(world, out var layer) ? layer : null;
}

/// <summary>One unit in view.</summary>
public sealed record InViewUnit(Entity Entity, int NetworkId, string? Name, float Distance, Vector2 Screen);

/// <summary>
/// ⭐ <c>CE-1262</c> (AV-2) — which units a view shows: in 2-D the published view rectangle (the per-entity <see cref="CullingState"/> only
/// where no rectangle was published); in 3-D / first person a frustum test from the published camera (Z up), nearest first, with the
/// screen point. ⚠ Measured live `2026-10-23`: <see cref="CullingState"/> is a draw-skip hint that reads VISIBLE wherever its host's
/// viewport is unset (CE-131) — on the editor it listed units 300 px below the screen, so it may not decide what the operator sees.
/// Pure; run on the main thread, per request only.
/// </summary>
public static class ViewReader
{
    /// <summary>
    /// ⭐ CE-1998 (V-5, LC-39) — <paramref name="project"/>: the map's OWN world → window-pixel projection (<c>MapViewModeLayer.TryWorldToScreen</c>, the one the <c>mapClick</c> row uses). The published snapshot's viewport is the
    /// whole WINDOW while the map draws in its dock panel, so the snapshot's own math is off by the panel's offset (3-D: a constant, 2-D: the rectangle's stretch) — when given, the screen point comes from the map, and the snapshot only
    /// decides what is IN view.
    /// </summary>
    public static IReadOnlyList<InViewUnit> InView(EntityRepository world, ViewSnapshot view, int limit = 50, Func<Vector3, Vector2?>? project = null)
    {
        var list = new List<InViewUnit>();
        if (!world.IsComponentTypeRegistered<SimTransform>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return list;
        bool culling = view.Mode == "2D" && world.IsComponentTypeRegistered<CullingState>();
        bool names = world.IsComponentTypeRegistered<EntityInfo>();

        bool rounds = world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.LightweightRound>();
        foreach (var e in world.Query().With<SimTransform>().With<NetworkIdentity>().Build())
        {
            if (rounds && world.HasComponent<Fdp.Toolkit.Replication.Components.LightweightRound>(e)) continue;   // ⭐ CE-11050 — every host's rounds carry a NetworkIdentity now: a round in flight is not a unit in view (it would fill the limit in a fight)
            var p = world.GetComponentRO<SimTransform>(e).Position;
            float distance;
            Vector2 screen;
            if (view.Mode == "2D")
            {
                if (view.Rect2DMin is { } min && view.Rect2DMax is { } max)
                { if (p.X < min.X || p.X > max.X || p.Y < min.Y || p.Y > max.Y) continue; }
                else if (culling && world.HasComponent<CullingState>(e)) { if (!world.GetComponentRO<CullingState>(e).IsVisible) continue; }
                else continue;
                distance = Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(view.Eye.X, view.Eye.Y));
                screen = view.Rect2DMin is { } lo && view.Rect2DMax is { } hi && hi.X > lo.X && hi.Y > lo.Y
                    ? new Vector2((p.X - lo.X) / (hi.X - lo.X) * view.Viewport.X, (hi.Y - p.Y) / (hi.Y - lo.Y) * view.Viewport.Y)
                    : default;
            }
            else if (!TryProject(view, p, out distance, out screen)) continue;
            if (project?.Invoke(p) is { } onMap) screen = onMap;   // ⭐ CE-1998 — where the MAP draws him

            string? name = names && world.HasComponent<EntityInfo>(e) && !world.GetComponentRO<EntityInfo>(e).Name.IsEmpty
                ? world.GetComponentRO<EntityInfo>(e).Name.ToString() : null;
            list.Add(new InViewUnit(e, world.GetComponentRO<NetworkIdentity>(e).Value, name, distance, screen));
        }
        list.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        if (list.Count > limit) list.RemoveRange(limit, list.Count - limit);
        return list;
    }

    /// <summary>Is <paramref name="point"/> inside the 3-D view's frustum? Its distance from the eye and its screen point.</summary>
    public static bool TryProject(ViewSnapshot view, Vector3 point, out float distance, out Vector2 screen)
    {
        screen = default;
        var d = point - view.Eye;
        distance = d.Length();
        var forward = view.Forward.LengthSquared() > 1e-6f ? Vector3.Normalize(view.Forward) : Vector3.UnitY;
        float along = Vector3.Dot(d, forward);
        if (along <= 0.1f) return false;   // behind (or at) the eye
        var right = Vector3.Cross(forward, Vector3.UnitZ);
        right = right.LengthSquared() > 1e-6f ? Vector3.Normalize(right) : Vector3.UnitX;   // looking straight down
        var up = Vector3.Cross(right, forward);
        float tanV = MathF.Tan(view.FovyDeg * MathF.PI / 360f);
        float aspect = view.Viewport.Y > 0 ? view.Viewport.X / view.Viewport.Y : 16f / 9f;
        float ndcX = Vector3.Dot(d, right) / (along * tanV * aspect);
        float ndcY = Vector3.Dot(d, up) / (along * tanV);
        if (MathF.Abs(ndcX) > 1f || MathF.Abs(ndcY) > 1f) return false;
        screen = new Vector2((ndcX + 1f) * 0.5f * view.Viewport.X, (1f - ndcY) * 0.5f * view.Viewport.Y);
        return true;
    }
}

/// <summary>
/// ⭐ CE-2514 (drone design §9.8 DT4-5) — how a station's run is flown, read from the possession of the map that draws <c>uiWorld</c>:
/// <c>gamepad</c> / <c>keyboard</c>, or <c>""</c> when that world draws no map (a headless host). ONE lookup for every host that composes a
/// training station (the editor, a CGF node) — each passes it as <c>TrainingStationServices.InputKind</c> / <c>ResetInput</c>.
/// </summary>
public static class StationInput
{
    public static string KindOf(EntityRepository? uiWorld) => uiWorld is { } w ? ViewControl.Of(w)?.Possession?.InputKind ?? "" : "";

    /// <summary>
    /// ⭐ CE-2514 DT4-6 (drone §9.10 DC-7) — whether this station has a PAD (<c>GamepadAvailable</c>): the possession's own input provider when he is possessing, else the first gamepad of the process (a headless host has
    /// none ⇒ false). A step that needs stick input is locked while this is false.
    /// </summary>
    public static bool HasPad(EntityRepository? uiWorld)
    {
        if (uiWorld is { } w && ViewControl.Of(w)?.Possession?.PadConnected is { } known) return known;
        try { return Raylib_cs.Raylib.IsWindowReady() && Raylib_cs.Raylib.IsGamepadAvailable(0); } catch (Exception) { return false; }
    }

    public static void Reset(EntityRepository? uiWorld) { if (uiWorld is { } w) ViewControl.Of(w)?.Possession?.ResetInputKind(); }
}

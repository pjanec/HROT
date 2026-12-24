using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis3D;

namespace Hrot.UI.Common.Map3D.Director;

/// <summary>What a shot needs to know about the world: which network id a name is, and where a unit stands.</summary>
public interface IShotWorld
{
    /// <summary>The network id of <paramref name="who"/> (a name, or a network id as text); null when no such unit is here.</summary>
    int? Resolve(string who);

    /// <summary>⭐ CE-4138 — EVERY unit named <paramref name="who"/> (two units may share a name: <see cref="Resolve"/> answers one of them); a network id as text is that one unit. Empty when none is here.
    /// The default is <see cref="Resolve"/>'s one.</summary>
    IReadOnlyList<int> ResolveAll(string who) => Resolve(who) is { } id ? new[] { id } : Array.Empty<int>();

    /// <summary>Where the unit stands; null when it is not here.</summary>
    Vector3? PositionOf(int networkId);

    /// <summary>Every unit's name here (for "*part" and for listing a misspelt name's neighbours).</summary>
    IReadOnlyCollection<string> Names { get; }
}

/// <summary>
/// ⭐ <c>CE-4038</c> — the units of a world by name (<see cref="EntityInfo.Name"/>) and network id. The name index is built on the first
/// lookup and again when a name is not found (a unit spawned since); positions are read live.
/// </summary>
public sealed class WorldUnits : IShotWorld
{
    private readonly Func<EntityRepository?> _world;
    private Dictionary<string, int> _byName = new(StringComparer.Ordinal);
    private Dictionary<string, List<int>> _allByName = new(StringComparer.Ordinal);   // ⭐ CE-4138 — every unit of a name (the first of them is _byName's)
    private EntityRepository? _indexed;

    public WorldUnits(Func<EntityRepository?> world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    public IReadOnlyCollection<string> Names { get { Index(force: false); return _byName.Keys; } }

    public int? Resolve(string who)
    {
        if (string.IsNullOrWhiteSpace(who)) return null;
        if (int.TryParse(who, out var id)) return id;
        Index(force: false);
        if (_byName.TryGetValue(who, out id)) return id;
        Index(force: true);
        return _byName.TryGetValue(who, out id) ? id : null;
    }

    public IReadOnlyList<int> ResolveAll(string who)
    {
        if (string.IsNullOrWhiteSpace(who)) return Array.Empty<int>();
        if (int.TryParse(who, out var id)) return new[] { id };
        Index(force: false);
        if (_allByName.TryGetValue(who, out var all)) return all;
        Index(force: true);
        return _allByName.TryGetValue(who, out all) ? all : Array.Empty<int>();
    }

    public Vector3? PositionOf(int networkId)
    {
        var world = _world();
        var e = NetworkIdResolver.ResolveNetworkId(world, networkId);
        return world != null && !e.IsNull && world.HasComponent<SimTransform>(e) ? world.GetComponentRO<SimTransform>(e).Position : null;
    }

    /// <summary>Forgets the index (a new scenario was loaded).</summary>
    public void Reset() { _byName = new(StringComparer.Ordinal); _allByName = new(StringComparer.Ordinal); _indexed = null; }

    private void Index(bool force)
    {
        var world = _world();
        if (world == null) { _byName.Clear(); _allByName.Clear(); _indexed = null; return; }
        if (!force && ReferenceEquals(world, _indexed) && _byName.Count > 0) return;
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        var all = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        foreach (var e in world.Query().With<EntityInfo>().With<NetworkIdentity>().Build())
        {
            int net = world.GetComponentRO<NetworkIdentity>(e).Value;
            var name = NameOf(world, e, net);
            if (name.Length == 0) continue;
            map.TryAdd(name, net);
            if (!all.TryGetValue(name, out var list)) all[name] = list = new List<int>(1);
            list.Add(net);
        }
        _byName = map;
        _allByName = all;
        _indexed = world;
    }

    /// <summary>⭐ CE-6613 — the ONE name a check, a shot or a verify run knows an entity by: its <see cref="EntityInfo.Name"/>, else — a rule the editor made —
    /// its title. ⛔ <c>VerifyWorldNames.Named</c> kept its own copy (entity names only), so a check's FIELD rows still missed the rule. "" = nameless.</summary>
    public static string NameOf(EntityRepository world, Entity e, int net)
    {
        var name = world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(e) ? world.GetComponentRO<EntityInfo>(e).Name.ToString() : "";
        return name.Length > 0 ? name : RuleTitleOf(world, e, net);
    }

    /// <summary>⭐ CE-6613 (ui; found writing tutorial T13's answer key) — a RULE the editor made carries its title in its params (<c>common.title</c>) and an EMPTY
    /// entity name, so a check / a shot naming it (<i>"Bridge laid"</i>) found nothing (<c>no unit named 'Bridge laid'</c>). Its title is its name here — the ONE
    /// parse the Rules list uses (<c>RuleSentence.ParamsOf</c> + <c>AuthoredRules.Parse</c>). Cold: on an index build only. "" when it is no rule.</summary>
    private static string RuleTitleOf(EntityRepository world, Entity e, int net)
    {
        // the running rule's own status first: a rule that is Done no longer holds its params (📐 T13's key: F1 found nothing at the end of the run)
        if (world.IsComponentTypeRegistered<Fdp.Toolkit.ScenarioRules.ObjectiveStatus>() && world.HasComponent<Fdp.Toolkit.ScenarioRules.ObjectiveStatus>(e)
            && world.GetComponentRO<Fdp.Toolkit.ScenarioRules.ObjectiveStatus>(e).Title.ToString() is { Length: > 0 } live) return live;
        if (Hrot.UI.Common.Rules.RuleSentence.ParamsOf(world, e) is not { } p) return "";
        return Hrot.UI.Common.Rules.AuthoredRules.Parse(world, e, net, p.Name, p.Json)?.Status.Title.ToString() ?? "";
    }
}

/// <summary>
/// ⭐ <c>CE-4038</c> (docs/DESIGN_Film_Director.md §2, D-9) — the ONE copy of the shot math: a <see cref="ShotSpec"/> at a moment of it, as the
/// <see cref="FilmShot"/> the film camera holds. ⭐ Ported from <c>scripts/film.py</c>'s <c>_shot_for</c> (follow · over-toward · lookAt ·
/// orbit), plus eye-target, <c>to</c> with its ease, and the lens — film.py drives <c>/director/*</c> now and keeps no copy.
/// </summary>
public static class ShotEvaluator
{
    private const float Deg = MathF.PI / 180f;

    /// <summary>
    /// The shot <paramref name="t"/> sim seconds into <paramref name="shot"/>; null when a unit it names is not here (the camera then stays
    /// where it was, as a held shot whose unit is gone).
    /// </summary>
    public static FilmShot? Evaluate(ShotSpec shot, double t, IShotWorld world)
    {
        var c = At(shot, t);
        float yaw = c.Yaw + c.Orbit * (float)t;
        FilmShot? result = null;
        if (c.Follow != null)
        {
            if (world.Resolve(c.Follow) is { } id)
                result = new FilmShot { Follow = id, Distance = c.Distance, Yaw = yaw * Deg, Pitch = c.Pitch * Deg, Lift = c.Lift };
        }
        else if (c.Over != null)
        {
            if (c.Toward != null && world.Resolve(c.Over) is { } over && world.Resolve(c.Toward) is { } toward
                && world.PositionOf(over) is { } a && world.PositionOf(toward) is { } b)
            {
                float dx = b.X - a.X, dy = b.Y - a.Y;
                float d = MathF.Sqrt(dx * dx + dy * dy);
                if (!(d > 0f)) d = 1f;
                float ux = dx / d, uy = dy / d;
                var eye = new Vector3(a.X - ux * c.Back, a.Y - uy * c.Back, a.Z + c.Height);
                var target = new Vector3(a.X + ux * d * c.Ahead, a.Y + uy * d * c.Ahead, a.Z + c.Lift);
                result = FilmShot.Looking(eye, target);
            }
        }
        else if (c.LookAt is { } at)
            result = new FilmShot { Pose = new CameraPose(at, c.Distance, yaw * Deg, c.Pitch * Deg) };
        else if (c.Eye is { } eye && c.Target is { } target)
            result = FilmShot.Looking(eye, target);

        return result is not null && c.Fov is { } fov ? result with { FovDeg = fov } : result;
    }

    /// <summary>
    /// ⭐ <c>T4</c> — the film shot of one <see cref="TakeTimeline.ProgramAt"/> frame. Not flying: the key's camera, <see cref="ProgramFrame.Since"/>
    /// into it. Flying between two cameras of the SAME kind (the same unit, the same look-at / eye-target form): the leaving camera with its
    /// numbers eased toward the arriving one's by <see cref="ProgramFrame.Blend"/> — exactly what <see cref="At"/> does for a shot's <c>to</c>.
    /// ⚠ Between cameras of DIFFERENT kinds there is nothing to blend: the leaving camera stays until the fly ends, then the arriving one cuts in.
    /// </summary>
    public static FilmShot? Evaluate(ProgramFrame frame, IShotWorld world)
        => Evaluate(new ShotSpec { Camera = CameraOf(frame) }, frame.Since, world);

    /// <summary>
    /// ⭐ CE-11093 — <see cref="Evaluate(ProgramFrame, IShotWorld)"/>, and when it is null the reason WHY: the camera and WHAT did not resolve
    /// ("(over 'Tank' toward 'Enemy Tank') could not be placed — 'Enemy Tank' has no position in the shown world"). The reason string is built
    /// only on failure, so the normal path allocates nothing more than <see cref="Evaluate(ProgramFrame, IShotWorld)"/> does.
    /// </summary>
    public static FilmShot? Evaluate(ProgramFrame frame, IShotWorld world, out string? why)
    {
        var camera = CameraOf(frame);
        var shot = Evaluate(new ShotSpec { Camera = camera }, frame.Since, world);
        why = shot is null ? Explain(camera, world) : null;
        return shot;
    }

    /// <summary>The camera a program frame holds (the leaving one, the arriving one, or the blend of the two) — the ONE place that is decided.</summary>
    private static CameraSpec CameraOf(ProgramFrame frame)
    {
        if (frame.From is null) return frame.Key.Camera;
        if (!SameKind(frame.From.Camera, frame.Key.Camera)) return frame.Blend >= 1f ? frame.Key.Camera : frame.From.Camera;
        return Blend(frame.From.Camera, frame.Key.Camera, frame.Blend);
    }

    /// <summary>Failure path only: names the camera and what of it did not resolve, asking <paramref name="world"/> the same two questions <see cref="Evaluate(ShotSpec, double, IShotWorld)"/> asks.</summary>
    private static string Explain(CameraSpec c, IShotWorld world)
    {
        string Unit(string who, out bool placed, bool needPosition)
        {
            placed = false;
            if (world.Resolve(who) is not { } id) return $"'{who}' has no such unit in the shown world";
            if (needPosition && world.PositionOf(id) is null) return $"'{who}' has no position in the shown world";
            placed = true;
            return string.Empty;
        }
        if (c.Follow != null)
            return $"(follow '{c.Follow}') could not be placed — {Unit(c.Follow, out _, false)}";
        if (c.Over != null)
        {
            string head = $"(over '{c.Over}'" + (c.Toward != null ? $" toward '{c.Toward}')" : ")") + " could not be placed";
            if (c.Toward == null) return head + " — it names no 'toward' unit";
            var a = Unit(c.Over, out var okA, true);
            var b = Unit(c.Toward, out var okB, true);
            return head + " — " + (!okA ? a : b) + (!okA && !okB ? "; " + b : string.Empty);
        }
        return "(look-at / eye-target) could not be placed — its numbers do not form a camera";
    }

    private static bool SameKind(CameraSpec a, CameraSpec b)
        => a.Follow == b.Follow && a.Over == b.Over && a.Toward == b.Toward
           && (a.LookAt != null) == (b.LookAt != null) && (a.Eye != null) == (b.Eye != null) && (a.Target != null) == (b.Target != null);

    /// <summary>Numbers from <paramref name="a"/> toward <paramref name="b"/> by <paramref name="u"/> (already eased); the same arithmetic as <see cref="At"/>, so a number two cameras share stays exactly itself.</summary>
    private static CameraSpec Blend(CameraSpec a, CameraSpec b, float u)
    {
        float L(float from, float to) => from + (to - from) * u;
        Vector3? V(Vector3? from, Vector3? to) => from is { } f && to is { } t ? new Vector3(L(f.X, t.X), L(f.Y, t.Y), L(f.Z, t.Z)) : from;
        return a with
        {
            Distance = L(a.Distance, b.Distance), Yaw = L(a.Yaw, b.Yaw), Pitch = L(a.Pitch, b.Pitch), Lift = L(a.Lift, b.Lift),
            Back = L(a.Back, b.Back), Height = L(a.Height, b.Height), Ahead = L(a.Ahead, b.Ahead),
            LookAt = V(a.LookAt, b.LookAt), Eye = V(a.Eye, b.Eye), Target = V(a.Target, b.Target),
            Fov = a.Fov is null && b.Fov is null ? null : (a.Fov ?? 45f) + ((b.Fov ?? 45f) - (a.Fov ?? 45f)) * u,
        };
    }

    /// <summary>The camera <paramref name="t"/> sim seconds into the shot: its numeric keys eased toward <see cref="ShotSpec.To"/>.</summary>
    public static CameraSpec At(ShotSpec shot, double t)
    {
        var c = shot.Camera;
        if (shot.To is not { Count: > 0 } to) return c;
        float u = Eased(shot.Ease, shot.Seconds > 0 ? (float)Math.Clamp(t / shot.Seconds, 0d, 1d) : 1f);
        float L(string key, float from) => to.TryGetValue(key, out var end) ? from + (end - from) * u : from;
        return c with
        {
            Distance = L("distance", c.Distance), Yaw = L("yaw", c.Yaw), Pitch = L("pitch", c.Pitch), Lift = L("lift", c.Lift),
            Back = L("back", c.Back), Height = L("height", c.Height), Ahead = L("ahead", c.Ahead),
            Fov = to.TryGetValue("fov", out var fovEnd) ? (c.Fov ?? 45f) + (fovEnd - (c.Fov ?? 45f)) * u : c.Fov,
        };
    }

    /// <summary>0…1 through the ease (smoothstep for in-out).</summary>
    public static float Eased(Ease ease, float u) => ease switch
    {
        Ease.Linear => u,
        Ease.In => u * u,
        Ease.Out => 1f - (1f - u) * (1f - u),
        _ => u * u * (3f - 2f * u),
    };
}

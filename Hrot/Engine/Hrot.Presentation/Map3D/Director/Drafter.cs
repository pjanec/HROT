using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.ReplayBrowser.Timeline;

namespace Hrot.UI.Common.Map3D.Director;

/// <summary>What the ACTOR of a moment is, for the camera's height (a person is shot at eye level, a group from above): the caller knows, the index does not.</summary>
public enum SubjectKind { Person, Vehicle, Aircraft, Group, Unknown }

/// <summary>
/// ⭐ <c>CE-4059</c> / <c>CR-8</c> (docs/DESIGN_Director_Timeline_Editor.md §11n) — one candidate moment of a recording: the index event
/// (<see cref="Lane"/>, <see cref="EventIndex"/>, <see cref="Frame"/>, <see cref="Sim"/>), who acted and at whom (network ids; <see cref="Subject"/> is null
/// when the moment has no second party) and how film-worthy it is (<see cref="Score"/>). ⭐ <c>CE-4120</c> (§11n-1) — <see cref="Place"/>: a blast's ground point (its X / Y, z = the ground there),
/// what the framing looks at when the blast struck no unit (the shooter may be 300 m up).
/// </summary>
public sealed record DraftMoment(string Lane, int EventIndex, int Frame, double Sim, int Actor, int? Subject, double Score, Vector3? Place = null);

/// <summary>
/// ⭐ <c>CE-1305</c> (docs/DESIGN_Director_Timeline_Editor.md §11v T1; §2 "shot templates from a marker") — ONE camera of the drafter's grammar, picked by the person
/// when adding a key: the five beats <see cref="Drafter.Draft"/> films a moment with (establish · over the shoulder · the moment · consequence · the reverse
/// angle) and two more framings of the same rules (follow · top-down). <see cref="Drafter.TemplateCamera"/> computes each — the SAME private framing
/// <see cref="Drafter.Draft"/> uses for its keys (no second camera logic).
/// </summary>
public enum ShotTemplate { Establish, OverTheShoulder, Moment, Consequence, Reverse, Follow, TopDown }

/// <summary>⭐ <c>CE-4059</c> / <c>CR-8</c> — what the drafted take is called and how it is framed.</summary>
public sealed record DraftOptions
{
    public string Scenario { get; init; } = "";
    public string Name { get; init; } = "draft";
    public string? Caption { get; init; }
    /// <summary>The actor's kind, for the camera's height; null (or a kind it does not know) = <see cref="SubjectKind.Unknown"/>.</summary>
    public Func<int, SubjectKind>? Kind { get; init; }
    /// <summary>Add a slow-motion replay from the reverse angle (a fast beat only: shot, hit, blast).</summary>
    public bool Replay { get; init; }
    public double AspectRatio { get; init; } = 16d / 9d;
    /// <summary>The (vertical) lens of every key but a telephoto.</summary>
    public float FovDeg { get; init; } = 45f;
    public int TickHz { get; init; } = 60;
    /// <summary>⭐ <c>CE-4120</c> — the ground height at (x, y), for a blast's <see cref="DraftMoment.Place"/>; null = 0 (the drafter is pure: the host reads its terrain). ⭐ <c>CE-4858</c> — also the ground every drafted camera is kept above and in sight over; null = no clearance step.</summary>
    public Func<float, float, float>? GroundAt { get; init; }
}

/// <summary>
/// ⭐ <c>CE-4059</c> / <c>CR-8</c> (docs/DESIGN_Director_Timeline_Editor.md §11n; the grammar is docs/PLAN_Feature_Films.md §1a) — ONE pure function from a
/// MOMENT of a recording (an event of its <see cref="TimelineIndex"/>) to a <see cref="Take"/> that films it: establish · set-up · the moment ·
/// consequence (· a slow replay from the reverse angle). No world, no studio, no I/O: it RETURNS a take, which the take session opens like any other.
/// <para>Every key's time is an <see cref="AtExpr"/> on the MOMENT's anchor (<see cref="EventAnchors"/> names it — the one naming scheme), so the take holds
/// when the run's timing moves; the moment's index time is baked. A moment <see cref="EventAnchors"/> cannot express falls back to FIXED times.</para>
/// <para>No key holds longer than 6 s of source time <b>by construction</b> (the longest is the establish shot of a late moment, &lt; 5.3 s).</para>
/// </summary>
public static class Drafter
{
    private const string Shot = "combat.shot", Hit = "combat.hit", Blast = "combat.blast";

    private const double EstablishBefore = 8d, SetUpBefore = 4d, MomentBefore = 0.7d, MomentAfter = 2d;
    private const double ConsequenceAfter = 2d, ConsequenceHold = 4d, ConsequenceSearch = 5d, ConsequenceLead = 0.3d, ConsequenceMinAfterMoment = 0.5d;
    private const double MinEstablish = 2d, MinSetUp = 2d;
    private const double ReplayFrom = -1d, ReplayTo = 1.5d, ReplaySpeed = 0.4d;
    private const double MergeWithin = 2d, ShooterLookback = 5d;
    private const double TelephotoMetres = 100d;
    /// <summary>⭐ CE-4120 — the half-width of a burst a ground-point framing holds (metres).</summary>
    private const float BurstHalfWidth = 25f;
    private const float TelephotoFov = 18f, EstablishPitch = -40f, ConsequencePitch = -35f, TopDownPitch = -85f;
    private const float SetUpFollowDistance = 12f;
    private const double TemplateHold = 4d;
    private const float AcrossEstablish = 20f, AcrossMoment = 20f, AcrossTelephoto = 60f, AcrossConsequence = 45f;
    private const double Margin = 1.3d, MinDistance = 8d, MaxDistance = 600d;
    /// <summary>The half-width (m) a lone unit takes in the frame, so a unit that does not move still gets a sensible distance.</summary>
    private const double MinHalfWidth = 6d;
    private const double Rad = Math.PI / 180d;

    /// <summary>
    /// The candidates, scored, in time order: every EXPRESSIBLE event of <c>combat.shot</c> (the FIRST round of each shooter at each target, 1) ·
    /// <c>combat.hit</c> (2) · <c>combat.blast</c> (3 + damage / 100). A moment within 2 s AFTER another merges into it (the earlier one is the cause and
    /// anchors the take; the merged score is the better of the two). ⏭ Behaviour lanes join when CR-5 grows the anchor cues.
    /// </summary>
    public static IReadOnlyList<DraftMoment> Moments(TimelineIndex index, Func<int, string?> unitName, Func<float, float, float>? groundAt = null)
    {
        var found = new List<DraftMoment>();

        var shots = index.Lane(Shot);
        var seen = new HashSet<(long, long)>();
        for (int i = 0; i < shots.Count; i++)
            if (seen.Add((shots[i].Subject, shots[i].Other)) && MomentAt(index, Shot, i, unitName, groundAt) is { } m) found.Add(m);
        foreach (var lane in new[] { Hit, Blast })
            for (int i = 0; i < index.Lane(lane).Count; i++)
                if (MomentAt(index, lane, i, unitName, groundAt) is { } m) found.Add(m);

        var merged = new List<DraftMoment>();
        foreach (var moment in found.OrderBy(m => m.Sim))   // stable: events at one time keep their lane order
        {
            if (merged.Count > 0 && moment.Sim - merged[^1].Sim <= MergeWithin + 1e-9)
                merged[^1] = merged[^1] with { Score = Math.Max(merged[^1].Score, moment.Score) };
            else
                merged.Add(moment);
        }
        return merged;
    }

    /// <summary>The lanes a moment can be drafted from (<see cref="MomentAt"/>): the combat lanes whose events <see cref="EventAnchors"/> can name.</summary>
    public static readonly IReadOnlyList<string> Lanes = new[] { Shot, Hit, Blast };

    /// <summary>
    /// ⭐ <c>CE-4059</c> (docs/DESIGN_Director_Timeline_Editor.md §11q D1) — the moment of ONE event (<paramref name="lane"/>, <paramref name="eventIndex"/>), unmerged:
    /// what the person right-clicked and what <c>POST /director/draft</c> names. Its actor and subject as <see cref="Moments"/> reads them (a hit's actor is the last
    /// unit that shot at it within 5 s; a blast with no shooter is about what it hit); null when the event is not one <see cref="EventAnchors"/> can name. ⭐ The ONE
    /// event → moment rule: <see cref="Moments"/> calls it for every candidate.
    /// </summary>
    public static DraftMoment? MomentAt(TimelineIndex index, string lane, int eventIndex, Func<int, string?> unitName, Func<float, float, float>? groundAt = null)
    {
        var events = index.Lane(lane);
        if ((uint)eventIndex >= (uint)events.Count) return null;
        if (EventAnchors.Of(index, lane, eventIndex, unitName) is not { } anchor) return null;
        var e = events[eventIndex];
        switch (lane)
        {
            case Shot:
                return new DraftMoment(Shot, eventIndex, e.Frame, anchor.EventSim, e.Subject, OtherId(e.Other), 1d);
            case Hit:
                int shooter = ShooterOf(index, e.Subject, e.Frame, anchor.EventSim);
                return shooter > 0
                    ? new DraftMoment(Hit, eventIndex, e.Frame, anchor.EventSim, shooter, e.Subject, 2d)
                    : new DraftMoment(Hit, eventIndex, e.Frame, anchor.EventSim, e.Subject, null, 2d);
            case Blast:
                double score = 3d + e.Value / 100d;
                var place = new Vector3(e.X, e.Y, groundAt?.Invoke(e.X, e.Y) ?? 0f);   // ⭐ CE-4120 B1: the burst's own point, on the ground
                return e.Subject > 0
                    ? new DraftMoment(Blast, eventIndex, e.Frame, anchor.EventSim, e.Subject, OtherId(e.Other), score, place)
                    : new DraftMoment(Blast, eventIndex, e.Frame, anchor.EventSim, OtherId(e.Other) ?? 0, null, score, place);
            default:
                return null;
        }
    }

    /// <summary>The ids a drafted replay's two segments carry (⭐ §11q K5): the reverse-angle key names <see cref="ReplaySegmentId"/>.</summary>
    public const string MainSegmentId = "main", ReplaySegmentId = "replay";

    /// <summary>⭐ CE-4200: a lane's <c>Other</c> is a 64-bit slot; read as an entity id it must be a positive 32-bit network id, else it names nothing.</summary>
    private static int? OtherId(long other) => other > 0 && other <= int.MaxValue ? (int)other : null;

    /// <summary>The unit that last shot at <paramref name="target"/> within 5 s before <paramref name="sim"/> (0 when none): who a hit was by.</summary>
    private static int ShooterOf(TimelineIndex index, int target, int frame, double sim)
    {
        var shots = index.Lane(Shot);
        for (int i = index.Before(Shot, frame + 1) - 1; i >= 0; i--)
        {
            double at = SimOf(index, shots[i].Frame);
            if (!double.IsNaN(at) && sim - at > ShooterLookback) break;
            if (shots[i].Other == target && shots[i].Subject > 0) return shots[i].Subject;
        }
        return 0;
    }

    /// <summary>
    /// The take that films <paramref name="moment"/>: ① establish (<c>t−8</c>, 4 s, wide and high) · ② set-up (<c>t−4</c>, over the actor's shoulder) ·
    /// ③ the moment (<c>t−0.7</c>, framed across the line — a telephoto follow past 100 m) · ④ consequence (<c>t+2</c>, or 0.3 s before the next hit / blast on
    /// the subject within 5 s, from above) · ⑤ with <see cref="DraftOptions.Replay"/> a slow replay from the other side of the line.
    /// </summary>
    public static Take Draft(TimelineIndex index, DraftMoment moment, Func<int, string?> unitName, DraftOptions options)
    {
        double t = moment.Sim;
        var anchor = EventAnchors.Of(index, moment.Lane, moment.EventIndex, unitName);
        var framing = new Framing(index, moment, unitName, options, null);
        int focusId = moment.Subject ?? moment.Actor;

        // time: a key is `t + offset` on the moment's anchor; ① and ③ that would fall before the run's start are a FIXED time 0 (nothing earlier to hang on)
        AtExpr Key(double offset) => t + offset < 0d || anchor is null ? new AtExpr(Math.Max(t + offset, 0d)) : new AtExpr(offset, anchor.Name);
        double off1 = -Math.Min(EstablishBefore, t), off2 = -SetUpBefore, off3 = -Math.Min(MomentBefore, t);
        bool hasSetUp = off2 - off1 >= MinSetUp - 1e-9;
        bool hasEstablish = hasSetUp || off3 - off1 >= MinEstablish - 1e-9;
        double off4 = ConsequenceOffset(index, moment, focusId, t) is { } next
            ? Math.Max(next - ConsequenceLead, off3 + ConsequenceMinAfterMoment)
            : ConsequenceAfter;
        double end4 = off4 + ConsequenceHold;

        // the 180° line (actor → subject) and its side are the Framing's: chosen ONCE, ①③④ stay on it, only ⑤ crosses
        var keys = new List<CameraKey>();
        CameraKey Cut(AtExpr at, CameraSpec camera) => new() { At = at, Camera = camera with { Fov = camera.Fov ?? options.FovDeg }, Fov = camera.Fov ?? options.FovDeg, In = KeyTransition.Cut };

        // ⭐ CE-1305 (§11v T1) — every beat's camera is `TemplateShot(framing, template, window)`: the ONE place a template is framed (TemplateCamera calls it too)
        if (hasEstablish)
        {
            double until = hasSetUp ? off2 : off3;
            keys.Add(Cut(t - EstablishBefore < 0d ? new AtExpr(0d) : Key(off1), TemplateShot(framing, ShotTemplate.Establish, t + off1, t + until, options)));
        }

        if (hasSetUp)
            keys.Add(Cut(Key(off2), TemplateShot(framing, ShotTemplate.OverTheShoulder, t + off2, t + off3, options)));

        // ③ the moment — the same framing is the replay's (from the other side); `Framing.TheMoment` is also `MomentCamera`'s
        keys.Add(Cut(t - MomentBefore < 0d ? new AtExpr(0d) : Key(off3), TemplateShot(framing, ShotTemplate.Moment, t - Math.Min(MomentBefore, t), t + MomentAfter, options)));

        // ④ the consequence — the subject from above, on the same side
        keys.Add(Cut(Key(off4), TemplateShot(framing, ShotTemplate.Consequence, t + off4, t + end4, options)));

        var segments = new List<TimeSegment>();
        if (options.Replay && moment.Lane is Shot or Hit or Blast)
        {
            // ⭐ CE-4059 / CR-7 (§11q K5) — the reverse angle is a key OF THE REPLAY at its real source time (t−1, the replay's first frame): the main pass never
            //   sees it (it would cut ③ and ④), the replay sees it from its start. Segments PLAY ONLY when listed, so the main pass is listed too.
            //   ⛔ SUPERSEDED: the key parked at ④'s end (§11n as built) — a key placed by source time alone could not sit inside the main pass.
            keys.Add(Cut(Key(ReplayFrom), TemplateShot(framing, ShotTemplate.Reverse, t + ReplayFrom, t + ReplayTo, options)) with { Segment = ReplaySegmentId });
            segments.Add(new TimeSegment { Id = MainSegmentId, From = keys[0].At, To = Key(end4) });
            segments.Add(new TimeSegment { Id = ReplaySegmentId, From = Key(ReplayFrom), To = Key(ReplayTo), Speed = ReplaySpeed });
        }

        return new Take
        {
            Scenario = options.Scenario,
            Name = options.Name,
            Caption = options.Caption,
            TickHz = options.TickHz,
            EndAt = Key(end4),
            Anchors = anchor is null
                ? new Dictionary<string, AnchorSpec>(StringComparer.Ordinal)
                : new Dictionary<string, AnchorSpec>(StringComparer.Ordinal) { [anchor.Name] = anchor.Spec },
            Baked = anchor is null
                ? null
                : new BakedAnchors { Times = new Dictionary<string, double>(StringComparer.Ordinal) { [anchor.Name] = t }, TickHz = options.TickHz },
            Keys = keys,
            Segments = segments,
        };
    }

    /// <summary>
    /// ⭐ <c>CE-4060</c> (docs/DESIGN_Film_Production.md §4a) — the camera of ③ "the moment" for <paramref name="moment"/>: the SAME camera
    /// <see cref="Draft"/> puts on its third key (one implementation — the private <c>Framing.Moment</c>), lens included. The documentation take's stills use it.
    /// </summary>
    public static CameraSpec MomentCamera(TimelineIndex index, DraftMoment moment, Func<int, string?> unitName, DraftOptions options)
        => WithLens(new Framing(index, moment, unitName, options, null).Moment(), options);

    /// <summary>
    /// ⭐ <c>CE-4060</c> (§4a) — ③'s framing for a moment with NO actor and no subject: the camera holds <paramref name="units"/> (every unit the caller knows)
    /// over the same window as ③ (<c>[t−0.7, t+2]</c>), from a high angle. The one place the drafter frames "everyone" — the documentation take's fallback.
    /// </summary>
    public static CameraSpec GroupCamera(TimelineIndex index, double sim, IReadOnlyList<int> units, DraftOptions options)
    {
        var moment = new DraftMoment("group", -1, Math.Max(0, EventAnchors.FrameAt(index, sim)), sim, 0, null, 0d);
        var group = options with { Kind = _ => SubjectKind.Group };
        return WithLens(new Framing(index, moment, _ => null, group, units).Moment(), group);
    }

    private static CameraSpec WithLens(CameraSpec camera, DraftOptions options) => camera with { Fov = camera.Fov ?? options.FovDeg };

    /// <summary>
    /// ⭐ <c>CE-1305</c> (docs/DESIGN_Director_Timeline_Editor.md §11v T1) — the camera of <paramref name="template"/> for a key at <paramref name="keySim"/> filming
    /// <paramref name="moment"/> (its actor and subject, its 180° line and side, the height by the actor's kind): the SAME rule <see cref="Draft"/> puts on the beat
    /// of that name, framed over the window the beat would hold from the key (<see cref="HoldOf"/>), lens included. ⇒ a template key at a drafted key's time
    /// IS that key's camera.
    /// </summary>
    public static CameraSpec TemplateCamera(TimelineIndex index, DraftMoment moment, Func<int, string?> unitName, DraftOptions options, ShotTemplate template, double keySim)
        => WithLens(TemplateShot(new Framing(index, moment, unitName, options, null), template, keySim, keySim + HoldOf(template), options), options);

    /// <summary>The source seconds a template's camera is framed over from its key: the beat's own hold in <see cref="Draft"/> (③ 2.7 s, ⑤ 2.5 s), else 4 s.</summary>
    public static double HoldOf(ShotTemplate template) => template switch
    {
        ShotTemplate.Moment => MomentBefore + MomentAfter,
        ShotTemplate.Reverse => ReplayTo - ReplayFrom,
        _ => TemplateHold,
    };

    /// <summary>What a template is called in a menu.</summary>
    public static string LabelOf(ShotTemplate template) => template switch
    {
        ShotTemplate.Establish => "Establish (wide, high)",
        ShotTemplate.OverTheShoulder => "Over the shoulder",
        ShotTemplate.Moment => "The moment (across the line)",
        ShotTemplate.Consequence => "Consequence (the target, from above)",
        ShotTemplate.Reverse => "Reverse angle",
        ShotTemplate.Follow => "Follow",
        ShotTemplate.TopDown => "Top-down",
        _ => template.ToString(),
    };

    /// <summary>The templates, in menu order.</summary>
    public static readonly IReadOnlyList<ShotTemplate> Templates = Enum.GetValues<ShotTemplate>();

    /// <summary>
    /// ⭐ The ONE place a template is framed — over [<paramref name="from"/>, <paramref name="to"/>] on the moment's line (<see cref="Draft"/>'s beats and
    /// <see cref="TemplateCamera"/> both call it).
    /// </summary>
    private static CameraSpec TemplateShot(Framing framing, ShotTemplate template, double from, double to, DraftOptions options)
        => Cleared(framing, TemplateShotRaw(framing, template, from, to, options), from, to, options);

    // ── ⭐ CE-4858 — ONE ground-clearance step over every drafted key ────────────────────────────────────────────

    private const float GroundClearance = 3f, SteepestPitch = -75f, PitchStep = 5f, ShortenBy = 0.85f;
    private const int SightSamples = 16;
    private const float SightUntil = 0.9f;

    /// <summary>
    /// ⭐ <c>CE-4858</c> (docs/DESIGN_Director_Timeline_Editor.md §11q) — a key that stands the camera <b>below the ground or behind a hill</b> is raised: the camera the spec implies (the director's own
    /// <see cref="Fdp.Toolkit.Vis3D.CameraPose.Eye"/> — <c>target − forward · distance</c>) is tested at every sampled time of [<paramref name="from"/>, <paramref name="to"/>] for
    /// <see cref="GroundClearance"/> m above <see cref="DraftOptions.GroundAt"/> and for a straight line to its subject that stays above the ground; if not, the pitch is made steeper in
    /// <see cref="PitchStep"/>° steps (to <see cref="SteepestPitch"/>°), then the distance shortened ×<see cref="ShortenBy"/> (to <see cref="MinDistance"/>). A key that already clears is returned UNTOUCHED, and so is
    /// every key when there is no terrain (<c>GroundAt</c> null) or the camera is not a distance / yaw / pitch one (an over-the-shoulder key stands on its units).
    /// </summary>
    private static CameraSpec Cleared(Framing framing, CameraSpec spec, double from, double to, DraftOptions options)
    {
        if (options.GroundAt is not { } ground || spec.Distance <= 0f) return spec;
        var scene = framing.Scene;
        Func<double, Vector3>? target = spec.LookAt is { } at ? _ => at
            : spec.Follow is { } name && name == framing.SubjectName ? s => scene.Focus(s) + new Vector3(0f, 0f, spec.Lift)
            : spec.Follow is { } name2 && name2 == framing.ActorName ? s => scene.Actor(s) + new Vector3(0f, 0f, spec.Lift)
            : null;
        if (target is null) return spec;
        var times = scene.Times(from, to);
        bool Clear(float distance, float pitchDeg)
        {
            foreach (var s in times)
            {
                var look = target(s);
                var eye = new Fdp.Toolkit.Vis3D.CameraPose(look, distance, spec.Yaw * (float)Rad, pitchDeg * (float)Rad).Eye;
                if (eye.Z < ground(eye.X, eye.Y) + GroundClearance) return false;
                for (int i = 1; i <= SightSamples; i++)
                {
                    var p = Vector3.Lerp(eye, look, SightUntil * i / SightSamples);
                    if (p.Z < ground(p.X, p.Y)) return false;
                }
            }
            return true;
        }

        float d = spec.Distance, pitch = spec.Pitch;
        if (Clear(d, pitch)) return spec;
        for (pitch -= PitchStep; pitch >= SteepestPitch; pitch -= PitchStep)
            if (Clear(d, pitch)) return spec with { Pitch = pitch };
        pitch = Math.Min(spec.Pitch, SteepestPitch);   // already steeper than the limit: keep its own
        while (d > MinDistance)
        {
            d = (float)Math.Max(d * ShortenBy, MinDistance);
            if (Clear(d, pitch)) break;
        }
        return spec with { Pitch = pitch, Distance = d };
    }

    private static CameraSpec TemplateShotRaw(Framing framing, ShotTemplate template, double from, double to, DraftOptions options)
    {
        var scene = framing.Scene;
        string? actorName = framing.ActorName, subjectName = framing.SubjectName;
        string? focusName = subjectName ?? (scene.HasFocus ? null : actorName);   // ⭐ CE-4120: a Place is a focus too
        float pitch = framing.MomentPitch;
        switch (template)
        {
            case ShotTemplate.Establish:
                return Midpoint(scene, from, to, framing.Across(AcrossEstablish), EstablishPitch, options);
            case ShotTemplate.OverTheShoulder:
                return subjectName is not null && actorName is not null
                    ? new CameraSpec { Over = actorName, Toward = subjectName }
                    : actorName is not null
                        ? new CameraSpec { Follow = actorName, Distance = SetUpFollowDistance, Yaw = framing.Across(AcrossMoment), Pitch = pitch }
                        : Midpoint(scene, from, to, framing.Across(AcrossMoment), pitch, options);
            case ShotTemplate.Moment:
                return framing.TheMoment(from, to, framing.Across(AcrossMoment));
            case ShotTemplate.Reverse:
                return framing.TheMoment(from, to, Wrap(framing.Across(AcrossMoment) + 180f));
            case ShotTemplate.Consequence:
                if (scene.PlaceOnly) return AtPlace(scene, framing.Across(AcrossConsequence), ConsequencePitch, null, options);   // ⭐ CE-4120 B3: the burst's place from above, not the departing jet
                return focusName is not null
                    ? Followed(scene, focusName, from, to, framing.Across(AcrossConsequence), ConsequencePitch, null, options)
                    : Midpoint(scene, from, to, framing.Across(AcrossConsequence), ConsequencePitch, options);
            case ShotTemplate.Follow:
                return focusName is not null
                    ? Followed(scene, focusName, from, to, framing.Across(AcrossMoment), pitch, null, options)
                    : Midpoint(scene, from, to, framing.Across(AcrossMoment), pitch, options);
            case ShotTemplate.TopDown:
                return Midpoint(scene, from, to, framing.Across(AcrossMoment), TopDownPitch, options);
            default:
                throw new ArgumentOutOfRangeException(nameof(template), template, null);
        }
    }

    /// <summary>Height by the actor's kind (degrees): a person at eye level, a vehicle low, a group from above, an aircraft from below.</summary>
    private static float PitchOf(SubjectKind kind) => kind switch
    {
        SubjectKind.Person => -8f,
        SubjectKind.Vehicle => -6f,
        SubjectKind.Group => -55f,
        SubjectKind.Aircraft => 10f,
        _ => -20f,
    };

    /// <summary>Seconds after the moment of the NEXT hit / blast on the focus unit within 5 s (null when none).</summary>
    private static double? ConsequenceOffset(TimelineIndex index, DraftMoment moment, int focus, double t)
    {
        double? best = null;
        foreach (var lane in new[] { Hit, Blast })
        {
            var events = index.Lane(lane);
            for (int i = index.Before(lane, moment.Frame + 1); i < events.Count; i++)
            {
                double after = SimOf(index, events[i].Frame) - t;
                if (double.IsNaN(after)) continue;
                if (after > ConsequenceSearch) break;
                bool onFocus = lane == Hit ? events[i].Subject == focus : events[i].Other == focus;
                if (onFocus && after > 1e-9) { best = best is { } b ? Math.Min(b, after) : after; break; }
            }
        }
        return best;
    }

    /// <summary>
    /// A camera that LOOKS AT the centre of both units' paths over [<paramref name="from"/>, <paramref name="to"/>], far enough to hold them all.
    /// </summary>
    private static CameraSpec Midpoint(Scene scene, double from, double to, float yaw, float pitch, DraftOptions o)
    {
        var points = scene.Paths(from, to);
        var lo = new Vector3(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
        var hi = new Vector3(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
        var centre = (lo + hi) * 0.5f;
        float distance = FitDistance(points.Select(p => (p, centre)), yaw, pitch, o.FovDeg, o.AspectRatio);
        return new CameraSpec { LookAt = centre, Distance = distance, Yaw = yaw, Pitch = pitch };
    }

    /// <summary>
    /// ⭐ <c>CE-4120</c> (§11n-1 B2/B3) — a camera that LOOKS AT the scene's place (a blast's ground point), at the distance that holds a burst half-width of <see cref="BurstHalfWidth"/> metres of it — the actor is
    /// NOT fitted (an aircraft 300 m up would drag the frame into the sky). Reuses <see cref="FitDistance"/>.
    /// </summary>
    private static CameraSpec AtPlace(Scene scene, float yaw, float pitch, float? fov, DraftOptions o)
    {
        var place = scene.Place!.Value;
        var right = new Vector3((float)Math.Sin(yaw * Rad), (float)-Math.Cos(yaw * Rad), 0f);
        float distance = FitDistance(new[] { (place + right * BurstHalfWidth, place), (place - right * BurstHalfWidth, place) }, yaw, pitch, fov ?? o.FovDeg, o.AspectRatio);
        return new CameraSpec { LookAt = place, Distance = distance, Yaw = yaw, Pitch = pitch, Fov = fov };
    }

    /// <summary>
    /// A camera that FOLLOWS <paramref name="name"/> (the focus), far enough to hold the other unit too at every moment of [<paramref name="from"/>,
    /// <paramref name="to"/>]; <paramref name="fov"/> a telephoto's lens (null = the options').
    /// </summary>
    private static CameraSpec Followed(Scene scene, string name, double from, double to, float yaw, float pitch, float? fov, DraftOptions o)
    {
        var pairs = scene.Times(from, to).SelectMany(s => scene.HasSubject
            ? new[] { (scene.Actor(s), scene.Focus(s)), (scene.Focus(s), scene.Focus(s)) }
            : new[] { (scene.Actor(s), scene.Actor(s)) });
        float distance = FitDistance(pairs, yaw, pitch, fov ?? o.FovDeg, o.AspectRatio);
        return new CameraSpec { Follow = name, Distance = distance, Yaw = yaw, Pitch = pitch, Fov = fov };
    }

    /// <summary>
    /// The distance at which every (point, camera-centre) pair stays inside the horizontal half-angle with the 1.3 margin: the half-width across the view × 1.3,
    /// <c>d = halfWidth / tan(hfov / 2)</c> (hfov from the vertical lens and the aspect), moved out further where a point lies NEARER the camera than the centre
    /// (it is wider in the view); clamped to [8, 600] m.
    /// </summary>
    private static float FitDistance(IEnumerable<(Vector3 Point, Vector3 Centre)> samples, float yawDeg, float pitchDeg, float fovDeg, double aspect)
    {
        double yaw = yawDeg * Rad, pitch = pitchDeg * Rad;
        var forward = new Vector3((float)(Math.Cos(pitch) * Math.Cos(yaw)), (float)(Math.Cos(pitch) * Math.Sin(yaw)), (float)Math.Sin(pitch));
        var right = new Vector3((float)Math.Sin(yaw), (float)-Math.Cos(yaw), 0f);
        double tanHalf = Math.Tan(fovDeg * Rad / 2d) * aspect;
        double distance = 0d;
        foreach (var (point, centre) in samples)
        {
            var r = point - centre;
            double half = Math.Max(Math.Abs(Vector3.Dot(r, right)), MinHalfWidth) * Margin;
            distance = Math.Max(distance, half / tanHalf - Vector3.Dot(r, forward));
        }
        return (float)Math.Clamp(distance, MinDistance, MaxDistance);
    }

    private static float Wrap(float deg)
    {
        deg %= 360f;
        return deg > 180f ? deg - 360f : deg <= -180f ? deg + 360f : deg;
    }

    private static double SimOf(TimelineIndex index, int frame) => (uint)frame < (uint)index.FrameSim.Count ? index.FrameSim[frame] : double.NaN;

    /// <summary>
    /// The framing of ONE moment, shared by <see cref="Draft"/> and <see cref="MomentCamera"/>: the 180° line actor → subject (or the way the actor faces) and the
    /// side of it the camera stays on (chosen once), the height by the actor's kind, and ③'s camera. With <c>everyone</c> the scene is those units instead.
    /// </summary>
    private sealed class Framing
    {
        private readonly double _t;
        private readonly double _lineDeg;
        private readonly int _side;
        private readonly Vector2 _actorAt, _subjectAt;
        private readonly DraftOptions _options;

        public Scene Scene { get; }
        public string? ActorName { get; }
        public string? SubjectName { get; }
        public float MomentPitch { get; }

        public Framing(TimelineIndex index, DraftMoment moment, Func<int, string?> unitName, DraftOptions options, IReadOnlyList<int>? everyone)
        {
            _t = moment.Sim;
            _options = options;
            Scene = new Scene(index, moment, everyone, options.GroundAt);
            ActorName = unitName(moment.Actor);
            SubjectName = moment.Subject is { } sj ? unitName(sj) : null;
            MomentPitch = PitchOf(options.Kind?.Invoke(moment.Actor) ?? SubjectKind.Unknown);

            // the 180° line: actor → subject (or the way the actor faces); the side is chosen ONCE, ①③④ stay on it, only ⑤ crosses
            var a0 = Scene.Actor(_t);
            var s0 = Scene.HasFocus ? Scene.Focus(_t) : a0;
            _actorAt = new Vector2(a0.X, a0.Y);
            _subjectAt = new Vector2(s0.X, s0.Y);
            var line = _subjectAt - _actorAt;
            if (line.Length() < 0.5f)
            {
                float heading = Scene.HeadingOf(moment.Actor, _t);
                line = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
            }
            _lineDeg = Math.Atan2(line.Y, line.X) / Rad;
            _side = Math.Cos(_lineDeg * Rad) >= 0d ? 1 : -1;   // the camera looks north-ish: the map stays the way up
        }

        public float Across(float alphaDeg) => Wrap((float)(_side > 0 ? _lineDeg + 90d - alphaDeg : _lineDeg - 90d + alphaDeg));

        /// <summary>③ — the moment, over <c>[t−0.7, t+2]</c> framed across the line (a telephoto follow past 100 m); the lens is left to the caller.</summary>
        public CameraSpec Moment() => TemplateShot(this, ShotTemplate.Moment, _t - Math.Min(MomentBefore, _t), _t + MomentAfter, _options);

        /// <summary>The moment's framing over any window and yaw — ⑤ the replay frames it again from the other side.</summary>
        public CameraSpec TheMoment(double from, double to, float yaw)
        {
            // ⭐ CE-4120 B2: a blast with only a PLACE is framed at the place, from the ground's pitch (not the aircraft's), the actor not fitted
            if (Scene.PlaceOnly) return AtPlace(Scene, yaw, PitchOf(SubjectKind.Unknown), null, _options);
            bool far = Scene.HasSubject && Vector2.Distance(_actorAt, _subjectAt) > TelephotoMetres;
            if (!far) return Midpoint(Scene, from, to, yaw, MomentPitch, _options);
            yaw = Wrap(yaw + (_side > 0 ? -1 : 1) * (AcrossTelephoto - AcrossMoment));   // more along the line: from the actor's side, over his shoulder
            return SubjectName is not null
                ? Followed(Scene, SubjectName, from, to, yaw, MomentPitch, TelephotoFov, _options)
                : Midpoint(Scene, from, to, yaw, MomentPitch, _options) with { Fov = TelephotoFov };
        }
    }

    /// <summary>Where the two parties of a moment are, at any sim time, from the index's position track.</summary>
    private sealed class Scene
    {
        private readonly TimelineIndex _index;
        private readonly int _actor;
        private readonly int? _subject;
        private readonly Vector3 _fallback;
        private readonly Vector3? _place;
        private readonly IReadOnlyList<int>? _everyone;

        /// <summary><paramref name="everyone"/> (⭐ <c>CE-4060</c>): frame these units instead of the moment's actor and subject.</summary>
        public Scene(TimelineIndex index, DraftMoment moment, IReadOnlyList<int>? everyone = null, Func<float, float, float>? groundAt = null)
        {
            _index = index;
            _everyone = everyone;
            _actor = moment.Actor;
            _subject = moment.Subject;
            _place = moment.Place is { } pl ? (groundAt is null ? pl : new Vector3(pl.X, pl.Y, groundAt(pl.X, pl.Y))) : null;   // ⭐ CE-4120: the host's terrain wins over a moment built without it
            var events = index.Lane(moment.Lane);
            // a unit with no samples is where its event says (the muzzle of a shot, the point of a blast)
            _fallback = (uint)moment.EventIndex < (uint)events.Count ? new Vector3(events[moment.EventIndex].X, events[moment.EventIndex].Y, 0f) : Vector3.Zero;
        }

        public bool HasSubject => _subject.HasValue;

        /// <summary>⭐ CE-4120 — the moment has something to be ABOUT besides its actor: a struck unit, else a place.</summary>
        public bool HasFocus => _subject.HasValue || _place.HasValue;

        /// <summary>⭐ CE-4120 — a place and no struck unit (a blast with no subject): the framing looks at the place, not the actor.</summary>
        public bool PlaceOnly => !_subject.HasValue && _place.HasValue;

        /// <summary>The blast's ground point (null for a moment that has none).</summary>
        public Vector3? Place => _place;

        public Vector3 Actor(double sim) => PositionOf(_actor, sim);

        /// <summary>What the camera is about: the subject, else the PLACE (⭐ CE-4120), else the actor.</summary>
        public Vector3 Focus(double sim) => _subject.HasValue ? PositionOf(_subject.Value, sim) : _place ?? PositionOf(_actor, sim);

        public float HeadingOf(int unit, double sim)
            => _index.PositionAt(unit, Math.Max(0, EventAnchors.FrameAt(_index, sim))) is { } p ? p.Heading : 0f;

        /// <summary>Every sim time of [from, to] that matters: both ends and each sample of either unit between them (the paths are straight between samples).</summary>
        public List<double> Times(double from, double to)
        {
            var times = new List<double> { from, to };
            if (_everyone is not null)
                foreach (var unit in _everyone) AddSamples(unit, from, to, times);
            else
            {
                AddSamples(_actor, from, to, times);
                if (_subject is { } s) AddSamples(s, from, to, times);
            }
            times.Sort();
            return times;
        }

        /// <summary>Both units' places at every <see cref="Times"/> of the window.</summary>
        public List<Vector3> Paths(double from, double to)
        {
            var points = new List<Vector3>();
            foreach (var s in Times(from, to))
            {
                if (_everyone is not null)
                {
                    foreach (var unit in _everyone) points.Add(PositionOf(unit, s));
                    continue;
                }
                points.Add(Actor(s));
                if (HasFocus) points.Add(Focus(s));
            }
            if (points.Count == 0) points.Add(_fallback);   // a scene of no units: where the event says
            return points;
        }

        private void AddSamples(int unit, double from, double to, List<double> times)
        {
            int lo = EventAnchors.FrameAt(_index, from), hi = EventAnchors.FrameAt(_index, to);
            foreach (var sample in _index.PositionsOf(unit, lo + 1, hi + 1))
            {
                double s = SimOf(_index, sample.Frame);
                if (s > from && s < to) times.Add(s);
            }
        }

        private Vector3 PositionOf(int unit, double sim)
        {
            var samples = _index.Positions.Samples(unit);
            if (samples.Count == 0) return _fallback;
            int frame = Math.Max(0, EventAnchors.FrameAt(_index, sim));
            // outside a unit's sampled span (not there yet / gone): its nearest end — a framing never extrapolates
            var p = _index.PositionAt(unit, frame) ?? (frame < samples[0].Frame ? samples[0] : samples[samples.Count - 1]);
            return new Vector3(p.X, p.Y, p.Z);
        }
    }
}

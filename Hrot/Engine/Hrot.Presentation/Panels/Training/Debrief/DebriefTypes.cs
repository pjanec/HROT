using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ U-2 (docs/designs/training/DESIGN_Marksmanship_Training.md §5e) — what a debrief controller is told when the debrief begins: the world the run's records are read from, the trainee's man (<see cref="Entity.Null"/> when the flow cannot
/// name him: the controller then takes every record of the run — a lane has one shooter, U2-3), the run's start on the sim axis, the training area, and (CE-4817, BR-7) the run's EPISODE id (default = a plain scenario): the engagement card takes only the rows and records of that run.
/// </summary>
public sealed record DebriefRun(EntityRepository? World, Entity Man, double RunStartSim, string? Area, Guid Episode = default, DebriefAttempt? Attempt = null);

/// <summary>⭐ CE-4851 — what the attempt record says of HOW the run was flown, for the drone debrief's header (the flow reads it from the attempt's draft): the drawn VARIANT (<c>EpisodeRunStamp.Variant</c>; null = a scenario run / no draw), the input and the reason the run does not count (empty = it counts).</summary>
public sealed record DebriefAttempt(int? Variant, string Input, string Uncounted);

/// <summary>One target's aggregates of the attempt (T-54; <c>HoleErrorPx</c> = the largest distance, in pixels, between a hole as the target view drew it and where the face's own rectangle puts its FaceX / FaceY — the cue's proof of U2-5, −1 until the view was drawn; <c>Zoomed</c> = the view is the fit on the group): rounds fired at it, hits, points, the group's size (mm), its mean point of impact and its distance from the centre (the miss bias), reaction and steadiness.</summary>
public sealed record DebriefTargetSummary(string Name, int Type, int Rounds, int Hits, int Points, float GroupMm, Vector2 CentreMm, float BiasMm, float ReactionMin, float ReactionMean, float ReactionMax, float SteadinessMean, float HoleErrorPx = -1f, bool Zoomed = false);

/// <summary>⭐ CE-4817 E9-5 — one FIGURE of an engagement debrief: its name, whether it was a no-shoot figure, its outcome (<c>down</c> · <c>hit</c> · <c>unhurt</c>), rounds, hits, marks, and <c>MarkErrorPx</c> = the largest distance in pixels between a mark as drawn and where <c>StandardFigure.Place</c> puts it through the draw transform (−1 until the figure was drawn).</summary>
public sealed record DebriefFigureSummary(string Name, bool NoShoot, string Outcome, int Rounds, int Hits, int Marks, float MarkErrorPx = -1f, int Bursts = -1, float TrackMeanMrad = -1f, int Windows = -1, float ExposureUsed = -1f);

/// <summary>⭐ CE-4851 — one malfunction card of the drone debrief as the cues read it: its number, kind (the registered name), verdict (<c>met</c> · <c>missed</c> · <c>pending</c>), whether a reaction was recorded, the reaction's seconds and the card's title.</summary>
public sealed record DebriefMalfunction(int Number, string Kind, string Verdict, bool Reacted, float Seconds, string Title);

/// <summary>What a controller reports of the attempt (T-54; the <c>flow(n).debrief</c> cue reads it): where it stands (<see cref="State"/>), the per-target rows in the order the targets were first fired at, and the totals.</summary>
public sealed record DebriefSummary(string State, DebriefTargetSummary[] Targets, int Rounds, int Hits, int Points)
{
    public static readonly DebriefSummary None = new("", Array.Empty<DebriefTargetSummary>(), 0, 0, 0);
    /// <summary>⭐ U2-7 — the indicators the overview's table SHOWS (id, name, value text, value): what a cue reads to prove the table matches the attempt's saved indicators.</summary>
    public DebriefIndicator[] Indicators { get; init; } = Array.Empty<DebriefIndicator>();
    /// <summary>⭐ U-4 — the <c>FiredAt</c> (sim s) of the shot whose <i>Seek to this shot</i> last asked for a review; null before one. The cue <c>flow(n).review.lead</c> = this − the sim time the review was asked to open at (2 s for a seek).</summary>
    public double? SeekShotAt { get; init; }
    /// <summary>⭐ CE-4817 E9-5 — the engagement debrief's figures (APPENDED; null for marksmanship). The cue <c>flow(n).debrief.figure(i).*</c> reads it.</summary>
    public DebriefFigureSummary[]? Figures { get; init; }
    /// <summary>⭐ CE-4817 — which controller reported (<c>engagement</c>; null for the marksmanship and generic ones): the cue <c>flow(n).debrief.kind</c> proves the RIGHT body was chosen.</summary>
    public string? Kind { get; init; }
    /// <summary>⭐ CE-4851 — the drone debrief's malfunction cards (APPENDED; null for every other body). The cues <c>flow(n).debrief.malfunctions</c> / <c>.malfunction(i).*</c> read it.</summary>
    public DebriefMalfunction[]? Malfunctions { get; init; }
    /// <summary>⭐ CE-4851 — the drone debrief's flight history: how many points of the flown path the map DREW (−1 = not a drone page), and the header's run line (variant · input · uncounted). The cues <c>flow(n).debrief.pathPoints</c> / <c>.runLine</c>.</summary>
    public int PathPoints { get; init; } = -1;
    public string? RunLine { get; init; }
    /// <summary>⭐ CE-4817 — the engagement debrief's open figure, 1-based (null in its overview): the cue <c>flow(n).debrief.openFigure</c>.</summary>
    public int? OpenFigure { get; init; }
}

/// <summary>
/// ⭐ U-2 (§5e, T-50 / T-53) — the BODY of the T6 debrief, chosen per training type. It is owned by the station ADAPTER (not the screen), so one instance survives a review: the screen yields to the review bar and Back finds the controller in
/// the state he left it (T-45). The T6 frame (verdict, proficiency, What next, Repeat · Watch replay · Done · Next) is the shared part and stays the screen's (U2-1).
/// </summary>
public interface IDebriefController
{
    /// <summary>The training kind this controller is for (<c>marksmanship</c>, <c>generic</c>).</summary>
    string Kind { get; }
    /// <summary>The debrief begins: read what is needed, ONCE (a user action — allocation is fine here).</summary>
    void Begin(DebriefRun run);
    /// <summary>Draws the body into the current ImGui window, <paramref name="size"/> big. Allocates nothing in the steady state.</summary>
    void Draw(Vector2 size);
    /// <summary>A replay the trainee asked for since the last call — the sim second to review from — else null (one-shot).</summary>
    double? TakeReplay();
    /// <summary>The attempt's aggregates (T-54).</summary>
    DebriefSummary Summary();
    /// <summary>The controller draws the trainee's hits itself: the screen leaves out its "no targets" note.</summary>
    bool ShowsHits { get; }
}

/// <summary>
/// ⭐ U-2 (§5e, U2-2) — the registry of debrief controllers by kind: the scenario's <c>training.debrief</c>, else its <c>training.area</c>, else the generic one. A factory per kind, so every debrief gets its own instance.
/// </summary>
public sealed class DebriefControllers
{
    private readonly Dictionary<string, Func<IDebriefController>> _kinds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<IDebriefController> _generic;

    /// <param name="generic">The controller for an unknown kind (today's debrief body).</param>
    public DebriefControllers(Func<IDebriefController> generic) => _generic = generic ?? throw new ArgumentNullException(nameof(generic));

    /// <summary>Registers <paramref name="factory"/> for <paramref name="kind"/> (a later registration replaces an earlier one).</summary>
    public DebriefControllers Register(string kind, Func<IDebriefController> factory)
    {
        _kinds[kind ?? throw new ArgumentNullException(nameof(kind))] = factory ?? throw new ArgumentNullException(nameof(factory));
        return this;
    }

    /// <summary>A NEW controller for <paramref name="debrief"/> ?? <paramref name="area"/>, the generic one when neither names a registered kind.</summary>
    public IDebriefController For(string? debrief, string? area)
    {
        if (debrief is { Length: > 0 } d && _kinds.TryGetValue(d, out var byDebrief)) return byDebrief();
        if (area is { Length: > 0 } a && _kinds.TryGetValue(a, out var byArea)) return byArea();
        return _generic();
    }

    /// <summary>The registry the editor builds: the generic body over <paramref name="trainee"/> (the existing <c>TraineeDebriefWindow</c>) and the marksmanship controller.</summary>
    public static DebriefControllers Standard(Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> trainee)
        => new DebriefControllers(() => new GenericDebriefController(trainee)).Register(MarksmanshipDebriefController.KindName, () => new MarksmanshipDebriefController()).Register(EngagementDebriefController.KindName, () => new EngagementDebriefController()).Register(FireControlDebriefController.KindName, () => new FireControlDebriefController()).Register(DroneDebriefController.KindName, () => new DroneDebriefController());
}

/// <summary>⭐ U-2 (§5e) — today's T6 body, moved: draws the existing trainee debrief's content, nothing else. Behaviour identical to the screen's old direct call.</summary>
public sealed class GenericDebriefController : IDebriefController
{
    private readonly Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> _window;
    public GenericDebriefController(Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> window) => _window = window ?? throw new ArgumentNullException(nameof(window));
    public string Kind => "generic";
    public bool ShowsHits => false;
    public void Begin(DebriefRun run) { }
    public void Draw(Vector2 size) => _window()?.DrawContent();
    public double? TakeReplay() => null;
    public DebriefSummary Summary() => DebriefSummary.None;
}

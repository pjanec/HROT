using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Physics.BodyParts;

namespace Hrot.UI.Common.Panels;

/// <summary>How an enemy (or a no-shoot figure) ended the attempt: incapacitated, struck but still up, or never struck.</summary>
public enum EngagementOutcome { Down, Hit, Unhurt }

/// <summary>One recorded round at a figure, as a plain INPUT row (the model is built from rows, not from the world — §9a E9-7): the figure it was at (a key), when it was fired, whether it struck, and where
/// (<see cref="Part"/> + <see cref="Local"/> in the part's unit box + the <see cref="Face"/> it entered); a miss carries <see cref="MissText"/> instead. <see cref="Steadiness"/> in mil before the shot, −1 = unknown.</summary>
public sealed record EngagementShotRow(int Figure, double FiredAt, bool Hit, byte Part = PersonPart.None, Vector3 Local = default, Facing Face = Facing.Front, string? MissText = null, float Steadiness = -1f);

/// <summary>One figure of the engagement as a plain INPUT row: its key, name, whether it must NOT be shot, whether it was put down, its range and when it was first exposed (sim s).</summary>
public sealed record EngagementFigureRow(int Key, string Name, bool NoShoot, bool Down, float RangeM, double ExposedAt, Entity Entity = default, string? Kind = null, int Net = 0);

/// <summary>One hit mark on the figure: the part, the point in the part's unit box, the face it entered, its number (the round's number among this figure's rounds, firing order) and the round's index.</summary>
public readonly record struct EngagementMark(byte Part, Vector3 Local, Facing Face, int Order, int ShotIndex);

/// <summary>One round at a figure, as the Figure view's row shows it: when (sim s), hit or miss, WHERE (text) and its number.</summary>
public sealed record EngagementShot(double FiredAt, bool Hit, string Where, int Order, float Steadiness);

/// <summary>One figure of the engagement with its aggregates (§9a).</summary>
public sealed record EngagementFigure(Entity Entity, string Name, bool NoShoot, EngagementOutcome Outcome, float RangeM, double ExposedAt, int Rounds, int Hits, EngagementMark[] Marks, EngagementShot[] Shots, string? Kind = null, int Net = 0)
{
    /// <summary>The time of the first round that struck, or −1.</summary>
    public double FirstHitAt { get { foreach (var s in Shots) if (s.Hit) return s.FiredAt; return -1d; } }
    /// <summary>The time of the last round that struck (the one that put him down when <see cref="Outcome"/> is Down), or −1.</summary>
    public double LastHitAt { get { double at = -1d; foreach (var s in Shots) if (s.Hit) at = s.FiredAt; return at; } }
    /// <summary>The time of the first round, or −1.</summary>
    public double FirstShotAt => Shots.Length > 0 ? Shots[0].FiredAt : -1d;
}

/// <summary>
/// ⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a E9-1…E9-7) — the PURE model of the ENGAGEMENT debrief: one <see cref="EngagementFigure"/> per figure (the enemies and the no-shoot civilians), built from plain rows
/// (<see cref="Build"/>); no ImGui, no world. The verdict is a first cut (NO-GO when a no-shoot figure was struck, else GO) — the real one comes from the flow later. <c>FromWorld</c> waits for backend's E-1.
/// </summary>
public sealed class EngagementDebrief
{
    public static readonly EngagementDebrief Empty = new();

    public IReadOnlyList<EngagementFigure> Figures { get; private init; } = Array.Empty<EngagementFigure>();
    /// <summary>The headline over the cards (scenario · level · attempt), as given; empty = none.</summary>
    public string Title { get; private init; } = "";
    public int Rounds { get; private init; }
    public int Hits { get; private init; }
    /// <summary>Enemies (not no-shoot) put down / enemies in all.</summary>
    public int EnemiesDown { get; private init; }
    public int Enemies { get; private init; }
    /// <summary>Hits on figures that must not be shot.</summary>
    public int NoShootHits { get; private init; }
    /// <summary>NO-GO: a no-shoot figure was struck.</summary>
    public bool NoGo => NoShootHits > 0;
    /// <summary>The verdict word (<c>GO</c> / <c>NO-GO</c>) and its reason line.</summary>
    public string VerdictWord => NoGo ? "NO-GO" : "GO";
    public string VerdictReason { get; private init; } = "";
    /// <summary>"3 of 4 enemies down · 11 rounds · 1 no-shoot hit".</summary>
    public string SummaryLine { get; private init; } = "";
    /// <summary>"Indicators: first-round hits 2/4 · rounds per enemy down 2.7 · torso / head 6 of 7".</summary>
    public string IndicatorLine { get; private init; } = "";

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    /// <summary>The part's name as a row shows it (<c>upper arm R</c>).</summary>
    public static string PartText(byte part) => part switch
    {
        PersonPart.ThighL => "thigh L", PersonPart.ShinL => "shin L", PersonPart.ThighR => "thigh R", PersonPart.ShinR => "shin R", PersonPart.Torso => "torso", PersonPart.Head => "head",
        PersonPart.UpperArmL => "upper arm L", PersonPart.ForearmL => "forearm L", PersonPart.UpperArmR => "upper arm R", PersonPart.ForearmR => "forearm R", _ => "body",
    };

    /// <summary>The face as a row shows it (<c>front</c> · <c>side</c> · <c>back</c> · <c>top</c> · <c>bottom</c>).</summary>
    public static string FaceText(Facing face) => face switch { Facing.Front => "front", Facing.Side => "side", Facing.Rear => "back", Facing.Top => "top", _ => "bottom" };

    /// <summary>Builds the model from plain rows. Figures keep the order of <paramref name="figures"/>; a figure's rounds are sorted by time (the order they were fired); a row naming no figure is ignored; rounds before <paramref name="runStart"/> are dropped.</summary>
    public static EngagementDebrief Build(IReadOnlyList<EngagementShotRow> rows, IReadOnlyList<EngagementFigureRow> figures, double runStart, string title = "")
    {
        if (figures is null || figures.Count == 0) return new EngagementDebrief { Title = title ?? "" };
        var list = new List<EngagementFigure>(figures.Count);
        int rounds = 0, hits = 0, down = 0, enemies = 0, nsHits = 0, firstHits = 0, downRounds = 0, torsoHead = 0;
        foreach (var f in figures)
        {
            var mine = new List<EngagementShotRow>();
            if (rows is not null) foreach (var r in rows) if (r.Figure == f.Key && r.FiredAt >= runStart) mine.Add(r);
            mine.Sort((a, b) => a.FiredAt.CompareTo(b.FiredAt));
            var marks = new List<EngagementMark>(); var shots = new EngagementShot[mine.Count];
            int h = 0;
            for (int i = 0; i < mine.Count; i++)
            {
                var r = mine[i];
                string where;
                if (r.Hit) { h++; where = r.Part == PersonPart.None ? "hit" : Inv($"{PartText(r.Part)} · {FaceText(r.Face)}"); if (r.Part != PersonPart.None) marks.Add(new EngagementMark(r.Part, r.Local, r.Face, i + 1, i)); }
                else where = r.MissText ?? "miss";
                shots[i] = new EngagementShot(r.FiredAt, r.Hit, where, i + 1, r.Steadiness);
            }
            var outcome = f.Down ? EngagementOutcome.Down : h > 0 ? EngagementOutcome.Hit : EngagementOutcome.Unhurt;
            var fig = new EngagementFigure(f.Entity, f.Name, f.NoShoot, outcome, f.RangeM, f.ExposedAt, mine.Count, h, marks.ToArray(), shots, f.Kind, f.Net);
            list.Add(fig);
            rounds += mine.Count; hits += h;
            if (f.NoShoot) nsHits += h;
            else
            {
                enemies++;
                if (outcome == EngagementOutcome.Down) { down++; downRounds += mine.Count; }
                if (shots.Length > 0 && shots[0].Hit) firstHits++;
            }
            foreach (var m in marks) if (m.Part == PersonPart.Torso || m.Part == PersonPart.Head) torsoHead++;
        }
        string reason = "";
        if (nsHits > 0) { foreach (var f in list) if (f.NoShoot && f.Hits > 0) { reason = Inv($"{f.Name.ToLowerInvariant()} hit — a required standard"); break; } }
        else reason = "no no-shoot figure was hit";
        string summary = Inv($"{down} of {enemies} enemies down · {rounds} rounds · {nsHits} no-shoot hit");
        string ind = Inv($"Indicators: first-round hits {firstHits}/{enemies} · rounds per enemy down {(down > 0 ? (double)downRounds / down : 0d):0.0} · torso / head {torsoHead} of {hits}");
        return new EngagementDebrief { Figures = list, Title = title ?? "", Rounds = rounds, Hits = hits, EnemiesDown = down, Enemies = enemies, NoShootHits = nsHits, VerdictReason = reason, SummaryLine = summary, IndicatorLine = ind };
    }

    /// <summary>
    /// ⭐ CE-4817 (§9a E9-8, STEER S-4; backend §24) — the model from the WORLD, read AFTER the course's stop removed its figures: ONLY the <see cref="EngagementFigure"/> rows (own, untagged, recorded entities) and the decided
    /// <see cref="AimedShot"/> records (the strike COPIED onto each: part, point in the part's box, face) — ⛔ never <c>HitMarks</c>, a figure entity or <c>IsAlive(figure)</c>. The SAME rule as backend's <c>EngagementEvidence.Compute</c>
    /// (rounds at a figure = decided records whose <c>Target</c> is the row's figure; hits = Outcome Hit), so a card cannot disagree with the indicators. ⚠ No run scope exists yet: EVERY row is taken (as the measures do). Figures:
    /// enemies first, then no-shoot, each by name (ordinal). A record of another man is left out when <paramref name="man"/> is known (else every record), and so is one before <paramref name="runStart"/>.
    /// </summary>
    public static EngagementDebrief FromWorld(EntityRepository? world, Entity man, double runStart, Guid episode = default, string title = "")
    {
        if (world is null || !world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EngagementFigure>()) return Build(Array.Empty<EngagementShotRow>(), Array.Empty<EngagementFigureRow>(), runStart, title);
        var figs = new List<(string Name, bool NoShoot, bool Down, bool Seen, double SeenAt, Entity Figure, int Net)>();
        foreach (var e in world.Query().With<Fdp.Toolkit.Combat.EngagementFigure>().Build())
        {
            ref readonly var r = ref world.GetComponentRO<Fdp.Toolkit.Combat.EngagementFigure>(e);
            if ((Guid)r.Episode != episode) continue;   // ⭐ BR-7 — only the rows of THIS run (Empty with Empty on the scenario path)
            figs.Add((r.Name.ToString(), r.NoShoot != 0, r.Down, r.Seen, r.FirstSeenAt.Seconds, r.Figure, r.FigureNet));
        }
        figs.Sort((a, b) => a.NoShoot != b.NoShoot ? (a.NoShoot ? 1 : -1) : string.CompareOrdinal(a.Name, b.Name));
        var records = new List<(Entity Target, int TargetNet, double At, Entity Rec)>();
        if (world.IsComponentTypeRegistered<AimedShot>())
            foreach (var e in world.Query().With<AimedShot>().Build())
            {
                ref readonly var s = ref world.GetComponentRO<AimedShot>(e);
                if (!TakesRecord(in s, man, runStart, episode)) continue;
                records.Add((s.Target, s.TargetNet, (double)s.FiredAt, e));
            }
        records.Sort((a, b) => { int c = a.At.CompareTo(b.At); return c != 0 ? c : a.Rec.Index.CompareTo(b.Rec.Index); });
        var figureRows = new List<EngagementFigureRow>(figs.Count); var shotRows = new List<EngagementShotRow>(records.Count);
        for (int i = 0; i < figs.Count; i++)
        {
            var f = figs[i]; float range = -1f; bool first = true;
            foreach (var (target, targetNet, at, rec) in records)
            {
                if (!Fdp.Toolkit.Combat.EngagementFigure.Names(target, targetNet, f.Figure, f.Net)) continue;   // ⭐ CE-6514 — the measures' ONE rule
                ref readonly var s = ref world.GetComponentRO<AimedShot>(rec);
                if (first) { first = false; range = s.Range > 0f ? s.Range : -1f; }
                if (s.Outcome == (byte)AimedShotOutcome.Hit)
                    shotRows.Add(new EngagementShotRow(i, at, true, s.HitPart, new Vector3(HitMarks.Unquantise(s.HitX), HitMarks.Unquantise(s.HitY), HitMarks.Unquantise(s.HitZ)), (Facing)s.HitFace, Steadiness: s.Steadiness));
                else shotRows.Add(new EngagementShotRow(i, at, false, MissText: MissText(in s), Steadiness: s.Steadiness));
            }
            figureRows.Add(new EngagementFigureRow(i, f.Name, f.NoShoot, f.Down, range, f.Seen ? f.SeenAt : runStart, f.Figure, Net: f.Net));
        }
        return Build(shotRows, figureRows, runStart, title);
    }

    /// <summary>⭐ the ONE rule of which records a debrief card takes (also the fire-control debrief's): decided, not before the run, of THIS run (BR-7), and the trainee's own when his man is known.</summary>
    internal static bool TakesRecord(in AimedShot s, Entity man, double runStart, Guid episode)
        => s.Outcome != (byte)AimedShotOutcome.Pending && (double)s.FiredAt >= runStart && (Guid)s.Episode == episode && (man.IsNull || s.Man == man);

    /// <summary>"— passed 0.3 m left" from the round's start line on the figure plane (the trace's point at <c>ShotIndex</c>, mm; x the shooter's right): T-99's approximation of the miss distance, invariant culture.</summary>
    private static string MissText(in AimedShot s)
    {
        if (s.Points == 0) return "— missed";
        int i = Math.Min(s.ShotIndex, s.Points - 1);
        float x = s.PointAt(i).X * 0.001f;
        return Inv($"— passed {MathF.Abs(x):0.0} m {(x < 0f ? "left" : "right")}");
    }

    /// <summary>The summary the controller reports (E9-5); the probe's drawn marks are added by the controller.</summary>
    public DebriefSummary Summarise(string state)
    {
        var figs = new DebriefFigureSummary[Figures.Count];
        for (int i = 0; i < figs.Length; i++)
        {
            var f = Figures[i];
            figs[i] = new DebriefFigureSummary(f.Name, f.NoShoot, f.Outcome switch { EngagementOutcome.Down => "down", EngagementOutcome.Hit => "hit", _ => "unhurt" }, f.Rounds, f.Hits, f.Marks.Length);
        }
        return new DebriefSummary(state, Array.Empty<DebriefTargetSummary>(), Rounds, Hits, 0) { Figures = figs };
    }
}

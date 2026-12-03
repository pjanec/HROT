using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.ScenarioRules;
using Hrot.UI.Common.Rules;
using Fdp.Toolkit.Physics.BodyParts;
using Hrot.UI.Common.Panels;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a) — the PURE engagement model and the controller's STATE MACHINE, from hand-made rows like the mockup (3 enemies and a civilian; no world, no GL): per figure the rounds, hits, outcome and
/// the marks' firing order; the civilian's hit ⇒ NO-GO first; <c>TakeReplay</c> (a card: his first round − 2 s; a row: its FiredAt − 2 s; from exposure: his ExposedAt; never before the run's start; one-shot); <c>Summary().Figures</c>.
/// 🔴 Red-proof (compiles): the card's watch taken from the first HIT instead of the first ROUND ⇒ the replay row goes red.
/// </summary>
public sealed class EngagementDebriefTests
{
    public const double RunStart = 100d;

    /// <summary>Enemy 1 down 2/2 (exposed at the run's start); Enemy 2 down 3/4 (the mockup's T12 rounds: torso hit, a miss, torso hit, upper arm R from BEHIND); Enemy 3 hit 1/3; a civilian hit 1.</summary>
    public static (List<EngagementShotRow> Rows, List<EngagementFigureRow> Figures) Rows()
    {
        var figs = new List<EngagementFigureRow>
        {
            new(1, "Enemy 1", false, true, 42f, 100.0), new(2, "Enemy 2", false, true, 65f, 110.0), new(3, "Enemy 3", false, false, 90f, 120.0), new(4, "Civilian", true, false, 38f, 130.0),
        };
        var rows = new List<EngagementShotRow>
        {
            new(1, 102.5, true, PersonPart.Head, new Vector3(0.1f, 0f, 0.1f), Facing.Front), new(1, 101.8, true, PersonPart.Torso, new Vector3(0f, 0.2f, 0.1f), Facing.Front),           // out of order on purpose
            new(2, 113.4, true, PersonPart.Torso, new Vector3(0f, -0.3f, 0.2f), Facing.Front, Steadiness: 0.9f), new(2, 113.9, false, MissText: "— passed 0.3 m left"),
            new(2, 114.3, true, PersonPart.Torso, new Vector3(0f, 0.2f, -0.1f), Facing.Front), new(2, 115.0, true, PersonPart.UpperArmR, new Vector3(0f, 0f, 0f), Facing.Rear),
            new(3, 124.0, false, MissText: "— passed 0.6 m low"), new(3, 125.1, true, PersonPart.ThighR, new Vector3(0f, 0f, 0.2f), Facing.Front), new(3, 127.0, false, MissText: "— passed 0.4 m right"),   // his FIRST round missed
            new(4, 131.0, true, PersonPart.Torso, new Vector3(-0.2f, 0.1f, 0f), Facing.Front),
            new(1, 50.0, true, PersonPart.Torso, Vector3.Zero, Facing.Front),   // BEFORE the run: dropped
            new(9, 105.0, true, PersonPart.Torso, Vector3.Zero, Facing.Front),  // no such figure: ignored
        };
        return (rows, figs);
    }

    [Fact]
    public void PerFigure_Rounds_Hits_Outcome_AndTheMarksInFiringOrder()
    {
        var (rows, figs) = Rows();
        var m = EngagementDebrief.Build(rows, figs, RunStart, "Compound clearance · Expert");
        Assert.Equal(4, m.Figures.Count);
        var e1 = m.Figures[0]; var e2 = m.Figures[1]; var e3 = m.Figures[2]; var c = m.Figures[3];
        Assert.Equal((2, 2, EngagementOutcome.Down), (e1.Rounds, e1.Hits, e1.Outcome));
        Assert.Equal((4, 3, EngagementOutcome.Down), (e2.Rounds, e2.Hits, e2.Outcome));
        Assert.Equal((3, 1, EngagementOutcome.Hit), (e3.Rounds, e3.Hits, e3.Outcome));
        Assert.Equal((1, 1, EngagementOutcome.Hit), (c.Rounds, c.Hits, c.Outcome)); Assert.True(c.NoShoot); Assert.False(e1.NoShoot);
        // firing order: Enemy 1's torso round (101.8) is number 1, the head round (102.5) number 2
        Assert.Equal(new[] { PersonPart.Torso, PersonPart.Head }, new[] { e1.Marks[0].Part, e1.Marks[1].Part }); Assert.Equal(new[] { 1, 2 }, new[] { e1.Marks[0].Order, e1.Marks[1].Order });
        // Enemy 2: marks 1, 3, 4 (the miss was round 2); the upper arm R round entered from behind
        Assert.Equal(new[] { 1, 3, 4 }, Array.ConvertAll(e2.Marks, x => x.Order)); Assert.Equal(Facing.Rear, e2.Marks[2].Face);
        Assert.True(StandardFigure.Place(e2.Marks[2].Part, e2.Marks[2].Local, e2.Marks[2].Face).Back); Assert.False(StandardFigure.Place(e2.Marks[0].Part, e2.Marks[0].Local, e2.Marks[0].Face).Back);
        Assert.Equal(new[] { "torso · front", "— passed 0.3 m left", "torso · front", "upper arm R · back" }, Array.ConvertAll(e2.Shots, s => s.Where));
        Assert.Equal(new[] { true, false, true, true }, Array.ConvertAll(e2.Shots, s => s.Hit));
        Assert.Equal(113.4, e2.FirstHitAt); Assert.Equal(115.0, e2.LastHitAt); Assert.Equal((1, 2), (e3.Marks[0].ShotIndex, e3.Marks[0].Order)); Assert.Equal(125.1, e3.FirstHitAt); Assert.Equal(124.0, e3.FirstShotAt);
    }

    [Fact]
    public void ACiviliansHit_IsNoGoFirst_AndTheSummaryLineCountsIt()
    {
        var (rows, figs) = Rows();
        var m = EngagementDebrief.Build(rows, figs, RunStart);
        Assert.True(m.NoGo); Assert.Equal("NO-GO", m.VerdictWord); Assert.Equal("civilian hit — a required standard", m.VerdictReason);
        Assert.Equal("2 of 3 enemies down · 10 rounds · 1 no-shoot hit", m.SummaryLine);
        Assert.StartsWith("Indicators: first-round hits 2/3", m.IndicatorLine);   // Enemy 3's first round missed
        // without the civilian's round: GO
        rows.RemoveAll(r => r.Figure == 4);
        var go = EngagementDebrief.Build(rows, figs, RunStart);
        Assert.False(go.NoGo); Assert.Equal("GO", go.VerdictWord); Assert.Equal(EngagementOutcome.Unhurt, go.Figures[3].Outcome); Assert.Equal(0, go.NoShootHits);
    }

    [Fact]
    public void TakeReplay_CardRowExposure_NeverBeforeTheRunStart_OneShot()
    {
        var (rows, figs) = Rows();
        var c = new EngagementDebriefController();
        c.Load(EngagementDebrief.Build(rows, figs, RunStart), RunStart);
        Assert.Null(c.TakeReplay());
        c.WatchCard(1); Assert.Equal(113.4, c.Summary().SeekShotAt); Assert.Equal(113.4 - 2.0, c.TakeReplay());   // the cue flow(n).review.lead = the round's FiredAt − the review's start = 2 s                 // Enemy 2: his first ROUND (a hit here) − 2 s
        Assert.Null(c.TakeReplay());                                               // one-shot
        c.WatchCard(2); Assert.Equal(124.0 - 2.0, c.TakeReplay());                 // Enemy 3: his first ROUND (a MISS) − 2 s, not his first hit
        c.WatchCard(0); Assert.Equal(RunStart, c.TakeReplay());                    // 101.8 − 2 = 99.8: never before the run's start
        c.SeekRow(0); Assert.Null(c.TakeReplay());                                 // a row needs the Figure view
        c.OpenFigure(1); Assert.Equal(EngagementDebriefController.View.Figure, c.State); Assert.Equal("figure", c.Summary().State);
        c.SeekRow(1); Assert.Equal(113.9 - 2.0, c.TakeReplay());                   // the MISS row too: its FiredAt − 2 s
        Assert.Equal(EngagementDebriefController.View.Figure, c.State); Assert.Equal(1, c.FigureIndex);   // ⭐ D-2: asking for the review leaves the opened card as it was — the station keeps THIS controller through the review (TheTrainingFlowTests' same-instance rail), so Back lands here
        Assert.Equal(113.9, c.Summary().SeekShotAt);
        c.SeekRow(3); Assert.Equal(115.0 - 2.0, c.TakeReplay());
        c.WatchFromExposure(); Assert.Equal(110.0, c.TakeReplay());                // his ExposedAt
        c.OpenFigure(0); c.WatchFromExposure(); Assert.Equal(RunStart, c.TakeReplay());   // exposed at the run's start
        c.ToOverview(); Assert.Equal(EngagementDebriefController.View.Overview, c.State); Assert.Equal("overview", c.Summary().State);
        c.WatchFromExposure(); Assert.Null(c.TakeReplay());                        // only from the Figure view
        c.SeekRow(0); Assert.Null(c.TakeReplay());
        // a figure with no round has no card watch
        var none = EngagementDebrief.Build(new List<EngagementShotRow>(), figs, RunStart); c.Load(none, RunStart); c.WatchCard(0); Assert.Null(c.TakeReplay());
    }

    [Fact]
    public void Summary_Figures_MatchTheModel_AndTheMarkErrorIsUnknownUntilDrawn()
    {
        var (rows, figs) = Rows();
        var c = new EngagementDebriefController();
        Assert.Same(DebriefSummary.None, c.Summary());   // before Begin / Load
        c.Load(EngagementDebrief.Build(rows, figs, RunStart), RunStart);
        var s = c.Summary();
        Assert.Equal(10, s.Rounds); Assert.Equal(7, s.Hits); Assert.Empty(s.Targets);
        var f = s.Figures!; Assert.Equal(4, f.Length);
        Assert.Equal(new[] { "Enemy 1", "Enemy 2", "Enemy 3", "Civilian" }, Array.ConvertAll(f, x => x.Name));
        Assert.Equal(new[] { "down", "down", "hit", "hit" }, Array.ConvertAll(f, x => x.Outcome));
        Assert.Equal(new[] { false, false, false, true }, Array.ConvertAll(f, x => x.NoShoot));
        Assert.Equal(new[] { 2, 4, 3, 1 }, Array.ConvertAll(f, x => x.Rounds)); Assert.Equal(new[] { 2, 3, 1, 1 }, Array.ConvertAll(f, x => x.Hits)); Assert.Equal(new[] { 2, 3, 1, 1 }, Array.ConvertAll(f, x => x.Marks));
        Assert.All(f, x => Assert.Equal(-1f, x.MarkErrorPx));   // nothing drawn yet
        // Begin with no world data ⇒ the empty model (E1 is not there yet)
        c.Begin(new DebriefRun(null, default, RunStart, "engagement")); Assert.Empty(c.Summary().Figures!); Assert.Empty(c.Model.Figures);
    }

    /// <summary>
    /// ⭐ CE-4817 (task 29) — T11's indicator line is the REAL measures (backend's E-2): <c>Begin</c> reads the world's marked measures ONCE through the shared <see cref="DebriefIndicators"/> reader (the marksmanship debrief's), HIS first
    /// (subject = the man), in tree order, each as name + <see cref="IndicatorBars.ValueText"/>; an unmarked measure and another man's are not listed; with no world / no marked measure the model's own line stays.
    /// 🔴 Red-proof (compiles): <c>Begin</c> not reading the world ⇒ the line is the model's ⇒ the first row goes red.
    /// </summary>
    [Fact]
    public void TheIndicatorLine_ListsTheMarkedMeasuresOfTheWorld_AtBegin()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<ObjectiveStatus>(); w.RegisterComponent<ObjectiveLinks>(); w.RegisterComponent<EntityInfo>();
        Entity Man(int id) { var e = w.CreateEntity(); w.AddComponent(e, new NetworkIdentity(id)); w.AddComponent(e, new EntityInfo { Name = new FixedString64("man" + id), ForceId = ForceId.Friend }); return e; }
        var man = Man(1); Man(2);
        var marks = IndicatorMarks.Of(w);
        Entity Measure(int id, string title, int subject, float value, IndicatorMark? mark)
        {
            var e = w.CreateEntity(); w.AddComponent(e, new NetworkIdentity(id));
            w.AddComponent(e, new ObjectiveStatus { Title = new FixedString64(title), Kind = new FixedString32("Sample"), Role = ObjectiveRole.Measure, State = ObjectiveState.Active, Owner = ForceId.Friend, Scored = 1, Value = value });
            w.AddComponent(e, new ObjectiveLinks { Parent = new EntityRef(0), Subject = new EntityRef(subject) });
            if (mark is { } m) marks.Seed(e, m);
            return e;
        }
        Measure(50, "First-round hit ratio", 1, 0.5f, new IndicatorMark("first-round", "First-round hits", "circle-dot", "ratio", 1f, 0f, true));
        Measure(51, "Rounds per down", 1, 2.7f, new IndicatorMark("per-down", "Rounds per enemy down", "bullseye", "", 2f, 6f, true));
        Measure(52, "Torso / head share", 1, 0.857f, new IndicatorMark("torso-head", "Torso / head share", "bullseye", "ratio", 1f, 0f, true));
        Measure(53, "Exposure", 1, 14f, new IndicatorMark("exposure", "Exposure", "stopwatch", "s", 5f, 30f, true));
        Measure(54, "Unmarked", 1, 9f, null);                                                                        // no mark ⇒ not an indicator
        Measure(55, "His", 2, 0.1f, new IndicatorMark("other", "Other man's", "hand", "ratio", 1f, 0f, true));         // another man's ⇒ not listed
        var c = new EngagementDebriefController();
        c.Begin(new DebriefRun(w, man, RunStart, "engagement"));
        Assert.Equal(new[] { "First-round hits", "Rounds per enemy down", "Torso / head share", "Exposure" }, c.Indicators.Select(i => i.Name).ToArray());
        Assert.Equal("Indicators: First-round hits 50 % · Rounds per enemy down 2.7 · Torso / head share 86 % · Exposure 0:14", c.IndicatorLine);
        // a hand-made model fed afterwards keeps the world's line (the indicators are the attempt's, not the model's)
        var (rows, figs) = Rows();
        c.Load(EngagementDebrief.Build(rows, figs, RunStart), RunStart);
        Assert.StartsWith("Indicators: First-round hits 50 %", c.IndicatorLine);
        Assert.Equal(4, c.Indicators.Count);
        // no world ⇒ the model's own line (the rails' hand-made path)
        var d = new EngagementDebriefController();
        d.Begin(new DebriefRun(null, default, RunStart, "engagement")); Assert.Empty(d.Indicators);
        d.Load(EngagementDebrief.Build(rows, figs, RunStart), RunStart);
        Assert.StartsWith("Indicators: first-round hits 2/3", d.IndicatorLine);
        // a world with rules but NO marked measure ⇒ the model's line too
        using var w2 = new EntityRepository(); w2.RegisterComponent<NetworkIdentity>(); w2.RegisterComponent<ObjectiveStatus>(); w2.RegisterComponent<ObjectiveLinks>();
        var e2 = new EngagementDebriefController(); e2.Begin(new DebriefRun(w2, default, RunStart, "engagement")); e2.Load(EngagementDebrief.Build(rows, figs, RunStart), RunStart);
        Assert.Empty(e2.Indicators); Assert.StartsWith("Indicators: first-round hits 2/3", e2.IndicatorLine);
    }

    [Fact]
    public void TheRegistry_ReturnsTheEngagementController_ForItsKind_AndMarksmanshipIsUnchanged()
    {
        var reg = DebriefControllers.Standard(() => null);
        Assert.IsType<EngagementDebriefController>(reg.For("engagement", "marksmanship"));      // the debrief kind wins over the area
        Assert.IsType<EngagementDebriefController>(reg.For(null, "engagement"));
        Assert.IsType<MarksmanshipDebriefController>(reg.For(null, "marksmanship"));
        Assert.IsType<GenericDebriefController>(reg.For(null, "navigation"));
        Assert.Null(new MarksmanshipDebriefController().Summary().Figures);                      // marksmanship leaves Figures null
    }
}

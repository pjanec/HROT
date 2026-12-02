using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.Panels;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ U-2 (docs/designs/training/DESIGN_Marksmanship_Training.md §5e, U2-3 / U2-4) — the PURE model of the marksmanship debrief and the controller's STATE MACHINE (no GL, no frame): the run's <see cref="AimedShot"/>s grouped by target in firing order,
/// filtered to the trainee's man and to the run; per target hits, points, group (the largest pairwise distance between hits), centre (their mean), the miss bias; the totals; and Overview → TargetView → ShotCard with ◀ ▶ and the replay a click asks for
/// (the string's first shot or a shot's FiredAt − 2 s, one-shot). 🔴 Red-proof (compiles): the group taken as the distance from the centre instead of the largest pairwise distance ⇒ the group row goes red.
/// </summary>
public sealed class MarksmanshipDebriefTests
{
    private readonly EntityRepository _w = new();
    private readonly Entity _faceA, _faceB, _man, _other;

    public MarksmanshipDebriefTests()
    {
        _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<TkbIdentity>(); _w.RegisterComponent<AimedShot>(); _w.RegisterComponent<EntityInfo>();
        _w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());
        _faceA = Face(2023, 0f, "Lane 1");
        _faceB = Face(2024, 10f, null);
        _man = _w.CreateEntity(); _other = _w.CreateEntity();
    }

    private Entity Face(int type, float y, string? name)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new SimTransform { Position = new Vector3(0f, y, 0f), Rotation = Quaternion.Identity });
        _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
        if (name is not null) _w.AddComponent(e, new EntityInfo { Name = name });
        return e;
    }

    private void Shot(Entity man, Entity target, double at, short x, short y, short score, bool hit = true, int points = 15)
    {
        var s = new AimedShot { Man = man, Target = target, FiredAt = (SimInstant)at, FaceX = x, FaceY = y, Score = score, Zone = (short)(hit ? 0 : -2), Outcome = hit ? AimedShotOutcome.Hit : AimedShotOutcome.Miss, ReactionTime = -1f, Steadiness = 0.5f };
        for (int i = 0; i < points; i++) s.AddPoint((x + i) * 0.001f, y * 0.001f, false);
        var e = _w.CreateEntity(); _w.AddComponent(e, s);
    }

    private void Fill()
    {
        Shot(_man, _faceA, 1.0, 0, 0, 10);                      // before the run
        Shot(_man, _faceA, 6.0, 40, 30, 8);                     // entered out of order on purpose: firing order is by FiredAt
        Shot(_man, _faceA, 5.0, 10, 0, 10);
        Shot(_man, _faceA, 7.0, 300, 0, 0, hit: false);         // a miss
        Shot(_other, _faceA, 5.5, 5, 5, 10);                    // another shooter
        Shot(_man, _faceB, 8.0, 0, 0, 10);
    }

    [Fact]
    public void PerTarget_FiringOrder_HitsPoints_Group_Centre_Bias()
    {
        Fill();
        var d = MarksmanshipDebrief.Build(_w, _man, since: 2d);
        Assert.Equal(2, d.Targets.Count);
        var a = d.Targets[0];                                                                      // fired at first (t 5), then B (t 8)
        Assert.Equal(("Lane 1", 3, 2, 18), (a.Name, a.Rounds, a.Hits, a.Points));
        Assert.Equal(new[] { 1, 2, 3 }, new[] { a.Shots[0].Number, a.Shots[1].Number, a.Shots[2].Number });
        Assert.Equal(new[] { 5.0, 6.0, 7.0 }, new[] { a.Shots[0].FiredAt, a.Shots[1].FiredAt, a.Shots[2].FiredAt });   // firing order
        Assert.Equal(new[] { true, true, false }, new[] { a.Shots[0].Hit, a.Shots[1].Hit, a.Shots[2].Hit });
        Assert.Equal(MathF.Sqrt(30f * 30f + 30f * 30f), a.GroupMm, 0.01f);                         // the two hits (10, 0) and (40, 30): the miss is no part of the group
        Assert.Equal(new Vector2(25f, 15f), a.CentreMm);                                           // the mean of the HITS
        Assert.Equal(new Vector2(25f, 15f).Length(), a.BiasMm, 0.01f);
        Assert.Equal(15, a.Shots[0].TracePoints);                                                  // the trace is kept for Show aim
        var b = d.Targets[1];
        Assert.Equal(("Target 2", 1, 1, 10, 0f), (b.Name, b.Rounds, b.Hits, b.Points, b.GroupMm)); // no EntityInfo ⇒ a numbered name; one hit ⇒ no group
        Assert.Equal((4, 3, 28), (d.Rounds, d.Hits, d.Points));
        Assert.Equal(2023, a.Type); Assert.NotNull(a.Face);
    }

    [Fact]
    public void TheManFilter_AndTheSinceFilter_AndNoMan_TakesEveryRecordOfTheRun()
    {
        Fill();
        Assert.Equal(4, MarksmanshipDebrief.Build(_w, _man, 2d).Rounds);
        Assert.Equal(5, MarksmanshipDebrief.Build(_w, _man, 0d).Rounds);                           // the record before the run is the run's when `since` says so
        Assert.Equal(1, MarksmanshipDebrief.Build(_w, _other, 2d).Rounds);                         // another man's own debrief
        Assert.Equal(5, MarksmanshipDebrief.Build(_w, Entity.Null, 2d).Rounds);                    // no man known: every record of the run (a lane has one shooter)
        Assert.Empty(MarksmanshipDebrief.Build(_w, _man, 100d).Targets);
        Assert.Empty(MarksmanshipDebrief.Build(null, _man, 0d).Targets);
    }

    [Fact]
    public void ASummary_CarriesTheTargetRowsAndTheTotals()
    {
        Fill();
        var s = MarksmanshipDebrief.Build(_w, _man, 2d).Summarise("overview");
        Assert.Equal(("overview", 4, 3, 28), (s.State, s.Rounds, s.Hits, s.Points));
        Assert.Equal(("Lane 1", 3, 2, 18), (s.Targets[0].Name, s.Targets[0].Rounds, s.Targets[0].Hits, s.Targets[0].Points));
        Assert.Equal(0.5f, s.Targets[0].SteadinessMean, 0.001f);
        Assert.Equal(-1f, s.Targets[0].ReactionMean);                                               // no pop-up exposure: no reaction time
    }

    [Fact]
    public void TheController_Overview_TargetView_ShotCard_ThroughTheArrows_AndTheOneShotReplay()
    {
        Fill();
        var c = new MarksmanshipDebriefController();
        Assert.Equal(DebriefSummary.None, c.Summary());                                            // not begun
        c.Begin(new DebriefRun(_w, _man, 2d, "marksmanship"));
        Assert.Equal(("overview", 2, 4, 3, 28), (c.Summary().State, c.Summary().Targets.Length, c.Summary().Rounds, c.Summary().Hits, c.Summary().Points));
        Assert.True(c.ShowsHits); Assert.Equal("marksmanship", c.Kind);
        Assert.Null(c.TakeReplay());

        c.OpenTarget(0);
        Assert.Equal((MarksmanshipDebriefController.View.TargetView, 0), (c.State, c.TargetIndex));
        c.NextTarget(1); Assert.Equal(1, c.TargetIndex);
        c.NextTarget(1); Assert.Equal(0, c.TargetIndex);                                           // ▶ wraps
        c.NextTarget(-1); Assert.Equal(1, c.TargetIndex);                                          // ◀ wraps
        c.NextTarget(1);
        c.WatchString();
        Assert.Equal(3.0, c.TakeReplay());                                                         // the string's first shot (5 s) − 2 s
        Assert.Null(c.TakeReplay());                                                               // one-shot

        c.OpenShot(1);
        Assert.Equal((MarksmanshipDebriefController.View.ShotCard, 1, "shotCard"), (c.State, c.ShotIndex, c.Summary().State));
        c.SeekShot();
        Assert.Equal(4.0, c.TakeReplay());                                                         // that shot's FiredAt (6 s) − 2 s
        c.NextShot(1); Assert.Equal(2, c.ShotIndex); c.NextShot(1); Assert.Equal(0, c.ShotIndex); c.NextShot(-1); Assert.Equal(2, c.ShotIndex);   // the card's ◀ ▶ walk the target's shots and wrap
        c.OpenShot(1);
        c.NextTarget(1); Assert.Equal(MarksmanshipDebriefController.View.TargetView, c.State);     // moving on closes the card
        c.OpenShot(0); c.CloseShot();
        Assert.Equal("targetView", c.Summary().State);
        c.ToOverview();
        Assert.Equal("overview", c.Summary().State);
        c.OpenTarget(99); c.OpenShot(99);                                                          // out of range: nothing moves
        Assert.Equal("overview", c.Summary().State);
    }

    [Fact]
    public void AReplayNeverStartsBeforeTheRun()
    {
        Fill();
        var c = new MarksmanshipDebriefController();
        c.Begin(new DebriefRun(_w, _man, 4.5d, null));                                             // the run began at 4.5: the first shot (5 s) − 2 s would be before it
        c.OpenTarget(0); c.WatchString();
        Assert.Equal(4.5, c.TakeReplay());
    }

    [Fact]
    public void TheRegistry_ChoosesByDebriefThenArea_AndFallsBackToTheGenericBody()
    {
        var reg = DebriefControllers.Standard(() => null);
        Assert.Equal("marksmanship", reg.For(null, "marksmanship").Kind);
        Assert.Equal("marksmanship", reg.For("marksmanship", "navigation").Kind);                  // the scenario's own debrief wins over its area
        Assert.Equal("generic", reg.For(null, "navigation").Kind);
        Assert.Equal("generic", reg.For("nope", null).Kind);
        Assert.NotSame(reg.For(null, "marksmanship"), reg.For(null, "marksmanship"));              // a new instance per debrief
        Assert.False(reg.For(null, null).ShowsHits);                                               // the generic body leaves the screen's "no targets" note
    }
}

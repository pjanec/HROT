using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Hrot.UI.Common.Panels;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4825 FC-S2 (DESIGN_Fire_Control_Training §7a F7-1…F7-7) — the PURE fire-control model, from a world of rows and decided records read AFTER the figures are destroyed. It must EQUAL what backend's measures compute from the same facts
/// (the derived numbers of <c>ScenarioRulesTests.Engagement</c> FC6_ / FC7_ and the tracking ring's mean, copied here): bursts = one weapon's rounds at one figure less than 0.4 s apart (rounds ÷ bursts over the enemies = 10 / 7), exposure used = the mean
/// share of each CLOSED window before the first hit (no hit = 1, an open window not judged: 0.58333), tracking = the mean of the enemies' retained samples (32 mrad). Run scope (a second episode's rows are not this card's), the kind / plane of a target
/// from the records (F7-7 interim) and a shot's place on the plane with its over / short / left / right label (F7-2 interim).
/// 🔴 Red-proof (compiles): the burst gap test dropped in <c>FireControlDebrief</c> (every round joins the one before) ⇒ A = one burst of 6, … ⇒ 10 / 3 ⇒ the burst rail goes red.
/// </summary>
public sealed class FireControlDebriefTests
{
    private const double RunStart = 100d;

    internal static (EntityRepository W, Entity Man, Entity Gun1, Entity Gun2) World()
    {
        var w = new EntityRepository(); w.RegisterComponent<Fdp.Toolkit.Combat.EngagementFigure>(); w.RegisterComponent<AimedShot>();
        return (w, w.CreateEntity(), w.CreateEntity(), w.CreateEntity());
    }

    internal static Entity Row(EntityRepository w, string name, bool noShoot, Guid episode = default, double[]? from = null, double[]? to = null, float[]? mrad = null, double trackAt = RunStart + 5d, bool vehicle = false, (double At, float X, float Y)[]? path = null)
    {
        var fig = w.CreateEntity();
        var row = new Fdp.Toolkit.Combat.EngagementFigure { Figure = fig, Name = name, NoShoot = (byte)(noShoot ? 1 : 0), FirstSeenAt = (SimInstant)(RunStart + 1d), DownAt = (SimInstant)(-1d), Episode = new EpisodeId(episode) };
        row.Kind = vehicle ? Fdp.Toolkit.Combat.EngagementFigure.KindVehicle : Fdp.Toolkit.Combat.EngagementFigure.KindMan;
        if (path is not null) for (int i = 0; i < path.Length; i++) row.AddPath(path[i].At, path[i].X, path[i].Y);
        if (from is not null) row.SetExposure(from, to!);
        if (mrad is not null) for (int i = 0; i < mrad.Length; i++) row.AddTrack(trackAt + i * 0.25, mrad[i]);
        w.AddComponent(w.CreateEntity(), row);
        return fig;
    }

    internal static void Shot(EntityRepository w, Entity man, Entity target, double at, bool hit, Entity gun, byte part = 4, float xm = 0f, float ym = 0f, bool pending = false, Guid episode = default, int faceXmm = 0, int faceYmm = 0, Vector3? origin = null, short planeWmm = 0, short planeHmm = 0, Vector3? start = null)
    {
        var s = new AimedShot { Man = man, Target = target, FiredAt = (SimInstant)at, Shooter = gun, Range = 400f, Start = start ?? new Vector3(0f, 0f, 1.5f), PlaneW = planeWmm, PlaneH = planeHmm, PlaneOrigin = origin ?? new Vector3(2f, 400f, 1f), HitPart = hit ? part : AimedShot.NoPart,
                                Outcome = pending ? AimedShotOutcome.Pending : hit ? AimedShotOutcome.Hit : AimedShotOutcome.Miss, Episode = new EpisodeId(episode), FaceX = (short)faceXmm, FaceY = (short)faceYmm };
        if (hit) s.AddPoint(xm, ym, false);
        w.AddComponent(w.CreateEntity(), s);
    }

    /// <summary>FC7's world (derived there): A 0.10 0.20 0.30 1.00 1.10 3.00 (+ a pending), B 0.10 0.55, C two rounds 0.1 s apart from DIFFERENT weapons, a civilian K hit twice.</summary>
    private static FireControlDebrief BurstWorld()
    {
        var (w, man, g1, g2) = World(); double t = RunStart;
        var a = Row(w, "A", false); var b = Row(w, "B", false); var c = Row(w, "C", false); var k = Row(w, "K", true);
        foreach (var d in new[] { 0.10, 0.20, 0.30, 1.00, 1.10, 3.00 }) Shot(w, man, a, t + d, false, g1);
        Shot(w, man, b, t + 0.10, false, g1); Shot(w, man, b, t + 0.55, false, g1);
        Shot(w, man, c, t + 0.10, false, g1); Shot(w, man, c, t + 0.20, false, g2);
        Shot(w, man, a, t + 3.05, false, g1, pending: true);
        Shot(w, man, k, t + 0.10, true, g1); Shot(w, man, k, t + 0.15, true, g1);
        foreach (var f in new[] { a, b, c, k }) w.DestroyEntity(f);
        return FireControlDebrief.FromWorld(w, man, RunStart);
    }

    [Fact]
    public void Bursts_AreOneWeaponsRoundsAtOneFigureWithinTheGap_AndRoundsPerBurstEqualsTheMeasure()
    {
        var m = BurstWorld();
        var a = m.Targets.Single(t => t.Card.Name == "A"); var b = m.Targets.Single(t => t.Card.Name == "B"); var c = m.Targets.Single(t => t.Card.Name == "C"); var k = m.Targets.Single(t => t.Card.Name == "K");
        Assert.Equal(new[] { 3, 2, 1 }, a.Bursts.Select(x => x.Rounds));            // 0.1 0.2 0.3 | 1.0 1.1 (gap 0.7) | 3.0 ; the pending one is nothing
        Assert.Equal(new[] { 1, 1 }, b.Bursts.Select(x => x.Rounds));               // a gap of 0.45 >= 0.4
        Assert.Equal(new[] { 1, 1 }, c.Bursts.Select(x => x.Rounds));               // two weapons
        Assert.Equal(new[] { 2 }, k.Bursts.Select(x => x.Rounds));                  // a civilian's own, not an enemy's
        Assert.Equal(10f / 7f, m.RoundsPerBurst, 3);                                  // FC7: 10 rounds / 7 bursts over the ENEMIES
        Assert.Equal(new[] { 0, 0, 0, 1, 1, 2 }, a.Shots.Select(s => s.BurstIndex));
        Assert.Equal(RunStart + 0.10, a.Bursts[0].At, 6);
    }

    [Fact]
    public void ExposureUsed_IsTheMeanShareOfEachClosedWindowBeforeTheFirstHit_AnOpenOneIsNotJudged()
    {
        var (w, man, g1, _) = World(); double t = RunStart;
        var a = Row(w, "A", false, default, new[] { t + 10, t + 20 }, new[] { t + 14, t + 22 }, vehicle: true); var b = Row(w, "B", false, default, new[] { t + 30 }, new[] { t + 34 });
        var c = Row(w, "C", false, default, new[] { t + 40 }, new[] { -1d }); var k = Row(w, "K", true, default, new[] { t + 1 }, new[] { t + 2 });
        Shot(w, man, a, t + 11, true, g1, AimedShot.NoPart); Shot(w, man, b, t + 31, false, g1); Shot(w, man, b, t + 32, true, g1, AimedShot.NoPart); Shot(w, man, c, t + 41, true, g1, AimedShot.NoPart);
        foreach (var f in new[] { a, b, c, k }) w.DestroyEntity(f);
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        var ta = m.Targets.Single(x => x.Card.Name == "A"); var tb = m.Targets.Single(x => x.Card.Name == "B"); var tc = m.Targets.Single(x => x.Card.Name == "C");
        Assert.Equal(new[] { 0.25f, 1f }, ta.Windows.Select(x => x.Used));          // (11 - 10) / 4 ; a closed window with no hit = 1
        Assert.Equal(0.5f, tb.Windows[0].Used, 4);                                    // the miss at 31 is no hit; the hit at 32 = (32 - 30) / 4
        Assert.True(tc.Windows[0].Open); Assert.Equal(-1f, tc.Windows[0].Used);       // open: not judged
        Assert.Equal(0.58333f, m.ExposureUsedMean, 4);                                // FC6: (0.25 + 1 + 0.5) / 3 over the enemies' closed windows (the civilian's is not one)
        Assert.Equal(FcKind.Vehicle, ta.Kind);                                        // F7-7: the row's Kind alone (the figures are destroyed here)
    }

    [Fact]
    public void Tracking_IsTheRowsRing_AndTheMeanIsTheMeasures_OverTheEnemies()
    {
        var (w, man, g1, _) = World();
        var a = Row(w, "A", false, default, null, null, new[] { 10f, 20f, 30f }); var b = Row(w, "B", false, default, null, null, new[] { 40f, 60f }); var k = Row(w, "K", true, default, null, null, new[] { 500f });
        Shot(w, man, a, RunStart + 6d, false, g1);
        foreach (var f in new[] { a, b, k }) w.DestroyEntity(f);
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        var ta = m.Targets.Single(x => x.Card.Name == "A");
        Assert.Equal(new[] { 10f, 20f, 30f }, ta.Track.Select(s => s.Mrad)); Assert.Equal(20f, ta.TrackMeanMrad, 3);
        Assert.Equal(32f, m.TrackMeanMrad, 3);                                        // the measure's own number: (10 + 20 + 30 + 40 + 60) / 5, the civilian's 500 not an enemy's
    }

    [Fact]
    public void RunScope_ASecondEpisodesRowsAndRecordsAreNotThisCards()
    {
        var (w, man, g1, _) = World(); var epA = Guid.NewGuid(); var epB = Guid.NewGuid();
        var a = Row(w, "A1", false, epA); var b = Row(w, "B1", false, epB);
        Shot(w, man, a, RunStart + 1, true, g1, episode: epA); Shot(w, man, b, RunStart + 2, true, g1, episode: epB);
        var ma = FireControlDebrief.FromWorld(w, man, RunStart, epA);
        Assert.Equal(new[] { "A1" }, ma.Targets.Select(t => t.Card.Name)); Assert.Single(ma.Targets[0].Shots);
        Assert.Equal(new[] { "B1" }, FireControlDebrief.FromWorld(w, man, RunStart, epB).Targets.Select(t => t.Card.Name));
        Assert.Empty(FireControlDebrief.FromWorld(w, man, RunStart).Targets);
    }

    [Fact]
    public void ShotPlace_IsFaceXY_ForAMiss_AndTheTracePoint_ForAHit_WithTheOverShortLeftRightLabel()
    {
        var (w, man, g1, _) = World();
        var v = Row(w, "V", false, vehicle: true);
        Shot(w, man, v, RunStart + 1, true, g1, AimedShot.NoPart, 0.5f, 0.3f);                      // a hit: its place is the trace point (0.5, 0.3) m
        Shot(w, man, v, RunStart + 3, false, g1, faceXmm: 3000, faceYmm: 1500);                       // a miss at x 3.0 m right, y 1.5 m up on a 4.5 × 2.0 plane (unknown size) ⇒ over, right
        Shot(w, man, v, RunStart + 5, false, g1, faceXmm: -100, faceYmm: -1200);                      // short
        Shot(w, man, v, RunStart + 7, false, g1, faceXmm: 100, faceYmm: 200);                         // close
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        var t = m.Targets[0];
        Assert.Equal((0.5f, 0.3f), (t.Shots[0].X, t.Shots[0].Y)); Assert.Equal("hit", t.Shots[0].Label);
        Assert.Equal((3.0f, 1.5f), (t.Shots[1].X, t.Shots[1].Y)); Assert.Equal("miss — over, right", t.Shots[1].Label);
        Assert.Equal("miss — short", t.Shots[2].Label); Assert.Equal("miss — close", t.Shots[3].Label);
        Assert.False(t.SizeKnown);                                                                    // the figure is gone and the size was never recorded: the default box, said so
        Assert.Equal(4, t.Shots.Length); Assert.True(m.HasFiringPoint);
    }

    [Fact]
    public void Kind_IsTheRowsOwn_NotInferredFromAHitPartOrALiveEntity()
    {
        var (w, man, g1, _) = World();
        var man1 = Row(w, "M", false);                                   // Kind 0 = man, and its hit has NO part (the old inference would say vehicle)
        var veh = Row(w, "V", false, vehicle: true);                     // a vehicle whose hit HAS a part (the old inference would say man)
        Shot(w, man, man1, RunStart + 1, true, g1, AimedShot.NoPart, 0.1f, 0.1f); Shot(w, man, veh, RunStart + 1, true, g1, 4, 0.1f, 0.1f);
        foreach (var f in new[] { man1, veh }) w.DestroyEntity(f);       // no live entity to ask
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        Assert.Equal(FcKind.Man, m.Targets.Single(t => t.Card.Name == "M").Kind); Assert.Equal(FcKind.Vehicle, m.Targets.Single(t => t.Card.Name == "V").Kind);
        Assert.True(m.Targets.Single(t => t.Card.Name == "M").SizeKnown);                                                  // a man's plane is the standard figure
    }

    [Fact]
    public void PlaneSize_IsTheLatestClosedRecordsMillimetres_And0x0IsUnknownTheLabelledDefaultBox()
    {
        var (w, man, g1, _) = World();
        var a = Row(w, "A", false, vehicle: true); var b = Row(w, "B", false, vehicle: true);
        Shot(w, man, a, RunStart + 1, false, g1, planeWmm: 3000, planeHmm: 1500); Shot(w, man, a, RunStart + 5, false, g1, planeWmm: 4200, planeHmm: 1800);   // the LATEST one rules
        Shot(w, man, b, RunStart + 1, false, g1);                                                                                                            // never computed: 0 × 0
        foreach (var f in new[] { a, b }) w.DestroyEntity(f);
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        var ta = m.Targets.Single(t => t.Card.Name == "A"); var tb = m.Targets.Single(t => t.Card.Name == "B");
        Assert.True(ta.SizeKnown); Assert.Equal((4.2f, 1.8f), (ta.PlaneW, ta.PlaneH));
        Assert.False(tb.SizeKnown); Assert.Equal((FireControlDebrief.DefaultPlaneW, FireControlDebrief.DefaultPlaneH), (tb.PlaneW, tb.PlaneH));
        var c = new FireControlDebriefController(); c.Load(m, RunStart);
        Assert.Contains("plane 4.2 × 1.8 m", c.TextsForTest()); Assert.Contains("plane size unknown (default box)", c.TextsForTest());
    }

    [Fact]
    public void Path_IsTheRowsSamples_ATargetNeverFiredAtHasItsPosition_AndMissesAreBehindOrAheadOfItsLastHeading()
    {
        var (w, man, g1, _) = World();
        // the shooter at the origin, the target 400 m north (+y); the plane's x (the shooter's right) is +x. It walks toward +x (east): a miss at x > 0 is AHEAD of it, at x < 0 BEHIND it
        var a = Row(w, "A", false, vehicle: true, path: new[] { (RunStart + 1, 0f, 400f), (RunStart + 4, 10f, 400f), (RunStart + 7, 20f, 400f) });
        var still = Row(w, "S", false, vehicle: true, path: new[] { (RunStart + 1, 50f, 300f) });                    // one sample (parked); never fired at
        var b = Row(w, "B", false, vehicle: true, path: new[] { (RunStart + 1, 0f, 400f) });                          // parked: left / right
        Shot(w, man, a, RunStart + 8, false, g1, faceXmm: 3000, faceYmm: 0, origin: new Vector3(20f, 400f, 1f), planeWmm: 4000, planeHmm: 2000);
        Shot(w, man, a, RunStart + 9, false, g1, faceXmm: -3000, faceYmm: 0, origin: new Vector3(20f, 400f, 1f), planeWmm: 4000, planeHmm: 2000);
        Shot(w, man, b, RunStart + 8, false, g1, faceXmm: 3000, faceYmm: 0, origin: new Vector3(0f, 400f, 1f), planeWmm: 4000, planeHmm: 2000);
        foreach (var f in new[] { a, still, b }) w.DestroyEntity(f);
        var m = FireControlDebrief.FromWorld(w, man, RunStart);
        var ta = m.Targets.Single(t => t.Card.Name == "A"); var ts = m.Targets.Single(t => t.Card.Name == "S"); var tb = m.Targets.Single(t => t.Card.Name == "B");
        Assert.Equal(new[] { (RunStart + 1, 0f, 400f), (RunStart + 4, 10f, 400f), (RunStart + 7, 20f, 400f) }, ta.Path.Select(p => (p.At, p.X, p.Y)));
        Assert.Equal("miss — ahead", ta.Shots[0].Label); Assert.Equal("miss — behind", ta.Shots[1].Label);
        Assert.Equal("miss — right", tb.Shots[0].Label);                                                               // no heading
        Assert.Empty(ts.Shots); Assert.True(ts.HasPosition); Assert.Equal(new Vector3(50f, 300f, 0f), ts.Position);     // its path is its position
        Assert.Equal("miss — over, ahead", FireControlDebrief.MissLabel(3f, 2f, 4f, 2f, 1f)); Assert.Equal("miss — right", FireControlDebrief.MissLabel(3f, 0f, 4f, 2f, 0.3f));
    }

    [Fact]
    public void NoWorldOrNoRows_IsEmpty()
    {
        Assert.Empty(FireControlDebrief.FromWorld(null, default, RunStart).Targets);
        Assert.Empty(FireControlDebrief.FromWorld(new EntityRepository(), default, RunStart).Targets);
    }

    [Fact]
    public void EveryText_IsCultureInvariant_UnderCsCz()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ");
        try
        {
            var c = new FireControlDebriefController(); c.Load(BurstWorld(), RunStart);
            Assert.All(c.TextsForTest(), t => Assert.DoesNotMatch(@"\d,\d", t));
            Assert.Contains(c.TextsForTest(), t => t.Contains("rounds per burst 1.4"));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void TheController_Summary_ReportsTheSeriesTheCueReads_AndTakeReplayLeadsByTwoSeconds()
    {
        var m = BurstWorld();
        var c = new FireControlDebriefController(); c.Load(m, RunStart);
        var s = c.Summary();
        Assert.Equal(FireControlDebriefController.KindName, s.Kind); Assert.Equal("page", s.State);
        var fa = s.Figures![Array.FindIndex(s.Figures!, f => f.Name == "A")];
        Assert.Equal(3, fa.Bursts); Assert.Equal(0, fa.Windows);
        c.WatchTarget(0); Assert.Equal(Math.Max(RunStart, m.Targets[0].Shots[0].FiredAt - 2d), c.TakeReplay());
        Assert.Null(c.TakeReplay());                                                                  // one-shot
        c.OpenTarget(0); Assert.Equal("target", c.Summary().State); Assert.Equal(1, c.Summary().OpenFigure);
        c.SeekBurst(1); Assert.Equal(Math.Max(RunStart, m.Targets[0].Bursts[1].At - 2d), c.TakeReplay());
        c.ToPage(); Assert.Equal("page", c.Summary().State);
    }
}

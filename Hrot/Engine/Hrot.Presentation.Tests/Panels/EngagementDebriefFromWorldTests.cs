using System;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Physics.BodyParts;
using Hrot.UI.Common.Panels;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4817 (STEER S-4, §9a E9-8) — <see cref="EngagementDebrief.FromWorld"/> reads ONLY the <c>EngagementFigure</c> rows and the decided <c>AimedShot</c> records, AFTER the course's stop destroyed the figures:
/// 4 rows (2 enemies, 1 down; 1 no-shoot; 1 never exposed), the figure entities destroyed, scripted records. Order: enemies first then no-shoot, each by name; counts by the backend rule; marks from the copied strike; the record
/// of another man and a pending one are left out; a miss prints "passed X m left/right". 🔴 Red-proof (compiles): skip a row whose <c>IsAlive(figure)</c> is false ⇒ every card vanishes.
/// </summary>
public sealed class EngagementDebriefFromWorldTests
{
    private const double RunStart = 100d;
    private readonly EntityRepository _w = new();
    private readonly Entity _man, _other;
    private readonly Entity _a, _b, _ns, _unseen;

    public EngagementDebriefFromWorldTests()
    {
        _w.RegisterComponent<Fdp.Toolkit.Combat.EngagementFigure>(); _w.RegisterComponent<AimedShot>();
        _man = _w.CreateEntity(); _other = _w.CreateEntity();
        _a = _w.CreateEntity(); _b = _w.CreateEntity(); _ns = _w.CreateEntity(); _unseen = _w.CreateEntity();
        Row(_unseen, "Enemy 4", false, 101d, -1d);
        Row(_ns, "Friend", true, 103d, -1d);
        Row(_b, "Enemy 2", false, 104d, -1d);
        Row(_a, "Enemy 1", false, 102d, 109d);
        Strike(_man, _a, 105d, 8, 10f, PersonPart.Torso, 0.1f, 0.2f, 0f);
        Strike(_man, _a, 106d, 8, 11f, PersonPart.Head, 0f, 0f, 0.3f);
        Strike(_man, _b, 107d, 8, 12f, PersonPart.Torso, 0f, 0f, 0f);
        Miss(_man, _b, 108d, -300);
        Strike(_man, _ns, 109d, 8, 9f, PersonPart.Torso, 0f, 0f, 0f);
        Strike(_other, _a, 110d, 8, 10f, PersonPart.Torso, 0f, 0f, 0f);            // another shooter
        Strike(_man, _a, 50d, 8, 10f, PersonPart.Torso, 0f, 0f, 0f);               // before the run
        var pending = new AimedShot { Man = _man, Target = _a, FiredAt = (SimInstant)111d, Outcome = AimedShotOutcome.Pending };
        var p = _w.CreateEntity(); _w.AddComponent(p, pending);
        foreach (var f in new[] { _a, _b, _ns, _unseen }) _w.DestroyEntity(f);       // the course's stop
    }

    private void Row(Entity fig, string name, bool noShoot, double seen, double down) =>
        _w.AddComponent(_w.CreateEntity(), new Fdp.Toolkit.Combat.EngagementFigure { Figure = fig, Name = name, NoShoot = (byte)(noShoot ? 1 : 0), FirstSeenAt = (SimInstant)(seen > 0 && name != "Enemy 4" ? seen : -1d), DownAt = (SimInstant)down });

    private void Strike(Entity man, Entity target, double at, int _, float range, byte part, float x, float y, float z)
    {
        var s = new AimedShot { Man = man, Target = target, FiredAt = (SimInstant)at, Outcome = AimedShotOutcome.Hit, Range = range, HitPart = part, HitX = HitMarks.Quantise(x), HitY = HitMarks.Quantise(y), HitZ = HitMarks.Quantise(z), HitFace = 0 };
        _w.AddComponent(_w.CreateEntity(), s);
    }

    private void Miss(Entity man, Entity target, double at, short xMm)
    {
        var s = new AimedShot { Man = man, Target = target, FiredAt = (SimInstant)at, Outcome = AimedShotOutcome.Miss, Range = 12f, ShotIndex = 0 };
        s.AddPoint(xMm * 0.001f, 0f, false);
        _w.AddComponent(_w.CreateEntity(), s);
    }

    [Fact]
    public void Figures_Order_Counts_Marks_After_The_Figures_Are_Gone()
    {
        var m = EngagementDebrief.FromWorld(_w, _man, RunStart);
        Assert.Equal(new[] { "Enemy 1", "Enemy 2", "Enemy 4", "Friend" }, System.Linq.Enumerable.Select(m.Figures, f => f.Name));
        var e1 = m.Figures[0]; var e2 = m.Figures[1]; var e4 = m.Figures[2]; var fr = m.Figures[3];
        Assert.Equal(EngagementOutcome.Down, e1.Outcome); Assert.Equal(2, e1.Rounds); Assert.Equal(2, e1.Hits); Assert.Equal(2, e1.Marks.Length);
        Assert.Equal(PersonPart.Torso, e1.Marks[0].Part); Assert.Equal(PersonPart.Head, e1.Marks[1].Part);
        Assert.Equal(0.2f, e1.Marks[0].Local.Y, 3); Assert.Equal(10f, e1.RangeM);
        Assert.Equal(EngagementOutcome.Hit, e2.Outcome); Assert.Equal(2, e2.Rounds); Assert.Equal(1, e2.Hits);
        Assert.Equal(EngagementOutcome.Unhurt, e4.Outcome); Assert.Equal(0, e4.Rounds); Assert.True(e4.RangeM < 0f);
        Assert.True(fr.NoShoot); Assert.Equal(1, fr.Hits);
        Assert.Equal(1, m.NoShootHits); Assert.Equal(1, m.EnemiesDown); Assert.Equal(3, m.Enemies);
    }

    [Fact]
    public void A_Miss_Says_How_Far_And_Which_Side_And_Culture_Is_Invariant()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ");
        try
        {
            var m = EngagementDebrief.FromWorld(_w, _man, RunStart);
            var miss = System.Linq.Enumerable.Single(m.Figures[1].Shots, s => !s.Hit);
            Assert.Equal("— passed 0.3 m left", miss.Where);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void No_World_Or_No_Rows_Is_Empty()
    {
        Assert.Empty(EngagementDebrief.FromWorld(null, default, RunStart).Figures);
        Assert.Empty(EngagementDebrief.FromWorld(new EntityRepository(), default, RunStart).Figures);
    }

    /// <summary>⭐ CE-4817 (BR-7) — two courses on ONE site leave their rows and records in the world side by side (plus a plain scenario's untagged ones): the card takes only its own run's set — episode A shows A's figures and rounds, B's are not there; Empty shows only the untagged. 🔴 Red-proof: the filter dropped ⇒ every run's figures show ⇒ red.</summary>
    [Fact]
    public void TwoEpisodesOnOneSite_EachCardTakesOnlyItsOwnRun()
    {
        var w = new EntityRepository(); w.RegisterComponent<Fdp.Toolkit.Combat.EngagementFigure>(); w.RegisterComponent<AimedShot>();
        var man = w.CreateEntity();
        var epA = Guid.NewGuid(); var epB = Guid.NewGuid();
        void Fig(string name, Guid ep, int rounds)
        {
            var f = w.CreateEntity();
            w.AddComponent(w.CreateEntity(), new Fdp.Toolkit.Combat.EngagementFigure { Figure = f, Name = name, FirstSeenAt = (SimInstant)101d, DownAt = (SimInstant)(-1d), Episode = new EpisodeId(ep) });
            for (int k = 0; k < rounds; k++)
                w.AddComponent(w.CreateEntity(), new AimedShot { Man = man, Target = f, FiredAt = (SimInstant)(105d + k), Outcome = AimedShotOutcome.Hit, Range = 10f, HitPart = PersonPart.Torso, Episode = new EpisodeId(ep) });
        }
        Fig("A1", epA, 2); Fig("A2", epA, 1); Fig("B1", epB, 3); Fig("Plain", Guid.Empty, 1);
        var a = EngagementDebrief.FromWorld(w, man, RunStart, epA);
        Assert.Equal(new[] { "A1", "A2" }, System.Linq.Enumerable.Select(a.Figures, f => f.Name)); Assert.Equal(3, a.Rounds);
        var b = EngagementDebrief.FromWorld(w, man, RunStart, epB);
        Assert.Equal(new[] { "B1" }, System.Linq.Enumerable.Select(b.Figures, f => f.Name)); Assert.Equal(3, b.Rounds);
        var plain = EngagementDebrief.FromWorld(w, man, RunStart);
        Assert.Equal(new[] { "Plain" }, System.Linq.Enumerable.Select(plain.Figures, f => f.Name)); Assert.Equal(1, plain.Rounds);
    }

    /// <summary>⭐ CE-6514 — a COPY on the brain: the figure does not resolve (<c>Figure</c> null, <c>FigureNet</c> its origin id) and its records name only <c>TargetNet</c>. The card counts them by the
    /// measures' ONE rule (<c>EngagementFigure.Names</c>); a record of another id is not his. 🔴 Red-proof: the card matching by entity only ⇒ 0 rounds ⇒ red.</summary>
    [Fact]
    public void CE6514_ACopysRecords_CountByTheFiguresNetworkId_AsTheMeasuresDo()
    {
        var w = new EntityRepository();
        w.RegisterComponent<Fdp.Toolkit.Combat.EngagementFigure>(); w.RegisterComponent<AimedShot>();
        var man = w.CreateEntity();
        w.AddComponent(w.CreateEntity(), new Fdp.Toolkit.Combat.EngagementFigure { Figure = Entity.Null, FigureNet = 4711, Name = "Truck 1", FirstSeenAt = (SimInstant)101d, DownAt = (SimInstant)(-1d) });
        w.AddComponent(w.CreateEntity(), new AimedShot { Man = man, TargetNet = 4711, FiredAt = (SimInstant)105d, Outcome = AimedShotOutcome.Hit, Range = 300f, HitPart = AimedShot.NoPart });
        w.AddComponent(w.CreateEntity(), new AimedShot { Man = man, TargetNet = 4711, FiredAt = (SimInstant)106d, Outcome = AimedShotOutcome.Miss, Range = 300f });
        w.AddComponent(w.CreateEntity(), new AimedShot { Man = man, TargetNet = 999, FiredAt = (SimInstant)107d, Outcome = AimedShotOutcome.Hit, Range = 300f });   // another figure's
        var card = Assert.Single(EngagementDebrief.FromWorld(w, man, RunStart).Figures);
        Assert.Equal((2, 1, 4711), (card.Rounds, card.Hits, card.Net));
        Assert.False(Fdp.Toolkit.Combat.EngagementFigure.Names(Entity.Null, 0, Entity.Null, 0));   // nothing names nothing
    }
}

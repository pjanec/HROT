using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.ScenarioRules;
using Hrot.UI.Common.Rules;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.UI.Common.Panels;

/// <summary>One round of the attempt at a target, as the debrief shows it: its number among that target's rounds (firing order), the hole (mm on the face: x the shooter's right, y up), zone and score, reaction and steadiness, and the aim trace (mm).</summary>
public sealed record DebriefShot(int Number, double FiredAt, bool Hit, float XMm, float YMm, short Zone, short Score, float ReactionTime, float Steadiness, float[] TraceMm, int ShotPoint)
{
    /// <summary>The trace's point count.</summary>
    public int TracePoints => TraceMm.Length / 2;
}

/// <summary>
/// ⭐ U2-7 — one INDICATOR of the attempt, as the debrief's table shows it: the macro's name and icon (colour from <see cref="IndicatorIcons"/>), the value in its unit (<see cref="IndicatorBars.ValueText"/>) and the bar fill / colour
/// (<see cref="IndicatorBars.Of"/>). Read from the measure entities the way the HUD reads them (<see cref="RulesReader"/> + <see cref="IndicatorMarks"/>) — no second reader.
/// </summary>
public sealed record DebriefIndicator(string Id, string Name, string Glyph, uint IconRgb, string ValueText, float Fill, uint BarRgb, float Value);

/// <summary>One target of the attempt: the face it was fired at, the rounds in firing order and the aggregates (U2-4).</summary>
public sealed class DebriefTarget
{
    public Entity Entity { get; init; }
    public int Type { get; init; }
    public string Name { get; init; } = "";
    /// <summary>The scoring face (its Width × Height metres are the picture's extent), null when the target is gone or has none.</summary>
    public ScoringFaceDto? Face { get; init; }
    public IReadOnlyList<DebriefShot> Shots { get; init; } = Array.Empty<DebriefShot>();
    public int Hits { get; init; }
    public int Points { get; init; }
    /// <summary>The largest distance between two hits (mm); 0 with fewer than two.</summary>
    public float GroupMm { get; init; }
    /// <summary>The mean of the hits (mm), zero without a hit.</summary>
    public Vector2 CentreMm { get; init; }
    /// <summary>The centre's distance from the face centre (mm).</summary>
    public float BiasMm { get; init; }
    public double FirstFiredAt => Shots.Count > 0 ? Shots[0].FiredAt : 0d;
    public int Rounds => Shots.Count;
}

/// <summary>
/// ⭐ U-2 (docs/designs/training/DESIGN_Marksmanship_Training.md §5e, U2-3 / U2-4) — the PURE model of the marksmanship debrief: the run's <see cref="AimedShot"/> records read ONCE (§3 T-35: one record, many readers), filtered to the trainee's man when
/// known (else every record of the run) and to <c>FiredAt ≥ since</c>, grouped by <c>Target</c> in the order each target was first fired at, each target's rounds in firing order. Per target: hits (<c>Outcome == Hit</c>), points (Σ <c>Score</c>),
/// group (the largest pairwise distance between hits, mm), centre (the mean of the hits) and the miss bias (the centre's distance from the face centre). No ImGui, no GL.
/// </summary>
public sealed class MarksmanshipDebrief
{
    public IReadOnlyList<DebriefTarget> Targets { get; private init; } = Array.Empty<DebriefTarget>();
    public int Rounds { get; private init; }
    public int Hits { get; private init; }
    public int Points { get; private init; }
    /// <summary>The attempt's indicators (U2-7): the marked measures about the trainee's man (every marked measure when he is unknown or none is about him), in the rules view's order.</summary>
    public IReadOnlyList<DebriefIndicator> Indicators { get; private init; } = Array.Empty<DebriefIndicator>();

    public static MarksmanshipDebrief Build(EntityRepository? world, Entity man, double since)
    {
        if (world is null || !world.IsComponentTypeRegistered<AimedShot>()) return new MarksmanshipDebrief();
        var rows = new List<(Entity Target, double At, Entity Rec)>();
        foreach (var e in world.Query().With<AimedShot>().Build())
        {
            ref readonly var s = ref world.GetComponentRO<AimedShot>(e);
            if ((double)s.FiredAt < since) continue;
            if (!man.IsNull && s.Man != man) continue;
            rows.Add((s.Target, (double)s.FiredAt, e));
        }
        rows.Sort((a, b) => { int c = a.At.CompareTo(b.At); return c != 0 ? c : a.Rec.Index.CompareTo(b.Rec.Index); });

        var order = new List<Entity>();
        var byTarget = new Dictionary<Entity, List<Entity>>();
        foreach (var r in rows)
        {
            if (!byTarget.TryGetValue(r.Target, out var list)) { byTarget[r.Target] = list = new List<Entity>(); order.Add(r.Target); }
            list.Add(r.Rec);
        }

        var targets = new List<DebriefTarget>(order.Count);
        int rounds = 0, hits = 0, points = 0;
        foreach (var t in order)
        {
            var shots = new List<DebriefShot>();
            int th = 0, tp = 0;
            foreach (var rec in byTarget[t])
            {
                ref readonly var s = ref world.GetComponentRO<AimedShot>(rec);
                var trace = new float[s.Points * 2];
                for (int i = 0; i < s.Points; i++) { var p = s.PointAt(i); trace[i * 2] = p.X; trace[i * 2 + 1] = p.Y; }
                bool hit = s.Outcome == AimedShotOutcome.Hit;
                shots.Add(new DebriefShot(shots.Count + 1, (double)s.FiredAt, hit, s.FaceX, s.FaceY, s.Zone, s.Score, s.ReactionTime, s.Steadiness, trace, s.ShotIndex));
                if (hit) { th++; tp += s.Score; }
            }
            Vector2 centre = default; float group = 0f;
            if (th > 0)
            {
                foreach (var s in shots) if (s.Hit) centre += new Vector2(s.XMm, s.YMm);
                centre /= th;
                for (int i = 0; i < shots.Count; i++)
                    for (int j = i + 1; j < shots.Count; j++)
                        if (shots[i].Hit && shots[j].Hit) group = MathF.Max(group, Vector2.Distance(new Vector2(shots[i].XMm, shots[i].YMm), new Vector2(shots[j].XMm, shots[j].YMm)));
            }
            ScoringFaceDto? face = world.IsAlive(t) ? TargetScoring.FaceOf(world, t, out _) : null;
            targets.Add(new DebriefTarget
            {
                Entity = t, Type = world.IsAlive(t) && world.HasComponent<TkbIdentity>(t) ? (int)world.GetComponentRO<TkbIdentity>(t).TkbType : 0,
                Name = NameOf(world, t, targets.Count + 1), Face = face, Shots = shots, Hits = th, Points = tp, GroupMm = group, CentreMm = centre, BiasMm = centre.Length(),
            });
            rounds += shots.Count; hits += th; points += tp;
        }
        return new MarksmanshipDebrief { Targets = targets, Rounds = rounds, Hits = hits, Points = points, Indicators = ReadIndicators(world, man) };
    }

    /// <summary>The marked measures (<see cref="IndicatorMarks"/>) of the world's rules, as bars: HIS (subject = the man) when any, else every marked one. Once per debrief, so allocation is fine.</summary>
    private static IReadOnlyList<DebriefIndicator> ReadIndicators(EntityRepository world, Entity man)
    {
        if (!world.IsComponentTypeRegistered<ObjectiveStatus>()) return Array.Empty<DebriefIndicator>();
        var entries = RulesReader.Read(world, includeAuthored: false);
        var marks = IndicatorMarks.Of(world);
        int manNet = !man.IsNull && world.IsAlive(man) ? NetworkIdResolver.RuntimeNetworkIdOf(world, man) : 0;
        var order = TrainingHud.TreeOrder(entries);
        var all = new List<(RulesReader.Entry E, IndicatorMark M)>();
        foreach (var e in entries) { if (e.Authored) continue; if (marks.For(world, e.Entity) is { } m) all.Add((e, m)); }
        var mine = manNet == 0 ? all : all.FindAll(x => x.E.SubjectNetworkId == manNet);
        if (mine.Count == 0) mine = all;
        mine.Sort((a, b) => order[a.E.NetworkId].CompareTo(order[b.E.NetworkId]));
        var rows = new List<DebriefIndicator>(mine.Count);
        foreach (var (e, m) in mine)
        {
            var bar = IndicatorBars.Of(m, e.Status.Value);
            rows.Add(new DebriefIndicator(m.Id, m.Name.Length > 0 && m.Name != m.Id ? m.Name : e.Status.Title.ToString(), bar.Glyph, bar.IconRgb, bar.ValueText, bar.Fill, bar.BarRgb, e.Status.Value));
        }
        return rows;
    }

    private static string NameOf(EntityRepository world, Entity t, int n)
    {
        if (world.IsAlive(t) && world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(t)
            && !world.GetComponentRO<EntityInfo>(t).Name.IsEmpty)
            return world.GetComponentRO<EntityInfo>(t).Name.ToString();
        return "Target " + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The summary the controller reports (T-54): per target and in total.</summary>
    public DebriefSummary Summarise(string state)
    {
        var rows = new DebriefTargetSummary[Targets.Count];
        for (int i = 0; i < rows.Length; i++)
        {
            var t = Targets[i];
            float rMin = float.MaxValue, rMax = -1f, rSum = 0f, sSum = 0f; int rN = 0;
            foreach (var s in t.Shots)
            {
                sSum += s.Steadiness;
                if (s.ReactionTime < 0f) continue;
                rMin = MathF.Min(rMin, s.ReactionTime); rMax = MathF.Max(rMax, s.ReactionTime); rSum += s.ReactionTime; rN++;
            }
            rows[i] = new DebriefTargetSummary(t.Name, t.Type, t.Rounds, t.Hits, t.Points, t.GroupMm, t.CentreMm, t.BiasMm, rN > 0 ? rMin : -1f, rN > 0 ? rSum / rN : -1f, rN > 0 ? rMax : -1f, t.Rounds > 0 ? sSum / t.Rounds : 0f);
        }
        var inds = new DebriefIndicator[Indicators.Count]; for (int i = 0; i < inds.Length; i++) inds[i] = Indicators[i];
        return new DebriefSummary(state, rows, Rounds, Hits, Points) { Indicators = inds };
    }
}

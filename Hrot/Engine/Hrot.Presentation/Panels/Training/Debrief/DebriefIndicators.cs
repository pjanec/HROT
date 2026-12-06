using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.ScenarioRules;
using Hrot.UI.Common.Rules;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ U2-7 / CE-4817 — THE reader of a debrief's INDICATORS (one implementation for the marksmanship and the engagement debriefs, ruling 9): the marked measures of the world's rules, as the HUD reads them
/// (<see cref="RulesReader"/> + <see cref="IndicatorMarks"/> + <see cref="IndicatorBars"/>). Once per debrief, so allocation is fine.
/// </summary>
public static class DebriefIndicators
{
    /// <summary>The marked measures (<see cref="IndicatorMarks"/>) of the world's rules, as bars: HIS (subject = the man) when any, else every marked one. Once per debrief, so allocation is fine.</summary>
    public static IReadOnlyList<DebriefIndicator> Read(EntityRepository world, Entity man)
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
            rows.Add(new DebriefIndicator(m.Id, m.Name.Length > 0 && m.Name != m.Id ? m.Name : e.Status.Title.ToString(), bar.Glyph, bar.IconRgb, bar.ValueText, bar.Fill, bar.BarRgb, e.Status.Value,
                Target: e.Status.Target, Met: e.Status.Score >= 1f,   // ⭐ CE-4825: the pass mark and whether it was reached (Score is already lower-is-better folded, ObjectiveRules)
                TargetText: (m.Good < m.Bad ? "\u2264 " : "\u2265 ") + IndicatorBars.ValueText(e.Status.Target, m.Unit)));   // the comparator is the mark's own direction (GOOD below BAD ⇒ lower is better)
        }
        return rows;
    }
}

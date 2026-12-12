using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Rules;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>One indicator row of T7 as drawn.</summary>
public sealed class TrendRowProbe { public string Id = "", Name = "", Glyph = "", Latest = "", Trend = ""; public int SparkPoints; public uint IconRgb; }

/// <summary>
/// ⭐ §19 T7 — <b>my progress</b> for one area: the weekly proficiency curve (the mean of the area's skill series per week) with the READY line and a medal where a level was proven, and one row per indicator (icon, latest value,
/// sparkline, trend word). Drawn with the draw list's lines — no chart library. Screen-local (<c>_progress</c>): the T2 / T3 "My progress" links open it, Back returns to where it came from. The model is built once per history.
/// </summary>
public sealed partial class TrainingStationScreens
{
    /// <summary>The proficiency at which an area is READY for its next level (the line the chart draws; trainee design §10 — the service's own "ready" threshold).</summary>
    public const float ReadyThreshold = 0.8f;
    private const string ProgressSuffix = " · progress", NoRuns = "No runs yet in this area.", ProgressLinkText = "My progress", ProgressBackId = "Back##ts_pback", ReadyLabel = "ready for the next level";

    private bool _progress; private string? _progressArea, _titleBase; private string _title = "";

    private sealed class TrendModel { public string Id = "", Name = "", Glyph = "", Latest = "", Trend = ""; public uint IconRgb, BarRgb; public float[] Spark = Array.Empty<float>(); }
    private sealed class HistModel { public float[] Values = Array.Empty<float>(); public int[] Medals = Array.Empty<int>(); public string First = "", Last = ""; public TrendModel[] Rows = Array.Empty<TrendModel>(); }
    private HistModel? _hist; private ProgressHistory? _histFor; private Briefing? _histBrief;

    /// <summary>Opens T7 for the current area (T3's, else the first area); Back returns where it came from.</summary>
    public void OpenProgress()
    {
        var st = _station(); if (st is null) return;
        string? area = _area ?? (st.Areas is { Length: > 0 } a ? a[0].Area : null);
        if (area is null) return;
        _progressArea = area; _progress = true; st.ShowHistory(area);
    }

    /// <summary>Back from T7.</summary>
    public void CloseProgress() => _progress = false;

    /// <summary>Whether T7 is the page now.</summary>
    public bool ProgressOpen => _progress;

    private static string Day(DateTime d) => d.ToString("MMM d", CultureInfo.InvariantCulture);

    private void RefreshHistory(ProgressHistory h, Briefing? brief)
    {
        if (ReferenceEquals(h, _histFor) && ReferenceEquals(brief, _histBrief) && _hist is not null) return;
        _histFor = h; _histBrief = brief;
        // the area's proficiency by week: the mean over its skills of each week's value (the service gives the last value of each ISO week per skill)
        var byWeek = new SortedDictionary<DateTime, (double Sum, int N)>();
        foreach (var series in h.Skills.Values)
            foreach (var p in series)
            {
                var week = p.Utc.Date.AddDays(-(((int)p.Utc.DayOfWeek + 6) % 7));
                byWeek.TryGetValue(week, out var acc); byWeek[week] = (acc.Sum + p.Value, acc.N + 1);
            }
        var weeks = new List<DateTime>(byWeek.Keys); var vals = new float[weeks.Count];
        for (int i = 0; i < vals.Length; i++) { var a = byWeek[weeks[i]]; vals[i] = (float)(a.Sum / a.N); }
        var medals = new List<int>();
        foreach (var lv in h.Levels)
        {
            int idx = weeks.Count - 1;
            for (int i = 0; i < weeks.Count; i++) if (weeks[i].AddDays(7) > lv.Utc) { idx = i; break; }
            if (idx >= 0) medals.Add(idx);
        }
        var ids = new List<string>(h.Indicators.Keys); ids.Sort(StringComparer.Ordinal);
        var rows = new TrendModel[ids.Count];
        for (int r = 0; r < rows.Length; r++)
        {
            string id = ids[r]; var pts = h.Indicators[id]; IndicatorInfo? info = null;
            if (brief is not null) foreach (var i in brief.Indicators) if (i.Id == id) info = i;
            var m = new TrendModel { Id = id, Name = info?.Name ?? id, Glyph = IndicatorIcons.Glyph(info?.Icon ?? id), IconRgb = IndicatorIcons.Rgb(info?.Icon ?? id) };
            if (pts.Length > 0)
            {
                var last = pts[^1];
                m.Latest = last.Value.ToString("0.##", CultureInfo.InvariantCulture) + (info is { Unit.Length: > 0 } ? " " + info.Unit : "");
                int take = Math.Min(pts.Length, 8); m.Spark = new float[take];
                for (int i = 0; i < take; i++) m.Spark[i] = (float)Math.Clamp(pts[pts.Length - take + i].Score, 0.0, 1.0);
                m.BarRgb = IndicatorBars.Ramp((float)Math.Clamp(last.Score, 0.0, 1.0));
                m.Trend = TrendWord(pts);
            }
            rows[r] = m;
        }
        _hist = new HistModel { Values = vals, Medals = medals.ToArray(), First = weeks.Count > 0 ? Day(weeks[0]) : "", Last = weeks.Count > 0 ? Day(weeks[^1]) : "", Rows = rows };
    }

    /// <summary>Improving / steady / worse: the mean score of the last 3 points against the 3 before, ±5 %; fewer than 4 points ⇒ "too few runs".</summary>
    public static string TrendWord(AttemptPoint[] pts)
    {
        if (pts.Length < 4) return "too few runs";
        int n = pts.Length, before = Math.Min(3, n - 3);
        double last = 0, prev = 0;
        for (int i = 0; i < 3; i++) last += pts[n - 1 - i].Score;
        for (int i = 0; i < before; i++) prev += pts[n - 4 - i].Score;
        last /= 3; prev /= before;
        double band = Math.Max(0.05 * Math.Abs(prev), 0.0001);
        return last - prev > band ? "improving" : prev - last > band ? "worse" : "steady";
    }

    private TrendRowProbe TrendProbe(int i) { while (Probe.Trends.Count <= i) Probe.Trends.Add(new TrendRowProbe()); return Probe.Trends[i]; }

    private void DrawProgress(ITrainingStation st, TrainingFlowView view)
    {
        if (!BeginPage()) return;
        var vp = ImGui.GetMainViewport(); var dl = ImGui.GetWindowDrawList(); _font = ImGui.GetFont();
        Probe.Page = StationScreenState.Choosing; Probe.Screen = "T7"; Probe.TrendCount = 0; Probe.ChartPoints = 0; Probe.ReadyLine = false; Probe.MedalCount = 0; Probe.EmptyShown = false;
        DrawTitleBar(st, dl, vp, view);
        float w = MathF.Min(P(PageW), vp.Size.X - P(16f)), x0 = vp.Pos.X + (vp.Size.X - w) / 2f, top = vp.Pos.Y + P(TitleH) + P(8f);
        RefreshCards(st);
        CardModel? card = null;
        foreach (var c in _cards) if (c.Area == _progressArea) card = c;
        string baseName = card?.Name ?? _progressArea ?? "";
        if (!ReferenceEquals(baseName, _titleBase)) { _titleBase = baseName; _title = baseName + ProgressSuffix; }   // built once per name, never per frame
        string name = _title;
        TxtU(dl, P(16f), x0 + P(16f), top + P(8f), card?.IconRgb ?? 0xA0A0AA, card?.Glyph ?? Fa.CircleDot);
        Txt_(dl, P(16f), x0 + P(40f), top + P(8f), Txt, name); Say(name);
        ImGui.SetCursorScreenPos(new Vector2(x0 + w - P(16f) - P(110f), top + P(6f)));
        if (ImGui.Button(ProgressBackId, new Vector2(P(110f), P(24f)))) CloseProgress();
        Probe.BackButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Back");
        if (st.HistoryArea != _progressArea || st.History is not { } h) { Txt_(dl, P(13f), x0 + P(16f), top + P(44f), Sub, "Loading…"); Say("Loading…"); EndPage(); return; }
        RefreshHistory(h, st.Briefing);
        var m = _hist!;
        if (m.Values.Length == 0 && m.Rows.Length == 0) { Txt_(dl, P(13f), x0 + P(16f), top + P(44f), Sub, NoRuns); Say(NoRuns); Probe.EmptyShown = true; EndPage(); return; }

        SepText(dl, x0 + P(16f), top + P(36f), x0 + w - P(16f), "Proficiency (weekly)");
        float gx = x0 + P(40f), gy = top + P(64f), gw = w - P(80f), gh = P(110f);
        dl.AddRectFilled(new Vector2(gx, gy), new Vector2(gx + gw, gy + gh), U32(new Vector4(0.082f, 0.082f, 0.102f, 1f)));
        float ry = gy + gh - P(8f) - ReadyThreshold * (gh - P(16f)); uint g = U32(Green);
        for (float dx = 0; dx < gw; dx += P(7f)) dl.AddLine(new Vector2(gx + dx, ry), new Vector2(gx + MathF.Min(dx + P(4f), gw), ry), g);   // the dashed READY line
        Probe.ReadyLine = true; Probe.ReadyY = ry;
        float lw = ImGui.CalcTextSize(ReadyLabel).X * (P(10f) / ImGui.GetFontSize());
        Txt_(dl, P(10f), gx + gw - P(4f) - lw, ry - P(13f), Green, ReadyLabel); Say(ReadyLabel);
        int count = m.Values.Length; float prevX = 0, prevY = 0; uint blue = U32(Blue);
        for (int i = 0; i < count; i++)
        {
            float px = gx + P(10f) + (count > 1 ? i * (gw - P(20f)) / (count - 1) : (gw - P(20f)) / 2f), py = gy + gh - P(8f) - Math.Clamp(m.Values[i], 0f, 1f) * (gh - P(16f));
            if (i > 0) dl.AddLine(new Vector2(prevX, prevY), new Vector2(px, py), blue, P(2f));
            dl.AddCircleFilled(new Vector2(px, py), P(2.5f), blue);
            prevX = px; prevY = py;
            for (int k = 0; k < m.Medals.Length; k++) if (m.Medals[k] == i) { dl.AddText(new Vector2(px - P(6f), py - P(22f)), U32(Amber), Fa.Medal); Probe.MedalCount++; while (Probe.MedalWeeks.Count < Probe.MedalCount) Probe.MedalWeeks.Add(0); Probe.MedalWeeks[Probe.MedalCount - 1] = i; }
        }
        Probe.ChartPoints = count;
        if (count > 0)
        {
            Txt_(dl, P(10.5f), gx, gy + gh + P(4f), Note, m.First); Say(m.First);
            float fw = ImGui.CalcTextSize(m.Last).X * (P(10.5f) / ImGui.GetFontSize());
            Txt_(dl, P(10.5f), gx + gw - fw, gy + gh + P(4f), Note, m.Last); Say(m.Last);
        }

        SepText(dl, x0 + P(16f), top + P(206f), x0 + w - P(16f), "Indicators");
        float ty = top + P(230f), limit = vp.Pos.Y + vp.Size.Y - P(24f);
        for (int r = 0; r < m.Rows.Length && ty < limit; r++)
        {
            var t = m.Rows[r];
            TxtU(dl, P(13f), x0 + P(24f), ty, t.IconRgb, t.Glyph);
            Txt_(dl, P(12.5f), x0 + P(46f), ty, Txt, t.Name);
            float sx0 = x0 + P(190f), step = t.Spark.Length > 1 ? P(130f) / (t.Spark.Length - 1) : 0f; uint col = Abgr(t.BarRgb);
            for (int i = 1; i < t.Spark.Length; i++)
                dl.AddLine(new Vector2(sx0 + (i - 1) * step, ty + P(14f) - t.Spark[i - 1] * 14f), new Vector2(sx0 + i * step, ty + P(14f) - t.Spark[i] * 14f), col, P(2f));
            Txt_(dl, P(12f), x0 + P(340f), ty, Txt, t.Latest); Txt_(dl, P(12f), x0 + P(440f), ty, Sub, t.Trend);
            Say(t.Name); Say(t.Latest); Say(t.Trend);
            var pr = TrendProbe(r); pr.Id = t.Id; pr.Name = t.Name; pr.Glyph = t.Glyph; pr.IconRgb = t.IconRgb; pr.Latest = t.Latest; pr.Trend = t.Trend; pr.SparkPoints = t.Spark.Length;
            Probe.TrendCount = r + 1;
            ty += P(24f);
        }
        EndPage();
    }
}

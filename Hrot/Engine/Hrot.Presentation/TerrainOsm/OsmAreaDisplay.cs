using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Hrot.Terrain.Osm;
using static Hrot.UI.Common.TerrainOsm.OsmWizardStyle;

namespace Hrot.UI.Common.TerrainOsm;

/// <summary>
/// ⭐ CE-5517 (§15.6) — what the Area step SHOWS of the model (chip and row texts, box colours, estimate rows), built when the model's findings change and only
/// then, so a steady frame allocates nothing (R-2084). One instance per view; the map and the right panel read the same one.
/// </summary>
internal sealed class OsmAreaDisplay
{
    public enum Status { Ok, Amber, Red, None }

    /// <summary>One box: 0 = the area, 1… = the insets. The strings of one row of the list too.</summary>
    public sealed class Box
    {
        public string Name = "", Chip = "", Size = "", Message = "", Tooltip = "";
        public Status Status;
        public Vector4 Colour;
    }

    public readonly List<Box> Boxes = new();
    public readonly (string Label, string Value, Status Status)[] Estimate = new (string, string, Status)[6];
    public string SizeValue = "—", CentreValue = "—", AreaProblem = "", ContentNote = "";
    public Status AreaProblemStatus;
    /// <summary>The first too-close / overlapping pair (inset indices; -1 = none) and its popup text.</summary>
    public int PairOffending = -1, PairOther = -1;
    public string PairText = "";

    private OsmWizardModel? _model;
    private IReadOnlyList<AreaFinding>? _findings;
    private int _insets = -1;

    public void Refresh(OsmWizardModel m)
    {
        if (ReferenceEquals(m, _model) && ReferenceEquals(m.Findings, _findings) && m.Insets.Count == _insets) return;
        _model = m; _findings = m.Findings; _insets = m.Insets.Count;
        Rebuild(m);
    }

    private static string N(double v, string f) => v.ToString(f, CultureInfo.InvariantCulture);
    private static string SizeText(double w, double h) => N(w / 1000, "0.0") + " × " + N(h / 1000, "0.0") + " km";

    private void Rebuild(OsmWizardModel m)
    {
        Boxes.Clear();
        PairOffending = PairOther = -1; PairText = "";
        bool insets = m.Insets.Count > 0, has = m.Box != null;
        var area = new Box { Name = insets ? "Coarse area" : "Area" };
        area.Size = has ? SizeText(m.BoxWidthM, m.BoxHeightM) : "—";
        area.Chip = area.Name + " · " + area.Size + (insets ? " · " + N(m.OuterCellM, "0") + " m" : "");
        SizeValue = area.Size;
        if (has)
        {
            var (lat, lon) = m.BoxCentre;
            CentreValue = N(Math.Abs(lat), "0.00") + (lat >= 0 ? " N · " : " S · ") + N(Math.Abs(lon), "0.00") + (lon >= 0 ? " E" : " W") + " · UTM " + WebMercator.UtmZone(lon) + (lat < 0 ? " S" : " N");
        }
        else CentreValue = "—";

        // the area's own problem: its first hard finding (or the pipeline's refusal of a lone box), else its first recommendation
        AreaFinding? worst = Worst(m.Findings, null);
        area.Status = StatusOf(worst);
        AreaProblem = worst?.Text ?? "";
        if (m.BoxRefusal is { } refusal && (worst == null || worst.Severity != AreaSeverity.Hard) && m.Area is { IsDense: true }) { area.Status = Status.Red; AreaProblem = refusal; }
        AreaProblemStatus = area.Status;
        area.Colour = area.Status switch { Status.Red => RED, Status.Amber => PEND, _ => ACC };
        Boxes.Add(area);

        for (int i = 0; i < m.Insets.Count; i++)
        {
            var inset = m.Insets[i];
            var (w, h) = WebMercator.SizeOf(inset.Box);
            var f = Worst(m.Findings, string.IsNullOrWhiteSpace(inset.Name) ? "?" : inset.Name);
            var b = new Box { Name = inset.Name, Size = SizeText(w, h), Status = StatusOf(f) };
            b.Chip = inset.Name + " · " + b.Size;
            b.Message = f == null ? "" : f.Short ?? f.Text;
            b.Tooltip = f?.Text ?? "";
            b.Colour = b.Status switch { Status.Red => RED, Status.Amber => PEND, _ => INSET };
            Boxes.Add(b);
        }

        for (int i = 0; i < m.Findings.Count && PairOffending < 0; i++)
        {
            var f = m.Findings[i];
            if (f.Other == null) continue;
            int a = -1, b = -1;
            for (int k = 0; k < m.Insets.Count; k++)
            {
                if (a < 0 && m.Insets[k].Name == f.Who) a = k;
                else if (b < 0 && m.Insets[k].Name == f.Other) b = k;
            }
            if (a >= 0 && b >= 0) { PairOffending = a; PairOther = b; PairText = f.Text; }
        }

        var e = m.Estimate;
        var none = has ? Status.Ok : Status.None;
        Estimate[0] = ("Disk (terrain folder)", !has ? "—" : e.DiskMb >= 10000 ? "≈ " + N(e.DiskMb / 1000, "0.0") + " GB" : "≈ " + N(e.DiskMb, "0") + " MB", none);
        Estimate[1] = ("Import time (4 cores)", !has ? "—" : "≈ " + N(Math.Max(1, Math.Round(e.ImportSeconds / 60)), "0") + " min", none);
        Estimate[2] = ("Import peak memory", !has ? "—" : "≈ " + N(e.ImportPeakGb, "0.0") + " GB", none);
        Estimate[3] = ("Load memory, per node", !has ? "—" : "≈ " + N(e.LoadGb, "0.0") + " GB  / " + N(ImportEstimate.LoadLimitGb, "0") + " GB",
            has && e.LoadGb > ImportEstimate.LoadLimitGb ? Status.Amber : none);
        Estimate[4] = ("Load time, warm", !has ? "—" : "≈ " + N(e.LoadSeconds, "0") + " s  / " + N(ImportEstimate.LoadLimitSeconds, "0") + " s",
            has && e.LoadSeconds > ImportEstimate.LoadLimitSeconds ? Status.Amber : none);
        ContentNote = "";
        if (has && m.PreviewedBuildings is { } n && m.Preview is { } p)
        {
            var status = p.Verdict switch { BudgetVerdict.Ok => Status.Ok, BudgetVerdict.Heavy => Status.Amber, _ => Status.Red };
            Estimate[5] = ("Content (buildings)", OsmTerrainWizardWindow.Num(n) + " / " + OsmTerrainWizardWindow.Num((int)OsmWizardModel.TunedBuildings) + " tuned", status);
            if (status != Status.Ok)
                ContentNote = "Content: " + (status == Status.Amber ? "Heavy (" + N(n / OsmWizardModel.TunedBuildings, "0.0") + "×)" : "Too heavy") + (p.VerdictReason is { } why ? " — " + why : "");
        }
        else Estimate[5] = ("Content (buildings)", "after Preview", Status.None);
    }

    // the worst finding of one box: the first hard one, else the first recommendation
    private static AreaFinding? Worst(IReadOnlyList<AreaFinding> findings, string? who)
    {
        AreaFinding? amber = null;
        for (int i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            if (f.Who != who) continue;
            if (f.Severity == AreaSeverity.Hard) return f;
            amber ??= f;
        }
        return amber;
    }

    private static Status StatusOf(AreaFinding? f) => f == null ? Status.Ok : f.Severity == AreaSeverity.Hard ? Status.Red : Status.Amber;
}

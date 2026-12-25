using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using Hrot.UI.Common.Map3D.Director;

namespace Hrot.Editor.Director
{
    /// <summary>⭐ <c>CE-3880</c> (zones handoff ①, R-5079) — a scenario's <c>"load": {"maxSeconds": s, "maxMb": mb}</c>: the bounds its LOAD must keep (either may be absent, not both).</summary>
    public sealed record LoadLimit(double? MaxSeconds, double? MaxMb);

    /// <summary>
    /// ⭐ <c>CE-3880</c> — what a load cost, measured in the process that loaded it at the moment the scenario starts running: <see cref="Seconds"/> since the LOAD
    /// started (⭐ CE-5103, <c>Fdp.Core.LoadClock</c>; the process's start where no load ran), <see cref="ImportSeconds"/> the process's terrain-import time (any ⇒ its memory
    /// is the import's), <see cref="LoadImportSeconds"/> the part of it inside this load, the process's peak working set and its working set now (MB).
    /// </summary>
    public readonly record struct LoadMeasure(double Seconds, double ImportSeconds, double PeakMb, double WorkingSetMb, double LoadImportSeconds = 0d);

    /// <summary>
    /// ⭐ <c>CE-3880</c> (docs/DESIGN_Scenario_Regression.md §3, the <c>load</c> row) — the ONE place a load is measured and judged: the editor tier measures in its own
    /// process (<see cref="Now"/>), the cluster tier reads the same numbers from the node's <c>/diagnostics/architecture</c> <c>process</c> block (<see cref="FromProcessJson"/>,
    /// written by <see cref="Write"/>), and both judge them with <see cref="Judge"/>.
    /// </summary>
    public static class RunLoad
    {
        public const string Kind = "load";
        private const double Mb = 1024d * 1024d;

        public static LoadMeasure Now()
        {
            using var p = System.Diagnostics.Process.GetCurrentProcess();
            double seconds = Fdp.Core.LoadClock.SecondsSinceStart ?? (DateTime.Now - p.StartTime).TotalSeconds;
            double import = Hrot.Terrain.Import.SourceImport.ImportTimeThisProcess.TotalSeconds;
            return new LoadMeasure(seconds, import, p.PeakWorkingSet64 / Mb, p.WorkingSet64 / Mb, Fdp.Core.LoadClock.ImportSecondsSinceStart);
        }

        /// <summary>The fields a node's <c>process</c> block carries for <see cref="FromProcessJson"/> (beside its memory numbers).</summary>
        public static void Write(JsonObject process, LoadMeasure m)
        {
            process["secondsSinceLoadStart"] = Math.Round(m.Seconds, 3);
            process["importSeconds"] = Math.Round(m.ImportSeconds, 3);
            process["loadImportSeconds"] = Math.Round(m.LoadImportSeconds, 3);
        }

        public static LoadMeasure? FromProcessJson(JsonNode? process)
        {
            if (process is not JsonObject o) return null;
            double? s = ConditionBook.Num(o["secondsSinceLoadStart"]), i = ConditionBook.Num(o["importSeconds"]), li = ConditionBook.Num(o["loadImportSeconds"]),
                    peak = ConditionBook.Num(o["peakWorkingSetBytes"]), now = ConditionBook.Num(o["workingSetBytes"]);
            if (s is null || peak is null || now is null) return null;
            return new LoadMeasure(s.Value, i ?? 0d, peak.Value / Mb, now.Value / Mb, li ?? 0d);
        }

        /// <summary>
        /// One verdict per bound. ⭐ The time is the load's time to running MINUS the import inside it. ⭐ The memory is the PEAK working set — unless an import ran in
        /// this process (user, <c>2026-12-25</c>: a first import may need far more, R-5079): then the bound is NOT judged, a skipped row that says why. ⛔ No measure ⇒ red ("not measured"), never a pass.
        /// No limit ⇒ no verdicts (a scenario without the entry is judged as before).
        /// </summary>
        public static IReadOnlyList<Verdict> Judge(LoadLimit? limit, LoadMeasure? measure, bool oneProcessHoldsEveryNode = false)
        {
            if (limit is null) return Array.Empty<Verdict>();
            var v = new List<Verdict>(2);
            if (limit.MaxSeconds is { } maxS)
            {
                string name = $"load ≤ {F(maxS)} s";
                if (measure is not { } m) v.Add(new Verdict(name, false, null, Kind, Note: "not measured"));
                else
                {
                    double s = Math.Max(0d, m.Seconds - m.LoadImportSeconds);
                    v.Add(new Verdict(name, s <= maxS, null, Kind, Value: Math.Round(s, 1),
                                      Note: m.LoadImportSeconds > 0.05 ? $"{F(m.Seconds)} s from the load's start to running, {F(m.LoadImportSeconds)} s of it a terrain import (not limited, R-5079)" : null));
                }
            }
            if (limit.MaxMb is { } maxMb)
            {
                string name = $"load ≤ {F(maxMb)} MB";
                // ⭐ CE-5136 — the bound is per node (R-5079): a process holding the whole cluster (--mode all) measures no node's memory, so it is not judged
                if (oneProcessHoldsEveryNode)
                    v.Add(new Verdict(name, true, null, "skipped", Value: measure is { } all ? Math.Round(all.PeakMb, 0) : null, Note: "one process holds every node; the limit is per node (R-5079)"));
                else if (measure is not { } m) v.Add(new Verdict(name, false, null, Kind, Note: "not measured"));
                else if (m.ImportSeconds > 0.05)
                    v.Add(new Verdict(name, true, null, "skipped", Value: Math.Round(m.PeakMb, 0), Note: "a terrain import ran in this process (not limited, R-5079)"));
                else v.Add(new Verdict(name, m.PeakMb <= maxMb, null, Kind, Value: Math.Round(m.PeakMb, 0), Note: "the peak working set at running"));
            }
            return v;
        }

        /// <summary>The checks' <c>"load"</c> object; every mistake named.</summary>
        public static LoadLimit? Parse(JsonNode? node, List<string> problems)
        {
            if (node is null) return null;
            if (node is not JsonObject o) { problems.Add("load is {\"maxSeconds\": s, \"maxMb\": mb}"); return null; }
            foreach (var (k, _) in o) if (k is not ("maxSeconds" or "maxMb")) problems.Add($"load: unknown key '{k}'");
            double? s = Bound(o, "maxSeconds", problems), mb = Bound(o, "maxMb", problems);
            if (o["maxSeconds"] is null && o["maxMb"] is null) { problems.Add("load needs maxSeconds or maxMb (or both)"); return null; }
            return s is null && mb is null ? null : new LoadLimit(s, mb);
        }

        private static double? Bound(JsonObject o, string key, List<string> problems)
        {
            if (o[key] is not { } n) return null;
            if (TakeJson.Double(n) is { } d && d > 0) return d;
            problems.Add($"load.{key} must be a number > 0");
            return null;
        }

        private static string F(double d) => d.ToString("0.#", CultureInfo.InvariantCulture);
    }
}

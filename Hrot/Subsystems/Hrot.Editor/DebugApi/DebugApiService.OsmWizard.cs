using System;
using System.Globalization;
using System.Text.Json.Nodes;

namespace Hrot.Editor.DebugApi
{
    public sealed partial class DebugApiService
    {
        private readonly Func<Hrot.UI.Common.TerrainOsm.OsmTerrainWizardWindow?>? _osmWizard;

        /// <summary>
        /// ⭐ CE-5517 (DESIGN_Terrain_From_OSM §15, PLAN_Build_OSM_Coarse_Insets step 9a) — <c>GET /ui/osm-wizard</c>: the OSM import wizard AS LAST DRAWN, read-only — its step,
        /// the area and insets, the findings, the estimate, the preview / import states, and every control's rectangle the window published (<c>Rects</c>: tools, rows,
        /// buttons, fields, the Merge popup, the map canvas). 📌 Why: a walking agent drives the wizard with <c>/ui/input</c> like a person and must SEE what a person sees —
        /// the precedent is <c>/ui/probe</c> and <c>/ui/map/menu</c>. ⛔ It changes nothing; every action stays <c>/ui/input</c> / <c>/ui/imgui</c>.
        /// </summary>
        public UiAnswer GetOsmWizard()
        {
            if (NoWindow() is { } no) return no;
            if (_osmWizard?.Invoke() is not { } w) return UiFail(501, "This host has no OSM wizard.");
            var o = new JsonObject { ["open"] = w.IsOpen };
            var rects = new JsonObject();
            foreach (var kv in w.Rects)
            {
                var (min, max) = kv.Value;
                rects[kv.Key] = new JsonObject { ["x"] = min.X, ["y"] = min.Y, ["x2"] = max.X, ["y2"] = max.Y, ["cx"] = (min.X + max.X) * 0.5f, ["cy"] = (min.Y + max.Y) * 0.5f };
            }
            o["rects"] = rects;
            var c = w.Map.LastCanvas;
            o["canvas"] = new JsonObject { ["x"] = c.X, ["y"] = c.Y, ["w"] = c.W, ["h"] = c.H };
            if (w.Model is not { } m) return UiOk(o);
            o["step"] = m.Step.ToString();
            o["tool"] = m.Tool.ToString();
            o["primaryRefusal"] = m.PrimaryRefusal;
            static JsonObject Box(Hrot.Terrain.Osm.GeoBox b) => new() { ["south"] = b.South, ["west"] = b.West, ["north"] = b.North, ["east"] = b.East };
            if (m.Box is { } box) o["box"] = Box(box);
            o["outerCellM"] = m.OuterCellM;
            var insets = new JsonArray();
            for (int i = 0; i < m.Insets.Count; i++) insets.Add(new JsonObject { ["name"] = m.Insets[i].Name, ["box"] = Box(m.Insets[i].Box) });
            o["insets"] = insets;
            o["selectedInset"] = m.SelectedInset;
            var findings = new JsonArray();
            foreach (var f in m.Findings) findings.Add(new JsonObject { ["severity"] = f.Severity.ToString(), ["who"] = f.Who, ["text"] = f.Text });
            o["findings"] = findings;
            var e = m.Estimate;
            o["estimate"] = new JsonObject
            {
                ["fineKm2"] = e.FineKm2, ["coarseKm2"] = e.CoarseKm2, ["diskMb"] = e.DiskMb, ["importSeconds"] = e.ImportSeconds,
                ["importPeakGb"] = e.ImportPeakGb, ["loadGb"] = e.LoadGb, ["loadSeconds"] = e.LoadSeconds, ["loadOverLimit"] = e.LoadOverLimit,
            };
            o["name"] = m.Name;
            o["previewState"] = m.PreviewState.ToString();
            o["verdict"] = m.Verdict?.ToString();
            o["importState"] = m.ImportState.ToString();
            o["overallFraction"] = m.OverallFraction;
            o["failure"] = m.Failure;
            o["terrainFolder"] = m.TerrainFolder;
            o["inputSetFolder"] = m.InputSetFolder;
            o["searchResults"] = m.SearchResults.Count;
            return UiOk(o);
        }

        /// <summary>⭐ CE-5517 — <c>GET /ui/osm-wizard/screen?lat=&amp;lon=</c>: where a place lies on the wizard's map AS LAST DRAWN (<c>OsmMapView.ScreenOf</c>, the projection the
        /// frame used), and whether it is inside the map canvas — so a walker aims a drag like a person aims the mouse. Read-only.</summary>
        public UiAnswer GetOsmWizardScreen(string? lat, string? lon)
        {
            if (NoWindow() is { } no) return no;
            if (_osmWizard?.Invoke() is not { } w) return UiFail(501, "This host has no OSM wizard.");
            if (!double.TryParse(lat, NumberStyles.Float, CultureInfo.InvariantCulture, out double la) || !double.TryParse(lon, NumberStyles.Float, CultureInfo.InvariantCulture, out double lo))
                return UiFail(400, "lat and lon are required (decimal degrees, a dot as the decimal point)");
            var p = w.Map.ScreenOf(la, lo);
            var c = w.Map.LastCanvas;
            bool inside = p.X >= c.X && p.Y >= c.Y && p.X <= c.X + c.W && p.Y <= c.Y + c.H;
            return UiOk(new JsonObject { ["x"] = p.X, ["y"] = p.Y, ["insideCanvas"] = inside });
        }
    }
}

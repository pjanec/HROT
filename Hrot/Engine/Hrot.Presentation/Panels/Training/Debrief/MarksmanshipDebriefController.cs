using System;
using System.Globalization;
using System.Numerics;
using Fdp.Toolkit.Tkb.Domain;
using ImGuiNET;

namespace Hrot.UI.Common.Panels;

/// <summary>What the controller drew, for rails and the <c>flow(n).debrief</c> cue (U2-8): per target its points, holes (rounds), hits and group, and — while that target's view is up — each hole's PIXEL centre.</summary>
public sealed class DebriefProbe
{
    public sealed class TargetProbe
    {
        public int Points, Holes, Hits; public float GroupMm;
        /// <summary>Each hole's pixel centre (firing order) as last drawn in this target's view; zero before it was drawn.</summary>
        public Vector2[] HolePx = Array.Empty<Vector2>();
        /// <summary>The face picture's rectangle as last drawn (min, max).</summary>
        public (Vector2 Min, Vector2 Max) FaceRect;
        public float PixelsPerMetre;
    }
    public string State = "";
    public TargetProbe[] Targets = Array.Empty<TargetProbe>();
    /// <summary>The target whose view is up (−1 outside a target view).</summary>
    public int Current = -1;
}

/// <summary>
/// ⭐⭐ U-2 (docs/designs/training/DESIGN_Marksmanship_Training.md §5e, T-42 / T-53) — the marksmanship debrief body. States (§5a): <b>Overview</b> (the per-target table, the totals, the target strip) → <b>TargetView</b> (the face picture over its
/// Width × Height scaled to fit, the holes numbered in firing order at their FaceX / FaceY, the group circle and centre, <i>Show aim</i> = each round's trace, ◀ ▶ through the targets, <i>Watch this string</i>) → <b>ShotCard</b> (a hole: zone, score,
/// reaction, steadiness, <i>Seek to this shot</i>). A replay is a one-shot <see cref="TakeReplay"/> (the string's first shot or the shot's <c>FiredAt</c> − 2 s); the screen turns it into the port's <c>WatchReplay(at)</c>. Owned by the station adapter, so the same
/// instance — in the same state — is there after a review. ⛔ Allocation-free per frame: every text is built once, on a state change or at <see cref="Begin"/>.
/// </summary>
public sealed class MarksmanshipDebriefController : IDebriefController
{
    public const string KindName = "marksmanship";
    public enum View { Overview, TargetView, ShotCard }

    /// <summary>A replay starts this long before the shot (the aim that led to it).</summary>
    public const double LeadSeconds = 2.0;

    private static readonly uint White = Abgr(1f, 1f, 1f, 1f), Sub = Abgr(0.784f, 0.784f, 0.816f, 1f), Blue = Abgr(0.353f, 0.663f, 1f, 1f), HitCol = Abgr(0.35f, 0.9f, 0.45f, 1f), MissCol = Abgr(0.95f, 0.35f, 0.35f, 1f),
        Ink = Abgr(0.08f, 0.08f, 0.08f, 1f), Panel = Abgr(0.13f, 0.14f, 0.17f, 0.97f), Line = Abgr(0.3f, 0.3f, 0.34f, 1f), Group = Abgr(0.3f, 0.65f, 1f, 1f),
        Before = Abgr(80 / 255f, 170 / 255f, 255 / 255f, 0.9f), AtShot = Abgr(1f, 225 / 255f, 60 / 255f, 0.95f), After = Abgr(1f, 135 / 255f, 40 / 255f, 0.9f);
    private static uint Abgr(float r, float g, float b, float a) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));
    private static readonly string[] Numbers = BuildNumbers(100);
    private static string[] BuildNumbers(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(CultureInfo.InvariantCulture); return a; }

    private MarksmanshipDebrief _model = Build(null);
    private static MarksmanshipDebrief Build(DebriefRun? run) => run is null ? MarksmanshipDebrief.Build(null, default, 0d) : MarksmanshipDebrief.Build(run.World, run.Man, run.RunStartSim);
    private double _runStart;
    private View _view = View.Overview;
    private int _target, _shot;
    private bool _showAim, _showGroup = true;
    private double? _replay;
    private bool _begun;

    // texts, built once
    private string _head = "", _none = "No round was recorded at a target in this run.";
    private string[] _rowName = Array.Empty<string>(), _rowHits = Array.Empty<string>(), _rowPts = Array.Empty<string>(), _rowId = Array.Empty<string>(), _stripId = Array.Empty<string>();
    private string[] _tvHead = Array.Empty<string>(), _tvFoot = Array.Empty<string>();
    private string _cardTitle = "", _cardZone = "", _cardScore = "", _cardReaction = "", _cardSteady = "";

    public string Kind => KindName;
    public bool ShowsHits => true;
    public DebriefProbe Probe { get; } = new();
    public View State => _view;
    public int TargetIndex => _target;
    public int ShotIndex => _shot;
    public MarksmanshipDebrief Model => _model;

    public void Begin(DebriefRun run)
    {
        _model = Build(run);
        _runStart = run.RunStartSim;
        _view = View.Overview; _target = 0; _shot = 0; _replay = null; _begun = true;
        var t = _model.Targets; int n = t.Count;
        _head = Inv($"{_model.Rounds} rounds, {_model.Hits} hits, {_model.Points} points");
        _rowName = new string[n]; _rowHits = new string[n]; _rowPts = new string[n]; _rowId = new string[n]; _stripId = new string[n]; _tvHead = new string[n]; _tvFoot = new string[n];
        Probe.Targets = new DebriefProbe.TargetProbe[n];
        for (int i = 0; i < n; i++)
        {
            var x = t[i];
            _rowName[i] = x.Name; _rowHits[i] = Inv($"{x.Hits} / {x.Rounds}"); _rowPts[i] = Inv($"{x.Points}");
            _rowId[i] = Inv($"##mk_row{i}"); _stripId[i] = Inv($"##mk_strip{i}");
            _tvHead[i] = Inv($"{i + 1}/{n}  {x.Name}  -  {x.Hits} hits / {x.Rounds} rounds, {x.Points} points");
            _tvFoot[i] = x.Hits == 0 ? "No hit on this target." : Inv($"Group {x.GroupMm:0} mm, centre {Side(x.CentreMm.X, "right", "left")}, {Side(x.CentreMm.Y, "high", "low")} of the middle ({x.BiasMm:0} mm off)");
            Probe.Targets[i] = new DebriefProbe.TargetProbe { Points = x.Points, Holes = x.Rounds, Hits = x.Hits, GroupMm = x.GroupMm, HolePx = new Vector2[x.Rounds] };
        }
        Probe.State = StateName(); Probe.Current = -1;
    }

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
    private static string Side(float mm, string plus, string minus) => Inv($"{MathF.Abs(mm):0} mm {(mm >= 0f ? plus : minus)}");

    public DebriefSummary Summary() => _begun ? _model.Summarise(StateName()) : DebriefSummary.None;
    private string StateName() => _view switch { View.Overview => "overview", View.TargetView => "targetView", _ => "shotCard" };

    public double? TakeReplay() { var r = _replay; _replay = null; return r; }

    // ── navigation (public so a rail / the cue can drive the same transitions the clicks do) ──
    public void OpenTarget(int i) { if (i < 0 || i >= _model.Targets.Count) return; _target = i; _view = View.TargetView; Sync(); }
    public void NextTarget(int d) { int n = _model.Targets.Count; if (n == 0) return; _target = ((_target + d) % n + n) % n; if (_view == View.ShotCard) _view = View.TargetView; Sync(); }
    public void ToOverview() { _view = View.Overview; Sync(); }
    public void OpenShot(int k)
    {
        if (_target >= _model.Targets.Count || k < 0 || k >= _model.Targets[_target].Shots.Count) return;
        _shot = k; _view = View.ShotCard;
        var s = _model.Targets[_target].Shots[k];
        var face = _model.Targets[_target].Face;
        string zone = s.Zone >= 0 && face is not null && s.Zone < face.Zones.Count && face.Zones[s.Zone].Name is { Length: > 0 } zn ? zn : s.Zone >= 0 ? Inv($"zone {s.Zone + 1}") : s.Zone == -1 ? "on the face, no zone" : "off the face";
        _cardTitle = Inv($"Shot {s.Number} - {zone} - {s.Score} pts");
        _cardZone = Inv($"{(s.Hit ? "Hit" : "Miss")}, shot {s.Number} of {_model.Targets[_target].Rounds}");
        _cardScore = Inv($"At {s.XMm:0} mm right, {s.YMm:0} mm up of the middle");
        _cardReaction = s.ReactionTime >= 0f ? Inv($"Reaction {s.ReactionTime:0.00} s") : "(static target)";
        _cardSteady = Inv($"Steadiness {s.Steadiness:0.0} mil");
        Sync();
    }
    /// <summary>The card's ◀ ▶: the previous / next shot of this target (wraps).</summary>
    public void NextShot(int d) { if (_view != View.ShotCard) return; int n = _model.Targets[_target].Shots.Count; OpenShot(((_shot + d) % n + n) % n); }
    /// <summary>The <i>Show aim</i> toggle (the checkbox's own state): each round's aim trace over the face.</summary>
    public void SetShowAim(bool on) => _showAim = on;
    public void CloseShot() { if (_view == View.ShotCard) { _view = View.TargetView; Sync(); } }
    /// <summary>"Watch this string": the target's first shot − 2 s.</summary>
    public void WatchString() { if (_target < _model.Targets.Count && _model.Targets[_target].Rounds > 0) _replay = Lead(_model.Targets[_target].FirstFiredAt); }
    /// <summary>"Seek to this shot": its FiredAt − 2 s.</summary>
    public void SeekShot() { if (_view == View.ShotCard) _replay = Lead(_model.Targets[_target].Shots[_shot].FiredAt); }
    private double Lead(double at) => Math.Max(_runStart, at - LeadSeconds);
    private void Sync() { Probe.State = StateName(); Probe.Current = _view == View.Overview ? -1 : _target; }

    // ── drawing ──
    public void Draw(Vector2 size)
    {
        var o = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        if (_model.Targets.Count == 0) { dl.AddText(ImGui.GetFont(), 13f, o + new Vector2(4f, 6f), Sub, _none); return; }
        if (_view == View.Overview) DrawOverview(dl, o, size); else DrawTarget(dl, o, size);
    }

    private void DrawOverview(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont();
        dl.AddText(font, 15f, o + new Vector2(4f, 2f), White, _head);
        float y = 28f, colHits = size.X * 0.55f, colPts = size.X * 0.80f;
        dl.AddText(font, 11.5f, o + new Vector2(8f, y), Sub, "Target"); dl.AddText(font, 11.5f, o + new Vector2(colHits, y), Sub, "Hits / rounds"); dl.AddText(font, 11.5f, o + new Vector2(colPts, y), Sub, "Points");
        y += 18f;
        dl.AddLine(o + new Vector2(4f, y), o + new Vector2(size.X - 4f, y), Line);
        y += 4f;
        int n = _model.Targets.Count;
        for (int i = 0; i < n; i++)
        {
            float ry = y + i * 22f;
            ImGui.SetCursorScreenPos(o + new Vector2(0f, ry));
            if (ImGui.Selectable(_rowId[i], false, ImGuiSelectableFlags.None, new Vector2(size.X, 20f))) OpenTarget(i);
            dl.AddText(font, 13f, o + new Vector2(8f, ry + 3f), Blue, _rowName[i]);
            dl.AddText(font, 13f, o + new Vector2(colHits, ry + 3f), White, _rowHits[i]);
            dl.AddText(font, 13f, o + new Vector2(colPts, ry + 3f), White, _rowPts[i]);
        }
        // the target strip: each face as a small picture (a click opens its view)
        float sy = y + n * 22f + 14f, sx = 8f, h = MathF.Min(64f, MathF.Max(0f, size.Y - sy - 6f));
        if (h < 16f) return;
        for (int i = 0; i < n; i++)
        {
            var t = _model.Targets[i]; float w = h * AspectOf(t);
            var p0 = o + new Vector2(sx, sy); var p1 = p0 + new Vector2(w, h);
            Picture(dl, t, p0, p1);
            ImGui.SetCursorScreenPos(p0);
            if (ImGui.InvisibleButton(_stripId[i], new Vector2(w, h))) OpenTarget(i);
            if (ImGui.IsItemHovered()) dl.AddRect(p0, p1, White, 0f, ImDrawFlags.None, 1.5f);
            sx += w + 8f;
        }
    }

    private static float AspectOf(DebriefTarget t) => t.Face is { Height: > 0f } f ? f.Width / f.Height : 1f;

    private void Picture(ImDrawListPtr dl, DebriefTarget t, Vector2 p0, Vector2 p1)
    {
        if (t.Face is { } face && t.Type != 0)
        {
            var tex = Hrot.UI.Common.Map3D.TargetFacePictures.TextureOf(t.Type, face);
            if (tex.Id != 0) { dl.AddImage((IntPtr)tex.Id, p0, p1); return; }
        }
        dl.AddRectFilled(p0, p1, Abgr(0.85f, 0.85f, 0.8f, 1f));
        dl.AddRect(p0, p1, Line);
    }

    private void DrawTarget(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont();
        var t = _model.Targets[_target]; int n = _model.Targets.Count;
        // the bar: ◀ ▶ the head · Show aim · Group · Watch this string · Overview
        ImGui.SetCursorScreenPos(o);
        if (ImGui.Button("<##mk_prev", new Vector2(24f, 22f))) NextTarget(-1);
        ImGui.SameLine(0f, 4f);
        if (ImGui.Button(">##mk_next", new Vector2(24f, 22f))) NextTarget(1);
        dl.AddText(font, 13f, o + new Vector2(64f, 4f), White, _tvHead[_target]);
        float bx = MathF.Max(64f, size.X - 440f);
        ImGui.SetCursorScreenPos(o + new Vector2(0f, 26f));
        ImGui.Checkbox("Show aim##mk_aim", ref _showAim);
        ImGui.SameLine(0f, 14f);
        ImGui.Checkbox("Group circle##mk_grp", ref _showGroup);
        ImGui.SameLine(0f, 14f);
        if (ImGui.Button("Watch this string##mk_string", new Vector2(150f, 22f))) WatchString();
        ImGui.SameLine(0f, 6f);
        if (ImGui.Button("Overview##mk_ovw", new Vector2(90f, 22f))) ToOverview();
        _ = bx;

        // the face: the picture over Width × Height metres, scaled to fit; the middle of the face is the origin of every hole
        float top = 54f, foot = 22f;
        var avail = new Vector2(size.X - 8f, MathF.Max(40f, size.Y - top - foot));
        float fw = t.Face?.Width ?? 1f, fh = t.Face?.Height ?? 1f;
        float s = MathF.Min(avail.X / fw, avail.Y / fh);   // pixels per metre
        var rectSize = new Vector2(fw * s, fh * s);
        var p0 = o + new Vector2(4f + (avail.X - rectSize.X) * 0.5f, top);
        var p1 = p0 + rectSize;
        Picture(dl, t, p0, p1);
        var c = (p0 + p1) * 0.5f;
        var tp = Probe.Targets[_target]; tp.FaceRect = (p0, p1); tp.PixelsPerMetre = s;
        float r = MathF.Max(4.5f, 0.0056f * s * 0.5f);
        var mouse = ImGui.GetMousePos(); bool click = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered();
        int clicked = -1;
        // the aim traces first (under the holes)
        if (_showAim)
            for (int k = 0; k < t.Shots.Count; k++) DrawTrace(dl, t.Shots[k], c, s);
        // the group circle and its centre under the holes: two of them lie ON the circle, and a hole is never crossed out by it
        if (_showGroup && t.Hits > 0)
        {
            var gc = c + new Vector2(t.CentreMm.X * 0.001f * s, -t.CentreMm.Y * 0.001f * s);
            if (t.GroupMm > 0f) dl.AddCircle(gc, t.GroupMm * 0.0005f * s, Group, 0, 1.5f);
            dl.AddLine(gc + new Vector2(-6f, 0f), gc + new Vector2(6f, 0f), Group, 1.5f); dl.AddLine(gc + new Vector2(0f, -6f), gc + new Vector2(0f, 6f), Group, 1.5f);
        }
        for (int k = 0; k < t.Shots.Count; k++)
        {
            var sh = t.Shots[k];
            var h = c + new Vector2(sh.XMm * 0.001f * s, -sh.YMm * 0.001f * s);
            tp.HolePx[k] = h;
            uint ring = sh.Hit ? HitCol : MissCol;
            dl.AddCircleFilled(h, r, Ink); dl.AddCircle(h, r, ring, 0, 1.5f);
            dl.AddText(font, 12f, h + new Vector2(r + 2f, -r - 10f), _view == View.ShotCard && k == _shot ? AtShot : White, Numbers[Math.Min(sh.Number, 99)]);   // the shot the card is about is amber
            if (click && Vector2.DistanceSquared(mouse, h) <= (r + 4f) * (r + 4f)) clicked = k;
        }
        dl.AddText(font, 12f, o + new Vector2(4f, size.Y - 18f), Sub, _tvFoot[_target]);
        if (_showAim)   // the legend of the trace colours (the gizmo's): before blue, the shot yellow, after orange
        {
            float lx = o.X + size.X - 250f, ly = o.Y + size.Y - 18f;
            dl.AddLine(new Vector2(lx, ly + 7f), new Vector2(lx + 14f, ly + 7f), Before, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 18f, ly), Sub, "before");
            dl.AddLine(new Vector2(lx + 74f, ly + 7f), new Vector2(lx + 88f, ly + 7f), AtShot, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 92f, ly), Sub, "the shot");
            dl.AddLine(new Vector2(lx + 156f, ly + 7f), new Vector2(lx + 170f, ly + 7f), After, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 174f, ly), Sub, "after");
        }
        if (clicked >= 0) OpenShot(clicked);
        if (_view == View.ShotCard) DrawCard(dl, o, size);
        _ = n;
    }

    private static void DrawTrace(ImDrawListPtr dl, DebriefShot sh, Vector2 c, float s)
    {
        int pts = sh.TracePoints;
        if (pts < 2) return;
        int shot = pts <= 8 ? pts - 1 : 7;   // the gizmo's rule: 7 history samples, then the shot
        var prev = c + new Vector2(sh.TraceMm[0] * 0.001f * s, -sh.TraceMm[1] * 0.001f * s);
        for (int k = 1; k < pts; k++)
        {
            var next = c + new Vector2(sh.TraceMm[k * 2] * 0.001f * s, -sh.TraceMm[k * 2 + 1] * 0.001f * s);
            dl.AddLine(prev, next, k < shot ? Before : k == shot || k == shot + 1 ? AtShot : After, 1.5f);
            prev = next;
        }
    }

    private void DrawCard(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont();
        var p0 = o + new Vector2(MathF.Max(8f, size.X - 270f), 54f); var p1 = p0 + new Vector2(260f, 164f);
        dl.AddRectFilled(p0, p1, Panel, 5f); dl.AddRect(p0, p1, Line, 5f);
        dl.AddText(font, 14f, p0 + new Vector2(10f, 8f), White, _cardTitle);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 32f), Sub, _cardZone);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 50f), Sub, _cardScore);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 68f), Sub, _cardReaction);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 86f), Sub, _cardSteady);
        ImGui.SetCursorScreenPos(p0 + new Vector2(10f, 108f));
        if (ImGui.Button("<##mk_pshot", new Vector2(24f, 22f))) NextShot(-1);
        ImGui.SameLine(0f, 4f);
        if (ImGui.Button(">##mk_nshot", new Vector2(24f, 22f))) NextShot(1);
        ImGui.SameLine(0f, 8f);
        if (ImGui.Button("Close##mk_close", new Vector2(58f, 22f))) CloseShot();
        ImGui.SetCursorScreenPos(p0 + new Vector2(10f, 134f));
        if (ImGui.Button("Seek to this shot##mk_seek", new Vector2(150f, 22f))) SeekShot();
    }
}

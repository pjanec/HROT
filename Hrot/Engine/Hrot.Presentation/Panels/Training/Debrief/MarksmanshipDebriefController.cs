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
        /// <summary>The window the picture is shown in (the zoom's clip): holes outside it are not visible.</summary>
        public (Vector2 Min, Vector2 Max) ViewRect;
        public float PixelsPerMetre;
        /// <summary>The view is the fit on the group (the default), not the whole face.</summary>
        public bool Zoomed;
    }
    public string State = "";
    public TargetProbe[] Targets = Array.Empty<TargetProbe>();
    /// <summary>The target whose view is up (−1 outside a target view).</summary>
    public int Current = -1;
    /// <summary>The indicator table's rows as last drawn in the Overview (U2-7): the row's rectangle, for a rail / frame check.</summary>
    public (Vector2 Min, Vector2 Max)[] IndicatorRows = Array.Empty<(Vector2, Vector2)>();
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
    /// <summary>The group fit never shows less than this much face (m) in either direction.</summary>
    public const float MinViewM = 0.10f;

    private static readonly uint White = Abgr(1f, 1f, 1f, 1f), Sub = Abgr(0.784f, 0.784f, 0.816f, 1f), Blue = Abgr(0.353f, 0.663f, 1f, 1f), HitCol = Abgr(0.35f, 0.9f, 0.45f, 1f), MissCol = Abgr(0.95f, 0.35f, 0.35f, 1f),
        Ink = Abgr(0.08f, 0.08f, 0.08f, 1f), Panel = Abgr(0.13f, 0.14f, 0.17f, 0.97f), Line = Abgr(0.3f, 0.3f, 0.34f, 1f), Group = Abgr(0.3f, 0.65f, 1f, 1f),
        Before = Abgr(80 / 255f, 170 / 255f, 255 / 255f, 0.9f), AtShot = Abgr(1f, 225 / 255f, 60 / 255f, 0.95f), After = Abgr(1f, 135 / 255f, 40 / 255f, 0.9f);
    private static uint Abgr(float r, float g, float b, float a) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));
    // ⭐ R-4139 — an icon is drawn in the colour of its MEANING, from the ONE table the HUD uses (IndicatorIcons): score = bullseye (red), hits = circle-dot (green), steadiness = hand (teal), a time = stopwatch (amber)
    private static uint FromRgb(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);
    private static readonly string GBullseye = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("bullseye"), GHits = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("circle-dot"), GHand = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("hand"), GWatch = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("stopwatch");
    private static readonly uint CBullseye = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("bullseye")), CHits = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("circle-dot")), CHand = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("hand")), CWatch = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("stopwatch"));
    private const float IconW = 22f;
    /// <summary>Draws <paramref name="text"/> after the icon <paramref name="glyph"/> at <paramref name="at"/>; returns the x after it (the text's width on the same font size).</summary>
    private static float IconText(ImDrawListPtr dl, ImFontPtr font, float size, Vector2 at, string glyph, uint iconCol, string text, uint textCol)
    {
        dl.AddText(font, size, at, iconCol, glyph);
        dl.AddText(font, size, at + new Vector2(IconW, 0f), textCol, text);
        return at.X + IconW + font.CalcTextSizeA(size, float.MaxValue, 0f, text).X;
    }
    private static readonly string[] Numbers = BuildNumbers(100);
    private static string[] BuildNumbers(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(CultureInfo.InvariantCulture); return a; }

    private MarksmanshipDebrief _model = Build(null);
    private static MarksmanshipDebrief Build(DebriefRun? run) => run is null ? MarksmanshipDebrief.Build(null, default, 0d) : MarksmanshipDebrief.Build(run.World, run.Man, run.RunStartSim);
    private double _runStart;
    private View _view = View.Overview;
    private int _target, _shot;
    private bool _showAim, _showGroup = true, _wholeFace;
    private bool _cardLeft, _justOpened;   // the card opens on the side AWAY from the hole clicked (it must not land under the pointer); its buttons wait one frame
    private double? _replay;
    private bool _begun;

    // texts, built once
    private string _headPts = "", _headHits = "", _headRounds = "", _none = "No round was recorded at a target in this run.";
    private string[] _rowName = Array.Empty<string>(), _rowHits = Array.Empty<string>(), _rowPts = Array.Empty<string>(), _rowId = Array.Empty<string>(), _stripId = Array.Empty<string>();
    private string[] _holeId = Array.Empty<string>();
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
        _view = View.Overview; _target = 0; _shot = 0; _replay = null; _seekShotAt = null; _begun = true;
        var t = _model.Targets; int n = t.Count;
        _headPts = Inv($"{_model.Points} points"); _headHits = Inv($"{_model.Hits} hits"); _headRounds = Inv($"of {_model.Rounds} rounds");
        _rowName = new string[n]; _rowHits = new string[n]; _rowPts = new string[n]; _rowId = new string[n]; _stripId = new string[n]; _tvHead = new string[n]; _tvFoot = new string[n];
        Probe.Targets = new DebriefProbe.TargetProbe[n];
        int maxShots = 0; for (int i = 0; i < n; i++) maxShots = Math.Max(maxShots, t[i].Rounds);
        _holeId = new string[maxShots]; for (int k = 0; k < maxShots; k++) _holeId[k] = Inv($"##mk_hole{k}");
        int ni = _model.Indicators.Count;
        Probe.IndicatorRows = new (Vector2, Vector2)[ni];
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

    public DebriefSummary Summary()
    {
        if (!_begun) return DebriefSummary.None;
        var sum = _model.Summarise(StateName());
        for (int i = 0; i < sum.Targets.Length && i < Probe.Targets.Length; i++)
        {
            var tp = Probe.Targets[i]; var t = _model.Targets[i];
            if (tp.PixelsPerMetre <= 0f || t.Face is not { } face) continue;
            float worst = 0f; var (p0, p1) = tp.FaceRect;
            for (int k = 0; k < t.Shots.Count; k++)
            {
                // the INDEPENDENT mapping: the face's own rectangle, its centre the face's origin, x right, y up
                float ex = p0.X + (t.Shots[k].XMm * 0.001f / face.Width + 0.5f) * (p1.X - p0.X), ey = p0.Y + (0.5f - t.Shots[k].YMm * 0.001f / face.Height) * (p1.Y - p0.Y);
                worst = MathF.Max(worst, MathF.Max(MathF.Abs(tp.HolePx[k].X - ex), MathF.Abs(tp.HolePx[k].Y - ey)));
            }
            sum.Targets[i] = sum.Targets[i] with { HoleErrorPx = worst, Zoomed = tp.Zoomed };
        }
        return _seekShotAt is { } ssa ? sum with { SeekShotAt = ssa } : sum;
    }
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
    /// <summary>The <i>Whole face</i> toggle: the view fits the whole face instead of the group (the default, T9).</summary>
    public void SetWholeFace(bool on) => _wholeFace = on;
    public void CloseShot() { if (_view == View.ShotCard) { _view = View.TargetView; Sync(); } }
    /// <summary>"Watch this string": the target's first shot − 2 s.</summary>
    public void WatchString() { if (_target < _model.Targets.Count && _model.Targets[_target].Rounds > 0) _replay = Lead(_model.Targets[_target].FirstFiredAt); }
    /// <summary>"Seek to this shot": its FiredAt − 2 s.</summary>
    public void SeekShot() { if (_view == View.ShotCard) { _seekShotAt = _model.Targets[_target].Shots[_shot].FiredAt; _replay = Lead(_seekShotAt.Value); } }
    private double? _seekShotAt;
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
        float hx = IconText(dl, font, 15f, o + new Vector2(4f, 2f), GBullseye, CBullseye, _headPts, White) + 22f;
        hx = IconText(dl, font, 15f, new Vector2(hx, o.Y + 2f), GHits, CHits, _headHits, White) + 8f;
        dl.AddText(font, 15f, new Vector2(hx, o.Y + 2f), Sub, _headRounds);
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
        // ⭐ U2-7 — the indicator table: icon (the colour of its meaning) · name · the value in its unit · the bar (T6's right half)
        float iy = y + n * 22f + 8f;
        var inds = _model.Indicators;
        if (inds.Count > 0)
        {
            dl.AddText(font, 11.5f, o + new Vector2(8f, iy), Sub, "Indicator"); iy += 18f;
            float barX = size.X * 0.55f, barW = size.X * 0.30f;
            for (int i = 0; i < inds.Count; i++)
            {
                var d = inds[i]; float ry = iy + i * 20f;
                dl.AddText(font, 13f, o + new Vector2(8f, ry), FromRgb(d.IconRgb), d.Glyph);
                dl.AddText(font, 13f, o + new Vector2(8f + IconW, ry), White, d.Name);
                dl.AddText(font, 13f, o + new Vector2(size.X * 0.40f, ry), White, d.ValueText);
                var b0 = o + new Vector2(barX, ry + 3f); var b1 = b0 + new Vector2(barW, 10f);
                dl.AddRectFilled(b0, b1, Line, 3f);
                if (d.Fill > 0f) dl.AddRectFilled(b0, new Vector2(b0.X + barW * d.Fill, b1.Y), FromRgb(d.BarRgb), 3f);
                Probe.IndicatorRows[i] = (o + new Vector2(0f, ry), o + new Vector2(size.X, ry + 18f));
            }
            iy += inds.Count * 20f;
        }
        // the target strip: each face as a small picture (a click opens its view)
        float sy = MathF.Max(y + n * 22f + 14f, iy + 6f), sx = 8f, h = MathF.Min(64f, MathF.Max(0f, size.Y - sy - 6f));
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

    private void Picture(ImDrawListPtr dl, DebriefTarget t, Vector2 p0, Vector2 p1) => Picture(dl, t, p0, p1, Vector2.Zero, Vector2.One, false);

    /// <summary>The face picture over <paramref name="p0"/>…<paramref name="p1"/>, showing its sub-rectangle <paramref name="uv0"/>…<paramref name="uv1"/> (the zoom); <paramref name="sharp"/> = the high-resolution debrief texture (the target view), else the 3-D one (the overview strip).</summary>
    private void Picture(ImDrawListPtr dl, DebriefTarget t, Vector2 p0, Vector2 p1, Vector2 uv0, Vector2 uv1, bool sharp = true)
    {
        if (t.Face is { } face && t.Type != 0)
        {
            var tex = sharp ? Hrot.UI.Common.Map3D.TargetFacePictures.DebriefTextureOf(t.Type, face) : Hrot.UI.Common.Map3D.TargetFacePictures.TextureOf(t.Type, face);
            if (tex.Id != 0) { dl.AddImage((IntPtr)tex.Id, p0, p1, uv0, uv1); return; }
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
        ImGui.Checkbox("Whole face##mk_whole", ref _wholeFace);
        ImGui.SameLine(0f, 14f);
        if (ImGui.Button("Watch this string##mk_string", new Vector2(150f, 22f))) WatchString();
        ImGui.SameLine(0f, 6f);
        if (ImGui.Button("Overview##mk_ovw", new Vector2(90f, 22f))) ToOverview();
        _ = bx;

        // the view: by default a FIT ON THE GROUP (T9) — the holes' bounding box (plus every trace point while Show aim is on) with a margin of 25 % each side, never less than 0.10 m of face — else the whole face
        float top = 54f, foot = 22f;
        var avail = new Vector2(size.X - 8f, MathF.Max(40f, size.Y - top - foot));
        float fw = t.Face?.Width ?? 1f, fh = t.Face?.Height ?? 1f;
        float vw = fw, vh = fh, vx = 0f, vy = 0f;   // the view's extent (m) and middle (mm from the face's)
        bool zoomed = !_wholeFace && t.Shots.Count > 0;
        if (zoomed)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int k = 0; k < t.Shots.Count; k++)
            {
                var sh = t.Shots[k];
                minX = MathF.Min(minX, sh.XMm); maxX = MathF.Max(maxX, sh.XMm); minY = MathF.Min(minY, sh.YMm); maxY = MathF.Max(maxY, sh.YMm);
                if (!_showAim) continue;
                for (int q = 0; q < sh.TracePoints; q++)
                {
                    float tx = sh.TraceMm[q * 2], ty = sh.TraceMm[q * 2 + 1];
                    minX = MathF.Min(minX, tx); maxX = MathF.Max(maxX, tx); minY = MathF.Min(minY, ty); maxY = MathF.Max(maxY, ty);
                }
            }
            vw = MathF.Max((maxX - minX) * 1.5f * 0.001f, MinViewM); vh = MathF.Max((maxY - minY) * 1.5f * 0.001f, MinViewM);
            vx = (minX + maxX) * 0.5f; vy = (minY + maxY) * 0.5f;
        }
        float s = MathF.Min(avail.X / vw, avail.Y / vh);   // pixels per metre
        var aMin = o + new Vector2(4f, top); var aMax = aMin + avail;
        var aMid = (aMin + aMax) * 0.5f;
        var c = aMid + new Vector2(-vx * 0.001f * s, vy * 0.001f * s);   // where the face's middle falls
        var halfFace = new Vector2(fw * s * 0.5f, fh * s * 0.5f);
        var p0 = c - halfFace; var p1 = c + halfFace;                    // the whole face's pixel rectangle (the part outside the window is clipped)
        dl.PushClipRect(aMin, aMax, true);
        var ip0 = Vector2.Max(p0, aMin); var ip1 = Vector2.Min(p1, aMax);
        if (ip1.X > ip0.X && ip1.Y > ip0.Y) Picture(dl, t, ip0, ip1, (ip0 - p0) / (p1 - p0), (ip1 - p0) / (p1 - p0));
        var tp = Probe.Targets[_target]; tp.FaceRect = (p0, p1); tp.ViewRect = (aMin, aMax); tp.PixelsPerMetre = s; tp.Zoomed = zoomed;
        float r = MathF.Max(4.5f, 0.0056f * s * 0.5f);
        var mouse = ImGui.GetMousePos(); bool click = ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered() && mouse.X >= aMin.X && mouse.X <= aMax.X && mouse.Y >= aMin.Y && mouse.Y <= aMax.Y;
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
            if (h.X >= aMin.X && h.X <= aMax.X && h.Y >= aMin.Y && h.Y <= aMax.Y)   // ⭐ also an ITEM, so a scenario's ui row can open the shot's card by its id (##mk_hole<k>)
            {
                ImGui.SetCursorScreenPos(h - new Vector2(r + 4f)); if (ImGui.InvisibleButton(_holeId[k], new Vector2(2f * (r + 4f)))) clicked = k;
            }
        }
        dl.PopClipRect();
        dl.AddText(font, 12f, o + new Vector2(4f, size.Y - 18f), Sub, _tvFoot[_target]);
        if (_showAim)   // the legend of the trace colours (the gizmo's): before blue, the shot yellow, after orange
        {
            float lx = o.X + size.X - 250f, ly = o.Y + size.Y - 18f;
            dl.AddLine(new Vector2(lx, ly + 7f), new Vector2(lx + 14f, ly + 7f), Before, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 18f, ly), Sub, "before");
            dl.AddLine(new Vector2(lx + 74f, ly + 7f), new Vector2(lx + 88f, ly + 7f), AtShot, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 92f, ly), Sub, "the shot");
            dl.AddLine(new Vector2(lx + 156f, ly + 7f), new Vector2(lx + 170f, ly + 7f), After, 2f); dl.AddText(font, 11.5f, new Vector2(lx + 174f, ly), Sub, "after");
        }
        if (clicked >= 0) { _cardLeft = tp.HolePx[clicked].X > aMid.X; OpenShot(clicked); _justOpened = true; }
        if (_view == View.ShotCard) DrawCard(dl, o, size);
        _ = n;
    }

    private static void DrawTrace(ImDrawListPtr dl, DebriefShot sh, Vector2 c, float s)
    {
        int pts = sh.TracePoints;
        if (pts < 2) return;
        int shot = Math.Min(sh.ShotPoint, pts - 1);   // the record's own start-line index, as the gizmo reads it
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
        var p0 = o + new Vector2(_cardLeft ? 8f : MathF.Max(8f, size.X - 270f), 54f); var p1 = p0 + new Vector2(260f, 164f);
        dl.AddRectFilled(p0, p1, Panel, 5f); dl.AddRect(p0, p1, Line, 5f);
        IconText(dl, font, 14f, p0 + new Vector2(10f, 8f), GBullseye, CBullseye, _cardTitle, White);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 32f), Sub, _cardZone);
        dl.AddText(font, 12.5f, p0 + new Vector2(10f, 50f), Sub, _cardScore);
        IconText(dl, font, 12.5f, p0 + new Vector2(10f, 68f), GWatch, CWatch, _cardReaction, Sub);
        IconText(dl, font, 12.5f, p0 + new Vector2(10f, 86f), GHand, CHand, _cardSteady, Sub);
        bool wait = _justOpened; _justOpened = false;   // the click that opened the card is not a click on its buttons
        if (wait) ImGui.BeginDisabled();
        ImGui.SetCursorScreenPos(p0 + new Vector2(10f, 108f));
        if (ImGui.Button("<##mk_pshot", new Vector2(24f, 22f))) NextShot(-1);
        ImGui.SameLine(0f, 4f);
        if (ImGui.Button(">##mk_nshot", new Vector2(24f, 22f))) NextShot(1);
        ImGui.SameLine(0f, 8f);
        if (ImGui.Button("Close##mk_close", new Vector2(58f, 22f))) CloseShot();
        ImGui.SetCursorScreenPos(p0 + new Vector2(10f, 134f));
        if (ImGui.Button("Seek to this shot##mk_seek", new Vector2(150f, 22f))) SeekShot();
        if (wait) ImGui.EndDisabled();
    }
}

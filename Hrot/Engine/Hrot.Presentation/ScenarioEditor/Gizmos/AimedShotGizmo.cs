using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Physics.BodyParts;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐⭐ U-3 (docs/designs/training/DESIGN_Marksmanship_Training.md §5d, CE-4807; T-37) — the <b>aimed-shot</b> debug layer: for each recorded <see cref="AimedShot"/> with <c>FiredAt ≤ now</c>, ON its target's face plane
/// (<see cref="TargetScoring.PlaneOf"/>: the prop's pose, face x = the shooter's right, y = up, metres = mm / 1000):
/// <list type="bullet">
/// <item>the <b>trace</b> — the bore line's path across the face as a polyline, coloured by TIME: <b>blue</b> before the shot (the approach), <b>yellow</b> at the shot (the two segments that meet the shot's own point), <b>orange</b> after
/// (the follow-through);</item>
/// <item>the <b>hole</b> — a filled mark at (<c>FaceX</c>, <c>FaceY</c>) with its NUMBER (U3-2: its order among the same <c>Man</c>'s records on that <c>Target</c> by <c>FiredAt</c>), drawn as seven-segment digits ON the face plane
/// (the text primitive has no height in 3-D: it sits on the ground);</item>
/// <item>the <b>bore line</b> — from the shot's <c>Start</c> (the eye) to the hole.</item>
/// </list>
/// ⭐ It reads the RECORDED record (as <see cref="FireTraceGizmo"/> reads <c>ShotTraces</c>), so live, a replay seek and the API agree, and there is NO host check here (uniform membership): who may SEE the layer is
/// <see cref="AimGate"/>, applied where the layer mask is built. ⛔ No LINQ, no steady-state allocation (U3-4): a cached query, a reused entity buffer, index loops. Layer <see cref="DebugTraceLayers.TrainingAim"/>.
/// The shot's trace point is <c>AimedShot.ShotIndex</c> (the round's start line; 7 with a full history, smaller right after the device came up, 0 for a strike with no fire event) — read from the record, never inferred.
/// </summary>
[GizmoProjector]
public sealed class AimedShotGizmo : IGlobalStatelessGizmo
{
    public const byte Layer = DebugTraceLayers.TrainingAim;
    /// <summary>The hole mark's radius (m) — a mark to see, not the bullet's 2.8 mm.</summary>
    public const float HoleRadius = 0.015f;
    /// <summary>How far in front of the face plane the marks float (m), so they do not z-fight the face picture.</summary>
    public const float Lift = 0.004f;
    /// <summary>The seven-segment digit's height / width / gap (m), and where it starts from the hole.</summary>
    public const float DigitH = 0.045f, DigitW = 0.024f, DigitGap = 0.008f, DigitOffset = 0.02f;

    public static readonly Rgba32 Before = new(80, 170, 255, 235), AtShot = new(255, 225, 60, 240), After = new(255, 135, 40, 235);
    private static readonly Rgba32 HoleFill = new(25, 25, 25, 255), HoleRing = new(255, 255, 255, 255), Bore = new(210, 210, 210, 150), Digit = new(255, 255, 255, 255);

    // a..g = top, top-right, bottom-right, bottom, bottom-left, top-left, middle
    private static readonly byte[] Segments = { 0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111 };

    private EntityRepository? _repo;
    private EntityQuery? _records;
    private Entity[] _buf = new Entity[16];

    /// <summary>How many line segments the number <paramref name="n"/> (1…99) is drawn with — what a rail counts.</summary>
    public static int SegmentCount(int n)
    {
        int c = 0;
        if (n >= 10) c += Pop(Segments[(n / 10) % 10]);
        return c + Pop(Segments[n % 10]);
    }

    private static int Pop(byte b) { int c = 0; for (; b != 0; b >>= 1) c += b & 1; return c; }

    public void Draw(ISimulationView view, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AimedShot>()) return;
        if (!ReferenceEquals(repo, _repo)) { _repo = repo; _records = repo.Query().With<AimedShot>().Build(); }
        double now = DebugTraceClock.Now(repo);

        int n = 0;
        foreach (var e in _records!)
        {
            if ((double)repo.GetComponentRO<AimedShot>(e).FiredAt > now) continue;
            if (n == _buf.Length) Array.Resize(ref _buf, n * 2);   // grown, never shrunk
            _buf[n++] = e;
        }

        for (int i = 0; i < n; i++)
        {
            ref readonly var s = ref repo.GetComponentRO<AimedShot>(_buf[i]);
            bool onFace = TargetScoring.PlaneOf(repo, s.Target, out var centre, out var normal, out var right, out _);
            // ⭐ CE-4817 (E9-9) — a MAN: the record's own PlaneOrigin (his torso centre at the close) and ONE basis (FigurePlane.Basis); no origin ⇒ nothing to draw on
            if (!onFace)
            {
                if (s.PlaneOrigin == default) continue;
                centre = s.PlaneOrigin;
                FigurePlane.Basis(centre, s.Start, out normal, out right);
            }
            var lifted = centre + normal * Lift;

            // U3-2 — the hole's number: its order among the same man's records on that target, by FiredAt (ties: the entity order)
            int number = 1;
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                ref readonly var o = ref repo.GetComponentRO<AimedShot>(_buf[j]);
                if (o.Man != s.Man || o.Target != s.Target) continue;
                double fo = (double)o.FiredAt, fs = (double)s.FiredAt;
                if (fo < fs || (fo == fs && _buf[j].Index < _buf[i].Index)) number++;
            }

            DrawTrace(draw, in s, lifted, right);
            Vector3 hole;
            if (onFace) hole = At(lifted, right, s.FaceX, s.FaceY);
            else if (s.Outcome == AimedShotOutcome.Hit && FigurePlane.PartPoint(repo, s.Target, s.HitPart, new Vector3(HitMarks.Unquantise(s.HitX), HitMarks.Unquantise(s.HitY), HitMarks.Unquantise(s.HitZ)), out var struck)) hole = struck;
            else if (s.Points > 0) { var p0 = s.PointAt(Math.Min(s.ShotIndex, s.Points - 1)); hole = At(lifted, right, p0.X, p0.Y); }   // a miss, or he is gone: the start line's point on the plane
            else hole = lifted;
            draw.DrawLine(s.Start, hole, Bore, 1f, layer: Layer);
            draw.DrawSphere(hole, HoleRadius, HoleRing, layer: Layer, fillColor: HoleFill);
            DrawNumber(draw, hole + right * DigitOffset, right, number);
        }
    }

    private static Vector3 At(Vector3 origin, Vector3 right, short xMm, short yMm) => origin + right * (xMm * 0.001f) + new Vector3(0f, 0f, yMm * 0.001f);

    private static void DrawTrace(IDebugDrawBuilder draw, in AimedShot s, Vector3 origin, Vector3 right)
    {
        int points = s.Points;
        if (points < 2) return;
        int shot = Math.Min(s.ShotIndex, points - 1);   // ⭐ the record's own start-line index (backend 1d01fc6307) — no inference
        var prev = At(origin, right, s.PointAt(0).X, s.PointAt(0).Y);
        for (int k = 1; k < points; k++)
        {
            var p = s.PointAt(k);
            var next = At(origin, right, p.X, p.Y);
            // before the shot blue; the two segments that touch the shot's point yellow; after it orange
            var color = k < shot ? Before : k == shot || k == shot + 1 ? AtShot : After;
            draw.DrawLine(prev, next, color, 1.5f, layer: Layer);
            prev = next;
        }
    }

    private static void DrawNumber(IDebugDrawBuilder draw, Vector3 at, Vector3 right, int number)
    {
        if (number > 99) number %= 100;
        if (number >= 10) { DrawDigit(draw, at, right, number / 10); at += right * (DigitW + DigitGap); }
        DrawDigit(draw, at, right, number % 10);
    }

    private static void DrawDigit(IDebugDrawBuilder draw, Vector3 at, Vector3 right, int d)
    {
        byte m = Segments[d];
        float w = DigitW, h = DigitH, mid = h * 0.5f;
        // corners: (x, y) from the digit's bottom-left on the face plane
        if ((m & 1) != 0) Seg(draw, at, right, 0, h, w, h);       // a top
        if ((m & 2) != 0) Seg(draw, at, right, w, h, w, mid);     // b top-right
        if ((m & 4) != 0) Seg(draw, at, right, w, mid, w, 0);     // c bottom-right
        if ((m & 8) != 0) Seg(draw, at, right, 0, 0, w, 0);       // d bottom
        if ((m & 16) != 0) Seg(draw, at, right, 0, mid, 0, 0);    // e bottom-left
        if ((m & 32) != 0) Seg(draw, at, right, 0, h, 0, mid);    // f top-left
        if ((m & 64) != 0) Seg(draw, at, right, 0, mid, w, mid);  // g middle
    }

    private static void Seg(IDebugDrawBuilder draw, Vector3 at, Vector3 right, float x0, float y0, float x1, float y1)
        => draw.DrawLine(at + right * x0 + new Vector3(0f, 0f, y0), at + right * x1 + new Vector3(0f, 0f, y1), Digit, 1.5f, layer: Layer);
}

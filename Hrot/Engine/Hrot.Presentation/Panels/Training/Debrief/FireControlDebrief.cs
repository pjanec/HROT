using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;

namespace Hrot.UI.Common.Panels;

/// <summary>What a fire-control target is, as far as the records say (F7-7, interim): a vehicle (a hit at it had no body part, or its live figure is a lane vehicle), a man (a hit had a part) or unknown.</summary>
public enum FcKind { Unknown, Man, Vehicle }

/// <summary>One exposure window of a target (the row's own): when it began and ended (sim s; an open window ends at the run's now), whether it is still open, and the share of it used before the first hit
/// (<see cref="FireControlRules.WindowUsed"/>; −1 for an open window: not judged).</summary>
public readonly record struct FcWindow(double From, double To, bool Open, float Used);

/// <summary>One BURST at a target (rounds of one weapon less than <see cref="FireControlRules.BurstGapSeconds"/> apart): when it began (sim s), its rounds, how many struck, the range of its first round and the mean tracking error around it (−1 unknown).</summary>
public readonly record struct FcBurst(double At, double End, int Rounds, int Hits, float RangeM, float AimErrMrad);

/// <summary>One tracking sample of the target's ring: the sim second and the angle in mrad.</summary>
public readonly record struct FcSample(double At, float Mrad);

/// <summary>One round at a target with its place on the target's plane (metres from the plane centre: x the shooter's right, y up) and the shot's own place in the world (the plane's origin at the close) for the range map.</summary>
public sealed record FcShot(double FiredAt, bool Hit, bool Placed, float X, float Y, Vector3 PlaneOrigin, Vector3 Start, float RangeM, string Label, int BurstIndex);

/// <summary>One target of the fire-control debrief: its engagement card (hits, rounds, outcome — the SAME model the engagement debrief shows) and the series the fire-control page adds.</summary>
public sealed record FireControlTarget(EngagementFigure Card, string Id, FcKind Kind, float PlaneW, float PlaneH, bool SizeKnown, FcWindow[] Windows, FcBurst[] Bursts, FcSample[] Track, float TrackMeanMrad,
                                       float ExposureUsed, FcShot[] Shots, Vector3 Position, bool HasPosition);

/// <summary>
/// ⭐⭐ CE-4825 FC-S2 (docs/designs/training/DESIGN_Fire_Control_Training.md §7a F7-1…F7-7) — the PURE model of the FIRE-CONTROL debrief: the engagement model (<see cref="EngagementDebrief.FromWorld"/> — the cards, hits, rounds, outcome, run
/// scope; ruling 9: the card logic once) plus, per target, the series the page needs: the exposure WINDOWS with the share used, the BURSTS (grouped by <see cref="FireControlRules"/>, the ONE copy the measures call too), the tracking ring and its
/// mean (<c>MeanTrackMrad</c>), and every shot's place on the target's plane. Read from the rows and the decided records only, so it works after the course removed its targets.
/// ⚠ Interim (F7-4 / F7-7, waiting on backend): no recorded PATH ⇒ the range map has no path line; the target's KIND and PLANE SIZE are not recorded ⇒ a vehicle when a hit had no part or its live figure still resolves, the size from the live
/// plane else <see cref="SizeKnown"/> false (a default box); the miss labels are over / short and left / right of centre (behind / ahead need the direction of travel).
/// </summary>
public sealed class FireControlDebrief
{
    public static readonly FireControlDebrief Empty = new() { Engagement = EngagementDebrief.Empty };

    /// <summary>The unknown plane's size: a car's hull side × a default height.</summary>
    public const float DefaultPlaneW = 4.5f, DefaultPlaneH = 2.0f;

    public EngagementDebrief Engagement { get; private init; } = EngagementDebrief.Empty;
    public IReadOnlyList<FireControlTarget> Targets { get; private init; } = Array.Empty<FireControlTarget>();
    /// <summary>The firing point (the mean start of the rounds), when any round was fired.</summary>
    public Vector3 FiringPoint { get; private init; }
    public bool HasFiringPoint { get; private init; }
    /// <summary>The run's start and the last second anything happened (sim s): the timeline's axis.</summary>
    public double RunStart { get; private init; }
    public double End { get; private init; }
    /// <summary>Enemies only (a no-shoot target is not an enemy): rounds ÷ bursts (the BurstDiscipline measure's value), the mean share of the closed windows used (ExposureUsed's), the mean tracking error in mrad (TrackingError's); −1 = none.</summary>
    public float RoundsPerBurst { get; private init; } = -1f;
    public float ExposureUsedMean { get; private init; } = -1f;
    public float TrackMeanMrad { get; private init; } = -1f;

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    /// <summary>The model of the run <paramref name="episode"/> of <paramref name="man"/>, read from <paramref name="world"/> (the rows and decided records only; the live world only for the interim kind / plane size).</summary>
    public static FireControlDebrief FromWorld(EntityRepository? world, Entity man, double runStart, Guid episode = default, string title = "")
    {
        var eng = EngagementDebrief.FromWorld(world, man, runStart, episode, title);
        if (world is null || eng.Figures.Count == 0) return new FireControlDebrief { Engagement = eng, RunStart = runStart, End = runStart };
        double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : double.NaN;

        // the decided records of this run, oldest first
        var recs = new List<(double At, Entity E)>();
        if (world.IsComponentTypeRegistered<AimedShot>())
            foreach (var e in world.Query().With<AimedShot>().Build())
            {
                ref readonly var s = ref world.GetComponentRO<AimedShot>(e);
                if (EngagementDebrief.TakesRecord(in s, man, runStart, episode)) recs.Add(((double)s.FiredAt, e));
            }
        recs.Sort((a, b) => { int c = a.At.CompareTo(b.At); return c != 0 ? c : a.E.Index.CompareTo(b.E.Index); });

        var rows = new Dictionary<Entity, Entity>();
        foreach (var e in world.Query().With<Fdp.Toolkit.Combat.EngagementFigure>().Build())
        {
            ref readonly var r = ref world.GetComponentRO<Fdp.Toolkit.Combat.EngagementFigure>(e);
            if ((Guid)r.Episode == episode) rows[r.Figure] = e;
        }

        double last = runStart; Vector3 sumStart = default; int nStart = 0;
        var targets = new List<FireControlTarget>(eng.Figures.Count);
        int men = 0, vehicles = 0; double rounds = 0, bursts = 0, usedSum = 0, trackSum = 0; int usedN = 0, trackN = 0;
        for (int i = 0; i < eng.Figures.Count; i++)
        {
            var card = eng.Figures[i];
            string id = (card.NoShoot ? "N" : "T") + (card.NoShoot ? ++men : ++vehicles).ToString(CultureInfo.InvariantCulture);
            var mine = new List<(double At, Entity E)>();
            foreach (var r in recs) if (world.GetComponentRO<AimedShot>(r.E).Target == card.Entity) mine.Add(r);

            // the row: windows and the tracking ring
            var windows = Array.Empty<FcWindow>(); var track = Array.Empty<FcSample>(); float trackMean = -1f;
            if (rows.TryGetValue(card.Entity, out var rowEntity))
            {
                ref readonly var row = ref world.GetComponentRO<Fdp.Toolkit.Combat.EngagementFigure>(rowEntity);
                int wn = Math.Min((int)row.ExposureCount, Fdp.Toolkit.Combat.EngagementFigure.ExposureCapacity);
                windows = new FcWindow[wn];
                for (int w = 0; w < wn; w++)
                {
                    var win = row.ExposureAt(w); double from = win.From.Seconds, to = win.To.Seconds; bool open = to < 0d;
                    if (open) to = double.IsNaN(now) ? Math.Max(from, mine.Count > 0 ? mine[^1].At : from) : Math.Max(from, now);
                    float used = -1f;
                    if (!open)
                    {
                        double firstHit = double.NaN;
                        foreach (var r in mine) { ref readonly var s = ref world.GetComponentRO<AimedShot>(r.E); if (s.Outcome == (byte)AimedShotOutcome.Hit && r.At >= from && r.At <= to) { firstHit = r.At; break; } }
                        used = (float)FireControlRules.WindowUsed(from, to, firstHit);
                    }
                    windows[w] = new FcWindow(from, to, open, used);
                    last = Math.Max(last, to);
                }
                int tn = row.TrackCount; track = new FcSample[tn];
                for (int k = 0; k < tn; k++) { var t = row.TrackAt(k); track[k] = new FcSample(t.At, t.Mrad10 / 10f); last = Math.Max(last, t.At); }
                if (tn > 0) trackMean = row.MeanTrackMrad();
            }

            // the bursts: one weapon's rounds at this target less than the gap apart
            var burstList = new List<FcBurst>(); var shotBurst = new int[mine.Count];
            double prevAt = double.NaN; Entity prevShooter = default; int prevNet = 0; int cur = -1;
            double bStart = 0, bEnd = 0; int bRounds = 0, bHits = 0; float bRange = -1f;
            void Flush() { if (cur >= 0) burstList.Add(new FcBurst(bStart, bEnd, bRounds, bHits, bRange, AimError(track, bStart, bEnd))); }
            for (int k = 0; k < mine.Count; k++)
            {
                ref readonly var s = ref world.GetComponentRO<AimedShot>(mine[k].E);
                bool same = FireControlRules.SameWeapon(prevShooter, prevNet, s.Shooter, s.ShooterNet);
                if (cur < 0 || FireControlRules.OpensBurst(prevAt, mine[k].At, same))
                {
                    Flush(); cur++; bStart = mine[k].At; bRounds = 0; bHits = 0; bRange = s.Range > 0f ? s.Range : -1f;
                }
                bEnd = mine[k].At; bRounds++; if (s.Outcome == (byte)AimedShotOutcome.Hit) bHits++;
                shotBurst[k] = cur; prevAt = mine[k].At; prevShooter = s.Shooter; prevNet = s.ShooterNet;
            }
            Flush();

            // the kind (interim F7-7) and the plane
            bool anyVehicleHit = false, anyManHit = false, liveVehicle = false;
            foreach (var r in mine) { ref readonly var s = ref world.GetComponentRO<AimedShot>(r.E); if (s.Outcome == (byte)AimedShotOutcome.Hit) { if (s.HitPart == AimedShot.NoPart) anyVehicleHit = true; else anyManHit = true; } }
            if (!card.Entity.IsNull && world.IsAlive(card.Entity)) liveVehicle = Fdp.Toolkit.Combat.Engagement.IsVehicleFigure(world, card.Entity);
            var kind = anyVehicleHit || liveVehicle ? FcKind.Vehicle : anyManHit ? FcKind.Man : FcKind.Unknown;

            float pw = DefaultPlaneW, ph = DefaultPlaneH; bool sizeKnown = kind == FcKind.Man;
            if (kind == FcKind.Man) { pw = FigurePlane.Width; ph = FigurePlane.Height; }
            Vector3 posSum = default; int posN = 0;
            var shots = new FcShot[mine.Count];
            if (kind == FcKind.Vehicle && liveVehicle && mine.Count > 0)
            {
                ref readonly var s0 = ref world.GetComponentRO<AimedShot>(mine[0].E);
                FigurePlane.Basis(s0.PlaneOrigin, s0.Start, out var normal, out _);
                FigurePlane.Extent(world, card.Entity, normal, out pw, out ph); sizeKnown = true;
            }
            for (int k = 0; k < mine.Count; k++)
            {
                ref readonly var s = ref world.GetComponentRO<AimedShot>(mine[k].E);
                bool hit = s.Outcome == (byte)AimedShotOutcome.Hit, placed; float x, y;
                if (hit) { placed = s.Points > 0; var p = placed ? s.PointAt(Math.Min(s.ShotIndex, s.Points - 1)) : default; x = p.X / 1000f; y = p.Y / 1000f; }
                else { placed = true; x = s.FaceX / 1000f; y = s.FaceY / 1000f; }
                shots[k] = new FcShot(mine[k].At, hit, placed, x, y, s.PlaneOrigin, s.Start, s.Range, hit ? "hit" : MissLabel(x, y, pw, ph), shotBurst[k]);
                if (s.PlaneOrigin != default) { posSum += s.PlaneOrigin; posN++; }
                sumStart += s.Start; nStart++; last = Math.Max(last, mine[k].At);
            }
            if (card.NoShoot) for (int w = 0; w < windows.Length; w++) windows[w] = windows[w] with { Used = -1f };   // a no-shoot target is not judged on exposure
            float usedMean = -1f; { double u = 0; int un = 0; foreach (var w in windows) if (w.Used >= 0f) { u += w.Used; un++; } if (un > 0) usedMean = (float)(u / un); }

            targets.Add(new FireControlTarget(card, id, kind, pw, ph, sizeKnown, windows, burstList.ToArray(), track, trackMean, usedMean, shots, posN > 0 ? posSum / posN : default, posN > 0));

            if (!card.NoShoot)   // the measures' own set: the enemies
            {
                foreach (var b in burstList) { rounds += b.Rounds; bursts++; }
                foreach (var w in windows) if (w.Used >= 0f) { usedSum += w.Used; usedN++; }
                foreach (var t in track) { trackSum += t.Mrad; trackN++; }
            }
        }
        return new FireControlDebrief
        {
            Engagement = eng, Targets = targets, RunStart = runStart, End = Math.Max(last, runStart + 1d),
            HasFiringPoint = nStart > 0, FiringPoint = nStart > 0 ? sumStart / nStart : default,
            RoundsPerBurst = bursts > 0 ? (float)(rounds / bursts) : -1f, ExposureUsedMean = usedN > 0 ? (float)(usedSum / usedN) : -1f, TrackMeanMrad = trackN > 0 ? (float)(trackSum / trackN) : -1f,
        };
    }

    /// <summary>The mean tracking error (mrad) of the samples within a quarter second of a burst, −1 when there are none.</summary>
    private static float AimError(FcSample[] track, double from, double to)
    {
        double sum = 0; int n = 0;
        foreach (var t in track) if (t.At >= from - 0.25 && t.At <= to + 0.25) { sum += t.Mrad; n++; }
        return n > 0 ? (float)(sum / n) : -1f;
    }

    /// <summary>F7-2 interim: a miss labelled by where its start line met the plane — over / short (above / below the plane's extent) and left / right of it; "behind / ahead" need the direction of travel (F7-4).</summary>
    public static string MissLabel(float x, float y, float w, float h)
    {
        string v = y > h * 0.5f ? "over" : y < -h * 0.5f ? "short" : "", s = x < -w * 0.5f ? "left" : x > w * 0.5f ? "right" : "";
        if (v.Length == 0 && s.Length == 0) return "miss — close";
        return v.Length > 0 && s.Length > 0 ? Inv($"miss — {v}, {s}") : Inv($"miss — {v}{s}");
    }
}

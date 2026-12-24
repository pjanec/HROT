using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Vis3D;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.UI.Common.Map3D;
using Hrot.UI.Common.Effects;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>⭐ <c>CE-19002</c> (docs/designs/air-show/DESIGN_Air_Show.md) — the coloured display smoke: the trail each host remembers, and how it looks in 3-D (needs a display: <c>xvfb-run -a</c>).</summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DisplaySmokeFrameRail
{
    private static EntityRepository World(out Entity jet)
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<DisplaySmoke>();
        jet = w.CreateEntity();
        w.AddComponent(jet, new SimTransform { Rotation = Quaternion.Identity }); w.AddComponent(jet, new DisplaySmoke { On = 1, Rgba = 0xFF0000FF });
        return w;
    }

    private static void At(EntityRepository w, Entity jet, double t, float x, byte on = 1, uint rgba = 0xFF0000FF)
    {
        w.SetSingleton(new GlobalTime { TotalTime = t }); w.SetComponent(jet, new SimTransform { Position = new Vector3(x, 0, 500), Rotation = Quaternion.Identity });
        w.SetComponent(jet, new DisplaySmoke { On = on, Rgba = rgba });
    }

    /// <summary>The trail: a stretch per colour and per time it is on, gone 45 s later, begun anew after a jump back, and no memory in the steady state. 🔴 Red-proof: the break on a colour change left out ⇒ one stretch.</summary>
    [Fact]
    public void CE19002_TheTrail_BreaksWhereTheSmokeDoes_AndFades()
    {
        using var w = World(out var jet);
        var layer = new DisplaySmokeLayer(() => w, () => null);
        double t = 10;
        void Fly(double seconds, byte on, uint rgba) { for (double end = t + seconds; t < end; t += 0.05) { At(w, jet, t, (float)(t * 150), on, rgba); layer.Remember(); } }
        Fly(4, 1, 0xFF0000FF); Assert.Equal(1, layer.TrailOf(jet).Stretches);
        Assert.InRange(layer.TrailOf(jet).Points, 4 * 150 / 15, 4 * 150 / 7 + 3);
        Fly(2, 1, 0x00FF00FF); Assert.Equal(2, layer.TrailOf(jet).Stretches);
        Fly(3, 0, 0x00FF00FF); Fly(2, 1, 0x00FF00FF); Assert.Equal(3, layer.TrailOf(jet).Stretches);
        long before = GC.GetAllocatedBytesForCurrentThread(); layer.Remember(); layer.Remember(); Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Fly(44.5, 0, 0); Assert.InRange(layer.TrailOf(jet).Points, 1, 45);
        Fly(2, 0, 0); Assert.Equal(0, layer.TrailOf(jet).Points);
        Fly(2, 1, 0xFF0000FF); t = 5; At(w, jet, t, 0); layer.Remember(); Assert.InRange(layer.TrailOf(jet).Points, 0, 1);
    }

    /// <summary>Three MB-339s half way through a loop, white, green and red smoke behind them, from the crowd: each colour is on the picture.</summary>
    [SkippableFact]
    public void CE19002_ThreeColours_InALoop_AreOnThePicture()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var s = new AirCombatLooksRail.JetScene();
        var smoke = new DisplaySmokeLayer(() => s.World, () => s.Tkb, () => s.Switch.Camera3D.Eye);
        s.Canvas.AddLayer(smoke);
        float r = 350f, v = 140f;
        var middle = new Vector3(s.Spot.X, s.Spot.Y, s.Ground + 150f + r);
        var jets = new List<(Entity E, float Side)>();
        foreach (var (side, rgba) in new[] { (0f, 0xFFFFFFFFu), (16f, 0x009246FFu), (-16f, 0xD0202AFFu) })
        {
            var e = s.Jet(TkbEntityTypes.Jet_MB339, 0f, 500f);
            s.World.AddComponent(e, new DisplaySmoke { On = 1, Rgba = rgba });
            jets.Add((e, side));
        }
        for (float a = 0f; a < 4.4f; a += v / r / 30f)
        {
            s.Now += 1 / 30.0; s.World.SetSingletonUnmanaged(new GlobalTime { TotalTime = s.Now });
            foreach (var (e, side) in jets)
            {
                float b = a - MathF.Abs(side) / r; var nose = new Vector3(MathF.Cos(b), 0f, MathF.Sin(b)); var up = new Vector3(-MathF.Sin(b), 0f, MathF.Cos(b));
                s.World.SetComponent(e, new SimTransform { Position = middle - up * r + new Vector3(0f, side, 0f), Rotation = Steer3D.FromBasis(nose, up) });
            }
            smoke.Remember();
        }
        s.Look(middle, 1000f, 0.5f, 0.15f);
        string path = s.Shot(AirCombatLooksRail.ShotsDir(), "display-smoke-loop.png");
        Assert.True(smoke.Drawn > 150, $"{smoke.Drawn} pieces");
        var img = Raylib.LoadImage(path); int red = 0, green = 0, white = 0;
        for (int y = 0; y < img.Height; y += 2) for (int x = 0; x < img.Width; x += 2)
        {
            var c = Raylib.GetImageColor(img, x, y);
            if (c.R > c.G + 50 && c.R > c.B + 40) red++;
            if (c.G > c.R + 40 && c.G > c.B + 5 && y < img.Height / 2) green++;
            if (c.R > 205 && c.G > 205 && c.B > 205) white++;
        }
        Raylib.UnloadImage(img);
        Assert.True(red > 200 && green > 100 && white > 200, $"red {red}, green {green}, white {white}: {path}");
        s.Look(s.Where(jets[0].E), 60f, 0.5f, 0.15f);
        s.Shot(AirCombatLooksRail.ShotsDir(), "display-smoke-close.png");
    }

    /// <summary>The heart (two aircraft) and the burst (five) as <c>as-full-show</c> flies them, seen from the crowd: the heart is red and even on both sides of its middle. 🔴 Red-proof: both sides flown the same way ⇒ one side only.</summary>
    [SkippableFact]
    public void CE19005_TheHeart_IsAHeart_AndTheBurstOpens()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var s = new AirCombatLooksRail.JetScene();
        var smoke = new DisplaySmokeLayer(() => s.World, () => s.Tkb, () => s.Switch.Camera3D.Eye);
        s.Canvas.AddLayer(smoke);
        var mb339 = FlightParams.From(s.Tkb.GetByType(TkbEntityTypes.Jet_MB339)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.FlightParamsDto>()!);
        var mid = new Vector3(s.Spot.X, s.Spot.Y, s.Ground + 350f);
        NavRouteWaypoint Wp(Vector3 at, RouteFigure fig = RouteFigure.None, float size = 0f, float angle = 0f, uint rgba = 0) => new(at, 165f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0)
            { Figure = fig, FigureSizeM = size, FigureAngleDeg = angle, Smoke = rgba != 0 ? RouteSmoke.On : RouteSmoke.Keep, SmokeRgba = rgba };
        void Fly(List<(AirPath Path, DisplaySlot Slot, uint Rgba)> all, float until)
        {
            var jets = new List<Entity>(); var at = new float[all.Count];
            foreach (var a in all) { var e = s.Jet(TkbEntityTypes.Jet_MB339, 0f, 500f); s.World.AddComponent(e, new DisplaySmoke()); jets.Add(e); }
            for (float t = 0f; t < until; t += 1 / 30f)
            {
                s.Now += 1 / 30.0; s.World.SetSingletonUnmanaged(new GlobalTime { TotalTime = s.Now });
                for (int k = 0; k < all.Count; k++)
                {
                    var (path, slot, rgba) = all[k]; at[k] += DisplayFigures.Sample(path, at[k]).Speed / 30f;
                    var place = DisplayFigures.Place(path, at[k] - slot.BackM, slot.LeftM, slot.UpM, out var nose, out var up, out _);
                    s.World.SetComponent(jets[k], new SimTransform { Position = place, Rotation = Steer3D.FromBasis(nose, up) });
                    bool on = false; foreach (var w in path.Smoke) if (w.S <= at[k] - slot.BackM) on = w.On;
                    s.World.SetComponent(jets[k], new DisplaySmoke { On = on ? (byte)1 : (byte)0, Rgba = rgba });
                }
                smoke.Remember();
            }
            foreach (var e in jets) s.World.DestroyEntity(e);
        }

        const uint red = 0xD0202AFF;
        var heart = new List<(AirPath, DisplaySlot, uint)>();
        foreach (float side in new[] { 1f, -1f })
        {
            var a = mid + new Vector3(0f, -10f * side, 0f);
            heart.Add((DisplayFigures.Compile(null, Vector3.UnitX, new[] { Wp(a - Vector3.UnitX * side * 1400f), Wp(a - Vector3.UnitX * side * 0.7071f * DisplayFigures.HeartPullM(165f), RouteFigure.HalfHeart, 1000f, 0f, red), Wp(a + new Vector3(side * 3500f, 0f, 300f)) }, false, in mb339, null, out string why)!, default, red));
            Assert.True(heart[^1].Item1 != null, why);
        }
        Fly(heart, 42f);
        s.Look(mid + Vector3.UnitZ * 550f, 1900f, MathF.PI / 2f, 0.08f);
        var img = Raylib.LoadImage(s.Shot(AirCombatLooksRail.ShotsDir(), "display-heart.png")); int left = 0, right = 0;
        for (int y = 0; y < img.Height; y += 2) for (int x = 0; x < img.Width; x += 2) { var c = Raylib.GetImageColor(img, x, y); if (c.R > c.G + 40 && c.R > c.B + 10) { if (x < img.Width / 2) left++; else right++; } }
        Raylib.UnloadImage(img);
        Assert.True(left > 200 && right > 200 && left < right * 1.4f && right < left * 1.4f, $"left {left}, right {right}");

        s.Now += 60; s.World.SetSingletonUnmanaged(new GlobalTime { TotalTime = s.Now }); smoke.Remember();
        var burst = new List<(AirPath, DisplaySlot, uint)>(); var owns = new[] { 0xFFFFFFFFu, 0x009246FFu, red, 0x009246FFu, red };
        for (int k = 0; k < 5; k++)
        {
            float deg = new[] { 0f, 216f, 144f, 288f, 72f }[k], a = deg * MathF.PI / 180f; int rank = (k + 1) / 2;
            burst.Add((DisplayFigures.Compile(null, Vector3.UnitX, new[] { Wp(mid + Vector3.UnitX * 1500f, rgba: red), Wp(mid, RouteFigure.Burst, 1000f, deg), Wp(mid + new Vector3(MathF.Cos(a) * 2500f, MathF.Sin(a) * 2500f, 1050f)) }, false, in mb339, null, out string why)!,
                new DisplaySlot { BackM = 16 * rank, LeftM = (k & 1) != 0 ? 16 * rank : -16 * rank }, owns[k]));
            Assert.True(burst[^1].Item1 != null, why);
        }
        Fly(burst, 33f);
        s.Look(mid + Vector3.UnitZ * 700f, 2200f, 1.1f, 0.02f);
        s.Shot(AirCombatLooksRail.ShotsDir(), "display-burst.png");
    }
}

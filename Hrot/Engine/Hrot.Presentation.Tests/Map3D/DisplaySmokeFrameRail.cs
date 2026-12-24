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
        Assert.InRange(layer.TrailOf(jet).Points, 4 * 150 / 23, 4 * 150 / 15 + 3);
        Fly(2, 1, 0x00FF00FF); Assert.Equal(2, layer.TrailOf(jet).Stretches);
        Fly(3, 0, 0x00FF00FF); Fly(2, 1, 0x00FF00FF); Assert.Equal(3, layer.TrailOf(jet).Stretches);
        long before = GC.GetAllocatedBytesForCurrentThread(); layer.Remember(); layer.Remember(); Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Fly(44.5, 0, 0); Assert.InRange(layer.TrailOf(jet).Points, 1, 12);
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
            if (c.R > 225 && c.G > 225 && c.B > 225) white++;
        }
        Raylib.UnloadImage(img);
        Assert.True(red > 200 && green > 100 && white > 200, $"red {red}, green {green}, white {white}: {path}");
        s.Look(s.Where(jets[0].E), 60f, 0.5f, 0.15f);
        s.Shot(AirCombatLooksRail.ShotsDir(), "display-smoke-close.png");
    }
}

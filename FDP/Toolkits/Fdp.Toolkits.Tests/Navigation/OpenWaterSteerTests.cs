using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests;

/// <summary>⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ⑤ ⑥ ⑪, §8.4 rails ④ ⑤ ⑦) — the ONE open-water detour.</summary>
public sealed class OpenWaterSteerTests
{
    private readonly struct Everywhere : IOpenWater { public bool IsOpen(Vector2 p) => true; }
    private readonly struct SouthOnly : IOpenWater { public bool IsOpen(Vector2 p) => p.Y <= 0f; }

    private static VesselBox Box(float x, float y, float length, float width, int id, float yawDeg = 0f, Vector2 velocity = default)
    {
        float yaw = yawDeg * MathF.PI / 180f;
        return new VesselBox { Centre = new Vector2(x, y), Axis = new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), HalfLength = length / 2f, HalfWidth = width / 2f,
                               Velocity = velocity, Entity = new Entity(id, 1) };
    }

    private static Mover Swimmer(Vector2 at) => new() { Position = at, Speed = 0.7f, HalfLength = 0.3f, HalfWidth = 0.3f, Pad = 1f };

    /// <summary>Swims <paramref name="from"/> → <paramref name="to"/> by the steering at 0.7 m/s in 0.1 s steps; returns the least clearance to any bare hull and the side flips.</summary>
    private static (float Clear, int Flips, float Arrived) Swim<TWater>(VesselBoxes boxes, Vector2 from, Vector2 to, TWater water, float seconds = 400f) where TWater : struct, IOpenWater
    {
        var at = from; var detour = default(OpenWaterDetour);
        float clear = float.MaxValue; int flips = 0; sbyte side = 0;
        for (float t = 0f; t < seconds; t += 0.1f)
        {
            var mover = Swimmer(at);
            var head = OpenWaterSteer.Heading(in mover, to, boxes, ref detour, in water);
            if (detour.Side != 0 && side != 0 && detour.Side != side) flips++;
            if (detour.Side != 0) side = detour.Side;
            var step = head - at;
            if (step.Length() > 0.07f) step = Vector2.Normalize(step) * 0.07f;
            at += step;
            foreach (var b in boxes.Boxes)
            {
                var d = at - b.Centre;
                var local = new Vector2(Vector2.Dot(d, b.Axis), d.Y * b.Axis.X - d.X * b.Axis.Y);
                var outside = new Vector2(MathF.Max(MathF.Abs(local.X) - b.HalfLength, 0f), MathF.Max(MathF.Abs(local.Y) - b.HalfWidth, 0f));
                clear = MathF.Min(clear, outside == Vector2.Zero ? -1f : outside.Length());
            }
            if (Vector2.Distance(at, to) < 0.5f) return (clear, flips, t);
        }
        return (clear, flips, -1f);
    }

    /// <summary>A moored group of three across his line: rounded as ONE cluster, one side kept, never touching a hull. 🔴 Red-proof: no merge ⇒ he is led into the group.</summary>
    [Fact]
    public void CE3866_AMooredGroup_IsRoundedAsOne_OneSide_NeverThroughAHull()
    {
        var boxes = new VesselBoxes();
        boxes.Add(Box(30, 0, 6, 4, 1)); boxes.Add(Box(31, 4.3f, 6, 4, 2)); boxes.Add(Box(31, -4.3f, 6, 4, 3));   // moored side by side, 0.3 m apart
        var mover = Swimmer(new Vector2(0, 0.5f));
        var detour = default(OpenWaterDetour);
        var head = OpenWaterSteer.Heading(in mover, new Vector2(60, 0), boxes, ref detour, new Everywhere());
        Assert.True(MathF.Abs(head.Y) > 6f, $"the first heading clears the WHOLE group, not one hull of it: {head}");
        var (clear, flips, arrived) = Swim(boxes, new Vector2(0, 0.5f), new Vector2(60, 0), new Everywhere());
        Assert.True(arrived > 0f, "he arrives");
        Assert.True(clear >= 0.8f, $"clear of every hull: {clear}");
        Assert.Equal(0, flips);
    }

    /// <summary>The goal lies beside the far side of the ship he boards: he swims ROUND it, never through (§8.2 ⑥). 🔴 Red-proof: a goal inside the pad skipping the hull ⇒ through it.</summary>
    [Fact]
    public void CE3866_AGoalOnTheFarSideOfTheHull_IsReachedRoundIt()
    {
        var boxes = new VesselBoxes();
        boxes.Add(Box(0, 0, 20, 8, 1));
        var goal = new Vector2(2f, 4.8f);   // a boarding point 0.8 m off the north side: inside the padded box
        var (clear, _, arrived) = Swim(boxes, new Vector2(0, -20), goal, new Everywhere());
        Assert.True(arrived > 0f, "he reaches the ladder");
        Assert.True(clear > 0.3f, $"never through the hull: {clear}");
    }

    /// <summary>A goal ON the vessel (a place on its deck) is not steered round: his path takes him aboard. 🔴 Red-proof: the goal ignored ⇒ he circles the craft.</summary>
    [Fact]
    public void CE3866_AGoalAboard_IsNotSteeredRound()
    {
        var boxes = new VesselBoxes();
        boxes.Add(Box(20, 0, 12, 4, 1));
        var mover = Swimmer(new Vector2(0, 0)) with { Goal = new Vector2(20, 0), HasGoal = true };
        var detour = default(OpenWaterDetour);
        Assert.Equal(new Vector2(20, 0), OpenWaterSteer.Heading(in mover, new Vector2(20, 0), boxes, ref detour, new Everywhere()));
    }

    /// <summary>A corner off open water is not used: he rounds by the side that is water (§8.2 ⑪). 🔴 Red-proof: IsOpen ignored ⇒ north.</summary>
    [Fact]
    public void CE3866_ACornerOffTheWater_IsNotTaken()
    {
        var boxes = new VesselBoxes();
        boxes.Add(Box(30, -1f, 6, 6, 1));   // the north corner is nearer the line
        var mover = Swimmer(new Vector2(0, 0));
        var detour = default(OpenWaterDetour);
        var head = OpenWaterSteer.Heading(in mover, new Vector2(60, 0), boxes, ref detour, new SouthOnly());
        Assert.True(head.Y < -1f, $"south: {head}");
        detour = default;
        head = OpenWaterSteer.Heading(in mover, new Vector2(60, 0), boxes, ref detour, new Everywhere());
        Assert.True(head.Y > 1f, $"north when it is water: {head}");
    }

    /// <summary>A ship crossing his line is swept along its motion: the heading passes where it WILL not be — astern. A clear line is not turned at all.</summary>
    [Fact]
    public void CE3866_ACrossingVessel_IsPassedAstern_AndAClearLineIsKept()
    {
        var boxes = new VesselBoxes();
        boxes.Add(Box(20, 6, 10, 4, 1, yawDeg: -90f, velocity: new Vector2(0, -0.5f)));   // coming south onto his line
        var mover = Swimmer(new Vector2(0, 0));
        var detour = default(OpenWaterDetour);
        var head = OpenWaterSteer.Heading(in mover, new Vector2(40, 0), boxes, ref detour, new Everywhere());
        Assert.True(detour.Active && head.Y > 0f, $"astern of it (north): {head}");
        boxes.Clear(); boxes.Add(Box(20, 30, 10, 4, 1));
        head = OpenWaterSteer.Heading(in mover, new Vector2(40, 0), boxes, ref detour, new Everywhere());
        Assert.Equal(new Vector2(40, 0), head);
        Assert.False(detour.Active);
    }

    /// <summary>§8.4 ⑤ — 20 swimmers, 5 vessels: a steady tick allocates nothing (R-2084).</summary>
    [Fact]
    public void CE3866_ASteadyTick_AllocatesNothing()
    {
        var boxes = new VesselBoxes();
        for (int i = 0; i < 5; i++) boxes.Add(Box(30 + i * 7, 0, 6, 4, i + 1));
        void Tick()
        {
            for (int s = 0; s < 20; s++)
            {
                var mover = Swimmer(new Vector2(0, s - 10));
                var detour = default(OpenWaterDetour);
                OpenWaterSteer.Heading(in mover, new Vector2(90, 0), boxes, ref detour, new Everywhere());
            }
        }
        Tick();
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        Tick();
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - b0);
    }
}

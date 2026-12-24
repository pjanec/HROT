using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common.Services;
using Xunit;

namespace Hrot.Core.Tests;

/// <summary>
/// ⭐⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §9 T4) — the hull carve's own loop: which sample a cut takes, which vessels are cut, and how a piece
/// is posed and swept. The mesh half (the copy-on-write carve, the boarding filter) is railed in <c>NavalLayerTests.CE3829_*</c>.
/// </summary>
public sealed class HullCarveSystemTests
{
    private static HullCarveSystem.Sample At(Vector3 pos, float yaw, Vector3 vel)
        => new() { Has = true, Position = pos, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw), Velocity = vel, Stamp = 10d };

    private static readonly Vector3 Boat = new(10f, 4f, 2f);   // an unframed hull's body: 10 m × 4 m, 2 m tall

    private static List<HullCut> Cut(in HullCarveSystem.Sample s)
    {
        var into = new List<HullCut>();
        HullCarveSystem.PiecesOf(in s, 5, null, Boat, into);
        return into;
    }

    private static (Vector2 Min, Vector2 Max) Box(HullCut c)
    {
        var mn = new Vector2(float.MaxValue); var mx = new Vector2(float.MinValue);
        foreach (var p in c.Footprint) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
        return (mn, mx);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (R5) — A FAST BOAT IS NOT CARVED: a hull at 1.5 m/s cuts nothing (it is gone before the cut lands; S-5 steers round it), one at 0.9 m/s is cut.
    /// 🔴 Red-proof: the speed gate dropped ⇒ the fast boat is cut.
    /// </summary>
    [Fact]
    public void CE3829_AFastBoat_IsNotCarved()
    {
        Assert.Empty(Cut(At(new Vector3(100f, 50f, 0f), 0f, new Vector3(1.5f, 0f, 0f))));
        Assert.Single(Cut(At(new Vector3(100f, 50f, 0f), 0f, new Vector3(0.9f, 0f, 0f))));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (R5) — THE SWEEP IS AFT AND ABEAM, NEVER AHEAD OF THE BOW: a hull heading +x at 0.5 m/s keeps its bow where it is (no 10 m of cut ahead of it, where its ramp
    /// would be); going astern at 0.5 m/s it is swept 10 m aft; drifting 0.3 m/s to port it is swept 6 m abeam. 🔴 Red-proof: the whole drift swept (ahead too) ⇒ the bow moves.
    /// </summary>
    [Fact]
    public void CE3829_TheSweep_IsAftAndAbeam_NeverAheadOfTheBow()
    {
        var still = Box(Cut(At(Vector3.Zero, 0f, Vector3.Zero))[0]);
        Assert.Equal(5f, still.Max.X, 2); Assert.Equal(-5f, still.Min.X, 2);
        var ahead = Box(Cut(At(Vector3.Zero, 0f, new Vector3(0.5f, 0f, 0f)))[0]);
        Assert.Equal(5f, ahead.Max.X, 2);   // the bow stays
        Assert.Equal(-5f, ahead.Min.X, 2);
        var astern = Box(Cut(At(Vector3.Zero, 0f, new Vector3(-0.5f, 0f, 0f)))[0]);
        Assert.Equal(-15f, astern.Min.X, 2); Assert.Equal(5f, astern.Max.X, 2);
        var drift = Box(Cut(At(Vector3.Zero, 0f, new Vector3(0f, 0.3f, 0f)))[0]);
        Assert.Equal(8f, drift.Max.Y, 2); Assert.Equal(-2f, drift.Min.Y, 2);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (§9 T4) — TWO NODES CUT ALIKE FROM THE SAME PUBLISHED SAMPLE: the owner's sample and a receiver's decoding of it differ by the wire's rounding (here 3·10⁻⁵ m and
    /// 10⁻⁵ rad); the quantised pose cuts byte-identical pieces. 🔴 Red-proof: the quantisation dropped ⇒ the footprints differ.
    /// </summary>
    [Fact]
    public void CE3829_TwoNodes_CutAlike_FromTheSamePublishedSample()
    {
        var a = Cut(At(new Vector3(312.37f, 690.12f, 0.1f), 0.3f, new Vector3(0.2f, 0.1f, 0f)));
        var b = Cut(At(new Vector3(312.37003f, 690.12003f, 0.1f), 0.30001f, new Vector3(0.2f, 0.1f, 0f)));
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].MinZ, b[i].MinZ); Assert.Equal(a[i].MaxZ, b[i].MaxZ);
            Assert.Equal(a[i].Footprint, b[i].Footprint);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (R5, §9 T4) — A CUT TAKES THE LAST SAMPLE PUBLISHED AT OR BEFORE k·20 s − 2 s: for the refresh at 20 s, a sample stamped 17.5 s is settled; one stamped 18.4 s,
    /// heard before the refresh on one node and after it on another, is NOT — so every node cuts from the 17.5 s bytes. 🔴 Red-proof: the stamp test dropped (the newest sample taken) ⇒
    /// the 18.4 s sample settles.
    /// </summary>
    [Fact]
    public void CE3829_ACut_TakesTheLastSampleStampedBeforeTheCutoff()
    {
        double cutoff = HullCarveSystem.CarveRefreshS - HullCarveSystem.CarveDelayS;
        var settled = default(HullCarveSystem.Sample);
        Assert.True(HullCarveSystem.Settle(ref settled, new NetworkTransform { LastPosition = new Vector3(1f, 2f, 0f), SimStamp = 17.5d }, Vector3.Zero, cutoff));
        Assert.False(HullCarveSystem.Settle(ref settled, new NetworkTransform { LastPosition = new Vector3(9f, 9f, 0f), SimStamp = 18.4d }, Vector3.Zero, cutoff));
        Assert.Equal(17.5d, settled.Stamp);
        Assert.Equal(new Vector3(1f, 2f, 0f), settled.Position);
    }

    /// <summary>
    /// ⭐ <c>CE-3829</c> (R-2084) — THE CARVE'S PER-FRAME STEP ALLOCATES NOTHING: with a vessel in the world, a steady frame's capture (the vessels found, their samples settled) allocates 0 B.
    /// 🔴 Red-proof: the vessel list made per frame (not the reused field) ⇒ bytes allocated.
    /// </summary>
    [Fact]
    public void CE3829_TheSteadyFrame_AllocatesNothing()
    {
        using var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Core.SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var boat = world.CreateEntity();
        world.AddComponent(boat, new Fdp.Core.SimTransform { Position = new Vector3(10f, 20f, 0f), Rotation = Quaternion.Identity });
        world.AddComponent(boat, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)126 });
        world.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
        var sys = new HullCarveSystem();
        sys.Capture(world, 0.5d); sys.Capture(world, 0.6d);   // warm
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        sys.Capture(world, 0.7d);
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - b0);
    }
}

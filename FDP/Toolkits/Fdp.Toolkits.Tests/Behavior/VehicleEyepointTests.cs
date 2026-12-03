using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Behavior.Tests
{
    /// <summary>⭐ CE-4751 (devices §3v-C SV-1) — <see cref="VehicleEyepoint"/>: the world pose of a vehicle seat's eye = the hull's pose ∘ the seat's place and facing, plus the eye's height above the place.</summary>
    public class VehicleEyepointTests
    {
        private static readonly List<SeatDto> Seats = new()
        {
            new SeatDto { Role = SeatRole.Driver, X = 0.35f, Y = 0.45f, Z = 0.55f, Pose = SeatPose.Sit },
            new SeatDto { Role = SeatRole.Commander, X = 0.35f, Y = -0.45f, Z = 0.55f, Pose = SeatPose.Sit, FacingDegrees = 0f },
            new SeatDto { Role = SeatRole.Gunner, X = -0.4f, Z = 0.7f, Pose = SeatPose.Stand, FacingDegrees = 90f },
        };

        private static (EntityRepository W, Entity V) Vehicle(Vector3 at, float headingRad)
        {
            var w = TestWorldFactory.Create();
            if (!w.IsComponentTypeRegistered<SimTransform>()) w.RegisterComponent<SimTransform>();
            var v = w.CreateEntity();
            w.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, headingRad) });
            return (w, v);
        }

        /// <summary>The hatch eye of the commander seat is hull ∘ (X, Y, Z + 1.65); the seat eye 0.75 (sit) / 1.65 (stand); turning the hull 90° turns the place and the facing with it.</summary>
        [Fact]
        public void TheEye_IsHullComposedWithSeatPlace_PlusEyeHeight()
        {
            var (w, v) = Vehicle(new Vector3(10, 20, 1), 0f);
            Assert.True(VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Commander, "hatch", out var p, out var r));
            Assert.Equal(10.35f, p.X, 4); Assert.Equal(19.55f, p.Y, 4); Assert.Equal(1f + 0.55f + 1.65f, p.Z, 4);
            Assert.Equal(Quaternion.Identity, r);
            Assert.True(VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Commander, "seat", out p, out _)); Assert.Equal(1f + 0.55f + 0.75f, p.Z, 4);
            Assert.True(VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Gunner, "seat", out p, out r)); Assert.Equal(1f + 0.7f + 1.65f, p.Z, 4);   // standing: the place is the feet
            Assert.Equal(MathF.PI / 2f, 2f * MathF.Atan2(r.Z, r.W), 3);                                                                              // the seat's own facing

            var (w2, v2) = Vehicle(Vector3.Zero, MathF.PI / 2f);   // the hull turned 90° (heading +Y)
            Assert.True(VehicleEyepoint.TryWorld(w2, v2, Seats, SeatRole.Commander, "hatch", out p, out r));
            Assert.Equal(0.45f, p.X, 4); Assert.Equal(0.35f, p.Y, 4);   // (0.35, -0.45) turned a quarter
            Assert.Equal(MathF.PI / 2f, 2f * MathF.Atan2(r.Z, r.W), 3);
        }

        /// <summary>No pose, no such seat or an unknown eye ⇒ false (and the outs are defaults) — never a guess.</summary>
        [Fact]
        public void NoSeat_UnknownEye_OrNoVehicle_IsFalse()
        {
            var (w, v) = Vehicle(Vector3.Zero, 0f);
            Assert.False(VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Passenger, "hatch", out var p, out _)); Assert.Equal(default, p);
            Assert.False(VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Commander, "roof", out _, out _));
            Assert.False(VehicleEyepoint.TryWorld(w, Entity.Null, Seats, SeatRole.Commander, "hatch", out _, out _));
        }

        /// <summary>0 B: a steady call allocates nothing (a replay, a camera, a verifier all call it per frame).</summary>
        [Fact]
        public void ASteadyCall_AllocatesNothing()
        {
            var (w, v) = Vehicle(Vector3.Zero, 0.3f);
            VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Commander, "hatch", out _, out _);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) VehicleEyepoint.TryWorld(w, v, Seats, SeatRole.Commander, "hatch", out _, out _);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}

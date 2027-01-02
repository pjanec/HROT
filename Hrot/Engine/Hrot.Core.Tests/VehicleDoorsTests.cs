using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Core.Tests
{
    /// <summary>⭐⭐ <c>CE-13409</c> (📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6h) — the doors of the types the IG's boarding lab works on: every seat has a place and ONE way in, on its own side.</summary>
    public sealed class VehicleDoorsTests
    {
        private readonly ITestOutputHelper _out;
        public VehicleDoorsTests(ITestOutputHelper o) => _out = o;

        /// <summary>⭐ <c>CE-13447</c> DB-19 — the man in the HMMWV's roof ring is served by the back right door, every variant; no other seat is left without one but the cabin commander's (DB-22: the nearest).</summary>
        [Theory]
        [InlineData(TkbEntityTypes.Truck_HMMWV)]
        [InlineData(TkbEntityTypes.Truck_HMMWV_Rws)]
        [InlineData(TkbEntityTypes.Truck_HMMWV_Cabin)]
        public void CE13447_TheGunner_GoesByTheBackRightDoor(long type)
        {
            Assert.True(HrotEnvironment.CreateTkb().TryGetByType(type, out var t));
            Assert.Equal(DoorName.RearRight, Assert.Single(VehicleOpeningsCatalog.Of(t!), d => d.Seats.Contains(3)).Name);
        }

        /// <summary>⭐⭐ <c>CE-13466</c> — over EVERY built-in type: a door with a place to stand that serves the Driver leads to a Driver SEAT (its first) — what the door says and what he becomes in
        /// the seat are one thing. 🔴 Before: the civilian car's front left door served the Driver and its seat was a Passenger's.</summary>
        [Fact]
        public void CE13466_TheDriversDoor_LeadsToADriversSeat_OnEveryType()
        {
            var wrong = new List<string>();
            int doors = 0;
            foreach (var t in HrotEnvironment.CreateTkb().GetAll())
            {
                if (t.GetDescriptor<CarrierDefDto>() is not { } carrier) continue;
                foreach (var d in VehicleOpeningsCatalog.Of(t))
                {
                    if (d.Kind != OpeningKind.Door || !d.HasPoint || d.Seats.Count == 0 || !d.Roles.Contains(SeatRole.Driver)) continue;
                    doors++;
                    if (carrier.Seats[d.Seats[0]].Role != SeatRole.Driver) wrong.Add($"{t.Name} ({t.TkbType}) door {d.Id} seat {d.Seats[0]}: {carrier.Seats[d.Seats[0]].Role}");
                }
            }
            Assert.True(doors > 5);
            Assert.Empty(wrong);
        }

        /// <summary>🔴 Red-proofs (compiling): a seat left without a place · the seats not asked in <c>ServingMask</c> ⇒ both back doors serve every passenger.</summary>
        [Theory]
        [InlineData(TkbEntityTypes.Car_PoliceCruiser, BoardingStyle.Sit)]
        [InlineData(TkbEntityTypes.Car_DefenderPolice, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Car_ArmedResponse, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Truck_Ambulance, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Car_NewsVan, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Truck_FireEngine, BoardingStyle.Climb)]
        [InlineData(TkbEntityTypes.Heli_AirAmbulance, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Heli_Police, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Heli_News, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Heli_BellH13, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Truck_HMMWV, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Truck_HMMWV_Observer, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Truck_HMMWV_CabinRws, BoardingStyle.StepUp)]
        [InlineData(TkbEntityTypes.Urban_CivilianCar, BoardingStyle.Sit)]
        [InlineData(TkbEntityTypes.Apc_Vab, BoardingStyle.StepUp)]
        public void CE13409_EverySeat_HasAPlace_AndADoorOnItsSide(long type, BoardingStyle style)
        {
            Assert.True(HrotEnvironment.CreateTkb().TryGetByType(type, out var t));
            var seats = t!.GetDescriptor<CarrierDefDto>()!.Seats;
            var doors = VehicleOpeningsCatalog.Of(t);
            // an aircraft's doors are beside its CABIN (1.9 m), not outside the rotor disc its width is
            float width = t.GetDescriptor<VehicleParametersDto>()?.Width ?? 1.9f, length = t.GetDescriptor<VehicleParametersDto>()?.Length ?? 12f;
            _out.WriteLine($"## {type} {t.Name} {length} x {width}");
            foreach (var d in doors)
                _out.WriteLine(FormattableString.Invariant($"| {d.Id} | {d.Name} | `{d.Socket}` | {d.Style} | ({d.HingeX:0.00}, {d.HingeY:0.00}) | ({d.PointX:0.00}, {d.PointY:0.00}) | {string.Join(", ", d.Seats)} |"));
            for (int s = 0; s < seats.Count; s++)
            {
                if (seats[s].Role == SeatRole.Station || seats[s].Pose == SeatPose.Stand) continue;   // a gun, a device; the man standing in the roof hatch climbs in as before
                _out.WriteLine(FormattableString.Invariant($"seat {s} {seats[s].Role} ({seats[s].X:0.00}, {seats[s].Y:0.00}, {seats[s].Z:0.00}) facing {seats[s].FacingDegrees}"));
                Assert.True(seats[s].HasPlace, $"seat {s} has no place");
                int mask = VehicleOpeningsCatalog.ServingMask(doors, s, seats[s].Role);
                var his = new List<OpeningDto>();
                for (int i = 0; i < doors.Length; i++) if ((mask & (1 << i)) != 0) his.Add(doors[i]);
                Assert.Single(his.Select(d => d.Name).Distinct());
                foreach (var d in his)
                {
                    Assert.NotEqual(DoorName.Unnamed, d.Name);
                    Assert.Equal(style, d.Style);
                    Assert.True(d.HasPoint);
                    Assert.True(MathF.Abs(d.PointY) > width * 0.5f || MathF.Abs(d.PointX) > length * 0.5f, "he stands outside the hull");
                    if (d.Name != DoorName.Rear && seats[s].Y != 0f) Assert.Equal(MathF.Sign(seats[s].Y), MathF.Sign(d.PointY));
                    if (d.Name != DoorName.Rear) Assert.InRange(MathF.Abs(d.PointX - seats[s].X), 0f, 0.3f);
                }
            }
        }

        /// <summary>⭐ <c>CE-13418</c> ⑤ — the Puma's ramp is the IG's: its lip on the ground at x −4.5, and a man boards from beyond it, behind the hull. The VAB's two leaves each serve their own bench, and a man leaves
        /// facing aft. 🔴 Red-proof (compiling): the lip's reach taken with the wrong angle ⇒ the foot moves.</summary>
        [Fact]
        public void CE13418_ThePumasRamp_AndTheVabsRearDoors()
        {
            var db = HrotEnvironment.CreateTkb();
            Assert.True(db.TryGetByType(TkbEntityTypes.IFV_Puma, out var puma));
            var ramp = Assert.Single(VehicleOpeningsCatalog.Of(puma!), o => o.Kind == OpeningKind.Ramp);
            Assert.Equal(0, ramp.Id);
            var lip = VehicleOpeningsCatalog.RampLipLocal(ramp, 0f);
            Assert.InRange(lip.X, -4.55f, -4.45f);
            Assert.InRange(ramp.HingeZ + ramp.LengthM * MathF.Cos(ramp.DownDegrees * MathF.PI / 180f), -0.02f, 0.02f);
            Assert.True(db.TryGetByType(TkbEntityTypes.Apc_Vab, out var vab));
            var leaves = VehicleOpeningsCatalog.Of(vab!).Where(o => o.Name == DoorName.Rear).ToArray();
            Assert.Equal(new[] { 0, 1 }, leaves.Select(o => (int)o.Id));
            Assert.Empty(leaves[0].Seats.Intersect(leaves[1].Seats));
            Assert.All(leaves, o => Assert.Equal(180f, o.Out!.HeadingToDegrees));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13418</c> ① ② ④ — the IG boarding lab's numbers are the TKB's, door by door (NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles §1, §2): the opening's id is the IG kit's, the point he boards from, the
        /// seated hips, the point he has got out at, the way he faces at each, and how long it takes. 🔴 Red-proofs (compiling): the ids from 1 · a style's offset from the hips changed · Climb given StepUp's clip.
        /// </summary>
        [Theory]
        //           type                                   seat id  boards from      hips                   got out at      faces in / out   seconds in / out
        [InlineData(TkbEntityTypes.Car_PoliceCruiser,       4,   0,  0.31f,  2.18f,   0.02f,  0.40f, 0.60f,  0.41f,  2.20f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Car_PoliceCruiser,       0,   1,  0.31f, -2.18f,   0.02f, -0.40f, 0.60f,  0.41f, -2.20f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Car_PoliceCruiser,       3,   2, -0.63f,  2.18f,  -0.92f,  0.40f, 0.60f, -0.53f,  2.20f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Urban_CivilianCar,       0,   0,  0.31f,  2.18f,   0.02f,  0.40f, 0.60f,  0.41f,  2.20f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Car_DefenderPolice,      4,   0,  0.51f,  2.18f,   0.22f,  0.40f, 1.10f,  0.61f,  2.20f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_Ambulance,         0,   2,  1.60f,  2.26f,   1.31f,  0.48f, 1.08f,  1.70f,  2.28f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_Ambulance,         1,   3,  1.60f, -2.26f,   1.31f, -0.48f, 1.08f,  1.70f, -2.28f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_HMMWV,             5,   0,  0.59f,  2.33f,   0.30f,  0.55f, 0.91f,  0.69f,  2.35f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_HMMWV,             0,   2, -0.34f,  2.33f,  -0.63f,  0.55f, 0.93f, -0.24f,  2.35f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_HMMWV,             1,   3, -0.34f, -2.33f,  -0.63f, -0.55f, 0.93f, -0.24f, -2.35f, -101f,  84f,     5.47f, 5.80f)]
        [InlineData(TkbEntityTypes.Truck_FireEngine,        4,   0,  1.32f,  1.37f,   1.18f,  0.49f, 1.74f,  1.34f,  1.38f,  -82f,  85f,     4.37f, 6.00f)]
        public void CE13418_TheLabsNumbers_AreTheTkbs(long type, int seat, int id, float x, float y, float hx, float hy, float hz, float ox, float oy, float faceIn, float faceOut, float secondsIn, float secondsOut)
        {
            Assert.True(HrotEnvironment.CreateTkb().TryGetByType(type, out var t));
            var door = Assert.Single(VehicleOpeningsCatalog.Of(t!), d => d.Seats.Contains(seat));
            var hips = t!.GetDescriptor<CarrierDefDto>()!.Seats[seat];
            Assert.Equal(id, door.Id);
            Assert.Equal((x, y), (MathF.Round(door.PointX, 2), MathF.Round(door.PointY, 2)));
            Assert.Equal((hx, hy, hz), (hips.X, hips.Y, hips.Z));
            Assert.Equal((ox, oy), (MathF.Round(door.ExitPointX, 2), MathF.Round(door.ExitPointY, 2)));
            Assert.NotNull(door.In); Assert.NotNull(door.Out);
            Assert.Equal((faceIn, faceOut), (door.In!.HeadingFromDegrees, door.Out!.HeadingToDegrees));
            Assert.Equal((secondsIn, secondsOut), (door.In.Seconds, door.Out.Seconds));
            foreach (var c in new[] { door.In, door.Out })   // the leaf is open before he goes through and shut before it ends
            {
                Assert.True(c.OpensAt + c.OpenSeconds <= c.ShutsAt && c.ShutsAt + c.ShutSeconds <= c.Seconds);
                Assert.True(c.MovesFrom < c.MovesTo && c.MovesTo <= c.Seconds && c.TurnsTo <= c.Seconds);
            }
        }
    }
}

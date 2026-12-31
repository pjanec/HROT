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
                if (seats[s].Role == SeatRole.Station) continue;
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
    }
}

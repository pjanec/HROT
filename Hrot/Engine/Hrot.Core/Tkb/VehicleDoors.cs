using System;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐⭐ <c>CE-13418</c> (📄 docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6h) — builds a type's DOORS from the IG boarding lab's numbers: the ONE place both built-in catalogues take them from.
    /// 📐 The lab's door point is always the same way from the seated man's hips, per style (seven doors measured: NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles §1), so a door is where its SEAT is.
    /// ⭐ Ids are the IG kits': front left 0, front right 1, rear left 2, rear right 3 (an ambulance's two rear leaves are 0 and 1, its cab 2 and 3).
    /// </summary>
    public static class VehicleDoors
    {
        /// <summary>Four doors' ids, as the IG's kits number them.</summary>
        public const byte FrontLeft = 0, FrontRight = 1, RearLeft = 2, RearRight = 3;

        // from the seated hips to where he stands, getting in and having got out (m: forward, outward)
        private const float StepForwardM = 0.29f, StepOutwardM = 1.78f, StepExitForwardM = 0.39f, StepExitOutwardM = 1.80f;
        private const float ClimbForwardM = 0.14f, ClimbOutwardM = 0.88f, ClimbExitForwardM = 0.16f, ClimbExitOutwardM = 0.89f;

        /// <summary>A door on the side <paramref name="name"/> says, whose first seat's man sits at (<paramref name="hipsX"/>, ±<paramref name="hipsY"/>); hinged at <paramref name="hingeX"/> on a hull <paramref name="width"/> wide.</summary>
        public static OpeningDto Side(byte id, DoorName name, BoardingStyle style, float hingeX, float width, float hipsX, float hipsY, SeatRole? role, params int[] seats)
        {
            bool left = name is DoorName.FrontLeft or DoorName.RearLeft or DoorName.SideLeft;
            bool climb = style == BoardingStyle.Climb;
            float side = left ? 1f : -1f, y = MathF.Abs(hipsY);
            string where = name switch { DoorName.FrontLeft or DoorName.FrontRight => "front", DoorName.SideLeft or DoorName.SideRight => "side", _ => "rear" };
            var door = new OpeningDto
            {
                Id = id, Kind = OpeningKind.Door, Name = name, Style = style, OpenSeconds = 1f, Seats = new(seats), Socket = $"door_{where}_{(left ? "left" : "right")}",
                HingeX = hingeX, HingeY = side * width * 0.5f,
                PointX = hipsX + (climb ? ClimbForwardM : StepForwardM), PointY = side * (y + (climb ? ClimbOutwardM : StepOutwardM)),
                ExitPointX = hipsX + (climb ? ClimbExitForwardM : StepExitForwardM), ExitPointY = side * (y + (climb ? ClimbExitOutwardM : StepExitOutwardM)),
                In = BoardingClipDto.Of(style, @out: false), Out = BoardingClipDto.Of(style, @out: true),
            };
            if (role is { } r) door.Roles.Add(r);
            return door;
        }

        /// <summary>One leaf of a door in the vehicle's BACK, <paramref name="y"/> its side of the middle: he gets in facing forward and gets out facing aft. ⏳ The lab has no numbers for it: a step up's.</summary>
        public static OpeningDto RearLeaf(byte id, float hingeX, float hingeY, float pointX, float y, float openSeconds, params int[] seats)
            => new()
            {
                Id = id, Kind = OpeningKind.Door, Name = DoorName.Rear, Style = BoardingStyle.StepUp, OpenSeconds = openSeconds, Seats = new(seats), Roles = { SeatRole.Passenger },
                Socket = hingeY > 0f ? "door_rear_left" : "door_rear_right", HingeX = hingeX, HingeY = hingeY, PointX = pointX, PointY = y,
                In = BoardingClipDto.Of(BoardingStyle.StepUp, @out: false) with { HeadingFromDegrees = 0f, HeadingToDegrees = 0f },
                Out = BoardingClipDto.Of(BoardingStyle.StepUp, @out: true) with { HeadingFromDegrees = 0f, HeadingToDegrees = 180f },
            };
    }
}

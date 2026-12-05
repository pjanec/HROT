using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3173</c> (M-1, M-2, M-3; <c>docs/DESIGN_Entity_Control.md</c> §6, §8b) — an OPERATOR's motion axes for a body in
    /// <c>KinematicsMode.Manual</c>: written on the brain by the possessing behaviour, read by the muscle's
    /// <c>CarKinematicsSystem</c> (<c>CarKinem.Controllers.ManualMotion</c>). ⛔ Not a destination — the body moves as the axes say.
    /// A PERSON uses <see cref="Forward"/>, <see cref="Lateral"/> and <see cref="Yaw"/>; a VEHICLE <see cref="Forward"/> (throttle)
    /// and <see cref="Steer"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ManualDrive)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ManualDrive
    {
        /// <summary>Body-frame forward (+) / back (−) ∈ [−1, 1]; a vehicle's throttle (− brakes, then reverses).</summary>
        public float Forward;

        /// <summary>A person's strafe ∈ [−1, 1], + = left (the body's Y). A vehicle ignores it.</summary>
        public float Lateral;

        /// <summary>A vehicle's steer ∈ [−1, 1] of its <c>MaxSteerAngle</c>, + = left. A person ignores it.</summary>
        public float Steer;

        /// <summary>A person's facing: the ABSOLUTE world yaw (radians, X-forward, Z-up) his body turns toward — latency-tolerant,
        /// unlike a yaw rate (M-2).</summary>
        public float Yaw;

        /// <summary>⭐ CE-2168 (Motion Domains MD-D) — a flyer's climb (+) / descent (−) ∈ [−1, 1] of its climb rate. The ground ignores it.</summary>
        public float Vertical;

        /// <summary>A person's pace: 0 = run (full speed), 1 = walk (half).</summary>
        public byte Gait;

        /// <summary>The control frame this came from (newest wins).</summary>
        public uint Seq;

        /// <summary>⭐ CE-4747 (training stations §19 TST-10) — a VEHICLE's brake pedal ∈ [0, 1] of its <c>MaxDecel</c>, on top of whatever <see cref="Forward"/> does; 0 = none (as before). A person ignores it. APPENDED.</summary>
        public float Brake;

        /// <summary>⭐ CE-4747 (TST-10) — a VEHICLE's gear: <see cref="GearAuto"/> (0, the default) = today's drive, the throttle's sign picks the direction;
        /// <see cref="GearReverse"/> = <see cref="Forward"/> ∈ [0, 1] drives BACKWARD; <see cref="GearNeutral"/> = no drive (it coasts); 1…n = a forward gear
        /// (<see cref="Forward"/> ∈ [0, 1] drives forward — no ratios yet: a clutch and a gearbox are later). A person ignores it. APPENDED.</summary>
        public sbyte Gear;

        /// <summary>⭐ CE-2508 (drone §9.2 DR-0) — how a FLYER's axes are flown: <see cref="FlagAtti"/> set ⇒ the sticks ask a TILT and nothing holds its
        /// position (the wind carries it); clear (0, the default) ⇒ the sticks ask a velocity and the hover hold cancels the wind (POS — every
        /// pre-CE-2508 writer). The ground ignores it. APPENDED.</summary>
        public byte Flags;

        /// <summary>⭐ CE-2508 — <see cref="Flags"/>: ATTI (attitude) flight.</summary>
        public const byte FlagAtti = 1;

        /// <summary>⭐ CE-4747 — <see cref="Gear"/>: the throttle's sign picks the direction (the default; every pre-CE-4747 writer).</summary>
        public const sbyte GearAuto = 0;
        /// <summary>⭐ CE-4747 — <see cref="Gear"/>: reverse.</summary>
        public const sbyte GearReverse = -1;
        /// <summary>⭐ CE-4747 — <see cref="Gear"/>: neutral (no drive).</summary>
        public const sbyte GearNeutral = -2;
    }
}

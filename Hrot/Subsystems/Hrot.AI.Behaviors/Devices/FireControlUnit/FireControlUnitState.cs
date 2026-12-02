using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.AI.Behaviors.Devices.FireControlUnit
{
    /// <summary>
    /// SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-93) - the procedure phase of a fire-control unit, one colour each on the HUD (OFF grey - TEST amber -
    /// STANDBY blue - ARMED green - GUIDING red): <c>OFF ->(POWER) TEST ->(self-test over) STANDBY ->(ARM, a round in the weapon) ARMED ->(FIRE) GUIDING ->(the flight ends) ARMED,
    /// or STANDBY "NO MISSILE"</c>; POWER from any phase is OFF.
    /// </summary>
    public enum FireControlPhase : byte
    {
        Off = 0,
        Test = 1,
        Standby = 2,
        Armed = 3,
        Guiding = 4,
    }

    /// <summary>
    /// SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-93 / D-112, sec 3.13g D-172) - the FIRE-CONTROL UNIT's state, a <c>[UnitMemory]</c> struct on the DEVICE:
    /// recorded, read by the HUD projector and by a scenario's <c>memory: FireControlUnitState</c> cue. Written ONLY by <see cref="FireControlUnitBehavior.Tick"/>.
    /// </summary>
    [UnitMemory]
    [StructLayout(LayoutKind.Sequential)]
    public struct FireControlUnitState
    {
        public FireControlPhase Phase;
        /// <summary>1 when the unit may be fired now (the <c>FireControl.Ready</c> it publishes: armed, a round that can leave, deployed, a live frame).</summary>
        public byte Ready;
        /// <summary>1 while the operator asked for the round's view (<c>FireControl.ViewFromRound</c>).</summary>
        public byte ViewFromRound;
        /// <summary>1 while the round it launched flies (the flight's echo seen live) - the unit leaves GUIDING when it ends.</summary>
        public byte Flying;
        /// <summary>The rounds its weapon holds (the HUD's MISSILES n).</summary>
        public int Missiles;
        /// <summary>The weapon it is mounted in (this node's handle).</summary>
        public Entity Weapon;
        /// <summary>Sim seconds of the self-test left (frozen in pause: the unit ticks on SIM time).</summary>
        public float TestLeft;
        /// <summary>The launch request number it published (<c>FireControl.LaunchSeq</c>).</summary>
        public uint LaunchSeq;
        /// <summary>Sim time (s) of the FIRE that started the flight in progress - the HUD's "T+" and the grace for a shot the weapon never took.</summary>
        public double LaunchedAt;
        /// <summary>Sim time (s) of the last tick (a self-test counts SIM time, so a pause stands still).</summary>
        public double LastNow;
        /// <summary>The press counters last seen and the operator epoch they are based on (the ONE tracker every device keeps).</summary>
        public Fdp.Toolkit.Behavior.Devices.DevicePressTracker Presses;
        // SD-S4c (DESIGN_Simulated_Devices sec 3.13f D-147 / D-151 / D-154 / D-157, sec 3.13g D-181; APPENDED, R-4301) - the CONTROL-UNIT profile's memory (FireControlUnitConsole); 0 on a mounted unit.
        /// <summary>0 = not resolved yet, 1 = the MOUNTED one-weapon profile (the launcher sight unit), 2 = the CONTROL-UNIT profile (<c>DeviceDefDto.ControlUnit</c>) - resolved once from the type.</summary>
        public byte Profile;
        /// <summary>The weapon index in <c>ControlledEntities</c> (0 - 3) the console commands now.</summary>
        public byte Selected;
        /// <summary>0 SINGLE, 1 BURST, 2 AUTO (<see cref="FireControl.FireMode"/>) - forced 0 on a per-press weapon (D-157).</summary>
        public byte FireMode;
        /// <summary>The zoom step (index into <see cref="FireControlUnitConsole.ZoomSteps"/>).</summary>
        public byte Zoom;
        /// <summary>1 while FIRE is held on AUTO and the weapon may fire (<see cref="FireControl.Trigger"/>) - the lamp's FIRING.</summary>
        public byte Trigger;
        /// <summary>1 when the selected weapon's gun is on the commanded line (its <c>WeaponTaskStatus</c> OnTarget) - the lamp's SLEWING until then.</summary>
        public byte OnTarget;
        /// <summary>1 once <see cref="LayAz"/> / <see cref="LayEl"/> hold the commanded lay (taken from the gun's own aim when the weapon is first selected).</summary>
        public byte LayInit;
        /// <summary>RNG: the switch position last seen (0 AUTO, 1 HOLD); the range is latched on the step to HOLD.</summary>
        public byte RngPos;
        /// <summary>1 when the weapon's actual aim (<see cref="AimAz"/> / <see cref="AimEl"/>) is known.</summary>
        public byte AimKnown;
        /// <summary>The commanded lay (radians, world: azimuth counter-clockwise from +x, elevation up) - integrated from the stick on live frames only.</summary>
        public float LayAz, LayEl;
        /// <summary>The weapon's ACTUAL aim (radians, world) - the barrel, which lags the lay (the HUD's GUN marker).</summary>
        public float AimAz, AimEl;
        /// <summary>⭐ CE-4811 (D-151 / D-123) - the operator's WORLD look last tick (radians, the lay's convention): its CHANGE slews the lay (the RMB look is the LAY for a console).</summary>
        public float LookAz, LookEl;
        /// <summary>1 once <see cref="LookAz"/> / <see cref="LookEl"/> hold a look (the first one is the base, never a slew).</summary>
        public byte LookKnown;
        /// <summary>RNG HOLD: the held range (m), latched from the muscle's measured range; 0 = AUTO (the muscle measures).</summary>
        public float HeldRange;
        /// <summary>The range the muscle measured under the line (m, 0 = none) - the HUD's RANGE.</summary>
        public float MeasuredRange;
        /// <summary>How many of the 4 slots of <c>ControlledEntities</c> hold a live weapon (SELECT needs more than one).</summary>
        public byte Connected;
        /// <summary>1 when the selected weapon fires per press (a launcher): MODE is refused, SINGLE only (D-157).</summary>
        public byte PerPress;
        /// <summary>The selected weapon's full load (its <c>WeaponState.MaxAmmo</c>): the HUD's amber below a quarter of it.</summary>
        public int MaxRounds;
        /// <summary>SD-S4b - where the device's sight line is against the flying round's heading, tenths of a degree (right / up positive): the muscle computes it where the round is (<c>GuidedFlight.AimBearing10</c>) and the unit copies it - the HUD's AIM ring reads this, never a round.</summary>
        public short FlightBearing10, FlightElevation10;
        /// <summary>SD-S4b - the weapon found last tick: a weapon seen for the FIRST time is not read until the next tick (it is not in the tick-start view yet).</summary>
        public Entity WeaponSeen;
        /// <summary>The frame (<c>GlobalTime.FrameNumber</c>) <see cref="WeaponSeen"/> was first seen in.</summary>
        public long WeaponSeenFrame;
        // SD-S4d (DESIGN_Simulated_Devices sec 3.13g D-174 / D-180; APPENDED, R-4301) - the LOCK TRACKER's memory (the control unit's TRACK); all 0 on a unit whose type has no TRACK.
        /// <summary>The type's <c>LockLossSeconds</c> (0 = no TRACK), resolved once with the profile.</summary>
        public float LockLossSeconds;
        /// <summary><c>LockTracker</c>'s state (<c>FireControl.LockState</c>): 0 SEARCH, 1 TRACKING, 2 LOST.</summary>
        public byte LockState;
        /// <summary>The locked target's network id (0 = none) - what <c>FireControl.Target</c> publishes.</summary>
        public int TargetNet;
        /// <summary>Sim seconds the locked target has been out of sight (the loss clock; stands still in a pause).</summary>
        public float LockUnseen;
        /// <summary>The network id of the body the muscle's sight line meets first (<c>WeaponTaskStatus.SightHit</c>) - TRACK's candidate.</summary>
        public int SightHit;
        /// <summary>Bumped per new lock (<c>FireControl.TargetSeq</c>): a round in flight tells a retarget from the standing target (D-176).</summary>
        public uint TargetSeq;
        /// <summary>While TRACKING: where the target's middle bears from the sight (radians, world: azimuth counter-clockwise from +x, elevation up) and how far it is (m, 0 = none) - the HUD's lock box and its label.</summary>
        public float TargetAz, TargetEl, TargetRange;
        /// <summary>While TRACKING: where the muscle is aiming the round (<c>WeaponTaskStatus.AimPoint</c>, the lead) bears from the sight, same angles - the HUD's LEAD pipper; <see cref="LeadKnown"/> 0 = the muscle has not reported one yet.</summary>
        public float LeadAz, LeadEl;
        public byte LeadKnown;
        // SD-S4b (APPENDED, R-4301) - per-type test / optic resolved once on first tick, and the observed stick axes (shown in pause too while FireControl.Steer stays frozen, D-83).
        public float TypeTestSeconds, OpticFov;
        public float Stick0, Stick1;
        // SD-S4d missile half (DESIGN_Simulated_Devices sec 3.13g D-176 - D-180, mockups 28 - 30; APPENDED, R-4301) - lock-on missile unit state.
        public byte IsMissileUnit;
        public byte RequiresLock;
        public byte AutoView;
        public byte Guide;
        public byte HasLink;
        public byte ZoomCount;
        public byte HadLostLock;
        public Fdp.Toolkit.Behavior.Devices.GuidedFlightState FlightState;
        public int SeekerHit;
        public ushort SeekerRangeM;
        public short FlightTargetBearing10, FlightTargetElevation10;
        public float SeekerHalfDeg;
        public float CurrentZoomMag;
        public uint HandedTargetSeq;
    }

    /// <summary>
    /// The unit's press channels (the <c>DeviceInput</c> press counter each one reads) - the BUTTON indexes of TKB type 644's elements (D-142: POWER, ARM, FIRE, VIEW; pinned by
    /// <c>FireControlUnitTests</c>); the numbers are the wire, the names are the type's data.
    /// </summary>
    public static class FireControlUnitChannels
    {
        public const int Count = 4;
        public const int Power = 0, Arm = 1, Fire = 2, View = 3;
        public const int YawAxis = 0, PitchAxis = 1;
    }

    /// <summary>
    /// SD-S4c (sec 3.13f D-154 / D-157) - the CONTROL UNIT's input elements, by index within their kind (the TKB type's order, pinned by <c>FireControlUnitTests</c>): the BUTTONS POWER, ARM, FIRE, VIEW (the same four as
    /// the mounted unit's), SELECT, ZOOM, TRACK (SD-S4d, D-174); the SWITCHES MODE (3 positions SINGLE / BURST / AUTO) and RNG (AUTO / HOLD); the AXES YAW and PITCH (the stick: a lay RATE).
    /// </summary>
    public static class ControlUnitChannels
    {
        public const int Count = 7;
        public const int Power = 0, Arm = 1, Fire = 2, View = 3, Select = 4, Zoom = 5, Track = 6;
        public const int ModeSwitch = 0, GuideSwitch = 0, RngSwitch = 1;
        public const int YawAxis = 0, PitchAxis = 1;
    }
}

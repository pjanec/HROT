using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;

namespace Hrot.AI.Behaviors.Devices.FireControlUnit
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-147 - D-157, sec 3.13g D-172 / D-175 / D-181) - THE CONTROL-UNIT PROFILE of the ONE fire-control
    /// unit (<see cref="FireControlUnitBehavior"/>): a unit that commands the weapons its <see cref="ControlledEntities"/> name and is not mounted on them (a remote weapon station's
    /// console). The procedure is the mounted unit's (<c>OFF -> TEST -> STANDBY -> ARMED</c>, ARM needing a loaded weapon, a world effect only on a live frame, D-78); what is new is the
    /// weapon it commands, the stick, the fire mode and the view.
    /// <para>The division of labour is D-175 / D-181 (user, 2026-11-28: "the muscle node itself handles the aiming at moving targets so the brain just needs to send correct instruction there"):
    /// the DEVICE owns what the trainee does - the stick's rate turns the commanded line (<see cref="FireControl.LayDir"/>, on live frames only, D-151), SELECT, ARM, MODE, RNG, ZOOM, the
    /// trigger (<see cref="FireControl.Trigger"/> / <see cref="FireControl.LaunchSeq"/>) - and writes it on ITSELF; the weapon's controller (<c>OperatorControlBehavior</c>, D-94 / D-150) turns it
    /// into the ORDER (a sight LINE, its range held or measured) and the weapon MUSCLE does everything that depends on the ammunition and the barrel (the range under the line, the parallax, the
    /// turret's drives, the round). Nothing the muscle computes flows back except <c>WeaponTaskStatus</c> (the aim in use, the measured range, on target), which the unit copies into its OWN
    /// <see cref="FireControl.AimPoint"/> and memory for the HUD and for RNG's hold - never a write across entities.</para>
    /// <para>Fire mode (D-157): SINGLE one round per FIRE press, BURST one burst per press (<see cref="BurstRounds"/> - a fixed console burst, see the AS BUILT note: the weapon brain's burst planner
    /// plans none for a machine gun, a player's burst is never planned, Weapon Layers sec 5l), AUTO while FIRE is held. A per-press weapon (a launcher) offers SINGLE only.</para>
    /// 0 B per steady tick. Reads (declared): its weapon's <c>WeaponState</c>, <c>WeaponSystemState</c>, its turret part's <c>TurretPose</c> / <c>WeaponTaskStatus</c>, the weapon's <c>SimTransform</c>.
    /// </summary>
    public static class FireControlUnitConsole
    {
        /// <summary>The self-test of the console (sim s) - NOTE: mirrors the TKB type's <c>DeviceDefDto.TestSeconds</c> (pinned by <c>FireControlUnitTests</c>).</summary>
        public const float TestSeconds = 2f;

        /// <summary>The camera's magnification steps ZOOM cycles through - NOTE: mirrors the type's <c>Magnifications</c> (pinned).</summary>
        public static readonly float[] ZoomSteps = { 4f, 8f, 16f };

        /// <summary>The stick's full deflection turns the lay this fast (degrees per second): a rate control, the real RWS's.</summary>
        public const float SlewDegPerSec = 30f;

        /// <summary>The lay's elevation limits (degrees) - inside any pintle's own; the weapon's arc still has the last word (OutOfArc).</summary>
        public const float MinElevationDeg = -20f, MaxElevationDeg = 60f;

        /// <summary>BURST: the rounds one press fires (a fixed length - D-157's "the planner's length" has no plan for a machine gun).</summary>
        public const int BurstRounds = 5;

        private const float Deg = MathF.PI / 180f;

        /// <summary>The magnification of zoom step <paramref name="step"/>.</summary>
        public static float Magnification(int step) => ZoomSteps[Math.Clamp(step, 0, ZoomSteps.Length - 1)];

        /// <summary>The world direction of a lay: azimuth counter-clockwise from +x, elevation up.</summary>
        public static Vector3 Direction(float az, float el)
        {
            float c = MathF.Cos(el);
            return new Vector3(c * MathF.Cos(az), c * MathF.Sin(az), MathF.Sin(el));
        }

        /// <summary>True when the type of <paramref name="self"/> is the CONTROL-UNIT profile (<c>DeviceDefDto.ControlUnit</c>).</summary>
        public static bool IsControlUnit(EntityRepository world, Entity self) => DeviceTypes.Of(world, self)?.ControlUnit == true;

        /// <summary>One tick of the control unit, after the presses and POWER (the mounted unit's steps 1 and 2). Never ends: Running.</summary>
        public static NodeStatus Tick(ref FireControlUnitState st, ReadOnlySpan<int> moved, bool live, float dt, double now, bool settling, EntityRepository world, Entity self)
        {
            // (3) the weapon it commands: SELECT steps the slot (STANDBY or ARMED); the rounds it holds; its kind. The slots are the serial pre-pass's (ControlledBy.SlotOf): resolving one here would read the
            //   weapon's NetworkIdentity across entities. On its FIRST tick (settling) the unit reads nothing of another entity - a weapon created in the same frame is not in the tick-start view yet
            if (moved[ControlUnitChannels.Select] > 0 && (st.Phase == FireControlPhase.Standby || st.Phase == FireControlPhase.Armed))
            {
                for (int k = 1; k <= ControlledEntities.Count; k++)
                {
                    int i = (st.Selected + k) % ControlledEntities.Count;
                    var cand = settling ? Entity.Null : ControlledBy.SlotOf(world, self, i);
                    if (cand.IsNull || !world.IsAlive(cand)) continue;
                    if (i != st.Selected) { st.Selected = (byte)i; st.LayInit = 0; st.AimKnown = 0; }
                    break;
                }
            }
            var found = ControlledBy.SlotOf(world, self, st.Selected);
            // nothing of a weapon is read in the frame it is first SEEN (it is not in the tick-start view yet): a later frame reads it
            var weapon = FireControlUnitBehavior.Settled(world, ref st, found);
            if (settling) weapon = Entity.Null;
            if (!weapon.IsNull && !world.IsAlive(weapon)) weapon = Entity.Null;
            st.Weapon = weapon;
            st.Missiles = FireControlUnitBehavior.RoundsOf(world, weapon);
            bool loaded = st.Missiles > 0;
            var mount = weapon.IsNull ? null : CombatTkb.MountOf(world, weapon, 0);
            bool perPress = mount != null && WeaponBrainProfiles.FiresPerPress(mount.Category);
            st.PerPress = perPress ? (byte)1 : (byte)0;
            st.MaxRounds = !weapon.IsNull && world.HasComponent<WeaponState>(weapon) ? world.GetComponentRO<WeaponState>(weapon).MaxAmmo : 0;
            int connected = 0;
            if (!settling) for (int i = 0; i < ControlledEntities.Count; i++) { var c = ControlledBy.SlotOf(world, self, i); if (!c.IsNull && world.IsAlive(c)) connected++; }
            st.Connected = (byte)connected;

            // (4) the procedure
            if (st.Phase == FireControlPhase.Test)
            {
                st.TestLeft = MathF.Max(0f, st.TestLeft - dt);   // SIM time: a pause stands still
                if (st.TestLeft <= 0f) st.Phase = FireControlPhase.Standby;
            }
            if (st.Phase == FireControlPhase.Armed && (!loaded || weapon.IsNull)) st.Phase = FireControlPhase.Standby;   // a weapon taken, emptied or another selected (D-112)
            if (st.Phase == FireControlPhase.Standby && moved[ControlUnitChannels.Arm] > 0 && loaded && !weapon.IsNull) st.Phase = FireControlPhase.Armed;   // ARM needs the selected weapon loaded: refused, never queued

            // the panel: the MODE and RNG switches (latching positions, device state - they step in pause too), the held FIRE, the stick
            byte modePos = 0, rngPos = 0;
            bool fireHeld = false;
            float yaw = 0f, pitch = 0f;
            if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                ref readonly var c = ref world.GetComponentRO<DeviceInput>(self).Control;
                modePos = c.Switches[ControlUnitChannels.ModeSwitch];
                rngPos = c.Switches[ControlUnitChannels.RngSwitch];
                fireHeld = (c.Held & (1 << ControlUnitChannels.Fire)) != 0;
                yaw = c.Axes[ControlUnitChannels.YawAxis];
                pitch = c.Axes[ControlUnitChannels.PitchAxis];
            }
            st.FireMode = perPress ? (byte)0 : (byte)Math.Min((int)modePos, 2);   // D-157: a launcher offers SINGLE only (MODE refused)
            if ((moved[ControlUnitChannels.Zoom] & 1) != 0) st.Zoom = (byte)((st.Zoom + 1) % ZoomSteps.Length);   // device state: acts in pause

            // what the muscle reports of the weapon: its status (on target, the measured range, the aim in use) and its barrel's own aim
            var turret = weapon.IsNull ? Entity.Null : TurretParts.Find(world, weapon, 0);
            WeaponTaskStatus status = default;
            if (!turret.IsNull && world.IsComponentTypeRegistered<WeaponTaskStatus>() && world.HasComponent<WeaponTaskStatus>(turret)) status = world.GetComponentRO<WeaponTaskStatus>(turret);
            st.OnTarget = status.State == WeaponTaskState.OnTarget ? (byte)1 : (byte)0;
            st.MeasuredRange = status.MeasuredRange;
            if (!weapon.IsNull && Muzzle.TryOf(world, weapon, 0, out _, out var forward) && forward.LengthSquared() > 0.25f)
            {
                forward = Vector3.Normalize(forward);
                st.AimAz = MathF.Atan2(forward.Y, forward.X);
                st.AimEl = MathF.Asin(Math.Clamp(forward.Z, -1f, 1f));
                st.AimKnown = 1;
            }
            if (st.LayInit == 0 && st.AimKnown != 0) { st.LayAz = st.AimAz; st.LayEl = st.AimEl; st.LayInit = 1; }   // the lay starts where the gun points

            // RNG: AUTO = the muscle measures the range under the line; HOLD latches the range it measured at the step (D-181)
            if (rngPos != st.RngPos) st.HeldRange = rngPos != 0 ? status.MeasuredRange : 0f;
            st.RngPos = rngPos;
            if (rngPos == 0) st.HeldRange = 0f;

            // the stick: a lay RATE, integrated on LIVE frames only (D-151, D-83) - and only while powered
            if (live && dt > 0f && st.LayInit != 0 && (st.Phase == FireControlPhase.Standby || st.Phase == FireControlPhase.Armed))
            {
                st.LayAz = Wrap(st.LayAz - yaw * SlewDegPerSec * Deg * dt);   // stick right = clockwise
                st.LayEl = Math.Clamp(st.LayEl + pitch * SlewDegPerSec * Deg * dt, MinElevationDeg * Deg, MaxElevationDeg * Deg);
            }

            // the trigger: SINGLE / BURST one launch request per FIRE press, AUTO the held level; only on a live frame with the weapon ready (a pause refuses, never remembers, D-78)
            bool ready = st.Phase == FireControlPhase.Armed && loaded && live && FireControlUnitBehavior.Deployed(world, weapon) && !FireControlUnitBehavior.Reloading(world, weapon);
            st.Ready = ready ? (byte)1 : (byte)0;
            st.Trigger = ready && st.FireMode == 2 && fireHeld ? (byte)1 : (byte)0;
            if (ready && st.FireMode != 2 && moved[ControlUnitChannels.Fire] > 0) { unchecked { st.LaunchSeq++; } st.LaunchedAt = now; }
            if (!ready) st.Trigger = 0;

            // (6) what it asks of its weapon (on itself): the sight line, the mode, the trigger - the controller reads it (D-94 / D-150)
            var fc = world.IsComponentTypeRegistered<FireControl>() && world.HasComponent<FireControl>(self) ? world.GetComponentRO<FireControl>(self) : default;
            fc.Ready = st.Ready;
            fc.ViewFromRound = 0;
            fc.Selected = st.Selected;
            fc.Trigger = st.Trigger;
            fc.FireMode = st.FireMode;
            fc.Aim = FireControlAims.Line;
            fc.Zoom = st.Zoom;
            fc.RangeM = st.HeldRange;
            fc.LayDir = st.LayInit != 0 ? Direction(st.LayAz, st.LayEl) : default;
            fc.AimPoint = status.AimPoint;
            fc.LaunchSeq = st.LaunchSeq;
            fc.GuideOrigin = default; fc.GuideDir = default;   // no guide line of its own: the muscle's LINE starts at the weapon's sight
            FireControls.Write(world, self, in fc);

            // (7) its view: the weapon's sight from STANDBY on (the picture is the sight head's, slaved - D-152 / D-181), at the zoom step
            DeviceViews.Write(world, self, st.Phase >= FireControlPhase.Standby && !weapon.IsNull
                ? new DeviceView { Entity = weapon, Mode = DeviceViewMode.WeaponSight }
                : default);
            DeviceLooks.Follow(world, self, DeviceOptics.FovDegrees(Magnification(st.Zoom)));
            return NodeStatus.Running;
        }

        private static float Wrap(float a)
        {
            while (a > MathF.PI) a -= 2f * MathF.PI;
            while (a <= -MathF.PI) a += 2f * MathF.PI;
            return a;
        }
    }

    /// <summary>SD-S4c (sec 3.13g D-173) - the values of <see cref="FireControl.Aim"/> the unit writes: how the weapon is aimed.</summary>
    public static class FireControlAims
    {
        /// <summary>0 - LAY: the unit's own sight line steers a guided round (the mounted sight unit).</summary>
        public const byte Lay = 0;
        /// <summary>1 - LINE: a sight line the MUSCLE ranges and lays the gun on (the RWS: <see cref="FireControl.LayDir"/>, <see cref="FireControl.RangeM"/>).</summary>
        public const byte Line = 1;
        /// <summary>3 - LOCK: a target the muscle leads (S4d).</summary>
        public const byte Lock = 3;
    }
}

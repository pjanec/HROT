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
            if (st.IsMissileUnit != 0) return TickMissileUnit(ref st, moved, live, dt, now, settling, world, self);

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
            st.SightHit = status.SightHit;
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

            // TRACK (SD-S4d, D-174): designate what the cross is on, hold it while the sight sees it, lose it after the type's seconds unseen
            bool following = Lock(ref st, moved[ControlUnitChannels.Track], live, dt, world, weapon, status.AimPoint, out var lockAt);

            // ⭐ CE-4811 (D-151 / D-123) - the LOOK is the LAY for a console: the change of the operator's WORLD look since last tick (the station's RMB drag, a scripted aim) slews
            //   the lay beside the stick. Read every tick so a pause RE-BASES it (the lay held, no jump on resume); the first look is only the base. World, not mount-relative:
            //   the station holds its look in the world, so a turning hull is no slew. Own pose only (the parallel rule) - as the lock-on profile already lays from it.
            float lookAz = 0f, lookEl = 0f;
            if (DevicePoses.TryWorld(world, self, out _, out var lookRot))
            {
                Bearing(Vector3.Normalize(Vector3.Transform(Vector3.UnitX, lookRot)), out float az, out float el);
                if (st.LookKnown != 0) { lookAz = Wrap(az - st.LookAz); lookEl = el - st.LookEl; }
                st.LookAz = az; st.LookEl = el; st.LookKnown = 1;
            }

            // the stick: a lay RATE, integrated on LIVE frames only (D-151, D-83) - and only while powered; a held lock turns the sight head itself (the stick is ignored while TRACKING)
            if (live && dt > 0f && st.LayInit != 0 && (st.Phase == FireControlPhase.Standby || st.Phase == FireControlPhase.Armed))
            {
                if (following) LockTracker.Slew(ref st.LayAz, ref st.LayEl, lockAt, dt);
                else
                {
                    st.LayAz = Wrap(st.LayAz - yaw * SlewDegPerSec * Deg * dt + lookAz);   // stick right = clockwise; + the look's change (CE-4811)
                    st.LayEl = st.LayEl + pitch * SlewDegPerSec * Deg * dt + lookEl;
                }
                st.LayEl = Math.Clamp(st.LayEl, MinElevationDeg * Deg, MaxElevationDeg * Deg);
            }

            // the trigger: SINGLE / BURST one launch request per FIRE press, AUTO the held level; only on a live frame with the weapon ready (a pause refuses, never remembers, D-78)
            // a LOST lock holds fire until the next TRACK (D-174: the operator designated a target that is gone - nothing fires on the line it left)
            bool ready = st.Phase == FireControlPhase.Armed && loaded && live && st.LockState != LockTracker.Lost && FireControlUnitBehavior.Deployed(world, weapon) && !FireControlUnitBehavior.Reloading(world, weapon);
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
            bool tracking = st.LockState == LockTracker.Tracking && st.TargetNet != 0;
            fc.Aim = tracking ? FireControlAims.Lock : FireControlAims.Line;   // SD-S4d (D-173): a held lock is aimed (led) by the muscle; else the cross's line
            fc.Target = new Fdp.Toolkit.Replication.EntityRef(tracking ? st.TargetNet : 0);
            fc.TargetSeq = st.TargetSeq;
            fc.LockState = st.LockState;
            fc.Zoom = st.Zoom;
            fc.RangeM = st.HeldRange;
            fc.LayDir = st.LayInit != 0 ? Direction(st.LayAz, st.LayEl) : default;
            fc.AimPoint = status.AimPoint;
            fc.LaunchSeq = st.LaunchSeq;
            fc.GuideOrigin = default; fc.GuideDir = default;   // no guide line of its own: the muscle's LINE starts at the weapon's sight
            st.Stick0 = Math.Clamp(yaw, -1f, 1f); st.Stick1 = Math.Clamp(pitch, -1f, 1f);
            if (live || st.Phase == FireControlPhase.Off) { fc.Steer0 = st.Phase == FireControlPhase.Off ? 0f : st.Stick0; fc.Steer1 = st.Phase == FireControlPhase.Off ? 0f : st.Stick1; }
            FireControls.Write(world, self, in fc);

            // (7) its view: the weapon's sight from STANDBY on (the picture is the sight head's, slaved - D-152 / D-181), at the zoom step
            DeviceViews.Write(world, self, st.Phase >= FireControlPhase.Standby && !weapon.IsNull
                ? new DeviceView { Entity = weapon, Mode = DeviceViewMode.WeaponSight }
                : default);
            DeviceLooks.Follow(world, self, DeviceOptics.FovDegrees(Magnification(st.Zoom)));
            return NodeStatus.Running;
        }

        /// <summary>
        /// SD-S4d (D-174 / D-180) - the lock: TRACK (a LIVE frame only - a lock designates, so it is refused in a pause, as FIRE is) takes the body the muscle's sight line met (<c>WeaponTaskStatus.SightHit</c>) as the
        /// target, or - with nothing under the cross - lets a held lock go. A held lock is judged each tick by <see cref="LockTracker"/> (the field and the line of sight from the weapon's muzzle, the type's seconds
        /// unseen on SIM time); a target that is gone or down releases it. True while the sight head should FOLLOW the target (<paramref name="to"/> = from the muzzle to its middle).
        /// </summary>
        private static bool Lock(ref FireControlUnitState st, int track, bool live, float dt, EntityRepository world, Entity weapon, Vector3 leadPoint, out Vector3 to)
        {
            to = default;
            st.TargetRange = 0f; st.LeadKnown = 0;   // the HUD's lock box and LEAD pipper exist only while a lock is held (set below)
            if (st.LockLossSeconds <= 0f) return false;   // a type with no TRACK
            if (weapon.IsNull || (st.Phase != FireControlPhase.Standby && st.Phase != FireControlPhase.Armed))
            {
                st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f;   // switched off, or the weapon taken: nothing held
                return false;
            }
            if (track > 0 && live)
            {
                var candidate = st.SightHit != 0 ? new Fdp.Toolkit.Replication.EntityRef(st.SightHit).Resolve(world) : Entity.Null;
                if (Lockable(world, candidate, weapon))
                {
                    if (st.TargetNet != st.SightHit || st.LockState != LockTracker.Tracking) { st.TargetNet = st.SightHit; unchecked { st.TargetSeq++; } }
                    st.LockState = LockTracker.Tracking; st.LockUnseen = 0f;
                }
                else { st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f; }   // nothing under the cross: TRACK lets go (also after LOST)
            }
            if (st.LockState != LockTracker.Tracking) return false;
            var target = st.TargetNet != 0 ? new Fdp.Toolkit.Replication.EntityRef(st.TargetNet).Resolve(world) : Entity.Null;
            if (!Lockable(world, target, weapon)) { st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f; return false; }   // gone or down: released, not lost
            Vector3 eye = Muzzle.TryOf(world, weapon, 0, out var muzzle, out _) ? muzzle : world.GetComponentRO<SimTransform>(weapon).Position;
            var mid = world.GetComponentRO<SimTransform>(target).Position + new Vector3(0f, 0f, LockTracker.MidHeightM);
            float fov = DeviceOptics.FovDegrees(Magnification(st.Zoom));
            bool seen = LockTracker.Sees(eye, Direction(st.LayAz, st.LayEl), fov, mid, Fdp.Toolkit.World.WorldQuery.Of(world));
            st.LockState = LockTracker.Step(ref st.LockUnseen, seen, dt, st.LockLossSeconds);
            if (st.LockState == LockTracker.Lost) { st.TargetNet = 0; return false; }   // unseen too long: fire is held until the next TRACK
            to = mid - eye;
            st.TargetRange = to.Length();
            Bearing(to, out st.TargetAz, out st.TargetEl);
            if (leadPoint != default) { Bearing(leadPoint - eye, out st.LeadAz, out st.LeadEl); st.LeadKnown = 1; }
            return true;
        }

        private static void Bearing(Vector3 v, out float az, out float el)
        {
            az = MathF.Atan2(v.Y, v.X);
            el = v.LengthSquared() > 1e-6f ? MathF.Asin(Math.Clamp(v.Z / v.Length(), -1f, 1f)) : 0f;
        }

        /// <summary>A body a lock may hold: alive, placed, not the weapon itself and still standing (a down target is not tracked).</summary>
        private static bool Lockable(EntityRepository world, Entity e, Entity weapon)
            => !e.IsNull && e != weapon && world.IsAlive(e) && world.HasComponent<SimTransform>(e)
               && (!world.IsComponentTypeRegistered<Health>() || !world.HasComponent<Health>(e) || world.GetComponentRO<Health>(e).Current > 0f);

        private static float Wrap(float a)
        {
            while (a > MathF.PI) a -= 2f * MathF.PI;
            while (a <= -MathF.PI) a += 2f * MathF.PI;
            return a;
        }

        /// <summary>
        /// SD-S4d (sec 3.13g D-172 - D-180, mockups 28 - 30) - the LOCK-ON MISSILE UNIT profile of the one fire-control unit: looks through its own sight before launch (with ZOOM),
        /// locks a target via TRACK (<c>WeaponTaskStatus.SightHit</c> before launch, <c>GuidedFlight.SeekerHit</c> in the missile's chase view), gates READY on a held lock when
        /// <c>RequiresLock</c> is set, tracks <c>GuidedFlight.State</c> (<c>NoLock</c>, <c>Stick</c>, <c>Seeker</c>), steps <c>GUIDE</c> (<c>SEEKER</c> / <c>STICK</c>) when the munition
        /// carries a link (<c>MissileDto.Link != None</c>), and obeys the D-178 view cycle (<c>AutoView</c>, <c>VIEW</c> toggle in flight and pause, auto-reset when flight ends).
        /// </summary>
        private static NodeStatus TickMissileUnit(ref FireControlUnitState st, ReadOnlySpan<int> moved, bool live, float dt, double now, bool settling, EntityRepository world, Entity self)
        {
            if (st.Phase == FireControlPhase.Off)
            {
                st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f;
                st.FlightState = GuidedFlightState.None; st.HadLostLock = 0; st.Ready = 0; st.Trigger = 0;
            }

            if (moved[ControlUnitChannels.Select] > 0 && (st.Phase == FireControlPhase.Standby || st.Phase == FireControlPhase.Armed))
            {
                for (int k = 1; k <= ControlledEntities.Count; k++)
                {
                    int i = (st.Selected + k) % ControlledEntities.Count;
                    var cand = settling ? Entity.Null : ControlledBy.SlotOf(world, self, i);
                    if (cand.IsNull || !world.IsAlive(cand)) continue;
                    if (i != st.Selected) { st.Selected = (byte)i; st.Phase = FireControlPhase.Standby; st.LockState = LockTracker.Search; st.TargetNet = 0; }
                    break;
                }
            }

            var found = ControlledBy.SlotOf(world, self, st.Selected);
            if (found.IsNull && st.Selected == 0) found = FireControlUnitBehavior.WeaponOf(world, self);
            var weapon = FireControlUnitBehavior.Settled(world, ref st, found);
            if (settling) weapon = Entity.Null;
            if (!weapon.IsNull && !world.IsAlive(weapon)) weapon = Entity.Null;
            st.Weapon = weapon;
            st.Missiles = FireControlUnitBehavior.RoundsOf(world, weapon);
            bool loaded = st.Missiles > 0;
            var mount = weapon.IsNull ? null : CombatTkb.MountOf(world, weapon, 0);
            var missile = mount != null ? CombatTkb.MissileOf(world, unchecked((long)mount.AmmoGuid)) : null;
            st.PerPress = 1;
            st.HasLink = missile != null && missile.Link != Fdp.Toolkit.Tkb.Domain.GuidanceLink.None ? (byte)1 : (byte)0;
            st.SeekerHalfDeg = missile is { SeekerConeDeg: > 0f } ? 0.5f * missile.SeekerConeDeg : 20f;
            st.MaxRounds = !weapon.IsNull && world.HasComponent<WeaponState>(weapon) ? world.GetComponentRO<WeaponState>(weapon).MaxAmmo : 0;
            int connected = 0;
            if (!settling)
            {
                for (int i = 0; i < ControlledEntities.Count; i++) { var c = ControlledBy.SlotOf(world, self, i); if (!c.IsNull && world.IsAlive(c)) connected++; }
                if (connected == 0 && !weapon.IsNull) connected = 1;
            }
            st.Connected = (byte)connected;

            bool hasFlight = !weapon.IsNull && world.IsComponentTypeRegistered<GuidedFlight>() && world.HasComponent<GuidedFlight>(weapon);
            var flight = hasFlight ? world.GetComponentRO<GuidedFlight>(weapon) : default;
            bool flightLive = hasFlight && flight.Live != 0 && flight.LaunchSeq == st.LaunchSeq && st.LaunchSeq != 0;
            if (hasFlight) { st.FlightBearing10 = flight.AimBearing10; st.FlightElevation10 = flight.AimElevation10; }
            st.FlightState = flightLive ? flight.State : GuidedFlightState.None;
            st.SeekerHit = flightLive ? flight.SeekerHit : 0;
            st.SeekerRangeM = flightLive ? flight.SeekerRangeM : (ushort)0;
            st.FlightTargetBearing10 = flightLive ? flight.TargetBearing10 : (short)0;
            st.FlightTargetElevation10 = flightLive ? flight.TargetElevation10 : (short)0;

            byte guidePos = 0;
            float yaw = 0f, pitch = 0f;
            if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                ref readonly var c = ref world.GetComponentRO<DeviceInput>(self).Control;
                guidePos = c.Switches[ControlUnitChannels.GuideSwitch];
                yaw = c.Axes[ControlUnitChannels.YawAxis];
                pitch = c.Axes[ControlUnitChannels.PitchAxis];
            }
            st.Guide = st.HasLink != 0 ? (byte)(guidePos % 2) : FireControlGuides.Seeker;   // D-176 / D-180: device state, acts in pause; forced SEEKER when unlinked
            st.Stick0 = Math.Clamp(yaw, -1f, 1f); st.Stick1 = Math.Clamp(pitch, -1f, 1f);

            if ((moved[ControlUnitChannels.Zoom] & 1) != 0 && st.Phase != FireControlPhase.Off)
            {
                int count = Math.Max((int)st.ZoomCount, 1);
                st.Zoom = (byte)((st.Zoom + 1) % count);
            }
            var dto = DeviceTypes.Of(world, self);
            st.CurrentZoomMag = dto is { Magnifications.Count: > 0 } ? dto.Magnifications[Math.Clamp((int)st.Zoom, 0, dto.Magnifications.Count - 1)] : Magnification(st.Zoom);
            float fov = DeviceOptics.FovDegrees(st.CurrentZoomMag);

            var turret = weapon.IsNull ? Entity.Null : TurretParts.Find(world, weapon, 0);
            WeaponTaskStatus status = default;
            if (!turret.IsNull && world.IsComponentTypeRegistered<WeaponTaskStatus>() && world.HasComponent<WeaponTaskStatus>(turret)) status = world.GetComponentRO<WeaponTaskStatus>(turret);
            st.OnTarget = turret.IsNull || status.State == WeaponTaskState.OnTarget ? (byte)1 : (byte)0;
            st.MeasuredRange = status.MeasuredRange;
            st.SightHit = status.SightHit;

            Vector3 sightOrigin = default, sightDir = default;
            if (st.Phase >= FireControlPhase.Standby && DevicePoses.TryWorld(world, self, out sightOrigin, out var sightRot))
            {
                sightDir = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, sightRot));
                Bearing(sightDir, out st.LayAz, out st.LayEl);
                st.LayInit = 1;
            }

            if (st.Phase == FireControlPhase.Test)
            {
                st.TestLeft = MathF.Max(0f, st.TestLeft - dt);
                if (st.TestLeft <= 0f) st.Phase = FireControlPhase.Standby;
            }
            if (st.Phase == FireControlPhase.Armed && (!loaded || weapon.IsNull)) st.Phase = FireControlPhase.Standby;
            if (st.Phase == FireControlPhase.Standby && moved[ControlUnitChannels.Arm] > 0 && loaded && !weapon.IsNull) st.Phase = FireControlPhase.Armed;

            // Lock tracker: before launch (sight view) and in flight (retarget when linked, D-176 / D-178)
            st.TargetRange = 0f; st.LeadKnown = 0;
            if (st.Phase == FireControlPhase.Standby || st.Phase == FireControlPhase.Armed)
            {
                if (moved[ControlUnitChannels.Track] > 0 && live && st.LockLossSeconds > 0f && !weapon.IsNull)
                {
                    var cand = st.SightHit != 0 ? new Fdp.Toolkit.Replication.EntityRef(st.SightHit).Resolve(world) : Entity.Null;
                    if (Lockable(world, cand, weapon))
                    {
                        if (st.TargetNet != st.SightHit || st.LockState != LockTracker.Tracking) { st.TargetNet = st.SightHit; unchecked { st.TargetSeq++; } }
                        st.LockState = LockTracker.Tracking; st.LockUnseen = 0f;
                    }
                    else { st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f; }
                }
                if (st.LockState == LockTracker.Tracking)
                {
                    var target = st.TargetNet != 0 ? new Fdp.Toolkit.Replication.EntityRef(st.TargetNet).Resolve(world) : Entity.Null;
                    if (!Lockable(world, target, weapon)) { st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f; }
                    else if (sightDir.LengthSquared() > 0.5f)
                    {
                        Vector3 mid = (Vector3)world.GetComponentRO<SimTransform>(target).Position + new Vector3(0f, 0f, LockTracker.MidHeightM);
                        bool seen = LockTracker.Sees(sightOrigin, sightDir, fov, mid, Fdp.Toolkit.World.WorldQuery.Of(world));
                        st.LockState = LockTracker.Step(ref st.LockUnseen, seen, dt, st.LockLossSeconds);
                        if (st.LockState == LockTracker.Lost) st.TargetNet = 0;
                        else
                        {
                            Vector3 to = mid - sightOrigin;
                            st.TargetRange = to.Length();
                            Bearing(to, out st.TargetAz, out st.TargetEl);
                        }
                    }
                }
            }
            else if (st.Phase == FireControlPhase.Guiding)
            {
                if (flightLive && st.Guide == FireControlGuides.Seeker && flight.State == GuidedFlightState.Seeker)
                    st.HandedTargetSeq = st.TargetSeq;
                if (flightLive && flight.State == GuidedFlightState.NoLock)
                {
                    st.HadLostLock = 1;
                    if (st.Guide == FireControlGuides.Seeker && st.LockState == LockTracker.Tracking && st.HandedTargetSeq == st.TargetSeq)
                        st.LockState = LockTracker.Lost;
                }
                if (moved[ControlUnitChannels.Track] > 0 && live && st.HasLink != 0 && st.LockLossSeconds > 0f && !weapon.IsNull)
                {
                    int candNet = st.ViewFromRound != 0 ? st.SeekerHit : (st.SightHit != 0 ? st.SightHit : st.SeekerHit);
                    var cand = candNet != 0 ? new Fdp.Toolkit.Replication.EntityRef(candNet).Resolve(world) : Entity.Null;
                    if (Lockable(world, cand, weapon))
                    {
                        st.TargetNet = candNet; unchecked { st.TargetSeq++; }
                        st.LockState = LockTracker.Tracking; st.LockUnseen = 0f;
                    }
                    else { st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f; }
                }
                if (st.TargetNet != 0)
                {
                    var target = new Fdp.Toolkit.Replication.EntityRef(st.TargetNet).Resolve(world);
                    if (!Lockable(world, target, weapon)) { st.LockState = LockTracker.Search; st.TargetNet = 0; }
                    else
                    {
                        Vector3 mid = (Vector3)world.GetComponentRO<SimTransform>(target).Position + new Vector3(0f, 0f, LockTracker.MidHeightM);
                        if (st.ViewFromRound != 0 && st.SeekerRangeM > 0 && st.SeekerHit == st.TargetNet) st.TargetRange = st.SeekerRangeM;
                        else if (sightDir.LengthSquared() > 0.5f) st.TargetRange = (mid - sightOrigin).Length();
                        if (sightDir.LengthSquared() > 0.5f) Bearing(mid - sightOrigin, out st.TargetAz, out st.TargetEl);
                    }
                }
            }

            bool lockOk = st.RequiresLock == 0 || (st.LockState == LockTracker.Tracking && st.TargetNet != 0);
            bool ready = st.Phase == FireControlPhase.Armed && loaded && live && lockOk && st.LockState != LockTracker.Lost
                         && FireControlUnitBehavior.Deployed(world, weapon) && !FireControlUnitBehavior.Reloading(world, weapon);
            bool launched = false;
            if (ready && moved[ControlUnitChannels.Fire] > 0)
            {
                unchecked { st.LaunchSeq++; }
                st.LaunchedAt = now;
                st.Flying = 0;
                st.HadLostLock = 0;
                st.HandedTargetSeq = st.TargetSeq;
                st.Phase = FireControlPhase.Guiding;
                if (st.AutoView != 0) st.ViewFromRound = 1;
                flightLive = false;
                launched = true;
                ready = false;
            }
            else if (st.Phase == FireControlPhase.Guiding)
            {
                if (flightLive) st.Flying = 1;
                else if (st.Flying != 0 || now - st.LaunchedAt > FireControlUnitBehavior.LaunchGraceSeconds)
                {
                    st.Phase = loaded && !weapon.IsNull ? FireControlPhase.Armed : FireControlPhase.Standby;
                    st.Flying = 0;
                    st.ViewFromRound = 0;
                    st.FlightState = GuidedFlightState.None;
                    st.HadLostLock = 0;
                    st.LockState = LockTracker.Search; st.TargetNet = 0; st.LockUnseen = 0f;
                }
            }
            st.Ready = ready ? (byte)1 : (byte)0;
            st.Trigger = 0;

            // D-178: VIEW toggles SIGHT <-> MISSILE while GuidedFlight.Live (acts in pause too); resets automatically when flight ends
            if ((moved[ControlUnitChannels.View] & 1) != 0 && flightLive && st.Phase == FireControlPhase.Guiding) st.ViewFromRound = (byte)(st.ViewFromRound ^ 1);
            if (st.Phase != FireControlPhase.Guiding || (!flightLive && st.Flying != 0)) st.ViewFromRound = 0;

            var fc = world.IsComponentTypeRegistered<FireControl>() && world.HasComponent<FireControl>(self) ? world.GetComponentRO<FireControl>(self) : default;
            fc.Ready = launched ? (byte)1 : st.Ready;
            fc.ViewFromRound = st.ViewFromRound;
            fc.Selected = st.Selected;
            fc.Trigger = 0;
            fc.FireMode = 0;
            fc.Zoom = st.Zoom;
            if (live || st.Phase == FireControlPhase.Off)
            {
                bool tracking = st.LockState == LockTracker.Tracking && st.TargetNet != 0;
                fc.Aim = tracking ? FireControlAims.Lock : FireControlAims.Line;
                fc.Guide = st.Phase == FireControlPhase.Off ? FireControlGuides.Seeker : st.Guide;
                fc.Target = new Fdp.Toolkit.Replication.EntityRef(tracking ? st.TargetNet : 0);
                fc.TargetSeq = st.TargetSeq;
                fc.LockState = st.LockState;
                fc.LaunchSeq = st.LaunchSeq;
                if (st.Phase == FireControlPhase.Off)
                {
                    fc.GuideOrigin = default; fc.GuideDir = default; fc.LayDir = default; fc.Steer0 = 0f; fc.Steer1 = 0f;
                }
                else
                {
                    fc.GuideOrigin = sightOrigin;
                    fc.GuideDir = sightDir;
                    fc.LayDir = sightDir;
                    fc.Steer0 = st.Stick0;
                    fc.Steer1 = st.Stick1;
                }
            }
            FireControls.Write(world, self, in fc);

            var round = flightLive ? flight.Round : Entity.Null;
            bool chase = st.ViewFromRound != 0 && !round.IsNull;
            DeviceViews.Write(world, self, chase ? new DeviceView { Entity = round, Mode = DeviceViewMode.Chase } : default);
            DeviceLooks.Follow(world, self, chase ? 0f : fov);
            return NodeStatus.Running;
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

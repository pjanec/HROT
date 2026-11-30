using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;   // the StatefulAction builder extension
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Devices.FireControlUnit
{
    /// <summary>
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-92 - D-96 / D-112, sec 3.13g D-172) - THE FIRE-CONTROL UNIT's logic: ONE stateful action on the
    /// DEVICE entity, run every frame (paused or not) by the device tick. Its state is <see cref="FireControlUnitState"/> (unit memory). It is the ONE unit behaviour (D-172): the
    /// launcher sight unit is its MOUNTED, one-weapon profile (this slice); the control unit (S4c) and the lock tracker (S4d) add profiles and aim methods, never a second behaviour.
    /// <para>Each tick: (1) the presses (<see cref="DevicePressReader"/>); (2) POWER acts at once - the device's own state, in pause too: it starts the self-test (<see cref="TestSeconds"/>
    /// of SIM time, frozen in pause) or switches off; (3) the weapon it is mounted in (its host station) - the rounds it holds and whether it is deployed; (4) the procedure
    /// <c>STANDBY ->(ARM) ARMED ->(FIRE) GUIDING ->(the flight ends) ARMED / STANDBY</c>: ARM needs a round (D-112: refused, never queued - in pause too), FIRE acts on a live frame only
    /// (D-78: refused in pause, never carried to the first live frame), the flight is read from <see cref="GuidedFlight"/> (the muscle writes it on the WEAPON, D-88 / SD-S4b); (5) VIEW
    /// toggles the round's view while it flies (D-178 (1)), and gives the picture back by itself when the flight ends ((2)); (6) on a live frame its <see cref="FireControl"/> - the guide line
    /// (its world pose, the look the station sends, D-96), the launch seq, <see cref="FireControl.Ready"/> - which the weapon's controller reads (D-94); (7) its <see cref="DeviceView"/>.</para>
    /// <para>The parallel rule: it writes ONLY its own entity (memory, <see cref="FireControl"/>, <see cref="DeviceView"/>, <see cref="DevicePose"/>); it reads its weapon's
    /// <see cref="WeaponState"/> / <see cref="WeaponSystemState"/> (declared tick-start reads). 0 B per steady tick. A device counts NOTHING per frame (S1e-3): its self-test
    /// counts SIM time.</para>
    /// </summary>
    public static class FireControlUnitBehavior
    {
        /// <summary>The power-up self-test (sim s) - NOTE: mirrors the TKB type 644's <c>DeviceDefDto.TestSeconds</c> (pinned by <c>FireControlUnitTests</c>).</summary>
        public const float TestSeconds = 3f;

        /// <summary>The sight's fixed magnification and the field of view a view bound to it shows - NOTE: mirrors the type's <c>Magnifications</c> (pinned).</summary>
        public const float Magnification = 10f;
        public static readonly float FovDegrees = DeviceOptics.FovDegrees(Magnification);

        /// <summary>A FIRE the weapon never took (no controller, a refusal) is given up after this long (sim s) and the unit returns to ARMED / STANDBY, never GUIDING for ever.</summary>
        public const double LaunchGraceSeconds = 10.0;

        [StructLayout(LayoutKind.Sequential)]
        public struct FireControlUnitParams { public byte Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireControlUnitWork
        {
            /// <summary>NOTE: Reserved, always 0 - a device counts nothing per frame (S1e-3).</summary>
            public uint Ticks;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FireControlUnitBlackboard
        {
            public FireControlUnitParams Params;
            public FireControlUnitWork Work;
        }

        [BehaviorResolver(BehaviorNames.DeviceFireControlUnit)]
        public static void Resolve(in NoParams authored, ref FireControlUnitBlackboard block, EntityRepository world, Entity self) => block = default;

        // NOTE: Offered to nothing but a device: Requires DeviceInfo (BehaviorFit's AND), so no unit's task picker lists it.
        [Behavior(BehaviorNames.DeviceFireControlUnit, Params = typeof(NoParams), Requires = new[] { typeof(DeviceInfo) },
                  Description = "A device's logic: the fire-control unit (run by the device tick, never assigned).")]
        [BTreeDefinition(BehaviorNames.DeviceFireControlUnit, Curated = true, Group = "Library/Devices", ParamsType = typeof(FireControlUnitBlackboard))]
        public static BTreeBuilder<FireControlUnitBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<FireControlUnitBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.Work, Tick);

        /// <summary>One tick of the fire-control unit (see the class summary). Never ends: Running.</summary>
        [SharedAiAction]
        public static NodeStatus Tick(ref FireControlUnitParams p, ref FireControlUnitWork ws, Entity self, EntityRepository world)
        {
            ref var st = ref UnitMemory.Ref<FireControlUnitState>(world, self);
            Span<int> moved = stackalloc int[DevicePresses.Count];   // ⭐ the whole press table: the type's SENSOR button sits after its channels (4 on the sight, 7 on a console)
            DevicePressReader.Read(world, self, ref st.Presses, moved);   // (1) (re-based on a new operator epoch, R7-11)
            DeviceSensors.Follow(world, self, moved);   // ⭐ user 2026-11-30 — the sight's / the RWS's night and thermal channels: SENSOR steps DAY → NV → THERMAL (device state: acts in pause; both profiles)
            bool live = Fdp.Toolkit.Replication.Attributes.FormAttributes.TimeAdvances(world);
            double now = HitModel.Now(world);
            float dt = st.LastNow > 0d && now > st.LastNow ? (float)(now - st.LastNow) : 0f;
            st.LastNow = now;

            bool firstTick = st.Profile == 0;
            if (st.Profile == 0)
            {
                var dto = DeviceTypes.Of(world, self);
                st.Profile = dto?.ControlUnit == true ? (byte)2 : (byte)1;   // SD-S4c (D-172) - the ONE behaviour, two profiles: resolved once from the type
                st.LockLossSeconds = dto?.LockLossSeconds ?? 0f;   // SD-S4d (D-174) - a type with TRACK declares how long a lock may stay unseen
                st.TypeTestSeconds = dto?.TestSeconds ?? (st.Profile == 2 ? FireControlUnitConsole.TestSeconds : TestSeconds);
                st.OpticFov = dto is { Magnifications.Count: > 0 } ? DeviceOptics.FovDegrees(dto.Magnifications[0]) : FovDegrees;
                st.RequiresLock = dto?.RequiresLock == true ? (byte)1 : (byte)0;
                st.AutoView = dto?.AutoView == true ? (byte)1 : (byte)0;
                bool hasGuide = dto != null && dto.TryElement("GUIDE", out var gk, out _) && gk == Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch;
                st.IsMissileUnit = (dto?.RequiresLock == true || dto?.AutoView == true || hasGuide) ? (byte)1 : (byte)0;
                if (dto is { Magnifications.Count: > 0 })
                {
                    st.ZoomCount = (byte)dto.Magnifications.Count;
                    st.Zoom = (byte)Math.Clamp(dto.DefaultStep, 0, dto.Magnifications.Count - 1);
                    st.CurrentZoomMag = dto.Magnifications[st.Zoom];
                }
                else
                {
                    st.ZoomCount = (byte)FireControlUnitConsole.ZoomSteps.Length;
                    st.CurrentZoomMag = FireControlUnitConsole.Magnification(st.Zoom);
                }
            }
            float testSeconds = st.TypeTestSeconds;

            // (2) POWER: the device's own state, in pause too
            if ((moved[FireControlUnitChannels.Power] & 1) != 0)
            {
                if (st.Phase == FireControlPhase.Off) { st.Phase = testSeconds > 0f ? FireControlPhase.Test : FireControlPhase.Standby; st.TestLeft = testSeconds; }
                else { st.Phase = FireControlPhase.Off; st.ViewFromRound = 0; st.Flying = 0; }   // a round in flight flies on unguided: no guide line (D-93)
            }

            if (st.Profile == 2) return FireControlUnitConsole.Tick(ref st, moved, live, dt, now, firstTick, world, self);   // SD-S4c - the CONTROL-UNIT profile: the weapons it commands (steps 3 - 7 of its own)

            // (3) the weapon it is mounted in (or commands via slot 0), and the flight it launched
            var weapon = Settled(world, ref st, WeaponOf(world, self));
            if (!weapon.IsNull && world.IsComponentTypeRegistered<GuidedFlight>() && !world.HasComponent<GuidedFlight>(weapon)) weapon = Entity.Null;
            st.Weapon = weapon;
            st.Missiles = RoundsOf(world, weapon);
            bool loaded = st.Missiles > 0;
            var flight = FlightOf(world, weapon, out bool hasFlight);   // SD-S4b - the flight is written on the WEAPON by the muscle (cluster-correct: the weapon is a Muscle-group entity)
            if (hasFlight) { st.FlightBearing10 = flight.AimBearing10; st.FlightElevation10 = flight.AimElevation10; }
            bool flightLive = hasFlight && flight.Live != 0 && flight.LaunchSeq == st.LaunchSeq && st.LaunchSeq != 0;

            // (4) the procedure
            if (st.Phase == FireControlPhase.Test)
            {
                st.TestLeft = MathF.Max(0f, st.TestLeft - dt);   // SIM time: a pause stands still (dt is 0)
                if (st.TestLeft <= 0f) st.Phase = FireControlPhase.Standby;
            }
            if (st.Phase == FireControlPhase.Armed && !loaded) st.Phase = FireControlPhase.Standby;   // a round taken out while armed (D-112)
            if (st.Phase == FireControlPhase.Standby && moved[FireControlUnitChannels.Arm] > 0 && loaded) st.Phase = FireControlPhase.Armed;   // ARM needs a round: refused, never queued
            bool launched = false;
            bool ready = st.Phase == FireControlPhase.Armed && loaded && live && Deployed(world, weapon) && !Reloading(world, weapon);
            if (st.Phase == FireControlPhase.Armed && moved[FireControlUnitChannels.Fire] > 0 && ready)
            {
                unchecked { st.LaunchSeq++; }
                st.LaunchedAt = now;
                st.Flying = 0;
                st.Phase = FireControlPhase.Guiding;
                if (st.AutoView != 0) st.ViewFromRound = 1;
                flightLive = false;
                launched = true;
            }
            else if (st.Phase == FireControlPhase.Guiding)
            {
                if (flightLive) st.Flying = 1;
                else if (st.Flying != 0 || now - st.LaunchedAt > LaunchGraceSeconds)   // the flight ended - or the weapon never took the shot
                {
                    st.Phase = loaded ? FireControlPhase.Armed : FireControlPhase.Standby;
                    st.Flying = 0;
                    st.ViewFromRound = 0;
                }
            }
            if (st.Phase != FireControlPhase.Armed) ready = false;

            // (5) VIEW: the round's picture, only while it flies; it ends with the flight (D-178)
            if ((moved[FireControlUnitChannels.View] & 1) != 0 && flightLive && st.Phase != FireControlPhase.Off) st.ViewFromRound = (byte)(st.ViewFromRound ^ 1);
            if (st.Phase != FireControlPhase.Guiding || (!flightLive && st.Flying != 0)) st.ViewFromRound = 0;
            st.Ready = ready ? (byte)1 : (byte)0;

            // (6) what it asks of its weapon: the guide line and stick on live frames only (a pause freezes the command, D-83); none while off
            float stick0 = 0f, stick1 = 0f;
            if (world.IsComponentTypeRegistered<DeviceInput>() && world.HasComponent<DeviceInput>(self))
            {
                ref readonly var ctrl = ref world.GetComponentRO<DeviceInput>(self).Control;
                stick0 = Math.Clamp(ctrl.Axes[FireControlUnitChannels.YawAxis], -1f, 1f);
                stick1 = Math.Clamp(ctrl.Axes[FireControlUnitChannels.PitchAxis], -1f, 1f);
            }
            st.Stick0 = stick0; st.Stick1 = stick1;
            var fc = FireControlOf(world, self);
            // the launch tick still publishes READY: the controller fires when it sees the seq move AND Ready (D-94) - the unit is GUIDING from this tick, READY only a lamp from the next
            fc.Ready = launched ? (byte)1 : st.Ready;
            fc.ViewFromRound = st.ViewFromRound;
            if (live || st.Phase == FireControlPhase.Off)
            {
                fc.LaunchSeq = st.LaunchSeq;
                if (st.Phase == FireControlPhase.Off) { fc.GuideOrigin = default; fc.GuideDir = default; fc.Steer0 = 0f; fc.Steer1 = 0f; }
                else
                {
                    fc.Steer0 = stick0; fc.Steer1 = stick1;
                    if (DevicePoses.TryWorld(world, self, out var origin, out var rotation))
                    {
                        fc.GuideOrigin = origin;
                        fc.GuideDir = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, rotation));
                    }
                }
            }
            FireControls.Write(world, self, in fc);

            // (7) its view: the round's chase picture while asked and flying, else the operator's own (the optic)
            var round = flightLive ? flight.Round : Entity.Null;
            DeviceViews.Write(world, self, st.ViewFromRound != 0 && !round.IsNull
                ? new DeviceView { Entity = round, Mode = DeviceViewMode.Chase }
                : default);
            DeviceLooks.Follow(world, self, st.ViewFromRound != 0 && !round.IsNull ? 0f : st.OpticFov);   // where its operator looks, at its optic's field - none while the round's picture is shown (the chase camera is not zoomed 10x)
            return NodeStatus.Running;
        }

        /// <summary>
        /// SD-S4b - a weapon is read across entities only from a LATER FRAME than the one it was first seen in: in the frame it is created / activated it is not in the tick-start view (the read check threw), however
        /// many times the unit ticks in that frame. Returns <paramref name="found"/> once settled, else null (the unit then sees no weapon for that frame).
        /// </summary>
        public static Entity Settled(EntityRepository world, ref FireControlUnitState st, Entity found)
        {
            long frame = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().FrameNumber : 0L;
            if (found != st.WeaponSeen) { st.WeaponSeen = found; st.WeaponSeenFrame = frame; }
            return found.IsNull || frame > st.WeaponSeenFrame ? found : Entity.Null;
        }

        /// <summary>The weapon the unit commands (slot 0 of <see cref="ControlledBy"/>) or is mounted in (<see cref="IsEmbarkedTag.VehicleEntity"/>), or null.</summary>
        public static Entity WeaponOf(EntityRepository world, Entity self)
        {
            var commanded = ControlledBy.SlotOf(world, self, 0);
            if (!commanded.IsNull && world.IsAlive(commanded)) return commanded;
            if (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(self)) return Entity.Null;
            var host = world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity;
            return !host.IsNull && world.IsAlive(host) ? host : Entity.Null;
        }

        /// <summary>The rounds the weapon holds (its mount 0's total), 0 when it has none or there is no weapon.</summary>
        public static int RoundsOf(EntityRepository world, Entity weapon)
            => !weapon.IsNull && world.HasComponent<WeaponState>(weapon) ? Math.Max(0, world.GetComponentRO<WeaponState>(weapon).Ammo) : 0;

        /// <summary>The weapon is deployed (a weapon with no deploy state counts as deployed - a placed weapon stands ready).</summary>
        public static bool Deployed(EntityRepository world, Entity weapon)
            => weapon.IsNull || !world.IsComponentTypeRegistered<WeaponSystemState>() || !world.HasComponent<WeaponSystemState>(weapon)
               || world.GetComponentRO<WeaponSystemState>(weapon).Deploy == WeaponDeploy.Deployed;

        /// <summary>A reload runs: the round cannot leave yet (the READY lamp stays off - a FIRE would be dropped by the weapon).</summary>
        public static bool Reloading(EntityRepository world, Entity weapon)
            => !weapon.IsNull && world.HasComponent<WeaponState>(weapon) && Magazine.Reloading(world.GetComponentRO<WeaponState>(weapon));

        private static GuidedFlight FlightOf(EntityRepository world, Entity weapon, out bool has)
        {
            has = !weapon.IsNull && world.IsComponentTypeRegistered<GuidedFlight>() && world.HasComponent<GuidedFlight>(weapon);
            return has ? world.GetComponentRO<GuidedFlight>(weapon) : default;
        }

        private static FireControl FireControlOf(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<FireControl>() && world.HasComponent<FireControl>(self) ? world.GetComponentRO<FireControl>(self) : default;
    }
}

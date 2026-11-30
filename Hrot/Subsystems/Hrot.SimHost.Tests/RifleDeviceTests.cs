using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Devices.Rifle;
using Hrot.CGF.Configuration;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-185 / D-186 / D-190 / D-193 / D-196 / D-198, DCP-3) — THE RIFLE DEVICE: its type, its own
    /// logic (the MODE lever, the trigger presses it lets through, a press in a pause refused, AUTO held, steadiness) and the man's side — his brain fires HIS weapon along the device's
    /// bore line as a HUMAN shot. The world is the production registries with the real catalogue; the device tick and the brain are called by hand (the scenario
    /// <c>dv-rifle-crosshair</c> runs the whole chain).
    /// </summary>
    public sealed class RifleDeviceTests
    {
        private const float Dt = 1f / 60f;

        private sealed class Rig : IDisposable
        {
            public readonly EntityRepository W = new();
            public readonly Entity Man, Device;
            public RifleBehavior.RifleParams P;
            public RifleBehavior.RifleWork Ws;
            public OperatorControlBehavior.ManualControlState Brain;
            public double Time;
            private readonly byte[] _presses = new byte[16];
            private readonly byte[] _switches = new byte[8];
            private ushort _held;
            private Quaternion _look = Quaternion.Identity;
            private long _frame;

            public Rig(int ammo = 30)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());
                BrainPhase.Prepare(W);

                Man = W.CreateEntity();
                W.AddComponent(Man, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Man, new PersonCarrier());
                W.AddComponent(Man, new WeaponState { Ammo = ammo, MaxAmmo = ammo, MagazineSize = 30, MagazineRounds = Math.Min(30, ammo), MuzzleVelocity = 900f });
                W.AddComponent(Man, new WeaponChannel());

                Device = W.CreateEntity();
                W.AddComponent(Device, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Device, new DeviceInfo { DeviceType = TkbEntityTypes.Device_Rifle, Behavior = new FixedString64(BehaviorNames.DeviceRifle) });
                W.AddComponent(Device, new WeaponDeviceAim());   // as DeviceTkbTranslator creates a rifle device
                W.AddComponent(Device, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
                W.AddComponent(Device, new IsEmbarkedTag { VehicleEntity = Man, Seat = 3 });
                var seats = new PassengerBuffer();
                seats.Passengers[3] = Device;
                seats.Count = 1;
                W.AddComponent(Man, seats);
                Input();
            }

            public RifleState St => UnitMemory.Get<RifleState>(W, Device);
            public WeaponDeviceAim Aim => W.GetComponentRO<WeaponDeviceAim>(Device);
            public unsafe AimAndFireParams Order => System.Runtime.CompilerServices.Unsafe.As<byte, AimAndFireParams>(ref W.GetComponentRW<WeaponChannel>(Man).Params[0]);

            public void Press(int button) { _presses[button]++; Input(); }
            public void Hold(bool down) { _held = down ? (ushort)1 : (ushort)0; Input(); }
            public void Mode(byte mode) { _switches[RifleChannels.SwitchMode] = mode; Input(); }
            public void Mag(bool outOfTheRifle) { _switches[RifleChannels.SwitchMag] = outOfTheRifle ? (byte)1 : (byte)0; Input(); }
            public void Look(float yawDeg, float pitchDeg) { _look = Quaternion.CreateFromYawPitchRoll(0f, 0f, 0f) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawDeg * MathF.PI / 180f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -pitchDeg * MathF.PI / 180f); Input(); }

            private void Input()
            {
                var c = new DeviceControl { Held = _held, Orientation = _look, Trackers = DeviceControl.OrientationPresent };
                for (int i = 0; i < 16; i++) c.Presses[i] = _presses[i];
                for (int i = 0; i < 8; i++) c.Switches[i] = _switches[i];
                var input = new DeviceInput { Control = c };
                if (W.HasComponent<DeviceInput>(Device)) W.SetComponent(Device, input); else W.AddComponent(Device, input);
            }

            /// <summary>One frame: the device tick, then the man's brain (a live frame, or a paused one with <paramref name="dt"/> 0).</summary>
            public void Frame(float dt = Dt, bool brain = true)
            {
                Time += dt;
                W.SetSingleton(new GlobalTime { TotalTime = Time, DeltaTime = dt, FrameNumber = ++_frame });
                if (RifleBehavior.Tick(ref P, ref Ws, Device, W) != Fbt.NodeStatus.Running) throw new InvalidOperationException("the device ended");
                if (brain) OperatorControlBehavior.OperateWeaponWith(W, Man, ref Brain, 0u, new OperatorInput { Mount = 0 });
            }

            public void Run(float seconds, float dt = Dt, bool brain = true) { for (int i = 0, n = (int)MathF.Round(seconds / (dt > 0f ? dt : Dt)); i < n; i++) Frame(dt, brain); }

            public void Dispose() => W.Dispose();
        }

        /// <summary>D-185 / D-142 — TKB 649 names its behaviour and its elements in the order the behaviour reads (button TRIGGER, switch MODE: SAFE · SINGLE · AUTO), and is a
        /// WEAPON device (its <see cref="WeaponDeviceAim"/> created with it). 🔴 Red-proof: the MODE switch with 2 positions ⇒ red.</summary>
        [Fact]
        public void SDS7_TheRifleType_NamesItsElementsInWireOrder_AndIsAWeaponDevice()
        {
            var tkb = HrotEnvironment.CreateTkb();
            Assert.True(tkb.TryGetByType(TkbEntityTypes.Device_Rifle, out var t));
            var dto = t!.GetDescriptor<DeviceDefDto>()!;
            Assert.Equal(BehaviorNames.DeviceRifle, dto.Behavior);
            Assert.True(dto.WeaponDevice);
            Assert.True(DeviceInputEncoder.Encode(dto, "TRIGGER", out var kind, out int index));
            Assert.Equal((DeviceElementKind.Button, RifleChannels.Trigger), (kind, index));
            Assert.True(DeviceInputEncoder.Encode(dto, "MODE", out kind, out index));
            Assert.Equal((DeviceElementKind.Switch, RifleChannels.SwitchMode), (kind, index));
            var mode = Assert.Single(dto.Elements, e => e.Name == "MODE");
            Assert.Equal(RifleModes.Positions, mode.Positions);
            Assert.Equal("Y", mode.Hotkey);
        }

        /// <summary>
        /// ⭐⭐ SD-S7 R-3 (CE-4785; §3.13g-B3, D-200 / TST-13) — the MAGAZINE: TKB 649 carries the MAG switch (0 in, 1 out, key R); with the magazine OUT a trigger press is
        /// refused; out → in is a magazine INSERTED: the device steps <see cref="WeaponDeviceAim.ReloadSeq"/> and the man's brain reloads HIS weapon (the existing reload time,
        /// then the magazine full) — ⛔ the device's own tick never touches the weapon. A fresh device (in) asks nothing. 🔴 Red-proof (compile): the brain's
        /// <c>Magazine.Reload</c> call removed ⇒ no reload ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_R3_AMagazineOutThenIn_ReloadsHisWeapon_TheDeviceNeverWritesIt()
        {
            var dto = HrotEnvironment.CreateTkb().TryGetByType(TkbEntityTypes.Device_Rifle, out var t) ? t!.GetDescriptor<DeviceDefDto>()! : null;
            Assert.True(DeviceInputEncoder.Encode(dto!, "MAG", out var kind, out int index));
            Assert.Equal((DeviceElementKind.Switch, RifleChannels.SwitchMag), (kind, index));
            Assert.Equal("R", Assert.Single(dto!.Elements, e => e.Name == "MAG").Hotkey);

            using var r = new Rig(ammo: 90);
            r.Run(0.1f);
            ref var weapon = ref r.W.GetComponentRW<WeaponState>(r.Man);
            weapon.MagazineRounds = 7;                        // he has fired 23 rounds of the magazine
            weapon.ReloadSeconds = 2f;
            r.Run(0.2f);
            Assert.Equal(0f, r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining);   // a loaded device asks nothing

            r.Mode(RifleModes.Single); r.Frame();
            r.Mag(true); r.Frame();
            Assert.Equal(1, r.St.MagOut);
            uint shots = r.St.Shots;
            r.Press(RifleChannels.Trigger); r.Frame();
            Assert.Equal(shots, r.St.Shots);                  // no magazine, no round
            Assert.True(r.St.Refused >= 1);

            var before = r.W.GetComponentRO<WeaponState>(r.Man);
            RifleBehavior.Tick(ref r.P, ref r.Ws, r.Device, r.W);   // the device's tick alone: the weapon untouched
            Assert.Equal(before.ReloadSecondsRemaining, r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining);

            r.Mag(false); r.Frame();                          // the magazine back IN
            Assert.Equal(1u, r.Aim.ReloadSeq);
            Assert.True(r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining > 0f, "his brain started the reload");
            r.W.GetComponentRW<WeaponState>(r.Man).ReloadSecondsRemaining = 0f;   // the dispatcher's Magazine.Tick fills it; here by hand
            r.W.GetComponentRW<WeaponState>(r.Man).MagazineRounds = 30;
            r.Run(0.2f);
            Assert.Equal(0f, r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining);   // one insertion, one reload
        }

        /// <summary>
        /// D-196 — the MODE lever: a fresh device is SAFE and a trigger press there fires NOTHING (refused); SINGLE lets each press through (one step of <see cref="WeaponDeviceAim.Seq"/>
        /// per press, a held trigger nothing more); AUTO marks the held trigger. 🔴 Red-proofs: SAFE not checked ⇒ the SAFE press steps Seq ⇒ red; Held without the AUTO check ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_SafeFiresNothing_SingleIsOneStepPerPress_AutoHoldsTheTrigger()
        {
            using var r = new Rig();
            r.Run(0.1f, brain: false);
            Assert.Equal(RifleModes.Safe, r.Aim.Mode);
            r.Press(RifleChannels.Trigger); r.Frame(brain: false);
            Assert.Equal(0u, r.Aim.Seq);
            Assert.Equal(1u, r.St.Refused);

            r.Mode(RifleModes.Single); r.Frame(brain: false);
            r.Press(RifleChannels.Trigger); r.Hold(true); r.Run(0.5f, brain: false);
            Assert.Equal(1u, r.Aim.Seq);   // held on SINGLE: still the one press
            Assert.Equal(0, r.Aim.Held);
            r.Hold(false); r.Press(RifleChannels.Trigger); r.Frame(brain: false);
            Assert.Equal(2u, r.Aim.Seq);

            r.Mode(RifleModes.Auto); r.Hold(true); r.Frame(brain: false);
            Assert.Equal(1, r.Aim.Held);
            r.Hold(false); r.Frame(brain: false);
            Assert.Equal(0, r.Aim.Held);
        }

        /// <summary>
        /// DCP-3 (R-3120) — in a PAUSE the lever still steps (device state) but a trigger press is REFUSED and never fired at resume; a held AUTO trigger is not held on a paused frame.
        /// 🔴 Red-proof: the live check dropped ⇒ the paused press steps Seq ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_InAPause_TheLeverSteps_ATriggerPressIsRefused_AndNotFiredAtResume()
        {
            using var r = new Rig();
            r.Run(0.1f, brain: false);
            r.Mode(RifleModes.Single); r.Frame(0f, brain: false);
            Assert.Equal(RifleModes.Single, r.Aim.Mode);   // the lever steps in a pause
            r.Press(RifleChannels.Trigger); r.Frame(0f, brain: false);
            Assert.Equal(0u, r.Aim.Seq);
            r.Run(0.2f, brain: false);                    // resumed: nothing fires
            Assert.Equal(0u, r.Aim.Seq);
            r.Mode(RifleModes.Auto); r.Hold(true); r.Frame(0f, brain: false);
            Assert.Equal(0, r.Aim.Held);
            r.Frame(brain: false);
            Assert.Equal(1, r.Aim.Held);
        }

        /// <summary>
        /// D-190 — STEADINESS is the bore line's own spread: a still look reads 0; a look that wanders ±10 mils reads several mils; a pause (dt 0) stands it still.
        /// 🔴 Red-proof: the estimate never updated ⇒ 0 for the wandering look ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_Steadiness_IsTheBoreLinesSpread_OverAboutASecond_AndStandsInAPause()
        {
            using var r = new Rig();
            r.Look(10f, 0f); r.Run(1f, brain: false);
            Assert.Equal(0f, r.Aim.Steadiness);
            for (int i = 0; i < 120; i++) { r.Look(10f + (i % 2 == 0 ? 0.56f : -0.56f), 0f); r.Frame(brain: false); }   // ±0.56° ≈ ±10 mil
            float wobble = r.Aim.Steadiness;
            Assert.InRange(wobble, 5f, 15f);
            for (int i = 0; i < 30; i++) { r.Look(30f, 5f); r.Frame(0f, brain: false); }   // paused: a big move changes nothing
            Assert.Equal(wobble, r.Aim.Steadiness);
        }

        /// <summary>
        /// ⭐⭐ D-186 / D-193 — ONE fire path: the man's brain fires HIS weapon when the device's press count moves — the order is a HUMAN shot (Operator 5), one round (Cap 1), aimed
        /// along the device's BORE LINE (its world pose); a held AUTO trigger keeps the order's trigger on; SAFE asks for nothing. 🔴 Red-proofs: the bore point replaced by the frame's
        /// crosshair ⇒ the point is off the line ⇒ red; Operator 1 instead of Human ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_TheMansBrain_FiresHisWeapon_AsAHumanShot_AlongTheBoreLine()
        {
            using var r = new Rig();
            r.Look(25f, 3f);
            r.Run(0.1f);
            Assert.True(RifleDevices.BorePoint(r.W, r.Device, out _));
            r.Press(RifleChannels.Trigger); r.Frame();                           // SAFE: refused, nothing asked
            Assert.Equal(0, r.Order.Trigger);

            r.Mode(RifleModes.Single); r.Frame();
            r.Press(RifleChannels.Trigger); r.Frame();
            var order = r.Order;
            Assert.Equal(AimAndFireParams.OperatorHuman, order.Operator);
            Assert.Equal(1, order.Trigger);
            Assert.Equal(1, order.Rounds);
            Assert.True(DevicePoses.TryWorld(r.W, r.Device, out var eye, out var rot));
            var bore = Vector3.Normalize(Vector3.Transform(Vector3.UnitX, rot));
            var toPoint = Vector3.Normalize(order.Point - eye);
            Assert.True(Vector3.Distance(bore, toPoint) < 1e-4f, $"along the bore line: {toPoint} vs {bore}");
            float yaw = MathF.Atan2(bore.Y, bore.X) * 180f / MathF.PI;
            Assert.InRange(yaw, 24.9f, 25.1f);

            r.Mode(RifleModes.Auto); r.Hold(true); r.Frame(); r.Frame();
            Assert.Equal(1, r.Order.Trigger);                                     // AUTO held: the trigger stays on
            Assert.Equal(AimAndFireParams.OperatorHuman, r.Order.Operator);
        }

        /// <summary>R-2084 — a steady tick of the device (a still look, and the wandering look) allocates nothing.</summary>
        [Fact]
        public void SDS7_ASteadyTick_AllocatesNothing()
        {
            using var r = new Rig();
            r.Mode(RifleModes.Single); r.Run(0.5f, brain: false);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) { r.Look(i % 2 == 0 ? 1f : -1f, 0f); r.Frame(brain: false); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}

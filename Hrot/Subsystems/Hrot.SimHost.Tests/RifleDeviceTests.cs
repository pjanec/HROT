using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Executors;
using Fdp.Toolkit.Malfunctions;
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
            /// <summary>⭐ CE-3511 — the M4A1 in his HANDS (seat 1) when the rig is an unarmed trainee body (<c>carried: true</c>); else Null (his own weapon).</summary>
            public readonly Entity Weapon;
            private readonly AimAndFireExecutor _task = new();
            public RifleBehavior.RifleParams P;
            public RifleBehavior.RifleWork Ws;
            public OperatorControlBehavior.ManualControlState Brain;
            public double Time;
            private readonly byte[] _presses = new byte[16];
            private readonly byte[] _switches = new byte[8];
            private ushort _held;
            private Quaternion _look = Quaternion.Identity;
            private long _frame;

            public Rig(int ammo = 30, bool carried = false, long weaponType = TkbEntityTypes.WeaponSystem_M4A1)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                var tkb = HrotEnvironment.CreateTkb();
                W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
                BrainPhase.Prepare(W);

                Man = W.CreateEntity();
                W.AddComponent(Man, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Man, new PersonCarrier());
                var ws = new WeaponState { Ammo = ammo, MaxAmmo = ammo, MagazineSize = 30, MagazineRounds = Math.Min(30, ammo), MuzzleVelocity = 900f };
                if (!carried) W.AddComponent(Man, ws);
                W.AddComponent(Man, new WeaponChannel());
                int deviceSeat = 3;
                if (carried)
                {
                    // ⭐ CE-3511 (training §22 RW-1 / RW-6) — the unarmed TRAINEE BODY (2017: his seats and stations, as the sim stamps them) with the M4A1 (625) in his HANDS
                    if (!W.IsComponentTypeRegistered<CarrierStations>()) W.RegisterComponent<CarrierStations>();
                    if (!W.IsComponentTypeRegistered<CarrierSeats>()) W.RegisterComponent<CarrierSeats>();
                    W.AddComponent(Man, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbTraineeBody });
                    new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(W, Man, tkb.GetByType(Hrot.Core.Tkb.UrbanCombatTkbCatalog.TkbTraineeBody)!);
                    Weapon = W.CreateEntity();
                    W.AddComponent(Weapon, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                    W.AddComponent(Weapon, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)weaponType });
                    W.AddComponent(Weapon, new Fdp.Toolkit.Combat.WeaponSystemParams { FireWhileCarried = 1 });
                    W.AddComponent(Weapon, new Fdp.Toolkit.Combat.Mountable { Portable = 1 });
                    W.AddComponent(Weapon, ws with { MuzzleVelocity = 800f });
                    W.AddComponent(Weapon, new IsEmbarkedTag { VehicleEntity = Man, Seat = 1 });
                    deviceSeat = 4;   // a kit seat (the hands hold the weapon)
                }

                Device = W.CreateEntity();
                W.AddComponent(Device, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Device, new DeviceInfo { DeviceType = TkbEntityTypes.Device_Rifle, Behavior = new FixedString64(BehaviorNames.DeviceRifle) });
                W.AddComponent(Device, new WeaponDeviceAim());   // as DeviceTkbTranslator creates a rifle device
                W.AddComponent(Device, new AimHistory());        // ⭐ B-3 — and its own ring of aim samples (DeviceTkbTranslator)
                // ⭐ CE-4644 — as the TKB creates the weapon device: its registry + request slot (from Gen.Malfunctions) and the type's catalogue (the real 649's list)
                if (!W.IsComponentTypeRegistered<Malfunctions>()) W.RegisterComponent<Malfunctions>();
                if (!W.IsComponentTypeRegistered<MalfunctionControl>()) W.RegisterComponent<MalfunctionControl>();
                if (!W.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) W.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
                W.AddComponent(Device, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Device_Rifle });
                W.AddComponent(Device, new Malfunctions { NextRowId = 1 });
                W.AddComponent(Device, default(MalfunctionControl));
                if (tkb.TryGetByType(TkbEntityTypes.Device_Rifle, out var rifleType) && rifleType!.GetDescriptor<MalfunctionsDto>() is { } listed)
                    MalfunctionCatalog.Of(W).Set(TkbEntityTypes.Device_Rifle, MalfunctionCatalog.Resolve(listed, true, "Rifle device"));
                W.AddComponent(Device, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
                W.AddComponent(Device, new IsEmbarkedTag { VehicleEntity = Man, Seat = (byte)deviceSeat });
                var seats = W.HasComponent<PassengerBuffer>(Man) ? W.GetComponentRO<PassengerBuffer>(Man) : new PassengerBuffer();
                seats.Passengers[deviceSeat] = Device;
                seats.Count = 1;
                if (carried) { seats.Passengers[1] = Weapon; seats.Count = 2; }
                if (W.HasComponent<PassengerBuffer>(Man)) W.SetComponent(Man, seats); else W.AddComponent(Man, seats);
                Input();
            }

            public ref readonly Malfunctions M => ref W.GetComponentRO<Malfunctions>(Device);
            private int _requests;
            /// <summary>⭐ CE-4644 — a request for <paramref name="kind"/> committed into the device's ring (the one path's last step), handled by its own step on the next frame.</summary>
            public void Request(string kind, MalfunctionOp op = MalfunctionOp.Start)
            {
                ref var c = ref W.GetComponentRW<MalfunctionControl>(Device);
                int seq = ++_requests;
                c.Ring[seq % MalfunctionControl.RingSize] = new MalfunctionRequest { Seq = seq, Kind = MalfunctionKinds.HashOf(kind), Op = op, Source = MalfunctionSource.Instructor, DurationSeconds = 0f, WithinSeconds = 0f };
                c.Seq = seq;
            }
            /// <summary>The device tick as production runs it: the generic step (the registry's requests) first, then the device's own logic.</summary>
            public void FrameWithStep(float dt = Dt, bool brain = false)
            {
                MalfunctionStep.Before(W, Device, Time + dt);
                Frame(dt, brain);
            }
            public int LiveStoppages { get { int n = 0; for (int i = 0; i < Malfunctions.Capacity; i++) if (M.Rows[i].Kind == WeaponMalfunctions.Stoppage && M.Rows[i].IsLive) n++; return n; } }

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

            /// <summary>⭐ CE-3511 — his WEAPON TASK once (the weapon phase): the executor that applies his brain's orders to the weapon it fires.</summary>
            public void WeaponTask() => _task.Execute(Man, ref W.GetComponentRW<WeaponChannel>(Man), W, Dt);

            public void Run(float seconds, float dt = Dt, bool brain = true) { for (int i = 0, n = (int)MathF.Round(seconds / (dt > 0f ? dt : Dt)); i < n; i++) Frame(dt, brain); }

            public void Dispose() => W.Dispose();
        }

        /// <summary>
        /// ⭐ B-3 (CE-4799; marksmanship §16 B3-4) — the rifle device's OWN ring of aim samples: 7 a second of SIM time (a paused frame, dt 0, takes none), 8 held, each the bore line's world direction from the device's own pose,
        /// 0 B per steady frame (R-2084); and the chain <c>AimedShotSystem</c> reads — weapon → controller (the man) → his rifle device — is the real one on the trainee body with the M4A1 in his hands.
        /// 🔴 Red-proof: the sample interval halved ⇒ the 7 Hz rail goes red.
        /// </summary>
        [Fact]
        public void B3_TheRifleDevice_KeepsItsAimHistory_SevenAtSecondOfSimTime_AndTheShotChainIsTheRealOne()
        {
            using var r = new Rig(ammo: 90, carried: true);
            Assert.Equal(r.Man, WeaponSystems.ControllerOf(r.W, r.Weapon));       // the man who controls the carried weapon …
            Assert.Equal(r.Device, RifleDevices.Of(r.W, r.Man));                   // … and his rifle device: the owner of the ring
            r.Look(30f, 0f);
            r.Run(2f);
            ref readonly var h = ref r.W.GetComponentRO<AimHistory>(r.Device);
            Assert.Equal(AimHistory.Capacity, (int)h.Count);
            var newest = h.Back(0); var older = h.Back(1);
            Assert.InRange(newest.T - older.T, AimHistory.IntervalSeconds - 1e-6, AimHistory.IntervalSeconds + Dt + 1e-6);   // 7 Hz on sim time (a 60 Hz frame's quantisation)
            Assert.InRange(MathF.Atan2(newest.Dir.Y, newest.Dir.X) * 180f / MathF.PI, 29.5f, 30.5f);                       // the look, from the device's own pose
            byte count = h.Count; double lastT = h.LastT;
            r.Run(0.5f, dt: 0f, brain: false);                                                                              // paused: sim time stands still ⇒ no sample
            Assert.Equal(lastT, r.W.GetComponentRO<AimHistory>(r.Device).LastT);
            Assert.Equal(count, r.W.GetComponentRO<AimHistory>(r.Device).Count);
            r.Run(0.5f, brain: false);
            long before = GC.GetAllocatedBytesForCurrentThread();
            r.Run(1f, brain: false);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(r.W.GetComponentRO<AimHistory>(r.Device).LastT > lastT);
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
            // ⭐ CE-4644 (weapons malfunctions WS-4) — the CHARGE button after MAG: the channel the behaviour reads, hotkey X (free in this type: Y MODE, R MAG), and the type's list of kinds
            Assert.True(DeviceInputEncoder.Encode(dto, "CHARGE", out kind, out index));
            Assert.Equal((DeviceElementKind.Button, RifleChannels.Charge), (kind, index));
            Assert.Equal(2, RifleChannels.Count);
            Assert.Equal("X", Assert.Single(dto.Elements, e => e.Name == "CHARGE").Hotkey);
            Assert.Equal(new[] { "TRIGGER", "MODE", "MAG", "CHARGE" }, dto.Elements.Select(e => e.Name).ToArray());
            var keys = dto.Elements.Select(e => e.Hotkey).Where(h => !string.IsNullOrEmpty(h)).ToArray();
            Assert.Equal(keys.Length, keys.Distinct().Count());                          // no two elements share a key
            var listed = Assert.Single(t.GetDescriptor<MalfunctionsDto>()!.Kinds);
            Assert.Equal(("weapon.stoppage", "Cleared", 5f), (listed.Kind, listed.Expected, listed.WithinSeconds));
        }

        /// <summary>
        /// ⭐⭐ CE-4644 (weapons malfunctions WS-1 / WS-2, R-2152) — a STOPPAGE is a kind of the weapon DEVICE: ① while one is Active a TRIGGER press is REFUSED (counted in <c>Refused</c>, <c>Seq</c> not
        /// stepped, so the man's brain is asked for no round) and an AUTO held trigger marks nothing (<c>Held</c> 0); ② a CHARGE press ends the row <see cref="MalfunctionExit.Cleared"/> and the next TRIGGER
        /// press steps <c>Seq</c> again; ③ a request for a kind the type does not list (<c>device.power-loss</c> — 649 lists only <c>weapon.stoppage</c>) is refused and makes no row; ⛔ the weapon is untouched.
        /// 🔴 Red-proof (compile): the <c>|| stopped</c> dropped from the refusal ⇒ the jammed press steps Seq ⇒ red.
        /// </summary>
        [Fact]
        public void WS_AStoppage_RefusesTheTrigger_TheChargeClearsIt_AndATypeRefusesAKindItDoesNotList()
        {
            using var r = new Rig(ammo: 90);
            r.Mode(RifleModes.Single); r.Frame(brain: false);
            r.Press(RifleChannels.Trigger); r.Frame(brain: false);
            Assert.Equal((1u, 0u), (r.Aim.Seq, r.St.Refused));                           // a healthy rifle fires
            Assert.Equal(0, r.LiveStoppages);

            r.Request("device.power-loss"); r.FrameWithStep();                           // ③ not in 649's list ⇒ refused, no row
            Assert.Equal(0, r.M.Count);
            r.Request("weapon.stoppage"); r.FrameWithStep();                             // listed ⇒ applied
            Assert.Equal(1, r.LiveStoppages);
            var row = r.M.Rows[0];
            Assert.Equal((MalfunctionState.Active, MalfunctionSource.Instructor, MalfunctionExit.Cleared, 5f), (row.State, row.Source, row.Expected, row.WithinSeconds));   // the type's standard

            r.Press(RifleChannels.Trigger); r.Press(RifleChannels.Trigger); r.Frame(brain: false);
            Assert.Equal((1u, 2u), (r.Aim.Seq, r.St.Refused));                           // ① two presses refused, Seq stands
            r.Mode(RifleModes.Auto); r.Hold(true); r.Run(0.2f, brain: false);
            Assert.Equal(0, r.Aim.Held);                                                 // ① AUTO held fires nothing while jammed
            Assert.Equal(1u, r.Aim.Seq);

            r.Hold(false); r.Press(RifleChannels.Charge); r.Frame(brain: false);          // ② the drill
            Assert.Equal(0, r.LiveStoppages);
            Assert.Equal((MalfunctionState.Ended, MalfunctionExit.Cleared, (byte)0), (r.M.Rows[0].State, r.M.Rows[0].EndedBy, r.M.Rows[0].Mistakes));
            r.Press(RifleChannels.Trigger); r.Frame(brain: false);
            Assert.Equal(2u, r.Aim.Seq);                                                 // ② the next press fires again
            r.Hold(true); r.Frame(brain: false);
            Assert.Equal(1, r.Aim.Held);

            r.Press(RifleChannels.Charge); r.Frame(brain: false);                         // a CHARGE with nothing stopped does nothing
            Assert.Equal(2u, r.Aim.Seq);
        }

        /// <summary>
        /// ⭐⭐ CE-4644 (WS-3 / WS-7, R-2153) — the NATURAL draw: with <c>StoppageChance</c> 1 the device starts a stoppage on ITSELF right after the first round it lets through (<c>Source</c> Natural, the type's
        /// standard); with 0 / absent never (200 rounds); the same seed gives the same round (two worlds, one chance); a chance outside 0…1 is refused by the validator; a type that does not list the kind draws no row.
        /// 🔴 Red-proof (compile): the draw's comparison flipped (<c>&gt;</c> for <c>&lt;</c>) ⇒ chance 1 never jams ⇒ red.
        /// </summary>
        [Fact]
        public void WS_TheNaturalDraw_AChanceOfOneJamsAfterTheFirstRound_ZeroNever_TheSameSeedTheSameRound()
        {
            using (var r = new Rig(ammo: 90))
            {
                r.P.StoppageChance = 1f;
                r.Mode(RifleModes.Single); r.Frame(brain: false);
                Assert.Equal(0, r.LiveStoppages);
                r.Press(RifleChannels.Trigger); r.Frame(brain: false);
                Assert.Equal(1u, r.St.Shots);                                            // exactly one round before it
                Assert.Equal(1, r.LiveStoppages);
                Assert.Equal((MalfunctionSource.Natural, MalfunctionExit.Cleared, 5f), (r.M.Rows[0].Source, r.M.Rows[0].Expected, r.M.Rows[0].WithinSeconds));
                r.Press(RifleChannels.Trigger); r.Frame(brain: false);
                Assert.Equal((1u, 1u), (r.St.Shots, r.St.Refused));                      // the second press is refused
                r.Press(RifleChannels.Charge); r.Frame(brain: false);
                Assert.Equal(0, r.LiveStoppages);
                Assert.Equal(MalfunctionExit.Cleared, r.M.Rows[0].EndedBy);
            }
            using (var r = new Rig(ammo: 900))
            {
                r.Mode(RifleModes.Single); r.Frame(brain: false);                        // StoppageChance 0 (absent)
                for (int i = 0; i < 200; i++) { r.Press(RifleChannels.Trigger); r.Frame(brain: false); }
                Assert.Equal((200u, 0), (r.St.Shots, (int)r.M.Count));
            }
            uint First(float chance)
            {
                using var r = new Rig(ammo: 900);
                r.P.StoppageChance = chance;
                r.Mode(RifleModes.Single); r.Frame(brain: false);
                for (int i = 0; i < 400 && r.LiveStoppages == 0; i++) { r.Press(RifleChannels.Trigger); r.Frame(brain: false); }
                return r.St.Shots;
            }
            uint a = First(0.1f), b = First(0.1f);
            Assert.Equal(a, b);                                                           // the same seed, the same round
            Assert.InRange(a, 1u, 399u);                                                  // and it does come (a 10 % chance per round)

            Assert.Empty(RifleBehavior.Validate("{\"stoppageChance\": 0.25}"));
            Assert.Single(RifleBehavior.Validate("{\"stoppageChance\": 1.5}"));
            Assert.Single(RifleBehavior.Validate("{\"stoppageChance\": -0.1}"));
            var dto = System.Text.Json.JsonSerializer.Deserialize<RifleParamsJsonDto>("{\"stoppageChance\": 0.25}", BehaviorParams.JsonOptions);
            var block = default(RifleBehavior.RifleBlackboard);
            using (var w = new EntityRepository()) RifleBehavior.Resolve(in dto, ref block, w, default);
            Assert.Equal(0.25f, block.Params.StoppageChance);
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
            Assert.Equal(before.ReloadSecondsRemaining, r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining);   // ⭐ CE-3511 (RW-7) — the brain only ORDERS it …
            Assert.Equal(1u, r.W.GetComponentRO<OperatorWeaponOrders>(r.Man).ReloadSeq);
            r.WeaponTask();                                                                                           // … his weapon task applies it
            Assert.True(r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining > 0f, "his weapon task started the reload");
            r.W.GetComponentRW<WeaponState>(r.Man).ReloadSecondsRemaining = 0f;   // the dispatcher's Magazine.Tick fills it; here by hand
            r.W.GetComponentRW<WeaponState>(r.Man).MagazineRounds = 30;
            r.Run(0.2f); r.WeaponTask();
            Assert.Equal(0f, r.W.GetComponentRO<WeaponState>(r.Man).ReloadSecondsRemaining);   // one insertion, one reload
        }

        /// <summary>
        /// ⭐⭐ CE-3511 (training §22 RW-6 / RW-7, §22.6 R-2 / R-3) — an UNARMED trainee body with an M4A1 in his HANDS: ① his PRIMARY is that weapon (the brain resolves mount 0 by
        /// the executor's rule), so a trigger press is fired — a human shot along the bore line; ② the zero is the M4A1's (5.56 ball G7 0.151 at 800 m/s — the man has no mount)
        /// and lifts with the replica's SIGHT HEIGHT (6.5 cm ⇒ ≈ 0.65 mrad more at a 100 m zero); ③ MAG out → in RELOADS THE CARRIED WEAPON through his weapon task — ⛔ the
        /// brain writes only its order on himself; ④ an F press is ordered and applied the same way.
        /// 🔴 Mutations: ① the rifle branch gated on <c>platform == self</c> again ⇒ no shot ⇒ red; ③ the executor's ApplyOrders dropped ⇒ no reload ⇒ red.
        /// </summary>
        [Fact]
        public void RWS2_AnUnarmedMan_TheDeviceFiresTheWeaponInHisHands_ZeroedWithTheSightHeight_AndHisWeaponTaskReloadsIt()
        {
            using var r = new Rig(ammo: 90, carried: true);
            Assert.False(r.W.HasComponent<WeaponState>(r.Man));   // no weapon of his own
            Assert.Equal(WeaponSystems.ControlledMountBase, WeaponSystems.PrimaryMount(r.W, r.Man, out var primary));
            Assert.Equal(r.Weapon, primary);

            // ② the zero: the WEAPON's mount, lifted by the sight height
            float flat = RifleDevices.ZeroAngle(r.W, r.Weapon, 0, r.Device);
            Assert.True(flat > 0f, "the M4A1's round states G7 ⇒ a zero");
            Assert.Equal(0f, RifleDevices.ZeroAngle(r.W, r.Man, 0, r.Device));   // the man himself has no mount
            r.P.SightHeightM = 0.065f;
            r.Run(0.1f);
            Assert.Equal(0.065f, r.Aim.SightHeightM);
            float sighted = RifleDevices.ZeroAngle(r.W, r.Weapon, 0, r.Device);
            Assert.InRange((sighted - flat) * 1000f, 0.55f, 0.75f);   // ≈ 0.65 mrad (h / zero range)

            // ① a press on SINGLE is fired: a human shot, raised by the zero along the bore
            r.Mode(RifleModes.Single); r.Frame();
            r.Press(RifleChannels.Trigger); r.Frame();
            var order = r.Order;
            Assert.Equal((AimAndFireParams.OperatorHuman, (byte)1, 1), (order.Operator, order.Trigger, order.Rounds));
            Assert.True(DevicePoses.TryWorld(r.W, r.Device, out var eye, out _));
            var to = Vector3.Normalize(order.Point - eye);
            Assert.InRange(MathF.Asin(to.Z) * 1000f, sighted * 1000f - 0.05f, sighted * 1000f + 0.05f);   // pitched up by the zero (the look is level)

            // ③ the magazine out → in: the CARRIED weapon reloads, through his weapon task
            r.W.GetComponentRW<WeaponState>(r.Weapon).MagazineRounds = 7;
            r.W.GetComponentRW<WeaponState>(r.Weapon).ReloadSeconds = 2f;
            r.Mag(true); r.Frame();
            r.Mag(false); r.Frame();
            Assert.Equal(0f, r.W.GetComponentRO<WeaponState>(r.Weapon).ReloadSecondsRemaining);   // the brain wrote no weapon
            r.WeaponTask();
            Assert.True(r.W.GetComponentRO<WeaponState>(r.Weapon).ReloadSecondsRemaining > 0f, "the weapon in his hands reloads");
            var orders = r.W.GetComponentRO<OperatorWeaponOrders>(r.Man);
            Assert.Equal((1u, 1u), (orders.ReloadSeq, orders.AppliedReloadSeq));

            // ④ an F press: ordered by the brain, applied by the weapon task (one step)
            OperatorControlBehavior.OperateWeaponWith(r.W, r.Man, ref r.Brain, 0u, new OperatorInput { Mount = 0, AmmoSeq = 1 });
            Assert.Equal((1u, 0u), (r.W.GetComponentRO<OperatorWeaponOrders>(r.Man).AmmoSteps, r.W.GetComponentRO<OperatorWeaponOrders>(r.Man).AppliedAmmoSteps));
            r.WeaponTask();
            Assert.Equal(1u, r.W.GetComponentRO<OperatorWeaponOrders>(r.Man).AppliedAmmoSteps);
        }

        /// <summary>
        /// ⭐ CE-3512 (training §22 RW-8, R-7) — the device refuses a lever position its weapon lacks: with <c>FireModes = Safe | Semi</c> (a weapon with no auto), AUTO reads SAFE — a press is
        /// REFUSED (<c>Refused</c> counts it, <c>Seq</c> stays), the held trigger marks nothing, and <see cref="WeaponDeviceAim.Mode"/> publishes SAFE while <c>RifleState.Mode</c> keeps the lever (AUTO);
        /// SINGLE lets a press through. And the BRAIN clamps again: the Glock 17 (626, Semi only) is never HELD on an AUTO the device (params: every mode) reported.
        /// 🔴 Mutations: ① the effective mode not applied (Mode = st.Mode, Held on the lever) ⇒ red; ② the brain's AUTO check dropped from `held` ⇒ the Glock's order holds the trigger ⇒ red.
        /// </summary>
        [Fact]
        public void RW8_AModeTheWeaponLacks_ReadsSafe_OnTheDevice_AndTheBrainClampsAgain()
        {
            using (var r = new Rig(ammo: 90, carried: true))
            {
                r.P.FireModes = 1 | 2;   // Safe | Semi: no auto
                r.Mode(RifleModes.Auto); r.Hold(true); r.Frame();
                r.Press(RifleChannels.Trigger); r.Frame();
                Assert.Equal((0u, 1u), (r.St.Shots, r.St.Refused));
                Assert.Equal((RifleModes.Auto, RifleModes.Safe, (byte)0), (r.St.Mode, r.Aim.Mode, r.Aim.Held));   // the lever stays; the device reads SAFE
                r.Mode(RifleModes.Single); r.Frame();
                r.Press(RifleChannels.Trigger); r.Frame();
                Assert.Equal((1u, RifleModes.Single), (r.St.Shots, r.Aim.Mode));
                Assert.Equal((byte)0, RifleBehavior.EffectiveMode(RifleModes.Auto, 1 | 2));
                Assert.Equal(RifleModes.Auto, RifleBehavior.EffectiveMode(RifleModes.Auto, 0));   // 0 = every mode
            }
            using (var g = new Rig(ammo: 90, carried: true, weaponType: TkbEntityTypes.WeaponSystem_Glock17))
            {
                Assert.Equal(Fdp.Toolkit.Tkb.Domain.FireModes.FireSemi, Fdp.Toolkit.Combat.CombatTkb.MountOf(g.W, g.Weapon, 0)!.FireModes);
                g.Mode(RifleModes.Auto); g.Hold(true); g.Frame(); g.Frame();   // the device's params say every mode (0): the weapon's own mount clamps
                Assert.Equal((RifleModes.Auto, (byte)1), (g.Aim.Mode, g.Aim.Held));   // the device holds the trigger on AUTO ...
                Assert.Equal((byte)0, g.Order.Trigger);                               // ... the brain: a Semi-only weapon is never HELD
            }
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

        /// <summary>
        /// ⭐ CE-3511 (training §22 RW-6; measured on dv-rifle-window: its one round went StoppedByTerrain once the carried M4A1 fired it) — a round fired by a weapon a
        /// man CARRIES leaves from HIS EYE (where he shoulders it), never from the weapon entity's own position (his feet: a carried item stands where its bearer stands).
        /// 🔴 Red-proof: run against the code before the fix ⇒ the origin is at his feet ⇒ red.
        /// </summary>
        [Fact]
        public void RWS2_ARoundFromTheWeaponInHisHands_LeavesFromHisEye_NotFromHisFeet()
        {
            using var r = new Rig(carried: true);
            var eye = ShotOrigin.Eye(r.W, r.Weapon, out var body);
            Assert.Equal(r.Man, body);   // the carried weapon's body is its bearer
            var origin = ShotOrigin.From(r.W, r.Weapon, 0, eye, eye + new Vector3(300f, 0f, 0f), out _);
            Assert.True(origin.Z > 1.0f, $"the round leaves from his eye ({eye}), not from {origin}");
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

        /// <summary>⭐ CE-4644 (R-2084) — a tick with the stoppage machinery live allocates nothing: a stoppage Active with a press refused every frame, and a healthy rifle drawing its natural chance
        /// (a tiny one, so no row starts) on every let-through round.</summary>
        [Fact]
        public void WS_TheStoppageTick_AllocatesNothing_JammedAndDrawing()
        {
            using var r = new Rig(ammo: 90000);
            r.Mode(RifleModes.Single); r.Run(0.5f, brain: false);
            r.P.StoppageChance = 1e-9f;
            for (int i = 0; i < 30; i++) { r.Press(RifleChannels.Trigger); r.Frame(brain: false); }   // warm: the draw's first call
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) { r.Press(RifleChannels.Trigger); r.Frame(brain: false); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);                         // drawing every round
            r.P.StoppageChance = 0f;
            r.Request("weapon.stoppage"); r.FrameWithStep();
            Assert.Equal(1, r.LiveStoppages);
            for (int i = 0; i < 30; i++) { r.Press(RifleChannels.Trigger); r.Frame(brain: false); }
            before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) { r.Press(RifleChannels.Trigger); r.Press(RifleChannels.Trigger); r.Frame(brain: false); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);                         // jammed, refusing every press
            Assert.Equal(1, r.LiveStoppages);
        }
    }
}

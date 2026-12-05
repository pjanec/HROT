using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Devices.FireControlUnit;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.Player.Tests.Gizmos
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-152 / D-154 / D-157, sec 3.13g D-181, mockup <c>mockups/devices-hud-control.svg</c> panels 20, 21, 23) - the CONTROL UNIT's
    /// HUD projector through the production path (<see cref="StatelessGizmoRegistry"/> + <see cref="StatelessGizmoSystem"/>): the two profiles of the one behaviour each have their own HUD and never both;
    /// per mockup panel - OFF, TEST, STANDBY, ARMED slewing (20), ARMED on the line, FIRING on AUTO (21), PAUSED (23), a launcher - the texts, colours and anchors; the six chips and the two switches through
    /// <see cref="HudPanel"/> (one PanelButton each, the element's kind and index, their states); the GUN marker against the cross; 0 B per steady frame; every number invariant under cs-CZ.
    /// Red-proof (compiles): <c>StateOf</c>'s FIRE arm made always Normal => <see cref="SDS4c_Panel23_Paused_TheLampOff_FireGreyed_TheLayHeldTag_AndModeSteppableInPause"/> fails.
    /// </summary>
    public sealed class ControlUnitHudGizmoTests : IDisposable
    {
        private const int NetId = 4747;
        private const float K = ControlUnitHudGizmo.K;
        private const float Deg = MathF.PI / 180f;
        private readonly EntityRepository _w = new();
        private readonly DebugPrimitiveBuffer _buf = new(8192), _sightBuf = new(8192);
        private readonly StatelessGizmoSystem _sys, _sight;
        private readonly Entity _d, _gun;

        public ControlUnitHudGizmoTests()
        {
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<DeviceInfo>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<FireControl>();
            _w.RegisterComponent<GuidedFlight>();
            BlueprintTierTable.RegisterAll(_w);
            _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 });
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());   // the real type 645: labels, key boxes
            var attr = typeof(ControlUnitHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            var registry = new StatelessGizmoRegistry();
            registry.Register(new ControlUnitHudGizmo(), attr.RequiredComponents);
            _sys = new StatelessGizmoSystem(registry, _buf);
            var sightAttr = typeof(FireControlUnitHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            var sightRegistry = new StatelessGizmoRegistry();
            sightRegistry.Register(new FireControlUnitHudGizmo(), sightAttr.RequiredComponents);
            _sight = new StatelessGizmoSystem(sightRegistry, _sightBuf);

            _gun = _w.CreateEntity();
            _w.AddComponent(_gun, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.WeaponSystem_RwsMg });
            _d = _w.CreateEntity();
            _w.AddComponent(_d, new BehaviorState());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.AddComponent(_d, new DeviceInfo { DeviceType = TkbEntityTypes.Device_RwsConsole, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            _w.AddComponent(_d, new NetworkIdentity { Value = NetId });
            _w.AddComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            _w.AddComponent(_d, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(_d, new FireControl());
            _w.AddComponent(_d, new GuidedFlight());
        }

        public void Dispose() => _w.Dispose();

        /// <summary>The unit's memory as the console tick leaves it: the barrel 1 degree clockwise of the commanded line (so the gun marker is right of the cross).</summary>
        private FireControlUnitState State(FireControlPhase phase, byte mode = 1, int ammo = 187, byte ready = 0, byte onTarget = 0, byte trigger = 0, float testLeft = 0f, byte profile = 2)
        {
            float az = (90f - 47f) * Deg;   // compass 047
            var st = new FireControlUnitState
            {
                Profile = profile, Phase = phase, FireMode = mode, Missiles = ammo, MaxRounds = 200, Ready = ready, OnTarget = onTarget, Trigger = trigger, TestLeft = testLeft, Weapon = _gun, Connected = 1,
                AimKnown = 1, LayInit = 1, AimAz = az, AimEl = 2.5f * Deg, LayAz = az + 1f * Deg, LayEl = 2.5f * Deg, Zoom = 0,
            };
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            return st;
        }

        private static DebugPrimitive[] RunOf(StatelessGizmoSystem sys, DebugPrimitiveBuffer buf, EntityRepository w)
        {
            buf.EndFrame(0f);
            sys.Execute(w, 0f);
            var frame = buf.GetFrame();
            for (int i = 0; i < frame.Length; i++)
                if (HudScopes.IsScope(in frame[i]))
                {
                    Assert.Equal(NetId, frame[i].HudScopeSource);
                    return frame.Slice(i + 1, frame[i].HudScopeCount).ToArray();
                }
            Assert.Equal(0, frame.Length);
            return Array.Empty<DebugPrimitive>();
        }

        private DebugPrimitive[] Frame() => RunOf(_sys, _buf, _w);

        private static List<string> Texts(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToList();

        private static DebugPrimitive TextOf(DebugPrimitive[] run, string text)
        {
            foreach (var p in run) if (p.Shape == DebugPrimitiveShape.Text && p.TextContent.ToString() == text) return p;
            throw new Xunit.Sdk.XunitException($"no text '{text}' in the HUD run: [{string.Join(" | ", Texts(run))}]");
        }

        private static DebugPrimitive[] Buttons(DebugPrimitive[] run) => run.Where(p => PanelButtons.Is(p)).ToArray();
        private static DebugPrimitive Chip(DebugPrimitive[] run, int element) => Buttons(run).Single(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button && b.PanelElement == element);
        private static DebugPrimitive Switch(DebugPrimitive[] run, int element) => Buttons(run).Single(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch && b.PanelElement == element);

        private void Paused(bool paused) => _w.SetSingleton(new GlobalTime { DeltaTime = paused ? 0f : 1f / 60f, TotalTime = 100 });

        [Fact]
        public void SDS4c_TheRule_IsDeviceInfoAndPossessedBy_AHudOnTheDeviceHudLayer()
        {
            var attr = typeof(ControlUnitHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            Assert.Equal(new[] { typeof(DeviceInfo), typeof(PossessedBy) }, attr.RequiredComponents);
            Assert.True(attr.Hud);
            State(FireControlPhase.Standby);
            var run = Frame();
            Assert.NotEmpty(run);
            foreach (var p in run)
            {
                Assert.Equal(DebugTraceLayers.DeviceHud, p.DebugLayer);
                Assert.Equal(CoordinateSpace.ViewCanvas, p.Space);
            }
        }

        /// <summary>D-172 - ONE behaviour, two profiles, two HUDs: the control unit's HUD draws only the CONTROL-UNIT profile, the sight unit's only the mounted one (and a unit that has not ticked yet); an
        /// un-operated device or a node without the brain's authority draws nothing.</summary>
        [Fact]
        public void SDS4c_TheTwoProfiles_EachHaveTheirOwnHud_NeverBoth_AndAnUnOperatedDeviceDrawsNothing()
        {
            State(FireControlPhase.Standby, profile: 2);
            Assert.NotEmpty(Frame());
            Assert.Empty(RunOf(_sight, _sightBuf, _w));
            State(FireControlPhase.Standby, profile: 1);
            Assert.Empty(Frame());
            Assert.NotEmpty(RunOf(_sight, _sightBuf, _w));
            State(FireControlPhase.Standby, profile: 0);
            Assert.Empty(Frame());
            Assert.NotEmpty(RunOf(_sight, _sightBuf, _w));

            State(FireControlPhase.Standby, profile: 2);
            _w.SetAuthority<BehaviorState>(_d, false);
            Assert.Empty(Frame());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.RemoveComponent<PossessedBy>(_d);
            Assert.Empty(Frame());
            Assert.Equal(0, _sys.HudRunsDrawn);
        }

        /// <summary>The unit while OFF / in TEST / in STANDBY: the field dimmed (OFF, TEST), no reticle; "CONSOLE OFF", "SELF-TEST" with its bar and seconds, "ARM TO FIRE" or "NO AMMO"; only POWER (and ZOOM
        /// once on) pressable.</summary>
        [Fact]
        public void SDS4c_OffTestStandby_TheDimmedField_TheMessage_AndOnlyWhatActsIsPressable()
        {
            State(FireControlPhase.Off);
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "OFF").Color);
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "CONSOLE OFF").Color);
            Assert.Contains("press POWER to switch on", Texts(run));
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Power).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Arm).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Zoom).PanelState);
            Assert.DoesNotContain("GUN", Texts(run));   // no marker while off

            State(FireControlPhase.Test, testLeft: 1.4f);
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "TEST").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "SELF-TEST").Color);
            Assert.Contains("1.4 s", Texts(run));
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(FireControlUnitHudGizmo.Warn));   // the bar

            State(FireControlPhase.Standby);
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Blue, TextOf(run, "STANDBY").Color);
            Assert.Equal(FireControlUnitHudGizmo.Blue, TextOf(run, "ARM TO FIRE").Color);
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Arm).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Select).PanelState);   // one weapon
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Zoom).PanelState);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Line && p.Color.Equals(FireControlUnitHudGizmo.White));   // the reticle

            State(FireControlPhase.Standby, ammo: 0);
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "NO AMMO").Color);
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Arm).PanelState);   // ARM needs a round
        }

        /// <summary>Panel 20 - ARMED on BURST, the gun still slewing: the ARMED chip, the weapon's lines (name, AMMO, AZ / EL of the ACTUAL aim), RANGE, the MODE switch with BURST set and its key, the RNG switch,
        /// the lamp SLEWING (amber), ZOOM 4x, "GUN SLEWING", the six chips, and the GUN marker right of the cross (the barrel is clockwise of the command).</summary>
        [Fact]
        public void SDS4c_Panel20_ArmedSlewing_TheWeaponsLines_TheSwitches_TheLamp_AndTheGunMarkerAgainstTheCross()
        {
            State(FireControlPhase.Armed, mode: 1, ready: 1, onTarget: 0);
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Title, TextOf(run, "RWS CONSOLE").Color);
            Assert.Equal(FireControlUnitHudGizmo.Good, TextOf(run, "ARMED").Color);
            Assert.Contains("RWS 7.62 MM MG", Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.White, TextOf(run, "187").Color);
            Assert.Contains("AZ 047  EL +2.5", Texts(run));
            Assert.Contains("--", Texts(run));   // no return yet
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "SLEWING").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "GUN SLEWING").Color);
            Assert.Contains("gun turning onto the cross", Texts(run));
            Assert.Contains("4x", Texts(run));
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Sphere && p.FillColor.Equals(FireControlUnitHudGizmo.Warn));   // the lamp lit, amber

            var mode = Switch(run, ControlUnitChannels.ModeSwitch);
            Assert.Equal(PanelButtonState.Normal, mode.PanelState);
            Assert.Equal(new[] { "SINGLE", "BURST", "AUTO" }, new[] { "SINGLE", "BURST", "AUTO" }.Where(n => Texts(run).Contains(n)).ToArray());
            Assert.True(TextOf(run, "BURST").TextX > TextOf(run, "SINGLE").TextX && TextOf(run, "AUTO").TextX > TextOf(run, "BURST").TextX, "the positions side by side");
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(HudPanel.LitFill) && Math.Abs(p.BoxCenterX - TextOf(run, "BURST").TextX) < 4f * K);   // the set one lit
            Assert.Equal(ControlUnitHudGizmo.ModeY * K, mode.PanelY, 1);
            Assert.Contains("G", Texts(run));   // MODE's key box
            var rng = Switch(run, ControlUnitChannels.RngSwitch);
            Assert.Equal(PanelButtonState.Normal, rng.PanelState);
            Assert.Equal(ControlUnitHudGizmo.RngY * K, rng.PanelY, 1);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(HudPanel.LitFill) && Math.Abs(p.BoxCenterX - run.First(t => t.Shape == DebugPrimitiveShape.Text && t.TextContent.ToString() == "AUTO" && t.TextY > ControlUnitHudGizmo.RngY * K).TextX) < 4f * K && p.BoxCenterY > ControlUnitHudGizmo.RngY * K);   // RNG on AUTO — ⚠ the RNG switch's AUTO (the MODE switch has one too: the first AUTO is MODE's; this passed by a lit chip that happened to sit under it, measured 2026-11-30)

            Assert.Equal(PanelButtonState.Lit, Chip(run, ControlUnitChannels.Power).PanelState);
            Assert.Equal(PanelButtonState.Lit, Chip(run, ControlUnitChannels.Arm).PanelState);
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Fire).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.View).PanelState);   // a gun has no flight
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Select).PanelState);   // one weapon

            // the marker: 1 degree clockwise of the command, at the 4x field (12.5 degrees over the frame's height) - right of the cross, level
            var gun = TextOf(run, "GUN");
            float fov = DeviceOptics.FovDegrees(FireControlUnitConsole.Magnification(0));
            float expectedDx = 1f * ControlUnitHudGizmo.MockupHeight / fov;
            Assert.Equal((ControlUnitHudGizmo.MockupWidth / 2f + expectedDx + 13f) * K, gun.TextX, 1);
            Assert.Equal((ControlUnitHudGizmo.MockupHeight / 2f + 15f) * K, gun.TextY, 1);
        }

        /// <summary>Panel 20 once the gun is on the line: the lamp READY (green), "READY TO FIRE" gold with the mode's hint; the GUN marker on the cross.</summary>
        [Fact]
        public void SDS4c_ArmedOnTheLine_TheReadyLamp_AndTheModesHint()
        {
            var st = State(FireControlPhase.Armed, mode: 0, ready: 1, onTarget: 1);
            st.LayAz = st.AimAz;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Good, TextOf(run, "READY").Color);
            Assert.Equal(FireControlUnitHudGizmo.Gold, TextOf(run, "READY TO FIRE").Color);
            Assert.Contains("one round per FIRE press", Texts(run));
            Assert.Equal((ControlUnitHudGizmo.MockupWidth / 2f + 13f) * K, TextOf(run, "GUN").TextX, 1);
            st.FireMode = 1; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            Assert.Contains("one burst per FIRE press", Texts(Frame()));
            st.FireMode = 2; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            Assert.Contains("FIRE held fires, release stops", Texts(Frame()));
        }

        /// <summary>Panel 21 - AUTO, FIRE held: the lamp FIRING (red), the FIRE chip set, the message "FIRING" with "AUTO: FIRE held, release stops", AMMO amber below a quarter of the load.</summary>
        [Fact]
        public void SDS4c_Panel21_AutoFiring_TheRedLamp_TheFireChipSet_AndTheAmmoAmberBelowAQuarter()
        {
            State(FireControlPhase.Armed, mode: 2, ammo: 142, ready: 1, onTarget: 1, trigger: 1);
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Bad, TextOf(run, "FIRING").Color);
            Assert.Contains("AUTO: FIRE held, release stops", Texts(run));
            Assert.Equal(PanelButtonState.Lit, Chip(run, ControlUnitChannels.Fire).PanelState);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Sphere && p.FillColor.Equals(FireControlUnitHudGizmo.Bad));
            State(FireControlPhase.Armed, mode: 2, ammo: 50, ready: 1, onTarget: 1, trigger: 1);   // a quarter of the 200-round load
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "50").Color);
            State(FireControlPhase.Armed, mode: 2, ammo: 51, ready: 1, onTarget: 1, trigger: 1);
            Assert.Equal(FireControlUnitHudGizmo.White, TextOf(Frame(), "51").Color);
        }

        /// <summary>Panel 23 - PAUSED: the lamp off, FIRE greyed, "FIRE HELD IN PAUSE" with the acts that still work, the GUN marker tagged LAY HELD, MODE steppable (its note "set in pause") - the unit's
        /// own state, drawn as it is.
        /// Red-proof (compiles): <c>StateOf</c>'s FIRE arm made always Normal => the greyed FIRE fails.</summary>
        [Fact]
        public void SDS4c_Panel23_Paused_TheLampOff_FireGreyed_TheLayHeldTag_AndModeSteppableInPause()
        {
            State(FireControlPhase.Armed, mode: 1, ready: 0, onTarget: 1);   // the unit publishes READY off on a paused frame
            Paused(true);
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "READY").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "FIRE HELD IN PAUSE").Color);
            Assert.Contains("MODE / RNG / ZOOM still act", Texts(run));
            Assert.Equal(PanelButtonState.Disabled, Chip(run, ControlUnitChannels.Fire).PanelState);
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Zoom).PanelState);
            Assert.Equal(PanelButtonState.Normal, Switch(run, ControlUnitChannels.ModeSwitch).PanelState);
            Assert.Contains("LAY HELD", Texts(run));
            Assert.Contains("set in pause", Texts(run));
            Assert.DoesNotContain(run, p => p.Shape == DebugPrimitiveShape.Sphere && p.FillColor.Equals(FireControlUnitHudGizmo.Good));
            Paused(false);
            run = Frame();
            Assert.DoesNotContain("LAY HELD", Texts(run));
            Assert.DoesNotContain("set in pause", Texts(run));
        }

        /// <summary>A launcher offers SINGLE only (D-157): the MODE switch is greyed and refused; the RNG switch stays.</summary>
        [Fact]
        public void SDS4c_ALauncher_GreysTheModeSwitch()
        {
            var st = State(FireControlPhase.Armed, mode: 0, ready: 1, onTarget: 1);
            st.PerPress = 1; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            var run = Frame();
            Assert.Equal(PanelButtonState.Disabled, Switch(run, ControlUnitChannels.ModeSwitch).PanelState);
            Assert.Equal(PanelButtonState.Normal, Switch(run, ControlUnitChannels.RngSwitch).PanelState);
        }

        /// <summary>D-181 - RANGE: the muscle's measured range ("312 m" white, AUTO) and the HELD one (amber, HELD); "--" with no return; RNG HOLD lit on the second position.</summary>
        [Fact]
        public void SDS4c_Range_TheMeasuredAndTheHeldValue()
        {
            var st = State(FireControlPhase.Armed, ready: 1, onTarget: 1);
            st.MeasuredRange = 312f; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            var run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.White, TextOf(run, "312 m").Color);
            Assert.Contains("AUTO", Texts(run));
            st.HeldRange = 600f; st.RngPos = 1; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "600 m").Color);
            Assert.Contains("HELD", Texts(run));
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(HudPanel.LitFill) && Math.Abs(p.BoxCenterX - TextOf(run, "HOLD").TextX) < 4f * K);
        }

        /// <summary>The chips sit right-aligned in the order POWER SELECT ARM FIRE ZOOM VIEW on the chip row, each its element's index; the switches carry the SWITCH kind.</summary>
        [Fact]
        public void SDS4c_TheChips_SitInOrder_RightAligned_OnTheirRow()
        {
            State(FireControlPhase.Armed, ready: 1);
            var run = Frame();
            var buttons = Buttons(run).Where(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button).ToArray();
            Assert.Equal(7, buttons.Length);   // ⭐ the six commands + SENSOR, appended last (mockup devices-hud-sensor.svg panel 35)
            Assert.Equal(ControlUnitHudGizmo.ChipRight * K, buttons.Max(b => b.PanelX + b.PanelW), 1);
            Assert.All(buttons, b => Assert.Equal(ControlUnitHudGizmo.ChipY * K, b.PanelY, 1));
            var names = new[] { "POWER", "SELECT", "ARM", "FIRE", "ZOOM", "VIEW", "SENSOR" };
            var widths = names.Select(ControlUnitHudGizmo.ChipWidth).ToArray();
            var elements = ControlUnitHudGizmo.ChipOrder.Append(ControlUnitChannels.Count).ToArray();
            for (int k = 0; k < 7; k++)
                Assert.Equal(ControlUnitHudGizmo.ChipLeft(k, widths) * K, buttons.Single(b => b.PanelElement == elements[k]).PanelX, 1);
            Assert.Equal(2, Buttons(run).Count(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch));
        }

        /// <summary>The GUN marker's offset against the cross: lay minus aim in degrees x pixels per degree, clamped inside the frame.</summary>
        [Fact]
        public void SDS4c_GunOffset_IsTheLayMinusTheAim_AtTheFieldsScale_Clamped()
        {
            var st = new FireControlUnitState { LayAz = 0.1f, AimAz = 0.1f - 2f * Deg, LayEl = 0f, AimEl = 1f * Deg };
            var o = ControlUnitHudGizmo.GunOffset(in st, 10f);
            Assert.Equal(2f * 36f, o.X, 2);       // 36 px per degree at 10 degrees over 360 px: right of the cross
            Assert.Equal(-1f * 36f, o.Y, 2);      // barrel above the command: up
            st.AimAz = st.LayAz - 90f * Deg;
            Assert.Equal(ControlUnitHudGizmo.MockupWidth / 2f - 40f, ControlUnitHudGizmo.GunOffset(in st, 10f).X, 2);
            st.AimAz = st.LayAz + 179f * Deg;     // across the wrap
            Assert.True(ControlUnitHudGizmo.GunOffset(in st, 10f).X < 0f);
        }

        /// <summary>
        /// SD-S4d (mockup 27, D-174 / D-175 / D-180) - the LOCK on the HUD: TRACKING draws the green box on the target (left of the cross when it is counter-clockwise of the sight, above when higher) with its "TGT 620 m"
        /// label, the LEAD pipper (cyan) where the muscle aims, the "TRACKING" message and the TRACK chip LIT in the aim row above the six commands; LOST draws no box, says "LOCK LOST" and TRACK is pressable again;
        /// in a pause TRACK is greyed (a lock designates); a type with no tracker (no <c>LockLossSeconds</c>) has no TRACK chip.
        /// Red-proof (compiles): the box's offset taken as lay minus target (sign flipped) ==> the box is on the wrong side ==> red.
        /// </summary>
        /// <summary>SD-S4d - the unit as the console tick leaves it with a lock held: the target 2 deg left of and 1 deg above the cross, the lead 4 deg left of it.</summary>
        private FireControlUnitState Tracking()
        {
            var st = State(FireControlPhase.Armed, ready: 1, onTarget: 1);
            st.LockLossSeconds = 3f; st.LockState = LockTracker.Tracking; st.TargetNet = 7001; st.TargetRange = 620f;
            st.TargetAz = st.LayAz + 2f * Deg; st.TargetEl = st.LayEl + 1f * Deg;
            st.LeadAz = st.LayAz + 4f * Deg; st.LeadEl = st.LayEl + 1f * Deg; st.LeadKnown = 1;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            return st;
        }

        [Fact]
        public void SDS4d_TheLock_TheBoxOnTheTarget_TheLeadPipper_TheTrackChip_AndLostSaysSo()
        {
            var st = State(FireControlPhase.Armed, ready: 1, onTarget: 1);
            Assert.DoesNotContain(Buttons(Frame()), b => b.PanelElement == ControlUnitChannels.Track && b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button);   // no tracker in the type

            st = Tracking();   // the target 2 deg counter-clockwise (left) and 1 deg above the cross
            var run = Frame();
            float fov = DeviceOptics.FovDegrees(FireControlUnitConsole.Magnification(st.Zoom));
            var want = ControlUnitHudGizmo.OffsetOf(st.TargetAz, st.TargetEl, st.LayAz, st.LayEl, fov);
            Assert.True(want.X < 0f && want.Y < 0f, $"left of and above the cross: {want}");
            var label = TextOf(run, "TGT 620 m");
            Assert.Equal(FireControlUnitHudGizmo.Good, label.Color);
            Assert.Equal((ControlUnitHudGizmo.MockupWidth / 2f + want.X) * K, label.TextX, 1);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Line && p.Color.Equals(FireControlUnitHudGizmo.Good));   // the box's corners
            var lead = TextOf(run, "LEAD");
            var wantLead = ControlUnitHudGizmo.OffsetOf(st.LeadAz, st.LeadEl, st.LayAz, st.LayEl, fov);
            Assert.True(wantLead.X < want.X, "the lead is ahead of the target in its direction of travel (further counter-clockwise: left of the box)");
            Assert.Equal((ControlUnitHudGizmo.MockupWidth / 2f + wantLead.X + 10f) * K, lead.TextX, 1);   // the label hangs off the pipper
            Assert.NotEqual(FireControlUnitHudGizmo.Good, lead.Color);                                    // in the lead's own colour, not the box's green
            Assert.Equal(FireControlUnitHudGizmo.Good, TextOf(run, "TRACKING").Color);
            Assert.Equal(PanelButtonState.Lit, Chip(run, ControlUnitChannels.Track).PanelState);
            Assert.Equal(ControlUnitHudGizmo.AimRowY * K, Chip(run, ControlUnitChannels.Track).PanelY, 1);
            Assert.Equal(7, Buttons(run).Count(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button && Math.Abs(b.PanelY - ControlUnitHudGizmo.ChipY * K) < 0.5f));   // the six commands keep their row, + SENSOR (devices-hud-sensor.svg)

            Paused(true);
            Assert.Equal(PanelButtonState.Disabled, Chip(Frame(), ControlUnitChannels.Track).PanelState);   // a lock designates: refused in a pause
            Paused(false);

            st.LockState = LockTracker.Lost; st.TargetNet = 0; st.TargetRange = 0f; st.LeadKnown = 0; st.Ready = 0;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Bad, TextOf(run, "LOCK LOST").Color);
            Assert.DoesNotContain(Texts(run), t => t.StartsWith("TGT", StringComparison.Ordinal));
            Assert.DoesNotContain("LEAD", Texts(run));
            Assert.Equal(PanelButtonState.Normal, Chip(run, ControlUnitChannels.Track).PanelState);
        }

        /// <summary>Review aid: with HROT_HUD_DUMP set, the frames of panels 20, 21 and 23 are written as JSON for scripts/render-hud-dump.py.</summary>
        [Fact]
        public void SDS4c_ReviewDump_OfPanels20_21_23_WhenAsked()
        {
            string? dir = Environment.GetEnvironmentVariable("HROT_HUD_DUMP");
            if (string.IsNullOrEmpty(dir)) return;
            System.IO.Directory.CreateDirectory(dir);
            void Dump(string name, FireControlUnitState st, bool paused = false)
            {
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                Paused(paused);
                var sb = new System.Text.StringBuilder("[");
                foreach (var p in Frame())
                {
                    if (sb.Length > 1) sb.Append(',');
                    string c(Rgba32 k) => $"[{k.R},{k.G},{k.B},{k.A}]";
                    string f(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
                    sb.Append($"{{\"s\":\"{p.Shape}\",\"c\":{c(p.Color)},\"w\":{f(p.ThicknessU16 / 10f)}");
                    switch (p.Shape)
                    {
                        case DebugPrimitiveShape.Text: sb.Append($",\"x\":{f(p.TextX)},\"y\":{f(p.TextY)},\"t\":\"{p.TextContent}\",\"a\":{ViewCanvas.AlignOf(in p) switch { ViewCanvasAlign.Centre => 1, ViewCanvasAlign.Right => 2, _ => 0 }}"); break;
                        case DebugPrimitiveShape.Line: sb.Append($",\"x1\":{f(p.LineStart.X)},\"y1\":{f(p.LineStart.Y)},\"x2\":{f(p.LineEnd.X)},\"y2\":{f(p.LineEnd.Y)}"); break;
                        case DebugPrimitiveShape.Box2D: sb.Append($",\"cx\":{f(p.BoxCenterX)},\"cy\":{f(p.BoxCenterY)},\"ex\":{f(p.BoxExtentX)},\"ey\":{f(p.BoxExtentY)},\"f\":{c(p.FillColor)}"); break;
                        case DebugPrimitiveShape.Sphere: sb.Append($",\"cx\":{f(p.SphereCenter.X)},\"cy\":{f(p.SphereCenter.Y)},\"r\":{f(p.SphereRadius)},\"f\":{c(p.FillColor)}"); break;
                        case DebugPrimitiveShape.FilledTriangle: sb.Append($",\"a\":[{f(p.TriA.X)},{f(p.TriA.Y)}],\"b\":[{f(p.TriB.X)},{f(p.TriB.Y)}],\"cc\":[{f(p.TriC.X)},{f(p.TriC.Y)}]"); break;
                    }
                    sb.Append('}');
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, name + ".json"), sb.Append(']').ToString());
            }
            Dump("20-rws-armed", State(FireControlPhase.Armed, mode: 1, ready: 1, onTarget: 0));
            Dump("21-rws-firing", State(FireControlPhase.Armed, mode: 2, ammo: 42, ready: 1, onTarget: 1, trigger: 1));
            Dump("23-rws-paused", State(FireControlPhase.Armed, mode: 0, ready: 0, onTarget: 1), paused: true);
            Dump("27-rws-tracking", Tracking());
            Dump("0-rws-off", State(FireControlPhase.Off));
            Dump("0-rws-test", State(FireControlPhase.Test, testLeft: 1.1f));
        }

        /// <summary>R-2084 - a steady frame of every phase's HUD allocates nothing (the texts are kept until their number changes).</summary>
        [Fact]
        public void SDS4c_ASteadyFrame_AllocatesNothing()
        {
            var states = new[]
            {
                State(FireControlPhase.Test, testLeft: 1.5f), State(FireControlPhase.Standby), State(FireControlPhase.Armed, ready: 1, onTarget: 1), State(FireControlPhase.Armed, mode: 2, ready: 1, trigger: 1), Tracking(),
            };
            foreach (var st in states)
            {
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                for (int i = 0; i < 200; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }   // past the JIT's tier-up
                long best = long.MaxValue;
                for (int window = 0; window < 3 && best != 0; window++)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 50; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
                    best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
                }
                Assert.Equal(0L, best);
            }
        }

        /// <summary>R-4221 - every number the HUD prints is invariant: the range, the self-test's seconds and the elevation keep their decimal POINT under cs-CZ.</summary>
        [Fact]
        public void SDS4c_TheNumbers_AreInvariant_UnderCsCz()
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
                State(FireControlPhase.Test, testLeft: 1.1f);
                Assert.Contains("1.1 s", Texts(Frame()));
                var st = State(FireControlPhase.Armed, ready: 1, onTarget: 1);
                Assert.Contains("AZ 047  EL +2.5", Texts(Frame()));
                st.MeasuredRange = 1204f; UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                Assert.Contains("1204 m", Texts(Frame()));
            }
            finally { CultureInfo.CurrentCulture = old; }
        }

        /// <summary>
        /// SD-S4d (mockups 28, 29, 30; D-176 - D-180; R-2084; R-4221) - the lock-on missile unit's HUD across sight view (panel 28),
        /// in-flight NO LOCK in missile view (panel 29, linked vs unlinked), and in-flight STICK retargeting (panel 30), plus 0 B steady frames.
        /// Red-proof (compiles): <c>DrawMissileUnit</c> call removed => panel 29 draws no <c>NO LOCK</c> or <c>MISSILE</c> view label => red.
        /// </summary>
        [Fact]
        public void SDS4d_Panels28To30_LockMissileUnit_Locked_NoLock_RetargetOnStick_NoLinkGreyed_AndZeroBytesSteady()
        {
            _w.SetComponent(_d, new DeviceInfo { DeviceType = TkbEntityTypes.Device_LockMissileUnit, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });

            // Panel 28: ARMED and TRACKING before launch in sight view (8x)
            var p28 = new FireControlUnitState
            {
                Profile = 2, IsMissileUnit = 1, RequiresLock = 1, HasLink = 1, Phase = FireControlPhase.Armed,
                Missiles = 2, Ready = 1, OnTarget = 1, Connected = 1, Weapon = _gun, LockLossSeconds = 3f,
                LockState = LockTracker.Tracking, TargetNet = 9001, TargetRange = 1840f, LayInit = 1,
                CurrentZoomMag = 8f, Zoom = 1, ZoomCount = 2, SeekerHalfDeg = 20f,
            };
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = p28;
            var run28 = Frame();
            var t28 = Texts(run28);
            Assert.Contains("LOCK-ON MISSILE UNIT", t28);
            Assert.Contains("ARMED", t28);
            Assert.Contains("MISSILES", t28);
            Assert.Contains("TRACKING", t28);
            Assert.Contains("LOCKED - READY TO FIRE", t28);
            Assert.Contains("8x", t28);
            Assert.Contains("MISSILE UNIT", t28);
            Assert.Equal(PanelButtonState.Lit, Chip(run28, ControlUnitChannels.Track).PanelState);
            Assert.Equal(PanelButtonState.Normal, Chip(run28, ControlUnitChannels.Fire).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Chip(run28, ControlUnitChannels.View).PanelState);
            Assert.Equal(PanelButtonState.Normal, Switch(run28, ControlUnitChannels.GuideSwitch).PanelState);

            // Panel 29: GUIDING in missile view with NO LOCK (linked: GUIDE and TRACK pressable; unlinked: both Disabled)
            var p29 = p28;
            p29.Phase = FireControlPhase.Guiding;
            p29.Missiles = 1;
            p29.Ready = 0;
            p29.Flying = 1;
            p29.ViewFromRound = 1;
            p29.LaunchedAt = 92.8;   // TotalTime = 100 -> T+ 7.2 s
            p29.FlightState = GuidedFlightState.NoLock;
            p29.LockState = LockTracker.Lost;
            p29.FlightTargetBearing10 = 120;
            p29.FlightTargetElevation10 = -40;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = p29;
            var run29 = Frame();
            var t29 = Texts(run29);
            Assert.Contains("GUIDING", t29);
            Assert.Contains("NO LOCK", t29);
            Assert.Contains("T+ 7.2 s", t29);
            Assert.Contains("MISSILE", t29);
            Assert.Contains("1x", t29);
            Assert.Contains("SEEKER", t29);
            Assert.Contains("LOST", t29);
            Assert.Equal(PanelButtonState.Lit, Chip(run29, ControlUnitChannels.View).PanelState);
            Assert.Equal(PanelButtonState.Normal, Chip(run29, ControlUnitChannels.Track).PanelState);
            Assert.Equal(PanelButtonState.Normal, Switch(run29, ControlUnitChannels.GuideSwitch).PanelState);

            var p29NoLink = p29;
            p29NoLink.HasLink = 0;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = p29NoLink;
            var runNoLink = Frame();
            Assert.Equal(PanelButtonState.Disabled, Chip(runNoLink, ControlUnitChannels.Track).PanelState);
            Assert.Equal(PanelButtonState.Disabled, Switch(runNoLink, ControlUnitChannels.GuideSwitch).PanelState);

            // Panel 30: GUIDING in missile view on STICK with new target B locked
            var p30 = p29;
            p30.Guide = FireControlGuides.Stick;
            p30.Stick0 = 0.35f;
            p30.Stick1 = -0.10f;
            p30.LockState = LockTracker.Tracking;
            p30.TargetNet = 9002;
            p30.TargetRange = 2460f;
            p30.FlightTargetBearing10 = 40;
            p30.FlightTargetElevation10 = -15;
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = p30;
            var run30 = Frame();
            var t30 = Texts(run30);
            Assert.Contains("STICK", t30);
            Assert.Contains("STICK - TARGET LOCKED", t30);
            Assert.Contains("+0.35  -0.10", t30);
            Assert.Contains("TGT 2460 m", t30);
            Assert.Contains("-> SEEKER hands over", t30);
            Assert.Equal(PanelButtonState.Lit, Chip(run30, ControlUnitChannels.Track).PanelState);

            // 0 B steady-frame allocation rail on all three missile-unit panels
            foreach (var st in new[] { p28, p29, p30 })
            {
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                for (int i = 0; i < 200; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
                long best = long.MaxValue;
                for (int window = 0; window < 3 && best != 0; window++)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 50; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
                    best = Math.Min(best, GC.GetAllocatedBytesForCurrentThread() - before);
                }
                Assert.Equal(0L, best);
            }
        }
    
        /// <summary>⭐ user `2026-11-30` (mockup <c>devices-hud-sensor.svg</c> panel 35) — the type's SENSOR chip is drawn (closing the command row) at the type's sensor index, pressable in DAY
        /// and LIT once the optic is in Thermal (<c>DeviceSensors.ChipState</c>, the one rule). 🔴 Red-proof: the HUD not drawing the type's SENSOR ⇒ no such button ⇒ red.</summary>
        [Fact]
        public void Sensor_TheSensorChip_IsDrawn_AndLitOutOfDay()
        {
            if (!_w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceSensor>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceSensor>();
            _w.SetComponent(_d, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_RwsConsole, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            int sensor = Fdp.Toolkit.Behavior.Devices.DeviceSensors.ButtonOf(_w, Hrot.Map.Common.TkbEntityTypes.Device_RwsConsole);
            Assert.True(sensor >= 0);
            State(FireControlPhase.Armed, ready: 1);   // the console drawn as its other rails draw it
            var chip = Frame().Where(p => PanelButtons.Is(p) && p.PanelElement == sensor).ToArray();
            Assert.Single(chip);
            Assert.Equal(PanelButtonState.Normal, chip[0].PanelState);                                  // DAY: pressable
            _w.AddComponent(_d, new Fdp.Toolkit.Behavior.Devices.DeviceSensor { Mode = Fdp.Toolkit.Behavior.Devices.ViewSensor.Thermal });
            Assert.Equal(PanelButtonState.Lit, Frame().Single(p => PanelButtons.Is(p) && p.PanelElement == sensor).PanelState);
        }
}
}

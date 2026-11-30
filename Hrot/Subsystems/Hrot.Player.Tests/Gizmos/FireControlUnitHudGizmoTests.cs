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
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-100 / D-178, mockup <c>devices-hud-sight.svg</c> panels 7a-7d, 8, 9, 10) - the LAUNCHER SIGHT
    /// UNIT's HUD projector through the production path (<see cref="StatelessGizmoRegistry"/> + <see cref="StatelessGizmoSystem"/>, as the other device HUDs): nothing for an
    /// un-operated device, a node without the brain's authority or another type; per mockup panel - OFF (7a), TEST (7b), STANDBY (7c), STANDBY with no missile (7d), ARMED (8), GUIDING
    /// (9), the missile's view (10) - the texts, colours and anchors; the chips through <see cref="HudPanel"/> (one PanelButton each, the element's index, their states); 0 B per
    /// steady frame; every number invariant under cs-CZ.
    /// Red-proof (compiles): <c>StateOf</c>'s FIRE arm made always Normal => <see cref="SDS4_Panel8_Armed_TheReadyLamp_FirePressable_AndGreyedWhenPausedOrNotReady"/> fails.
    /// </summary>
    public sealed class FireControlUnitHudGizmoTests : IDisposable
    {
        private const int NetId = 4646;
        private const float K = FireControlUnitHudGizmo.K;
        private readonly EntityRepository _w = new();
        private readonly DebugPrimitiveBuffer _buf = new(4096);
        private readonly StatelessGizmoSystem _sys;
        private readonly Entity _d;

        public FireControlUnitHudGizmoTests()
        {
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<DeviceInfo>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<FireControl>();
            _w.RegisterComponent<GuidedFlight>();
            BlueprintTierTable.RegisterAll(_w);
            _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 });
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(HrotEnvironment.CreateTkb());   // the real type 644: labels, key boxes
            var registry = new StatelessGizmoRegistry();
            var attr = typeof(FireControlUnitHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            registry.Register(new FireControlUnitHudGizmo(), attr.RequiredComponents);
            _sys = new StatelessGizmoSystem(registry, _buf);

            _d = _w.CreateEntity();
            _w.AddComponent(_d, new BehaviorState());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.AddComponent(_d, new DeviceInfo { DeviceType = TkbEntityTypes.Device_AtgmSight, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            _w.AddComponent(_d, new NetworkIdentity { Value = NetId });
            _w.AddComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            _w.AddComponent(_d, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _w.AddComponent(_d, new FireControl());
            _w.AddComponent(_d, new GuidedFlight());
        }

        public void Dispose() => _w.Dispose();

        private FireControlUnitState State(FireControlPhase phase, int missiles = 1, byte ready = 0, byte flying = 0, byte view = 0, float testLeft = 0f, double launchedAt = 0d)
        {
            var st = new FireControlUnitState
            {
                Phase = phase, Missiles = missiles, Ready = ready, Flying = flying, ViewFromRound = view, TestLeft = testLeft, LaunchedAt = launchedAt,
            };
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            return st;
        }

        private DebugPrimitive[] Frame()
        {
            _buf.EndFrame(0f);
            _sys.Execute(_w, 0f);
            var frame = _buf.GetFrame();
            for (int i = 0; i < frame.Length; i++)
                if (HudScopes.IsScope(in frame[i]))
                {
                    Assert.Equal(NetId, frame[i].HudScopeSource);
                    return frame.Slice(i + 1, frame[i].HudScopeCount).ToArray();
                }
            Assert.Equal(0, frame.Length);
            return Array.Empty<DebugPrimitive>();
        }

        private static List<string> Texts(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToList();

        private static DebugPrimitive TextOf(DebugPrimitive[] run, string text)
        {
            foreach (var p in run) if (p.Shape == DebugPrimitiveShape.Text && p.TextContent.ToString() == text) return p;
            throw new Xunit.Sdk.XunitException($"no text '{text}' in the HUD run: [{string.Join(" | ", Texts(run))}]");
        }

        private static DebugPrimitive[] Buttons(DebugPrimitive[] run) => run.Where(p => PanelButtons.Is(p)).ToArray();
        private static PanelButtonState StateOf(DebugPrimitive[] run, int element) => Buttons(run).Single(b => b.PanelElement == element).PanelState;
        private static bool HasReticle(DebugPrimitive[] run) => run.Any(p => p.Shape == DebugPrimitiveShape.Line);

        [Fact]
        public void SDS4_TheRule_IsDeviceInfoAndPossessedBy_AHudOnTheDeviceHudLayer()
        {
            var attr = typeof(FireControlUnitHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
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

        [Fact]
        public void SDS4_AnUnOperatedDevice_NoAuthority_OrAnotherType_DrawsNothing()
        {
            State(FireControlPhase.Standby);
            Assert.NotEmpty(Frame());
            _w.SetAuthority<BehaviorState>(_d, false);
            Assert.Empty(Frame());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.SetComponent(_d, new DeviceInfo { DeviceType = 640, Behavior = new FixedString64(BehaviorNames.DeviceRangefinder) });
            Assert.Empty(Frame());
            _w.SetComponent(_d, new DeviceInfo { DeviceType = TkbEntityTypes.Device_AtgmSight, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            _w.RemoveComponent<PossessedBy>(_d);
            Assert.Empty(Frame());
            Assert.Equal(0, _sys.HudRunsDrawn);
        }

        /// <summary>Panel 7a - OFF: the dimmed optic (no reticle), the name, the OFF chip (grey), MISSILES 1, "SIGHT OFF" + the hint, only POWER pressable, READY off.</summary>
        [Fact]
        public void SDS4_Panel7a_Off_TheDimmedOptic_OnlyPowerPressable()
        {
            State(FireControlPhase.Off);
            var run = Frame();
            foreach (var t in new[] { "ATGM SIGHT - TOW", "OFF", "MISSILES", "1", "SIGHT OFF", "press POWER to switch on", "READY", "POWER", "ARM", "FIRE", "VIEW", "P", "A", "F", "V" })
                Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "OFF").Color);
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "SIGHT OFF").Color);
            Assert.Equal(24 * K, TextOf(run, "ATGM SIGHT - TOW").TextX, 1);
            Assert.Equal(82 * K, TextOf(run, "ATGM SIGHT - TOW").TextY, 1);
            Assert.Equal(103 * K, TextOf(run, "OFF").TextY, 1);
            Assert.False(HasReticle(run), "a powered-down sight draws no reticle");
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.A == (byte)(0.55f * 255f));   // the dim over the whole field
            Assert.Equal(PanelButtonState.Normal, StateOf(run, FireControlUnitChannels.Power));
            foreach (int b in new[] { FireControlUnitChannels.Arm, FireControlUnitChannels.Fire, FireControlUnitChannels.View }) Assert.Equal(PanelButtonState.Disabled, StateOf(run, b));
        }

        /// <summary>Panel 7b - TEST: the TEST chip (amber), SELF-TEST with a bar filled to the share done and the seconds left (2.1 s of 3), POWER set, the rest refused.</summary>
        [Fact]
        public void SDS4_Panel7b_Test_TheBarFills_TheSecondsLeft_PowerSet()
        {
            State(FireControlPhase.Test, testLeft: 2.1f);
            var run = Frame();
            foreach (var t in new[] { "TEST", "SELF-TEST", "2.1 s" }) Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "TEST").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "SELF-TEST").Color);
            float share = 1f - 2.1f / FireControlUnitBehavior.TestSeconds;
            var fill = run.Single(p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(FireControlUnitHudGizmo.Warn));
            Assert.Equal(180 * share * K, fill.BoxExtentX * 2, 1);
            Assert.False(HasReticle(run));
            Assert.Equal(PanelButtonState.Lit, StateOf(run, FireControlUnitChannels.Power));
            foreach (int b in new[] { FireControlUnitChannels.Arm, FireControlUnitChannels.Fire, FireControlUnitChannels.View }) Assert.Equal(PanelButtonState.Disabled, StateOf(run, b));
        }

        /// <summary>Panel 7c - STANDBY with a round: the STANDBY chip (blue), the live optic with the reticle (white), "ARM TO FIRE", ARM pressable, FIRE and VIEW refused.</summary>
        [Fact]
        public void SDS4_Panel7c_Standby_TheReticle_ArmToFire_ArmPressable()
        {
            State(FireControlPhase.Standby, missiles: 1);
            var run = Frame();
            foreach (var t in new[] { "STANDBY", "ARM TO FIRE", "FIRE is refused until armed" }) Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Blue, TextOf(run, "STANDBY").Color);
            Assert.Equal(FireControlUnitHudGizmo.Blue, TextOf(run, "ARM TO FIRE").Color);
            Assert.True(HasReticle(run));
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Line && p.Color.Equals(FireControlUnitHudGizmo.White));
            Assert.Equal(PanelButtonState.Lit, StateOf(run, FireControlUnitChannels.Power));
            Assert.Equal(PanelButtonState.Normal, StateOf(run, FireControlUnitChannels.Arm));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.Fire));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.View));
        }

        /// <summary>Panel 7d - STANDBY with NO MISSILE: MISSILES 0 and "NO MISSILE" in amber, ARM refused (D-112).</summary>
        [Fact]
        public void SDS4_Panel7d_StandbyNoMissile_Amber_ArmRefused()
        {
            State(FireControlPhase.Standby, missiles: 0);
            var run = Frame();
            foreach (var t in new[] { "NO MISSILE", "the weapon holds no round", "0" }) Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "NO MISSILE").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "0").Color);
            Assert.DoesNotContain("ARM TO FIRE", Texts(run));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.Arm));
        }

        /// <summary>Panel 8 - ARMED and READY: the ARMED chip (green), the READY lamp lit (green), "MISSILE 1 READY" gold, ARM set, FIRE pressable; paused or not ready: the lamp off, FIRE
        /// greyed and the message says why.</summary>
        [Fact]
        public void SDS4_Panel8_Armed_TheReadyLamp_FirePressable_AndGreyedWhenPausedOrNotReady()
        {
            State(FireControlPhase.Armed, ready: 1);
            var run = Frame();
            foreach (var t in new[] { "ARMED", "READY", "MISSILE 1 READY", "FIRE launches - look to aim" }) Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Good, TextOf(run, "ARMED").Color);
            Assert.Equal(FireControlUnitHudGizmo.Good, TextOf(run, "READY").Color);
            Assert.Equal(FireControlUnitHudGizmo.Gold, TextOf(run, "MISSILE 1 READY").Color);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Sphere && p.FillColor.Equals(FireControlUnitHudGizmo.Good));   // the lamp lit
            Assert.Equal(PanelButtonState.Lit, StateOf(run, FireControlUnitChannels.Arm));
            Assert.Equal(PanelButtonState.Normal, StateOf(run, FireControlUnitChannels.Fire));

            State(FireControlPhase.Armed, ready: 0);                       // not ready (a pause): the lamp off, FIRE greyed
            _w.SetSingleton(new GlobalTime { DeltaTime = 0f, TotalTime = 100 });
            run = Frame();
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "READY").Color);
            Assert.DoesNotContain("MISSILE 1 READY", Texts(run));
            Assert.Contains("PAUSED", Texts(run));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.Fire));
            Assert.DoesNotContain(run, p => p.Shape == DebugPrimitiveShape.Sphere && p.FillColor.Equals(FireControlUnitHudGizmo.Good));
        }

        /// <summary>Panel 9 - GUIDING: the GUIDING chip (red), the reticle gold, IN FLIGHT with the time of flight (6.4 s), MISSILES 0 amber, FIRE refused, VIEW pressable, ARM set.</summary>
        [Fact]
        public void SDS4_Panel9_Guiding_TheGoldReticle_TheTimeOfFlight_ViewPressable()
        {
            State(FireControlPhase.Guiding, missiles: 0, flying: 1, launchedAt: 100.0 - 6.4);
            var run = Frame();
            foreach (var t in new[] { "GUIDING", "IN FLIGHT  T+ 6.4 s", "hold crosshair on the target", "0" }) Assert.Contains(t, Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Bad, TextOf(run, "GUIDING").Color);
            Assert.Equal(FireControlUnitHudGizmo.Bad, TextOf(run, "IN FLIGHT  T+ 6.4 s").Color);
            Assert.Equal(FireControlUnitHudGizmo.Warn, TextOf(run, "0").Color);
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Line && p.Color.Equals(FireControlUnitHudGizmo.Gold));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.Fire));
            Assert.Equal(PanelButtonState.Normal, StateOf(run, FireControlUnitChannels.View));
            Assert.Equal(PanelButtonState.Lit, StateOf(run, FireControlUnitChannels.Arm));
            Assert.Equal(FireControlUnitHudGizmo.Grey, TextOf(run, "READY").Color);

            State(FireControlPhase.Guiding, missiles: 0, flying: 0);       // FIRE taken, the weapon has not launched yet
            run = Frame();
            Assert.Contains("LAUNCHING", Texts(run));
            Assert.Equal(PanelButtonState.Disabled, StateOf(run, FireControlUnitChannels.View));
        }

        /// <summary>Panel 10 - the missile's view: no optic and no reticle (the picture is the round's), the VIEW chip lit, IN FLIGHT, and the AIM ring with the shooter's sight line
        /// 1.8 degrees right and 0.6 up of the round's heading.</summary>
        [Fact]
        public void SDS4_Panel10_TheMissilesView_TheAimRing_AndItsDegrees()
        {
            // SD-S4b - the offset is the MUSCLE's (GuidedFlight.AimBearing10 on the weapon, tenths of a degree, copied into the unit's memory): no round is read here, so it works on a cluster
            var st = State(FireControlPhase.Guiding, missiles: 0, flying: 1, view: 1, launchedAt: 100.0 - 6.4);
            st.FlightBearing10 = 18; st.FlightElevation10 = 6;   // 1.8 degrees right, 0.6 up
            UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
            var run = Frame();
            Assert.False(HasReticle(run), "the missile's picture has no sight reticle");
            Assert.Contains("AIM  1.8 deg R - 0.6 deg U", Texts(run));
            Assert.Contains("AIM", Texts(run));
            Assert.Equal(FireControlUnitHudGizmo.Gold, TextOf(run, "AIM").Color);
            Assert.True(TextOf(run, "AIM").TextX > FireControlUnitHudGizmo.MockupWidth / 2f * K, "the sight line is RIGHT of the round's heading: the ring is right of the centre");
            Assert.True(TextOf(run, "AIM").TextY < FireControlUnitHudGizmo.MockupHeight / 2f * K, "and above it: the ring is above the centre");
            Assert.Equal(PanelButtonState.Lit, StateOf(run, FireControlUnitChannels.View));
            Assert.Contains("IN FLIGHT  T+ 6.4 s", Texts(run));
            Assert.DoesNotContain(run, p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.A == 237 && p.BoxExtentY * 2 > 1000f);   // no eyepiece mask (past the canvas)
        }

        /// <summary>The chips: one PanelButton per element in the type's wire order, right-aligned in the mockup's row, with the type's hotkeys.</summary>
        [Fact]
        public void SDS4_TheChips_AreHudPanelButtons_InTheTypesWireOrder_WithItsHotkeys()
        {
            State(FireControlPhase.Armed, ready: 1);
            var run = Frame();
            var buttons = Buttons(run);
            Assert.Equal(new byte[] { 4, 3, 2, 1, 0 }, buttons.Select(b => b.PanelElement).ToArray());   // ⭐ + SENSOR (4), appended last (devices-hud-sensor.svg panel 36)
            Assert.Equal(FireControlUnitHudGizmo.ChipRight * K, buttons.Max(b => b.PanelX + b.PanelW), 1);
            Assert.All(buttons, b => Assert.Equal(FireControlUnitHudGizmo.ChipY * K, b.PanelY, 1));
            var widths = new[] { "POWER", "ARM", "FIRE", "VIEW", "SENSOR" }.Select(FireControlUnitHudGizmo.ChipWidth).ToArray();
            for (int i = 0; i < 5; i++) Assert.Equal(FireControlUnitHudGizmo.ChipLeft(i, widths) * K, buttons.Single(b => b.PanelElement == i).PanelX, 1);
            Assert.Equal(HudPanel.HotkeyCode("F"), buttons.Single(b => b.PanelElement == FireControlUnitChannels.Fire).PanelHotkey);
            Assert.Equal(HudPanel.HotkeyCode("A"), buttons.Single(b => b.PanelElement == FireControlUnitChannels.Arm).PanelHotkey);
        }

        /// <summary>A review aid, not a rail: with <c>HROT_HUD_DUMP</c> set to a folder, writes every mockup panel's HUD run as JSON (shape, place, colour, text) so
        /// <c>scripts/render-hud-dump.py</c> can draw it beside the mockup. Does nothing otherwise.</summary>
        [Fact]
        public void SDS4_ReviewDump_OfEveryMockupPanel_WhenAsked()
        {
            string? dir = Environment.GetEnvironmentVariable("HROT_HUD_DUMP");
            if (string.IsNullOrEmpty(dir)) return;
            System.IO.Directory.CreateDirectory(dir);
            void Dump(string name, FireControlUnitState st, bool paused = false)
            {
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                _w.SetSingleton(new GlobalTime { DeltaTime = paused ? 0f : 1f / 60f, TotalTime = 100 });
                var sb = new System.Text.StringBuilder("[");
                foreach (var p in Frame())
                {
                    if (sb.Length > 1) sb.Append(',');
                    string c(Rgba32 k) => $"[{k.R},{k.G},{k.B},{k.A}]";
                    string f(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
                    string shape = p.Shape.ToString();
                    sb.Append($"{{\"s\":\"{shape}\",\"c\":{c(p.Color)},\"w\":{f(p.ThicknessU16 / 10f)}");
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
            Dump("7a-off", new FireControlUnitState { Phase = FireControlPhase.Off, Missiles = 1 });
            Dump("7b-test", new FireControlUnitState { Phase = FireControlPhase.Test, Missiles = 1, TestLeft = 2.1f });
            Dump("7c-standby", new FireControlUnitState { Phase = FireControlPhase.Standby, Missiles = 1 });
            Dump("7d-nomissile", new FireControlUnitState { Phase = FireControlPhase.Standby, Missiles = 0 });
            Dump("8-armed", new FireControlUnitState { Phase = FireControlPhase.Armed, Missiles = 1, Ready = 1 });
            Dump("8p-armed-paused", new FireControlUnitState { Phase = FireControlPhase.Armed, Missiles = 1 }, paused: true);
            Dump("9-guiding", new FireControlUnitState { Phase = FireControlPhase.Guiding, Missiles = 0, Flying = 1, LaunchedAt = 100.0 - 6.4 });
            Dump("10-missileview", new FireControlUnitState { Phase = FireControlPhase.Guiding, Missiles = 0, Flying = 1, ViewFromRound = 1, LaunchedAt = 100.0 - 6.4, FlightBearing10 = 18, FlightElevation10 = 6 });
        }

        /// <summary>R-2084 - a steady frame of every phase's HUD allocates nothing (the texts are kept until their number changes).</summary>
        [Fact]
        public void SDS4_ASteadyFrame_AllocatesNothing()
        {
            var phases = new[]
            {
                State(FireControlPhase.Test, testLeft: 1.5f), State(FireControlPhase.Standby), State(FireControlPhase.Armed, ready: 1), State(FireControlPhase.Guiding, 0, flying: 1, launchedAt: 93.6),
            };
            foreach (var st in phases)
            {
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                for (int i = 0; i < 200; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }   // past the JIT's tier-up (another test class on the pool can tier up under this thread)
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

        /// <summary>R-4221 - every number the HUD prints is invariant: the time of flight and the self-test keep their decimal POINT under cs-CZ.</summary>
        [Fact]
        public void SDS4_TheNumbers_AreInvariant_UnderCsCz()
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
                State(FireControlPhase.Guiding, missiles: 0, flying: 1, launchedAt: 100.0 - 6.4);
                Assert.Contains("IN FLIGHT  T+ 6.4 s", Texts(Frame()));
                State(FireControlPhase.Test, testLeft: 2.1f);
                Assert.Contains("2.1 s", Texts(Frame()));
            }
            finally { CultureInfo.CurrentCulture = old; }
        }

        /// <summary>SD-S4b (mockup panel 11) - the 9S415 MCLOS box in flight draws its own title, the STICK gauge and the signed stick deflection in hundredths (invariant under cs-CZ, 0 B steady).</summary>
        [Fact]
        public void SDS4b_Panel11_MalyutkaBox_DrawsStickGaugeAndNumbers_InvariantUnderCsCz_AndZeroAlloc()
        {
            var old = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
                _w.SetComponent(_d, new DeviceInfo { DeviceType = TkbEntityTypes.Device_MalyutkaBox, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
                var st = State(FireControlPhase.Guiding, missiles: 0, flying: 1, launchedAt: 100.0 - 9.81);
                st.Stick0 = 0.35f; st.Stick1 = 0.20f;
                UnitMemory.Ref<FireControlUnitState>(_w, _d) = st;
                var run = Frame();
                foreach (var t in new[] { "9S415 CONTROL BOX", "GUIDING", "STICK", "IN FLIGHT  T+ 9.8 s", "turn  X +0.35 - Y +0.20" })
                    Assert.Contains(t, Texts(run));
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
            finally { CultureInfo.CurrentCulture = old; }
        }
    
        /// <summary>⭐ user `2026-11-30` (mockup <c>devices-hud-sensor.svg</c> panel 36) — the type's SENSOR chip is drawn (the fifth chip, after VIEW) at the type's sensor index, pressable in DAY
        /// and LIT once the optic is in NightVision (<c>DeviceSensors.ChipState</c>, the one rule). 🔴 Red-proof: the HUD not drawing the type's SENSOR ⇒ no such button ⇒ red.</summary>
        [Fact]
        public void Sensor_TheSensorChip_IsDrawn_AndLitOutOfDay()
        {
            if (!_w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceSensor>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceSensor>();
            _w.SetComponent(_d, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_AtgmSight, Behavior = new FixedString64(BehaviorNames.DeviceFireControlUnit) });
            int sensor = Fdp.Toolkit.Behavior.Devices.DeviceSensors.ButtonOf(_w, Hrot.Map.Common.TkbEntityTypes.Device_AtgmSight);
            Assert.True(sensor >= 0);
            var chip = Frame().Where(p => PanelButtons.Is(p) && p.PanelElement == sensor).ToArray();
            Assert.Single(chip);
            Assert.Equal(PanelButtonState.Normal, chip[0].PanelState);                                  // DAY: pressable
            _w.AddComponent(_d, new Fdp.Toolkit.Behavior.Devices.DeviceSensor { Mode = Fdp.Toolkit.Behavior.Devices.ViewSensor.NightVision });
            Assert.Equal(PanelButtonState.Lit, Frame().Single(p => PanelButtons.Is(p) && p.PanelElement == sensor).PanelState);
        }
}
}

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
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Devices.Rifle;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.Player.Tests.Gizmos
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-190 / D-196, mockup <c>devices-hud-rifle.svg</c> panels 33–36) — the RIFLE
    /// device's HUD projector through the production path (<see cref="StatelessGizmoRegistry"/> + <see cref="StatelessGizmoSystem"/>, as the other device HUDs): nothing for an
    /// un-operated device, without the brain's authority or for another type; per mode the crosshair's and MODE's colour; SHOTS; STEADY's bar and bands; the chips TRIGGER (badge
    /// LMB, lit while held) · MODE (key Y) through <see cref="HudPanel"/>; 0 B per steady frame; numbers invariant under cs-CZ.
    /// 🔴 Red-proof (compiles): the crosshair colour forced to white ⇒ <see cref="SDS7_Panel34_Single_TheCrosshairRed_ModeGreen_ShotsGold"/> fails.
    /// </summary>
    public sealed class RifleHudGizmoTests : IDisposable
    {
        private const int NetId = 4646;
        private const float K = RifleHudGizmo.K;
        private readonly EntityRepository _w = new();
        private readonly DebugPrimitiveBuffer _buf = new(4096);
        private readonly StatelessGizmoSystem _sys;
        private readonly Entity _d;

        public RifleHudGizmoTests()
        {
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<DeviceInfo>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<SimTransform>();
            BlueprintTierTable.RegisterAll(_w);
            _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 });
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());   // the real type 649: labels, key boxes
            var registry = new StatelessGizmoRegistry();
            var attr = typeof(RifleHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            registry.Register(new RifleHudGizmo(), attr.RequiredComponents);
            _sys = new StatelessGizmoSystem(registry, _buf);

            _d = _w.CreateEntity();
            _w.AddComponent(_d, new BehaviorState());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.AddComponent(_d, new DeviceInfo { DeviceType = 649, Behavior = new FixedString64(BehaviorNames.DeviceRifle) });
            _w.AddComponent(_d, new NetworkIdentity { Value = NetId });
            _w.AddComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            _w.AddComponent(_d, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        }

        public void Dispose() => _w.Dispose();

        private void State(byte mode, uint shots = 0, float steady = 0f, bool held = false)
            => UnitMemory.Ref<RifleState>(_w, _d) = new RifleState { Mode = mode, Shots = shots, Steadiness = steady, TriggerHeld = held ? (byte)1 : (byte)0 };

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

        /// <summary>The crosshair's coloured (non-halo) lines.</summary>
        private static DebugPrimitive[] Cross(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Line && p.Color.A == 255).ToArray();

        /// <summary>STEADY's fill (the coloured box inside the 150-px rim at x 93).</summary>
        private static DebugPrimitive[] SteadyFill(DebugPrimitive[] run, Rgba32 c)
            => run.Where(p => p.Shape == DebugPrimitiveShape.Box2D && p.FillColor.Equals(c) && Math.Abs(p.BoxCenterY - 106.5f * K) < 2f).ToArray();

        [Fact]
        public void SDS7_TheRule_IsDeviceInfoAndPossessedBy_AHudOnTheDeviceHudLayer()
        {
            var attr = typeof(RifleHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!;
            Assert.Equal(new[] { typeof(DeviceInfo), typeof(PossessedBy) }, attr.RequiredComponents);
            Assert.True(attr.Hud);
            State(RifleModes.Safe);
            var run = Frame();
            Assert.NotEmpty(run);
            foreach (var p in run)
            {
                Assert.Equal(DebugTraceLayers.DeviceHud, p.DebugLayer);
                Assert.Equal(CoordinateSpace.ViewCanvas, p.Space);
            }
        }

        [Fact]
        public void SDS7_AnUnOperatedDevice_NoAuthority_OrAnotherType_DrawsNothing()
        {
            State(RifleModes.Safe);
            Assert.NotEmpty(Frame());
            _w.SetAuthority<BehaviorState>(_d, false);
            Assert.Empty(Frame());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.SetComponent(_d, new DeviceInfo { DeviceType = 640, Behavior = new FixedString64(BehaviorNames.DeviceRangefinder) });
            Assert.Empty(Frame());
            _w.SetComponent(_d, new DeviceInfo { DeviceType = 649, Behavior = new FixedString64(BehaviorNames.DeviceRifle) });
            _w.RemoveComponent<PossessedBy>(_d);
            Assert.Empty(Frame());
        }

        /// <summary>Panel 33 — SAFE: the crosshair WHITE, MODE amber "SAFE", SHOTS 0, the chips TRIGGER (LMB) · MODE (Y) right-aligned at 606 in the chip row, none lit.</summary>
        [Fact]
        public void SDS7_Panel33_Safe_TheCrosshairWhite_ModeAmber_TheChips()
        {
            State(RifleModes.Safe);
            var run = Frame();
            var texts = Texts(run);
            foreach (var t in new[] { "RIFLE", "MODE", "SAFE", "SHOTS", "0", "STEADY", "0.0 mil", "TRIGGER", "LMB", "Y" }) Assert.Contains(t, texts);
            Assert.All(Cross(run), l => Assert.Equal(RifleHudGizmo.White, l.Color));
            Assert.Equal(RifleHudGizmo.Warn, TextOf(run, "SAFE").Color);
            Assert.Equal(92 * K, TextOf(run, "SAFE").TextX, 1);
            Assert.Equal(66 * K, TextOf(run, "SAFE").TextY, 1);
            Assert.Equal(40 * K, TextOf(run, "RIFLE").TextX, 1);
            var buttons = Buttons(run);
            Assert.Equal(2, buttons.Length);
            Assert.Equal((640 - 34) * K, buttons.Max(b => b.PanelX + b.PanelW), 1);
            Assert.All(buttons, b => Assert.Equal((360 - 64) * K, b.PanelY, 1));
            Assert.All(buttons, b => Assert.Equal(PanelButtonState.Normal, b.PanelState));
            Assert.Equal((ushort)HudPanel.HotkeyCode("Y"), buttons.Single(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch).PanelHotkey);
            Assert.Equal((ushort)0, buttons.Single(b => b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button).PanelHotkey);   // TRIGGER: the left button, no key
        }

        /// <summary>Panel 34 — SINGLE, 3 shots, steady 0.4 mil: the crosshair RED, MODE green, SHOTS gold "3", STEADY green, its bar 0.4/3 full.</summary>
        [Fact]
        public void SDS7_Panel34_Single_TheCrosshairRed_ModeGreen_ShotsGold()
        {
            State(RifleModes.Single, shots: 3, steady: 0.4f);
            var run = Frame();
            Assert.All(Cross(run), l => Assert.Equal(RifleHudGizmo.Red, l.Color));
            Assert.Equal(RifleHudGizmo.Good, TextOf(run, "SINGLE").Color);
            Assert.Equal(RifleHudGizmo.Gold, TextOf(run, "3").Color);
            Assert.Equal(RifleHudGizmo.Good, TextOf(run, "0.4 mil").Color);
            var fill = Assert.Single(SteadyFill(run, RifleHudGizmo.Good));
            Assert.Equal(148f * (0.4f / 3f) * K, fill.BoxExtentX * 2, 1);
        }

        /// <summary>Panel 35 — AUTO, the trigger HELD, unsteady 2.6 mil: MODE red, TRIGGER lit, STEADY red.</summary>
        [Fact]
        public void SDS7_Panel35_AutoHeld_TriggerLit_SteadyRed()
        {
            State(RifleModes.Auto, shots: 12, steady: 2.6f, held: true);
            var run = Frame();
            Assert.Equal(RifleHudGizmo.Red, TextOf(run, "AUTO").Color);
            Assert.Equal(RifleHudGizmo.Red, TextOf(run, "2.6 mil").Color);
            Assert.Equal(PanelButtonState.Lit, Buttons(run).Single(b => b.PanelElement == RifleChannels.Trigger && b.PanelKind == (byte)Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button).PanelState);
            Assert.Equal(RifleHudGizmo.Warn, RifleHudGizmo.SteadyColour(1.5f));   // the amber band
        }

        private void Stoppage(bool active = true)
        {
            if (!_w.IsComponentTypeRegistered<Malfunctions>()) _w.RegisterComponent<Malfunctions>();
            var m = new Malfunctions { NextRowId = 1 };
            Assert.Equal(MalfunctionStep.Applied, MalfunctionOps.StartRow(ref m, WeaponMalfunctions.Stoppage, 1u, MalfunctionSource.Instructor, MalfunctionExit.Cleared, 1f, 5f, 10d, 0d, out _));
            if (!active) Assert.True(MalfunctionOps.End(ref m, WeaponMalfunctions.Stoppage, MalfunctionExit.Cleared, 12d));
            if (_w.HasComponent<Malfunctions>(_d)) _w.SetComponent(_d, m); else _w.AddComponent(_d, m);
        }

        private void Bind(DeviceInputSource source, bool heard = true, bool signal = false)
        {
            if (!_w.IsComponentTypeRegistered<DeviceInputBinding>()) _w.RegisterComponent<DeviceInputBinding>();
            var b = new DeviceInputBinding { ReplicaId = new Fdp.Core.FixedString32("R-V01"), Source = source, Heard = heard ? (byte)1 : (byte)0, Signal = signal ? (byte)1 : (byte)0 };
            if (_w.HasComponent<DeviceInputBinding>(_d)) _w.SetComponent(_d, b); else _w.AddComponent(_d, b);
        }

        /// <summary>
        /// ⭐⭐ CE-4644 (weapons malfunctions WS-8, R-2152: "trainee can see STOPPAGE banner in purely virtual training; not when physical replica is used") — the STOPPAGE banner, the NO SIGNAL banner's box
        /// (240 × 46 mockup px at top centre, amber rim, <c>STOPPAGE</c> bold 17 amber): shown while a <c>weapon.stoppage</c> is Active and the device is NOT driven by a physical replica — no binding at all, a
        /// Virtual / Script / Instructor source, or a replica nobody hears (then BELOW the NO SIGNAL box); never for a heard Replica or Tracker; gone once the row ends.
        /// 🔴 Red-proof (compile): the Source test dropped ⇒ the replica-driven device shows it ⇒ red.
        /// </summary>
        [Fact]
        public void WS8_TheStoppageBanner_ShowsInVirtualAndScriptedTraining_NeverForAPhysicalReplica()
        {
            State(RifleModes.Single);
            Assert.DoesNotContain("STOPPAGE", Texts(Frame()));                          // nothing wrong with the weapon
            Stoppage();
            var run = Frame();
            var title = TextOf(run, "STOPPAGE");                                        // no replica at all ⇒ shown
            Assert.Equal(RifleHudGizmo.StoppageTitle.ToString(), title.TextContent.ToString());
            Assert.Equal(Hrot.AI.Behaviors.Devices.NoSignalHudGizmo.Amber, title.Color);
            Assert.Equal(320 * K, title.TextX, 1);
            Assert.Equal((22 + 29) * K, title.TextY, 1);                                // the NO SIGNAL box's place
            Assert.Contains(run, p => p.Shape == DebugPrimitiveShape.Box2D && Math.Abs(p.BoxExtentX * 2 - 240 * K) < 0.5f && Math.Abs(p.BoxExtentY * 2 - 46 * K) < 0.5f);
            foreach (var src in new[] { DeviceInputSource.Virtual, DeviceInputSource.Script, DeviceInputSource.Instructor })
            {
                Bind(src, signal: false);
                Assert.Contains("STOPPAGE", Texts(Frame()));                            // a click / a script / an instructor: virtual training
            }
            Bind(DeviceInputSource.Replica, signal: true);
            Assert.DoesNotContain("STOPPAGE", Texts(Frame()));                          // ⛔ a physical replica: he deduces it from his weapon not firing
            Bind(DeviceInputSource.Tracker, signal: true);
            Assert.DoesNotContain("STOPPAGE", Texts(Frame()));
            Bind(DeviceInputSource.Virtual, heard: false, signal: false);              // the replica is not heard (NO SIGNAL shows): the banner stands below it
            Assert.Equal((22 + 46 + 6 + 29) * K, TextOf(Frame(), "STOPPAGE").TextY, 1);
            Bind(DeviceInputSource.Script);
            Stoppage(active: false);                                                    // CHARGE ended it
            Assert.DoesNotContain("STOPPAGE", Texts(Frame()));
        }

        [Fact]
        public void SDS7_EveryNumber_IsLanguageNeutral_UnderCsCz()
        {
            var before = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("cs-CZ");
            try
            {
                State(RifleModes.Single, shots: 1234, steady: 1.25f);
                var texts = Texts(Frame());
                Assert.Contains("1234", texts);
                Assert.Contains(texts, t => t.EndsWith(" mil") && t.Contains('.'));
                Assert.DoesNotContain(texts, t => t.Contains(','));
            }
            finally { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = before; }
        }

        [Fact]
        public void SDS7_ASteadyFrame_AllocatesNothing()
        {
            State(RifleModes.Auto, shots: 7, steady: 0.8f, held: true);
            for (int i = 0; i < 300; i++) { _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100 + i / 600.0, FrameNumber = i }); Frame(); }   // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 30; i++)
            {
                _w.SetSingleton(new GlobalTime { DeltaTime = 1f / 60f, TotalTime = 100.5 + i / 600.0, FrameNumber = 300 + i });
                _buf.EndFrame(0f);
                _sys.Execute(_w, 0f);
            }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(1, _sys.HudRunsDrawn);
        }
    }
}

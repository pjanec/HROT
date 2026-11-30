using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Devices.DriverControls;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.Player.Tests.Gizmos
{
    /// <summary>
    /// ⭐⭐ CE-4748 (training stations §21, mockup <c>devices-hud-driver.svg</c> panels 22–24) — the DRIVER CONTROLS' HUD through the production gizmo path: per panel
    /// the texts, colours and anchors (status, SPEED from the host's velocity, the bars' shares, the current gear gold, the steer marker, the chips lit); engine off
    /// greys the throttle and the gear strip; nothing for an un-operated device, without the brain's authority or another type; 0 B per steady frame; the speed
    /// invariant under cs-CZ. 🔴 Red-proof: <c>StateOf</c>'s HORN arm returning Normal ⇒ panel 24 fails.
    /// </summary>
    public sealed class DriverControlsHudGizmoTests : IDisposable
    {
        private const int NetId = 4747;
        private const float K = DriverControlsHudGizmo.K;
        private readonly EntityRepository _w = new();
        private readonly DebugPrimitiveBuffer _buf = new(4096);
        private readonly StatelessGizmoSystem _sys;
        private readonly Entity _d, _v;

        public DriverControlsHudGizmoTests()
        {
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<DeviceInfo>();
            _w.RegisterComponent<PossessedBy>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<DriveControl>();
            _w.RegisterComponent<IsEmbarkedTag>();
            _w.RegisterComponent<SimVelocity>();
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());   // the real type 650: labels, key boxes
            var registry = new StatelessGizmoRegistry();
            registry.Register(new DriverControlsHudGizmo(), typeof(DriverControlsHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            _sys = new StatelessGizmoSystem(registry, _buf);
            _v = _w.CreateEntity();
            _w.AddComponent(_v, new SimVelocity { Linear = new Vector3(0f, 42f / 3.6f, 0f) });
            _d = _w.CreateEntity();
            _w.AddComponent(_d, new BehaviorState());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.AddComponent(_d, new DeviceInfo { DeviceType = 650, Behavior = new FixedString64(BehaviorNames.DeviceDriverControls) });
            _w.AddComponent(_d, new NetworkIdentity { Value = NetId });
            _w.AddComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            _w.AddComponent(_d, new IsEmbarkedTag { VehicleEntity = _v, Seat = 6 });
        }

        public void Dispose() => _w.Dispose();

        private void Set(DriveControl dc) { if (_w.HasComponent<DriveControl>(_d)) _w.SetComponent(_d, dc); else _w.AddComponent(_d, dc); }

        private DebugPrimitive[] Frame()
        {
            _buf.EndFrame(0f);
            _sys.Execute(_w, 0f);
            var frame = _buf.GetFrame();
            for (int i = 0; i < frame.Length; i++)
                if (HudScopes.IsScope(in frame[i])) return frame.Slice(i + 1, frame[i].HudScopeCount).ToArray();
            Assert.Equal(0, frame.Length);
            return Array.Empty<DebugPrimitive>();
        }

        private static List<string> Texts(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Text).Select(p => p.TextContent.ToString()).ToList();

        private static DebugPrimitive TextAt(DebugPrimitive[] run, string text, float y)
        {
            foreach (var p in run) if (p.Shape == DebugPrimitiveShape.Text && p.TextContent.ToString() == text && Math.Abs(p.TextY - y * K) < 1f) return p;
            throw new Xunit.Sdk.XunitException($"no text '{text}' at y {y}: [{string.Join(" | ", Texts(run))}]");
        }

        private static DebugPrimitive[] Boxes(DebugPrimitive[] run) => run.Where(p => p.Shape == DebugPrimitiveShape.Box2D && !PanelButtons.Is(p)).ToArray();

        private static PanelButtonState Chip(DebugPrimitive[] run, int element) => run.Where(p => PanelButtons.Is(p)).Single(b => b.PanelElement == element).PanelState;

        /// <summary>The bar fill at <paramref name="y"/> (mockup px): its width share of the 148-px inner bar, or 0 when there is none.</summary>
        private static float Share(DebugPrimitive[] run, float y)
        {
            var fill = Boxes(run).Where(b => Math.Abs(b.BoxCenterY - (y + DriverControlsHudGizmo.BarH / 2f) * K) < 1.5f && b.BoxExtentX * 2f < (DriverControlsHudGizmo.BarW - 1f) * K).ToArray();
            return fill.Length == 0 ? 0f : fill[0].BoxExtentX * 2f / ((DriverControlsHudGizmo.BarW - 2f) * K);
        }

        /// <summary>The gear box (0…5) drawn gold.</summary>
        private static int GoldGear(DebugPrimitive[] run)
        {
            var gold = Boxes(run).Where(b => b.FillColor.Equals(DriverControlsHudGizmo.Gold) && Math.Abs(b.BoxCenterY - (DriverControlsHudGizmo.GearY + 11f) * K) < 1.5f).ToArray();
            if (gold.Length == 0) return -1;
            return (int)MathF.Round((gold[0].BoxCenterX / K - DriverControlsHudGizmo.GearX - 12f) / DriverControlsHudGizmo.GearPitch);
        }

        [Fact]
        public void CE4748_Panel22_DrivingInD_EngineAndLightsOn_TheBarsTheGearTheSpeedTheChips()
        {
            Set(new DriveControl { Throttle = 0.6f, Steer = 0.25f, Gear = 0, Engine = 1, Lights = 1, Operated = 1 });
            var run = Frame();
            Assert.Equal(DriverControlsHudGizmo.Green, TextAt(run, "ON", 70).Color);    // ENGINE ON
            Assert.Equal(DriverControlsHudGizmo.Gold, TextAt(run, "ON", 89).Color);     // LIGHTS ON
            var speed = TextAt(run, "42 km/h", 78);
            Assert.Equal(DriverControlsHudGizmo.Gold, speed.Color);
            Assert.Equal((640 - 40) * K, speed.TextX, 1);
            Assert.Equal(0.6f, Share(run, DriverControlsHudGizmo.ThrottleY), 2);
            Assert.Equal(0f, Share(run, DriverControlsHudGizmo.BrakeY));
            Assert.Equal(0, GoldGear(run));                                              // D
            var marker = Boxes(run).Single(b => b.FillColor.Equals(DriverControlsHudGizmo.Gold) && Math.Abs(b.BoxCenterY - (DriverControlsHudGizmo.SteerY + 7.5f) * K) < 1.5f);
            Assert.Equal((320f - 0.25f * 80f) * K, marker.BoxCenterX, 1);                // + left ⇒ left of centre
            Assert.Equal(PanelButtonState.Lit, Chip(run, DriverControlsChannels.Engine));
            Assert.Equal(PanelButtonState.Lit, Chip(run, DriverControlsChannels.Lights));
            Assert.Equal(PanelButtonState.Normal, Chip(run, DriverControlsChannels.Horn));
            foreach (var p in run) Assert.Equal(DebugTraceLayers.DeviceHud, p.DebugLayer);
        }

        [Fact]
        public void CE4748_Panel23_EngineOff_TheThrottleAndTheGearStripGrey()
        {
            _w.SetComponent(_v, new SimVelocity());
            Set(new DriveControl { Throttle = 0.5f, Gear = 0, Engine = 0, Operated = 1 });
            var run = Frame();
            Assert.Equal(DriverControlsHudGizmo.Grey, TextAt(run, "OFF", 70).Color);
            TextAt(run, "0 km/h", 78);
            Assert.Equal(-1, GoldGear(run));                                             // no gear lit
            Assert.Contains(Boxes(run), b => b.FillColor.Equals(DriverControlsHudGizmo.Grey) && Math.Abs(b.BoxCenterY - (DriverControlsHudGizmo.ThrottleY + 4f) * K) < 1.5f);
            Assert.Equal(PanelButtonState.Normal, Chip(run, DriverControlsChannels.Engine));
        }

        [Fact]
        public void CE4748_Panel24_Reversing_BrakingAndTheHornHeld()
        {
            Set(new DriveControl { Brake = 0.8f, Steer = -0.4f, Gear = -1, Engine = 1, Horn = 1, Operated = 1 });
            var run = Frame();
            Assert.Equal(1, GoldGear(run));                                              // R
            Assert.Equal(0.8f, Share(run, DriverControlsHudGizmo.BrakeY), 2);
            Assert.Contains(Boxes(run), b => b.FillColor.Equals(DriverControlsHudGizmo.Red));
            Assert.Equal(PanelButtonState.Lit, Chip(run, DriverControlsChannels.Horn));
            Assert.Equal(PanelButtonState.Normal, Chip(run, DriverControlsChannels.Lights));
        }

        [Fact]
        public void CE4748_NotOperated_NoAuthority_AnotherType_DrawNothing()
        {
            Set(new DriveControl { Engine = 1, Operated = 1 });
            Assert.NotEmpty(Frame());
            _w.SetAuthority<BehaviorState>(_d, false);
            Assert.Empty(Frame());
            _w.SetAuthority<BehaviorState>(_d, true);
            _w.SetComponent(_d, new DeviceInfo { DeviceType = 643, Behavior = new FixedString64(BehaviorNames.DeviceDesignator) });
            Assert.Empty(Frame());
            _w.SetComponent(_d, new DeviceInfo { DeviceType = 650, Behavior = new FixedString64(BehaviorNames.DeviceDriverControls) });
            _w.SetComponent(_d, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Fps, Epoch = 2 });
            Assert.Empty(Frame());
        }

        [Fact]
        public void CE4748_ASteadyFrame_AllocatesNothing_AndTheSpeedIsInvariantUnderCsCz()
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ");
            try
            {
                _w.SetComponent(_v, new SimVelocity { Linear = new Vector3(36f / 3.6f, 27f / 3.6f, 0f) });
                Set(new DriveControl { Throttle = 0.3f, Engine = 1, Operated = 1 });
                Assert.Contains("45 km/h", Texts(Frame()));   // the ground speed of (36, 27) km/h
                Frame();
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 20; i++) { _buf.EndFrame(0f); _sys.Execute(_w, 0f); }
                Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = culture; }
        }
    }
}

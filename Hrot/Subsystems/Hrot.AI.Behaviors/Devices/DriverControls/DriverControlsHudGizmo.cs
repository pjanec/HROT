using System;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Hrot.Map.Definitions.Behavior;
// the gizmo primitive's string (GizmoMap.Contracts), not Fdp.Core's
using HudText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.AI.Behaviors.Devices.DriverControls
{
    /// <summary>
    /// ⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21, mockup <c>docs/designs/devices/mockups/devices-hud-driver.svg</c> panels
    /// 22–24) — the DRIVER CONTROLS' HUD: one stateless projector on the BRAIN (as every device HUD), inside the device's <c>HudScope</c>, keyed by
    /// <see cref="DeviceHuds.IsVisible"/>. Draws the status block (ENGINE, LIGHTS), SPEED (the host vehicle's ground speed), the THROTTLE and BRAKE bars, the GEAR
    /// strip D · R · N · 1 · 2 · 3, the STEER marker and the chips ENGINE · LIGHTS · HORN through <see cref="HudPanel.Button"/> (lit = on / held). Engine off ⇒
    /// the throttle bar and the gear strip grey. Reads <see cref="DriveControl"/> on the device and the host's <see cref="SimVelocity"/>; writes nothing.
    /// <para>⭐ 0 B per steady frame: constant texts built once, the speed kept until its whole km/h changes; numbers invariant (R-4221). Layout: the mockup's
    /// numbers (a 640 × 360 frame) × <see cref="K"/>.</para>
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), Hud = true)]
    public sealed class DriverControlsHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        public const float MockupWidth = 640f, MockupHeight = 360f;
        public const float K = ViewCanvas.Width / MockupWidth;
        /// <summary>The bars (mockup px): left, width, the throttle's and the brake's top.</summary>
        public const float BarX = 40f, BarW = 150f, ThrottleY = 238f, BrakeY = 262f, BarH = 8f;
        /// <summary>The gear strip (mockup px): left, top, box size, pitch.</summary>
        public const float GearX = 40f, GearY = 296f, GearW = 24f, GearH = 22f, GearPitch = 28f;
        /// <summary>The steer track: its centre line y and half length (mockup px).</summary>
        public const float SteerY = 336f, SteerHalf = 80f;

        public static readonly Rgba32 Gold = new(255, 215, 0), Green = new(91, 208, 106), Red = new(255, 59, 48), Grey = new(138, 138, 150), White = new(255, 255, 255),
            Title = new(200, 200, 208), Label = new(160, 160, 170);
        private static readonly Rgba32 Track = new(0, 0, 0, 153), Black = new(0, 0, 0);
        private const byte L = DebugTraceLayers.DeviceHud;

        private static readonly HudText Name = new("DRIVER CONTROLS"), EngineLabel = new("ENGINE"), LightsLabel = new("LIGHTS"), On = new("ON"), Off = new("OFF"),
            SpeedLabel = new("SPEED"), ThrottleLabel = new("THROTTLE"), BrakeLabel = new("BRAKE"), GearLabel = new("GEAR");
        private static readonly HudText[] GearTexts = BuildGears();
        private static readonly FixedString64 Behavior = new(BehaviorNames.DeviceDriverControls);

        private static HudText[] BuildGears()
        {
            var t = new HudText[DriveGears.Positions];
            for (int i = 0; i < t.Length; i++) t[i] = new HudText(DriveGears.Labels[i]);
            return t;
        }

        private static Vector2 P(float x, float y) => new(x * K, y * K);

        public bool IsGloballyEnabled(ISimulationView view) => true;
        public bool IsEntityVisible(ISimulationView view, Entity entity) => DeviceHuds.IsVisible(view, entity, in Behavior);

        private int _kmh = int.MinValue;
        private HudText _speed;

        /// <summary>The host vehicle's ground speed, km/h (0 when the device sits in nothing or the host has no velocity).</summary>
        public static float SpeedKmh(EntityRepository w, Entity device)
        {
            if (!w.IsComponentTypeRegistered<IsEmbarkedTag>() || !w.HasComponent<IsEmbarkedTag>(device)) return 0f;
            var host = w.GetComponentRO<IsEmbarkedTag>(device).VehicleEntity;
            if (host.IsNull || !w.IsAlive(host) || !w.IsComponentTypeRegistered<SimVelocity>() || !w.HasComponent<SimVelocity>(host)) return 0f;
            var v = w.GetComponentRO<SimVelocity>(host).Linear;
            return MathF.Sqrt(v.X * v.X + v.Y * v.Y) * 3.6f;
        }

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            var w = (EntityRepository)view;
            var dc = w.IsComponentTypeRegistered<DriveControl>() && w.HasComponent<DriveControl>(entity) ? w.GetComponentRO<DriveControl>(entity) : new DriveControl { Engine = 1 };
            bool engine = dc.Engine != 0, lights = dc.Lights != 0;

            // status, top-left
            draw.EmitRaw(ViewCanvas.Text(40 * K, 50 * K, Name, Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, 70 * K, EngineLabel, Label, 11 * K, L));
            draw.EmitRaw(ViewCanvas.Text(100 * K, 70 * K, engine ? On : Off, engine ? Green : Grey, 13 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, 89 * K, LightsLabel, Label, 11 * K, L));
            draw.EmitRaw(ViewCanvas.Text(100 * K, 89 * K, lights ? On : Off, lights ? Gold : Grey, 13 * K, L, style: GizmoTextStyle.HaloBold));

            // speed, top-right
            int kmh = (int)MathF.Round(SpeedKmh(w, entity));
            if (kmh != _kmh) { _kmh = kmh; _speed = new HudText(kmh.ToString(CultureInfo.InvariantCulture) + " km/h"); }   // only when the whole km/h changes
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 40) * K, 50 * K, SpeedLabel, Label, 11 * K, L, ViewCanvasAlign.Right));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 40) * K, 78 * K, _speed, Gold, 24 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));

            // the pedals
            Bar(draw, ThrottleY, ThrottleLabel, MathF.Max(0f, dc.Throttle), engine ? Green : Grey);
            Bar(draw, BrakeY, BrakeLabel, dc.Brake, Red);

            // the gear strip
            draw.EmitRaw(ViewCanvas.Text(GearX * K, (GearY - 6f) * K, GearLabel, Label, 11 * K, L));
            int current = DriveGears.PositionOf(dc.Gear);
            for (int i = 0; i < DriveGears.Positions; i++)
            {
                bool on = i == current && engine;
                float x = GearX + i * GearPitch;
                draw.EmitRaw(ViewCanvas.Rect(P(x, GearY), new Vector2(GearW, GearH) * K, on ? Gold : Track, on ? Gold : Grey, 1f * K, L));
                draw.EmitRaw(ViewCanvas.Text((x + GearW / 2f) * K, (GearY + 16f) * K, GearTexts[i], on ? Black : engine ? White : Grey, 12 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            }

            // the steer marker (+ left ⇒ left of centre)
            float cx = MockupWidth / 2f;
            draw.EmitRaw(ViewCanvas.Line(P(cx - SteerHalf, SteerY), P(cx + SteerHalf, SteerY), White, 1.4f * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(cx, SteerY - 5f), P(cx, SteerY + 5f), White, 1.4f * K, L));
            float mx = cx - Math.Clamp(dc.Steer, -1f, 1f) * SteerHalf;
            draw.EmitRaw(ViewCanvas.Rect(P(mx - 4f, SteerY + 4f), new Vector2(8f, 7f) * K, Gold, Black, 1f * K, L));

            DrawChips(draw, view, entity, in dc);
        }

        private static void Bar(IDebugDrawBuilder draw, float y, in HudText label, float share, Rgba32 fill)
        {
            draw.EmitRaw(ViewCanvas.Text(BarX * K, (y - 6f) * K, label, Label, 11 * K, L));
            draw.EmitRaw(ViewCanvas.Rect(P(BarX, y), new Vector2(BarW, BarH) * K, Track, Grey, 1f * K, L));
            float s = Math.Clamp(share, 0f, 1f);
            if (s > 0f) draw.EmitRaw(ViewCanvas.Rect(P(BarX + 1f, y + 1f), new Vector2((BarW - 2f) * s, BarH - 2f) * K, fill, default, 0f, L));
        }

        // ── the chips through HudPanel: ENGINE · LIGHTS · HORN, right-aligned on the designator's row ─────────────────────────────────────

        public const float ChipRight = MockupWidth - 34f, ChipY = MockupHeight - 64f, ChipH = 22f, ChipGap = 6f;

        private sealed class Chips
        {
            public long Type = long.MinValue;
            public readonly HudText[] Labels = new HudText[DriverControlsChannels.Count];
            public readonly HudText[] Badges = new HudText[DriverControlsChannels.Count];
            public readonly ushort[] Keys = new ushort[DriverControlsChannels.Count];
            public readonly float[] Widths = new float[DriverControlsChannels.Count];
        }

        private static readonly string[] DefaultNames = { "ENGINE", "LIGHTS", "HORN" };
        private Chips _chips = new();

        private Chips ChipsOf(ISimulationView view, Entity entity)
        {
            long type = view is EntityRepository w && w.HasComponent<DeviceInfo>(entity) ? w.GetComponentRO<DeviceInfo>(entity).DeviceType : 0;
            var c = _chips;
            if (c.Type == type) return c;
            c = new Chips { Type = type };
            Fdp.Toolkit.Tkb.Domain.DeviceDefDto? dto = null;
            if (view is EntityRepository rw && rw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
                && rw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null)
                dto = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>();
            for (int i = 0; i < DriverControlsChannels.Count; i++)
            {
                var el = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, i);
                string name = el?.Name ?? DefaultNames[i];
                c.Labels[i] = new HudText(name);
                c.Badges[i] = HudPanel.Badge(el?.Hotkey);
                c.Keys[i] = HudPanel.HotkeyCode(el?.Hotkey);
                c.Widths[i] = Rangefinder.RangefinderHudGizmo.TextWidth(name, 11.5f) + 34f;
            }
            _chips = c;
            return c;
        }

        /// <summary>A chip is lit while its function is on: ENGINE running, LIGHTS on, HORN held.</summary>
        public static PanelButtonState StateOf(in DriveControl dc, int button) => button switch
        {
            DriverControlsChannels.Engine => dc.Engine != 0 ? PanelButtonState.Lit : PanelButtonState.Normal,
            DriverControlsChannels.Lights => dc.Lights != 0 ? PanelButtonState.Lit : PanelButtonState.Normal,
            DriverControlsChannels.Horn => dc.Horn != 0 ? PanelButtonState.Lit : PanelButtonState.Normal,
            _ => PanelButtonState.Normal,
        };

        private void DrawChips(IDebugDrawBuilder draw, ISimulationView view, Entity entity, in DriveControl dc)
        {
            var c = ChipsOf(view, entity);
            float xx = ChipRight;
            for (int i = DriverControlsChannels.Count - 1; i >= 0; i--)
            {
                float wi = c.Widths[i];
                xx -= wi;
                HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, i, P(xx, ChipY), new Vector2(wi, ChipH) * K, c.Labels[i], c.Badges[i], StateOf(in dc, i), c.Keys[i], L);
                xx -= ChipGap;
            }
        }
    }
}

using System;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Hrot.Map.Definitions.Behavior;
// the gizmo primitive's string (GizmoMap.Contracts), not Fdp.Core's
using HudText = Fdp.Toolkit.Diagnostics.Gizmos.FixedString32;

namespace Hrot.AI.Behaviors.Devices.Rifle
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-190 / D-196, mockup <c>mockups/devices-hud-rifle.svg</c> panels 33–36) — THE RIFLE
    /// DEVICE's HUD: one stateless projector on the BRAIN (as every device HUD), drawn only in a view BOUND to the device (<see cref="DeviceHuds.IsVisible"/>).
    /// <para>It draws the BORE-LINE crosshair at the view's centre (white while SAFE, red when the lever would fire), the title, MODE (SAFE amber · SINGLE green · AUTO red),
    /// SHOTS (gold), STEADY (its bar green &lt; 1 mil, amber &lt; 2, red above, and the mils) and the chips TRIGGER (badge LMB — no hotkey: the station's WEAPON mode gives
    /// it the left button) · MODE (Y) through <see cref="HudPanel.Button"/> (TRIGGER lit while held). The WEAPON / POINT banner and the hover are the STATION's
    /// (<c>VirtualPanelAdapter</c>), never the device's. Reads <see cref="RifleState"/>; writes nothing.</para>
    /// <para>⭐ 0 B per steady frame: constant texts built once, numbers formatted on the stack and kept until they change, every number invariant (R-4221).
    /// Layout: the mockup's own numbers (a 640 × 360 frame) × <see cref="K"/> on the <see cref="ViewCanvas"/>.</para>
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), Hud = true)]
    public sealed class RifleHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        public const float MockupWidth = 640f, MockupHeight = 360f;
        public const float K = ViewCanvas.Width / MockupWidth;
        /// <summary>STEADY's bands (mils): green below the first, amber below the second, red above; the bar is full at <see cref="SteadyFullMils"/>.</summary>
        public const float SteadyGoodMils = 1f, SteadyWarnMils = 2f, SteadyFullMils = 3f;

        private const byte L = DebugTraceLayers.DeviceHud;

        public static readonly Rgba32 White = new(255, 255, 255), Gold = new(255, 215, 0), Red = new(255, 59, 48), Good = new(91, 208, 106), Warn = new(242, 192, 51);
        public static readonly Rgba32 Title = new(200, 200, 208), Label = new(160, 160, 170), BarRim = new(138, 138, 150);
        private static readonly Rgba32 Halo = new(0, 0, 0, 153), BarFill = new(0, 0, 0, 153);

        private static readonly HudText Name = new("RIFLE"), ModeLabel = new("MODE"), ShotsLabel = new("SHOTS"), SteadyLabel = new("STEADY");
        private static readonly HudText[] ModeTexts = { new("SAFE"), new("SINGLE"), new("AUTO") };
        private static readonly FixedString64 Behavior = new(BehaviorNames.DeviceRifle);

        private static Vector2 P(float x, float y) => new(x * K, y * K);

        /// <summary>The colour of the MODE lever's text (and of the crosshair: white on SAFE).</summary>
        public static Rgba32 ModeColour(byte mode) => mode switch { RifleModes.Single => Good, RifleModes.Auto => Red, _ => Warn };

        /// <summary>STEADY's colour by its bands.</summary>
        public static Rgba32 SteadyColour(float mils) => mils < SteadyGoodMils ? Good : mils < SteadyWarnMils ? Warn : Red;

        public bool IsGloballyEnabled(ISimulationView view) => true;

        /// <summary>R7-3 — the device TYPE (its behaviour is the rifle's), operated, and this node holds its brain's authority (the one rule).</summary>
        public bool IsEntityVisible(ISimulationView view, Entity entity) => DeviceHuds.IsVisible(view, entity, in Behavior);

        private struct Cached { public int Key; public bool Set; public HudText Text; }
        private Cached _shots, _steady;

        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            var st = UnitMemory.GetInView<RifleState>(view, entity);
            byte mode = st.Mode < RifleModes.Positions ? st.Mode : RifleModes.Safe;
            // ⭐ CE-3512 (RW-8) — the lever position the weapon lacks reads SAFE: show what the device PUBLISHES (WeaponDeviceAim.Mode, the effective mode), not the lever
            if (view.HasComponent<WeaponDeviceAim>(entity) && view.GetComponentRO<WeaponDeviceAim>(entity).Mode is var eff && eff < RifleModes.Positions) mode = eff;
            DrawCrosshair(draw, mode == RifleModes.Safe ? White : Red);

            draw.EmitRaw(ViewCanvas.Text(40 * K, 46 * K, Name, Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, 66 * K, ModeLabel, Label, 11 * K, L));
            draw.EmitRaw(ViewCanvas.Text(92 * K, 66 * K, ModeTexts[mode], ModeColour(mode), 13 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, 85 * K, ShotsLabel, Label, 11 * K, L));
            draw.EmitRaw(ViewCanvas.Text(92 * K, 85 * K, ShotsText(st.Shots), Gold, 13 * K, L, style: GizmoTextStyle.HaloBold));
            DrawSteady(draw, st.Steadiness);
            DrawChips(draw, view, entity, in st);
        }

        // ── the chips: TRIGGER (LMB) · MODE (Y), right-aligned as every device's ─────────────────────────────────────────────────────

        public const float ChipRight = MockupWidth - 34f, ChipY = MockupHeight - 64f, ChipH = 22f, ChipGap = 6f;

        /// <summary>A chip's width (mockup px): its label at 11.5 px + 34 (the label's margin and the key box) — the one device chip measure.</summary>
        public static float ChipWidth(string name) => Rangefinder.RangefinderHudGizmo.TextWidth(name, 11.5f) + 34f;

        private sealed class Chips
        {
            public long Type = long.MinValue;
            public HudText TriggerLabel, ModeLabel, TriggerBadge, ModeBadge;
            public ushort ModeKey;
            public float TriggerW, ModeW;
        }
        private Chips _chips = new();

        private Chips ChipsOf(ISimulationView view, Entity entity)
        {
            long type = view is EntityRepository w && w.IsComponentTypeRegistered<DeviceInfo>() && w.HasComponent<DeviceInfo>(entity) ? w.GetComponentRO<DeviceInfo>(entity).DeviceType : 0;
            var c = _chips;
            if (c.Type == type) return c;
            c = new Chips { Type = type };
            Fdp.Toolkit.Tkb.Domain.DeviceDefDto? dto = null;
            if (view is EntityRepository rw && rw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
                && rw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null)
                dto = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>();
            var trig = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, RifleChannels.Trigger);
            var lever = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch, RifleChannels.SwitchMode);
            string tn = trig?.Name ?? "TRIGGER", mn = lever?.Name ?? "MODE";
            c.TriggerLabel = new HudText(tn); c.ModeLabel = new HudText(mn);
            c.TriggerBadge = HudPanel.Badge("LMB");                 // the station's WEAPON mode: the left button is the trigger (no hotkey of its own)
            c.ModeBadge = HudPanel.Badge(lever?.Hotkey); c.ModeKey = HudPanel.HotkeyCode(lever?.Hotkey);
            c.TriggerW = ChipWidth(tn); c.ModeW = ChipWidth(mn);
            _chips = c;
            return c;
        }

        private void DrawChips(IDebugDrawBuilder draw, ISimulationView view, Entity entity, in RifleState st)
        {
            var c = ChipsOf(view, entity);
            float right = ChipRight;
            float modeX = right - c.ModeW;
            HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch, RifleChannels.SwitchMode, P(modeX, ChipY), new Vector2(c.ModeW, ChipH) * K, c.ModeLabel,
                            c.ModeBadge, PanelButtonState.Normal, c.ModeKey, L);
            float trigX = modeX - ChipGap - c.TriggerW;
            HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, RifleChannels.Trigger, P(trigX, ChipY), new Vector2(c.TriggerW, ChipH) * K, c.TriggerLabel,
                            c.TriggerBadge, st.TriggerHeld != 0 ? PanelButtonState.Lit : PanelButtonState.Normal, 0, L);
        }

        // ── the parts ───────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>The bore line at the centre: three arms (left, right, down) 34–80 px off it and a small cross on it — the mockup's.</summary>
        private static void DrawCrosshair(IDebugDrawBuilder draw, Rgba32 c)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            HLine(draw, cx - 80, cy, cx - 34, cy, c, 1.6f); HLine(draw, cx + 34, cy, cx + 80, cy, c, 1.6f);
            HLine(draw, cx, cy + 34, cx, cy + 80, c, 1.6f);
            HLine(draw, cx - 6, cy, cx + 6, cy, c, 1.2f); HLine(draw, cx, cy - 6, cx, cy + 6, c, 1.2f);
        }

        /// <summary>STEADY under the status (x 40, y 100): its word, a 150-px bar filled to the mils over <see cref="SteadyFullMils"/>, the mils after it.</summary>
        private void DrawSteady(IDebugDrawBuilder draw, float mils)
        {
            const float bx = 40, by = 100, bw = 150;
            var c = SteadyColour(mils);
            draw.EmitRaw(ViewCanvas.Text(bx * K, (by + 10) * K, SteadyLabel, Label, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Rect(P(bx + 52, by + 2), new Vector2(bw, 9) * K, BarFill, BarRim, 0.8f * K, L));
            float f = Math.Clamp(mils / SteadyFullMils, 0f, 1f);
            if (f > 0f) draw.EmitRaw(ViewCanvas.Rect(P(bx + 53, by + 3), new Vector2((bw - 2) * f, 7) * K, c, default, 0f, L));
            draw.EmitRaw(ViewCanvas.Text((bx + 58 + bw) * K, (by + 11) * K, SteadyText(mils), c, 11 * K, L, style: GizmoTextStyle.HaloBold));
        }

        private static void HLine(IDebugDrawBuilder draw, float x1, float y1, float x2, float y2, Rgba32 c, float w)
        {
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), Halo, (w + 2.2f) * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), c, w * K, L));
        }

        // ── numbers: invariant (R-4221), on the stack, kept until they change (0 B) ──────────────────────────────────────────────

        private HudText ShotsText(uint shots)
        {
            int n = (int)Math.Min(shots, 99999u);
            if (_shots.Set && _shots.Key == n) return _shots.Text;
            Span<char> s = stackalloc char[8];
            if (!n.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            _shots = new Cached { Key = n, Set = true, Text = new HudText(s[..len]) };
            return _shots.Text;
        }

        /// <summary>"0.4 mil" — one decimal.</summary>
        private HudText SteadyText(float mils)
        {
            int tenths = (int)MathF.Round(MathF.Max(0f, MathF.Min(mils, 999f)) * 10f);
            if (_steady.Set && _steady.Key == tenths) return _steady.Text;
            Span<char> s = stackalloc char[16];
            float v = tenths / 10f;
            if (!v.TryFormat(s, out int len, "0.0", CultureInfo.InvariantCulture)) len = 0;
            " mil".AsSpan().CopyTo(s[len..]); len += 4;
            _steady = new Cached { Key = tenths, Set = true, Text = new HudText(s[..len]) };
            return _steady.Text;
        }
    }
}

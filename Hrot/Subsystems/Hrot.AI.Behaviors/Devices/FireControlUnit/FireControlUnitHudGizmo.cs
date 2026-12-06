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

namespace Hrot.AI.Behaviors.Devices.FireControlUnit
{
    /// <summary>
    /// Simulated devices SD-S4 (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-100 / D-128 / D-178 / D-179, mockup <c>mockups/devices-hud-sight.svg</c> panels 7a-7d, 8, 9, 10) -
    /// THE LAUNCHER SIGHT UNIT's HUD: one stateless projector on the BRAIN (as every device HUD), run by <c>StatelessGizmoSystem</c> inside a <c>HudScope</c> for the device's
    /// network id, so only a view BOUND to it draws it; keyed by <see cref="DeviceHuds.IsVisible"/>.
    /// <para>It draws the round eyepiece (the view darkened outside it; the whole field dimmed while OFF / TEST), the mil reticle true to the optic's field (white, gold while
    /// the round flies), the name, the phase chip (one colour per phase: OFF grey, TEST amber, STANDBY blue, ARMED green, GUIDING red), MISSILES n (amber at 0), the READY lamp, the
    /// one message line (SIGHT OFF, SELF-TEST with its bar, ARM TO FIRE, NO MISSILE, MISSILE 1 READY, IN FLIGHT with the time of flight) and the chips POWER, ARM, FIRE, VIEW through
    /// <see cref="HudPanel.Button"/> (lit = set, greyed = refused now). In the MISSILE view (VIEW pressed in flight, D-178) it keeps the status and chips, drops the optic and the
    /// reticle (the picture is the round's) and draws the AIM ring: where the shooter's sight line is relative to the round's heading, with its offset in degrees.
    /// Reads <see cref="FireControlUnitState"/> (<c>UnitMemory.GetInView</c>), the weapon's state and the sim time; writes nothing.</para>
    /// <para>0 B per steady frame: constant texts built once, each number formatted on the stack and kept until it changes; every number invariant (R-4221).
    /// Layout: the mockup's own numbers (a 460 x 259 frame) x <see cref="K"/> on the <see cref="ViewCanvas"/>; the compass and the unit lines of the mockup are the station's.</para>
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), Hud = true)]
    public sealed class FireControlUnitHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        /// <summary>The mockup frame in its own pixels; canvas = mockup x <see cref="K"/>.</summary>
        public const float MockupWidth = 460f, MockupHeight = 259f;

        /// <summary>Mockup pixels to canvas pixels.</summary>
        public const float K = ViewCanvas.Width / MockupWidth;

        /// <summary>The eyepiece radius (mockup px): 0.47 of the frame height.</summary>
        public const float EyeRadius = MockupHeight * 0.47f;

        /// <summary>Strips the eyepiece's dark area is cut into (the circle's edge is a polyline through them).</summary>
        public const int MaskStrips = 48;

        /// <summary>The chase camera's field (degrees) the AIM ring is scaled by - the station's default field while the view rides the round (the optic's own zoom is dropped).</summary>
        public const float ChaseFovDegrees = 60f;

        /// <summary>The chip row (mockup px): its right edge, top and height (the one <see cref="HudPanel"/> look at its reference 20 px) and the gap between chips.</summary>
        public const float ChipRight = MockupWidth - 14f, ChipY = MockupHeight - 38f, ChipH = 20f, ChipGap = 3f;

        private const byte L = DebugTraceLayers.DeviceHud;

        public static readonly Rgba32 White = new(255, 255, 255), Gold = new(255, 215, 0), Good = new(91, 208, 106), Warn = new(242, 192, 51), Bad = new(230, 85, 85),
            Blue = new(90, 169, 255), Grey = new(160, 160, 170), Title = new(200, 200, 208), LampOff = new(42, 42, 46);
        private static readonly Rgba32 Halo = new(0, 0, 0, 153), Mask = new(0, 0, 0, 237), Black = new(0, 0, 0), BarFill = new(0, 0, 0, 191), ChipFill = new(0, 0, 0, 178),
            Rim = new(138, 138, 150);

        private static readonly HudText Name = new("ATGM SIGHT - TOW"), MissilesWord = new("MISSILES"), ReadyWord = new("READY"), AimWord = new("AIM"), StickWord = new("STICK");
        private static readonly HudText[] PhaseTexts = { new("OFF"), new("TEST"), new("STANDBY"), new("ARMED"), new("GUIDING") };
        private static readonly string[] PhaseNames = { "OFF", "TEST", "STANDBY", "ARMED", "GUIDING" };
        /// <summary>The phase chip's width (mockup px): its word at 11.5 px plus 18 - computed once (no string per frame).</summary>
        private static readonly float[] PhaseWidths = Array.ConvertAll(PhaseNames, n => RangefinderTextWidth(n, 11.5f) + 18f);
        private static readonly HudText SightOff = new("SIGHT OFF"), SightOffHint = new("press POWER to switch on"), SelfTest = new("SELF-TEST"),
            ArmToFire = new("ARM TO FIRE"), ArmHint = new("FIRE is refused until armed"), NoMissile = new("NO MISSILE"), NoMissileHint = new("the weapon holds no round"),
            FireHint = new("FIRE launches - look to aim"), Reloading = new("RELOADING"), ReloadingHint = new("the next round is loading"), NotDeployed = new("NOT DEPLOYED"),
            NotDeployedHint = new("the weapon is stowed"), Paused = new("PAUSED"), PausedHint = new("FIRE is refused in pause"), Launching = new("LAUNCHING"),
            LaunchingHint = new("waiting for the weapon"), FlightHint = new("hold crosshair on the target");
        private static readonly FixedString64 Behavior = new(BehaviorNames.DeviceFireControlUnit);

        private static Vector2 P(float x, float y) => new(x * K, y * K);

        /// <summary>The colour of a phase: the chip, and nothing else, carries it (D-93).</summary>
        public static Rgba32 PhaseColour(FireControlPhase phase)
            => phase switch { FireControlPhase.Test => Warn, FireControlPhase.Standby => Blue, FireControlPhase.Armed => Good, FireControlPhase.Guiding => Bad, _ => Grey };

        // -- keying ---------------------------------------------------------------------------------------------------------------------
        public bool IsGloballyEnabled(ISimulationView view) => true;

        /// <summary>R7-3 - the device TYPE (its behaviour is the unit's), operated, and this node holds its brain's authority (the one rule).</summary>
        public bool IsEntityVisible(ISimulationView view, Entity entity)
            => DeviceHuds.IsVisible(view, entity, in Behavior) && UnitMemory.GetInView<FireControlUnitState>(view, entity).Profile != 2;   // SD-S4c - the CONTROL-UNIT profile has its own HUD (ControlUnitHudGizmo)

        // -- the texts kept until their number changes ------------------------------------------------------------------------------------
        private struct Cached
        {
            public int Key;
            public bool Set;
            public HudText Text;
        }

        private Cached _missiles, _flight, _test, _aim, _stick;

        // -- the HUD --------------------------------------------------------------------------------------------------------------------
        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            var st = UnitMemory.GetInView<FireControlUnitState>(view, entity);
            var c = ChipsOf(view, entity);
            var w = view as EntityRepository;
            double now = w != null ? Fdp.Toolkit.Combat.HitModel.Now(w) : 0d;
            bool live = w == null || Fdp.Toolkit.Replication.Attributes.FormAttributes.TimeAdvances(w);
            bool missileView = st.ViewFromRound != 0 && st.Phase == FireControlPhase.Guiding && st.Flying != 0;
            bool off = st.Phase == FireControlPhase.Off, test = st.Phase == FireControlPhase.Test;

            if (!missileView)
            {
                DrawOptic(draw, off ? 0.55f : test ? 0.35f : 0f);
                if (!off && !test) DrawReticle(draw, st.Phase == FireControlPhase.Guiding && !c.HasStick ? Gold : White, c.MilPx);
            }

            DrawStatus(draw, in st, c.Title);
            DrawLamp(draw, st.Ready != 0);
            if (c.HasStick && st.Phase == FireControlPhase.Guiding && st.Flying != 0) DrawStick(draw, st.Stick0, st.Stick1);
            if (missileView && w != null) DrawAim(draw, w, entity, in st, now);
            else DrawMessage(draw, w, in st, c, now, live);
            DrawChips(draw, c, in st, w != null ? DeviceSensors.ChipState(w, entity) : PanelButtonState.Normal);
        }

        // -- the status: name, phase chip, missiles (top-left) -----------------------------------------------------------------------------
        private void DrawStatus(IDebugDrawBuilder draw, in FireControlUnitState st, in HudText title)
        {
            draw.EmitRaw(ViewCanvas.Text(24 * K, 82 * K, title, Title, 11 * K, L, style: GizmoTextStyle.HaloBold));
            var c = PhaseColour(st.Phase);
            var word = PhaseTexts[(int)st.Phase % PhaseTexts.Length];
            float cw = PhaseWidths[(int)st.Phase % PhaseWidths.Length];
            draw.EmitRaw(ViewCanvas.Rect(P(24, 89), new Vector2(cw, 20) * K, ChipFill, c, 1.4f * K, L));
            draw.EmitRaw(ViewCanvas.Text((24 + cw / 2f) * K, 103 * K, word, c, 11.5f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(24 * K, 126 * K, MissilesWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text(80 * K, 126 * K, MissilesText(st.Missiles), st.Missiles > 0 ? White : Warn, 12 * K, L, style: GizmoTextStyle.HaloBold));
        }

        /// <summary>The READY lamp top-right (its centre at the frame's right - 24, 82), its word to its left: lit - a glow over a dark halo disc and the green dot.</summary>
        private static void DrawLamp(IDebugDrawBuilder draw, bool on)
        {
            var at = P(MockupWidth - 24, 82);
            if (on)
            {
                draw.EmitRaw(ViewCanvas.Disc(at, 9 * K, new Rgba32(0, 0, 0, 230), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 9 * K, new Rgba32(91, 208, 106, 71), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 5 * K, Good, Black, 1f * K, L));
            }
            else draw.EmitRaw(ViewCanvas.Disc(at, 5 * K, LampOff, Grey, 1.2f * K, L));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 36) * K, 86 * K, ReadyWord, on ? Good : Grey, 11 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));
        }

        // -- the message line (bottom-centre) ---------------------------------------------------------------------------------------------
        private void DrawMessage(IDebugDrawBuilder draw, EntityRepository? w, in FireControlUnitState st, Chips c, double now, bool live)
        {
            const float cx = MockupWidth / 2f;
            switch (st.Phase)
            {
                case FireControlPhase.Off:
                    Line(draw, SightOff, Grey, SightOffHint, Title);
                    break;
                case FireControlPhase.Test:
                    {
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 78) * K, SelfTest, Warn, 21 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
                        float fraction = c.TestSeconds > 0f ? 1f - st.TestLeft / c.TestSeconds : 1f;
                        draw.EmitRaw(ViewCanvas.Rect(P(cx - 90, MockupHeight - 66), new Vector2(180, 8) * K, BarFill, Rim, 1f * K, L));
                        float f = Math.Clamp(fraction, 0f, 1f);
                        if (f > 0f) draw.EmitRaw(ViewCanvas.Rect(P(cx - 90, MockupHeight - 66), new Vector2(180 * f, 8) * K, Warn, default, 0f, L));
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 46) * K, SecondsText(st.TestLeft), Title, 11 * K, L, ViewCanvasAlign.Centre));
                        break;
                    }
                case FireControlPhase.Standby:
                    if (st.Missiles > 0) Line(draw, ArmToFire, Blue, ArmHint, Title);
                    else Line(draw, NoMissile, Warn, NoMissileHint, Title);
                    break;
                case FireControlPhase.Armed:
                    if (st.Ready != 0) draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 62) * K, Ready1, Gold, 21 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
                    else if (w != null && FireControlUnitBehavior.Reloading(w, st.Weapon)) Line(draw, Reloading, Warn, ReloadingHint, Title);
                    else if (w != null && !FireControlUnitBehavior.Deployed(w, st.Weapon)) Line(draw, NotDeployed, Warn, NotDeployedHint, Title);
                    else if (!live) Line(draw, Paused, Warn, PausedHint, Title);
                    else Line(draw, Launching, Warn, LaunchingHint, Title);
                    if (st.Ready != 0) draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 46) * K, FireHint, Title, 11 * K, L, ViewCanvasAlign.Centre));
                    break;
                case FireControlPhase.Guiding:
                    if (st.Flying == 0) Line(draw, Launching, Bad, LaunchingHint, Title);
                    else
                    {
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 62) * K, FlightText(now - st.LaunchedAt), Bad, 21 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
                        var sub = c.HasStick ? StickText(st.Stick0, st.Stick1) : FlightHint;
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 46) * K, sub, Title, 11 * K, L, ViewCanvasAlign.Centre));
                    }
                    break;
            }
        }

        private static void Line(IDebugDrawBuilder draw, in HudText big, Rgba32 bigColour, in HudText sub, Rgba32 subColour)
        {
            draw.EmitRaw(ViewCanvas.Text(MockupWidth / 2f * K, (MockupHeight - 62) * K, big, bigColour, 21 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(MockupWidth / 2f * K, (MockupHeight - 46) * K, sub, subColour, 11 * K, L, ViewCanvasAlign.Centre));
        }

        // -- the missile's view (panel 10): the AIM ring and its degrees line ------------------------------------------------------------
        private void DrawAim(IDebugDrawBuilder draw, EntityRepository w, Entity entity, in FireControlUnitState st, double now)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 62) * K, FlightText(now - st.LaunchedAt), Bad, 21 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            if (!AimOffset(in st, out float bearing, out float elevation))
            {
                draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 46) * K, FlightHint, Title, 11 * K, L, ViewCanvasAlign.Centre));
                return;
            }
            float pxPerDeg = MockupHeight / ChaseFovDegrees;
            float rx = Math.Clamp(cx + bearing * pxPerDeg, cx - 0.9f * cx, cx + 0.9f * cx), ry = Math.Clamp(cy - elevation * pxPerDeg, cy - 0.85f * cy, cy + 0.85f * cy);
            draw.EmitRaw(ViewCanvas.Disc(P(rx, ry), 9 * K, default, Halo, 3.4f * K, L));
            draw.EmitRaw(ViewCanvas.Disc(P(rx, ry), 9 * K, default, Gold, 1.6f * K, L));
            draw.EmitRaw(ViewCanvas.Disc(P(rx, ry), 1.5f * K, Gold, default, 0f, L));
            draw.EmitRaw(ViewCanvas.Text((rx + 13) * K, (ry - 6) * K, AimWord, Gold, 10.5f * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 46) * K, AimText(bearing, elevation), Title, 11 * K, L, ViewCanvasAlign.Centre));
        }

        /// <summary>Where the shooter's sight line is relative to the round's heading: degrees right (+) / left (-) and up (+) / down (-). SD-S4b: the MUSCLE computes it where the round is
        /// (<c>GuidedFlight.AimBearing10</c>, tenths of a degree) and the unit copies it into its memory - the brain never reads a round, so this works on a cluster. False while no round flies.</summary>
        public static bool AimOffset(in FireControlUnitState st, out float bearing, out float elevation)
        {
            bearing = st.FlightBearing10 / 10f; elevation = st.FlightElevation10 / 10f;
            return st.Flying != 0;
        }
        // -- the chips through HudPanel (D-122 / D-128): POWER, ARM, FIRE, VIEW, right-aligned -------------------------------------------------
        private static readonly string[] DefaultNames = { "POWER", "ARM", "FIRE", "VIEW" };   // with no TKB type (a bare rail): the channel's own name

        /// <summary>A chip's width (mockup px): its label at the chip height's size plus the label's margin and the key box (as <see cref="HudPanel.Button"/> sizes them).</summary>
        public static float ChipWidth(string name) => RangefinderTextWidth(name, 10.5f * ChipH / HudPanel.ReferenceHeight) + 34f * ChipH / 22f;

        private sealed class Chips
        {
            public long Type = long.MinValue;
            public HudText Title = Name;
            public float MilPx = FireControlUnitHudGizmo.MilPx;
            public float TestSeconds = FireControlUnitBehavior.TestSeconds;
            public bool HasStick;
            /// <summary>⭐ The chips drawn: the four channels, + SENSOR when the type has it (appended last, mockup devices-hud-sensor.svg panel 36).</summary>
            public int Count = FireControlUnitChannels.Count;
            public readonly HudText[] Labels = new HudText[FireControlUnitChannels.Count + 1];
            public readonly HudText[] Badges = new HudText[FireControlUnitChannels.Count + 1];
            public readonly ushort[] Keys = new ushort[FireControlUnitChannels.Count + 1];
            public readonly float[] Widths = new float[FireControlUnitChannels.Count + 1];
        }

        private Chips _chips = new();

        /// <summary>The chips' labels and hotkeys from the device's TKB type (D-142 / D-124) - built once per type (allocates then, never per frame).</summary>
        private Chips ChipsOf(ISimulationView view, Entity entity)
        {
            long type = view is EntityRepository w && w.IsComponentTypeRegistered<DeviceInfo>() && w.HasComponent<DeviceInfo>(entity) ? w.GetComponentRO<DeviceInfo>(entity).DeviceType : 0;
            var c = _chips;
            if (c.Type == type) return c;
            c = new Chips { Type = type };
            Fdp.Toolkit.Tkb.Domain.DeviceDefDto? dto = null;
            if (view is EntityRepository rw && rw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
                && rw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null)
            {
                dto = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>();
                if (type != Hrot.Map.Common.TkbEntityTypes.Device_AtgmSight && !string.IsNullOrEmpty(t.Name))
                    c.Title = new HudText(t.Name.ToUpperInvariant());
            }
            if (dto != null)
            {
                c.TestSeconds = dto.TestSeconds;
                c.HasStick = dto.CountOf(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Axis) >= 2;
                if (dto.Magnifications.Count > 0)
                {
                    float fov = DeviceOptics.FovDegrees(dto.Magnifications[0]);
                    if (fov > 0f) c.MilPx = MockupHeight / (fov * 17.4533f);
                }
            }
            if (dto?.ButtonOf(DeviceSensors.ButtonName) == FireControlUnitChannels.Count) c.Count = FireControlUnitChannels.Count + 1;   // ⭐ the type's SENSOR (user 2026-11-30)
            for (int i = 0; i < c.Count; i++)
            {
                var el = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, i);
                string name = el?.Name ?? (i < DefaultNames.Length ? DefaultNames[i] : DeviceSensors.ButtonName);
                c.Labels[i] = new HudText(name);
                c.Badges[i] = HudPanel.Badge(el?.Hotkey);
                c.Keys[i] = HudPanel.HotkeyCode(el?.Hotkey);
                c.Widths[i] = ChipWidth(name);
            }
            _chips = c;
            return c;
        }

        /// <summary>A chip's state - the unit's own rules (<see cref="FireControlUnitBehavior.Tick"/>): POWER lit while on; ARM refused until STANDBY with a round, lit once
        /// armed; FIRE pressable only when READY; VIEW pressable only while the round flies, lit while its view is asked.</summary>
        public static PanelButtonState StateOf(in FireControlUnitState st, int button)
        {
            switch (button)
            {
                case FireControlUnitChannels.Power:
                    return st.Phase == FireControlPhase.Off ? PanelButtonState.Normal : PanelButtonState.Lit;
                case FireControlUnitChannels.Arm:
                    return st.Phase is FireControlPhase.Armed or FireControlPhase.Guiding ? PanelButtonState.Lit
                         : st.Phase == FireControlPhase.Standby && st.Missiles > 0 ? PanelButtonState.Normal : PanelButtonState.Disabled;
                case FireControlUnitChannels.Fire:
                    return st.Phase == FireControlPhase.Armed && st.Ready != 0 ? PanelButtonState.Normal : PanelButtonState.Disabled;
                case FireControlUnitChannels.View:
                    return st.Phase == FireControlPhase.Guiding && st.Flying != 0 ? st.ViewFromRound != 0 ? PanelButtonState.Lit : PanelButtonState.Normal : PanelButtonState.Disabled;
            }
            return PanelButtonState.Normal;
        }

        /// <summary>The left edge (mockup px) of chip <paramref name="i"/> for <paramref name="widths"/> (right-aligned, rails).</summary>
        public static float ChipLeft(int i, ReadOnlySpan<float> widths)
        {
            float xx = ChipRight;
            for (int j = widths.Length - 1; j >= i; j--) { xx -= widths[j]; if (j > i) xx -= ChipGap; }
            return xx;
        }

        private static void DrawChips(IDebugDrawBuilder draw, Chips c, in FireControlUnitState st, PanelButtonState sensor)
        {
            float xx = ChipRight;
            for (int i = c.Count - 1; i >= 0; i--)
            {
                float wi = c.Widths[i];
                xx -= wi;
                var state = i == FireControlUnitChannels.Count ? sensor : StateOf(in st, i);   // ⭐ SENSOR: lit while the optic is not in DAY
                HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, i, P(xx, ChipY), new Vector2(wi, ChipH) * K, c.Labels[i], c.Badges[i], state, c.Keys[i], L);
                xx -= ChipGap;
            }
        }

        /// <summary>SD-S4b (mockup panel 11) - the MCLOS STICK gauge: the deflection the device reads (axes 0 / 1), drawn above the chips.</summary>
        private static void DrawStick(IDebugDrawBuilder draw, float x, float y)
        {
            const float gx = MockupWidth - 96f, gy = MockupHeight - 128f, gs = 80f, cx = gx + gs / 2f, cy = gy + gs / 2f, r = gs / 2f - 8f;
            draw.EmitRaw(ViewCanvas.Rect(P(gx, gy), new Vector2(gs, gs) * K, new Rgba32(0, 0, 0, 153), Rim, 1f * K, L));
            HLine(draw, cx, gy + 6f, cx, gy + gs - 6f, Rim, 0.9f);
            HLine(draw, gx + 6f, cy, gx + gs - 6f, cy, Rim, 0.9f);
            draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), r * K, default, Rim, 0.8f * K, L));
            float sx = cx + Math.Clamp(x, -1f, 1f) * r, sy = cy - Math.Clamp(y, -1f, 1f) * r;
            HLine(draw, cx, cy, sx, sy, Gold, 1.4f);
            draw.EmitRaw(ViewCanvas.Disc(P(sx, sy), 5f * K, Gold, Black, 1f * K, L));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (gy - 5f) * K, StickWord, Title, 10.5f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
        }

        // -- the parts -----------------------------------------------------------------------------------------------------------------
        private static float RangefinderTextWidth(string text, float size) => Rangefinder.RangefinderHudGizmo.TextWidth(text, size);

        /// <summary>The eyepiece: everything outside the circle darkened - past the canvas too, so a letterboxed view is dark to its edges - and, while OFF or in TEST, the
        /// whole field dimmed by <paramref name="dim"/>. Outside the circle's span two big boxes; across it, per strip, the area above and below the edge (two triangles each).</summary>
        internal static void DrawOptic(IDebugDrawBuilder draw, float dim)
        {
            const float Far = 4000f, cx = MockupWidth / 2f, cy = MockupHeight / 2f, r = EyeRadius;
            draw.EmitRaw(ViewCanvas.Rect(P(-Far, -Far), P(cx - r + Far, 2 * Far), Mask, default, 0f, L));              // left of the circle's span
            draw.EmitRaw(ViewCanvas.Rect(P(cx + r, -Far), P(Far, 2 * Far), Mask, default, 0f, L));                      // right of it
            float prevX = cx - r, prevH = 0f;
            for (int i = 1; i <= MaskStrips; i++)
            {
                float x = cx - r * MathF.Cos(MathF.PI * i / MaskStrips);
                float h = Half(x - cx, r);
                draw.EmitRaw(ViewCanvas.Triangle(P(prevX, -Far), P(x, -Far), P(x, cy - h), Mask, L));
                draw.EmitRaw(ViewCanvas.Triangle(P(prevX, -Far), P(x, cy - h), P(prevX, cy - prevH), Mask, L));
                draw.EmitRaw(ViewCanvas.Triangle(P(prevX, cy + prevH), P(x, cy + h), P(x, Far), Mask, L));
                draw.EmitRaw(ViewCanvas.Triangle(P(prevX, cy + prevH), P(x, Far), P(prevX, Far), Mask, L));
                prevX = x; prevH = h;
            }
            if (dim > 0f) draw.EmitRaw(ViewCanvas.Rect(P(-Far, -Far), P(2 * Far, 2 * Far), new Rgba32(0, 0, 0, (byte)(dim * 255f)), default, 0f, L));
        }

        private static float Half(float dx, float r) => MathF.Abs(dx) >= r ? 0f : MathF.Sqrt(r * r - dx * dx);

        /// <summary>The mil reticle (mockup <c>reticle()</c>): a gapped cross (the lower arm stops above the message line), a centre dot and mil ticks every 5 mil to 25 - true to
        /// the optic's field: one mil is <paramref name="milPx"/> mockup px.</summary>
        private static void DrawReticle(IDebugDrawBuilder draw, Rgba32 c, float milPx)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                HLine(draw, cx + sgn * 6, cy, cx + sgn * 78, cy, c, 1.2f);
                HLine(draw, cx, cy + sgn * 6, cx, cy + (sgn > 0 ? 48 : -78), c, 1.2f);
            }
            for (int m = 5; m < 30; m += 5)
            {
                float d = m * milPx, half = m % 10 == 0 ? 4f : 2.5f;
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    HLine(draw, cx + sgn * d, cy - half, cx + sgn * d, cy + half, c, 1f);
                    if (sgn < 0 || d <= 48) HLine(draw, cx - half, cy + sgn * d, cx + half, cy + sgn * d, c, 1f);
                }
            }
            draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), 1.6f * K, c, Black, 0.8f * K, L));
        }

        /// <summary>One mil in mockup px: the frame's height over the optic's field in mils (10x: 5 degrees = 87 mil, about 3 px).</summary>
        public static readonly float MilPx = MockupHeight / (FireControlUnitBehavior.FovDegrees * 17.4533f);

        /// <summary>A line with the mockup's dark halo under it (2.2 px wider).</summary>
        private static void HLine(IDebugDrawBuilder draw, float x1, float y1, float x2, float y2, Rgba32 c, float w)
        {
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), Halo, (w + 2.2f) * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), c, w * K, L));
        }

        // -- numbers: invariant (R-4221), on the stack, kept until they change (0 B) ----------------------------------------------------
        private HudText MissilesText(int n)
        {
            if (_missiles.Set && _missiles.Key == n) return _missiles.Text;
            Span<char> s = stackalloc char[12];
            if (!n.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            _missiles = new Cached { Key = n, Set = true, Text = new HudText(s[..len]) };
            return _missiles.Text;
        }

        /// <summary>"MISSILE 1 READY" - constant: the unit is one-weapon; the count of the line is the round about to leave.</summary>
        private static readonly HudText Ready1 = new("MISSILE 1 READY");

        /// <summary>"IN FLIGHT  T+ 6.4 s" - the time of flight in tenths, kept until the tenth changes.</summary>
        private HudText FlightText(double seconds)
        {
            int tenths = (int)Math.Max(0d, seconds * 10d);
            if (_flight.Set && _flight.Key == tenths) return _flight.Text;
            Span<char> s = stackalloc char[32];
            "IN FLIGHT  T+ ".AsSpan().CopyTo(s);
            int at = 14;
            if (!(tenths / 10).TryFormat(s[at..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            at += len; s[at++] = '.'; s[at++] = (char)('0' + tenths % 10); s[at++] = ' '; s[at++] = 's';
            _flight = new Cached { Key = tenths, Set = true, Text = new HudText(s[..at]) };
            return _flight.Text;
        }

        /// <summary>"2.1 s" - the self-test's seconds left, in tenths, kept until the tenth changes.</summary>
        private HudText SecondsText(float seconds)
        {
            int tenths = (int)MathF.Ceiling(MathF.Max(0f, seconds) * 10f - 1e-4f);
            if (_test.Set && _test.Key == tenths) return _test.Text;
            Span<char> s = stackalloc char[16];
            if (!(tenths / 10).TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            s[len++] = '.'; s[len++] = (char)('0' + tenths % 10); s[len++] = ' '; s[len++] = 's';
            _test = new Cached { Key = tenths, Set = true, Text = new HudText(s[..len]) };
            return _test.Text;
        }

        /// <summary>"AIM  1.8 deg R - 0.6 deg U" - the offset of the shooter's sight line from the round's heading, in tenths of a degree.</summary>
        private HudText AimText(float bearing, float elevation)
        {
            int b = (int)MathF.Round(bearing * 10f), e = (int)MathF.Round(elevation * 10f);
            int key = b * 10007 + e;
            if (_aim.Set && _aim.Key == key) return _aim.Text;
            Span<char> s = stackalloc char[32];
            int at = 0;
            "AIM  ".AsSpan().CopyTo(s); at = 5;
            at = Tenths(s, at, Math.Abs(b)); " deg ".AsSpan().CopyTo(s[at..]); at += 5; s[at++] = b >= 0 ? 'R' : 'L';
            " - ".AsSpan().CopyTo(s[at..]); at += 3;
            at = Tenths(s, at, Math.Abs(e)); " deg ".AsSpan().CopyTo(s[at..]); at += 5; s[at++] = e >= 0 ? 'U' : 'D';
            _aim = new Cached { Key = key, Set = true, Text = new HudText(s[..at]) };
            return _aim.Text;
        }

        /// <summary>"turn  X +0.35 - Y +0.20" (mockup panel 11) - the stick's two axes in hundredths, invariant, 0 B on steady frames.</summary>
        private HudText StickText(float x, float y)
        {
            int ix = Math.Clamp((int)MathF.Round(x * 100f), -100, 100), iy = Math.Clamp((int)MathF.Round(y * 100f), -100, 100);
            int key = (ix + 200) * 1024 + (iy + 200);
            if (_stick.Set && _stick.Key == key) return _stick.Text;
            Span<char> s = stackalloc char[32];
            int at = 0;
            "turn  X ".AsSpan().CopyTo(s); at = 8;
            at = SignedHundredths(s, at, ix);
            " - Y ".AsSpan().CopyTo(s[at..]); at += 5;
            at = SignedHundredths(s, at, iy);
            _stick = new Cached { Key = key, Set = true, Text = new HudText(s[..at]) };
            return _stick.Text;
        }

        private static int SignedHundredths(Span<char> s, int at, int h)
        {
            s[at++] = h >= 0 ? '+' : '-';
            int a = Math.Abs(h);
            if (!(a / 100).TryFormat(s[at..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            at += len; s[at++] = '.';
            int rem = a % 100;
            s[at++] = (char)('0' + rem / 10);
            s[at++] = (char)('0' + rem % 10);
            return at;
        }

        private static int Tenths(Span<char> s, int at, int tenths)
        {
            if (!(tenths / 10).TryFormat(s[at..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            at += len; s[at++] = '.'; s[at++] = (char)('0' + tenths % 10);
            return at;
        }
    }
}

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
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-152 / D-154 / D-156 / D-157, sec 3.13g D-181, mockup <c>mockups/devices-hud-control.svg</c> panels 20, 21, 23) - THE
    /// CONTROL UNIT's HUD: the remote weapon station's console, one stateless projector on the BRAIN (as every device HUD) for the unit's CONTROL-UNIT profile (<see cref="FireControlUnitState.Profile"/> 2;
    /// the mounted sight unit keeps <see cref="FireControlUnitHudGizmo"/>), drawn only in a view BOUND to the device.
    /// <para>The view is the weapon's slaved sight head (<c>DeviceViewMode.WeaponSight</c>): the picture is NOT darkened (corner brackets only), the reticle at the centre IS the commanded line, and the GUN
    /// marker shows where the barrel actually points against it - the drives' lag made visible (it turns by the stick at once, the gun follows). Left column: the console's name, the phase chip (OFF grey, TEST
    /// amber, STANDBY blue, ARMED green), the weapon, AMMO (amber below a quarter of its load), AZ / EL of the ACTUAL aim, RANGE (measured by the muscle: AUTO, or the value HELD by RNG), then the MODE
    /// switch (SINGLE / BURST / AUTO - greyed for a launcher) and the RNG switch (AUTO / HOLD) through <see cref="HudPanel.Switch"/>. Top right: the lamp (READY green on the line, SLEWING amber until the gun is
    /// on it, FIRING red while the trigger is held, off when not ready), the view label and the ZOOM step. Bottom: the one message line and the six chips POWER, SELECT, ARM, FIRE, ZOOM, VIEW through
    /// <see cref="HudPanel.Button"/> (lit = set, greyed = refused now; VIEW is greyed: a gun has no flight).</para>
    /// Reads <see cref="FireControlUnitState"/> (<c>UnitMemory.GetInView</c>) and the sim clock; writes nothing. 0 B per steady frame: constant texts built once, each number formatted on the stack and
    /// kept until it changes; every number invariant (R-4221). Layout: the mockup's own numbers (a 640 x 360 frame) x <see cref="K"/> on the <see cref="ViewCanvas"/>.
    /// </summary>
    [GizmoProjector(typeof(DeviceInfo), typeof(PossessedBy), Hud = true)]
    public sealed class ControlUnitHudGizmo : IStatelessGizmo, IGizmoVisibilityPolicy
    {
        /// <summary>The mockup frame in its own pixels; canvas = mockup x <see cref="K"/>.</summary>
        public const float MockupWidth = 640f, MockupHeight = 360f;

        /// <summary>Mockup pixels to canvas pixels.</summary>
        public const float K = ViewCanvas.Width / MockupWidth;

        /// <summary>The chip row (mockup px): its right edge, top and height and the gap between chips.</summary>
        public const float ChipRight = MockupWidth - 14f, ChipY = MockupHeight - 50f, ChipH = 24f, ChipGap = 3f;

        /// <summary>SD-S4d (mockup 27): the aim chips' row (TRACK), above the command chips (mockup px).</summary>
        public const float AimRowY = ChipY - 30f;

        /// <summary>The MODE and RNG switches (mockup px): their left edge, top and height.</summary>
        public const float SwitchLeft = 78f, ModeY = 172f, RngY = 200f, SwitchH = 22f;

        /// <summary>The order the chips sit in (right-aligned): the element index of each - POWER SELECT ARM FIRE ZOOM VIEW.</summary>
        public static readonly int[] ChipOrder =
        {
            ControlUnitChannels.Power, ControlUnitChannels.Select, ControlUnitChannels.Arm, ControlUnitChannels.Fire, ControlUnitChannels.Zoom, ControlUnitChannels.View,
        };

        private const byte L = DebugTraceLayers.DeviceHud;

        private static readonly Rgba32 White = FireControlUnitHudGizmo.White, Gold = FireControlUnitHudGizmo.Gold, Good = FireControlUnitHudGizmo.Good, Warn = FireControlUnitHudGizmo.Warn,
            Bad = FireControlUnitHudGizmo.Bad, Grey = FireControlUnitHudGizmo.Grey, Title = FireControlUnitHudGizmo.Title, LampOff = FireControlUnitHudGizmo.LampOff;
        private static readonly Rgba32 Halo = new(0, 0, 0, 153), Black = new(0, 0, 0), BarFill = new(0, 0, 0, 191), ChipFill = new(0, 0, 0, 178), Rim = new(138, 138, 150), Dim = new(0, 0, 0, 140);

        private static readonly HudText[] PhaseTexts = { new("OFF"), new("TEST"), new("STANDBY"), new("ARMED"), new("GUIDING") };
        private static readonly string[] PhaseNames = { "OFF", "TEST", "STANDBY", "ARMED", "GUIDING" };
        private static readonly float[] PhaseWidths = Array.ConvertAll(PhaseNames, n => TextWidth(n, 12f) + 20f);
        private static readonly HudText WeaponWord = new("WEAPON"), AmmoWord = new("AMMO"), AimWord = new("AIM"), RangeWord = new("RANGE"), ModeWord = new("MODE"), RngWord = new("RNG"),
            ReadyWord = new("READY"), SlewingWord = new("SLEWING"), FiringWord = new("FIRING"), ViewWord = new("VIEW"), ViewSub = new("sight head, slaved"), ZoomWord = new("ZOOM"),
            GunWord = new("GUN"), LayHeld = new("LAY HELD"), SetInPause = new("set in pause"), NoReturn = new("--"), AutoNote = new("AUTO"), HeldNote = new("HELD"), NoReturnNote = new("no return"),
            ConsoleOff = new("CONSOLE OFF"), ConsoleOffHint = new("press POWER to switch on"), SelfTest = new("SELF-TEST"), ArmToFire = new("ARM TO FIRE"), ArmHint = new("FIRE is refused until armed"),
            NoAmmo = new("NO AMMO"), NoAmmoHint = new("the weapon holds no round"), ReadyToFire = new("READY TO FIRE"), HintSingle = new("one round per FIRE press"), HintBurst = new("one burst per FIRE press"),
            HintAuto = new("FIRE held fires, release stops"), GunSlewing = new("GUN SLEWING"), GunSlewingHint = new("gun turning onto the cross"), Firing = new("FIRING"), FiringHint = new("AUTO: FIRE held, release stops"),
            Reloading = new("RELOADING"), ReloadingHint = new("the next round is loading"), NotDeployed = new("NOT DEPLOYED"), NotDeployedHint = new("the weapon is stowed"),
            HeldInPause = new("FIRE HELD IN PAUSE"), HeldInPauseHint = new("MODE / RNG / ZOOM still act"),
            TrackingMsg = new("TRACKING"), TrackingHint = new("the gun follows the lead"), LockLost = new("LOCK LOST"), LockLostHint = new("TRACK to lock again"), LeadWord = new("LEAD"),
            UnderCrossWord = new("UNDER CROSS"), RangeHeldHint = new("RANGE re-lases at the cross - RNG -> AUTO follows it"),
            MissilesWord = new("MISSILES"), LockWord = new("LOCK"), FlightWord = new("FLIGHT"), GuideWord = new("GUIDE"), SeekerWord = new("SEEKER"), StickWord = new("STICK"),
            SearchWord = new("SEARCH"), LostWord = new("LOST"), NoLockWord = new("NO LOCK"), MissileWord = new("MISSILE"), MissileUnitWord = new("MISSILE UNIT"),
            SightOwnSub = new("through its own sight"), SeekerSub = new("through the round's seeker"), LaserNote = new("laser"), NoLockNote = new("no lock"), HandOverNote = new("-> SEEKER hands over"),
            LockedReady = new("LOCKED - READY TO FIRE"), LockedReadyHint = new("FIRE launches - seeker holds"), NoLockHint = new("GUIDE -> STICK or TRACK new"),
            NoLockUnlinkedHint = new("round flying to last seen"), StickLocked = new("STICK - TARGET LOCKED"), StickLockedHint = new("GUIDE -> SEEKER sends round"),
            StickControl = new("STICK CONTROL"), StickControlHint = new("steer stick - TRACK locks"), TrackTarget = new("TRACK TARGET"), TrackTargetHint = new("FIRE requires a lock"),
            NoMissile = new("NO MISSILE"), NoMissileHint = new("launcher empty"), InFlight = new("IN FLIGHT"), InFlightHint = new("seeker tracking target"),
            PausedWord = new("PAUSED"), PausedMissileHint = new("GUIDE / ZOOM / VIEW still act"), Zoom1x = new("1x");
        private static readonly HudText[] ModeNames = { new("SINGLE"), new("BURST"), new("AUTO") };
        private static readonly HudText[] RngNames = { new("AUTO"), new("HOLD") };
        private static readonly HudText[] GuideNames = { new("SEEKER"), new("STICK") };
        private static readonly float[] ModeWidths = Array.ConvertAll(new[] { "SINGLE", "BURST", "AUTO" }, n => TextWidth(n, 10.5f) + 14f);
        private static readonly float[] RngWidths = Array.ConvertAll(new[] { "AUTO", "HOLD" }, n => TextWidth(n, 10.5f) + 14f);
        private static readonly float[] GuideWidths = Array.ConvertAll(new[] { "SEEKER", "STICK" }, n => TextWidth(n, 10.5f) + 14f);
        private static readonly float MissileViewWidth = TextWidth("VIEW  MISSILE", 11f) + 34f, MissileUnitViewWidth = TextWidth("VIEW  MISSILE UNIT", 11f) + 34f;
        private static readonly HudText[] ZoomTexts = Array.ConvertAll(FireControlUnitConsole.ZoomSteps, z => new HudText(((int)z).ToString(CultureInfo.InvariantCulture) + "x"));
        private static readonly FixedString64 Behavior = new(BehaviorNames.DeviceFireControlUnit);

        private static Vector2 P(float x, float y) => new(x * K, y * K);

        /// <summary>The text width (mockup px) of <paramref name="text"/> at <paramref name="size"/> - the rangefinder HUD's one measure.</summary>
        public static float TextWidth(string text, float size) => Rangefinder.RangefinderHudGizmo.TextWidth(text, size);

        // -- keying ---------------------------------------------------------------------------------------------------------------------
        public bool IsGloballyEnabled(ISimulationView view) => true;

        /// <summary>The device TYPE (its behaviour is the unit's), operated, this node holds its brain's authority (the one rule) - and the unit is in its CONTROL-UNIT profile.</summary>
        public bool IsEntityVisible(ISimulationView view, Entity entity)
            => DeviceHuds.IsVisible(view, entity, in Behavior) && UnitMemory.GetInView<FireControlUnitState>(view, entity).Profile == 2;

        // -- the texts kept until their number changes ------------------------------------------------------------------------------------
        private struct Cached
        {
            public long Key;
            public bool Set;
            public HudText Text;
        }

        private Cached _ammo, _aim, _range, _liveRange, _heldMsg, _test, _weapon, _target, _flight, _stickVal, _zoomMag;

        // -- per-type labels, key boxes and widths: built once per type (allocates then, never per frame) -----------------------------------
        private sealed class Labels
        {
            public long Type = long.MinValue;
            public readonly HudText[] Chip = new HudText[ControlUnitChannels.Count];
            public readonly HudText[] Badge = new HudText[ControlUnitChannels.Count];
            public readonly ushort[] Key = new ushort[ControlUnitChannels.Count];
            public readonly float[] Width = new float[ControlUnitChannels.Count];
            public HudText ModeBadge, RngBadge;
            public ushort ModeKey, RngKey;
            public bool HasRange;
            public HudText Name;
            public float ViewWidth;
        }

        private Labels _labels = new();

        private Labels LabelsOf(ISimulationView view, Entity entity)
        {
            long type = view is EntityRepository w && w.IsComponentTypeRegistered<DeviceInfo>() && w.HasComponent<DeviceInfo>(entity) ? w.GetComponentRO<DeviceInfo>(entity).DeviceType : 0;
            var c = _labels;
            if (c.Type == type) return c;
            c = new Labels { Type = type };
            Fdp.Toolkit.Tkb.Domain.DeviceDefDto? dto = null;
            string name = "RWS CONSOLE";
            if (view is EntityRepository rw && rw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
                && rw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null)
            {
                dto = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DeviceDefDto>();
                if (!string.IsNullOrEmpty(t.Name)) name = t.Name.ToUpperInvariant();
            }
            string[] defaults = { "POWER", "ARM", "FIRE", "VIEW", "SELECT", "ZOOM", "TRACK", "RANGE" };
            for (int i = 0; i < ControlUnitChannels.Count; i++)
            {
                var el = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, i);
                string label = el?.Name ?? defaults[i];
                c.Chip[i] = new HudText(label);
                c.Badge[i] = HudPanel.Badge(el?.Hotkey);
                c.Key[i] = HudPanel.HotkeyCode(el?.Hotkey);
                c.Width[i] = ChipWidth(label);
            }
            c.HasRange = dto?.ButtonOf("RANGE") == ControlUnitChannels.Range;
            var mode = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch, ControlUnitChannels.ModeSwitch);
            var rng = dto?.ElementAt(Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Switch, ControlUnitChannels.RngSwitch);
            c.ModeBadge = HudPanel.Badge(mode?.Hotkey); c.ModeKey = HudPanel.HotkeyCode(mode?.Hotkey);
            c.RngBadge = HudPanel.Badge(rng?.Hotkey); c.RngKey = HudPanel.HotkeyCode(rng?.Hotkey);
            c.Name = new HudText(name);
            c.ViewWidth = TextWidth("VIEW  " + name, 11f) + 34f;
            _labels = c;
            return c;
        }

        /// <summary>A chip's width (mockup px): its label at the chip height's size plus the label's margin and the key box (as <see cref="HudPanel.Button"/> sizes them).</summary>
        public static float ChipWidth(string name) => TextWidth(name, 10.5f * ChipH / HudPanel.ReferenceHeight) + 34f * ChipH / 22f;

        /// <summary>The left edge (mockup px) of chip <paramref name="i"/> (its place in <see cref="ChipOrder"/>) for the chips' <paramref name="widths"/> in that order (right-aligned).</summary>
        public static float ChipLeft(int i, ReadOnlySpan<float> widths)
        {
            float xx = ChipRight;
            for (int j = widths.Length - 1; j >= i; j--) { xx -= widths[j]; if (j > i) xx -= ChipGap; }
            return xx;
        }

        /// <summary>A chip's state - the unit's own rules (<see cref="FireControlUnitConsole.Tick"/>): POWER lit while on; SELECT needs a second weapon and a powered unit; ARM refused until STANDBY with a
        /// round, lit once armed; FIRE pressable only when READY (lit while the trigger is held); ZOOM once on; VIEW never (a gun has no flight).</summary>
        public static PanelButtonState StateOf(in FireControlUnitState st, int button, bool live = true)
        {
            bool powered = st.Phase >= FireControlPhase.Standby;
            bool guiding = st.Phase == FireControlPhase.Guiding;
            switch (button)
            {
                case ControlUnitChannels.Track:   // SD-S4d (D-174 / D-176 / D-180): lit while a lock is held; refused in a pause, while off, or in flight on an unlinked round
                    if (!powered || !live || (guiding && st.HasLink == 0)) return PanelButtonState.Disabled;
                    bool trackLit = st.LockState == LockTracker.Tracking && !(guiding && st.Guide == FireControlGuides.Seeker && st.FlightState == GuidedFlightState.NoLock);
                    return trackLit ? PanelButtonState.Lit : PanelButtonState.Normal;
                case ControlUnitChannels.Range:   // SD-S4d (D-181, panels 20-23 / 27 / 31-32): pressable on RNG HOLD while powered (device state, acts in pause too)
                    return powered && st.RngPos != 0 ? PanelButtonState.Normal : PanelButtonState.Disabled;
                case ControlUnitChannels.Power:
                    return st.Phase == FireControlPhase.Off ? PanelButtonState.Normal : PanelButtonState.Lit;
                case ControlUnitChannels.Select:
                    return powered && !guiding && st.Connected > 1 ? PanelButtonState.Normal : PanelButtonState.Disabled;
                case ControlUnitChannels.Arm:
                    return st.Phase is FireControlPhase.Armed ? PanelButtonState.Lit
                         : st.Phase == FireControlPhase.Standby && st.Missiles > 0 ? PanelButtonState.Normal : PanelButtonState.Disabled;
                case ControlUnitChannels.Fire:
                    return st.Phase == FireControlPhase.Armed && st.Ready != 0 ? (st.Trigger != 0 ? PanelButtonState.Lit : PanelButtonState.Normal) : PanelButtonState.Disabled;
                case ControlUnitChannels.Zoom:
                    return st.Phase == FireControlPhase.Off ? PanelButtonState.Disabled : PanelButtonState.Normal;
                case ControlUnitChannels.View:
                    if (st.IsMissileUnit != 0 && guiding && st.Flying != 0)
                        return st.ViewFromRound != 0 ? PanelButtonState.Lit : PanelButtonState.Normal;
                    return PanelButtonState.Disabled;
            }
            return PanelButtonState.Normal;
        }

        // -- the HUD --------------------------------------------------------------------------------------------------------------------
        public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
        {
            var st = UnitMemory.GetInView<FireControlUnitState>(view, entity);
            var w = view as EntityRepository;
            bool live = w == null || Fdp.Toolkit.Replication.Attributes.FormAttributes.TimeAdvances(w);
            var labels = LabelsOf(view, entity);
            if (st.IsMissileUnit != 0) { DrawMissileUnit(draw, w, labels, in st, live); return; }
            bool off = st.Phase == FireControlPhase.Off, test = st.Phase == FireControlPhase.Test;

            if (off || test) draw.EmitRaw(ViewCanvas.Rect(P(-4000, -4000), P(8000, 8000), new Rgba32(0, 0, 0, (byte)((off ? 0.55f : 0.35f) * 255f)), default, 0f, L));
            DrawBrackets(draw);
            if (!off && !test)
            {
                float fov = DeviceOptics.FovDegrees(FireControlUnitConsole.Magnification(st.Zoom));
                DrawReticle(draw, fov);
                DrawLock(draw, in st, fov);
                DrawGun(draw, in st, fov, live);
            }
            DrawStatus(draw, view, in st);
            DrawSwitches(draw, labels, in st, live);
            DrawLamp(draw, in st);
            DrawViewLabel(draw, labels);
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 14) * K, 124 * K, ZoomTexts[st.Zoom % ZoomTexts.Length], White, 13 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 14 - TextWidth("16x", 13f) - 6) * K, 124 * K, ZoomWord, Grey, 10.5f * K, L, ViewCanvasAlign.Right));
            DrawMessage(draw, w, in st, live);
            DrawChips(draw, labels, in st, live);
        }

        /// <summary>The weapon camera's frame: corner brackets only, nothing darkened.</summary>
        private static void DrawBrackets(IDebugDrawBuilder draw)
        {
            const float m = 14f;
            for (int sx = 0; sx <= 1; sx++)
                for (int sy = 0; sy <= 1; sy++)
                {
                    float px = m + sx * (MockupWidth - 2 * m), py = m + sy * (MockupHeight - 2 * m), dx = (sx == 0 ? 1 : -1) * 20f, dy = (sy == 0 ? 1 : -1) * 20f;
                    HLine(draw, px, py, px + dx, py, White, 1.4f);
                    HLine(draw, px, py, px, py + dy, White, 1.4f);
                }
        }

        // -- the status: name, phase chip, the weapon's lines (top-left) -----------------------------------------------------------------
        private void DrawStatus(IDebugDrawBuilder draw, ISimulationView view, in FireControlUnitState st)
        {
            var labels = _labels;
            draw.EmitRaw(ViewCanvas.Text(40 * K, 50 * K, labels.Name, Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
            var c = FireControlUnitHudGizmo.PhaseColour(st.Phase);
            int p = (int)st.Phase % PhaseTexts.Length;
            float cw = PhaseWidths[p];
            draw.EmitRaw(ViewCanvas.Rect(P(40, 58), new Vector2(cw, 22) * K, ChipFill, c, 1.4f * K, L));
            draw.EmitRaw(ViewCanvas.Text((40 + cw / 2f) * K, 74 * K, PhaseTexts[p], c, 12 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));

            draw.EmitRaw(ViewCanvas.Text(40 * K, 102 * K, WeaponWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text(108 * K, 102 * K, WeaponName(view, in st), White, 12 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, 120 * K, AmmoWord, Grey, 10.5f * K, L));
            bool low = st.MaxRounds > 0 && st.Missiles * 4 <= st.MaxRounds;
            draw.EmitRaw(ViewCanvas.Text(108 * K, 120 * K, AmmoText(st.Missiles), low || st.Missiles == 0 ? Warn : White, 12 * K, L, style: GizmoTextStyle.HaloBold));
            if (st.AimKnown != 0)
            {
                draw.EmitRaw(ViewCanvas.Text(40 * K, 138 * K, AimWord, Grey, 10.5f * K, L));
                draw.EmitRaw(ViewCanvas.Text(108 * K, 138 * K, AimText(st.AimAz, st.AimEl), Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
            }
            draw.EmitRaw(ViewCanvas.Text(40 * K, 156 * K, RangeWord, Grey, 10.5f * K, L));
            bool held = st.HeldRange > 0f;
            float range = held ? st.HeldRange : st.MeasuredRange;
            if (range > 0f)
            {
                var text = RangeText((int)MathF.Round(range));
                draw.EmitRaw(ViewCanvas.Text(108 * K, 156 * K, text, held ? Warn : White, 12 * K, L, style: GizmoTextStyle.HaloBold));
                draw.EmitRaw(ViewCanvas.Text((108 + TextWidth("0000 m", 12f) + 10) * K, 156 * K, held ? HeldNote : AutoNote, Grey, 10 * K, L));
                if (held)
                {
                    draw.EmitRaw(ViewCanvas.Text(190 * K, 156 * K, UnderCrossWord, Grey, 10.5f * K, L));
                    if (st.MeasuredRange > 0f)
                        draw.EmitRaw(ViewCanvas.Text(268 * K, 156 * K, LiveRangeText((int)MathF.Round(st.MeasuredRange)), Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
                    else
                        draw.EmitRaw(ViewCanvas.Text(268 * K, 156 * K, NoReturn, Grey, 12 * K, L, style: GizmoTextStyle.HaloBold));
                }
            }
            else
            {
                draw.EmitRaw(ViewCanvas.Text(108 * K, 156 * K, NoReturn, Grey, 12 * K, L, style: GizmoTextStyle.HaloBold));
                draw.EmitRaw(ViewCanvas.Text((108 + TextWidth("0000 m", 12f) + 10) * K, 156 * K, NoReturnNote, Grey, 10 * K, L));
            }
        }

        // -- the MODE and RNG switches (left column, D-157 / D-181) -----------------------------------------------------------------------
        private static void DrawSwitches(IDebugDrawBuilder draw, Labels labels, in FireControlUnitState st, bool live)
        {
            bool off = st.Phase == FireControlPhase.Off;
            draw.EmitRaw(ViewCanvas.Text(40 * K, (ModeY + 15) * K, ModeWord, Grey, 10.5f * K, L));
            float right = HudPanel.Switch(draw, ControlUnitChannels.ModeSwitch, P(SwitchLeft, ModeY), SwitchH * K, ModeNames, ModeScaled,
                                          st.FireMode % ModeNames.Length, labels.ModeBadge, st.PerPress != 0 ? PanelButtonState.Disabled : PanelButtonState.Normal, labels.ModeKey, L);
            if (!live && st.PerPress == 0) draw.EmitRaw(ViewCanvas.Text(right + 12 * K, (ModeY + 15) * K, SetInPause, Gold, 9.5f * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(40 * K, (RngY + 15) * K, RngWord, Grey, 10.5f * K, L));
            HudPanel.Switch(draw, ControlUnitChannels.RngSwitch, P(SwitchLeft, RngY), SwitchH * K, RngNames, RngScaled, st.RngPos % RngNames.Length,
                            labels.RngBadge, off ? PanelButtonState.Disabled : PanelButtonState.Normal, labels.RngKey, L);
        }

        private static readonly float[] ModeScaled = Array.ConvertAll(ModeWidths, v => v * K), RngScaled = Array.ConvertAll(RngWidths, v => v * K), GuideScaled = Array.ConvertAll(GuideWidths, v => v * K);

        // -- the lamp (top-right), the view label, the zoom -----------------------------------------------------------------------------
        private static void DrawLamp(IDebugDrawBuilder draw, in FireControlUnitState st)
        {
            bool on = st.Ready != 0;
            var word = st.Trigger != 0 ? FiringWord : !on ? ReadyWord : st.OnTarget != 0 ? ReadyWord : SlewingWord;
            var c = st.Trigger != 0 ? Bad : !on ? Grey : st.OnTarget != 0 ? Good : Warn;
            var at = P(MockupWidth - 50, 52);
            if (on)
            {
                draw.EmitRaw(ViewCanvas.Disc(at, 11 * K, new Rgba32(0, 0, 0, 115), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 10 * K, new Rgba32(c.R, c.G, c.B, 71), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 6 * K, c, Black, 1.5f * K, L));
            }
            else draw.EmitRaw(ViewCanvas.Disc(at, 6 * K, LampOff, Black, 1.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 62) * K, 57 * K, word, c, 12 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));
        }

        private static void DrawViewLabel(IDebugDrawBuilder draw, Labels labels)
        {
            float lw = labels.ViewWidth, lx = MockupWidth - 50 - lw + 38;
            draw.EmitRaw(ViewCanvas.Rect(P(lx, 68), new Vector2(lw, 20) * K, ChipFill, default, 0f, L));
            draw.EmitRaw(ViewCanvas.Text((lx + 8) * K, 82.5f * K, ViewWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text((lx + 40) * K, 82.5f * K, labels.Name, White, 11 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text((lx + lw) * K, 102 * K, ViewSub, Grey, 9.5f * K, L, ViewCanvasAlign.Right));
        }

        // -- the message line (bottom-centre) ---------------------------------------------------------------------------------------------
        private void DrawMessage(IDebugDrawBuilder draw, EntityRepository? w, in FireControlUnitState st, bool live)
        {
            const float cx = MockupWidth / 2f;
            switch (st.Phase)
            {
                case FireControlPhase.Off:
                    Line(draw, ConsoleOff, Grey, ConsoleOffHint, Title);
                    break;
                case FireControlPhase.Test:
                    {
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 100) * K, SelfTest, Warn, 25 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
                        float fraction = FireControlUnitConsole.TestSeconds > 0f ? 1f - st.TestLeft / FireControlUnitConsole.TestSeconds : 1f;
                        draw.EmitRaw(ViewCanvas.Rect(P(cx - 100, MockupHeight - 88), new Vector2(200, 8) * K, BarFill, Rim, 1f * K, L));
                        float f = Math.Clamp(fraction, 0f, 1f);
                        if (f > 0f) draw.EmitRaw(ViewCanvas.Rect(P(cx - 100, MockupHeight - 88), new Vector2(200 * f, 8) * K, Warn, default, 0f, L));
                        draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 66) * K, SecondsText(st.TestLeft), Title, 11.5f * K, L, ViewCanvasAlign.Centre));
                        break;
                    }
                case FireControlPhase.Standby:
                    if (st.Missiles > 0) Line(draw, ArmToFire, FireControlUnitHudGizmo.Blue, ArmHint, Title);
                    else Line(draw, NoAmmo, Warn, NoAmmoHint, Title);
                    break;
                default:
                    if (st.Ready != 0)
                    {
                        if (st.Trigger != 0) Line(draw, Firing, Bad, FiringHint, Title);
                        else if (st.OnTarget == 0) Line(draw, GunSlewing, Warn, GunSlewingHint, Title);
                        else if (st.LockState == LockTracker.Tracking) Line(draw, TrackingMsg, Good, TrackingHint, Title);   // SD-S4d (mockup 27): a lock held, the gun on the lead
                        else if (st.HeldRange > 0f) Line(draw, RangeHeldText((int)MathF.Round(st.HeldRange)), Warn, RangeHeldHint, Title);   // SD-S4d (mockup 32): RNG HOLD
                        else Line(draw, ReadyToFire, Gold, st.FireMode == 2 ? HintAuto : st.FireMode == 1 ? HintBurst : HintSingle, Title);
                    }
                    else if (st.LockState == LockTracker.Lost) Line(draw, LockLost, Bad, LockLostHint, Title);   // SD-S4d: fire is held until the next TRACK
                    else if (!live) Line(draw, HeldInPause, Warn, HeldInPauseHint, Title);
                    else if (w != null && FireControlUnitBehavior.Reloading(w, st.Weapon)) Line(draw, Reloading, Warn, ReloadingHint, Title);
                    else if (w != null && !FireControlUnitBehavior.Deployed(w, st.Weapon)) Line(draw, NotDeployed, Warn, NotDeployedHint, Title);
                    else Line(draw, NoAmmo, Warn, NoAmmoHint, Title);
                    break;
            }
        }

        private static void Line(IDebugDrawBuilder draw, in HudText big, Rgba32 bigColour, in HudText sub, Rgba32 subColour)
        {
            draw.EmitRaw(ViewCanvas.Text(MockupWidth / 2f * K, (MockupHeight - 100) * K, big, bigColour, 25 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text(MockupWidth / 2f * K, (MockupHeight - 80) * K, sub, subColour, 11.5f * K, L, ViewCanvasAlign.Centre));
        }

        // -- the chips through HudPanel (D-122 / D-128), right-aligned -----------------------------------------------------------------
        private static void DrawChips(IDebugDrawBuilder draw, Labels labels, in FireControlUnitState st, bool live)
        {
            // SD-S4d (mockups 20-23 / 27 / 31-32): the aim chips (TRACK, RANGE) sit in a row above the commands, so the six commands keep their place
            float aimX = ChipRight;
            if (labels.HasRange)
            {
                int r = ControlUnitChannels.Range;
                float wi = labels.Width[r];
                aimX -= wi;
                HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, r, P(aimX, AimRowY), new Vector2(wi, ChipH) * K, labels.Chip[r], labels.Badge[r], StateOf(in st, r, live), labels.Key[r], L);
                aimX -= ChipGap;
            }
            if (st.LockLossSeconds > 0f)
            {
                int t = ControlUnitChannels.Track;
                float wi = labels.Width[t];
                aimX -= wi;
                HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, t, P(aimX, AimRowY), new Vector2(wi, ChipH) * K, labels.Chip[t], labels.Badge[t], StateOf(in st, t, live), labels.Key[t], L);
            }
            float xx = ChipRight;
            for (int k = ChipOrder.Length - 1; k >= 0; k--)
            {
                int e = ChipOrder[k];
                float wi = labels.Width[e];
                xx -= wi;
                HudPanel.Button(draw, Fdp.Toolkit.Tkb.Domain.DeviceElementKind.Button, e, P(xx, ChipY), new Vector2(wi, ChipH) * K, labels.Chip[e], labels.Badge[e], StateOf(in st, e, live), labels.Key[e], L);
                xx -= ChipGap;
            }
        }

        // -- the reticle (the commanded line) and the GUN marker (the barrel) -------------------------------------------------------------
        private static void DrawReticle(IDebugDrawBuilder draw, float fovDegrees)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            float milPx = MockupHeight / (fovDegrees * 17.4533f);
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                HLine(draw, cx + sgn * 8, cy, cx + sgn * 110, cy, White, 1.2f);
                HLine(draw, cx, cy + sgn * 8, cx, cy + (sgn > 0 ? 62 : -110), White, 1.2f);
            }
            for (int m = 5; m < 30; m += 5)
            {
                float d = m * milPx, half = m % 10 == 0 ? 5f : 3f;
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    HLine(draw, cx + sgn * d, cy - half, cx + sgn * d, cy + half, White, 1f);
                    if (sgn < 0 || d <= 62) HLine(draw, cx - half, cy + sgn * d, cx + half, cy + sgn * d, White, 1f);
                }
            }
            draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), 1.8f * K, White, Black, 0.8f * K, L));
        }

        /// <summary>Where the barrel points against the cross (mockup px from the centre): the lay minus the actual aim, in degrees x the frame's pixels per degree (the cross is the lay).</summary>
        public static Vector2 GunOffset(in FireControlUnitState st, float fovDegrees) => OffsetOf(st.AimAz, st.AimEl, st.LayAz, st.LayEl, fovDegrees);

        /// <summary>Where a direction (<paramref name="az"/>, <paramref name="el"/>, radians) is against the cross - the sight's own line (<paramref name="layAz"/>, <paramref name="layEl"/>) - in mockup px from the
        /// frame's centre: to the right for clockwise of it, up for above it, clamped inside the frame (the GUN marker, the lock box and the LEAD pipper share this one rule).</summary>
        public static Vector2 OffsetOf(float az, float el, float layAz, float layEl, float fovDegrees)
        {
            float pxPerDeg = MockupHeight / MathF.Max(fovDegrees, 0.1f);
            const float Deg = 180f / MathF.PI;
            float dAz = layAz - az;
            while (dAz > MathF.PI) dAz -= 2f * MathF.PI;
            while (dAz < -MathF.PI) dAz += 2f * MathF.PI;
            float dx = Math.Clamp(dAz * Deg * pxPerDeg, -(MockupWidth / 2f - 40f), MockupWidth / 2f - 40f);
            float dy = Math.Clamp(-(el - layEl) * Deg * pxPerDeg, -(MockupHeight / 2f - 50f), MockupHeight / 2f - 50f);
            return new Vector2(dx, dy);
        }

        private static readonly Rgba32 LeadColour = new(95, 215, 240);

        /// <summary>
        /// SD-S4d (mockup 27): while a lock is held - the TRACKING box (green corners) on the target with its label "TGT n m", and the LEAD pipper (a cyan diamond, dotted from the target's middle) where the MUSCLE
        /// aims the round (<c>WeaponTaskStatus.AimPoint</c>, copied by the unit): ahead of a crossing target by the lead. Both are the unit's published angles against the cross; the HUD calculates nothing.
        /// </summary>
        private void DrawLock(IDebugDrawBuilder draw, in FireControlUnitState st, float fov)
        {
            if (st.LockState != LockTracker.Tracking || st.TargetNet == 0 || st.LayInit == 0) return;
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f, hw = 29f, hh = 17f, leg = 9f;
            var o = OffsetOf(st.TargetAz, st.TargetEl, st.LayAz, st.LayEl, fov);
            float bx = cx + o.X, by = cy + o.Y;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    float px = bx + sx * hw, py = by + sy * hh;
                    HLine(draw, px, py, px - sx * leg, py, Good, 1.8f);
                    HLine(draw, px, py, px, py - sy * leg, Good, 1.8f);
                }
            draw.EmitRaw(ViewCanvas.Text(bx * K, (by + hh + 14) * K, TargetText((int)MathF.Round(st.TargetRange)), Good, 10.5f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            if (st.LeadKnown == 0) return;
            var l = OffsetOf(st.LeadAz, st.LeadEl, st.LayAz, st.LayEl, fov);
            float lx = cx + l.X, ly = cy + l.Y;
            if (MathF.Abs(lx - bx) + MathF.Abs(ly - by) > 8f) HLine(draw, bx, by, lx, ly, LeadColour, 0.8f);
            const float d = 6f;
            HLine(draw, lx, ly - d, lx + d, ly, LeadColour, 1.4f);
            HLine(draw, lx + d, ly, lx, ly + d, LeadColour, 1.4f);
            HLine(draw, lx, ly + d, lx - d, ly, LeadColour, 1.4f);
            HLine(draw, lx - d, ly, lx, ly - d, LeadColour, 1.4f);
            draw.EmitRaw(ViewCanvas.Text((lx + 10) * K, (ly - 8) * K, LeadWord, LeadColour, 10 * K, L, style: GizmoTextStyle.HaloBold));
        }

        /// <summary>"TGT 620 m" - the locked target's range in whole metres.</summary>
        private HudText TargetText(int metres)
        {
            if (_target.Set && _target.Key == metres) return _target.Text;
            Span<char> s = stackalloc char[20];
            "TGT ".AsSpan().CopyTo(s);
            if (!metres.TryFormat(s[4..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            int at = 4 + len;
            s[at++] = ' '; s[at++] = 'm';
            _target = new Cached { Key = metres, Set = true, Text = new HudText(s[..at]) };
            return _target.Text;
        }

        private static void DrawGun(IDebugDrawBuilder draw, in FireControlUnitState st, float fov, bool live)
        {
            if (st.AimKnown == 0 || st.LayInit == 0) return;
            var o = GunOffset(in st, fov);
            float mx = MockupWidth / 2f + o.X, my = MockupHeight / 2f + o.Y;
            draw.EmitRaw(ViewCanvas.Disc(P(mx, my), 10 * K, default, Halo, 3.6f * K, L));
            draw.EmitRaw(ViewCanvas.Disc(P(mx, my), 10 * K, default, White, 1.5f * K, L));
            HLine(draw, mx - 5, my, mx + 5, my, White, 1f);
            HLine(draw, mx, my - 5, mx, my + 5, White, 1f);
            draw.EmitRaw(ViewCanvas.Text((mx + 13) * K, (my + 15) * K, GunWord, White, 10.5f * K, L, style: GizmoTextStyle.HaloBold));
            if (!live)
            {
                float tw = TextWidth("LAY HELD", 10f) + 12f;
                draw.EmitRaw(ViewCanvas.Rect(P(mx + 13, my + 19), new Vector2(tw, 15) * K, Dim, Gold, 1f * K, L));
                draw.EmitRaw(ViewCanvas.Text((mx + 13 + tw / 2f) * K, (my + 30) * K, LayHeld, Gold, 10 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            }
        }

        /// <summary>A line with the mockup's dark halo under it (2.2 px wider).</summary>
        private static void HLine(IDebugDrawBuilder draw, float x1, float y1, float x2, float y2, Rgba32 c, float w)
        {
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), Halo, (w + 2.2f) * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(x1, y1), P(x2, y2), c, w * K, L));
        }

        // -- numbers: invariant (R-4221), on the stack, kept until they change (0 B) ----------------------------------------------------
        private HudText AmmoText(int n)
        {
            if (_ammo.Set && _ammo.Key == n) return _ammo.Text;
            Span<char> s = stackalloc char[12];
            if (!n.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            _ammo = new Cached { Key = n, Set = true, Text = new HudText(s[..len]) };
            return _ammo.Text;
        }

        /// <summary>The selected weapon's type name (upper case), kept until the weapon's type changes; "--" with none.</summary>
        private HudText WeaponName(ISimulationView view, in FireControlUnitState st)
        {
            long type = 0;
            if (view is EntityRepository w && !st.Weapon.IsNull && w.IsAlive(st.Weapon) && w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(st.Weapon))
                type = (long)w.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(st.Weapon).TkbType;
            if (_weapon.Set && _weapon.Key == type) return _weapon.Text;
            string name = "--";
            if (type != 0 && view is EntityRepository rw && rw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()
                && rw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) && t != null && !string.IsNullOrEmpty(t.Name)) name = t.Name.ToUpperInvariant();
            _weapon = new Cached { Key = type, Set = true, Text = new HudText(name) };
            return _weapon.Text;
        }

        /// <summary>"312 m" - a range in whole metres.</summary>
        private HudText RangeText(int metres)
        {
            if (_range.Set && _range.Key == metres) return _range.Text;
            Span<char> s = stackalloc char[16];
            if (!metres.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            s[len++] = ' '; s[len++] = 'm';
            _range = new Cached { Key = metres, Set = true, Text = new HudText(s[..len]) };
            return _range.Text;
        }

        private HudText LiveRangeText(int metres)
        {
            if (_liveRange.Set && _liveRange.Key == metres) return _liveRange.Text;
            Span<char> s = stackalloc char[16];
            if (!metres.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            s[len++] = ' '; s[len++] = 'm';
            _liveRange = new Cached { Key = metres, Set = true, Text = new HudText(s[..len]) };
            return _liveRange.Text;
        }

        private HudText RangeHeldText(int metres)
        {
            if (_heldMsg.Set && _heldMsg.Key == metres) return _heldMsg.Text;
            Span<char> s = stackalloc char[28];
            "RANGE HELD ".AsSpan().CopyTo(s);
            if (!metres.TryFormat(s[11..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            int at = 11 + len;
            s[at++] = ' '; s[at++] = 'm';
            _heldMsg = new Cached { Key = metres, Set = true, Text = new HudText(s[..at]) };
            return _heldMsg.Text;
        }

        /// <summary>"AZ 047  EL +2.5" - the actual aim: the compass bearing (clockwise from north) in whole degrees and the elevation in tenths.</summary>
        private HudText AimText(float azimuth, float elevation)
        {
            const float Deg = 180f / MathF.PI;
            int bearing = (int)MathF.Round(90f - azimuth * Deg);
            bearing = ((bearing % 360) + 360) % 360;
            int tenths = (int)MathF.Round(elevation * Deg * 10f);
            long key = bearing * 100000L + tenths;
            if (_aim.Set && _aim.Key == key) return _aim.Text;
            Span<char> s = stackalloc char[24];
            "AZ ".AsSpan().CopyTo(s);
            s[3] = (char)('0' + bearing / 100); s[4] = (char)('0' + bearing / 10 % 10); s[5] = (char)('0' + bearing % 10);
            "  EL ".AsSpan().CopyTo(s[6..]);
            int at = 11;
            s[at++] = tenths < 0 ? '-' : '+';
            int a = Math.Abs(tenths);
            if (!(a / 10).TryFormat(s[at..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            at += len; s[at++] = '.'; s[at++] = (char)('0' + a % 10);
            _aim = new Cached { Key = key, Set = true, Text = new HudText(s[..at]) };
            return _aim.Text;
        }

        /// <summary>"1.4 s" - the self-test's seconds left, in tenths.</summary>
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

        // -- SD-S4d (mockups 28, 29, 30): the LOCK-ON MISSILE UNIT's HUD ----------------------------------------------------------------
        private void DrawMissileUnit(IDebugDrawBuilder draw, EntityRepository? w, Labels labels, in FireControlUnitState st, bool live)
        {
            bool off = st.Phase == FireControlPhase.Off, test = st.Phase == FireControlPhase.Test, guiding = st.Phase == FireControlPhase.Guiding;
            bool inMissileView = guiding && st.ViewFromRound != 0;
            float mag = st.CurrentZoomMag > 0f ? st.CurrentZoomMag : FireControlUnitConsole.Magnification(st.Zoom);
            float fov = inMissileView ? 60f : DeviceOptics.FovDegrees(mag);

            if (!inMissileView) FireControlUnitHudGizmo.DrawOptic(draw, off ? 0.55f : test ? 0.35f : 0f);
            else DrawBrackets(draw);

            if (!off && !test)
            {
                DrawReticle(draw, fov);
                if (inMissileView)
                {
                    if (st.Guide == FireControlGuides.Seeker) DrawSeekerRing(draw, st.SeekerHalfDeg, fov);
                    else DrawStickGauge(draw, st.Stick0, st.Stick1);
                    DrawMissileViewBoxes(draw, in st, fov);
                }
                else DrawLock(draw, in st, fov);
            }

            DrawMissileStatus(draw, w, labels, in st);
            DrawGuideSwitch(draw, labels, in st, live);
            DrawMissileLamp(draw, in st);
            DrawMissileViewLabel(draw, inMissileView);
            var zoomText = inMissileView ? Zoom1x : ZoomMagText((int)MathF.Round(mag));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 14) * K, 124 * K, zoomText, White, 13 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 14 - TextWidth("16x", 13f) - 6) * K, 124 * K, ZoomWord, Grey, 10.5f * K, L, ViewCanvasAlign.Right));
            DrawMissileMessage(draw, w, in st, live);
            DrawChips(draw, labels, in st, live);
        }

        private void DrawMissileStatus(IDebugDrawBuilder draw, EntityRepository? w, Labels labels, in FireControlUnitState st)
        {
            draw.EmitRaw(ViewCanvas.Text(40 * K, 50 * K, labels.Name, Title, 12 * K, L, style: GizmoTextStyle.HaloBold));
            var c = FireControlUnitHudGizmo.PhaseColour(st.Phase);
            int p = (int)st.Phase % PhaseTexts.Length;
            float cw = PhaseWidths[p];
            draw.EmitRaw(ViewCanvas.Rect(P(40, 58), new Vector2(cw, 22) * K, ChipFill, c, 1.4f * K, L));
            draw.EmitRaw(ViewCanvas.Text((40 + cw / 2f) * K, 74 * K, PhaseTexts[p], c, 12 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));

            draw.EmitRaw(ViewCanvas.Text(40 * K, 102 * K, MissilesWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text(108 * K, 102 * K, AmmoText(st.Missiles), st.Missiles == 0 ? Warn : White, 12 * K, L, style: GizmoTextStyle.HaloBold));

            draw.EmitRaw(ViewCanvas.Text(40 * K, 120 * K, LockWord, Grey, 10.5f * K, L));
            bool guiding = st.Phase == FireControlPhase.Guiding;
            bool seekerNoLock = guiding && st.Guide == FireControlGuides.Seeker && st.FlightState == GuidedFlightState.NoLock;
            var lockText = seekerNoLock ? NoLockWord : st.LockState == LockTracker.Tracking ? TrackingMsg : st.LockState == LockTracker.Lost ? LostWord : SearchWord;
            var lockCol = seekerNoLock ? Warn : st.LockState == LockTracker.Tracking ? Good : st.LockState == LockTracker.Lost ? Bad : White;
            draw.EmitRaw(ViewCanvas.Text(108 * K, 120 * K, lockText, lockCol, 12 * K, L, style: GizmoTextStyle.HaloBold));

            draw.EmitRaw(ViewCanvas.Text(40 * K, 138 * K, FlightWord, Grey, 10.5f * K, L));
            if (guiding)
            {
                double now = w != null ? Fdp.Toolkit.Combat.HitModel.Now(w) : st.LastNow;
                float elapsed = (float)Math.Max(0.0, now - st.LaunchedAt);
                draw.EmitRaw(ViewCanvas.Text(108 * K, 138 * K, FlightTimeText(elapsed), White, 12 * K, L, style: GizmoTextStyle.HaloBold));
            }
            else draw.EmitRaw(ViewCanvas.Text(108 * K, 138 * K, NoReturn, Title, 12 * K, L, style: GizmoTextStyle.HaloBold));

            if (!guiding || st.ViewFromRound == 0)
            {
                draw.EmitRaw(ViewCanvas.Text(40 * K, 156 * K, RangeWord, Grey, 10.5f * K, L));
                float r = st.LockState == LockTracker.Tracking && st.TargetRange > 0f ? st.TargetRange : st.MeasuredRange;
                if (r > 0f)
                {
                    draw.EmitRaw(ViewCanvas.Text(108 * K, 156 * K, RangeText((int)MathF.Round(r)), White, 12 * K, L, style: GizmoTextStyle.HaloBold));
                    draw.EmitRaw(ViewCanvas.Text((108 + TextWidth("0000 m", 12f) + 10) * K, 156 * K, LaserNote, Grey, 10 * K, L));
                }
                else draw.EmitRaw(ViewCanvas.Text(108 * K, 156 * K, NoReturn, Grey, 12 * K, L, style: GizmoTextStyle.HaloBold));
            }
        }

        private static void DrawGuideSwitch(IDebugDrawBuilder draw, Labels labels, in FireControlUnitState st, bool live)
        {
            bool disabled = st.Phase == FireControlPhase.Off || st.HasLink == 0;
            draw.EmitRaw(ViewCanvas.Text(40 * K, (ModeY + 15) * K, GuideWord, Grey, 10.5f * K, L));
            float right = HudPanel.Switch(draw, ControlUnitChannels.GuideSwitch, P(SwitchLeft, ModeY), SwitchH * K, GuideNames, GuideScaled,
                                          st.Guide % GuideNames.Length, labels.ModeBadge, disabled ? PanelButtonState.Disabled : PanelButtonState.Normal, labels.ModeKey, L);
            if (!live && !disabled)
                draw.EmitRaw(ViewCanvas.Text(right + 12 * K, (ModeY + 15) * K, SetInPause, Gold, 9.5f * K, L, style: GizmoTextStyle.HaloBold));
            else if (st.Phase == FireControlPhase.Guiding && st.Guide == FireControlGuides.Seeker && st.FlightState == GuidedFlightState.NoLock)
                draw.EmitRaw(ViewCanvas.Text(right + 12 * K, (ModeY + 15) * K, NoLockNote, Gold, 9.5f * K, L, style: GizmoTextStyle.HaloBold));
            else if (st.Phase == FireControlPhase.Guiding && st.Guide == FireControlGuides.Stick && st.LockState == LockTracker.Tracking)
                draw.EmitRaw(ViewCanvas.Text(right + 12 * K, (ModeY + 15) * K, HandOverNote, Gold, 9.5f * K, L, style: GizmoTextStyle.HaloBold));
        }

        private static void DrawSeekerRing(IDebugDrawBuilder draw, float seekerHalfDeg, float fovDegrees)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            float r = seekerHalfDeg > 0f ? Math.Clamp(seekerHalfDeg * (MockupHeight / MathF.Max(fovDegrees, 1f)), 36f, 120f) : 64f;
            draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), r * K, default, Halo, 3.2f * K, L));
            draw.EmitRaw(ViewCanvas.Disc(P(cx, cy), r * K, default, White, 1.2f * K, L));
            draw.EmitRaw(ViewCanvas.Text(cx * K, (cy + r + 14f) * K, SeekerWord, Title, 10f * K, L, ViewCanvasAlign.Centre));
        }

        private void DrawStickGauge(IDebugDrawBuilder draw, float ax, float ay)
        {
            const float gx = 40f, gy = 206f, bx = gx + 52f;
            draw.EmitRaw(ViewCanvas.Text(gx * K, (gy + 12f) * K, StickWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Rect(P(bx, gy - 6f), new Vector2(28f, 28f) * K, new Rgba32(0, 0, 0, 166), Rim, 1f * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(bx + 14f, gy - 4f), P(bx + 14f, gy + 20f), LampOff, 1f * K, L));
            draw.EmitRaw(ViewCanvas.Line(P(bx + 2f, gy + 8f), P(bx + 26f, gy + 8f), LampOff, 1f * K, L));
            float dx = bx + 14f + Math.Clamp(ax, -1f, 1f) * 11f, dy = gy + 8f - Math.Clamp(ay, -1f, 1f) * 11f;
            draw.EmitRaw(ViewCanvas.Disc(P(dx, dy), 3.2f * K, Gold, Black, 1f * K, L));
            draw.EmitRaw(ViewCanvas.Text((bx + 36f) * K, (gy + 12f) * K, StickValueText(ax, ay), White, 10.5f * K, L));
        }

        private void DrawMissileViewBoxes(IDebugDrawBuilder draw, in FireControlUnitState st, float fovDegrees)
        {
            const float cx = MockupWidth / 2f, cy = MockupHeight / 2f;
            float pxPerDeg = MockupHeight / MathF.Max(fovDegrees, 1f);
            float bx = cx + Math.Clamp(st.FlightTargetBearing10 * 0.1f * pxPerDeg, -(cx - 44f), cx - 44f);
            float by = cy + Math.Clamp(-st.FlightTargetElevation10 * 0.1f * pxPerDeg, -(cy - 50f), cy - 50f);
            if (st.LockState == LockTracker.Tracking && st.TargetNet != 0 && !(st.Guide == FireControlGuides.Seeker && st.FlightState == GuidedFlightState.NoLock))
            {
                const float hw = 26f, hh = 15f, leg = 9f;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        float px = bx + sx * hw, py = by + sy * hh;
                        HLine(draw, px, py, px - sx * leg, py, Good, 1.8f);
                        HLine(draw, px, py, px, py - sy * leg, Good, 1.8f);
                    }
                int range = (int)MathF.Round(st.TargetRange > 0f ? st.TargetRange : st.SeekerRangeM);
                draw.EmitRaw(ViewCanvas.Text(bx * K, (by - hh - 6f) * K, TargetText(range), Good, 10.5f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            }
            else if (st.FlightState == GuidedFlightState.NoLock || st.HadLostLock != 0)
            {
                const float w = 44f, h = 26f;
                draw.EmitRaw(ViewCanvas.Rect(P(bx - w / 2f, by - h / 2f), new Vector2(w, h) * K, default, Halo, 3.4f * K, L));
                draw.EmitRaw(ViewCanvas.Rect(P(bx - w / 2f, by - h / 2f), new Vector2(w, h) * K, default, Bad, 1.5f * K, L));
                draw.EmitRaw(ViewCanvas.Text(bx * K, (by - h / 2f - 6f) * K, LostWord, Bad, 10.5f * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
            }
        }

        private static void DrawMissileLamp(IDebugDrawBuilder draw, in FireControlUnitState st)
        {
            bool guiding = st.Phase == FireControlPhase.Guiding;
            bool on = guiding || st.Ready != 0;
            HudText word;
            Rgba32 c;
            if (guiding)
            {
                if (st.Guide == FireControlGuides.Stick) { word = StickWord; c = Gold; }
                else if (st.FlightState == GuidedFlightState.NoLock) { word = NoLockWord; c = Warn; }
                else { word = SeekerWord; c = Good; }
            }
            else { word = ReadyWord; c = on ? Good : Grey; }
            var at = P(MockupWidth - 50, 52);
            if (on)
            {
                draw.EmitRaw(ViewCanvas.Disc(at, 11 * K, new Rgba32(0, 0, 0, 115), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 10 * K, new Rgba32(c.R, c.G, c.B, 71), default, 0f, L));
                draw.EmitRaw(ViewCanvas.Disc(at, 6 * K, c, Black, 1.5f * K, L));
            }
            else draw.EmitRaw(ViewCanvas.Disc(at, 6 * K, LampOff, Black, 1.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text((MockupWidth - 62) * K, 57 * K, word, c, 12 * K, L, ViewCanvasAlign.Right, GizmoTextStyle.HaloBold));
        }

        private static void DrawMissileViewLabel(IDebugDrawBuilder draw, bool inMissileView)
        {
            float lw = inMissileView ? MissileViewWidth : MissileUnitViewWidth;
            float lx = MockupWidth - 50 - lw + 38;
            draw.EmitRaw(ViewCanvas.Rect(P(lx, 68), new Vector2(lw, 20) * K, ChipFill, default, 0f, L));
            draw.EmitRaw(ViewCanvas.Text((lx + 8) * K, 82.5f * K, ViewWord, Grey, 10.5f * K, L));
            draw.EmitRaw(ViewCanvas.Text((lx + 40) * K, 82.5f * K, inMissileView ? MissileWord : MissileUnitWord, White, 11 * K, L, style: GizmoTextStyle.HaloBold));
            draw.EmitRaw(ViewCanvas.Text((lx + lw) * K, 102 * K, inMissileView ? SeekerSub : SightOwnSub, Grey, 9.5f * K, L, ViewCanvasAlign.Right));
        }

        private void DrawMissileMessage(IDebugDrawBuilder draw, EntityRepository? w, in FireControlUnitState st, bool live)
        {
            const float cx = MockupWidth / 2f;
            float testSec = st.TypeTestSeconds > 0f ? st.TypeTestSeconds : FireControlUnitConsole.TestSeconds;
            switch (st.Phase)
            {
                case FireControlPhase.Off:
                    Line(draw, ConsoleOff, Grey, ConsoleOffHint, Title);
                    break;
                case FireControlPhase.Test:
                {
                    draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 100) * K, SelfTest, Warn, 25 * K, L, ViewCanvasAlign.Centre, GizmoTextStyle.HaloBold));
                    float fraction = testSec > 0f ? 1f - st.TestLeft / testSec : 1f;
                    draw.EmitRaw(ViewCanvas.Rect(P(cx - 100, MockupHeight - 88), new Vector2(200, 8) * K, BarFill, Rim, 1f * K, L));
                    float f = Math.Clamp(fraction, 0f, 1f);
                    if (f > 0f) draw.EmitRaw(ViewCanvas.Rect(P(cx - 100, MockupHeight - 88), new Vector2(200 * f, 8) * K, Warn, default, 0f, L));
                    draw.EmitRaw(ViewCanvas.Text(cx * K, (MockupHeight - 66) * K, SecondsText(st.TestLeft), Title, 11.5f * K, L, ViewCanvasAlign.Centre));
                    break;
                }
                case FireControlPhase.Standby:
                    if (st.Missiles > 0) Line(draw, ArmToFire, FireControlUnitHudGizmo.Blue, ArmHint, Title);
                    else Line(draw, NoMissile, Warn, NoMissileHint, Title);
                    break;
                case FireControlPhase.Armed:
                    if (!live) Line(draw, PausedWord, Warn, PausedMissileHint, Title);
                    else if (st.Ready != 0)
                        Line(draw, st.LockState == LockTracker.Tracking ? LockedReady : ReadyToFire, Good, LockedReadyHint, Title);
                    else if (st.LockState == LockTracker.Lost) Line(draw, LockLost, Bad, LockLostHint, Title);
                    else if (w != null && FireControlUnitBehavior.Reloading(w, st.Weapon)) Line(draw, Reloading, Warn, ReloadingHint, Title);
                    else if (w != null && !FireControlUnitBehavior.Deployed(w, st.Weapon)) Line(draw, NotDeployed, Warn, NotDeployedHint, Title);
                    else if (st.RequiresLock != 0 && st.LockState != LockTracker.Tracking) Line(draw, TrackTarget, Gold, TrackTargetHint, Title);
                    else Line(draw, NoMissile, Warn, NoMissileHint, Title);
                    break;
                case FireControlPhase.Guiding:
                    if (st.Guide == FireControlGuides.Stick)
                    {
                        if (st.LockState == LockTracker.Tracking) Line(draw, StickLocked, Good, StickLockedHint, Title);
                        else Line(draw, StickControl, Gold, StickControlHint, Title);
                    }
                    else if (st.FlightState == GuidedFlightState.NoLock)
                        Line(draw, NoLockWord, Warn, st.HasLink != 0 ? NoLockHint : NoLockUnlinkedHint, Title);
                    else Line(draw, InFlight, Good, InFlightHint, Title);
                    break;
            }
        }

        private HudText FlightTimeText(float seconds)
        {
            int tenths = (int)MathF.Floor(MathF.Max(0f, seconds) * 10f + 1e-4f);
            if (_flight.Set && _flight.Key == tenths) return _flight.Text;
            Span<char> s = stackalloc char[20];
            "T+ ".AsSpan().CopyTo(s);
            if (!(tenths / 10).TryFormat(s[3..], out int len, default, CultureInfo.InvariantCulture)) len = 0;
            int at = 3 + len;
            s[at++] = '.'; s[at++] = (char)('0' + tenths % 10); s[at++] = ' '; s[at++] = 's';
            _flight = new Cached { Key = tenths, Set = true, Text = new HudText(s[..at]) };
            return _flight.Text;
        }

        private HudText StickValueText(float ax, float ay)
        {
            int ix = (int)MathF.Round(Math.Clamp(ax, -1f, 1f) * 100f);
            int iy = (int)MathF.Round(Math.Clamp(ay, -1f, 1f) * 100f);
            long key = (ix + 1000L) * 10000L + (iy + 1000L);
            if (_stickVal.Set && _stickVal.Key == key) return _stickVal.Text;
            Span<char> s = stackalloc char[20];
            int at = FormatAxis(s, ix);
            s[at++] = ' '; s[at++] = ' ';
            at += FormatAxis(s[at..], iy);
            _stickVal = new Cached { Key = key, Set = true, Text = new HudText(s[..at]) };
            return _stickVal.Text;
        }

        private static int FormatAxis(Span<char> dst, int hundredths)
        {
            dst[0] = hundredths < 0 ? '-' : '+';
            int a = Math.Abs(hundredths);
            dst[1] = (char)('0' + a / 100);
            dst[2] = '.';
            dst[3] = (char)('0' + a / 10 % 10);
            dst[4] = (char)('0' + a % 10);
            return 5;
        }

        private HudText ZoomMagText(int mag)
        {
            if (_zoomMag.Set && _zoomMag.Key == mag) return _zoomMag.Text;
            Span<char> s = stackalloc char[12];
            if (!mag.TryFormat(s, out int len, default, CultureInfo.InvariantCulture)) len = 0;
            s[len++] = 'x';
            _zoomMag = new Cached { Key = mag, Set = true, Text = new HudText(s[..len]) };
            return _zoomMag.Text;
        }
    }
}

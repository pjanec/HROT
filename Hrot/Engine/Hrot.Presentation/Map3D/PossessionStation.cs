using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Hrot.Common.Messages;
using Hrot.Common.Orders;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D
{
    /// <summary>
    /// ⭐⭐ <c>CE-3174</c> (C-1, M-9; <c>docs/DESIGN_Entity_Control.md</c> §8d) — THIS map host as a first-person STATION. It never decides
    /// it is in FPS: it FOLLOWS the replicated <see cref="PossessedBy"/> — a unit held by this station (C-8: the node) puts the map into
    /// a first-person view on it (<see cref="FpsCameraDriver"/> on the 3-D camera, the cursor locked, the HUD on); losing the unit
    /// (released, taken over, killed) leaves it and restores the view the operator had, which is never saved (R-260). So a possess from
    /// the unit menu, from HTTP, or a take-over all land the same way. Attached on every map host by
    /// <c>MapInteractionPack.AttachMapLayers</c>.
    /// </summary>
    public sealed class PossessionStation : IMapLayer
    {
        private readonly MapViewSwitch _view;
        private readonly Func<EntityRepository?> _world;
        private FpsCameraDriver? _driver;
        private CameraPose _before;
        private bool _was3D;

        /// <summary>⭐ B-10 K4 (§6g) — the keymap the FPS rows are read from: the process's one; a rail may hand in its own (a rebind that must not leak).</summary>
        public Fdp.Toolkit.Input.Keymap Keymap { get; init; } = Fdp.Toolkit.Input.Keymap.Process;

        /// <summary>⭐ CE-2514 (drone §9.8 DT4-4) — the operator's control settings (the stick mode and the pad calibration): ONE per process by default, handed to every reader of the pad this station owns; a rail may hand in its own.</summary>
        public Hrot.UI.Common.Controls.ControlSettings Controls { get; init; } = Hrot.UI.Common.Controls.ControlPreferences.Shared;

        private bool _padUsed;

        /// <summary>⭐ CE-2514 (DT4-5) — how the run was flown: <c>gamepad</c> once a PAD stick moved the bound device since <see cref="ResetInputKind"/>, else <c>keyboard</c>.</summary>
        public string InputKind => _padUsed || _driver is { } d && d.Panel.PadMoved ? "gamepad" : "keyboard";

        /// <summary>⭐ CE-2514 DT4-6 — the possession's input provider says a pad is connected; null while he is not possessing (no provider).</summary>
        public bool? PadConnected => _driver?.Input?.GamepadAvailable;

        /// <summary>⭐ CE-2514 (DT4-5) — a run begins: nothing has moved the device yet.</summary>
        public void ResetInputKind() { _padUsed = false; _driver?.Panel.ResetInputKind(); }

        /// <param name="bodies">⭐ CE-1073 — the drawn figures: the eyes come from the drawn head, and the held unit's head is not
        /// drawn. Null (a host or rail without 3-D bodies) keeps the perception eye height above the unit's position.</param>
        /// <param name="featureGate">⭐ CE-4148 (Node Features S2) — this node's feature gate, read lazily (the map is built before the node exists):
        /// the <c>hud.*</c> features switch the hit marker, the damage arc, the kill cam, the squad takeover, the spread ring and the near-miss
        /// shock. A host that HAS a gate passes it (the forwarding rail checks); null (a rail, a tool) ⇒ ungated, all on, as before.</param>
        public PossessionStation(MapViewSwitch view, Func<EntityRepository?> world, EntityBodyLayer3D? bodies = null,
                                 Func<Fdp.ModuleHost.IFeatureGate?>? featureGate = null)
        {
            FeatureGate = featureGate;
            EmbodiedKeys.Declare(Fdp.Toolkit.Input.Keymap.Process);   // ⭐ B-10 K4 — the Keyboard shortcuts window lists the FPS keys from the start
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            Bodies = bodies;
            _handOver = new DriveHandOver(_world, Orders);
        }

        /// <summary>⭐ CE-4148 — the node's feature gate provider (null = ungated).</summary>
        public Func<Fdp.ModuleHost.IFeatureGate?>? FeatureGate { get; }

        /// <summary>⭐ CE-4148 — is the HUD feature <paramref name="id"/> on, on this node, now?</summary>
        internal bool HudOn(string id) => Hrot.Common.Infrastructure.HudFeatures.IsOn(FeatureGate?.Invoke(), id);

        /// <summary>⭐ CE-1073 — the figures the eye is read from (the forwarding rail checks the pack passes them).</summary>
        public EntityBodyLayer3D? Bodies { get; }

        /// <summary>⭐ <c>CE-1201</c> (docs/DESIGN_Entity_Control.md §8p OS-1) — the view is over his shoulder (a vehicle: a chase camera)
        /// instead of from his eyes. A station setting: View › First Person: Over the Shoulder, or O while in first person; it stays for
        /// the next possession. ⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-3) — ON by default: move over the shoulder, aim from the
        /// eyes (RMB).</summary>
        public bool OverShoulder { get; set; } = true;

        /// <summary>⭐ CE-1461 W-M7 (docs/DESIGN_Node_Features.md §10 M-3) — the player's message log is open (N while <c>hud.messages</c> is on).</summary>
        public bool MessageLogOpen { get; private set; }

        /// <summary>⭐ G1 (CE-4231) — the scoreboard key (Tab, R-3076; was K) is held: the scoreboard overlay is drawn while it is. Set by the driver each frame.</summary>
        public bool ScoreboardHeld { get; internal set; }

        /// <summary>N: opens / closes the message log. Nothing when <c>hud.messages</c> is off.</summary>
        public void ToggleMessageLog() { if (HudOn(Hrot.Common.Infrastructure.HudFeatures.Messages)) MessageLogOpen = !MessageLogOpen; }

        /// <summary>⭐ CE-1461 W-M7 — who is looking, for the message filter: the held unit's network id and side, and this station's id (the node id it posts orders as; 0 when it cannot be told).</summary>
        internal MessageViewer ViewerOf(EntityRepository w, Entity unit)
        {
            if (unit.IsNull || !w.IsAlive(unit)) return default;
            var map = w.HasSingletonManaged<NetworkEntityMap>() ? w.GetSingletonManaged<NetworkEntityMap>() : null;
            int net = map is not null && map.TryGetNetworkId(unit, out int id) ? id : 0;
            var side = w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(unit) ? w.GetComponentRO<EntityInfo>(unit).ForceId : ForceId.Neutral;
            var station = map is not null ? (Fdp.Core.StationId)new EntityOrders(w, map, geo: null).StationFor(unit) : default;
            return new MessageViewer(net, side, station);
        }

        /// <summary>⭐ CE-1461 W-M7 — what the HUD shows of the messages at the world's sim time: the subtitles and (with the log open) the log; null when <c>hud.messages</c> is off or nothing was ever recorded.</summary>
        internal (IReadOnlyList<PlayerMessages.Entry> Subtitles, IReadOnlyList<PlayerMessages.Entry>? Log, double Now)? MessagesToShow(EntityRepository w, Entity unit)
        {
            if (!HudOn(Hrot.Common.Infrastructure.HudFeatures.Messages) || PlayerMessages.Of(w) is not { } store) return null;
            var viewer = ViewerOf(w, unit);
            double now = Fdp.Toolkit.Time.SimClock.Of(w).TotalTime;
            return (store.Active(now, viewer), MessageLogOpen ? store.Log(viewer) : null, now);
        }

        /// <summary>
        /// ⭐ CE-1461 W-M7 (SR-106) — the subtitles (bottom-centre, up to two, fading over their last half second) and, with N, the log; both from the ONE
        /// <see cref="PlayerMessages"/> store, drawn with <see cref="HudText"/>. Nothing when <c>hud.messages</c> is off.
        /// </summary>
        private void DrawMessages(EntityRepository w, Entity unit, Vector2 size, Font? font)
        {
            if (MessagesToShow(w, unit) is not var (subtitles, openLog, now)) return;
            float maxWidth = size.X * 0.7f;
            int y = (int)size.Y - 130;   // above the key lines at the bottom-left, which are wide
            foreach (var entry in subtitles.Reverse())   // the strongest ends up lowest
            {
                var lines = PlayerMessages.Wrap(entry.Text, t => HudText.Measure(font, t), maxWidth);
                float a = PlayerMessages.Alpha(entry, now);
                y -= lines.Count * HudLineHeight + 8;
                int yy = y;
                foreach (var line in lines)
                {
                    int lw = (int)HudText.Measure(font, line);
                    int x = (int)size.X / 2 - lw / 2;
                    Raylib.DrawRectangle(x - 8, yy - 3, lw + 16, HudLineHeight, new Color(0, 0, 0, (int)(150 * a)));
                    HudText.Draw(font, line, x, yy, new Color(255, 255, 255, (int)(255 * a)));
                    yy += HudLineHeight;
                }
            }
            if (openLog is not { } log) return;
            const int rows = 12;
            int shown = Math.Min(rows, log.Count);
            int pw = (int)Math.Min(size.X * 0.6f, 720f), ph = (shown + 2) * HudLineHeight + 12;
            int px = (int)size.X / 2 - pw / 2, py = (int)size.Y / 2 - ph / 2;
            Raylib.DrawRectangle(px, py, pw, ph, new Color(0, 0, 0, 200));
            Raylib.DrawRectangleLines(px, py, pw, ph, Color.Gold);
            HudText.Draw(font, $"Messages ({log.Count})   N closes", px + 10, py + 6, Color.Gold);
            if (log.Count == 0) HudText.Draw(font, "no messages yet", px + 10, py + 6 + HudLineHeight, Color.LightGray);
            for (int i = 0; i < shown; i++)
            {
                string line = PlayerMessages.Clock(log[i].SentAt) + "  " + log[i].Text;
                while (line.Length > 8 && HudText.Measure(font, line) > pw - 20) line = line[..^2] + "…";
                HudText.Draw(font, line, px + 10, py + 6 + (i + 1) * HudLineHeight, Color.White);
            }
        }

        /// <summary>⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-11, R-1033) — the shoulder view's camera distance per kind (a person,
        /// a vehicle, a flyer), set with the wheel (R-1034); a station setting, so it stays for the next possession.</summary>
        public float ShoulderDistance(ControlScheme scheme)
            => _shoulderDistances.TryGetValue(Kind(scheme), out var d) ? d : UnitCameraRig.DefaultDistance(Kind(scheme));

        /// <summary>⭐ <c>CE-1293</c> — sets <see cref="ShoulderDistance"/>, kept within 0 … the kind's playing maximum.</summary>
        public void SetShoulderDistance(ControlScheme scheme, float distance)
            => _shoulderDistances[Kind(scheme)] = Math.Clamp(distance, 0f, UnitCameraRig.MaxPlayDistance(Kind(scheme)));

        private static ControlScheme Kind(ControlScheme scheme) => scheme == ControlScheme.FixedWing ? ControlScheme.Rotorcraft : scheme;
        private readonly Dictionary<ControlScheme, float> _shoulderDistances = new();

        /// <summary>⭐ CE-4348 (🔒 user: <i>"let the wheel go a little past the eyes, for every entity type"</i>) — how far AHEAD of the eyes the camera stands, along the
        /// view (0 = at the eyes): a flyer's crew eye sits behind the nose, which then blocks a look at the ground. Wheeled in past the eyes; a station setting per kind.</summary>
        public float AheadDistance(ControlScheme scheme) => _aheadDistances.TryGetValue(Kind(scheme), out var d) ? d : 0f;

        /// <summary>⭐ CE-4348 — sets <see cref="AheadDistance"/>, kept within 0 … <see cref="UnitCameraRig.MaxAhead"/>.</summary>
        public void SetAheadDistance(ControlScheme scheme, float distance)
            => _aheadDistances[Kind(scheme)] = Math.Clamp(distance, 0f, UnitCameraRig.MaxAhead(Kind(scheme)));

        private readonly Dictionary<ControlScheme, float> _aheadDistances = new();

        /// <summary>⭐ <c>CE-1293</c> (UC-6) — which shoulder the camera is over: +1 right (the default), −1 left; Q / E set it.</summary>
        public int ShoulderSide { get; set; } = 1;

        public string Name => "Possession (FPS)";
        public int LayerBitIndex => -1;
        public bool Has3D => true;

        /// <summary>True while this station drives a unit in first person.</summary>
        public bool InFps => _driver != null;

        /// <summary>
        /// ⭐⭐ <c>CE-4771</c> (DESIGN_Scenario_Regression.md §16 part ②, option A, user-approved `2026-11-30`) — this station's OWN id (the node's station, <c>HrotNodeContext.OwnStation</c>;
        /// the host passes it through <c>MapInteractionPack.AttachMapLayers</c>). With it, a station that holds NO body still operates the devices whose <c>Operated</c> row names it
        /// (<see cref="Fdp.Toolkit.Behavior.Devices.OperatedDevices.StationOf"/>, the ONE rule the scripted station uses too) and enters an OPERATE-ONLY driver for the man whose cabin
        /// seat names it (<see cref="Hrot.Common.CabinSeats.HeldBy"/>, TST-10). Null (a replay host) ⇒ body-only, as before.
        /// </summary>
        public Func<Fdp.Core.StationId?>? OwnStation { get; set; }

        /// <summary>
        /// ⭐ CE-4751 (devices §3v-C SV-5) — a cabin position's SHARED display: where the cabin's picture is taken from (<c>stations.json</c> <c>display.source</c>: the vehicle seat and its eye), given by the host that
        /// knows the training catalogue; null ⇒ this station has no shared display. With <see cref="CabinSharedOn"/> the view is that eyepoint (<see cref="CabinViews.Shared"/>); off (the default) it is the position's OWN
        /// device view, as before.
        /// </summary>
        public Func<EntityRepository, Fdp.Core.StationId, (string VehicleSeat, string Eye)?>? CabinDisplaySource { get; set; }

        /// <summary>⭐ CE-4751 — true while the station shows the cabin's SHARED display (channel 0; the side channels are the IG's projectors) instead of its own device. Toggled by <see cref="ToggleSharedView"/>.</summary>
        public bool CabinSharedOn { get; private set; }

        /// <summary>⭐ CE-4751 — switches between the cabin's own device view and its shared display; false (and unchanged) when this station has no shared display or no cabin man.</summary>
        public bool ToggleSharedView()
        {
            if (!CabinSharedOn && SharedCabinPose(out _) == false) return false;
            CabinSharedOn = !CabinSharedOn;
            return true;
        }

        /// <summary>⭐ CE-4751 — the shared display's pose NOW (the commander eyepoint of this station's cabin); false when none.</summary>
        public bool SharedCabinPose(out CabinViewPose pose)
        {
            pose = default;
            return _world() is { } w && OwnStation?.Invoke() is { } own && CabinDisplaySource?.Invoke(w, own) is { } src && CabinViews.Shared(w, own, src.VehicleSeat, src.Eye, out pose);
        }

        /// <summary>⭐ <c>CE-4771</c> — true while the driver is OPERATE-ONLY: a training cabin seat (TST-10) — his seat's eye, his seat's devices (B / Shift+B, the panel, the device
        /// frames through the SAME code), ⛔ never a body frame, a possess or the Riding path.</summary>
        public bool Operating => _driver is { OperateOnly: true };

        /// <summary>⭐ CE-1994 — the first-person driver's virtual panel (layer ② reads its view size, LOOK state and click counts), null outside first person.</summary>
        public VirtualPanelAdapter? PanelAdapter => _driver?.Panel;

        /// <summary>⭐ <c>CE-4771</c> — the cabin man Esc stepped out of: not re-entered until his seat stops naming this station (Esc is the operator's way back to the map).</summary>
        private Entity _operateDismissed = Entity.Null;
        /// <summary>⭐ CE-6524 — the man whose first-person view Esc left during a REVIEW (a replaying world): not re-entered while the recording plays (its recorded
        /// <c>PossessedBy</c> still names this station — a release is an edit, and a recording is read-only), forgotten when the replay ends.</summary>
        private Entity _reviewDismissed = Entity.Null;

        /// <summary>The unit driven now (<see cref="Entity.Null"/> when not in FPS).</summary>
        public Entity Unit => _driver?.Unit ?? Entity.Null;

        /// <summary>The weapon mount the operator has selected (1-4).</summary>
        public int SelectedMount => _driver?.Mount ?? 0;

        /// <summary>⭐ <c>CE-1262</c> (AV-1) — what the crosshair rests on (network id, 0 = none) while in first person.</summary>
        public int AimTarget => _driver?.AimTarget ?? 0;

        /// <summary>⭐ <c>CE-1262</c> — the zoomed field of view (binoculars / weapon zoom) while zooming, else null.</summary>
        public float? ZoomFovDegrees => _driver is { } d && (d.Zooming || BoundFovDegrees > 0f) ? d.ZoomFovDegrees : null;

        /// <summary>Frames sent this session (diagnostics, rails).</summary>
        public long FramesSent { get; private set; }

        /// <summary>Seconds this station has run (the use key's hold and the verdict line time against it).</summary>
        public float Clock { get; private set; }

        /// <summary>⭐ <c>CE-1204</c> (§8l LK-4, R-1017) — the operator's choice for a person's look: free of his body (V) or locked (the
        /// default). The station's, not the driver's, so it stays across possessions and Tab.</summary>
        public bool PersonLookFree { get; internal set; }

        /// <summary>⭐ CE-11041 (§8h.10 HO-1) — the Drive hand-over, the class every station owns (local screen and remote seat alike).</summary>
        private readonly DriveHandOver _handOver;

        /// <summary>A hand-over step that has not moved on in this long is dropped.</summary>
        public const float HandOverTimeout = DriveHandOver.HandOverTimeout;

        private bool _softLeft;

        /// <summary>⭐ CE-1158 — the Drive hand-over's step now (rails).</summary>
        public DriveHandOver.HandOverStep Step => _handOver.Current;

        public void Update(float dt)
        {
            Clock += dt;
            var w = _world();
            _handOver.Step(dt);
            // ⭐ CE-1216 (§8k S-2) — a round passing his ear (the audio's own rule, RoundPasses) shocks the view; it fades in ShockSeconds
            Shock = MathF.Max(0f, Shock - dt / ShockSeconds);
            if (_driver != null && w is not null && HudOn(Hrot.Common.Infrastructure.HudFeatures.NearMiss))   // ⭐ CE-4148 hud.near-miss
                Shock = MathF.Min(1f, Shock + ShockPerPass * _passes.Scan(w, _driver.Unit, _view.Camera3D.Eye));
            var held = w is null ? Entity.Null : HeldHere(w, out _);
            bool handing = _handOver.Handing;
            if (MapPeek && _view.Is3D && !_view.IsSwitching) MapPeek = false;   // ⭐ CE-1218 — something else brought the 3-D view back
            // ⭐ CE-1218 — M on the map ends the peek. ⭐ CE-1295 — but NOT on the frame that opened it: the canvas runs the camera driver's input
            //   (which opens the peek on that M) BEFORE its layers' Update (this), and IsKeyPressed still reads true — so the same press used to
            //   end the peek it had just begun (a one-frame flash back to 3-D). One press = one toggle.
            if (MapPeek && _peekJustBegun) _peekJustBegun = false;
            else if (MapPeek && _driver is { Input: not null } peekDriver && peekDriver.Keys.Pressed(EmbodiedKeys.Map)) EndMapPeek();
            // ⭐ CE-4771 — an OPERATE-ONLY driver ends when his seat stops naming this station, or when this station takes a body (the body path wins)
            if (_driver is { OperateOnly: true } op) { if (!held.IsNull || w is null || !OperatesCabinMan(w, op.Unit)) Leave(); }
            else if (_driver != null && (held.IsNull || held != _driver.Unit))
            {
                // ⭐ CE-1220 (§8k K-1) — released because he FELL: the fall screen holds the view; a release just after a hit waits a
                //   moment for his death to arrive (the release and the health may replicate in either order)
                var gone = _driver.Unit;
                //   ⭐ CE-4148 hud.kill-cam: OFF ⇒ a killed unit is released to the map (the operator's view) — no fall screen, no kill cam.
                bool killed = held.IsNull && w is not null && Fdp.Toolkit.Combat.CombatLife.IsDestroyed(w, gone);
                if (killed && HudOn(Hrot.Common.Infrastructure.HudFeatures.KillCam)) BeginFall(w!, gone);
                else if (!killed && held.IsNull && w is not null && !handing && JustHit(w, gone) && WaitingForDeath()) { /* keep the view a moment */ }
                else Leave(restore: !handing);
            }
            else _releasedAt = -1f;
            bool replaying = w is not null && Fdp.Toolkit.Replay.ReplayState.IsActive(w);
            if (!replaying) _reviewDismissed = Entity.Null;   // ⭐ CE-6524 — live again: the station follows its possession as before
            if (_driver == null && !held.IsNull && w is not null && !(replaying && held == _reviewDismissed)) Enter(w, held);
            // ⭐ CE-4771 — no body held: the man whose cabin seat names this station is OPERATED (his seat's eye, his seat's devices)
            if (_driver == null && held.IsNull && w is not null && Fall == null && !MapPeek && CabinMan(w) is { IsNull: false } man)
            {
                if (man != _operateDismissed) EnterOperating(w, man);
            }
            else if (_driver == null && (w is null || CabinMan(w).IsNull)) _operateDismissed = Entity.Null;
            RefreshSources(w);   // ⭐ S1d-3 — the devices he operates now (a dropped one leaves the cycle and the view)
            if (ViewLayer is { } sourceLayer) sourceLayer.BoundSource = Source.ScopeKey;   // ⭐ B-5 (S8-2) — the layer keeps the run of the CURRENT source (a device's, the weapon's, the aircraft's), every frame
            if (Operating && !_operateBound && _sourceCount > 0) { Bind(_sources[0]); _operateBound = true; }   // ⭐ CE-4771 — bound at once to his seat's device
            if (_driver == null && _softLeft && !handing && Fall == null) RestoreView();   // a hand-over that came to nothing
            if (Fall != null && w is not null) Fall.Step(w, dt);
        }

        /// <summary>The unit this station DRIVES in <paramref name="w"/> — forwards to <see cref="DriveHandOver.HeldHere(EntityRepository, out int, EntityOrders?)"/>.</summary>
        public static Entity HeldHere(EntityRepository w, out int networkId) => DriveHandOver.HeldHere(w, out networkId);

        /// <summary>⭐ CE-1158 — the soldier this station holds as Riding aboard <paramref name="vehicle"/> — forwards to <see cref="DriveHandOver"/>.</summary>
        public static Entity RiderOf(EntityRepository w, Entity vehicle) => DriveHandOver.RiderOf(w, vehicle);

        /// <summary>⭐ CE-1158 — is <paramref name="soldier"/> in <paramref name="vehicle"/>'s DRIVER seat — forwards to <see cref="DriveHandOver"/>.</summary>
        public static bool InDriverSeat(EntityRepository w, Entity soldier, Entity vehicle) => DriveHandOver.InDriverSeat(w, soldier, vehicle);

        /// <summary>⭐ CE-1158 (§8h U-4) — a Drive / Pilot press: see <see cref="DriveHandOver.Arm"/>.</summary>
        internal void ArmDrive(Entity soldier, Entity vehicle) => _handOver.Arm(soldier, vehicle);

        /// <summary>⭐ CE-1158 (§8h U-4) — Get out with a rider aboard: see <see cref="DriveHandOver.TryGetOut"/>.</summary>
        internal bool TryGetOut(Entity vehicle) => _handOver.TryGetOut(vehicle);

        private void Enter(EntityRepository w, Entity unit)
        {
            Fall = null;   // ⭐ CE-1220 — a squad mate taken from the fall screen
            _releasedAt = -1f;
            HeldHere(w, out int netId);
            if (!_softLeft)
            {
                _before = _view.CurrentPose;
                _was3D = _view.Is3D;
            }
            _softLeft = false;
            _view.Set(true, animate: false);
            _driver = new FpsCameraDriver(this, _world, unit, netId);
            _view.Camera3D.Driver = _driver;
            if (Hrot.ScenarioEditor.Map.HatArbiter.Of(w) is { } hats) hats.Embodied = true;   // ⭐ Seats H3 — the station wears the Embodied hat
            if (Bodies != null) Bodies.FirstPerson = unit;   // ⭐ CE-1073 — the camera is inside this head
            // ⭐ CE-1158 (§8h U-4) — back in the rider after Get out: his first frame carries the Get-out press (his only action aboard)
            if (unit == _handOver.GetOutRider)
            {
                int vehicle = w.IsComponentTypeRegistered<IsEmbarkedTag>() && w.HasComponent<IsEmbarkedTag>(unit) && w.GetSingletonManaged<NetworkEntityMap>()!
                    .TryGetNetworkId(w.GetComponentRO<IsEmbarkedTag>(unit).VehicleEntity, out int v) ? v : 0;
                _driver.QueueUse(0, vehicle);
                _handOver.GetOutSent();
            }
        }

        /// <summary>⭐ CE-4771 — the man whose cabin seat names this station (<see cref="Hrot.Common.CabinSeats.HeldBy"/>), or <see cref="Entity.Null"/>. 0 B (one cached query).</summary>
        internal Entity CabinMan(EntityRepository w)
        {
            if (OwnStation?.Invoke() is not { } own || !w.IsComponentTypeRegistered<Hrot.Common.CabinPosition>()) return Entity.Null;
            if (_cabinQuery == null || !ReferenceEquals(w, _cabinWorld)) { _cabinQuery = w.Query().With<Hrot.Common.CabinPosition>().Build(); _cabinWorld = w; }
            foreach (var man in _cabinQuery)
                if (w.IsAlive(man) && Hrot.Common.CabinSeats.HeldBy(w, man, own.Value)) return man;
            return Entity.Null;
        }

        private bool OperatesCabinMan(EntityRepository w, Entity man)
            => OwnStation?.Invoke() is { } own && w.IsAlive(man) && Hrot.Common.CabinSeats.HeldBy(w, man, own.Value);

        private EntityQuery? _cabinQuery;
        private EntityRepository? _cabinWorld;
        private bool _operateBound;

        /// <summary>⭐ CE-4771 — enters the OPERATE-ONLY driver for the cabin man <paramref name="man"/>: the camera at his seat, nothing possessed.</summary>
        private void EnterOperating(EntityRepository w, Entity man)
        {
            Fall = null;
            _releasedAt = -1f;
            int netId = w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetNetworkId(man, out int id) ? id : 0;
            if (!_softLeft) { _before = _view.CurrentPose; _was3D = _view.Is3D; }
            _softLeft = false;
            _view.Set(true, animate: false);
            _driver = new FpsCameraDriver(this, _world, man, netId, operateOnly: true);
            _view.Camera3D.Driver = _driver;
            _operateBound = false;
            if (Hrot.ScenarioEditor.Map.HatArbiter.Of(w) is { } hats) hats.Embodied = true;
            if (Bodies != null) Bodies.FirstPerson = man;
        }

        /// <summary>⭐ CE-4771 — Esc at a cabin seat: back to the map; the seat is not re-entered until it stops naming this station.</summary>
        internal void DismissOperating()
        {
            if (_driver is { OperateOnly: true } op) _operateDismissed = op.Unit;
            Leave();
        }

        /// <param name="restore">False during a hand-over: the view stays in first person while possession moves to the other unit.</param>
        private void Leave(bool restore = true)
        {
            if (_driver is { OperateOnly: false }) HttpControlledUnits.Clear(_driver.NetId);   // ⭐ CE-1464 — a unit left is no longer HTTP's: the operator's own possess drives it again
            MapPeek = false;                // ⭐ CE-1218 — a peek ends with the possession
            _view.Camera3D.Driver = null;   // Detached unlocks the cursor
            _padUsed |= _driver is { } left && left.Panel.PadMoved;   // ⭐ CE-2514 — how the run was flown survives the possession's end (the attempt is drafted after it)
            _driver = null;
            if (Hrot.ScenarioEditor.Map.HatArbiter.Of(_world()) is { } hats) hats.Embodied = false;   // ⭐ Seats H3 — back to the hat it came from
            if (Bodies != null) Bodies.FirstPerson = Entity.Null;
            Bind(Entity.Null);              // ⭐ S1d-3 — the view goes back to the plain eye with the possession
            if (restore) RestoreView();
            else _softLeft = true;
        }

        private void RestoreView()
        {
            _softLeft = false;
            _view.ShowPose(_before);        // the view the operator had — 2-D when it was a 2-D pose
            if (!_was3D) _view.Set(false, animate: false);
        }

        /// <summary>One control frame for the held unit (through <see cref="EntityOrders"/>, the one operator path — R-270).</summary>
        internal void Send(int netId, OperatorControlFrameEvent frame)
        {
            if (HttpControlledUnits.IsMarked(netId)) return;   // ⭐ CE-1464 — possessed over HTTP: the HTTP client sends the frames (its seq would lose to ours)
            if (Orders() is { } orders && orders.Control(netId, frame).Accepted) FramesSent++;
        }

        /// <summary>The operator lets the unit go (Esc); the view leaves FPS when <see cref="PossessedBy"/> says so.</summary>
        internal void Release(int netId) => Orders()?.Unpossess(netId);

        /// <summary>⭐ CE-6524 — the world replays a recording (a review, the training debrief's Watch replay): nothing the operator does can change who holds whom.</summary>
        internal bool Replaying => _world() is { } w && Fdp.Toolkit.Replay.ReplayState.IsActive(w);

        /// <summary>
        /// ⭐ CE-6524 — Esc in a REVIEW: leaves the first-person view HERE (the cursor freed, the view the operator had) without asking the world to release him — a release is an
        /// edit and a recording refuses every edit (<c>Edits.ReplayRefusal</c>), so Esc used to change nothing and the captured mouse could not reach the review's own buttons.
        /// The man is not re-entered until the replay ends (<see cref="_reviewDismissed"/>).
        /// </summary>
        internal void LeaveInReview()
        {
            if (_driver is { } d) _reviewDismissed = d.Unit;
            Leave();
        }

        // ── ⭐⭐ Simulated devices S1d-3 — the view's SOURCE (docs/designs/devices/DESIGN_Simulated_Devices.md §3.6 D-38 / D-66, "S1d-3 AS BUILT") ──────────
        //   The view is bound to ONE source: the plain eye, or a device the possessed man operates (the replicated Operated rows naming his station —
        //   OperatedDevices; the station computes nothing, R7-1). Station-local UI state, never simulation: B cycles eye → each device → eye (Q-5's lean),
        //   the gizmo layer's BoundSource follows (only the bound device's HUD run is drawn), the camera takes the source's field of view, and the
        //   station's frames tell each device whether it is VIEWED (the body's brain raises a carried one, D-63).

        /// <summary>The most devices a station cycles through.</summary>
        public const int MaxViewSources = 8;

        /// <summary>How long the cycle strip stays after a switch (s, the wall clock — observation, R6-4).</summary>
        public const float SwitchStripSeconds = 2f;

        /// <summary>⭐ The 3-D map's gizmo layer: its <c>BoundSource</c> is this view's source (set by the map pack — the forwarding rail checks).</summary>
        public Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer? ViewLayer { get; set; }

        /// <summary>The device the view is bound to, or <see cref="Entity.Null"/> — the plain eye.</summary>
        public Entity BoundDevice { get; private set; }

        /// <summary>⭐⭐ SD-S5v (§3.13e D-131 / D-141) — which panel IO sources are live per device at this station: an attached primary (a replica, a tracker, a
        /// test adapter) for a device, else the driver's virtual panel; the virtual panel's clicks and hotkeys always. Station-local (survives a re-possess).</summary>
        public Fdp.Toolkit.Behavior.Devices.DevicePanelIoBinding PanelIo { get; } = new(MaxViewSources);

        /// <summary>The bound device's network id (what its HUD run is scoped by, D-41), 0 for the plain eye.</summary>
        public long BoundSource => _world() is { } w && !BoundDevice.IsNull ? Fdp.Toolkit.Behavior.Devices.OperatedDevices.NetIdOf(w, BoundDevice) : 0;

        /// <summary>⭐ ONE rule for the view's field of view: the bound source's (<see cref="Fdp.Toolkit.Behavior.Devices.DeviceOptics.FovOf"/>), 0 when
        /// it has none (the plain eye — the weapon zoom or the map's own).</summary>
        public float BoundFovDegrees => _world() is { } w && !BoundDevice.IsNull ? Fdp.Toolkit.Behavior.Devices.DeviceOptics.FovOf(w, BoundDevice) : 0f;

        /// <summary>
        /// ⭐⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B S8-1) — what the view shows NOW, by ONE rule: a bound device wins; aimed (RMB) with the camera at the eyes (the wheel fully in: not over the shoulder) ⇒ the selected weapon's platform
        /// (<see cref="FpsZoom.PlatformOf"/>) — the sight DEVICE he operates on it when it has one (D-67), else its <see cref="ViewSourceKind.WeaponSight"/>; a possessed fixed-wing aircraft ⇒ <see cref="ViewSourceKind.Cockpit"/> (⚠ whatever the camera:
        /// today's fighter HUD was always drawn); else the eye. Releasing RMB returns by the same rule. Computed per frame, no storage: a pure read of the station's own state and the world.
        /// </summary>
        public ViewSource Source
        {
            get
            {
                if (_world() is not { } w) return ViewSource.Eye;
                if (CabinSharedOn && SharedCabinPose(out var cabinPose)) return new ViewSource(ViewSourceKind.VehicleSeat, cabinPose.Vehicle, cabinPose.Seat, 0);   // ⭐ CE-4751 — the cabin's shared display: no HUD of its own
                if (!BoundDevice.IsNull) return new ViewSource(ViewSourceKind.Device, BoundDevice, 0, BoundSource);
                if (_driver == null) return ViewSource.Eye;
                if (_driver.Zooming && !OverShoulder && w.IsAlive(_driver.Unit))
                {
                    var (platform, mount) = FpsZoom.PlatformOf(w, _driver.Unit, _driver.Mount);
                    if (!platform.IsNull && w.IsAlive(platform))
                    {
                        for (int i = 0; i < _sourceCount; i++)
                            if (Fdp.Toolkit.Behavior.Devices.DeviceViews.TryTarget(w, _sources[i], out var target, out var mode, out _)
                                && mode == Fdp.Toolkit.Behavior.Devices.DeviceViewMode.WeaponSight && target == platform)
                                return new ViewSource(ViewSourceKind.Device, _sources[i], 0, Fdp.Toolkit.Behavior.Devices.OperatedDevices.NetIdOf(w, _sources[i]));
                        return new ViewSource(ViewSourceKind.WeaponSight, platform, mount, NetIdOf(w, platform));
                    }
                }
                if (_driver.Scheme == ControlScheme.FixedWing && w.IsAlive(_driver.Unit)) return new ViewSource(ViewSourceKind.Cockpit, _driver.Unit, _driver.Mount, NetIdOf(w, _driver.Unit));
                return ViewSource.Eye;
            }
        }

        /// <summary>⭐ B-5 (S8-4) — the station's own crosshair / lock box / barrel ring / blocked X / spread ring are drawn only while the source is the eye (any other source draws its own HUD, D-70).</summary>
        public bool DrawsStationReticle => Source.IsEye;

        private static long NetIdOf(EntityRepository w, Entity e)
            => w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetNetworkId(e, out var id) ? id : 0;

        /// <summary>⭐ B-5 — the field of view of a DEVICE source (a bound one, or the sight device he aims through); 0 when the source is no device.</summary>
        public float SourceFovDegrees => _world() is { } w && Source is { Kind: ViewSourceKind.Device } src ? Fdp.Toolkit.Behavior.Devices.DeviceOptics.FovOf(w, src.Entity) : 0f;

        /// <summary>The cycle strip is shown (a switch less than <see cref="SwitchStripSeconds"/> ago).</summary>
        public bool Switching => Clock < _switchUntil;

        /// <summary>The devices this station operates now (network id ascending) — the cycle after the plain eye.</summary>
        public ReadOnlySpan<Entity> ViewSources => _sources.AsSpan(0, _sourceCount);

        private readonly Entity[] _sources = new Entity[MaxViewSources];
        private int _sourceCount;
        private float _switchUntil = -1f;

        /// <summary>The station id the possessed man's row names — the one every device row he operates names too (the walk, R5-3).</summary>
        internal Fdp.Core.StationId? BodyStation(EntityRepository w)
            => _driver is { } d && w.IsAlive(d.Unit) && w.IsComponentTypeRegistered<PossessedBy>() && w.HasComponent<PossessedBy>(d.Unit)
                ? w.GetComponentRO<PossessedBy>(d.Unit).StationNodeId : null;

        /// <summary>⭐ CE-4771 — the station whose devices are the sources now (<see cref="Fdp.Toolkit.Behavior.Devices.OperatedDevices.StationOf"/>: the held body's, else this station's own); what the
        /// device frames are sent as. Null ⇒ none.</summary>
        internal Fdp.Core.StationId? SourcesStation { get; private set; }

        private void RefreshSources(EntityRepository? w)
        {
            // ⭐ CE-4771 — THE ONE RULE (backend's part ①): the body's station while one is held (unchanged), else the station's OWN id — a cabin seat operates its device with no body
            var body = _driver is { OperateOnly: false } d ? d.Unit : Entity.Null;
            SourcesStation = w is null || (_driver == null && OwnStation == null) ? null
                : Fdp.Toolkit.Behavior.Devices.OperatedDevices.StationOf(w, body, OwnStation?.Invoke());
            _sourceCount = w is not null && SourcesStation is { } station
                ? Fdp.Toolkit.Behavior.Devices.OperatedDevices.Of(w, station, _sources) : 0;
            if (!BoundDevice.IsNull && _sources.AsSpan(0, _sourceCount).IndexOf(BoundDevice) < 0) Bind(Entity.Null);   // dropped, taken, handed over
        }

        /// <summary>B / Shift+B — the next / previous source: eye → each device he operates → eye. Shows the strip.</summary>
        public void CycleView(int direction)
        {
            RefreshSources(_world());
            int n = _sourceCount + 1;   // slot 0 = the plain eye
            int at = BoundDevice.IsNull ? 0 : _sources.AsSpan(0, _sourceCount).IndexOf(BoundDevice) + 1;
            int next = ((at + Math.Sign(direction == 0 ? 1 : direction)) % n + n) % n;
            Bind(next == 0 ? Entity.Null : _sources[next - 1]);
            _switchUntil = Clock + SwitchStripSeconds;
        }

        private void Bind(Entity device)
        {
            BoundDevice = device;
            if (ViewLayer is { } layer) layer.BoundSource = Source.ScopeKey;
        }

        /// <summary>⭐ <c>CE-1214</c> (§8j T-1) — the operator jumps to <paramref name="next"/>: one possession, which also lets the unit he
        /// leaves go back to his brain (<see cref="EntityOrders.Possess(long, PossessionMode)"/> releases the station's other Fps unit —
        /// C-8); the view follows <see cref="PossessedBy"/>.</summary>
        internal void SwitchTo(Entity next)
        {
            if (Orders() is { } orders && _world() is { } w && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetNetworkId(next, out int id))
                orders.Possess(id, PossessionMode.Fps);
        }

        private EntityOrders? Orders()
            => _world() is { } w && w.HasSingletonManaged<NetworkEntityMap>()
                ? new EntityOrders(w, w.GetSingletonManaged<NetworkEntityMap>()!, geo: null) : null;

        public void Draw(RenderContext ctx) { }
        public void Draw3D(RenderContext ctx) { }
        public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
        public Entity? PickEntity(Vector2 worldPos) => null;

        /// <summary>The HUD: a crosshair, health, the weapons (the selected one marked, its round), the locked shot and the keys.
        /// ⭐ CE-1078 — plus a bracket on the locked target and a ring where the gun points, so the operator sees the turret catch up.</summary>

        /// <summary>⭐ CE-4647 — what the fighter HUD said in the last frame (rails).</summary>
        public FighterHudModel FighterHudNow { get; private set; }

        /// <summary>⭐ CE-13063 — the climb hint's words (the chord named by the keymap's first row: Space).</summary>
        public const string ClimbOutText = "Space: climb out";

        /// <summary>⭐ CE-13063 (VT-15) — the hint while the possessed MAN stands where <see cref="Fdp.Toolkit.Navigation.ClimbReach"/> finds an upward climb link in reach; null otherwise (a vehicle, a flyer, no terrain). Pure of drawing: the rails read it.</summary>
        public string? ClimbHint(EntityRepository w)
        {
            if (_driver == null || _driver.Scheme != ControlScheme.Person || Unit.IsNull || !w.IsAlive(Unit) || !w.HasComponent<SimTransform>(Unit) || !w.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return null;
            ref readonly var tf = ref w.GetComponentRO<SimTransform>(Unit);
            var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            return w.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } terrain && Fdp.Toolkit.Navigation.ClimbReach.TryFindUp(terrain, tf.Position, new Vector2(fwd.X, fwd.Y), out _) ? ClimbOutText : null;
        }

        public void DrawOverlay(RenderContext ctx)
        {
            if (Fall != null && _world() is { } fw) { DrawFall(fw); return; }   // ⭐ CE-1220 (§8k K-1)
            if (_driver == null || _world() is not { } w) return;
            if (MapPeek) { DrawPeekHint(); return; }   // ⭐ CE-1218 (§8k M-1) — the 2-D map, not his view
            var camera = _view.Camera3D;
            var size = camera.Viewport;
            var vc = camera.ViewCentre;   // ⭐ CE-4084 — drawn where Aim picks
            int cx = (int)vc.X, cy = (int)vc.Y;
            bool device = !BoundDevice.IsNull;   // ⭐ S1d-3 — a view bound to a device shows ITS HUD (its reticle, the gizmo screen pass): no station crosshair
            var source = Source;
            if (DrawsStationReticle)   // ⭐ B-5 (S8-4) — the station's crosshair / lock box / barrel ring / blocked X / spread ring: ONLY for the eye; every other source draws its own HUD
            {
                Raylib.DrawLine(cx - 10, cy, cx - 3, cy, Color.White);
                Raylib.DrawLine(cx + 3, cy, cx + 10, cy, Color.White);
                Raylib.DrawLine(cx, cy - 10, cx, cy - 3, Color.White);
                Raylib.DrawLine(cx, cy + 3, cx, cy + 10, Color.White);
                if (_driver.ShotPending && OnScreen(camera, LockedWorldPoint(w, _driver), out var locked))
                    Raylib.DrawRectangleLines((int)locked.X - 12, (int)locked.Y - 12, 24, 24, Color.Orange);
                if (BarrelPoint(w, _driver.Unit, _driver.Mount, _driver.AimAt) is { } barrel && OnScreen(camera, barrel, out var gun))
                    Raylib.DrawCircleLines((int)gun.X, (int)gun.Y, 7f, Color.Yellow);
                // ⭐ CE-1293 (docs/DESIGN_Unit_Camera.md UC-9) — the round would stop short of the crosshair (a wall the camera sees past): an X
                //   where it would really hit
                if (BlockedShot(w, _driver.Unit, _driver.Mount, _driver.AimAt) is { } stop && OnScreen(camera, stop, out var hit)
                    && Vector2.Distance(hit, new Vector2(cx, cy)) > 4f)
                {
                    Raylib.DrawLine((int)hit.X - 5, (int)hit.Y - 5, (int)hit.X + 5, (int)hit.Y + 5, Color.Red);
                    Raylib.DrawLine((int)hit.X - 5, (int)hit.Y + 5, (int)hit.X + 5, (int)hit.Y - 5, Color.Red);
                }
                DrawSpreadAndShock(w, camera, cx, cy);   // ⭐ CE-1216 (§8k S-1, S-2) — not through a device (⛔ CE-1219's binocular overlay: dropped, D-75)
            }
            DrawHitFeedback(w, camera, cx, cy);   // ⭐ CE-1215 (§8j H-1, H-2)
            DrawDown(w, camera);                  // ⭐ CE-1220 (§8k K-1)
            var font = HudText.Font();
            DrawFriends(w, camera, font);   // ⭐ CE-1217 (§8k C-2)
            // ⭐ CE-1217 (§8k C-1) — the man's compass; ⭐ SD-S2d (devices-hud-drone.svg panel 12) NOT while the view rides what a device films (the drone):
            //   that OSD's heading tape is the drone's heading, and two strips would read two headings
            if (!device || !Fdp.Toolkit.Behavior.Devices.DeviceViews.TryTarget(w, BoundDevice, out _, out _, out _)) DrawCompass(camera, font, cx);
            // ⭐ CE-1158 (§8h U-1, U-3, O-1, §8h.6) — the use prompt, the hold-use list and the verdict: under the crosshair, where the operator looks
            int uy = cy + 26;
            foreach (var use in _driver.UseLines(w))
            {
                int uw = (int)HudText.Measure(font, use.Text);
                Raylib.DrawRectangle(cx - uw / 2 - 6, uy - 3, uw + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, use.Text, cx - uw / 2, uy, use.Colour);
                uy += HudLineHeight;
            }
            // ⭐ CE-4600 (B-3b, V-17; mockup vehicle-breaching.svg A) — what the hull's contact with a barrier is doing: BREAKING (+ the push bar), TOO STRONG, BREACHED
            if (_driver.IsVehicle && Hrot.UI.Common.Effects.ContactCues.Of(w)?.For(_driver.Unit, Fdp.Toolkit.Time.SimClock.Of(w).TotalTime) is { } cue)
            {
                int tw = (int)HudText.Measure(font, cue.Text);
                bool bar = cue.Kind == Fdp.Toolkit.Terrain.ContactBreachKind.Pushing;
                Raylib.DrawRectangle(cx - tw / 2 - 6, uy - 3, tw + 12, HudLineHeight + (bar ? 10 : 0), new Color(0, 0, 0, 140));
                HudText.Draw(font, cue.Text, cx - tw / 2, uy, CueColour(cue.Kind));
                if (bar)
                {
                    int by = uy + HudLineHeight - 2;
                    Raylib.DrawRectangle(cx - tw / 2, by, tw, 6, new Color(80, 80, 80, 200));
                    Raylib.DrawRectangle(cx - tw / 2, by, (int)(tw * cue.Progress), 6, CueColour(cue.Kind));
                    uy += 10;
                }
                LastContactCue = cue;
                uy += HudLineHeight;
            }
            else LastContactCue = null;
            // ⭐ CE-13063 (VT-15) — "Space: climb out" while a climb link is in reach (the ONE rule, Fdp.Toolkit.Navigation.ClimbReach)
            if (ClimbHint(w) is { } climb)
            {
                int cw = (int)HudText.Measure(font, climb);
                Raylib.DrawRectangle(cx - cw / 2 - 6, uy - 3, cw + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, climb, cx - cw / 2, uy, Color.Gold);
                uy += HudLineHeight;
            }
            // ⭐ CE-4621 (PL-2, U-3) — a pillion's crosshair outside his seat's arc: say so before he pulls the trigger
            if (OutsideSeatArc(w, _driver.Unit, _driver.AimAt))
            {
                int sw = (int)HudText.Measure(font, OutOfSeatArcText);
                Raylib.DrawRectangle(cx - sw / 2 - 6, uy - 3, sw + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, OutOfSeatArcText, cx - sw / 2, uy, Color.Orange);
                uy += HudLineHeight;
            }
            // ⭐ CE-4623 (AU-6, AR-10) — a ridden horse BOLTING: the rider's controls are overridden for a while — say so under the crosshair, where he looks
            if (IsBolted(w, _driver.Unit))
            {
                int bt = (int)HudText.Measure(font, BoltingText);
                Raylib.DrawRectangle(cx - bt / 2 - 6, uy - 3, bt + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, BoltingText, cx - bt / 2, uy, Color.Red);
                uy += HudLineHeight;
            }
            // ⭐ CE-1359 (W-8c) — the gun cannot turn to the crosshair: say so, where he looks
            if (BeyondTraverse(w, _driver.Unit, _driver.Mount, _driver.AimAt))
            {
                int bw = (int)HudText.Measure(font, BeyondArcText);
                Raylib.DrawRectangle(cx - bw / 2 - 6, uy - 3, bw + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, BeyondArcText, cx - bw / 2, uy, Color.Orange);
                uy += HudLineHeight;
            }
            // ⭐ CE-1213 (§8j W-1) — the command wheel round the crosshair while T is held; then what the order did, under it
            if (_driver.WheelOpen) DrawWheel(font, cx, cy);
            else if (_driver.WheelVerdict(Clock) is { } verdict)
            {
                int vw = (int)HudText.Measure(font, verdict);
                Raylib.DrawRectangle(cx - vw / 2 - 6, uy - 3, vw + 12, HudLineHeight, new Color(0, 0, 0, 130));
                HudText.Draw(font, verdict, cx - vw / 2, uy, Color.SkyBlue);
            }
            var lines = Hud.Lines(w, _driver.Unit, _driver.Mount, _driver.IsVehicle, _driver.HullLocked, _driver.Stance, _driver.ShotPending,
                                  _driver.Scheme, _driver.Running, _driver.LookFree, Hud.SeatLine(w, _driver.Unit), _driver.FireModeLine(w),
                                  _driver.CrewLines(w));   // ⭐ CE-4670 (§7d D-6)
            if (OverShoulder && lines.Length > 0) lines = [.. lines[..^1], Hud.ShoulderLine, lines[^1]];   // ⭐ CE-1201 (§8p OS-1)
            // ⭐ CE-1140 — bottom-left of the VISIBLE map (out of the forward view), the labels' font (Roboto, smoothed), a colour per kind
            int width = 0;
            foreach (var line in lines) width = Math.Max(width, (int)HudText.Measure(font, line));
            var (x, y) = HudOrigin(size, lines.Length, width);
            Raylib.DrawRectangle(x - 8, y - 6, width + 16, lines.Length * HudLineHeight + 8, new Color(0, 0, 0, 150));
            for (int i = 0; i < lines.Length; i++)
            {
                HudText.Draw(font, lines[i], x, y, Hud.ColourOf(w, _driver.Unit, lines[i], i == lines.Length - 1));
                y += HudLineHeight;
            }
            DrawViewSource(w, ctx.TargetSize, font);   // ⭐ S1d-3 (mockup devices-hud.svg panel 6) — VIEW ▸ <device> and, while switching, the cycle strip
            DrawPanelHover(ctx.TargetSize);   // ⭐ SD-S5v (D-123) — the virtual panel's hover frame over the HUD chip under the free cursor
            DrawWeaponBanner(ctx.TargetSize, font);   // ⭐ SD-S7 R-1 (D-197) — WEAPON / POINT, over a weapon device's view
            // ⭐ CE-4647 (AC-15 step 7; mockup air-combat-hud.svg) — a possessed FIGHTER's cues: the gun pipper, the missile cue, the radar warning, the g (the manual mouse-aim pilot; mode 8 is AI only)
            //   ⭐ B-5 (S8-6, D-69) — the HUD is the COCKPIT projector's scoped run, drawn through the gizmo screen pass (the layer keeps it while the source is Cockpit); the station keeps the model it built (FighterHudNow, the rails)
            FighterHudNow = _driver.Scheme == ControlScheme.FixedWing ? CockpitHudProjector.ModelOf(w, _driver.Unit) : default;
            long hudT = Fdp.Presentation.WindowManager.WindowTimings.Start();   // ⭐ W-P1
            PlayerHudLayer.Draw(w, _driver.Unit, camera, size, font, HudOn, ScoreboardHeld);
            Fdp.Presentation.WindowManager.WindowTimings.Record("(HUD layer)", hudT);   // ⭐ H1 / H2 (CE-4226..4228) — the training and game HUD, the kill feed, the streak, the bounty
            DrawMessages(w, _driver.Unit, size, font);   // ⭐ CE-1461 W-M7 (SR-106) — last, so nothing draws over a subtitle or the log
        }

        /// <summary>
        /// ⭐ <c>CE-1215</c> (§8j H-1, H-2) — what <see cref="Hrot.UI.Common.Effects.HitFeedback"/> says about the possessed unit: a HIT
        /// MARKER (a cross round the crosshair, white; red when the one he hit is down) for <see cref="Hrot.UI.Common.Effects.HitFeedback.MarkerSeconds"/>
        /// after he hit someone; a red DAMAGE ARC at the screen's edge toward where each hit on him came from, fading over
        /// <see cref="Hrot.UI.Common.Effects.HitFeedback.ArcSeconds"/>, the thicker the more damage. Each read once a frame from sim time.
        /// </summary>
        private void DrawHitFeedback(EntityRepository w, MapCamera3D camera, int cx, int cy)
        {
            if (Hrot.UI.Common.Effects.HitFeedback.Of(w) is not { } feedback) return;
            var unit = _driver!.Unit;
            double now = Fdp.Toolkit.Time.SimClock.Of(w).TotalTime;
            // ⭐ CE-4148 — the marker is hud.hit-marker, the arc is hud.damage-arc
            if (HudOn(Hrot.Common.Infrastructure.HudFeatures.HitMarker))
            foreach (var hit in feedback.Recent(now, Hrot.UI.Common.Effects.HitFeedback.MarkerSeconds))
            {
                if (hit.Shooter != unit) continue;
                var colour = Fdp.Toolkit.Combat.CombatLife.IsDestroyed(w, hit.Target) ? Color.Red : Color.White;
                for (int sx = -1; sx <= 1; sx += 2)
                    for (int sy = -1; sy <= 1; sy += 2)
                        Raylib.DrawLineEx(new Vector2(cx + sx * 7, cy + sy * 7), new Vector2(cx + sx * 14, cy + sy * 14), 2f, colour);
                break;
            }
            if (!HudOn(Hrot.Common.Infrastructure.HudFeatures.DamageArc)) return;
            float radius = MathF.Min(camera.Viewport.X, camera.Viewport.Y) * 0.38f;
            foreach (var hit in feedback.Recent(now, Hrot.UI.Common.Effects.HitFeedback.ArcSeconds))
            {
                if (hit.Target != unit) continue;
                Vector3? shooterAt = !hit.Shooter.IsNull && w.IsAlive(hit.Shooter) && w.HasComponent<SimTransform>(hit.Shooter)
                    ? w.GetComponentRO<SimTransform>(hit.Shooter).Position : null;
                if (Hrot.UI.Common.Effects.HitFeedback.FromWhere(hit, shooterAt) is not { } from
                    || Hrot.UI.Common.Effects.HitFeedback.ScreenAngle(camera.Forward, from) is not { } angle) continue;
                float fade = 1f - (float)((now - hit.Time) / Hrot.UI.Common.Effects.HitFeedback.ArcSeconds);
                float thick = HitArcThickness(hit.Damage);
                Raylib.DrawRing(new Vector2(cx, cy), radius, radius + thick, angle - 22f, angle + 22f, 24,
                                new Color(220, 30, 30, (int)(200 * Math.Clamp(fade, 0f, 1f))));
            }
        }

        /// <summary>⭐ S1d-3 — what the label and the strip call a device, and its icon and colour. ⭐ CE-11080 — the rule is <see cref="Hrot.Look.Devices.DeviceSources.Of"/>
        /// (the shared look library, so the IG gateway sends the same label); this maps its glyph and colour onto the station's.</summary>
        public static (string Label, string Short, string Icon, Color Colour) SourceLook(EntityRepository w, Entity device)
        {
            var look = Hrot.Look.Devices.DeviceSources.Of(w, device);
            return (look.Label, look.Short, GlyphOf(look.Glyph), new Color(look.Colour.R, look.Colour.G, look.Colour.B, look.Colour.A));
        }

        /// <summary>⭐ CE-11080 — the station's FontAwesome glyph for a source glyph.</summary>
        public static string GlyphOf(Hrot.Look.Devices.SourceGlyph glyph) => glyph switch
        {
            Hrot.Look.Devices.SourceGlyph.Eye => HudText.Eye,
            Hrot.Look.Devices.SourceGlyph.Binoculars => HudText.Binoculars,
            Hrot.Look.Devices.SourceGlyph.Video => HudText.Video,
            Hrot.Look.Devices.SourceGlyph.Rocket => HudText.Rocket,
            _ => HudText.Crosshairs,
        };

        /// <summary>⭐ D-71 — the VIEW label's mode word for a device's sensor (null in DAY: no word) and its colours (mockup devices-hud-sensor.svg ②).</summary>
        public static string? ModeWord(Fdp.Toolkit.Behavior.Devices.ViewSensor sensor) => sensor switch
        {
            Fdp.Toolkit.Behavior.Devices.ViewSensor.NightVision => "NV",
            Fdp.Toolkit.Behavior.Devices.ViewSensor.Thermal => "THERMAL",
            _ => null,
        };
        private const string ModeDot = "·";
        /// <summary>The mode word's colours: NV the tube's green, THERMAL a warm white.</summary>
        public static readonly Color NightVisionWord = new(156, 255, 106, 255), ThermalWord = new(255, 232, 200, 255);

        /// <summary>⭐ SD-S2d — the VIEW label's top (in the 460-px device frame): under the device's top-right status. The rangefinder's lamp (panel 6) puts it at
        /// 94; the drone OSD's battery and link row (devices-hud-drone.svg, its 640-px frame's y 48 = 34.5 here) puts it just under that row — the drone OSD has no
        /// lamp, and at 94 the label would sit in the empty middle of the right edge. One label, one rule: the row it sits under is the device's.</summary>
        public static float ViewLabelTop(EntityRepository w, Entity device)
            => !device.IsNull && w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>() && w.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(device)
               && w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(device).Behavior.Equals(DroneStationName) ? 48f * MockupWidth / 640f : 94f;

        private static readonly FixedString64 DroneStationName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation);
        /// <summary>The mockup kit's colours (C.BLUE, C.TEAL, C.RED).</summary>
        public static readonly Color EyeBlue = ColourOf(Hrot.Look.Devices.DeviceSources.EyeBlue), DeviceTeal = ColourOf(Hrot.Look.Devices.DeviceSources.DeviceTeal),
                                     DeviceRed = ColourOf(Hrot.Look.Devices.DeviceSources.DeviceRed);   // ⭐ CE-11080 — the shared colours
        private static Color ColourOf(Hrot.Look.Rgba c) => new(c.R, c.G, c.B, c.A);

        /// <summary>The mockup frame's width (px) — the label and the strip are laid out in its numbers and fitted as the device HUD's canvas.</summary>
        private const float MockupWidth = 460f;

        /// <summary>
        /// ⭐⭐ S1d-3 (mockup <c>devices-hud.svg</c> panel 6) — the view's SOURCE: while bound to a device, the <c>VIEW ▸ &lt;device&gt;</c> label (its icon in
        /// its colour) top-right under the device's lamp; while switching (<see cref="SwitchStripSeconds"/>), the cycle strip — the plain eye, then each
        /// device he operates — the selection framed. Laid out in the mockup's frame numbers through the device HUD's canvas fit, so both line up.
        /// </summary>
        private void DrawViewSource(EntityRepository w, Vector2 viewSize, Font? font)
        {
            if (BoundDevice.IsNull && !Switching) return;
            Fdp.Toolkit.Diagnostics.Gizmos.ViewCanvas.Fit(viewSize, out var origin, out float scale);
            float k = scale * Fdp.Toolkit.Diagnostics.Gizmos.ViewCanvas.Width / MockupWidth;
            Vector2 P(float x, float y) => origin + new Vector2(x, y) * k;
            var grey = new Color(160, 160, 170, 255);
            if (!BoundDevice.IsNull)
            {
                var look = SourceLook(w, BoundDevice);
                // ⭐ D-71 (mockup devices-hud-sensor.svg ②; user 2026-11-30) — the device's sensor mode after its name: NV green, THERMAL warm white, nothing in DAY
                string? mode = Fdp.Toolkit.Behavior.Devices.DeviceSensors.TryViewOf(w, BoundDevice, out var sensor) ? ModeWord(sensor) : null;
                float nameW = HudText.Measure(font, look.Label, 11f * k) / k;
                float modeW = mode != null ? 8f + HudText.Measure(font, ModeDot, 11f * k) / k + 4f + HudText.Measure(font, mode, 11f * k) / k : 0f;
                float lw = 56f + nameW + modeW + 13f;   // the mockup: the name at +56, 13 past its end
                float lx = MockupWidth - 14f - lw, top = ViewLabelTop(w, BoundDevice);   // ⭐ SD-S2d — the row it sits under is the device's
                var at = P(lx, top);
                Raylib.DrawRectangleRounded(new Rectangle(at.X, at.Y, lw * k, 20f * k), 0.3f, 4, new Color(0, 0, 0, 178));
                HudText.DrawIcon(look.Icon, P(lx + 6f, top + 3f).X, P(lx + 6f, top + 3f).Y, 13f * k, look.Colour);
                LabelText(font, "VIEW", P(lx + 24f, top + 14.5f), 10.5f * k, grey);
                LabelText(font, look.Label, P(lx + 56f, top + 14.5f), 11f * k, Color.White, bold: true);
                if (mode != null)
                {
                    float mx = lx + 56f + nameW + 8f;
                    LabelText(font, ModeDot, P(mx, top + 14.5f), 11f * k, new Color(160, 160, 170, 255));
                    LabelText(font, mode, P(mx + HudText.Measure(font, ModeDot, 11f * k) / k + 4f, top + 14.5f), 11f * k,
                              sensor == Fdp.Toolkit.Behavior.Devices.ViewSensor.Thermal ? ThermalWord : NightVisionWord, bold: true);
                }
            }
            if (!Switching) return;
            int n = _sourceCount + 1;
            float sx = MockupWidth / 2f - 45f * n + 5f;   // the strip (90 n + 2 wide) centred — the mockup: 3 sources at 100
            var strip = P(sx - 6f, 138f);
            Raylib.DrawRectangleRounded(new Rectangle(strip.X, strip.Y, (90f * n + 2f) * k, 30f * k), 0.25f, 4, new Color(0, 0, 0, 178));
            for (int i = 0; i < n; i++)
            {
                var d = i == 0 ? Entity.Null : _sources[i - 1];
                var look = SourceLook(w, d);
                bool sel = d == BoundDevice;
                float cx = sx + i * 90f;
                if (sel)
                {
                    var box = new Rectangle(P(cx, 141f).X, P(cx, 141f).Y, 86f * k, 24f * k);
                    Raylib.DrawRectangleRounded(box, 0.3f, 4, new Color(52, 52, 62, 255));
                    Raylib.DrawRectangleRoundedLinesEx(box, 0.3f, 4, 1.3f * k, new Color(200, 200, 212, 255));
                }
                var c = look.Colour;
                HudText.DrawIcon(look.Icon, P(cx + 6f, 146f).X, P(cx + 6f, 146f).Y, 13f * k, sel ? c : new Color(c.R, c.G, c.B, (byte)153));
                LabelText(font, look.Short, P(cx + 24f, 158f), 10.5f * k, sel ? Color.White : new Color(154, 154, 164, 255), bold: sel);
            }
        }

        /// <summary>⭐ SD-S5v (D-123) — the hover frame's colour (the mockups' gold) and a refused chip's (grey — a latching control another source owns, D-135).</summary>
        public static readonly Color HoverColour = new(255, 215, 0, 255), HoverRefusedColour = new(138, 138, 150, 255);

        /// <summary>⭐⭐ SD-S5v (§3.13e D-123, mockup <c>devices-hud.svg</c> panels 2 / 4) — the VIRTUAL PANEL's hover: a frame around the HUD chip under the free
        /// cursor (POINT), station-local (the device and its HUD never know). Laid out through the HUD canvas's fit, 3 / 20 of the chip's height outside it.</summary>
        private void DrawPanelHover(Vector2 viewSize)
        {
            if (BoundDevice.IsNull || _driver?.Panel is not { Looking: false, Hovered: { } p } panel) return;
            Fdp.Toolkit.Diagnostics.Gizmos.ViewCanvas.Fit(viewSize, out var origin, out float scale);
            float m = p.PanelH * 0.15f;
            var at = origin + new Vector2(p.PanelX - m, p.PanelY - m) * scale;
            var rect = new Rectangle(at.X, at.Y, (p.PanelW + 2f * m) * scale, (p.PanelH + 2f * m) * scale);
            Raylib.DrawRectangleRoundedLinesEx(rect, 0.25f, 4, MathF.Max(1f, p.PanelH * 0.1f * scale), panel.HoverRefused ? HoverRefusedColour : HoverColour);
            LastHover = rect;
        }

        /// <summary>⭐ SD-S5v — the hover frame drawn last (rails; zero size when none).</summary>
        public Rectangle LastHover { get; private set; }

        /// <summary>⭐ SD-S7 R-1 (D-197, mockup <c>devices-hud-rifle.svg</c> panels 33–36) — the mode banner's texts.</summary>
        public const string WeaponBannerText = "WEAPON — LMB fires", PointBannerText = "POINT — LMB clicks the HUD";

        /// <summary>⭐⭐ SD-S7 R-1 (D-197) — the station adapter's MODE BANNER over a WEAPON device's view, top right (the mockup's 24-px box, its right edge 30 px in, y 34):
        /// the crosshairs icon and "WEAPON — LMB fires" in gold with a gold rim, or the pointer and "POINT — LMB clicks the HUD" in white with a grey rim; the key P in its box.
        /// Laid out through the HUD canvas's fit. Station-local (the device and its HUD never know).</summary>
        private void DrawWeaponBanner(Vector2 viewSize, Font? font)
        {
            LastBanner = default;
            if (BoundDevice.IsNull || _driver?.Panel is not { IsWeaponDevice: true } panel) return;
            Fdp.Toolkit.Diagnostics.Gizmos.ViewCanvas.Fit(viewSize, out var origin, out float scale);
            float k = Fdp.Toolkit.Diagnostics.Gizmos.ViewCanvas.Width / 640f * scale;   // mockup px → screen px
            bool weapon = panel.WeaponMode;
            string text = weapon ? WeaponBannerText : PointBannerText;
            float w = HudText.Measure(font, text, 11.5f * k) / k + 62f;   // the mockup: the text's width (at 11.5 mockup px) + 62
            var at = origin + new Vector2((640f - 30f - w) * k, 34f * k);
            var rect = new Rectangle(at.X, at.Y, w * k, 24f * k);
            var gold = new Color(255, 215, 0, 255);
            Raylib.DrawRectangleRounded(rect, 0.25f, 4, new Color(0, 0, 0, 158));
            Raylib.DrawRectangleRoundedLinesEx(rect, 0.25f, 4, 1.2f * k, weapon ? gold : new Color(138, 138, 150, 255));
            HudText.DrawIcon(weapon ? HudText.Crosshairs : HudText.Pointer, at.X + 8f * k, at.Y + 5f * k, 13f * k, weapon ? gold : new Color(200, 200, 208, 255));
            LabelText(font, text, new Vector2(at.X + 28f * k, at.Y + 16.5f * k), 11.5f * k, weapon ? gold : Color.White, bold: true);
            var key = new Rectangle(at.X + (w - 22f) * k, at.Y + 5f * k, 14f * k, 14f * k);
            Raylib.DrawRectangleRoundedLinesEx(key, 0.2f, 3, 1f * k, new Color(200, 200, 208, 255));
            LabelText(font, "P", new Vector2(key.X + 4f * k, at.Y + 15.5f * k), 9.5f * k, new Color(200, 200, 208, 255), bold: true);
            LastBanner = rect;
            LastBannerWeapon = weapon;
        }

        /// <summary>⭐ SD-S7 R-1 — the mode banner drawn last (rails; zero size when none) and whether it said WEAPON.</summary>
        public Rectangle LastBanner { get; private set; }
        /// <inheritdoc cref="LastBanner"/>
        public bool LastBannerWeapon { get; private set; }

        /// <summary>A label with its BASELINE at <paramref name="baseline"/> (the mockup's SVG text y) and the HUD's dark halo; bold = drawn twice.</summary>
        private static void LabelText(Font? font, string text, Vector2 baseline, float size, Color colour, bool bold = false)
        {
            float top = baseline.Y - size * 0.79f;   // Roboto's baseline in raylib's glyph box (GizmoMap's ViewCanvasDrawer.BaselineFraction)
            var halo = new Color(0, 0, 0, 153);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0) HudText.Draw(font, text, baseline.X + dx, top + dy, size, halo);
            HudText.Draw(font, text, baseline.X, top, size, colour);
            if (bold) HudText.Draw(font, text, baseline.X + 0.6f, top, size, colour);
        }

        /// <summary>⭐ <c>CE-1220</c> (§8k K-1) — how long the fall screen fades to its colour (s), how long a kill cam runs (s), and how long a
        /// release just after a hit waits for the death (s).</summary>
        public const float FallFadeSeconds = 1f, KillCamSeconds = 3f, FallGraceSeconds = 0.5f;
        private float _releasedAt = -1f;

        /// <summary>⭐ <c>CE-1220</c> — the world this station reads (the fall screen's camera reads it too).</summary>
        internal EntityRepository? World => _world();

        /// <summary>⭐ <c>CE-1220</c> — the fall screen while one is up (he was killed while held), else null.</summary>
        public FallScreen? Fall { get; private set; }

        /// <summary>⭐ <c>CE-1220</c> — true for <see cref="FallGraceSeconds"/> after the release was first seen.</summary>
        private bool WaitingForDeath()
        {
            if (_releasedAt < 0f) _releasedAt = Clock;
            return Clock - _releasedAt < FallGraceSeconds;
        }

        private static bool JustHit(EntityRepository w, Entity unit)
            => Hrot.UI.Common.Effects.HitFeedback.Of(w) is { } fb
               && fb.Recent(Fdp.Toolkit.Time.SimClock.Of(w).TotalTime, 1.0).Any(h => h.Target == unit);

        /// <summary>⭐ <c>CE-1220</c> (§8k K-1) — he fell while held: drop the first-person driver but keep the 3-D view (the fall screen's
        /// camera holds it); who hit him is the last shooter <c>HitFeedback</c> saw on him.</summary>
        private void BeginFall(EntityRepository w, Entity dead)
        {
            var feedback = Hrot.UI.Common.Effects.HitFeedback.Of(w);
            var killer = Entity.Null;
            if (feedback != null)
                foreach (var hit in feedback.Recent(Fdp.Toolkit.Time.SimClock.Of(w).TotalTime, Hrot.UI.Common.Effects.HitFeedback.KeepSeconds))
                    if (hit.Target == dead && !hit.Shooter.IsNull) killer = hit.Shooter;
            Leave(restore: false);
            Fall = new FallScreen(this, dead, killer, Clock);
            _view.Camera3D.Driver = Fall;
        }

        /// <summary>⭐ <c>CE-1220</c> — Esc on the fall screen: the map as the operator had it before he took the man.</summary>
        internal void EndFall()
        {
            Fall = null;
            _view.Camera3D.Driver = null;
            RestoreView();
        }

        /// <summary>⭐ <c>CE-1220</c> — J on the fall screen (R-3076; was Tab): the first living man of the fallen man's squad (his leader, the men naming that
        /// leader, his own men — <see cref="SquadRoster"/>); nothing when none is left.</summary>
        internal void FallToSquadMate()
        {
            if (Fall == null || _world() is not { } w || !HudOn(Hrot.Common.Infrastructure.HudFeatures.SquadTakeoverAfterDeath)) return;   // ⭐ CE-4148
            var roster = SquadRoster.Of(w, Fall.Dead);
            if (roster.Count > 0) SwitchTo(roster[0].Unit);
        }

        /// <summary>⭐ <c>CE-1220</c> — the fall screen's shade and lines (and the kill cam's label).</summary>
        private void DrawFall(EntityRepository w)
        {
            var size = _view.Camera3D.Viewport;
            var font = HudText.Font();
            var fall = Fall!;
            bool cam = fall.KillCamOn(Clock);
            float fade = Math.Clamp((Clock - fall.Since) / FallFadeSeconds, 0f, 1f);
            Raylib.DrawRectangle(0, 0, (int)size.X, (int)size.Y, new Color(70, 0, 0, (int)((cam ? 60 : 170) * fade)));
            if (fade < 1f && !cam) return;
            string head = cam ? $"KILL CAM - {fall.KillerName(w)}" : $"KILLED - by {fall.KillerName(w)}";
            var options = new List<string>();
            if (HudOn(Hrot.Common.Infrastructure.HudFeatures.SquadTakeoverAfterDeath) && SquadRoster.Of(w, fall.Dead).Count > 0) options.Add("J  a squad mate");   // R-3076 (was Tab)
            if (fall.CanKillCam(w)) options.Add("K  who hit you");
            options.Add("Esc  the map");
            string opts = string.Join("     ", options);
            int hw = (int)HudText.Measure(font, head), ow = (int)HudText.Measure(font, opts);
            int cy = cam ? 60 : (int)size.Y / 2 - HudLineHeight;
            HudText.Draw(font, head, (int)size.X / 2 - hw / 2, cy, cam ? Color.Gold : new Color(255, 120, 120, 255));
            HudText.Draw(font, opts, (int)size.X / 2 - ow / 2, cy + HudLineHeight + 8, Color.White);
        }

        /// <summary>⭐ <c>CE-1220</c> (§8k K-1) — a possessed man knocked DOWN (alive, <c>Effects.IsKnockedDown</c>): the view dims, "DOWN".</summary>
        private void DrawDown(EntityRepository w, MapCamera3D camera)
        {
            if (!Fdp.Toolkit.Combat.Effects.IsKnockedDown(w, _driver!.Unit)) return;
            var size = camera.Viewport;
            Raylib.DrawRectangle(0, 0, (int)size.X, (int)size.Y, new Color(0, 0, 0, 120));
            var font = HudText.Font();
            const string down = "DOWN";
            HudText.Draw(font, down, (int)size.X / 2 - (int)HudText.Measure(font, down) / 2, (int)size.Y / 3, new Color(255, 170, 60, 255));
        }

        /// <summary>⭐ <c>CE-1218</c> (§8k M-1) — how far the 2-D map's camera stands off him when it opens (m): a few hundred metres across.</summary>
        public const float PeekDistance = 400f;
        private float _peekEndedAt = -1f;
        private bool _peekJustBegun;   // ⭐ CE-1295

        /// <summary>⭐ <c>CE-1218</c> (§8k M-1) — is the operator looking at the 2-D map (M) while still holding his unit?</summary>
        public bool MapPeek { get; private set; }

        /// <summary>⭐ <c>CE-1218</c> — the clock of the frame the peek ended (the driver ignores that frame's M, the same press).</summary>
        internal float PeekEndedAt => _peekEndedAt;

        /// <summary>⭐ <c>CE-1218</c> (§8k M-1) — the 2-D map, centred on him; possession kept (the driver stays, so the map's own shortcuts stay
        /// silent and nothing re-enters first person); the cursor freed to pan.</summary>
        internal void BeginMapPeek(FpsCameraDriver driver)
        {
            if (_world() is not { } w || !w.IsAlive(driver.Unit) || !w.HasComponent<SimTransform>(driver.Unit)) return;
            var at = w.GetComponentRO<SimTransform>(driver.Unit).Position;
            MapPeek = true;
            _peekJustBegun = true;   // ⭐ CE-1295 — this frame's M opened it; the end check skips that frame
            driver.Input?.SetCursorLocked(false);
            _view.ShowPose(new CameraPose(at, PeekDistance, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch));
        }

        /// <summary>⭐ <c>CE-1218</c> — back to his eyes (M on the map): the 3-D view again, the driver places it next frame; the cursor locked.</summary>
        internal void EndMapPeek()
        {
            MapPeek = false;
            _peekJustBegun = false;
            _peekEndedAt = Clock;
            if (_driver == null) return;
            _driver.Input?.SetCursorLocked(true);
            _view.ShowPose(_view.Camera3D.Pose with { Pitch = 0f });   // any non-overhead pose is the 3-D view; the driver places it
        }

        /// <summary>⭐ <c>CE-1218</c> — the one line on the map while he is held: how to come back.</summary>
        private void DrawPeekHint()
        {
            var font = HudText.Font();
            const string hint = "M - back to first person (he is holding still)";
            var size = _view.Camera3D.Viewport;
            int w = (int)HudText.Measure(font, hint);
            Raylib.DrawRectangle((int)size.X / 2 - w / 2 - 8, 8, w + 16, HudLineHeight + 4, new Color(0, 0, 0, 160));
            HudText.Draw(font, hint, (int)size.X / 2 - w / 2, 10, Color.Gold);
        }

        /// <summary>⭐ <c>CE-1217</c> (§8k C-1) — the compass strip at the top: ±60° of heading, a tick every 15°, the eight points named, the
        /// heading's number in a box in the middle; every scheme (the flyer's HDG line stays).</summary>
        private static void DrawCompass(MapCamera3D camera, Font? font, int cx)
        {
            float heading = FpsCompass.Heading(camera.Forward);
            int half = (int)MathF.Min(camera.Viewport.X * 0.3f, 360f), top = 12, height = 30;
            Raylib.DrawRectangle(cx - half - 8, top - 4, 2 * half + 16, height + 8, new Color(0, 0, 0, 110));
            foreach (var (at, degrees, label) in FpsCompass.Ticks(heading))
            {
                int x = cx + (int)(at * half);
                bool major = label.Length > 0;
                Raylib.DrawLine(x, top, x, top + (major ? 10 : 6), new Color(255, 255, 255, major ? 230 : 150));
                if (major) HudText.Draw(font, label, x - (int)HudText.Measure(font, label) / 2, top + 10, Color.White);
            }
            string mid = ((int)MathF.Round(heading) % 360).ToString("000");
            int mw = (int)HudText.Measure(font, mid);
            Raylib.DrawRectangle(cx - mw / 2 - 4, top + height + 2, mw + 8, HudLineHeight, new Color(0, 0, 0, 150));
            HudText.Draw(font, mid, cx - mw / 2, top + height + 4, Color.Gold);
        }

        /// <summary>⭐ <c>CE-1217</c> (§8k C-2) — the names of his side's units within 50 m over their heads (the top of the drawn body, else
        /// a man's 1.9 m), small and green — his own men brighter.</summary>
        private void DrawFriends(EntityRepository w, MapCamera3D camera, Font? font)
        {
            var map = w.HasSingletonManaged<NetworkEntityMap>() ? w.GetSingletonManaged<NetworkEntityMap>() : null;
            foreach (var friend in FriendMarks.Of(w, _driver!.Unit, camera.Eye))
            {
                float top = map != null && map.TryGetNetworkId(friend.Unit, out int id) && Bodies?.TopAbove(id) is { } t ? t : 1.9f;
                if (!OnScreen(camera, friend.At + new Vector3(0f, 0f, top + 0.1f), out var screen)) continue;
                int tw = (int)HudText.Measure(font, friend.Name);
                HudText.Draw(font, friend.Name, (int)screen.X - tw / 2, (int)screen.Y - HudFontSize,
                             friend.Mine ? new Color(140, 255, 140, 255) : new Color(90, 200, 90, 210));
            }
        }

        /// <summary>⭐ <c>CE-1216</c> (§8k S-2) — how long a near miss darkens the edges (s), and how much one pass adds (they stack to 1).</summary>
        public const float ShockSeconds = 0.4f, ShockPerPass = 0.5f;
        private readonly Hrot.UI.Common.Audio.RoundPasses _passes = new();

        /// <summary>⭐ <c>CE-1216</c> (§8k S-2) — 0 … 1: how hard the last near misses darkened the view's edges.</summary>
        public float Shock { get; private set; }

        /// <summary>⭐ <c>CE-1216</c> (§8k S-1) — the sim's own spread of his shots (<see cref="Fdp.Toolkit.Combat.HitModel.Sigma"/>, radians,
        /// the half-width) with the selected weapon, on this node's copy of him; 0 when the weapon states none.</summary>
        public static float SpreadOf(EntityRepository w, Entity unit, int slot)
        {
            var (platform, mount) = FpsZoom.PlatformOf(w, unit, slot);
            if (platform.IsNull || !w.IsAlive(platform)) return 0f;
            return Fdp.Toolkit.Combat.HitModel.Sigma(w, platform, Fdp.Toolkit.Combat.CombatTkb.MountOf(w, platform, mount),
                                                     Fdp.Toolkit.Time.SimClock.Of(w).TotalTime);
        }

        /// <summary>⭐ <c>CE-1216</c> (§8k S-1) — the spread ring's radius on the screen (px): σ at the view's vertical field of view.</summary>
        public static float SpreadRadiusPx(float sigma, float fovDegrees, float viewportHeight)
            => sigma <= 0f ? 0f : MathF.Tan(sigma) / MathF.Tan(fovDegrees * MathF.PI / 360f) * viewportHeight / 2f;

        /// <summary>⭐ <c>CE-1216</c> (§8k S-1, S-2) — the spread ring round the crosshair, and the edges darkened by near misses.</summary>
        private void DrawSpreadAndShock(EntityRepository w, MapCamera3D camera, int cx, int cy)
        {
            // ⭐ CE-4148 — the ring is hud.spread-ring, the dark edges hud.near-miss
            float r = HudOn(Hrot.Common.Infrastructure.HudFeatures.SpreadRing)
                ? SpreadRadiusPx(SpreadOf(w, _driver!.Unit, _driver.Mount), camera.FovyDegrees, camera.Viewport.Y) : 0f;
            if (r >= 4f) Raylib.DrawCircleLines(cx, cy, MathF.Min(r, camera.Viewport.Y / 2f), new Color(255, 255, 255, 110));
            if (Shock <= 0f || !HudOn(Hrot.Common.Infrastructure.HudFeatures.NearMiss)) return;
            int width = (int)camera.Viewport.X, height = (int)camera.Viewport.Y, band = (int)(MathF.Min(width, height) * 0.18f);
            var dark = new Color(0, 0, 0, (int)(170 * Shock));
            var clear = new Color(0, 0, 0, 0);
            Raylib.DrawRectangleGradientH(0, 0, band, height, dark, clear);
            Raylib.DrawRectangleGradientH(width - band, 0, band, height, clear, dark);
            Raylib.DrawRectangleGradientV(0, 0, width, band, dark, clear);
            Raylib.DrawRectangleGradientV(0, height - band, width, band, clear, dark);
        }

        /// <summary>⭐ <c>CE-1215</c> (H-2) — the damage arc's thickness (px): 6 for an unknown damage (a remote hit, a blow), growing with
        /// the damage up to 18.</summary>
        public static float HitArcThickness(float damage) => damage <= 0f ? 6f : Math.Clamp(6f + damage * 0.2f, 6f, 18f);

        /// <summary>⭐ <c>CE-1213</c> — the wheel's ring radius (px): the labels sit on it.</summary>
        public const int WheelRadius = 130;

        /// <summary>⭐ <c>CE-1213</c> — the command wheel: a dark disc, one label per order on the ring (the one under the cursor lit), the
        /// cursor; "no men under your command" when the ring is empty.</summary>
        private void DrawWheel(Font? font, int cx, int cy)
        {
            var items = _driver!.WheelItems;
            Raylib.DrawCircle(cx, cy, WheelRadius + 60, new Color(0, 0, 0, 110));
            Raylib.DrawCircleLines(cx, cy, CommandWheel.DeadZonePx, new Color(255, 255, 255, 90));
            if (items.Count == 0)
            {
                const string none = "no men under your command";
                HudText.Draw(font, none, cx - (int)HudText.Measure(font, none) / 2, cy - HudLineHeight / 2, Color.LightGray);
            }
            int lit = CommandWheel.Pick(_driver.WheelCursor, items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                var at = new Vector2(cx, cy) + CommandWheel.Direction(i, items.Count) * WheelRadius;
                int tw = (int)HudText.Measure(font, items[i].Name);
                Raylib.DrawRectangle((int)at.X - tw / 2 - 8, (int)at.Y - HudLineHeight / 2 - 2, tw + 16, HudLineHeight + 4,
                                     i == lit ? new Color(230, 150, 40, 220) : new Color(20, 20, 20, 200));
                HudText.Draw(font, items[i].Name, (int)at.X - tw / 2, (int)at.Y - HudLineHeight / 2 + 2, Color.White);
            }
            Raylib.DrawCircle(cx + (int)_driver.WheelCursor.X, cy + (int)_driver.WheelCursor.Y, 4f, Color.White);
        }

        /// <summary>The HUD's text size and line pitch (px).</summary>
        public const int HudFontSize = 20, HudLineHeight = 24;

        /// <summary>
        /// ⭐ CE-1140 — where the HUD block starts: the BOTTOM-LEFT corner of the visible map (<see cref="Fdp.Presentation.WindowManager.OpenMapArea"/>
        /// — the dockspace's open hole, so no docked panel covers it), out of the forward view. 🔒 User, 2026-10-16: <i>"the HUD could rather
        /// be in the left bottom side of the screen, not obstructing the forward view"</i>. ⛔ SUPERSEDED: CE-1079 put it under the crosshair
        /// because the window's corners were hidden by the panels — the open area answers that now.
        /// </summary>
        public static (int X, int Y) HudOrigin(Vector2 viewport, int lineCount, int width)
        {
            var at = Fdp.Presentation.WindowManager.OpenMapArea.Corner(viewport, left: true, top: false, width, lineCount * HudLineHeight, margin: 16f);
            return ((int)Math.Max(8f, at.X), (int)Math.Max(8f, at.Y));
        }

        /// <summary>⭐ CE-1078 — where the locked shot is: on its unit while it stands, else the locked point. ⭐ CE-1125 — the point the
        /// crosshair put on him, carried with him (the same rule the shot follows, <c>AimPoint.Operator</c>), not his middle.</summary>
        private static Vector3 LockedWorldPoint(EntityRepository w, FpsCameraDriver d)
            => d.LockedTarget != 0 && w.HasSingletonManaged<NetworkEntityMap>()
               && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(d.LockedTarget, out var e) && w.IsAlive(e) && w.HasComponent<SimTransform>(e)
                ? Fdp.Toolkit.Combat.AimPoint.Operator(w, e, Fdp.Toolkit.Combat.AimPoint.FromUnitFrame(w, e, d.LockedLocal)) : d.LockedPoint;

        /// <summary>
        /// ⭐ CE-1078 — where the selected weapon's turret points: along its posed barrel (the hull's heading + <see cref="TurretPose"/>),
        /// as far out as the crosshair's point. Null for a weapon on no turret. ⚠ The pose carries the ballistic elevation, so at long
        /// range the ring sits a little above the target when the gun is laid.
        /// </summary>
        /// <summary>⭐ <c>CE-1359</c> (docs/DESIGN_Weapon_Layers.md W-8c) — the words under the crosshair while the selected gun cannot traverse
        /// to it (a door gun's arc): its fire is held, so the operator is told why.</summary>
        public const string BeyondArcText = "OUT OF ARC - the gun cannot turn there, fire held";

        /// <summary>⭐ CE-4600 (B-3b) — the contact cue drawn last frame (null = none): a rail's read.</summary>
        public Hrot.UI.Common.Effects.ContactCues.Cue? LastContactCue { get; private set; }

        /// <summary>⭐ CE-4600 (B-3b; mockup vehicle-breaching.svg) — the cue's colour by what the contact did: amber while breaking (the HUD's hold colour), red too strong, green breached.</summary>
        public static Color CueColour(Fdp.Toolkit.Terrain.ContactBreachKind kind) => kind switch
        {
            Fdp.Toolkit.Terrain.ContactBreachKind.Pushing => new Color(255, 170, 40, 255),
            Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong => new Color(230, 85, 85, 255),
            _ => new Color(91, 208, 106, 255),
        };

        /// <summary>⭐ <c>CE-1359</c> — the crosshair's point is beyond the selected gun's limited traverse (<c>BallisticAim.BeyondTraverse</c>,
        /// the rule its weapon brain holds the fire by). False for a full-circle turret, a mount with no turret, or out of elevation only.</summary>
        public static bool BeyondTraverse(EntityRepository w, Entity unit, int mount, Vector3 aimAt)
        {
            (unit, mount) = Hud.Resolve(w, unit, mount);
            if (!w.HasComponent<SimTransform>(unit)) return false;
            var dto = Fdp.Toolkit.Combat.CombatTkb.MountOf(w, unit, mount);
            return dto is { TurretIndex: >= 0 } && Fdp.Toolkit.Combat.CombatTkb.TurretOf(w, unit, dto.TurretIndex) is { } turret
                && Fdp.Toolkit.Combat.BallisticAim.BeyondTraverse(w, unit, turret, dto, aimAt);
        }

        /// <summary>⭐ <c>CE-4623</c> (AU-6) — the text under the crosshair while the horse the rider sits on is bolting (backend's <c>AnimalFlags.Bolting</c>).</summary>
        public const string BoltingText = "THE HORSE BOLTS - it is not under your control";

        /// <summary>⭐ <c>CE-4623</c> (AU-6, AR-10) — <paramref name="unit"/> rides a horse that is BOLTING (<c>AnimalState.Flags</c> has <c>Bolting</c>). False for anyone else. Zero allocation (the HUD asks each frame).</summary>
        public static bool IsBolted(EntityRepository w, Entity unit)
        {
            if (!w.IsComponentTypeRegistered<IsEmbarkedTag>() || !w.HasComponent<IsEmbarkedTag>(unit)) return false;
            var host = w.GetComponentRO<IsEmbarkedTag>(unit).VehicleEntity;
            return w.IsAlive(host) && w.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>() && w.HasComponent<Fdp.Toolkit.Animals.AnimalState>(host)
                   && (w.GetComponentRO<Fdp.Toolkit.Animals.AnimalState>(host).Flags & Fdp.Toolkit.Animals.AnimalFlags.Bolting) != 0;
        }

        /// <summary>⭐ <c>CE-4621</c> (docs/designs/vehicle-tactics/DESIGN_Motorcycle.md PL-2, U-3) — the text under the crosshair while it points outside the FIRING SEAT's arc (a pillion's).</summary>
        public const string OutOfSeatArcText = "OUT OF ARC - this seat cannot fire there, fire held";

        /// <summary>
        /// ⭐ <c>CE-4621</c> (PL-2, U-3) — the crosshair's point lies OUTSIDE the arc of the FIRING SEAT <paramref name="unit"/> sits in (a pillion's: a seat that states a
        /// traverse arc and holds no station, PF-1). The arc is the seat's own <c>TraverseMinDeg</c> … <c>TraverseMaxDeg</c>, counter-clockwise from the host's forward, READ
        /// from Min round to Max (so both sides and the rear is <c>70 … 290</c>, or <c>70 … -70</c> through ±180°) — the same reading backend's seat arc (M-2) takes; the cue
        /// shows it BEFORE the shot, where the executor's refusal (<c>OutOfArc</c> on the unit's ActionStatus, the HUD's WEAPON line) only speaks after one. False for any unit
        /// not in such a seat, or a seat with no arc. Zero allocation.
        /// </summary>
        public static bool OutsideSeatArc(EntityRepository w, Entity unit, Vector3 aimAt)
        {
            if (!w.IsComponentTypeRegistered<IsEmbarkedTag>() || !w.HasComponent<IsEmbarkedTag>(unit)) return false;
            var tag = w.GetComponentRO<IsEmbarkedTag>(unit);
            if (!w.IsAlive(tag.VehicleEntity) || !w.HasComponent<SimTransform>(tag.VehicleEntity)) return false;
            var tkb = w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
            if (Carriage.SeatOf(w, tag.VehicleEntity, tag.Seat, tkb) is not { TraverseMinDeg: { } min, TraverseMaxDeg: { } max } seat
                || seat.Role == SeatRole.Station) return false;
            var host = w.GetComponentRO<SimTransform>(tag.VehicleEntity);
            Vector3 from = host.Position;
            if (SeatSwitch.TryEye(w, unit, tkb, out var eye)) from = eye;
            var local = Vector3.Transform(aimAt - from, Quaternion.Inverse(host.Rotation));
            if (local.X * local.X + local.Y * local.Y < 0.01f) return false;
            return !InArc(MathF.Atan2(local.Y, local.X) * 180f / MathF.PI, min, max);
        }

        /// <summary>⭐ CE-4621 — <paramref name="azimuthDeg"/> (counter-clockwise from the host's forward) lies on the arc running counter-clockwise from <paramref name="minDeg"/> to <paramref name="maxDeg"/> (wrapping through ±180° when Max is below Min).</summary>
        public static bool InArc(float azimuthDeg, float minDeg, float maxDeg)
        {
            // ⭐ CE-4621 (backend, at the ui merge) — ONE arc rule: the sim's (WeaponSystems.InTraverse, ccw min → max, a full circle all round),
            //   so the HUD's out-of-arc cue and the seat's hold (AimAndFireExecutor.SeatHold) cannot disagree (ruling 9). Was a degrees copy here.
            const float D = MathF.PI / 180f;
            return Fdp.Toolkit.Combat.WeaponSystems.InTraverse(azimuthDeg * D, minDeg * D, maxDeg * D);
        }

        /// <summary>⭐ <c>CE-2597</c> — where a FIXED mount's round goes for the crosshair's point (<see cref="Fdp.Toolkit.Combat.BodyAim.IntoFixedCone"/>):
        /// the point itself inside the cone, else along the bore at its distance.</summary>
        public static Vector3 FixedMountPoint(EntityRepository w, Entity unit, Fdp.Toolkit.Tkb.Domain.WeaponMountDto dto, Vector3 aimAt)
            => Fdp.Toolkit.Combat.BodyAim.IntoFixedCone(w, unit, dto, aimAt);

        public static Vector3? BarrelPoint(EntityRepository w, Entity unit, int mount, Vector3 aimAt)
        {
            (unit, mount) = Hud.Resolve(w, unit, mount);   // ⭐ CE-1158 — a controlled weapon's own turret
            if (!w.HasComponent<SimTransform>(unit)) return null;
            var dto = Fdp.Toolkit.Combat.CombatTkb.MountOf(w, unit, mount);
            // ⭐ CE-2597 (user: "the aiming cross shown when rockets weapon is selected needs to be adjusted accordingly") — a FIXED mount with a cone
            //   (a pod, a fighter's gun): where its round goes — the crosshair's point inside the cone, else along its bore (which may point below the nose)
            if (dto is { TurretIndex: < 0, FixedConeDeg: > 0f }) return FixedMountPoint(w, unit, dto, aimAt);
            if (!w.IsComponentTypeRegistered<TurretPose>()) return null;
            if (dto is not { TurretIndex: >= 0 } || Fdp.Toolkit.Combat.CombatTkb.TurretOf(w, unit, dto.TurretIndex) is not { } turret) return null;
            var part = Fdp.Toolkit.Combat.TurretParts.Find(w, unit, dto.TurretIndex);
            if (part.IsNull || !w.HasComponent<TurretPose>(part)) return null;
            var hull = w.GetComponentRO<SimTransform>(unit);
            var pose = w.GetComponentRO<TurretPose>(part);
            var pivot = Fdp.Toolkit.Combat.BallisticAim.PivotOf(hull, turret);
            float ce = MathF.Cos(pose.Elevation);
            var local = new Vector3(ce * MathF.Cos(pose.Azimuth), ce * MathF.Sin(pose.Azimuth), MathF.Sin(pose.Elevation));
            return pivot + Vector3.Transform(local, hull.Rotation) * MathF.Max(5f, Vector3.Distance(pivot, aimAt));
        }

        /// <summary>
        /// ⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-9) — where the selected weapon's round would STOP on its way to the crosshair's
        /// point, when that is short of it: from where the round leaves (<c>ShotOrigin</c> — the barrel, or his eye), stopped by the one
        /// penetration rule (<c>TerrainPenetration.Carry</c>). Null when it reaches (within <see cref="BlockedMargin"/>) or no terrain.
        /// </summary>
        public static Vector3? BlockedShot(EntityRepository w, Entity unit, int mount, Vector3 aimAt)
        {
            var (holder, local) = Hud.Resolve(w, unit, mount);
            if (Fdp.Toolkit.World.WorldQuery.Of(w) is not { } terrain || !w.IsAlive(holder) || !w.HasComponent<SimTransform>(holder)) return null;
            var eye = Fdp.Toolkit.Combat.ShotOrigin.Eye(w, holder, out _);
            var origin = Fdp.Toolkit.Combat.ShotOrigin.From(w, holder, local, eye, aimAt, out _);
            float length = Vector3.Distance(origin, aimAt);
            if (length < BlockedMargin * 2f) return null;
            var dto = Fdp.Toolkit.Combat.CombatTkb.MountOf(w, holder, local);
            long ammo = dto != null ? unchecked((long)dto.AmmoGuid) : 0L;
            var (penetration, _) = Fdp.Toolkit.Combat.CombatTkb.RoundOf(w, dto, ammo);
            float damage = 1f;
            if (!Fdp.Toolkit.Combat.TerrainPenetration.Carry(terrain, origin, aimAt, ref damage, ref penetration, out float stopT)) return null;
            return stopT * length < length - BlockedMargin ? Vector3.Lerp(origin, aimAt, stopT) : null;
        }

        /// <summary>⭐ <c>CE-1293</c> (UC-9) — a stop this close to the crosshair's point is the point itself (m).</summary>
        public const float BlockedMargin = 0.5f;

        private static bool OnScreen(MapCamera3D camera, Vector3 world, out Vector2 screen)
        {
            screen = default;
            if (Vector3.Dot(world - camera.Eye, camera.Forward) <= 0.1f) return false;   // behind the eye
            screen = camera.WorldToScreen(world);
            return float.IsFinite(screen.X) && float.IsFinite(screen.Y);
        }

        /// <summary>The HUD's text, apart from drawing (the rails read it).</summary>
        public static class Hud
        {
            /// <summary>⭐ CE-1140 — each kind of line its colour, so the eye finds it: health green → yellow → red by how hurt; the
            /// selected weapon yellow, the others grey-white; LOCKED orange; the stance cyan; the flight line light blue; the keys grey.
            /// 🔒 User, 2026-10-16: <i>"colored texts (different kind of info in different color) to easily find the one the player is interested in"</i>.</summary>
            public static Color ColourOf(EntityRepository w, Entity unit, string line, bool keys)
            {
                if (keys || line.StartsWith("LMB", StringComparison.Ordinal) || line.Contains("Esc release", StringComparison.Ordinal))
                    return new Color(175, 175, 175, 255);
                if (line.StartsWith("HEALTH", StringComparison.Ordinal))
                {
                    float f = w.IsComponentTypeRegistered<Health>() && w.HasComponent<Health>(unit) && w.GetComponentRO<Health>(unit).Max > 0f
                        ? w.GetComponentRO<Health>(unit).Current / w.GetComponentRO<Health>(unit).Max : 1f;
                    return f > 0.6f ? new Color(120, 235, 120, 255) : f > 0.3f ? new Color(250, 210, 80, 255) : new Color(255, 90, 80, 255);
                }
                if (line.StartsWith("> ", StringComparison.Ordinal)) return new Color(255, 220, 90, 255);
                if (line.StartsWith("  ", StringComparison.Ordinal)) return new Color(215, 215, 215, 255);
                if (line.StartsWith("LOCKED", StringComparison.Ordinal)) return new Color(255, 150, 50, 255);
                if (line.StartsWith(HoldPrefix + "HOLD", StringComparison.Ordinal) || line.StartsWith(HoldPrefix + "OUT", StringComparison.Ordinal))
                    return new Color(255, 170, 40, 255);   // ⭐ CE-2317 — amber, as the gizmo draws a hold
                if (line.StartsWith("STANCE", StringComparison.Ordinal)) return new Color(120, 220, 255, 255);
                if (line == LookFreeLine) return new Color(255, 220, 120, 255);   // ⭐ CE-1204
                if (line.StartsWith("SPD", StringComparison.Ordinal)) return new Color(150, 200, 255, 255);
                if (line.StartsWith(CrewControls.HatchPrefix, StringComparison.Ordinal) || line.StartsWith(CrewControls.HeadOutPrefix, StringComparison.Ordinal))
                    return new Color(159, 215, 255, 255);   // ⭐ CE-4670 — the mockup's pale blue
                if (line.StartsWith(CrewControls.LightsPrefix, StringComparison.Ordinal)) return new Color(242, 192, 51, 255);   // the mockup's amber
                return Color.RayWhite;
            }

            public static string[] Lines(EntityRepository w, Entity unit, int mount, bool vehicle, bool hullLocked,
                                         Fdp.Toolkit.Tkb.Domain.StanceId? stance = null, bool shotPending = false,
                                         ControlScheme scheme = ControlScheme.Person, bool running = false, bool lookFree = false,
                                         string? seat = null, string? fireMode = null, (string? Hatch, string? Lights) crew = default)
            {
                var lines = new System.Collections.Generic.List<string>();
                bool flyer = scheme is ControlScheme.Rotorcraft or ControlScheme.FixedWing;
                if (flyer) lines.Add(FlightLine(w, unit));   // ⭐ CE-1095 (§8f P-4)
                if (w.IsComponentTypeRegistered<Health>() && w.HasComponent<Health>(unit))
                {
                    var h = w.GetComponentRO<Health>(unit);
                    lines.Add($"HEALTH {h.Current:0}/{h.Max:0}");
                }
                if (w.IsComponentTypeRegistered<WeaponAmmo>() && w.HasComponent<WeaponAmmo>(unit))
                {
                    var a = w.GetComponentRO<WeaponAmmo>(unit);
                    for (int m = 0; m < Math.Max((int)a.Count, 1); m++) lines.Add(WeaponLine(w, unit, a, m, m == mount));
                }
                // ⭐ CE-1158 (§8h U-5) — and the weapons he CONTROLS (a manned ZU-23: index 32+k), numbered as their keys
                Span<int> slots = stackalloc int[MaxSlots];
                int slotCount = Slots(w, unit, slots);
                for (int i = 0; i < slotCount; i++)
                {
                    if (!Fdp.Toolkit.Combat.WeaponSystems.IsControlledIndex(slots[i])) continue;
                    var weapon = Fdp.Toolkit.Combat.WeaponSystems.ControlledAt(w, unit, slots[i]);
                    if (w.IsComponentTypeRegistered<WeaponAmmo>() && w.HasComponent<WeaponAmmo>(weapon))
                        lines.Add(WeaponLine(w, weapon, w.GetComponentRO<WeaponAmmo>(weapon), 0, slots[i] == mount, key: i + 1));
                    else lines.Add($"{(slots[i] == mount ? "> " : "  ")}{i + 1} {TypeName(w, weapon)?.ToUpperInvariant() ?? "WEAPON"}");
                }
                if (fireMode != null) lines.Add(fireMode);   // ⭐ CE-4143 (§8r R-2) — AIM SIGHT / AIM LOCK beside the weapons
                // ⭐ CE-2317 — the weapon that WANTS to fire and may not says why (the executor's own word on the unit's ActionStatus:
                //   not controlled, no gunner, out of arc, too hot …) — 🔒 user: "i can aim but no way to shoot, something is blocking it"
                if (HoldLine(w, unit) is { } hold) lines.Add(hold);
                if (shotPending) lines.Add("LOCKED - fires when the weapon bears (X cancels)");   // ⭐ CE-1078
                if (!vehicle && !flyer && stance is { } st)
                    lines.Add($"STANCE {st.ToString().ToUpperInvariant()}{(running ? "  RUN" : "")}"   // ⭐ CE-1074 / CE-1143
                              // ⭐ CE-1297 — an order the unit would ignore says so (it used to show the stance and do nothing)
                              + (st != Fdp.Toolkit.Tkb.Domain.StanceId.Standing && Hrot.MuscleCharacter.Animation.Components.LogicalStance.Refuses(w, unit)
                                  ? $"  - {st.ToString().ToUpperInvariant()}: not for this unit" : ""));
                if (lookFree && !vehicle && !flyer) lines.Add(LookFreeLine);   // ⭐ CE-1204 (§8l LK-4)
                if (crew.Hatch != null) lines.Add(crew.Hatch);                 // ⭐ CE-4670 (§7d D-6)
                if (crew.Lights != null) lines.Add(crew.Lights);
                if (seat != null) lines.Add(seat);                             // ⭐ CE-1210 (§8n MS-3)
                lines.Add(scheme switch
                {
                    ControlScheme.FixedWing => $"W/S throttle  A/D turn  Q/Z climb/dive  mouse look  V {(hullLocked ? "free look" : "hull view")}  Esc release",   // ⭐ CE-1351
                    ControlScheme.Rotorcraft => $"W/S fly  A/D turn  Q/Z up/down  mouse look  V {(hullLocked ? "free look" : "hull view")}  Esc release",
                    _ => vehicle
                        ? $"W/S throttle  A/D steer  V {(hullLocked ? "free look" : "hull view")}  Esc release"
                        : lookFree
                            ? "W/S move  A/D turn  Shift run  Ctrl crouch (hold)  C crouch  Z prone  V lock look  Esc release"   // ⭐ CE-1204
                            : "W/A/S/D move  Shift run  Ctrl crouch (hold)  C crouch  Z prone  V free look  Esc release",
                });
                lines.Add("LMB fire  RMB zoom  X cancel  1-4 weapon  R ammo  F use (hold: more)  Q/E lean  T orders  J next man  Tab scores  M map  B view");   // ⭐ CE-1078 / CE-1079 / CE-1158 · ⭐ S1d-3 B cycles the view (CE-1219 dropped)
                return lines.ToArray();
            }

            /// <summary>⭐ <c>CE-1210</c> (§8n MS-3) — the seat line of a vehicle with manned guns: <c>SEAT driver  (G: next seat)</c> or
            /// <c>SEAT M134  (G: next seat)</c>; null when there is no other seat to go to.</summary>
            /// <summary>⭐ <c>CE-1201</c> (§8p OS-1) — the HUD says the view is over his shoulder, and how back.</summary>
            public const string ShoulderLine = "VIEW  over the shoulder  (O: his eyes · wheel: distance · Q/E: shoulder · RMB: aim)";

            public static string? SeatLine(EntityRepository w, Entity unit)
            {
                if (SeatSwitch.SeatsFor(w, unit).Count < 2) return null;   // ⭐ R-4096 — only the seats no other player holds
                string name = SeatSwitch.StationOf(w, unit, out _, out _, out var weapon) ? TypeName(w, weapon)?.ToUpperInvariant() ?? "GUN" : "DRIVER";
                return $"SEAT {name}  (G: next seat)";
            }

            /// <summary>⭐ <c>CE-2317</c> — <c>WEAPON HOLD: …</c> when the unit's weapon row is a hold (<see cref="Fdp.Toolkit.Behavior.Diagnostics.ActionStatusOf.IsHold"/>,
            /// the gizmo's amber set, in its words); null otherwise.</summary>
            public static string? HoldLine(EntityRepository w, Entity unit)
            {
                if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>()
                    || !w.HasComponent<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(unit)) return null;
                var r = w.GetComponentRO<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(unit).Weapon.Reason;
                return Fdp.Toolkit.Behavior.Diagnostics.ActionStatusOf.IsHold(r)
                    ? HoldPrefix + Fdp.Toolkit.Behavior.Diagnostics.ActionStatusOf.Label(r).ToUpperInvariant() : null;
            }

            /// <summary>The start of <see cref="HoldLine"/> (amber on the HUD).</summary>
            public const string HoldPrefix = "WEAPON ";

            /// <summary>⭐ <c>CE-1204</c> (§8l LK-4) — the HUD's line while a person's look is free of his body.</summary>
            public const string LookFreeLine = "LOOK FREE (V)";

            /// <summary>The most weapon slots a unit has (its own mounts, then the weapons it controls).</summary>
            public const int MaxSlots = Fdp.Toolkit.Combat.OperatorSlots.MaxSlots;

            /// <summary>⭐ CE-1158 (§8h U-5) / ⭐ CE-11107 — the station's weapon list: the ONE shared rule, <see cref="Fdp.Toolkit.Combat.OperatorSlots.Slots"/> (own mounts, then the weapons he controls; a closed seat's gunner has the latter only).</summary>
            public static int Slots(EntityRepository w, Entity unit, Span<int> into) => Fdp.Toolkit.Combat.OperatorSlots.Slots(w, unit, into);

            /// <summary>⭐ CE-1158 — the entity and its own mount a slot fires (<see cref="Fdp.Toolkit.Combat.OperatorSlots.Resolve"/>).</summary>
            public static (Entity Holder, int Mount) Resolve(EntityRepository w, Entity unit, int mount) => Fdp.Toolkit.Combat.OperatorSlots.Resolve(w, unit, mount);

            /// <summary>⭐ CE-1158 — a unit's type name from the TKB (<c>BMP-2</c>, <c>ZU-23-2</c>), or null.</summary>
            public static string? TypeName(EntityRepository w, Entity e) => Hrot.Look.Hud.HudWords.TypeName(w, e);   // ⭐ CE-11005 (RR-5) — the shared words

            /// <summary>⭐ CE-1158 (§8h U-1) — an action as the HUD names it: <c>Open door</c>, <c>Drag</c>, <c>Drive BMP-2</c>, <c>Man ZU-23-2</c>.</summary>
            public static string Label(EntityRepository w, in UseAction a) => Hrot.Look.Hud.HudWords.Label(w, in a);

            /// <summary>⭐ CE-1158 (§8h U-3) — why an action cannot be done, in the HUD's words.</summary>
            public static string ReasonText(UseReason r) => Hrot.Look.Hud.HudWords.ReasonText(r);

            /// <summary>⭐ CE-1158 (§8h U-1, U-3) — the prompt: <c>F  Open door</c>, or greyed with its reason <c>F  Open door (too far)</c> (⭐ CE-1212 — E before).</summary>
            public static string Prompt(EntityRepository w, in UseAction a)
                => a.Available ? $"F  {Label(w, a)}" : $"F  {Label(w, a)} ({ReasonText(a.Reason)})";   // ⭐ CE-1212 — F is the use key

            /// <summary>⭐ CE-1158 (§8h.6 ②) — the brain's verdict on the press of <paramref name="label"/>: done, refused with its reason, or
            /// nothing while it runs.</summary>
            public static string? Verdict(string label, in OperatorUseStatus s) => s.Outcome switch
            {
                UseOutcome.Done => $"{label}: done",
                UseOutcome.Refused => $"{label}: {(s.Reason == UseReason.Ok ? "refused" : ReasonText(s.Reason))}",
                _ => null,
            };

            /// <summary>The use lines' colours: an action that can be done, one greyed, the one picked in the list, a verdict.</summary>
            public static readonly Color UseReady = new(240, 240, 240, 255), UseGreyed = new(150, 150, 150, 255),
                UsePicked = new(255, 220, 90, 255), UseDone = new(120, 235, 120, 255), UseRefused = new(255, 120, 100, 255);

            /// <summary>
            /// ⭐ CE-1079 (§8e) — one weapon: <c>&gt; 1 CANNON  120mm APFSDS 19  41/42  R: HEAT-MP / tank HE-FRAG  LOADING</c> — its number
            /// key, its kind, the round in its breech (and how many of that round), its total, the other rounds <c>F</c> cycles to (the
            /// selected weapon only), and LOADING while it reloads or switches.
            /// </summary>
            /// <param name="key">⭐ CE-1158 — the number shown (its key), when it is not <paramref name="m"/> + 1 (a controlled weapon).</param>
            public static string WeaponLine(EntityRepository w, Entity unit, in WeaponAmmo a, int m, bool selected, int? key = null)
            {
                var dto = Fdp.Toolkit.Combat.CombatTkb.MountOf(w, unit, m);
                var line = new System.Text.StringBuilder();
                line.Append(selected ? "> " : "  ").Append(key ?? m + 1).Append(' ').Append(dto is { Hands: true } ? HandsKind : KindOf(dto?.Category ?? Fdp.Toolkit.Tkb.Domain.WeaponCategory.Unknown));
                long loaded = a.LoadedOf(m) != 0 ? a.LoadedOf(m) : unchecked((long)(dto?.AmmoGuid ?? 0UL));
                if (RoundName(w, loaded) is { } round)
                {
                    line.Append("  ").Append(round);
                    if (a.LoadedRoundsOf(m) >= 0) line.Append(' ').Append(a.LoadedRoundsOf(m));
                }
                int mag = a.MagazineOf(m);
                line.Append("  ").Append(a.AmmoOf(m));
                if (a.MaxOf(m) > 0) line.Append('/').Append(a.MaxOf(m));   // a weapon with no stated maximum shows its count only
                if (mag >= 0) line.Append("  [").Append(mag).Append(']');
                if (selected && dto?.Loadout is { Count: > 1 } loadout)
                {
                    var others = new System.Collections.Generic.List<string>();
                    foreach (var l in loadout)
                        if (unchecked((long)l.AmmoGuid) != loaded && RoundName(w, unchecked((long)l.AmmoGuid)) is { } name) others.Add(name);
                    if (others.Count > 0) line.Append("  R: ").Append(string.Join(" / ", others));   // ⭐ CE-1212 — R is the next round (F before)
                }
                if (a.IsBusy(m)) line.Append("  LOADING");
                // ⭐ CE-1358 (DESIGN_Weapon_Layers §5k) — the barrel: held while too hot, its heat once it is worth watching
                // ⭐ CE-4659 (backend, a cross-lane edit — NOTE_Backend_To_Ui_Barrel_Heat_Computed.md): the heat is COMPUTED from the mount's last shot
                double now = w.HasSingletonUnmanaged<GlobalTime>() ? w.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0.0;
                int heatPercent = a.HeatPercentAt(m, now);
                if (a.IsHot(m)) line.Append("  OVERHEATED ").Append(heatPercent).Append('%');
                else if (heatPercent >= HeatShownFromPercent) line.Append("  HEAT ").Append(heatPercent).Append('%');
                return line.ToString();
            }

            /// <summary>
            /// ⭐ CE-1095 (§8f P-4) — a flyer's flight line: <c>SPD 152 m/s  ALT 312 m  HDG 045</c> — its speed (its replicated velocity), its
            /// height above the ground under it (the world query; its own Z where there is none) and its compass heading (0 = north,
            /// clockwise).
            /// </summary>
            public static string FlightLine(EntityRepository w, Entity unit)
            {
                if (!w.HasComponent<SimTransform>(unit)) return "SPD -  ALT -  HDG -";
                var tf = w.GetComponentRO<SimTransform>(unit);
                float speed = w.IsComponentTypeRegistered<SimVelocity>() && w.HasComponent<SimVelocity>(unit) ? w.GetComponentRO<SimVelocity>(unit).Linear.Length() : 0f;
                float ground = Fdp.Toolkit.World.WorldQuery.Of(w)?.GroundHeightAt(tf.Position.X, tf.Position.Y) ?? 0f;
                float yaw = Fdp.Toolkit.Motion.RotorcraftModel.YawOf(tf.Rotation) * 180f / MathF.PI;   // counter-clockwise from east
                int heading = ((int)MathF.Round(90f - yaw) % 360 + 360) % 360;
                return $"SPD {speed:0} m/s  ALT {tf.Position.Z - ground:0} m  HDG {heading:000}";
            }

            /// <summary>⭐ CE-1079 — a weapon's kind, as the HUD names it.</summary>
            /// <summary>⭐ CE-1168 — a person's HANDS mount (backend's B-8, <c>PersonHands</c>: every person ends with one, empty until he picks
            ///   something up) is shown as his hands, not as the grenade category it throws on.</summary>
            public const string HandsKind = Hrot.Look.Hud.HudWords.HandsKind;

            /// <summary>⭐ CE-1358 — the weapon line shows the barrel's heat from this percent (below it the barrel is not worth a word).</summary>
            public const int HeatShownFromPercent = 25;

            public static string KindOf(Fdp.Toolkit.Tkb.Domain.WeaponCategory c) => Hrot.Look.Hud.HudWords.KindOf(c);

            /// <summary>⭐ CE-1079 — a round's name from the TKB (its munition template; a trailing " round" dropped), or null.</summary>
            public static string? RoundName(EntityRepository w, long ammo) => Hrot.Look.Hud.HudWords.RoundName(w, ammo);
        }
    }

    /// <summary>
    /// ⭐ <c>CE-3174</c> (M-2, M-3, M-9; §8d) — the first-person camera on a possessed unit, and the operator's controls. Update puts the
    /// eye on the unit (a person: its posture's eye height — the eye perception uses; a vehicle: above the hull); HandleInput reads the
    /// mouse (look), W/A/S/D (a person: forward + strafe; a vehicle: throttle + steer), Shift (run), 1-4 (weapon), the wheel (camera distance, R-1034), LMB (fire),
    /// V (a vehicle's hull-locked view, where the mouse steers) and Esc (release), and sends ONE control frame per frame. It consumes
    /// the input, so no click or menu reaches the map's layers while the operator is in the unit.
    /// </summary>
    public sealed class FpsCameraDriver : ICameraDriver, ICameraSuggests
    {
        /// <summary>⭐ CE-11006 (RR-6) — the operator in a unit: over its shoulder (the side and distance he set) or at its eyes.</summary>
        public void Describe(EntityRepository world, ref Hrot.Map.Common.Components.CameraSuggestion s)
        {
            if (DeviceFilm(out var film)) { film.Describe(world, ref s); return; }   // ⭐ SD-S2c (D-109) — through the device's entity: a follow at its eye
            s.Source = Hrot.Map.Common.Components.CameraSource.Operator;
            bool shoulder = ShoulderViewOn;
            s.Mode = shoulder ? Hrot.Map.Common.Components.CameraMode.Shoulder : Hrot.Map.Common.Components.CameraMode.Eyes;
            s.Bound = Unit;
            s.Distance = shoulder ? _station.ShoulderDistance(Scheme) : 0f;
            s.ShoulderSide = shoulder ? (sbyte)Math.Sign(_station.ShoulderSide) : (sbyte)0;
        }

        /// <summary>Radians of look per pixel of mouse movement.</summary>
        public const float LookSensitivity = 0.0025f;
        /// <summary>⭐ <c>CE-1351</c> — how far ahead of a flyer's nose A/D put the heading it turns to (rad): held, it turns at its own rate
        /// (a helicopter) or banks into the turn (a plane); released, it holds its heading.</summary>
        public const float FlyerTurnLead = Fdp.Toolkit.Navigation.ManualFlight.TurnLead;   // ⭐ SD-S2c — the one rule (ManualFlight), shared with the remote pilot
        /// <summary>A vehicle's eye above its origin (m) — v1: the hull, not yet the turret (§8d, deferred).</summary>
        public const float VehicleEyeHeight = 2.5f;
        /// <summary>⭐ CE-2168 — a flyer's camera sits on it (an FPV view).</summary>
        public const float RotorcraftEyeHeight = 0.2f;
        /// <summary>⭐ CE-1095 (§8f P-3) — a plane's eye above its reference point (its CG): about the canopy.</summary>
        public const float FixedWingEyeHeight = 1.5f;
        /// <summary>⭐ CE-1095 (§8f P-2) — the look's pitch that asks for the plane's steepest climb or dive (<c>Vertical</c> = ±1) —
        /// the model's own <c>MaxPitchDeg</c>, so a look along the climb it can fly asks for exactly that.</summary>
        public static readonly float FullClimbLook = Fdp.Toolkit.Motion.FixedWingModel.MaxPitchDeg * MathF.PI / 180f;

        /// <summary>⭐ CE-1095 — is this a flyer (plane or helicopter)?</summary>
        public bool IsFlyer => Scheme is ControlScheme.Rotorcraft or ControlScheme.FixedWing;
        /// <summary>How far an aim with nothing under the crosshair reaches (m).</summary>
        public const float AimReach = 1000f;

        private readonly PossessionStation _station;
        private readonly Func<EntityRepository?> _world;
        private readonly int _netId;
        /// <summary>⭐ CE-1464 — the held unit's network id.</summary>
        internal int NetId => _netId;
        private IInputProvider? _locked;
        // ⭐ B-10 K4 (§6g) — the Embodied hat's rows of the one keymap, read through a reader over the locked provider
        private readonly Fdp.Toolkit.Input.KeymapReader _keys;
        private IInputProvider? _chordsFor;
        private Fdp.Presentation.Input.ProviderChordInput? _chords;
        /// <summary>⭐ B-10 K4 — the driver's reader of the Embodied hat's rows (the station reads M while the 2-D map is up).</summary>
        internal Fdp.Toolkit.Input.KeymapReader Keys => _keys;

        /// <summary>Points the reader at <paramref name="input"/> (built once per provider — no allocation per frame).</summary>
        internal void Bind(IInputProvider input)
        {
            if (!ReferenceEquals(_chordsFor, input)) { _chords = new Fdp.Presentation.Input.ProviderChordInput(input); _chordsFor = input; }
            _keys.Input = _chords;
            _deviceKeys.Input = _chords;
            // ⭐ SD-S2a (devices §3.13c D-102) — while a view shows a device, its place (the pad's sticks and buttons) shadows the body's rows on the same input
            _keys.Inner = _station.BoundDevice.IsNull ? null : _deviceKeys;
            _panel.Bind(_chords);   // ⭐ SD-S5v — the bound types' hotkey places read the same input
        }

        // ⭐⭐⭐ SD-S5v (§3.13e D-122 – D-131) — the station's VIRTUAL PANEL: while a view shows a device it owns the mouse (POINT / RMB LOOK), the type's hotkeys,
        //   the wheel's roles and the pad's device rows, and writes the device only through its own encoder (the panel IO). ⛔ S1d-3's by-index mapping retired.
        private readonly VirtualPanelAdapter _panel;
        /// <summary>⭐ SD-S5v — the driver's virtual panel (rails; the station draws its hover frame).</summary>
        internal VirtualPanelAdapter Panel => _panel;

        // ⭐⭐ SD-S2a (§3.13c D-103) — the device place of the Embodied hat (EmbodiedKeys.DeviceHat): the pad's sticks → the bound device's axes 0–3, its face
        //   buttons and bumpers → channels 0–5. Read only while a view shows a device.
        private readonly Fdp.Toolkit.Input.KeymapReader _deviceKeys;
        /// <summary>⭐ SD-S2a — the driver's reader of the device place (rails).</summary>
        internal Fdp.Toolkit.Input.KeymapReader DeviceKeys => _deviceKeys;
        private float _yaw, _pitch, _roll;
        private float _hullLook, _hullYaw;   // ⭐ CE-1351 — the look off the hull while the view is hull-locked (V); the hull's heading
        private float? _heldHeading;         // ⭐ CE-1354 — the heading a flyer holds since A/D was let go (taken once, never re-read)
        private float _bodyYaw, _dt;   // ⭐ CE-1204 (§8l LK-2, LK-4) — a person's heading while his look is free; the last frame's dt
        private bool _lookInitialised;
        private uint _seq;
        private int _seatedGun = -1;   // ⭐ CE-1307 — the controlled weapon his seat gave him, as last seen
        private Fdp.Toolkit.Tkb.Domain.StanceId? _stance;   // ⭐ CE-1074 — the stance the operator asked for (null: not yet)
        private bool _crouchHeld;                          // ⭐ CE-1143 — Ctrl held: crouched while held
        private Vector3 _eye;                              // ⭐ CE-1073 — where the eye was placed this frame
        private bool _eyeKnown;
        private Vector3 _centre;                           // ⭐ CE-1293 — the unit's middle (the far end of the camera continuum)
        private float _arm;                                // ⭐ CE-1293 (UC-4) — the spring arm's length this frame
        private readonly List<Fdp.Toolkit.World.TraceCrossing> _armTrace = new();
        private byte _shotSeq, _cancelSeq, _ammoSeq;       // ⭐ CE-1078 / CE-1079 — presses, counted (DESIGN_Entity_Control §8e)
        private int _shotTarget;
        private int _ammoAtPress;
        // ⭐ CE-1158 (§8h U-1, U-2, O-1) — the use key: presses counted, the verb (0 = the primary) and the target they carry
        private byte _useSeq, _useVerb;
        private int _useTarget;
        private bool _eHolding, _usedHere, _queuedUse;
        private float _eSince, _verdictSince = -1f;
        private int _pressTarget, _queuedTarget;
        private int _listIndex;
        private byte _queuedVerb;
        private string _lastLabel = "Use";
        private readonly UseAction[] _actions = new UseAction[OperatorUseActions.MaxActions];

        /// <summary>⭐ CE-1158 (O-1) — how long the use key (<c>F</c>, CE-1212) is held before the list of the other verbs opens (s).</summary>
        public const float HoldSeconds = 0.3f;
        /// <summary>⭐ CE-1158 (§8h.6 ②) — how long the brain's verdict line stays (s).</summary>
        public const float VerdictSeconds = 2f;

        internal FpsCameraDriver(PossessionStation station, Func<EntityRepository?> world, Entity unit, int netId, bool operateOnly = false)
        {
            OperateOnly = operateOnly;
            _station = station;
            _world = world;
            Unit = unit;
            _netId = netId;
            EmbodiedKeys.Declare(station.Keymap);
            _keys = new Fdp.Toolkit.Input.KeymapReader(station.Keymap, Fdp.Toolkit.Input.InputScope.Hat, EmbodiedKeys.Hat);
            _deviceKeys = new Fdp.Toolkit.Input.KeymapReader(station.Keymap, Fdp.Toolkit.Input.InputScope.Hat, EmbodiedKeys.DeviceHat);
            _panel = new VirtualPanelAdapter(station.Keymap, _keys, _deviceKeys, PossessionStation.MaxViewSources);
            _keys.PadCalibration = _deviceKeys.PadCalibration = station.Controls;   // ⭐ CE-2514 (DT4-4) — every reader of the pad applies the operator's calibration before the one deadzone
            _panel.Controls = station.Controls;                                       // … and the panel's type places (and Mode 1 / 2)
        }

        public Entity Unit { get; }
        public int Mount { get; private set; }

        /// <summary>⭐ CE-4771 — a training cabin seat (TST-10): the man is OPERATED, never possessed — his seat's eye and his devices only; no body frame is ever sent.</summary>
        public bool OperateOnly { get; }

        /// <summary>⭐ CE-1078 — a shot locked by the last press has not left yet, as this station sees it (the mount's count has not
        /// dropped since the press; X clears it — ⭐ CE-1211, RMB before). The HUD's LOCKED.</summary>
        public bool ShotPending { get; private set; }

        /// <summary>⭐ CE-1127 (§8g F-1) — how the selected weapon's trigger works (the brain's own rule, mirrored for the HUD).</summary>
        public Fdp.Toolkit.Combat.OperatorFireMode FireMode
            => _world() is { } w && w.IsAlive(Unit) && PossessionStation.Hud.Resolve(w, Unit, Mount) is var (holder, local)
                ? Fdp.Toolkit.Combat.OperatorFireModes.Of(w, holder, Fdp.Toolkit.Combat.CombatTkb.MountOf(w, holder, local), 0L, FirePref)
                : Fdp.Toolkit.Combat.OperatorFireMode.Sight;

        /// <summary>
        /// ⭐ <c>CE-4143</c> (docs/DESIGN_Entity_Control.md §8r R-2) — the operator's fire-mode PREFERENCE for the selected weapon (0 = the
        /// default, 1 = SIGHT, 2 = LOCK), kept per mount for the possession and sent on every frame; the brain applies it only where
        /// <see cref="Fdp.Toolkit.Combat.OperatorFireModes.CanChoose"/>.
        /// </summary>
        public byte FirePref => _firePref.TryGetValue(Mount, out var pref) ? pref : (byte)0;
        private readonly Dictionary<int, byte> _firePref = new();
        private string? _modeNote;
        private float _modeNoteUntil;

        /// <summary>⭐ CE-4143 — the fire-mode line of the HUD: <c>SIGHT</c> / <c>LOCK</c> (with the key when it can switch), or the brief
        /// "LOCK only" / "SIGHT only" after L on a weapon that cannot.</summary>
        public string? FireModeLine(EntityRepository w)
        {
            if (_modeNote != null && _station.Clock < _modeNoteUntil) return _modeNote;
            if (!w.IsAlive(Unit)) return null;
            var (holder, local) = PossessionStation.Hud.Resolve(w, Unit, Mount);
            if (Fdp.Toolkit.Combat.CombatTkb.MountOf(w, holder, local) is not { } dto) return null;
            return $"AIM {FireMode.ToString().ToUpperInvariant()}"
                   + (Fdp.Toolkit.Combat.OperatorFireModes.CanChoose(dto) ? $"  ({_keys.ChordOf(EmbodiedKeys.FireMode)}: switch)" : "");
        }

        /// <summary>⭐ CE-4670 (§7d D-6) — the HUD's hatch and lights lines for the held crewman (null where they do not apply), the keys as bound.</summary>
        public (string? Hatch, string? Lights) CrewLines(EntityRepository w)
        {
            if (!IsVehicle && SeatSwitch.VehicleOf(w, Unit).IsNull) return default;
            var tkb = w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
            return (CrewControls.HatchLine(w, tkb, Unit, _keys.ChordOf(EmbodiedKeys.HeadOut) ?? "H"), CrewControls.LightsLine(w, tkb, Unit, _keys.ChordOf(EmbodiedKeys.Lights) ?? "U"));
        }

        /// <summary>⭐ CE-4143 (R-2) — L: toggle the selected weapon's SIGHT / LOCK preference where both apply; else say which one only.</summary>
        private void ToggleFireMode()
        {
            if (_world() is not { } w || !w.IsAlive(Unit)) return;
            var (holder, local) = PossessionStation.Hud.Resolve(w, Unit, Mount);
            var dto = Fdp.Toolkit.Combat.CombatTkb.MountOf(w, holder, local);
            if (Fdp.Toolkit.Combat.OperatorFireModes.CanChoose(dto))
            {
                _firePref[Mount] = FireMode == Fdp.Toolkit.Combat.OperatorFireMode.Sight ? (byte)2 : (byte)1;
                _modeNote = null;
                return;
            }
            _modeNote = FireMode == Fdp.Toolkit.Combat.OperatorFireMode.Lock ? "LOCK only" : "SIGHT only";
            _modeNoteUntil = _station.Clock + ModeNoteSeconds;
        }

        /// <summary>⭐ CE-4143 — how long "LOCK only" / "SIGHT only" stays on the HUD (s).</summary>
        public const float ModeNoteSeconds = 1.5f;

        /// <summary>⭐ CE-1078 — the network id of the unit the last press locked on (0 = the ground point).</summary>
        public int LockedTarget => _shotTarget;

        /// <summary>⭐ CE-1078 — where the last press locked (the unit's box hit, or the ground).</summary>
        public Vector3 LockedPoint { get; private set; }

        /// <summary>⭐ CE-1125 — <see cref="LockedPoint"/> in the locked unit's own frame (the brain holds it the same way), so the ring follows
        /// the point on him as he moves.</summary>
        public Vector3 LockedLocal { get; private set; }

        /// <summary>⭐ CE-1078 / CE-1080 — what the crosshair rests on this frame: the point, and the unit's network id (0 = none).</summary>
        public Vector3 AimAt { get; private set; }
        /// <summary>⭐ <c>CE-3713</c> — <see cref="AimAt"/> is on a surface the crosshair hit (an order keeps its height); false ⇒ a 2-D order point.</summary>
        public bool AimOnSurface { get; private set; }
        public int AimTarget { get; private set; }
        public bool HullLocked { get; private set; }
        public bool IsVehicle => Scheme == ControlScheme.Vehicle;

        /// <summary>⭐ <c>CE-1973</c> — the possessed body is an ANIMAL on legs (<c>LocomotionClass.Quadruped</c>): it walks like a person for the camera and the look, but its
        /// body is steered like a vehicle (DESIGN_Animals AB-2), so A/D go out as <c>Steer</c>. 🔒 User, 2026-11-17: "The animals can be possessed, but they cannot turn left and right".</summary>
        public bool IsAnimal => _world() is { } w && Fdp.Toolkit.Motion.Locomotions.Of(w, Unit) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Quadruped;

        /// <summary>⭐ <c>CE-1204</c> (§8l LK-4, R-1017) — how fast A/D turn a person's body while his look is free (rad/s, 120°/s).</summary>
        public static readonly float FreeLookTurnRate = 120f * MathF.PI / 180f;

        /// <summary>⭐ <c>CE-1204</c> (§8l LK-4) — is a PERSON's look free of his body (V)? Then the mouse turns his head within his neck
        /// (<see cref="Fdp.Toolkit.Perception.Look.LookOf.HeadLimit"/>), dragging the body past it, and A/D turn the body. Locked (the
        /// default): the mouse turns the body. The choice is the station's, so it stays across possessions and Tab.</summary>
        public bool LookFree => Scheme == ControlScheme.Person && _station.PersonLookFree;

        /// <summary>⭐ <c>CE-1204</c> — the heading the frame asks for: the body's own while the look is free, else the look's.</summary>
        public float BodyYaw => LookFree || ShoulderBody ? _bodyYaw : _yaw;

        /// <summary>⭐ <c>CE-1293</c> (UC-5) — a person on foot in the shoulder view (locked look): his body lags the aim.</summary>
        public bool ShoulderBody => Scheme == ControlScheme.Person && _station.OverShoulder && !_station.PersonLookFree && !Aboard;

        /// <summary>⭐ <c>CE-1293</c> (UC-5) — standing, the body follows the aim only past this (rad, 45°).</summary>
        public static readonly float ShoulderLag = 45f * MathF.PI / 180f;

        /// <summary>⭐ <c>CE-1293</c> (UC-5) — moving, the body turns to the aim this fast (rad/s, 540°/s).</summary>
        public static readonly float BodyTurnRate = 540f * MathF.PI / 180f;

        /// <summary>⭐ <c>CE-1293</c> — <paramref name="from"/> turned toward <paramref name="to"/> by at most <paramref name="step"/> (radians).</summary>
        public static float TurnToward(float from, float to, float step)
        {
            float off = Fdp.Toolkit.Perception.Look.LookOf.Wrap(to - from);
            return MathF.Abs(off) <= step ? to : from + MathF.CopySign(step, off);
        }

        /// <summary>⭐ CE-2168 (Motion Domains MD-D) — the control scheme, chosen by the body's locomotion class (not "vehicle or not"):
        /// a rotorcraft flies (W/S forward, A/D sideways, the mouse yaws, Space / C climb and descend), a ground vehicle drives, the
        /// rest walk.</summary>
        public ControlScheme Scheme => _world() is not { } w ? ControlScheme.Person
            : Fdp.Toolkit.Motion.Locomotions.Of(w, Unit) switch
            {
                Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft => ControlScheme.Rotorcraft,
                Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing => ControlScheme.FixedWing,   // ⭐ CE-1095 (§8f P-1)
                Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled or Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked or Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious => ControlScheme.Vehicle,   // ⭐ CE-3856 (VW-11a) — an amphibian drives
                _ => ControlScheme.Person,
            };

        /// <summary>The look direction (radians): what the camera shows and, for a person with a locked look, the body's yaw (M-2;
        /// free look — <see cref="BodyYaw"/>, CE-1204).</summary>
        public float Yaw => _yaw;
        public float Pitch => _pitch;

        /// <summary>⭐ CE-1074 — the stance the operator has asked for (a person; null for a vehicle or before the first frame).</summary>
        public Fdp.Toolkit.Tkb.Domain.StanceId? Stance
            => _crouchHeld && _stance is { } st && st != Fdp.Toolkit.Tkb.Domain.StanceId.Prone ? Fdp.Toolkit.Tkb.Domain.StanceId.Crouched : _stance;

        /// <summary>⭐ CE-1143 — Shift is held: the person runs (the frame's gait 0).</summary>
        public bool Running { get; private set; }

        /// <summary>⭐ <c>CE-1210</c> — is he in a seat (a crew seat of a vehicle)? Then W/A/S/D move nothing (MS-1) and his eye is the seat's.</summary>
        public bool Aboard => Scheme == ControlScheme.Person && _world() is { } aw && aw.IsComponentTypeRegistered<IsEmbarkedTag>()
                              && aw.HasComponent<IsEmbarkedTag>(Unit);

        private static Fdp.Interfaces.ITkbDatabase? Tkb(EntityRepository w)
            => w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;

        /// <summary>⭐ <c>CE-1210</c> (§8n MS-5, LK-6) — the look held in the arc of the gun his seat operates (off the hull's heading).</summary>
        private void ClampToGun()
        {
            if (_world() is not { } w || !SeatSwitch.StationOf(w, Unit, out var vehicle, out var gun, out _) || !w.HasComponent<SimTransform>(vehicle)) return;
            (_yaw, _pitch) = SeatSwitch.Clamp(gun, w.GetComponentRO<SimTransform>(vehicle), _yaw, _pitch);   // ⭐ CE-13011 — in the hull's frame
        }

        /// <summary>⭐ CE-1073 — where the eye is this frame (world metres).</summary>
        public Vector3 Eye => _eye;

        /// <summary>
        /// ⭐⭐ SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-109) — ONE "a view follows an entity" rule: while the view is bound to a device
        /// whose <c>DeviceView</c> names a live entity on this node (a ground station's drone), the camera rides THAT entity through the existing
        /// <see cref="FollowCameraDriver"/> — at its eye, along its heading at the gimbal's pitch (<see cref="FollowCameraDriver.EyePitch"/>), or behind it
        /// (Chase). The operator's own driver keeps his input (the device's panel, its sticks). The follow is made again only when the entity changes.
        /// </summary>
        private bool DeviceFilm(out FollowCameraDriver film)
        {
            film = null!;
            if (_station.BoundDevice.IsNull || _world() is not { } w
                || !Fdp.Toolkit.Behavior.Devices.DeviceViews.TryTarget(w, _station.BoundDevice, out var target, out var mode, out float pitch))
            {
                _film = null;
                return false;
            }
            if (mode == Fdp.Toolkit.Behavior.Devices.DeviceViewMode.WeaponSight) { _film = null; return false; }   // SD-S4c - the weapon's sight is its own camera (WeaponSightView), not a follow
            bool chase = mode == Fdp.Toolkit.Behavior.Devices.DeviceViewMode.Chase;
            if (_film == null || _film.Unit != target) _film = new FollowCameraDriver(_world, target, _station.Bodies, chase ? ChaseDistance : 0f);
            _film.EyePitch = chase ? null : pitch;
            _film.ChaseFlight = chase;
            film = _film;
            return true;
        }

        private FollowCameraDriver? _film;

        /// <summary>
        /// SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13f D-152, sec 3.13g D-181) - the view of a CONTROL UNIT: while the view is bound to a device whose <c>DeviceView</c> is
        /// <c>WeaponSight</c>, the camera is the weapon's SIGHT HEAD: at the point its sight line leaves from (<see cref="Fdp.Toolkit.Combat.ShotOrigin.Eye"/> - the point the muscle ranges from)
        /// looking along the console's commanded line (<c>FireControl.LayDir</c>) - SLAVED: the cross turns at once and the barrel (the HUD's GUN marker) follows with the drives' lag. True when placed.
        /// </summary>
        public static bool WeaponSightPose(EntityRepository w, Entity device, out Vector3 eye, out Vector3 direction)
            => Fdp.Toolkit.Behavior.Devices.DeviceViews.WeaponSightPose(w, device, out eye, out direction);   // ⭐ CE-11109 — the one shared function (the gateway sends the same pose)

        /// <summary>⭐ CE-4751 (SV-5) — the cabin's SHARED display: the camera sits at the commander eyepoint, looking along the hull's heading (channel 0). True when shown.</summary>
        private bool SharedCabinView(MapCamera3D camera)
        {
            if (!_station.CabinSharedOn || !_station.SharedCabinPose(out var pose)) return false;
            var dir = Vector3.Transform(Vector3.UnitX, pose.Rotation);
            camera.Yaw = MathF.Atan2(dir.Y, dir.X);
            camera.Pitch = Math.Clamp(MathF.Asin(Math.Clamp(dir.Z, -1f, 1f)), -1.4f, 1.4f);
            camera.Distance = camera.MinDistance;
            camera.LookAt = pose.Position + camera.Forward * camera.Distance;
            return true;
        }

        private bool WeaponSightView(MapCamera3D camera)
        {
            if (_world() is not { } w || !WeaponSightPose(w, _station.BoundDevice, out var eye, out var dir)) return false;
            camera.Yaw = MathF.Atan2(dir.Y, dir.X);
            camera.Pitch = Math.Clamp(MathF.Asin(Math.Clamp(dir.Z, -1f, 1f)), -1.4f, 1.4f);
            camera.Distance = camera.MinDistance;
            camera.LookAt = eye + camera.Forward * camera.Distance;
            camera.FovyDegrees = ZoomFovDegrees;
            return true;
        }

        /// <summary>⭐ SD-S2c — the chase view's distance behind the entity a device films through (m).</summary>
        public const float ChaseDistance = 8f;

        /// <summary>⭐ SD-S2c — the entity the camera rides for the bound device (null: his own view).</summary>
        public Entity FilmedEntity => _film?.Unit ?? Entity.Null;

        public void Update(MapCamera3D camera, float dt)
        {
            if (SharedCabinView(camera)) return;   // ⭐ CE-4751 — the cabin's shared display
            if (WeaponSightView(camera)) return;   // SD-S4c (D-152 / D-181) - a control unit: the weapon's sight head
            if (DeviceFilm(out var film)) { film.Update(camera, dt); camera.FovyDegrees = ZoomFovDegrees; return; }   // ⭐ SD-S2c (D-109)
            if (_world() is not { } w || !w.IsAlive(Unit) || !w.HasComponent<SimTransform>(Unit)) return;
            var tf = w.GetComponentRO<SimTransform>(Unit);
            float hullYaw = HullYaw(tf.Rotation);
            if (!_lookInitialised)
            {
                _yaw = hullYaw; _bodyYaw = hullYaw; _pitch = 0f; _lookInitialised = true;
                // ⭐ CE-1210 (§8n MS-5) — a gunner starts looking down the middle of his gun's arc
                if (SeatSwitch.StationOf(w, Unit, out _, out var gun, out _) && gun.HasArc != 0)
                    _yaw = hullYaw + (gun.TraverseMin + gun.TraverseMax) / 2f;
            }
            _dt = dt;
            bool vehicle = IsVehicle;
            _hullYaw = hullYaw;
            if (HullLocked && (vehicle || IsFlyer)) _yaw = hullYaw + _hullLook;   // ⭐ CE-1351 — V: the view turns with the hull, the mouse looks off it
            _eye = SeatEyes.TryEye(w, Unit, Tkb(w), _station.Bodies, out var seatEye) ? seatEye : EyeOf(w, tf, vehicle);   // ⭐ CE-1210 (MS-5) — at his seat
            _eyeKnown = true;
            _centre = new Vector3(_eye.X, _eye.Y, (tf.Position.Z + _eye.Z) * 0.5f);   // ⭐ CE-1293 — the far end of the continuum
            StepKick(w, dt);   // ⭐ CE-1216 (§8k S-3)
            // ⭐ CE-1095 (§8f P-3) — a flyer's view banks with the body (the horizon tilts into the turn); its pitch stays the look's
            _roll = IsFlyer ? Fdp.Toolkit.Motion.RotorcraftModel.TiltOf(tf.Rotation).Roll : 0f;
            // ⭐ CE-1293 (UC-7) — a driver's look left alone eases back behind the vehicle (not an armed turret's: Recentres)
            _lookIdle += dt;
            if (_lookIdle > RecentreAfter && Recentres)
            {
                _yaw = TurnToward(_yaw, hullYaw, RecentreRate * dt);
                _pitch = TurnToward(_pitch, 0f, RecentreRate * dt);
            }
            Place(camera);
        }

        /// <summary>
        /// ⭐ CE-1073 (docs/DESIGN_Map_3D_Mode.md §6l) — the eye: a person's is the eyes of his DRAWN head (the body layer's last frame,
        /// in the body's frame, put on the unit's current position and heading — so the lean of a run, a crouch or a crawl moves the
        /// eye with the head instead of the head swinging in front of a camera fixed above the reference point); a vehicle's is above
        /// its hull, a flyer's at its rotorcraft eye. No figure drawn yet ⇒ the perception eye height, as before.
        /// </summary>
        private Vector3 EyeOf(EntityRepository w, in SimTransform tf, bool vehicle)
        {
            // ⭐ CE-1200 (§8o CR-2) — a vehicle's or a flyer's CREW eye, as its kit was drawn (inside the cab / canopy, or above the turret)
            if (Scheme != ControlScheme.Person && _station.Bodies is { } drawn && drawn.TryGetEyeLocal(Unit, out var crew))
                return tf.Position + Vector3.Transform(crew, tf.Rotation);
            if (Scheme == ControlScheme.Rotorcraft) return tf.Position + new Vector3(0f, 0f, RotorcraftEyeHeight);   // ⭐ CE-2168 (MD-D)
            if (Scheme == ControlScheme.FixedWing) return tf.Position + new Vector3(0f, 0f, FixedWingEyeHeight);     // ⭐ CE-1095 (§8f P-3)
            if (vehicle) return tf.Position + new Vector3(0f, 0f, VehicleEyeHeight);
            if (_station.Bodies is { } bodies && bodies.TryGetEyeLocal(Unit, out var local))
                return tf.Position + Vector3.Transform(local, tf.Rotation);
            return tf.Position + new Vector3(0f, 0f, Fdp.Toolkit.Perception.LineOfSight.TerrainWorldLosStrategy.EyeHeightFor(w, Unit,
                Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of(w, Unit)));
        }

        /// <summary>
        /// ⭐ <c>CE-1293</c> (docs/DESIGN_Unit_Camera.md UC-7, UC-8) — the kind of camera the continuum is for: his own, or — a man in a
        /// seat (a gunner at his gun, a passenger) — the vehicle's he sits in, so the camera is the vehicle's chase camera hung from his
        /// seat (the gunner's seat is at the gun: the camera stands behind the gun, looking along it).
        /// </summary>
        public ControlScheme RigScheme
        {
            get
            {
                if (!Aboard || _world() is not { } w) return Scheme;
                var vehicle = SeatSwitch.VehicleOf(w, Unit);
                return vehicle.IsNull ? ControlScheme.Vehicle : Fdp.Toolkit.Motion.Locomotions.Of(w, vehicle) switch
                {
                    Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft or Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing => ControlScheme.Rotorcraft,
                    _ => ControlScheme.Vehicle,
                };
            }
        }

        private bool _armPlaced;

        /// <summary>⭐ <c>CE-1293</c> (UC-7) — a driver's look left alone this long (s) eases back to the hull's heading.</summary>
        public const float RecentreAfter = 1.5f;

        /// <summary>⭐ <c>CE-1293</c> (UC-7) — how fast it eases back (rad/s, 90°/s).</summary>
        public static readonly float RecentreRate = 90f * MathF.PI / 180f;

        private float _lookIdle;

        /// <summary>
        /// ⭐ <c>CE-1293</c> (UC-7) — the driver's look re-centres: a ground vehicle in the chase camera whose selected weapon lays no
        /// turret. ⚠ Not an armed turret: there the look IS the turret's order (§8p OS-4), and easing it back would swing the gun.
        /// </summary>
        public bool Recentres => IsVehicle && !HullLocked && ShoulderViewOn && !LaysATurret;

        private bool LaysATurret => _world() is { } w && PossessionStation.Hud.Resolve(w, Unit, Mount) is var (holder, local)
                                    && Fdp.Toolkit.Combat.CombatTkb.MountOf(w, holder, local) is { TurretIndex: >= 0 };

        /// <summary>The camera at the eye, looking along the operator's look — ⭐ CE-1201 (§8p) or over his shoulder.</summary>
        /// <summary>
        /// ⭐ <c>CE-1352</c> — just before the frame is drawn, the camera is put back on the unit as the sim has moved it THIS frame (its eye,
        /// its hull's heading when the view is hull-locked, a flyer's bank), with no easing (dt 0: the arm, the recoil and the re-centre move
        /// once a frame, in <see cref="Update"/>). 🔒 User, 2026-10-25: "camera is jumping/stuttering behing a possessed vehicle … making sure
        /// camera is synced with the vehicle".
        /// </summary>
        public void BeforeDraw(MapCamera3D camera)
        {
            if (SharedCabinView(camera)) return;   // ⭐ CE-4751 — re-placed on the eyepoint as the hull moved this frame
            if (WeaponSightView(camera)) return;   // SD-S4c - re-placed on the sight as the sim moved it this frame
            if (DeviceFilm(out var film)) { film.BeforeDraw(camera); camera.FovyDegrees = ZoomFovDegrees; return; }   // ⭐ SD-S2c (D-109)
            if (!_eyeKnown || _world() is not { } w || !w.IsAlive(Unit) || !w.HasComponent<SimTransform>(Unit)) return;
            var tf = w.GetComponentRO<SimTransform>(Unit);
            bool vehicle = IsVehicle;
            _hullYaw = HullYaw(tf.Rotation);
            if (HullLocked && (vehicle || IsFlyer)) _yaw = _hullYaw + _hullLook;
            _eye = SeatEyes.TryEye(w, Unit, Tkb(w), _station.Bodies, out var seatEye) ? seatEye : EyeOf(w, tf, vehicle);
            _centre = new Vector3(_eye.X, _eye.Y, (tf.Position.Z + _eye.Z) * 0.5f);
            _roll = IsFlyer ? Fdp.Toolkit.Motion.RotorcraftModel.TiltOf(tf.Rotation).Roll : 0f;
            float dt = _dt;
            _dt = 0f;
            Place(camera);
            _dt = dt;
        }

        private void Place(MapCamera3D camera)
        {
            if (!_eyeKnown) return;
            camera.Yaw = _yaw;
            camera.Pitch = _pitch + Kick;   // ⭐ CE-1216 (§8k S-3) — the recoil kick, on the view only (his look is _pitch)
            camera.Roll = _roll;
            camera.Distance = camera.MinDistance;
            // ⭐ CE-1293 (docs/DESIGN_Unit_Camera.md §4, UC-1/UC-4/UC-11) — one continuum: the shoulder view stands ShoulderDistance back
            //   (the wheel, R-1034), RMB aims from the eyes (UC-11), and the spring arm pulls the camera in front of a wall
            var scheme = RigScheme;   // ⭐ UC-7 / UC-8 — a man in a seat: the vehicle's chase camera from his seat
            float distance = ShoulderViewOn ? _station.ShoulderDistance(scheme) : 0f;
            var centre = scheme == Scheme ? _centre : _eye;
            var pivot = UnitCameraRig.Pivot(centre, _eye, camera.Forward, distance, scheme, _station.ShoulderSide);
            var wanted = UnitCameraRig.Camera(pivot, camera.Forward, distance, orbitPitch: false);
            var free = UnitCameraRig.SpringArm(pivot, wanted, FirstHit);
            // ⭐ CE-1293 — the first frame stands at full length (not sliding out of his eyes); after a wall it eases out at the kind's pace
            float reach = Vector3.Distance(pivot, free);
            _arm = distance <= 0f ? 0f : _armPlaced ? UnitCameraRig.EaseArm(_arm, reach, _dt, UnitCameraRig.ScaleOf(scheme)) : reach;
            _armPlaced = true;
            float ahead = distance > 0f ? 0f : _station.AheadDistance(scheme);   // ⭐ CE-4348 — past the eyes, along the view (clear of a flyer's nose)
            var at = distance > 0f && Vector3.DistanceSquared(wanted, pivot) > 1e-6f
                ? pivot + Vector3.Normalize(wanted - pivot) * _arm : _eye + camera.Forward * ahead;
            if ((distance > 0f || ahead > 0f) && camera.GroundHeight is { } ground) at.Z = MathF.Max(at.Z, ground(at.X, at.Y) + CameraAboveGround);
            camera.LookAt = at + camera.Forward * camera.Distance;
            camera.FovyDegrees = ZoomFovDegrees;   // ⭐ CE-1211 (§8j Z-1) — narrower while RMB is held
            if (_station.Bodies is { } bodies) bodies.ShowFirstPersonHead = distance > 0.5f;   // ⭐ CE-1201 (OS-5) — he is seen whole
        }


        /// <summary>⭐ <c>CE-1293</c> (UC-11) — the camera stands back this frame: the shoulder view is on and RMB is not aiming from the eyes.</summary>
        public bool ShoulderViewOn => _station.OverShoulder && !Zooming && _station.BoundDevice.IsNull;   // ⭐ S1d-3 — through a device: at his eyes

        /// <summary>⭐ <c>CE-1293</c> (UC-4) — the first wall, roof or ground between the pivot and the camera, as a fraction of the line.</summary>
        private float? FirstHit(Vector3 from, Vector3 to)
        {
            if (_world() is not { } w || Fdp.Toolkit.World.WorldQuery.Of(w) is not { } query) return null;
            query.Trace(from, to, Fdp.Toolkit.World.TracePurpose.Sight, _armTrace);
            foreach (var c in _armTrace)
                if (c.ClosedBarrier || c.Loss < ArmOpaque) return c.T;
            return null;
        }

        /// <summary>⭐ <c>CE-1293</c> — a crossing letting less light through than this stops the camera (glass does not).</summary>
        public const float ArmOpaque = 0.5f;

        /// <summary>⭐ <c>CE-1293</c> (R-1034) — the wheel moves the camera along the continuum: out of the eyes switches the shoulder view
        /// on, all the way in switches it off; a man in a seat sets the vehicle's distance (UC-8).</summary>
        private void WheelDistance(float wheel)
        {
            var rig = RigScheme;
            // ⭐ CE-4348 — ONE continuum: ahead of the eyes (< 0) · the eyes (0) · over the shoulder (> 0); the wheel walks along it
            float now = _station.OverShoulder ? _station.ShoulderDistance(rig) : -_station.AheadDistance(rig);
            float step = DistanceStep * UnitCameraRig.ScaleOf(rig);
            float next = Math.Clamp(now - wheel * step, -UnitCameraRig.MaxAhead(rig), UnitCameraRig.MaxPlayDistance(rig));
            if (now < 0f && next > 0f) next = 0f;   // out of "ahead", the eyes come first
            if (next >= DistanceStep * 0.5f) { _station.SetShoulderDistance(rig, next); _station.SetAheadDistance(rig, 0f); _station.OverShoulder = true; }
            else { _station.OverShoulder = false; _station.SetAheadDistance(rig, next < -DistanceStep * 0.5f ? -next : 0f); }
        }

        /// <summary>⭐ <c>CE-1293</c> (R-1034) — the wheel moves the camera this far per notch (a person; a vehicle × its scale).</summary>
        public const float DistanceStep = 0.5f;

        /// <summary>⭐ <c>CE-1201</c> (§8p OS-2) — a person's over-the-shoulder camera: behind his eye, to his right, a little up (m).</summary>
        public const float ShoulderBack = 2.2f, ShoulderSide = 0.55f, ShoulderLift = 0.2f;

        /// <summary>⭐ <c>CE-1201</c> (§8p OS-4) — the chase camera behind a vehicle's crew eye and above it (m); a flyer's further.</summary>
        public const float ChaseBack = 9f, ChaseLift = 2.5f, FlyerChaseBack = 18f, FlyerChaseLift = 4.5f;

        /// <summary>The camera never goes nearer the ground than this (m).</summary>
        public const float CameraAboveGround = 0.4f;

        /// <summary>
        /// ⭐ <c>CE-1201</c> (docs/DESIGN_Entity_Control.md §8p OS-2, OS-4) — where the camera stands for the over-the-shoulder view: a person
        /// <see cref="ShoulderBack"/> behind his eye along the LEVEL look, <see cref="ShoulderSide"/> to his right, <see cref="ShoulderLift"/>
        /// up; a vehicle or a flyer a chase camera straight behind and above; never under the ground. The crosshair ray starts here (OS-3:
        /// the round still flies from the muzzle to where it hits). Pure — the rail runs it.
        /// </summary>
        public static Vector3 ShoulderCamera(Vector3 eye, Vector3 forward, ControlScheme scheme, Func<float, float, float>? ground)
        {
            // ⭐ CE-1293 — the continuum at the kind's default distance (UnitCameraRig): the same point §8p placed by hand
            float distance = UnitCameraRig.DefaultDistance(scheme == ControlScheme.FixedWing ? ControlScheme.Rotorcraft : scheme);
            var pivot = UnitCameraRig.Pivot(eye, eye, forward, distance, scheme, side: 1);
            var at = UnitCameraRig.Camera(pivot, forward, distance, orbitPitch: false);
            if (ground != null) at.Z = MathF.Max(at.Z, ground(at.X, at.Y) + CameraAboveGround);
            return at;
        }


        /// <summary>⭐ <c>CE-1216</c> (§8k S-3) — how long a recoil kick takes to settle (s).</summary>
        public const float KickSeconds = 0.15f;
        private double _lastShotAt = double.NaN;

        /// <summary>⭐ <c>CE-1216</c> (§8k S-3) — the view's recoil kick now (radians up), settling over <see cref="KickSeconds"/>.</summary>
        public float Kick { get; private set; }

        /// <summary>⭐ <c>CE-1216</c> (§8k S-3) — one shot's kick (radians) by the weapon's class: a pistol or rifle a little, a machine gun
        /// less per round, a cannon or a launcher hard; nothing for a throw or a weapon with no class.</summary>
        public static float KickRadians(Fdp.Toolkit.Tkb.Domain.WeaponCategory category) => category switch
        {
            Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms => 0.012f,
            Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun => 0.007f,
            Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon => 0.015f,
            Fdp.Toolkit.Tkb.Domain.WeaponCategory.TankGun or Fdp.Toolkit.Tkb.Domain.WeaponCategory.Howitzer => 0.04f,
            Fdp.Toolkit.Tkb.Domain.WeaponCategory.Atgm or Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket
                or Fdp.Toolkit.Tkb.Domain.WeaponCategory.Sam or Fdp.Toolkit.Tkb.Domain.WeaponCategory.Mortar => 0.025f,
            _ => 0f,
        };

        /// <summary>⭐ <c>CE-1216</c> (§8k S-3) — his own new shot (the effects spawner's <c>RecentShots</c>) kicks the view; the kick settles.</summary>
        private void StepKick(EntityRepository w, float dt)
        {
            Kick = Kick * MathF.Exp(-3f * dt / KickSeconds) is var k && k > 1e-4f ? k : 0f;   // ~95 % settled in KickSeconds
            if (Hrot.UI.Common.Effects.RecentShots.Of(w) is not { } shots || !shots.TryGet(Unit, out int mount, out double at)) return;
            if (at == _lastShotAt) return;
            bool first = double.IsNaN(_lastShotAt);
            _lastShotAt = at;
            if (first) return;   // a shot from before he was held
            var (platform, index) = FpsZoom.PlatformOf(w, Unit, mount);
            if (Fdp.Toolkit.Combat.CombatTkb.MountOf(w, platform, index) is { } dto) Kick += KickRadians(dto.Category);
        }



        /// <summary>⭐ <c>CE-1218</c> — the input this driver reads (its cursor lock), for the station to watch M while the 2-D map is up.</summary>
        internal IInputProvider? Input => _locked;

        /// <summary>⭐ <c>CE-1218</c> (§8k M-1) — one frame with every axis at rest, the trigger up and no lean (the counters unchanged, so no
        /// press is repeated): the brain keeps the newest frame, so he stands still while the map is up.</summary>
        private void SendStill()
        {
            Leaning = Fdp.Toolkit.Combat.LeanSide.LeanNone;
            SendDeviceFrames(viewing: false);   // ⭐ S1d-3 — the 2-D map is up: no view shows a device (a raised one goes down)
            _station.Send(_netId, new OperatorControlFrameEvent
            {
                Seq = ++_seq, Yaw = BodyYaw, Gait = 1, Mount = (byte)Mount, AimPoint = AimAt,
                Stance = !IsVehicle && Stance is { } stance ? (byte)((byte)stance + 1) : (byte)0,
                ShotSeq = _shotSeq, CancelSeq = _cancelSeq, AmmoSeq = _ammoSeq, ShotTarget = _shotTarget,
                UseSeq = _useSeq, UseVerb = _useVerb, UseTarget = _useTarget,
            });
        }
        /// <summary>⭐ <c>CE-1213</c> — how long the wheel's verdict stays under the crosshair (s).</summary>
        public const float WheelVerdictSeconds = 2.5f;

        /// <summary>⭐ <c>CE-1213</c> — is the command wheel open (T held)?</summary>
        public bool WheelOpen { get; private set; }
        /// <summary>⭐ <c>CE-1213</c> — the ring, fixed when the wheel opened (<see cref="CommandWheel.Items"/>).</summary>
        public IReadOnlyList<Hrot.Common.Orders.OrderInfo> WheelItems { get; private set; } = Array.Empty<Hrot.Common.Orders.OrderInfo>();
        /// <summary>⭐ <c>CE-1213</c> — the wheel's cursor, px from its middle (the mouse moves it while the wheel is open).</summary>
        public Vector2 WheelCursor { get; private set; }
        private string? _wheelVerdict;
        private float _wheelVerdictAt;

        /// <summary>⭐ <c>CE-1213</c> — what the last wheel order did (<c>Move: 3 of 3 men</c>), for <see cref="WheelVerdictSeconds"/>.</summary>
        public string? WheelVerdict(float clock) => _wheelVerdict != null && clock - _wheelVerdictAt <= WheelVerdictSeconds ? _wheelVerdict : null;

        /// <summary>⭐ <c>CE-1213</c> (§8j W-1) — T pressed opens the wheel on his men's orders; held, the mouse moves its cursor; let go,
        /// the sector under the cursor is sent to his men at the crosshair (nothing inside the dead zone). True while it has the mouse.</summary>
        private bool CommandWheelInput(Vector2 delta)
        {
            bool held = _keys.Held(EmbodiedKeys.CommandWheel);
            if (held && !WheelOpen && _world() is { } ow)
            {
                WheelItems = CommandWheel.Items(ow, Unit);
                WheelCursor = Vector2.Zero;
                WheelOpen = true;
            }
            if (!WheelOpen) return false;
            if (held)
            {
                var cursor = WheelCursor + delta;
                WheelCursor = cursor.Length() > CommandWheel.CursorReachPx ? Vector2.Normalize(cursor) * CommandWheel.CursorReachPx : cursor;
                return true;
            }
            WheelOpen = false;
            int pick = CommandWheel.Pick(WheelCursor, WheelItems.Count);
            if (pick >= 0 && _world() is { } sw)
            {
                var order = WheelItems[pick];
                int accepted = CommandWheel.Send(sw, Unit, order, AimAt, AimTarget, AimOnSurface);
                _wheelVerdict = $"{order.Name}: {accepted} of {CommandWheel.MenOf(sw, Unit).Count} men";
                _wheelVerdictAt = _station.Clock;
            }
            return true;
        }

        /// <summary>⭐ <c>CE-1212</c> — the lean held this frame (a person only; none in a vehicle).</summary>
        public Fdp.Toolkit.Combat.LeanSide Leaning { get; private set; }

        /// <summary>⭐ <c>CE-1211</c> (§8j Z-1) — is the right button held (looking down the sights or through the scope)?</summary>
        public bool Zooming { get; private set; }

        /// <summary>⭐ <c>CE-1211</c> — the field of view this frame: <see cref="FpsZoom.FovFor"/> the selected weapon while
        /// <see cref="Zooming"/>, else the map's own.
        /// <para>⭐⭐ S1d-3 — ONE rule, the view's SOURCE first: a view bound to a device shows the device's field of view (its zoom step, its fixed
        /// magnification — <see cref="PossessionStation.BoundFovDegrees"/>); ⛔ CE-1219's binoculars branch (10° while the sim's binoculars were up) is
        /// gone (D-75).</para></summary>
        public float ZoomFovDegrees => _station.SourceFovDegrees is var bound && bound > 0f ? bound
            : Zooming && _world() is { } zw ? FpsZoom.FovFor(zw, Unit, Mount) : FpsZoom.NormalFovDegrees;

        /// <summary>
        /// ⭐ <c>CE-1219</c> (§8k B-1) — with his binoculars up, LMB DESIGNATES for his men (<see cref="CommandWheel.MenOf"/>) in the station's
        /// <see cref="Hrot.Common.Orders.OrderDesignations"/>: the unit under the crosshair as their Target, else the point as their MapPoint —
        /// so the wheel's Attack / Move (and any order draft) then complete without a pick. Returns how many men got it.
        /// </summary>
        public int Designate(Vector3 aimAt, int aimTarget, bool aimOnSurface = false)
        {
            if (_world() is not { } w) return 0;
            var store = Hrot.Common.Orders.OrderDesignations.For(w);
            var map = w.HasSingletonManaged<NetworkEntityMap>() ? w.GetSingletonManaged<NetworkEntityMap>()! : null;
            var kind = aimTarget != 0 ? Hrot.Common.Orders.DesignationKind.Target : Hrot.Common.Orders.DesignationKind.MapPoint;
            System.Text.Json.Nodes.JsonNode value = aimTarget != 0 ? System.Text.Json.Nodes.JsonValue.Create(aimTarget)
                : aimOnSurface ? Hrot.Common.Orders.OrderPoints.Of(aimAt)   // ⭐ CE-3713 — a hit surface keeps its height (a window, a roof, a room)
                : Hrot.ScenarioEditor.Map.RtsCommands.OrderPoint(w, new Vector2(aimAt.X, aimAt.Y));
            int count = 0;
            foreach (var man in CommandWheel.MenOf(w, Unit))
                if (map != null && map.TryGetNetworkId(man, out int id)) { store.Set(id, kind, value); count++; }
            _wheelVerdict = count == 0 ? "no men to designate for"
                : $"{(aimTarget != 0 ? "Target" : "Point")} designated for {count} {(count == 1 ? "man" : "men")}";
            _wheelVerdictAt = _station.Clock;
            return count;
        }

        public bool HandleInput(MapCamera3D camera, IInputProvider input)
        {
            if (_locked == null) { input.SetCursorLocked(true); _locked = input; }
            Bind(input);
            if (OperateOnly) return OperateInput(camera, input);   // ⭐ CE-4771 — a cabin seat: the device half of this method only
            if (_keys.Pressed(EmbodiedKeys.Release) && _station.Replaying) { _station.LeaveInReview(); return true; }   // ⭐ CE-6524 — a review: leave the view here, never an edit
            if (_keys.Pressed(EmbodiedKeys.Release))
            {
                // ⭐ CE-1158 (§8h U-4) — Esc in a vehicle with a rider is Get out (back into him), not a release that strands him aboard
                if (!_station.TryGetOut(Unit)) _station.Release(_netId);
                return true;
            }

            // ⭐ CE-1218 (§8k M-1) — M: the 2-D map centred on him; he holds still (one still frame) until M brings the operator back
            if (_keys.Pressed(EmbodiedKeys.Map) && _station.PeekEndedAt != _station.Clock)
            {
                SendStill();
                _station.BeginMapPeek(this);
                return true;
            }
            // ⭐ CE-1214 (§8j T-1) — J / Shift+J (R-3076; was Tab): the next / previous man of his squad (SquadRoster); the one he leaves goes back
            //   to his brain (the possess releases him)
            bool nextMan = _keys.Pressed(EmbodiedKeys.TeamNext), previousMan = _keys.Pressed(EmbodiedKeys.TeamPrevious);
            if ((nextMan || previousMan) && _world() is { } tw
                && SquadRoster.Next(tw, Unit, previousMan ? -1 : 1) is { IsNull: false } next)
            {
                _station.SwitchTo(next);
                return true;
            }
            // ⭐⭐ S1d-3 (devices §3.6 D-38, Q-5's lean) — B / Shift+B: the view's next / previous source (the plain eye, each device he operates)
            if (_keys.Pressed(EmbodiedKeys.ViewPrevious)) _station.CycleView(-1);
            else if (_keys.Pressed(EmbodiedKeys.ViewNext)) _station.CycleView(+1);
            if (_keys.Pressed(EmbodiedKeys.ViewShared)) _station.ToggleSharedView();   // ⭐ CE-4751 — Alt+B: own device ⇄ the cabin's shared display
            // ⭐ CE-1210 (§8n MS-3) — G: the next seat (the vehicle's own seat, then each manned gun); one possession, as J
            if (_keys.Pressed(EmbodiedKeys.SeatNext) && _world() is { } gw && SeatSwitch.Next(gw, Unit) is { IsNull: false } seat)
            {
                _station.SwitchTo(seat);
                return true;
            }
            bool vehicle = IsVehicle;
            var delta = new Vector2(_keys.Axis(EmbodiedKeys.LookX), _keys.Axis(EmbodiedKeys.LookY));   // ⭐ B-10 K4 — the mouse look is two Axis rows
            // ⭐⭐ SD-S5v (D-123) — through a device the VIRTUAL PANEL owns the mouse: POINT (the cursor free, a click presses the HUD button under it) or, while
            //   RMB is held, LOOK (its delta turns the look); the arrows turn it finely. Its presses go to the device through its own encoder.
            if (_world() is { } panelWorld)
            {
                var panelLook = _panel.Frame(panelWorld, input, _station.BoundDevice, _station.PanelIo,
                    _station.ViewLayer is { } viewLayer ? viewLayer.ViewFrame() : default, camera.Viewport);
                if (!_station.BoundDevice.IsNull) delta = panelLook;
            }
            // ⭐ CE-1213 (§8j W-1) — hold T: the command wheel; while it is open the mouse moves its cursor, not the look
            if (CommandWheelInput(delta)) delta = Vector2.Zero;
            // ⭐ CE-1211 (§8j Z-1) — hold RMB to zoom; the look turns slower in proportion to the narrower view
            Zooming = _station.BoundDevice.IsNull && _keys.Held(EmbodiedKeys.Zoom);   // ⭐ S1d-3 — through a device RMB is the device's button
            float look = FpsZoom.SensitivityFor(ZoomFovDegrees);
            if (delta != Vector2.Zero) _lookIdle = 0f;   // ⭐ CE-1293 (UC-7) — the mouse moved: no re-centre yet
            // ⭐ CE-1351 — V locks the view to the hull, looking forward (a vehicle or a flyer); the keys still steer and the mouse still looks.
            //   🔒 User, 2026-10-25: "V key switches to mouse steering - i would expect normal A-D key steering and the mouse is still the
            //   look-around camera and aim point" · "for aircraft - mouse steering feels unintuitive, classic WASD migth feel better, V locks view
            //   to forward hull view". ⛔ SUPERSEDED: hull-locked, the mouse X steered (MouseSteerPerPixel).
            if ((vehicle || IsFlyer) && _keys.Pressed(EmbodiedKeys.LookLock)) { HullLocked = !HullLocked; _hullLook = 0f; }
            // ⭐ CE-1204 (§8l LK-4) — V frees a person's look from his body, or locks it back (his body turns to the look)
            if (Scheme == ControlScheme.Person && _keys.Pressed(EmbodiedKeys.LookLock))
            {
                if (!_station.PersonLookFree) _bodyYaw = _yaw;
                _station.PersonLookFree = !_station.PersonLookFree;
            }
            bool lookFree = LookFree;
            _yaw -= delta.X * look;
            if (HullLocked && (vehicle || IsFlyer)) _hullLook = Fdp.Toolkit.Perception.Look.LookOf.Wrap(_hullLook - delta.X * look);
            _pitch = Math.Clamp(_pitch - delta.Y * look, -1.4f, 1.4f);
            ClampToGun();   // ⭐ CE-1210 (§8n MS-5) — a gunner's look stays in his gun's arc

            float forward = _keys.Axis(EmbodiedKeys.MoveForward);
            float side = _keys.Axis(EmbodiedKeys.MoveSide);
            if (Aboard) forward = side = 0f;   // ⭐ CE-1210 (§8n MS-1) — a man in a seat is held by it
            if (lookFree)
            {
                // ⭐ CE-1204 (LK-2, LK-4) — A/D turn him (his view turns with him); the look stays within his neck, dragging the body past it
                float turn = side * FreeLookTurnRate * _dt;
                _bodyYaw += turn;
                _yaw += turn;
                side = 0f;
                _bodyYaw = DragBody(_bodyYaw, _yaw, _world() is { } nw ? Fdp.Toolkit.Perception.Look.LookOf.HeadLimit(nw, Unit)
                                                                       : Fdp.Toolkit.Perception.Look.LookOf.MaxHeadYaw);
            }
            else if (ShoulderBody)
            {
                // ⭐ CE-1293 (UC-5) — over the shoulder: the upper body is drawn turned to the aim at once (the twist); the body itself lags —
                //   standing, it follows only past ShoulderLag; moving, it turns to the look at BodyTurnRate — and W / A / S / D move
                //   relative to the CAMERA (the frame's axes turned from the look into the body's)
                bool moving = forward != 0f || side != 0f;
                _bodyYaw = moving ? TurnToward(_bodyYaw, _yaw, BodyTurnRate * _dt) : DragBody(_bodyYaw, _yaw, ShoulderLag);
                float off = Fdp.Toolkit.Perception.Look.LookOf.Wrap(_yaw - _bodyYaw);
                (forward, side) = (forward * MathF.Cos(off) - side * MathF.Sin(off), forward * MathF.Sin(off) + side * MathF.Cos(off));
            }
            else _bodyYaw = _yaw;
            // ⭐ CE-2168 (MD-D) — a flyer's climb axis; ⭐ CE-1095 (§8f P-2) — a plane's is its look's pitch (mouse-aim), and it does not strafe
            var scheme = Scheme;
            // ⭐ CE-1351 — a flyer climbs on Q (or Space) and descends on Z (or C), a plane's nose too; A/D TURN it (the heading led ahead of
            //   the nose), never strafe; the mouse is a free look. 🔒 User, 2026-10-25: "possessed helicopter needs some key to go up and
            //   down vertically, maybe Q/Z". ⛔ SUPERSEDED: a flyer turned to where the camera looked and a plane climbed on the look's pitch.
            float climbKeys = _keys.Axis(EmbodiedKeys.Climb);
            // ⭐ CE-13063 (VT-12, R-4417) — a man on foot sends the UP half too (Space / Q / the pad's A): held near a climb link it climbs him out of a trench (the backend walker, `ClimbReach`); C / Z stay crouch / prone for him (their negative half is never sent); no key for going DOWN — walking over the lip drops him in
            float vertical = IsFlyer ? climbKeys : Scheme == ControlScheme.Person ? MathF.Max(0f, climbKeys) : 0f;
            // ⭐ CE-1354 — held A/D leads the nose; released, the heading at that moment is HELD, never re-read from the airframe. 🔴 Re-read
            //   every frame, it was a feedback loop with a one-frame delay (the sim applies a frame on the next tick): a helicopter turns a
            //   small gap in ONE tick, so after a turn left a gap it chased last frame's heading and back again, one turn step (~1.2°) each
            //   frame, for ever — measured live, the sent yaw alternating 0.9566 / 0.9774 frame by frame. 🔒 User, 2026-10-25: "the shivering
            //   starts when i start turning the helicopter" · "the yello circle aiming point is jumping from left to right (one frame left from
            //   center, other frame right)".
            float flyerHeading;
            if (side != 0f) { flyerHeading = FlyerHeading(_hullYaw, side); _heldHeading = null; }
            else flyerHeading = _heldHeading ??= _hullYaw;
            if (IsFlyer) side = 0f;
            bool run = _keys.Held(EmbodiedKeys.Sprint);
            Running = run;
            float wheel = _keys.Axis(EmbodiedKeys.CameraDistance);
            Span<int> slots = stackalloc int[PossessionStation.Hud.MaxSlots];
            int slotCount = _world() is { } mw ? PossessionStation.Hud.Slots(mw, Unit, slots) : 0;
            if (slotCount == 0) slots[slotCount++] = 0;
            if (slots.Slice(0, slotCount).IndexOf(Mount) < 0) Mount = slots[0];   // ⭐ CE-1158 — a controlled weapon gone (he left the seat)
            // ⭐ CE-1307 — a man who takes a seat that works a weapon starts ON that weapon (a gunner's job is the gun): the first controlled
            //   index, once per seat; 1 still picks his own. 📌 Live: the APC gunner's frames said Mount 0, his rifle — the M2 never moved.
            int controlled = Fdp.Toolkit.Combat.OperatorSlots.SeatDefault(slots.Slice(0, slotCount));   // ⭐ CE-11107 — the shared rule (the gateway uses it too)
            if (controlled != _seatedGun) { if (controlled >= 0) Mount = controlled; _seatedGun = controlled; }
            if (UseListOpen)
            {
                // ⭐ CE-1158 (O-1) — while the hold-use list is open the wheel and 1-4 pick a verb, not a weapon
                int verbs = UseCount();
                if (wheel != 0f && verbs > 0) _listIndex = ((_listIndex + (wheel > 0f ? -1 : 1)) % verbs + verbs) % verbs;
                for (int k = 0; k < 4; k++)
                    if (_keys.Pressed(EmbodiedKeys.Weapon(k)) && k < verbs) _listIndex = k;
            }
            else
            {
                // ⭐ CE-1293 (R-1034, superseding R-1033's wheel) — the wheel is the camera distance, possessed as when watching; out of the
                //   eyes switches the shoulder view on, all the way in switches it off. Weapons are 1-4 only.
                if (wheel != 0f && _station.BoundDevice.IsNull) WheelDistance(wheel);   // ⭐ S1d-3 — through a device the wheel is its buttons 2 / 3
                // ⭐ CE-1079 (§8e D-2) — 1-4 pick a weapon directly; ⭐ CE-1158 (U-5) the weapons he controls follow his own
                for (int k = 0; k < 4; k++)
                    if (_keys.Pressed(EmbodiedKeys.Weapon(k)) && k < slotCount) Mount = slots[k];
            }
            // R moves the selected weapon to its next round (⭐ CE-1212, §8j L-2 — F before; F is the use key now)
            if (_keys.Pressed(EmbodiedKeys.NextRound)) unchecked { _ammoSeq++; }
            if (_keys.Pressed(EmbodiedKeys.FireMode)) ToggleFireMode();   // ⭐ CE-4143 (§8r R-2)
            // ⭐ CE-4670 (§7d D-6) — a crewman's head out / in, the vehicle's lights: requests to the vehicle's owner, the HUD follows the replicated state
            if ((_keys.Pressed(EmbodiedKeys.HeadOut) || _keys.Pressed(EmbodiedKeys.Lights)) && _world() is { } cw)
            {
                var ctkb = cw.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? cw.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
                if (_keys.Pressed(EmbodiedKeys.HeadOut)) CrewControls.ToggleHeadOut(cw, ctkb, Unit);
                if (_keys.Pressed(EmbodiedKeys.Lights)) CrewControls.CycleLights(cw, ctkb, Unit);
            }
            // ⭐ CE-1212 (§8j L-1) — a person leans while Q / E is held (both, or neither: upright); the sim's own rule ignores it prone
            bool leftHeld = _keys.Held(EmbodiedKeys.LeanLeft), rightHeld = _keys.Held(EmbodiedKeys.LeanRight);
            Leaning = Scheme != ControlScheme.Person || leftHeld == rightHeld ? Fdp.Toolkit.Combat.LeanSide.LeanNone
                    : leftHeld ? Fdp.Toolkit.Combat.LeanSide.LeanLeft : Fdp.Toolkit.Combat.LeanSide.LeanRight;
            // ⭐ CE-1293 (UC-6) — the lean also puts the camera over that shoulder (it stays there)
            if (Leaning == Fdp.Toolkit.Combat.LeanSide.LeanLeft) _station.ShoulderSide = -1;
            else if (Leaning == Fdp.Toolkit.Combat.LeanSide.LeanRight) _station.ShoulderSide = 1;
            // ⭐ CE-1074 — C cycles a person's stance: standing → crouched → prone → standing (from the stance he has when first driven)
            if (Scheme == ControlScheme.Person && _world() is { } sw)   // a person only: on a flyer C is the climb axis (CE-2168)
            {
                _stance ??= Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of(sw, Unit);
                // ⭐ CE-1143 — a shooter's keys: hold Ctrl to crouch (letting go stands him back up), C toggles crouched, Z toggles prone.
                //   🔒 User, 2026-10-16: "CTRL when pressed should make him crouch (and releasing ctrl should make him stand again),
                //   special key toggle for prone mode would be better then the cycling today".
                if (_keys.Pressed(EmbodiedKeys.Crouch)) _stance = ToggleCrouch(_stance.Value);
                if (_keys.Pressed(EmbodiedKeys.Prone)) _stance = ToggleProne(_stance.Value);
                _crouchHeld = _keys.Held(EmbodiedKeys.CrouchHeld);
            }
            _station.ScoreboardHeld = _keys.Held(EmbodiedKeys.Scoreboard);   // ⭐ G1 (CE-4231)
            if (_keys.Pressed(EmbodiedKeys.MessageLog)) _station.ToggleMessageLog();   // ⭐ CE-1461 W-M7 (SR-106)
            if (_keys.Pressed(EmbodiedKeys.Shoulder)) _station.OverShoulder = !_station.OverShoulder;   // ⭐ CE-1201 (§8p OS-1)
            Place(camera);   // ⭐ CE-1073 — this frame's look shows this frame (Update ran before the input)

            // ⭐ CE-1078 / CE-1080 (§8e D-1, D-4) — the crosshair sees units too; a PRESS locks one shot on what it rests on, X drops it (CE-1211)
            (var aimAt, int aimTarget, bool aimOnSurface) = AimHit(camera);
            AimAt = aimAt;
            AimOnSurface = aimOnSurface;
            AimTarget = aimTarget;
            // ⭐ CE-1264 (AV-5) — I selects what the crosshair rests on (the selection's one writer; nothing when it rests on no unit)
            if (_keys.Pressed(EmbodiedKeys.Select) && aimTarget != 0 && _world() is { } selectWorld
                && selectWorld.Bus.IsRegistered<Hrot.Common.Events.SelectEntityCommand>())
                selectWorld.Bus.Publish(new Hrot.Common.Events.SelectEntityCommand { NetworkId = aimTarget });
            // ⭐ S1d-3 — through a device the mouse is the DEVICE's (its buttons, below): no shot, the trigger stays up; the middle button designates for
            //   his men (CE-1219's LMB designate, rehomed — B-1's capability kept)
            bool glassing = !_station.BoundDevice.IsNull;
            bool firePressed = !glassing && _keys.Pressed(EmbodiedKeys.Fire);
            if (glassing && _keys.Pressed(EmbodiedKeys.Designate)) Designate(aimAt, aimTarget, aimOnSurface);
            if (firePressed)
            {
                unchecked { _shotSeq++; }
                _shotTarget = aimTarget;
                LockedPoint = aimAt;
                LockedLocal = aimTarget != 0 && _world() is { } lw && lw.HasSingletonManaged<NetworkEntityMap>()
                              && lw.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(aimTarget, out var lockedUnit)
                    ? Fdp.Toolkit.Combat.AimPoint.ToUnitFrame(lw, lockedUnit, aimAt) : aimAt;
                _ammoAtPress = AmmoOf(Mount);
                ShotPending = FireMode == Fdp.Toolkit.Combat.OperatorFireMode.Lock;   // ⭐ CE-1127 — a SIGHT shot holds nothing to show
            }
            // ⭐ CE-1211 (§8j Z-2) — the locked shot's cancel is X now (RMB zooms, as in every shooter)
            if (_keys.Pressed(EmbodiedKeys.CancelShot)) { unchecked { _cancelSeq++; } ShotPending = false; }
            if (ShotPending && AmmoOf(Mount) < _ammoAtPress) ShotPending = false;   // the round left
            UseAim = _world() is { } uw ? UseTargetFor(uw, aimTarget, aimAt) : aimTarget;   // ⭐ CE-1207 (§8m PK-3)
            UseKey(UseAim);

            var frame = new OperatorControlFrameEvent
            {
                Seq = ++_seq,
                Forward = forward,
                Lateral = vehicle || IsAnimal ? 0f : side,
                Steer = vehicle || IsAnimal ? side : 0f,   // ⭐ CE-1351 — A/D steer, hull-locked or not; ⭐ CE-1973 — an ANIMAL too (a legged CarKinematics body that steers while it moves, AB-2: it reads Steer, never Lateral or Yaw)
                Yaw = IsFlyer ? flyerHeading : BodyYaw,   // ⭐ CE-1204 — the body's heading (the look's while it is locked); ⭐ CE-1351 a flyer's from A/D
                Vertical = vertical,
                Gait = run ? (byte)0 : (byte)1,
                Trigger = !glassing && _keys.Held(EmbodiedKeys.Trigger) ? (byte)1 : (byte)0,
                Mount = (byte)Mount,
                AimPoint = aimAt,
                Stance = !vehicle && Stance is { } stance ? (byte)((byte)stance + 1) : (byte)0,   // ⭐ CE-1074 / CE-1143 (Ctrl held = crouched)
                ShotSeq = _shotSeq, CancelSeq = _cancelSeq, AmmoSeq = _ammoSeq, ShotTarget = _shotTarget,   // ⭐ CE-1078 / CE-1079
                Lean = (byte)Leaning,                                                                     // ⭐ CE-1212
                UseSeq = _useSeq, UseVerb = _useVerb, UseTarget = _useTarget,                              // ⭐ CE-1158 (U-2)
                // ⭐ CE-4143 (§8r) — the crosshair RAY (the eye and the direction through the visible map's centre) and the L preference:
                //   a SIGHT shot on a turret aims along the ray, never at what it hits
                LookFrom = camera.Eye, LookDir = camera.RayDirection(camera.ViewCentre), FirePref = FirePref,
            };
            _station.Send(_netId, frame);
            SendDeviceFrames(viewing: true, wheel);   // ⭐ S1d-3 — and one frame per device he operates (its look, Viewed, its buttons)
            return true;
        }

        /// <summary>
        /// ⭐⭐ CE-4771 (§16 part ②, option A) — the OPERATE-ONLY input of a training cabin seat: the SAME device code the body path runs (B / Shift+B, the virtual panel, the
        /// look, <see cref="SendDeviceFrames"/>), and nothing of the body's — ⛔ no body frame, no release / possess / seat switch / squad switch, no map peek, no weapons.
        /// Esc goes back to the map. ⭐ One input path, as §16 rules (a cabin-only one was rejected).
        /// </summary>
        private bool OperateInput(MapCamera3D camera, IInputProvider input)
        {
            if (_keys.Pressed(EmbodiedKeys.Release)) { _station.DismissOperating(); return true; }
            if (_keys.Pressed(EmbodiedKeys.ViewPrevious)) _station.CycleView(-1);
            else if (_keys.Pressed(EmbodiedKeys.ViewNext)) _station.CycleView(+1);
            if (_keys.Pressed(EmbodiedKeys.ViewShared)) _station.ToggleSharedView();   // ⭐ CE-4751 — Alt+B: own device ⇄ the cabin's shared display
            var delta = new Vector2(_keys.Axis(EmbodiedKeys.LookX), _keys.Axis(EmbodiedKeys.LookY));
            if (_world() is { } panelWorld)
            {
                var panelLook = _panel.Frame(panelWorld, input, _station.BoundDevice, _station.PanelIo,
                    _station.ViewLayer is { } viewLayer ? viewLayer.ViewFrame() : default, camera.Viewport);
                if (!_station.BoundDevice.IsNull) delta = panelLook;
            }
            float look = FpsZoom.SensitivityFor(ZoomFovDegrees);
            if (delta != Vector2.Zero) _lookIdle = 0f;
            _yaw -= delta.X * look;
            _pitch = Math.Clamp(_pitch - delta.Y * look, -1.4f, 1.4f);
            _bodyYaw = _yaw;
            Place(camera);
            SendDeviceFrames(viewing: true, _keys.Axis(EmbodiedKeys.CameraDistance));
            return true;
        }

        // ── ⭐⭐ S1d-3 — the device input (docs/designs/devices/DESIGN_Simulated_Devices.md §3.4 D-43 / R5-13, §3.6 D-38) ─────────────────────────────
        //   ⭐ SD-S5v (§3.13e D-146) — written through THE ONE encoder every adapter uses: here the virtual panel's (its presses staged by VirtualPanelAdapter.Frame);
        //   an attached primary (a replica, a tracker) flushes its own

        /// <summary>The device input events this driver's virtual panel sent (rails).</summary>
        public long DeviceFramesSent => _panel.Encoder.Sent;

        /// <summary>
        /// The device input of every device the station operates (D-43): the operator's LOOK relative to each device's mount (R5-13 — unless another source owns
        /// that device's look or it has another primary, D-126 / D-141) and <c>Viewed</c> while the view is bound to it (D-63), with the virtual panel's staged
        /// presses; then every attached adapter's own. ⛔ None while HTTP or a scenario's scripted station drives the unit (CE-1464 — its input would race ours). 0 B.
        /// </summary>
        private void SendDeviceFrames(bool viewing, float wheel = 0f)
        {
            // ⭐ CE-4771 — sent AS the sources' station (the one rule: the body's, else the station's own — the same id with a body)
            if (_world() is not { } w || HttpControlledUnits.IsMarked(_netId) || _station.SourcesStation is not { } station) return;
            var devices = _station.ViewSources;
            var bound = _station.BoundDevice;
            var io = _station.PanelIo;
            var look = Fdp.Toolkit.Behavior.Devices.DeviceInputEncoder.Look(_yaw, _pitch);
            for (int i = 0; i < devices.Length; i++)
            {
                if (io.VirtualIsPrimary(devices[i])) _panel.Encoder.SetWorldLook(w, devices[i], look);
                _panel.Encoder.SetViewed(devices[i], viewing && devices[i] == bound);
            }
            _panel.Encoder.Flush(w, station, devices);
            io.Flush(w, station, devices);
        }

        /// <summary>⭐ <c>CE-1351</c> — the heading a flyer is told to turn to: its own, led <see cref="FlyerTurnLead"/> to the side A/D hold
        /// (<paramref name="side"/> +1 = A, left / counter-clockwise).</summary>
        public static float FlyerHeading(float hullYaw, float side) => Fdp.Toolkit.Navigation.ManualFlight.Heading(hullYaw, side);   // ⭐ SD-S2c — ruling 9

        /// <summary>⭐ <c>CE-1204</c> (§8l LK-2) — the body's heading after a free look to <paramref name="look"/>: unchanged while the look
        /// is within <paramref name="neck"/> of it, else dragged so the look sits on the neck's limit.</summary>
        public static float DragBody(float body, float look, float neck)
        {
            float off = Fdp.Toolkit.Perception.Look.LookOf.Wrap(look - body);
            return MathF.Abs(off) <= neck ? body : look - MathF.CopySign(neck, off);
        }

        public void Detached(MapCamera3D camera)
        {
            camera.Roll = 0f;   // ⭐ CE-1095 — the operator's own view is never banked
            camera.FovyDegrees = FpsZoom.NormalFovDegrees;   // ⭐ CE-1211 — never left zoomed
            _locked?.SetCursorLocked(false);
            _locked = null;
        }

        /// <summary>
        /// Where the crosshair rests: ⭐ CE-1080 (§8e D-4) — the nearest of the terrain and the units under the screen centre (never
        /// the operator's own body — <see cref="EntityPartPicker"/> skips it); ⭐ CE-1126 (§8g F-4) a unit by the PART the ray enters (the
        /// round's own boxes), giving that point and its network id. Nothing within <see cref="AimReach"/> ⇒ that far along the look.
        /// </summary>
        public static (Vector3 Point, int Target) Aim(MapCamera3D camera)
        {
            var (point, target, _) = AimHit(camera);
            return (point, target);
        }

        /// <summary>⭐ <c>CE-3713</c> (R-3150) — <see cref="Aim"/>, and whether the point is ON A SURFACE the ray hit (the ground, a floor, a wall) —
        /// a point an order may keep the height of. ⛔ Nothing hit (a point in the air) or a unit's part ⇒ false: the order gets a 2-D point.</summary>
        public static (Vector3 Point, int Target, bool OnSurface) AimHit(MapCamera3D camera)
        {
            // ⭐ CE-1126 (§8g F-4) — the terrain and the entities' PARTS (the round's own boxes): the point is on his head, arm or hull
            var hit = camera.Pick(camera.ViewCentre, PickFilter.Aim);   // ⭐ CE-4084 — the crosshair is at the VISIBLE map's centre
            if (hit.Kind == PickKind.None || !float.IsFinite(hit.Distance) || hit.Distance > AimReach)
                return (camera.Eye + camera.Forward * AimReach, 0, false);
            return hit.Kind == PickKind.Entity ? (camera.Eye + camera.Forward * hit.Distance, hit.NetworkId, false) : (hit.Point, 0, true);
        }

        private int AmmoOf(int mount)
        {
            if (_world() is not { } w) return 0;
            var (holder, local) = PossessionStation.Hud.Resolve(w, Unit, mount);   // ⭐ CE-1158 — a controlled weapon counts its own
            return w.IsComponentTypeRegistered<WeaponAmmo>() && w.HasComponent<WeaponAmmo>(holder) ? w.GetComponentRO<WeaponAmmo>(holder).AmmoOf(local) : 0;
        }

        // ── the use key (CE-1158; docs/DESIGN_Entity_Control.md §8h U-1…U-4, O-1, §8h.6) ──────────────────────────────

        /// <summary>⭐ CE-1158 — the use presses sent (the frame's <c>UseSeq</c>), the last verb and target.</summary>
        public byte UseSeq => _useSeq;
        public byte UseVerb => _useVerb;
        public int UseTarget => _useTarget;

        /// <summary>⭐ CE-1158 (O-1) — <c>E</c> has been held long enough to show the other verbs.</summary>
        public bool UseListOpen => _eHolding && _station.Clock - _eSince >= HoldSeconds;

        /// <summary>⭐ CE-1158 — the verb picked in the open list (0 = the primary).</summary>
        public int UseListIndex => _listIndex;

        /// <summary>⭐ CE-1158 — the next frame carries a use press of <paramref name="verb"/> on <paramref name="target"/> (the station's Get out).</summary>
        internal void QueueUse(byte verb, int target)
        {
            _queuedUse = true;
            _queuedVerb = verb;
            _queuedTarget = target;
        }

        /// <summary>
        /// ⭐ CE-1158 (§8h U-1, O-1) — the use key (<see cref="UseKeyCode"/>, <c>F</c> since CE-1212; <c>E</c> before): pressing it fixes the target (what the crosshair rests on); a TAP sends the primary verb;
        /// held past <see cref="HoldSeconds"/> it opens the list, and letting go sends the verb picked there. Sent on release, as a
        /// counter (§8e D-1: a coalesced frame never loses one). ⭐ In a vehicle with a rider, the use key is Get out (U-4).
        /// </summary>
        private void UseKey(int aimTarget)
        {
            if (_queuedUse) { _queuedUse = false; Press(_queuedVerb, _queuedTarget); }
            if (!_eHolding && _keys.Pressed(EmbodiedKeys.Use))   // ⭐ CE-1212 (§8j L-2) — F by default (E before; E leans now); the row is the keymap's
            {
                _eHolding = true;
                _eSince = _station.Clock;
                _pressTarget = aimTarget;
                _listIndex = 0;
                return;
            }
            if (!_eHolding || _keys.Held(EmbodiedKeys.UseHeld)) return;
            int verb = UseListOpen ? _listIndex : 0;
            _eHolding = false;
            if (_station.TryGetOut(Unit)) return;
            // ⭐ CE-1207 (§8m PK-6) — a tap never sends a hold-only verb (Drop): with nothing else on offer it does nothing
            if (!UseListOpen && _world() is { } tw && Actions(tw, _pressTarget) > 0 && _actions[0].HoldOnly) return;
            var action = Press((byte)verb, _pressTarget);
            if (action is { Verb: UseVerbKind.Drive or UseVerbKind.Pilot } drive) _station.ArmDrive(Unit, drive.Target);
        }

        private UseAction? Press(byte verb, int target)
        {
            unchecked { _useSeq++; }
            _useVerb = verb;
            _useTarget = target;
            _usedHere = true;
            _verdictSince = -1f;
            UseAction? action = null;
            if (_world() is { } w)
            {
                int n = Actions(w, target);
                if (verb < n) action = _actions[verb];
            }
            _lastLabel = action is { } a && _world() is { } lw ? PossessionStation.Hud.Label(lw, a) : "Use";
            return action;
        }

        /// <summary>⭐ <c>CE-1207</c> (§8m PK-3) — what the use key acts on this frame: the unit under the crosshair when it offers a verb, else
        /// the lying stone / round nearest the crosshair's point (a round has no pick box, LR-3).</summary>
        public int UseAim { get; private set; }

        /// <summary>⭐ <c>CE-1207</c> (PK-3) — how far from the crosshair's point a lying round may be to be the use target (m).</summary>
        public const float RoundUnderCrosshairM = 1f;

        /// <summary>⭐ <c>CE-1207</c> (PK-3) — the use target for <paramref name="aimTarget"/> at <paramref name="aimAt"/>: see <see cref="UseAim"/>.</summary>
        public int UseTargetFor(EntityRepository w, int aimTarget, Vector3 aimAt)
        {
            if (aimTarget != 0 && w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(aimTarget, out var under))
            {
                int n = OperatorUseActions.For(w, Unit, under, _actions);
                for (int i = 0; i < n; i++) if (_actions[i].Target == under) return aimTarget;
            }
            return RoundNear(w, aimAt) is int round ? round : aimTarget;
        }

        /// <summary>⭐ <c>CE-1207</c> (PK-3) — the network id of the lying hand-item round within <see cref="RoundUnderCrosshairM"/> of
        /// <paramref name="point"/> and within his reach, nearest the point; null when none.</summary>
        public int? RoundNear(EntityRepository w, Vector3 point)
        {
            if (!w.HasSingletonManaged<NetworkEntityMap>()) return null;
            var map = w.GetSingletonManaged<NetworkEntityMap>()!;
            float best = RoundUnderCrosshairM * RoundUnderCrosshairM;
            int? found = null;
            void Consider(Entity e)
            {
                var at = w.GetComponentRO<SimTransform>(e).Position;
                float d2 = (at.X - point.X) * (at.X - point.X) + (at.Y - point.Y) * (at.Y - point.Y);
                if (d2 > best || !Fdp.Toolkit.Combat.RoundPickUp.IsLying(w, e) || !Fdp.Toolkit.Combat.RoundPickUp.IsHandItem(w, e)
                    || !Fdp.Toolkit.Combat.RoundPickUp.InReach(w, Unit, e) || !map.TryGetNetworkId(e, out int id)) return;
                best = d2;
                found = id;
            }
            if (w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.LightweightRound>())
                foreach (var e in w.Query().With<Fdp.Toolkit.Replication.Components.LightweightRound>().With<SimTransform>().Build()) Consider(e);
            if (w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.BallisticProjectile>())
                foreach (var e in w.Query().With<Fdp.Toolkit.Combat.Components.BallisticProjectile>().With<SimTransform>().Build()) Consider(e);
            return found;
        }

        /// <summary>The actions on <paramref name="target"/> (a network id; 0 = nothing), primary first, into <see cref="_actions"/>.</summary>
        private int Actions(EntityRepository w, int target)
        {
            var entity = Entity.Null;
            if (target != 0 && w.HasSingletonManaged<NetworkEntityMap>()) w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(target, out entity);
            return OperatorUseActions.For(w, Unit, entity, _actions);
        }

        private int UseCount() => _world() is { } w ? Actions(w, _pressTarget) : 0;

        /// <summary>One line by the crosshair and its colour.</summary>
        public readonly record struct UseLine(string Text, Color Colour);

        /// <summary>
        /// ⭐ CE-1158 — what is drawn under the crosshair: the PROMPT (the primary action on what the crosshair rests on, from the same
        /// rule the brain decides with, on this node's own copy of the world — §8h.6 ①), or the hold-use LIST (the picked one marked); then
        /// the brain's VERDICT on our last press for <see cref="VerdictSeconds"/> once it is done or refused (§8h.6 ②).
        /// </summary>
        public System.Collections.Generic.List<UseLine> UseLines(EntityRepository w)
        {
            var lines = new System.Collections.Generic.List<UseLine>();
            if (!w.IsAlive(Unit)) return lines;
            if (UseListOpen)
            {
                int n = Actions(w, _pressTarget);
                for (int i = 0; i < n; i++)
                    lines.Add(new UseLine((i == _listIndex ? "> " : "  ") + (i + 1) + "  " + PossessionStation.Hud.Prompt(w, _actions[i])[3..],
                        i == _listIndex ? PossessionStation.Hud.UsePicked : _actions[i].Available ? PossessionStation.Hud.UseReady : PossessionStation.Hud.UseGreyed));
            }
            else if (Actions(w, _eHolding ? _pressTarget : UseAim) > 0)
                lines.Add(_actions[0].HoldOnly   // ⭐ CE-1207 (PK-6) — only hold-list verbs (Drop): say so, a tap does nothing
                    ? new UseLine("hold F  " + PossessionStation.Hud.Label(w, _actions[0]), PossessionStation.Hud.UseGreyed)
                    : new UseLine(PossessionStation.Hud.Prompt(w, _actions[0]),
                        _actions[0].Available ? PossessionStation.Hud.UseReady : PossessionStation.Hud.UseGreyed));
            if (VerdictLine(w) is { } verdict) lines.Add(verdict);
            return lines;
        }

        private UseLine? VerdictLine(EntityRepository w)
        {
            if (!_usedHere || !w.IsComponentTypeRegistered<OperatorUseStatus>() || !w.HasComponent<OperatorUseStatus>(Unit)) return null;
            var status = w.GetComponentRO<OperatorUseStatus>(Unit);
            if (status.UseSeq != _useSeq || PossessionStation.Hud.Verdict(_lastLabel, status) is not { } text) return null;
            if (_verdictSince < 0f) _verdictSince = _station.Clock;
            if (_station.Clock - _verdictSince > VerdictSeconds) return null;
            return new UseLine(text, status.Outcome == UseOutcome.Done ? PossessionStation.Hud.UseDone : PossessionStation.Hud.UseRefused);
        }

        /// <summary>⭐ CE-1143 — C: crouched ↔ standing (from prone it crouches).</summary>
        public static Fdp.Toolkit.Tkb.Domain.StanceId ToggleCrouch(Fdp.Toolkit.Tkb.Domain.StanceId s)
            => s == Fdp.Toolkit.Tkb.Domain.StanceId.Crouched ? Fdp.Toolkit.Tkb.Domain.StanceId.Standing : Fdp.Toolkit.Tkb.Domain.StanceId.Crouched;

        /// <summary>⭐ CE-1143 — Z: prone ↔ standing.</summary>
        public static Fdp.Toolkit.Tkb.Domain.StanceId ToggleProne(Fdp.Toolkit.Tkb.Domain.StanceId s)
            => s == Fdp.Toolkit.Tkb.Domain.StanceId.Prone ? Fdp.Toolkit.Tkb.Domain.StanceId.Standing : Fdp.Toolkit.Tkb.Domain.StanceId.Prone;

        /// <summary>⭐ CE-1074 — the stance after <paramref name="s"/> in the cycle standing → crouched → prone → standing.</summary>
        public static Fdp.Toolkit.Tkb.Domain.StanceId NextStance(Fdp.Toolkit.Tkb.Domain.StanceId s) => s switch
        {
            Fdp.Toolkit.Tkb.Domain.StanceId.Standing => Fdp.Toolkit.Tkb.Domain.StanceId.Crouched,
            Fdp.Toolkit.Tkb.Domain.StanceId.Crouched => Fdp.Toolkit.Tkb.Domain.StanceId.Prone,
            _ => Fdp.Toolkit.Tkb.Domain.StanceId.Standing,
        };

        private static float HullYaw(Quaternion q)
            => MathF.Atan2(2f * (q.W * q.Z + q.X * q.Y), 1f - 2f * (q.Y * q.Y + q.Z * q.Z));
    }

    /// <summary>⭐ CE-2168 (Motion Domains MD-D) — how the FPS station maps the keys and mouse onto a possessed body.</summary>
    /// <para>⭐ CE-1095 (DESIGN_Entity_Control §8f P-1) — and a <see cref="FixedWing"/> plane flies by its operator's LOOK (mouse-aim).</para>
    public enum ControlScheme : byte { Person = 0, Vehicle = 1, Rotorcraft = 2, FixedWing = 3 }
}

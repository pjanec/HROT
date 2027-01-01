using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices S1e-2 (docs/designs/devices/DESIGN_Simulated_Devices.md §5a, §3.4 D-38 / D-43, §3.6 D-38) — THE SCRIPTED TRAINEE's station:
    /// what a scenario's <c>do: possess / view / control</c> rows drive, so a feature-test scenario can operate a device with no human (⛔ before, possession
    /// was proven over HTTP only — <c>scenarios/showcases/player-station</c>). It is a STATION in every sense the device code sees: ① it possesses through the
    /// one possess path (the host's <c>POST /entities/{id}/possess</c> service — the unit's row names this node's station, the device walk then writes each
    /// device's <c>Operated</c> row, R7-1); ② its view is bound to one of the devices those rows name (<see cref="OperatedDevices"/>, D-38) or the eye;
    /// ③ ⭐ SD-S5v (D-146) — it is the SCRIPT SOURCE of every device it operates: through <see cref="DeviceInputEncoder"/> — the SAME encoder the keyboard /
    /// mouse station and its virtual panel write through — it sends each device only what changed (sparse <see cref="DeviceInputEvent"/>s): the LOOK
    /// relative to each mount (aimed at a unit or a point — the device's <c>DevicePose</c> follows, R5-13), <c>Viewed</c> on the bound one, and its elements
    /// pressed by their TKB NAME (<see cref="DeviceDefDto.Elements"/>, D-142 — a click on the HUD makes the same bytes) and its axes.
    /// Main thread, on the host's brain world (the debug service's).
    /// </summary>
    public sealed class ScriptedStation : IVerifyStation, IDevicePanelIo
    {
        /// <summary>The height a unit is aimed at above its reference point (m) — a man's centre.</summary>
        public const float AimHeight = 1.0f;

        private readonly Func<EntityRepository?> _world;
        private readonly Func<int, string?> _possess;
        // ⭐ SD-S5v — the script source: only changes are sent, so the device's input never depends on how many frames a sim instant had (S1e-3, dv-replay-hud)
        private readonly DeviceInputEncoder _encoder = new(DeviceInputSource.Script, MaxDevices);
        private readonly Entity[] _sources = new Entity[MaxDevices];
        private readonly float[] _axes = new float[DeviceAxes.Count];
        private int _axesSet;   // bit k: the script set axis k
        private double _axesUntil = double.PositiveInfinity;
        private ushort _heldBits;   // SD-S4c - the buttons the script holds down (a trigger held through a pause), by button index
        private double _heldUntil = double.PositiveInfinity;
        private int _body;            // the possessed unit's network id (0 = none)
        private readonly Func<StationId?>? _ownStation;   // ⭐ §16 — the station's own id (a body-less cabin seat operates its position's device)
        private long _bound;          // the view's device (network id, 0 = the eye)
        private int _aimAt;           // aim at this unit (network id) …
        private Vector3? _aimPoint;   // … or at this point
        private Vector2 _aimOffsetMm;   // ⭐ B-1 (CE-4801) — the offset on the target face, mm: x to the shooter's right, y up (an aim row sets it, default 0)
        private float _swayMil, _swayHz;   // ⭐ B-1 — the seeded test sway (milliradians, Hz); amplitude 0 = none. A row without `sway` keeps the previous one
        private int _swaySeed = 1;

        public const int MaxDevices = 8;

        /// <summary>⭐ CE-2514 (drone §9.8 DT4-5) — how this station "flies": a script drives the device's axes as a KEYBOARD would (values, never a pad stick), so a run it drives records <c>keyboard</c>.</summary>
        public string InputKind => "keyboard";

        /// <summary>⭐ CE-2514 — the script drives something now (a possessed unit or a bound device): the attempt's input is this station's.</summary>
        public bool Controlling => _bound != 0 || _body != 0;

        // ⭐ CE-4777 (DESIGN_Scenario_Regression §19) — a gunner's HANDLES: ONE HandlesLookAdapter per bound device, created on the first handles row. From then on the adapter OWNS that device's look
        //   (the station sends no world look for it) and is fed the rates every run frame. ⚠ A Replica-source adapter (priority 2) holds a device's ORIENTATION against this Script source (priority 1) for
        //   DeviceInputMerge.HoldSeconds (wall) after its last write — so giving the look back (`handles: null` / `aim`) takes effect that long after the adapter goes quiet; harmless, and the merge's own rule.
        private sealed class HandlesState
        {
            public readonly HandlesLookAdapter Adapter;
            public bool Owns;               // the adapter owns the look now
            public float Traverse, Elevation;
            public double Until = double.PositiveInfinity;   // the sim time the rates end (then 0 / 0: the look rests relative to the mount)
            public HandlesState(HandlesLookAdapter adapter) => Adapter = adapter;
        }
        private readonly Dictionary<long, HandlesState> _handles = new();
        private double _lastFrameRel = double.NaN;

        private const string NothingOperated = "no unit is possessed at this station and it operates no device (do: possess first, or check in at a cabin position)";

        /// <summary>⭐ SD-S5v — the published gizmo frame (the HUD runs), for <c>do: click</c>; the host touches its gizmo gate when it reads it.</summary>
        public delegate ReadOnlySpan<DebugPrimitive> HudFrameReader();

        private readonly HudFrameReader? _hudFrame;
        private DebugPrimitive[] _kept = Array.Empty<DebugPrimitive>();

        // ⭐ SD-S5e (do: body) — the BODY's control frames (the host's POST /entities/{id}/control service): sent only once a body row ran, and only on change
        private readonly Func<int, OperatorControlFrameEvent, string?>? _control;
        private bool _drivesBody;
        private bool _run;             // ⭐ CE-4810 G-4b — the body RUNS (Gait 0) instead of walking (Gait 1)
        private int _walkTo;           // walk to this unit (network id) …
        private Vector3? _walkPoint;   // … or to this point
        private uint _bodySeq;
        private byte _useSeq;
        private int _useTarget;
        private (float Forward, float Yaw, byte Use) _sentBody = (float.NaN, float.NaN, 0);
        private bool _climb, _sentClimb;   // ⭐ CE-13062 — the UP key held (the frame's Vertical), and what was last sent

        /// <summary>⭐ SD-S5e — a walk ends within this of its target (m, in the plane): inside a man's reach of a lying item (<c>PickUpExecutor.DefaultReach</c> 1.5 m).</summary>
        public const float ArriveM = 0.9f;

        /// <summary>⭐ <c>CE-13466</c> — a drive ends within this of its target (m, in the plane).</summary>
        public const float DriveArriveM = 5f;

        // ⭐ CE-13466 — the wheel: the ONE hand-over every station owns (soldier rides, the vehicle is driven), and where he drives
        private readonly Hrot.Common.Orders.DriveHandOver? _handOver;
        private int _driveTo;
        private Vector3? _drivePoint;
        private int _driven;                 // the vehicle the last drive frame went to (0 = none yet)
        private uint _driveSeq;
        private (float Forward, float Steer) _sentDrive = (float.NaN, float.NaN);
        private double _handRel = double.NaN;

        /// <param name="world">the brain world (where the device tick runs).</param>
        /// <param name="possess">the host's possess service (null when accepted, else why not).</param>
        /// <param name="hudFrame">⭐ SD-S5v — the published gizmo frame (null: this host cannot click a HUD button).</param>
        /// <param name="control">⭐ SD-S5e — the host's body-control service (one control frame for the possessed unit; null when taken, else why not) — null:
        /// this host cannot drive the body (<c>do: body</c>).</param>
        /// <param name="ownStation">⭐ §16 (cabins, user-approved 2026-11-30) — this station's OWN id (scripted station n = <c>StationId.Of(node, n − 1)</c>): without a
        /// body it operates the devices whose <c>Operated</c> row names it (<see cref="OperatedDevices.StationOf"/>). Null: body-only, as before.</param>
        /// <param name="handOver">⭐ CE-13466 — this station's Drive hand-over; null: it boards, and never takes the wheel.</param>
        public ScriptedStation(Func<EntityRepository?> world, Func<int, string?> possess, HudFrameReader? hudFrame = null,
                               Func<int, OperatorControlFrameEvent, string?>? control = null, Func<StationId?>? ownStation = null,
                               Hrot.Common.Orders.DriveHandOver? handOver = null)
        {
            _handOver = handOver;
            _ownStation = ownStation;
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _possess = possess ?? throw new ArgumentNullException(nameof(possess));
            _hudFrame = hudFrame;
            _control = control;
            // ⭐ R-3120 DCP-7 — the station's encoder on its world's DEVICE clock (sim time running, the wall — or the verify run's fixed step — paused): its heals
            //   and the device's merge then share one clock, so a run's input timing does not depend on how fast it steps. A rail sets its own after this.
            _encoder.Clock = () => _world() is { } w ? DeviceClock.Of(w).Now : 0d;
        }

        /// <summary>
        /// ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-180, the grammar's <c>do: body</c>) — drives the possessed BODY as a player does,
        /// through its CONTROL FRAMES (<see cref="OperatorControlFrameEvent"/>, the host's control service — the frame the FPS station sends): <c>walk</c> heads
        /// him for a unit or a point and stops him within <see cref="ArriveM"/>; <c>use</c> presses his USE key once on a unit (a new <c>UseSeq</c>, verb 0 = the
        /// primary) — the one use rule (<see cref="OperatorUseActions"/>) decides what it does there: TAKE a lying device, board a vehicle, open a door. Sent
        /// only when something changed (S1e: never frame-paced). Null when taken, else why not.
        /// </summary>
        public string? Body(StationAction action, double rel)
        {
            if (_body == 0) return "no unit is possessed at this station (do: possess first)";
            if (_control is null) return "this host cannot drive the body (no control service)";
            if (_world() is not { } w) return "no world";
            if (action.Run is { } run && run != _run) { _run = run; _sentBody = (float.NaN, float.NaN, 0); }   // the gait is part of the frame: a change sends it again
            if (action.WalkTo is { } to)
            {
                int id = IdOf(w, to);
                if (id == 0) return $"no unit '{to}' to walk to";
                _walkTo = id; _walkPoint = null;
            }
            else if (action.WalkPoint is { } p) { _walkPoint = p; _walkTo = 0; }
            if (action.Climb is { } climb) _climb = climb;   // ⭐ CE-13062 — held until a body step lets it go
            if (action.UseOn is { } on)
            {
                int id = IdOf(w, on);
                if (id == 0) return $"no unit '{on}' to use";
                _useTarget = id;
                unchecked { _useSeq++; }
                // ⭐ CE-13466 — as the player's station does after the press (EmbodiedDriver): the primary is Drive / Pilot ⇒ he rides once he sits at the wheel, and the vehicle is driven
                if (_handOver != null && w.GetSingletonManaged<NetworkEntityMap>() is { } map && map.TryGetEntity(_body, out var me) && map.TryGetEntity(id, out var vehicle))
                {
                    var offers = new UseAction[OperatorUseActions.MaxActions];
                    if (OperatorUseActions.For(w, me, vehicle, offers) > 0 && offers[0] is { Available: true, Verb: UseVerbKind.Drive or UseVerbKind.Pilot } at) _handOver.Arm(me, at.Target);
                }
            }
            if (action.DriveTo is { } there)
            {
                if (_handOver is null) return "this host's station cannot take the wheel (no hand-over)";
                int id = IdOf(w, there);
                if (id == 0) return $"no unit '{there}' to drive to";
                _driveTo = id; _drivePoint = null;
            }
            else if (action.DrivePoint is { } dp)
            {
                if (_handOver is null) return "this host's station cannot take the wheel (no hand-over)";
                _drivePoint = dp; _driveTo = 0;
            }
            _drivesBody = true;
            return SendBody(w);
        }

        /// <summary>The body's frame this instant: forward while a walk is not there yet (facing the target), still once there; the use counter.</summary>
        private string? SendBody(EntityRepository w)
        {
            if (_handOver != null && _handOver.HeldHere(out int held) is var wheel && !wheel.IsNull && held != _body) return SendDrive(w, wheel, held);   // ⭐ CE-13466 — he sits at the wheel: his keys are the vehicle's
            if (!w.HasSingletonManaged<NetworkEntityMap>() || !w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_body, out var body)
                || !w.IsAlive(body) || !w.HasComponent<SimTransform>(body)) return "the possessed unit is gone";
            var at = w.GetComponentRO<SimTransform>(body).Position;
            Vector3? to = _walkPoint;
            if (to is null && _walkTo != 0 && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_walkTo, out var t) && w.IsAlive(t) && w.HasComponent<SimTransform>(t))
                to = w.GetComponentRO<SimTransform>(t).Position;
            float forward = 0f, yaw = _sentBody.Yaw;
            if (to is { } target)
            {
                var d = new Vector2(target.X - at.X, target.Y - at.Y);
                if (d.Length() > ArriveM) { forward = 1f; yaw = MathF.Atan2(d.Y, d.X); }
                else { _walkTo = 0; _walkPoint = null; }   // there: he stands
            }
            if (float.IsNaN(yaw))
            {
                var f = Vector3.Transform(Vector3.UnitX, (Quaternion)w.GetComponentRO<SimTransform>(body).Rotation);
                yaw = MathF.Atan2(f.Y, f.X);
            }
            yaw = MathF.Round(yaw * 50f) / 50f;   // a change smaller than 0.02 rad is no change (on-change sends, never frame-paced)
            if (_sentBody.Forward == forward && _sentBody.Yaw == yaw && _sentBody.Use == _useSeq && _sentClimb == _climb) return null;
            _sentBody = (forward, yaw, _useSeq);
            _sentClimb = _climb;
            return _control!(_body, new OperatorControlFrameEvent
            {
                Seq = ++_bodySeq, Forward = forward, Yaw = yaw, Gait = _run ? (byte)0 : (byte)1,
                UseSeq = _useSeq, UseVerb = 0, UseTarget = _useTarget,
                Vertical = _climb ? 1f : 0f,   // ⭐ CE-13062 — the UP key (Space), as ui's station sends it for a man on foot (CE-13063)
            });
        }

        /// <summary>⭐ <c>CE-13466</c> — the vehicle's frame this instant: throttle and the wheel toward the target (+ = left), nothing once there. Sent on change only.</summary>
        private string? SendDrive(EntityRepository w, Entity vehicle, int id)
        {
            if (!w.HasComponent<SimTransform>(vehicle)) return "the vehicle he drives is gone";
            if (id != _driven) { _driven = id; _driveSeq = 0; _sentDrive = (float.NaN, float.NaN); }
            Vector3? to = _drivePoint;
            if (to is null && _driveTo != 0 && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_driveTo, out var t) && w.IsAlive(t) && w.HasComponent<SimTransform>(t))
                to = w.GetComponentRO<SimTransform>(t).Position;
            float forward = 0f, steer = 0f;
            if (to is { } target)
            {
                ref readonly var at = ref w.GetComponentRO<SimTransform>(vehicle);
                var d = new Vector2(target.X - at.Position.X, target.Y - at.Position.Y);
                if (d.Length() <= DriveArriveM) { _driveTo = 0; _drivePoint = null; }
                else
                {
                    var f = Vector3.Transform(Vector3.UnitX, (Quaternion)at.Rotation);
                    float off = MathF.Atan2(f.X * d.Y - f.Y * d.X, f.X * d.X + f.Y * d.Y);   // + = the target is to the left
                    steer = MathF.Round(Math.Clamp(off * 2f, -1f, 1f) * 20f) / 20f;
                    forward = (_run ? 1f : 0.5f) * (MathF.Abs(off) > 0.8f ? 0.4f : 1f);      // slower through a sharp turn
                }
            }
            if (_sentDrive.Forward == forward && _sentDrive.Steer == steer) return null;
            _sentDrive = (forward, steer);
            return _control!(id, new OperatorControlFrameEvent { Seq = ++_driveSeq, Forward = forward, Steer = steer });
        }

        // ⭐ SD-S5v (D-131) — the scripted trainee is one more PANEL IO source (the script kind)
        public DeviceInputSource Source => DeviceInputSource.Script;
        DeviceInputEncoder IDevicePanelIo.Encoder => _encoder;

        /// <summary>
        /// ⭐⭐ SD-S5v (§3.13e D-122 / D-130, the grammar's <c>do: click</c>) — CLICKS the bound device's HUD button named <paramref name="button"/>: the name is
        /// encoded to its element (D-146), the button's rectangle is found in the HUD run a view bound to the device keeps (its <c>PanelButton</c>, emitted by the
        /// call that drew the chip), and its CENTRE is clicked through the panel's one click path (<see cref="DevicePanelClick.Click"/> — the hit test the station's
        /// virtual panel runs on LMB). ⭐ The HUD is the path under test: a chip that is not drawn, or drawn elsewhere, cannot be clicked. Null when clicked, else why not.
        /// </summary>
        public string? Click(StationAction action, double rel)
        {
            if (_world() is not { } w) return "no world";
            if (_body == 0 && Sources(w, out _) == 0) return NothingOperated;
            var bound = BoundEntity(w);
            if (bound.IsNull) return "the view shows no device (do: view first): a click reaches only the HUD the view shows";
            var type = TypeOf(w, bound);
            if (!DeviceInputEncoder.Encode(type, action.Button ?? "", out var kind, out int index))
                return type is null ? "the device has no TKB type (Gen.Device) naming its elements" : $"the device has no element '{action.Button}' (its elements: {type.Names()})";
            if (_hudFrame is null) return "this host has no HUD feed to click on";
            var kept = HudScopes.Keep(_hudFrame(), _bound, ref _kept);
            int at = PanelButtons.Find(kept, (byte)kind, (byte)index);
            if (at < 0) return $"the HUD shows no '{action.Button}' button (no PanelButton for it in the device's run — is the HUD drawing?)";
            var p = kept[at];
            var centre = new Vector2(p.PanelX + p.PanelW * 0.5f, p.PanelY + p.PanelH * 0.5f);
            int hit = DevicePanelClick.Click(w, _encoder, bound, type, kept, centre, latchingOwnedElsewhere: false, out _);
            return hit < 0 ? $"the click at the '{action.Button}' button's centre hit nothing" : null;
        }

        /// <summary>Input events sent (rails).</summary>
        public long FramesSent => _encoder.Sent;

        /// <summary>⭐ SD-S5v — the script source's encoder (a rail reads it; the <c>do: click</c> row's adapter writes through it).</summary>
        public DeviceInputEncoder Encoder => _encoder;

        /// <summary>⭐ SD-S5v — the bound device's entity (null when the view shows the eye).</summary>
        public Entity BoundDevice => _world() is { } w ? BoundEntity(w) : Entity.Null;

        /// <summary>The bound device's network id (0 = the plain eye).</summary>
        public long BoundSource => _bound;

        public string? Possess(int networkId)
        {
            var why = _possess(networkId);
            if (why != null) return why;
            _body = networkId;
            _bound = 0; _handles.Clear();
            _drivesBody = false; _run = false; _walkTo = 0; _walkPoint = null; _bodySeq = 0; _useSeq = 0; _useTarget = 0; _sentBody = (float.NaN, float.NaN, 0); _driveTo = 0; _drivePoint = null; _driven = 0; _handOver?.Reset();
            return null;
        }

        /// <summary>
        /// ⭐ CE-4726a (§32 SE-3) — this station DRIVES a man it did not possess itself: the training seat of the SAME station id (<c>TrainingSeats</c>) took him through the deploy flow, so the
        /// scripted station only adopts him — <c>body</c> / <c>control</c> / <c>view</c> then work as after <see cref="Possess"/>, without a second possess (no race between two possessors).
        /// </summary>
        public int BodyId => _body;

        public void Adopt(int networkId)
        {
            _body = networkId;
            _bound = 0; _handles.Clear();
            _drivesBody = false; _run = false; _walkTo = 0; _walkPoint = null; _bodySeq = 0; _useSeq = 0; _useTarget = 0; _sentBody = (float.NaN, float.NaN, 0); _driveTo = 0; _drivePoint = null; _driven = 0; _handOver?.Reset();
        }

        public string? View(long deviceNetworkId)
        {
            if (deviceNetworkId == 0) { _bound = 0; return null; }
            if (_world() is not { } w) return "no world";
            if (_body == 0 && Sources(w, out _) == 0) return NothingOperated;
            int n = Sources(w, out _);
            for (int i = 0; i < n; i++)
                if (OperatedDevices.NetIdOf(w, _sources[i]) == deviceNetworkId) { _bound = deviceNetworkId; return null; }
            return $"device {deviceNetworkId} is not operated by this station's man (he carries / mans / sits at none such)";
        }

        public string? Control(StationAction action, double rel)
        {
            if (_world() is not { } w) return "no world";
            if (_body == 0 && Sources(w, out _) == 0) return NothingOperated;
            if (action.AimAt is { } who)
            {
                int id = IdOf(w, who);
                if (id == 0) return $"no unit '{who}' to aim at";
                _aimAt = id; _aimPoint = null;
            }
            else if (action.AimPoint is { } p) { _aimPoint = p; _aimAt = 0; }
            if (action.AimAt != null || action.AimPoint != null) _aimOffsetMm = action.AimOffsetMm ?? Vector2.Zero;   // ⭐ B-1 — an aim row resets the offset to the row's
            if (action.SwaySet) { _swayMil = action.SwayAmplitudeMil; _swayHz = action.SwayHz; _swaySeed = action.SwaySeed; }   // ⭐ B-1 — `sway: null` / amplitude 0 stops it
            if ((action.AimAt != null || action.AimPoint != null) && _bound != 0 && _handles.TryGetValue(_bound, out var aimed)) aimed.Owns = false;   // ⭐ CE-4777 — an aim gives the look back to the station
            if (action.HandlesSet)
            {
                var hb = BoundEntity(w);
                if (hb.IsNull) return "the view shows no device (do: view first): handles drive the device the view shows";
                if (action.Handles is not { } h) { if (_handles.TryGetValue(_bound, out var given)) given.Owns = false; }   // `handles: null` — the look goes back to the station
                else
                {
                    if (!_handles.TryGetValue(_bound, out var hs)) _handles[_bound] = hs = new HandlesState(new HandlesLookAdapter(() => _encoder.Clock()));   // ONE adapter per device, on first use
                    hs.Owns = true; hs.Traverse = h.Traverse; hs.Elevation = h.Elevation;
                    hs.Until = action.For > 0d ? rel + action.For : double.PositiveInfinity;
                }
            }
            if (action.Press.Count == 0 && action.Axes.Count == 0 && action.Hold.Count == 0 && action.Release.Count == 0) return null;
            var bound = BoundEntity(w);
            if (bound.IsNull) return "the view shows no device (do: view first): a press reaches only the device the view shows";
            if (action.Press.Count > 0)
            {
                var type = TypeOf(w, bound);
                foreach (var name in action.Press)
                {
                    // ⭐ D-146 — the one name → element lookup; ⭐ the press itself is the panel's (a button pressed, a switch stepped — DevicePanelClick.Press)
                    if (!DeviceInputEncoder.Encode(type, name, out var kind, out int index))
                        return type is null ? "the device has no TKB type (Gen.Device) naming its elements" : $"the device has no element '{name}' (its elements: {type.Names()})";
                    if (kind == DeviceElementKind.Axis) return $"'{name}' is an axis — it takes a value, not a press";
                    DevicePanelClick.Press(w, _encoder, bound, type, kind, index);
                }
            }
            // SD-S4c - HOLD: a button held DOWN (a trigger) until its `for` seconds pass or a RELEASE names it; the level crosses like a pad's held button (D-143)
            if (action.Hold.Count > 0 || action.Release.Count > 0)
            {
                var type = TypeOf(w, bound);
                foreach (var name in action.Hold.Concat(action.Release))
                {
                    if (!DeviceInputEncoder.Encode(type, name, out var kind, out int index) || kind != DeviceElementKind.Button) return $"hold / release: '{name}' is not a button of the device";
                    bool down = action.Hold.Contains(name);
                    _encoder.Hold(bound, index, down);
                    if (down) _heldBits |= (ushort)(1 << index); else _heldBits &= (ushort)~(1 << index);
                }
                if (action.Hold.Count > 0) _heldUntil = action.For > 0d ? rel + action.For : double.PositiveInfinity;
            }
            foreach (var (axis, value) in action.Axes) { _axes[axis] = value; _axesSet |= 1 << axis; }
            if (action.Axes.Count > 0) _axesUntil = action.For > 0d ? rel + action.For : double.PositiveInfinity;
            return null;
        }

        public void Frame(double rel)
        {
            if (_world() is not { } w) return;
            DeviceClock.Of(w).Advance(w, this);   // ⭐ R-3120 — a no-op unless nothing else advances this world's device clock (HTTP scripting, devices on another node)
            if (_handOver != null && _drivesBody)
            {
                _handOver.Step(double.IsNaN(_handRel) || rel <= _handRel ? 0f : (float)(rel - _handRel));   // ⭐ CE-13466
                _handRel = rel;
            }
            if (_body != 0 && _drivesBody) SendBody(w);   // ⭐ SD-S5e — the walk's frames (only on change; only with a body)
            int n = Sources(w, out var station);
            if (n == 0) return;
            if (rel + 1e-9 >= _axesUntil) { Array.Clear(_axes); _axesUntil = double.PositiveInfinity; }
            var bound = BoundEntity(w);
            if (_heldBits != 0 && rel + 1e-9 >= _heldUntil)   // SD-S4c - the `for` of a hold is over: let go
            {
                if (!bound.IsNull) for (int k = 0; k < 16; k++) if ((_heldBits & (1 << k)) != 0) _encoder.Hold(bound, k, false);
                _heldBits = 0; _heldUntil = double.PositiveInfinity;
            }
            if (!_bound.Equals(0L) && bound.IsNull) _bound = 0;   // dropped, taken, handed over: back to the eye (as the station does)
            float dt = double.IsNaN(_lastFrameRel) || rel <= _lastFrameRel ? 0f : (float)(rel - _lastFrameRel);   // the run frame's sim dt (0 on a paused frame)
            _lastFrameRel = rel;
            var look = LookFrom(w, bound.IsNull ? _sources[0] : bound, rel);
            for (int i = 0; i < n; i++)
            {
                // ⭐ CE-4777 — a device whose HANDLES adapter owns the look (IDevicePanelIo.OwnsLook, D-126) gets no world look from the station: the adapter's relative look is the device's
                if (!(_sources[i] == bound && _handles.TryGetValue(_bound, out var hs) && hs.Owns && hs.Adapter.OwnsLook))
                    _encoder.SetWorldLook(w, _sources[i], look);
                else _encoder.ReleaseLook(_sources[i]);   // not only unsent: DROPPED, or the heal re-sends the stale world look into the merge (see ReleaseLook)
                _encoder.SetViewed(_sources[i], _sources[i] == bound);
            }
            if (!bound.IsNull && _handles.TryGetValue(_bound, out var own) && own.Owns)
            {
                bool run = rel - dt + 1e-4 < own.Until;   // the frame interval that began before `for` ended still integrates
                own.Adapter.Handles(bound, run ? own.Traverse : 0f, run ? own.Elevation : 0f, dt);
                own.Adapter.Encoder.Flush(w, station, _sources.AsSpan(0, n));   // the adapter's own Replica-source encoder, flushed as the station flushes its own
            }
            if (dt > 0f) _liveDt = dt;
            if (!bound.IsNull)
            {
                float scale = HoldScale(rel, _axesUntil, _liveDt);   // ⭐ CE-3539 — the hold's last frame sends only what is left of its `for`
                for (int k = 0; k < DeviceAxes.Count; k++) if ((_axesSet & (1 << k)) != 0) _encoder.SetAxis(bound, k, _axes[k] * scale);
            }
            _encoder.Flush(w, station, _sources.AsSpan(0, n));
        }

        // ── helpers ──────────────────────────────────────────────────────────────────────────────

        private float _liveDt;   // ⭐ CE-3539 — the last LIVE frame's sim dt: the estimate of the frame a stick value set now is integrated over

        /// <summary>
        /// ⭐ CE-3539 (docs/DESIGN_Scenario_Regression.md §11.6) — an axis held `for` T seconds is integrated by the device over EXACTLY T of sim time, at any frame rate. A value set on a frame
        /// is integrated over the NEXT frame's dt, so a hold that ends inside the coming frame sends only the part of it that is left: the fraction (until − rel) / dt (the last live dt as
        /// the estimate). 📐 Measured: the split's windowed brain runs ~18 Hz (dt 50–70 ms), so whole frames made a 0.4 s slew away + 0.4 s slew back leave ±0.002 rad (1.2 m at 600 m —
        /// `dv-rws-point` missed its truck), where 60 Hz frames cancel exactly. A fraction above 0.999 is a whole frame (float noise on a hold that is a whole number of frames — the editor's
        /// 1/60 s holds are unchanged); 1 when there is no estimate yet or the hold has no end. One rule for the scripted station and the replica feeds.
        /// </summary>
        internal static float HoldScale(double rel, double until, float dt)
        {
            if (double.IsInfinity(until) || dt <= 0f) return 1f;
            double left = until - rel;
            if (left >= dt) return 1f;
            float f = (float)Math.Clamp(left / dt, 0d, 1d);
            return f > 0.999f ? 1f : f;
        }

        private int Sources(EntityRepository w, out StationId station)
        {
            station = default;
            var body = _body != 0 && w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_body, out var b) ? b : Entity.Null;
            // ⭐ §16 — the body's station, else this station's OWN id (the ONE rule, OperatedDevices.StationOf)
            if (OperatedDevices.StationOf(w, body, _ownStation?.Invoke()) is not { } s) return 0;
            station = s;
            return OperatedDevices.Of(w, station, _sources);
        }

        private Entity BoundEntity(EntityRepository w)
        {
            if (_bound == 0) return Entity.Null;
            int n = Sources(w, out _);
            for (int i = 0; i < n; i++) if (OperatedDevices.NetIdOf(w, _sources[i]) == _bound) return _sources[i];
            return Entity.Null;
        }

        /// <summary>The look from the device's world position at the aim (a unit's centre, or a point); the possessed man's heading when nothing is aimed.</summary>
        private Quaternion LookFrom(EntityRepository w, Entity device, double rel)
        {
            DevicePoses.TryWorld(w, device, out var from, out _);
            // ⭐ CE-8333 — a console that views through its weapon's SIGHT looks from where the trainee's camera is (the sight head, the point the muscle ranges from),
            //   never from the console box: the fire-control cabin's console sits 1 m below the roof gun, and that parallax laid every scripted line over the target
            if (Hrot.UI.Common.Map3D.FpsCameraDriver.WeaponSightPose(w, device, out var sightEye, out _)) from = sightEye;
            Vector3? to = _aimPoint;
            if (to is null && _aimAt != 0 && w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_aimAt, out var t)
                && w.IsAlive(t) && w.HasComponent<SimTransform>(t))
                to = w.GetComponentRO<SimTransform>(t).Position + new Vector3(0f, 0f, AimHeight);
            if (to is { } target && (target - from).LengthSquared() > 1e-6f)
            {
                var d = target - from;
                if (_aimOffsetMm != Vector2.Zero)   // ⭐ B-1 (B1-1) — an offset on the plane facing the shooter: x = his right, y = up as he sees it (world Z-up)
                {
                    var fwd = Vector3.Normalize(d);
                    var right = Vector3.Cross(fwd, Vector3.UnitZ);
                    right = right.LengthSquared() > 1e-12f ? Vector3.Normalize(right) : Vector3.UnitY;   // looking straight up / down: any right will do
                    var up = Vector3.Cross(right, fwd);
                    d += right * (_aimOffsetMm.X * 0.001f) + up * (_aimOffsetMm.Y * 0.001f);
                }
                float yaw = MathF.Atan2(d.Y, d.X), pitch = MathF.Atan2(d.Z, MathF.Sqrt(d.X * d.X + d.Y * d.Y));
                if (_swayMil > 0f)   // ⭐ B-1 (B1-2) — a pure function of the scenario's sim time: the same run gives the same rounds at every thread count
                {
                    var (sy, sp) = TestSway.Angles(rel, _swayMil, _swayHz, _swaySeed);
                    yaw += sy; pitch += sp;
                }
                return DeviceInputEncoder.Look(yaw, pitch);
            }
            if (w.HasSingletonManaged<NetworkEntityMap>() && w.GetSingletonManaged<NetworkEntityMap>()!.TryGetEntity(_body, out var body) && w.HasComponent<SimTransform>(body))
            {
                var f = Vector3.Transform(Vector3.UnitX, (Quaternion)w.GetComponentRO<SimTransform>(body).Rotation);
                return DeviceInputEncoder.Look(MathF.Atan2(f.Y, f.X), 0f);
            }
            return Quaternion.Identity;
        }

        private static int IdOf(EntityRepository w, string name)
        {
            foreach (var (id, n) in VerifyWorldNames.Named(w)) if (string.Equals(n, name, StringComparison.Ordinal)) return id;
            return 0;
        }

        /// <summary>The device's TKB type (its <c>DeviceInfo.DeviceType</c>) — what names its elements (D-142).</summary>
        public static DeviceDefDto? TypeOf(EntityRepository w, Entity device) => DeviceTypes.Of(w, device);   // ⭐ SD-S5v — the one lookup
    }

    /// <summary>
    /// ⭐⭐ S1e-2 (DESIGN_Simulated_Devices §5a, the <c>field</c> cue's <c>memory</c>) — a unit's <c>[UnitMemory]</c> struct read BY NAME as JSON, for the judge:
    /// the type is found once among the loaded assemblies (a value type carrying <see cref="UnitMemoryAttribute"/>), read with <see cref="UnitMemory.Get{T}"/>
    /// (a read creates nothing), and written field by field — an enum by name, an entity as the NAME of the unit it holds (null when none), a fixed string
    /// as its text, a nested struct as an object. ⚠ Reflection: a judge's read per sample, never the sim's hot path.
    /// </summary>
    public static class UnitMemoryJson
    {
        private static readonly Dictionary<string, Type?> s_types = new(StringComparer.Ordinal);
        private static readonly MethodInfo s_get = typeof(UnitMemory).GetMethod(nameof(UnitMemory.Get))!;

        /// <summary>The <c>[UnitMemory]</c> struct named <paramref name="name"/>, or null.</summary>
        public static Type? TypeOf(string name)
        {
            lock (s_types)
            {
                if (s_types.TryGetValue(name, out var known)) return known;
                Type? found = null;
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException ex) { types = Array.FindAll(ex.Types, t => t != null)!; }
                    foreach (var t in types)
                        if (t.IsValueType && t.Name == name && t.GetCustomAttribute<UnitMemoryAttribute>() != null) { found = t; break; }
                    if (found != null) break;
                }
                return s_types[name] = found;
            }
        }

        /// <summary>The struct on <paramref name="unit"/> as JSON, or null when the type is unknown.</summary>
        public static JsonObject? Read(EntityRepository w, Entity unit, string typeName)
        {
            if (TypeOf(typeName) is not { } t || unit.IsNull || !w.IsAlive(unit)) return null;
            object value = s_get.MakeGenericMethod(t).Invoke(null, new object[] { w, unit })!;
            return (JsonObject)ToJson(w, value)!;
        }

        private static JsonNode? NameOf(EntityRepository w, Entity ent)
            => !ent.IsNull && w.IsAlive(ent) && w.IsComponentTypeRegistered<EntityInfo>() && w.HasComponent<EntityInfo>(ent)
                ? JsonValue.Create(w.GetComponentRO<EntityInfo>(ent).Name.ToString()) : null;

        private static JsonNode? ToJson(EntityRepository w, object? v)
        {
            switch (v)
            {
                case null: return null;
                case Enum e: return JsonValue.Create(e.ToString());
                case Entity ent: return NameOf(w, ent);
                // ⭐ SD-S5b (R-184) — an authored reference reads as the entity it names, as a handle does: the TYPE drives every consumer
                case Fdp.Toolkit.Replication.EntityRef r: return NameOf(w, r.Resolve(w));
                case Fdp.Toolkit.Replication.EntityLink l: return NameOf(w, l.Ref.Resolve(w));
                case bool b: return JsonValue.Create(b);
                case byte or sbyte or short or ushort or int or uint or long or ulong or float or double:
                    return JsonValue.Create(Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture));
                case Fdp.Core.FixedString32 f32: return JsonValue.Create(f32.ToString());
                case Fdp.Core.FixedString64 f64: return JsonValue.Create(f64.ToString());
            }
            var type = v.GetType();
            if (!type.IsValueType || type.IsPrimitive) return JsonValue.Create(v.ToString());
            var o = new JsonObject();
            foreach (var f in type.GetFields(BindingFlags.Public | BindingFlags.Instance)) o[f.Name] = ToJson(w, f.GetValue(v));
            return o;
        }
    }

    /// <summary>
    /// ⭐⭐ S1e-2 (DESIGN_Simulated_Devices §5a, the <c>hud</c> cue) — a frame's primitives as a view BOUND to <paramref name="source"/> draws them
    /// (<see cref="HudScopes.Keep"/>, the one run reader): the texts it shows, and the size of the source's run (what the bound view keeps beyond what an
    /// unbound one does). The judge's read — never a drawer.
    /// </summary>
    public static class HudRuns
    {
        public static int Read(ReadOnlySpan<DebugPrimitive> frame, long source, List<string> texts, ref DebugPrimitive[] bound, ref DebugPrimitive[] unbound)
        {
            var kept = HudScopes.Keep(frame, source, ref bound);
            int plain = HudScopes.Unscoped(frame, ref unbound).Length;
            for (int i = 0; i < kept.Length; i++)
                if (kept[i].Shape == DebugPrimitiveShape.Text) texts.Add(kept[i].TextContent.ToString());
            return kept.Length - plain;
        }
    }
}

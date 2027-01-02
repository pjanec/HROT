using CycloneDDS.Runtime;
using Fdp.Toolkit.Traffic;
using Sim.LiveCity;
using Sim.Pedestrians.Lod;
using Sim.Replication;
using Sim.Replication.Dds;

namespace Hrot.Traffic;

/// <summary>What a node that SERVES traffic gives its sessions: who it is on the wire and where car ids come from.</summary>
/// <param name="NextNetworkId">⭐ N2 (R-4054) — the cluster's id allocator: a car's network id IS its SUMO vehicle id.</param>
/// <param name="Participant">⭐ N7 — the node's DDS participant; null (the networkless editor) ⇒ no DDS tee.</param>
/// <param name="Source">⭐ H8 — this node's key on SUMO's topics (its node id), so several traffic nodes never collide (R-4055).</param>
public sealed record TrafficServeOptions(Func<int> NextNetworkId, DdsParticipant? Participant, uint Source);

/// <summary>
/// ⭐ AQ93 EM-1/EM-5 (R-4045), §12 N2/N3/N7 (R-4054, R-4056) — one running SUMO: SumoSharp's <see cref="LiveCitySim"/> (its proven engine +
/// closed-loop car demand + DR-gated publisher + in-memory wire) over the terrain's net, stepped to a target cluster time OFF the main thread.
/// </summary>
/// <remarks>
/// <para>⭐ The network's rules, met in ONE place so the editor obeys them too (R-4053): every car's id is a network id from the cluster's
/// allocator (H5); SUMO's clock STARTS at the cluster time the session starts (H6), so every sample on every wire is stamped in cluster
/// time; the car types are the TKB's (H9, each carrying its TKB type on the spawn record, H7); and when the node has a participant the
/// same steps are TEED to SumoSharp's DDS sink keyed by this node (H8) while its own mirror reads the in-memory wire (N7).</para>
/// <para>⭐ AQ93 §15 K1/K2 — pedestrians walk when the demand asks for them (<see cref="TrafficDemand.TargetPedestrians"/>, 0 = off), each
/// named by the cluster's allocator as cars are (SumoSharp H14 <c>PedIdProvider</c>: a pedestrian's name IS its network id), their
/// lifecycle on the wire and teed to DDS beside the cars; <see cref="Convert"/> gives frightened ones up (K4/K5).</para>
/// <para>⭐ <see cref="LiveCitySim"/> in <see cref="PedNavMode.RouteGraph"/> mode (the whole net, R-4040), and
/// <see cref="LiveCitySim.SelfPumpVehicleBus"/> false so the main thread alone drains the in-memory wire.</para>
/// <para>⛔ <b>Threads.</b> <see cref="StepTo"/> runs on the stepping module's thread; <see cref="Source"/> is pumped and read on the main
/// thread. <see cref="Dispose"/> and <see cref="StepTo"/> share a gate.</para>
/// </remarks>
[Fdp.Core.ExternalState("wraps one running SUMO LiveCitySim engine")]
public sealed class TrafficSession : IDisposable
{
    /// <summary>The most SUMO steps one call catches up (a long hitch is not replayed in one go; the rest follows next tick).</summary>
    public const int MaxStepsPerCall = 40;

    private readonly LiveCitySim _sim;
    private readonly DdsReplicationSink? _dds;
    private readonly DdsPedReplicationSink? _ddsPeds;
    private readonly object _gate = new();
    private bool _disposed;

    /// <param name="types">⭐ T1 — the TKB's car types; empty ⇒ SumoSharp's single default type.</param>
    /// <param name="startTime">⭐ N3 — the cluster sim time SUMO's clock starts at.</param>
    public TrafficSession(TrafficSessionKey key, TrafficServeOptions options, IReadOnlyList<TrafficVehicleType> types, double startTime)
    {
        Key = key;
        var demand = key.Demand;
        bool peds = demand.TargetPedestrians > 0;
        var cfg = new LiveCityConfig
        {
            DatasetDir = key.Folder,
            NetPath = key.NetFile,
            NavMode = PedNavMode.RouteGraph,
            CarTargetConcurrent = Math.Max(0, demand.TargetCars),
            CarSpawnPerStep = demand.CarSpawnPerStep > 0 ? demand.CarSpawnPerStep : new LiveCityConfig().CarSpawnPerStep,   // ⭐ CE-2408
            CarRngSeed = 0x243F6A8885A308D3UL ^ demand.Seed,
            Dt = demand.StepSeconds > 0f ? demand.StepSeconds : TrafficDemand.Default.StepSeconds,
            PedPopulationCap = peds ? demand.TargetPedestrians : 0,
            PedSpawnRatePerSecond = peds ? PedSpawnRate(demand.TargetPedestrians) : 0.0,
            // ⭐ K2 (H14) — named by the cluster's allocator; float64 start times, because cluster time is large (N3)
            PedIdProvider = peds ? () => options.NextNetworkId().ToString(System.Globalization.CultureInfo.InvariantCulture) : null,
            PedWireFloat64StartTimes = true,
            StartTime = startTime,
            VehicleIdProvider = () => options.NextNetworkId().ToString(System.Globalization.CultureInfo.InvariantCulture),
            // ⭐ CE-4621 — a list with no positive weight is no mix (SumoSharp needs one): a TKB whose only mapped type is a zero-weight one (the motorcycle) keeps SUMO's default
            VehicleTypes = !types.Any(t => t.Weight > 0f) ? null : types.Select(t => new LiveCityVehicleType(
                t.TkbType.ToString(System.Globalization.CultureInfo.InvariantCulture), t.VClass, t.Length, t.Width, t.MaxSpeed, t.Weight,
                ExternalType: t.TkbType, Color: 0u)).ToList(),
        };
        _dds = options.Participant is { } p ? new DdsReplicationSink(p, options.Source) : null;
        _ddsPeds = peds && options.Participant is { } pp ? new DdsPedReplicationSink(pp, options.Source, float64StartTimes: true) : null;
        _sim = new LiveCitySim(cfg, recordVehSink: _dds, recordPedSink: _ddsPeds) { SelfPumpVehicleBus = false };
        if (!peds) _sim.SetPedDensity(0, 0.0);
        Pedestrians = new PedRemoteReconstructor(_sim.PedSource);
        StartTime = startTime;
        Volatile.Write(ref _time, startTime);
    }

    /// <summary>What this session was built from; a different key means a new session.</summary>
    public TrafficSessionKey Key { get; }

    /// <summary>The cluster time SUMO's clock started at.</summary>
    public double StartTime { get; }

    /// <summary>The car wire, in cluster time. ⛔ Main thread only: <see cref="IReplicationSource.Pump"/> and every read.</summary>
    public IReplicationSource Source => _sim.VehicleSource;

    /// <summary>⭐ AQ93 §15 K3 — the pedestrian wire, read back through SumoSharp's own reconstructor. ⛔ Main thread only:
    /// <see cref="PedRemoteReconstructor.Pump"/> and every read.</summary>
    public PedRemoteReconstructor Pedestrians { get; }

    /// <summary>SumoSharp's spawn rate for a population (its own scaling: 8/s per 160 walkers, never below 8/s).</summary>
    public static double PedSpawnRate(int population) => 8.0 * Math.Max(1.0, population / 160.0);

    /// <summary>Pedestrians given up so far (<see cref="Convert"/>), against <see cref="TrafficDemand.ConversionCap"/> (K6).</summary>
    public int Converted { get; private set; }

    /// <summary>Pedestrians the cap left in SUMO that were sent fleeing (<see cref="Convert"/>, AQ93 §8 P7's second half, CE-4027).</summary>
    public int Fled { get; private set; }

    /// <summary>How far from the incident a fleeing pedestrian runs, at least (SumoSharp H16 picks a walkable point beyond it).</summary>
    public const double FleeMinDistance = 80.0;

    /// <summary>A fleeing pedestrian runs at this multiple of his normal walking speed (H16: of his NORMAL speed, never compounded).</summary>
    public const double FleeSpeedFactor = 2.0;

    private readonly List<string> _near = new();

    /// <summary>⭐ AQ93 §15 K4/K5/K6 — removes from SUMO the pedestrians within <paramref name="incident"/>'s radius (H14 S1: each
    /// Despawn rides the wire at once, so every mirror drops it) while under the cap, and APPENDS what each was to
    /// <paramref name="into"/>. ⭐ Above the cap (§8 P7, CE-4027) the rest stay SUMO's and FLEE there (H16 <c>FleePedestrian</c>: a new
    /// running leg away from the incident, same id — on the wire only as a new leg and a promotion); one already fleeing is left on his
    /// way, so a burst of shots does not re-route him every shot. ⛔ Stepping thread, between steps.</summary>
    /// <returns>How many were given up.</returns>
    public int Convert(in TrafficIncident incident, List<TrafficConversion> into)
    {
        lock (_gate)
        {
            if (_disposed) return 0;
            int cap = Key.Demand.ConversionCap, n = 0;
            if (_sim.PedestriansWithin(incident.NetX, incident.NetY, incident.Radius, _near) == 0) return 0;
            foreach (var name in _near)
            {
                if (Converted < cap && _sim.RemovePedestrian(name, out var st))
                {
                    into.Add(new TrafficConversion(name, st.X, st.Y, st.Z, st.Heading, incident.At));
                    Converted++;
                    n++;
                }
                else if (Converted >= cap && !_sim.IsPedestrianFleeing(name)
                         && _sim.FleePedestrian(name, incident.NetX, incident.NetY, FleeMinDistance, FleeSpeedFactor))
                    Fled++;
            }
            return n;
        }
    }

    /// <summary>⭐ AQ93 §15 K7 — gives up the agent <paramref name="hit"/> names (a hit man is never capped: he is hurt, and counts toward
    /// <see cref="Converted"/>) and APPENDS what he was — a pedestrian (H14 <c>RemovePedestrian</c>) or a car (H15 <c>RemoveVehicle</c>,
    /// its centre and TKB type). ⛔ Stepping thread, between steps.</summary>
    /// <returns>True when he was given up.</returns>
    public bool ConvertHit(in TrafficHit hit, List<TrafficConversion> into)
    {
        lock (_gate)
        {
            if (_disposed) return false;
            if (hit.IsVehicle)
            {
                if (!_sim.RemoveVehicle(hit.Name, out var car)) return false;
                into.Add(new TrafficConversion(hit.Name, car.X, car.Y, car.Z, car.Heading, hit.FrightFrom, IsVehicle: true, ExternalType: car.ExternalType));
                return true;
            }
            if (!_sim.RemovePedestrian(hit.Name, out var st)) return false;
            into.Add(new TrafficConversion(hit.Name, st.X, st.Y, st.Z, st.Heading, hit.FrightFrom));
            Converted++;
            return true;
        }
    }

    /// <summary>The net's lane shapes, for dead reckoning on the receiving side.</summary>
    public Sim.Core.NetworkLaneSource Lanes => _sim.LocalLanes;

    /// <summary>SUMO's own clock — cluster sim time (N3).</summary>
    public double Time => Volatile.Read(ref _time);
    private double _time;

    /// <summary>SUMO's step length (seconds).</summary>
    public double StepSeconds => _sim.Dt;

    /// <summary>⭐ AQ93 §13 — our bodies for SUMO's next step (stepping thread, between steps).</summary>
    /// <param name="handed">⭐ <c>CE-13444</c> — our vehicles handed to SUMO, where they stand. One whose drive SUMO has ENDED (its shadow arrived or was taken out) or REFUSED is a body like any other until it is handed over
    /// again. 📐 <c>lc-showcase-taxi</c>: a taxi stood at the lights a minute after its drive ended, nobody told SUMO, and another taxi drove into it.</param>
    public void SetBodies(TrafficBody[] bodies, TrafficBody[]? handed = null) { _bodies = bodies ?? Array.Empty<TrafficBody>(); _handed = handed ?? Array.Empty<TrafficBody>(); }
    private TrafficBody[] _handed = Array.Empty<TrafficBody>();
    private TrafficBody[] _bodies = Array.Empty<TrafficBody>();

    /// <summary>The bodies SUMO was last told about.</summary>
    public IReadOnlyList<TrafficBody> Bodies => _bodies;

    /// <summary>What SUMO made of our bodies (SumoSharp H12): lane obstacles and crowd discs. Null until bodies were first told.</summary>
    public Sim.Core.Bridge.ExternalBodyFeed? Feed => _sim.ExternalBodies;

    /// <summary>
    /// ⭐ T-7b (CE-4423, docs/DESIGN_Terrain_Authoring.md §18k) — the SUMO edges that are CLOSED (a fallen bridge's), as of this frame. Told to SUMO at once (stepping thread, between steps): an edge newly in the set is closed
    /// (<c>Engine.CloseEdge</c> — every car whose route crosses it is re-routed), one no longer in it re-opened. The same array again changes nothing.
    /// </summary>
    public void SetClosedEdges(string[] edges)
    {
        edges ??= Array.Empty<string>();
        lock (_gate)
        {
            if (_disposed || ReferenceEquals(edges, _closedTold)) return;
            _closedTold = edges;
            foreach (var old in _closed.ToArray()) if (Array.IndexOf(edges, old) < 0) { _sim.OpenEdge(old); _closed.Remove(old); }
            foreach (var e in edges) if (_closed.Add(e)) Rerouted += _sim.CloseEdge(e);
        }
    }
    private string[]? _closedTold;
    private readonly HashSet<string> _closed = new(StringComparer.Ordinal);

    /// <summary>The edges SUMO is told are closed.</summary>
    public IReadOnlyCollection<string> ClosedEdges => _closed;

    /// <summary>How many cars the closures re-routed (rails / diagnostics).</summary>
    public int Rerouted { get; private set; }

    /// <summary>⭐ AQ93 §14 G3 — the vehicles handed to SUMO, for the next step (stepping thread).</summary>
    public void SetHandovers(TrafficHandover[] handovers) => _handovers = handovers ?? Array.Empty<TrafficHandover>();
    private TrafficHandover[] _handovers = Array.Empty<TrafficHandover>();
    private TrafficHandover[]? _appliedHandovers;

    // id → the intent its shadow serves; a shadow that ARRIVED stays here (not respawned) until the intent changes.
    private readonly Dictionary<int, uint> _shadows = new();
    private readonly Dictionary<int, double> _refused = new();   // id → when SUMO last refused it (retried after RetrySeconds)
    private readonly HashSet<int> _wanted = new();
    private readonly List<int> _drop = new();

    /// <summary>A refused hand-over (no lane near the vehicle, no route) is retried after this long, in SUMO time.</summary>
    public const double RetrySeconds = 2.0;

    /// <summary>The shadows SUMO is driving now (or has just arrived), by network id — rails and diagnostics.</summary>
    public IReadOnlyCollection<int> Shadows => _shadows.Keys;

    // ⭐ SumoSharp H13 (f252ddc): SpawnExternalVehicle routes "hrot:<id>" from the vehicle's lane to the destination's lane offset;
    //   DespawnExternalVehicle takes it back. Ownership never moves — the body's owner follows the shadow (TrafficShadowFollowSystem).
    private readonly Dictionary<int, double> _capped = new();
    // ⭐ CE-13445 Q1 — the cars switched to PLAIN SUMO vehicles (spawned once) and the ids SUMO took, for the ECS side (TrafficSwitchSystem) to end ours.
    private readonly HashSet<int> _plain = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<int> _switched = new();

    /// <summary>⭐ CE-13445 Q1 — the next id SUMO took as a plain vehicle since the last call (any thread).</summary>
    public bool TryTakeSwitched(out int networkId) => _switched.TryDequeue(out networkId);
    /// <summary>⭐ CE-13446 B-1 — SUMO's background car target (−1 = the demand's own); applied between steps, only when it changes.</summary>
    public void SetCarTarget(int target) => Volatile.Write(ref _wantTarget, target);
    private int _wantTarget = -1, _appliedTarget = -1;

    /// <summary>⭐ CE-13445 Q3 — car <paramref name="networkId"/> left SUMO and is ours again: a later switch of it spawns afresh (any thread; applied between steps).</summary>
    public void ForgetSwitched(int networkId) => _forget.Enqueue(networkId);
    private readonly System.Collections.Concurrent.ConcurrentQueue<int> _forget = new();
    private Sim.Ingest.NetworkRouter? _router;

    private void ApplyHandovers()
    {
        while (_forget.TryDequeue(out int gone)) _plain.Remove(gone);   // ⭐ CE-13445 Q3
        int target = Volatile.Read(ref _wantTarget);
        if (target >= 0 && target != _appliedTarget) { _sim.SetCarDensity(target); _appliedTarget = target; }   // ⭐ CE-13446 B-1 — the hour's background target
        var want = _handovers;
        if (ReferenceEquals(want, _appliedHandovers) && _refused.Count == 0) return;
        _appliedHandovers = want;
        _wanted.Clear();
        foreach (var h in want)
        {
            if (h.Plain)   // ⭐ CE-13445 Q1 — the switch: a PLAIN vehicle under the car's own id (the mirror reads the name back as the id), spawned ONCE; never a shadow, never taken back here
            {
                if (_plain.Contains(h.NetworkId) || _refused.TryGetValue(h.NetworkId, out var when) && _sim.Time - when < RetrySeconds) continue;
                string name = h.NetworkId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                bool took = h.VType is { } vt && _sim.SpawnExternalVehicle(name, h.X, h.Y, h.Heading, h.Speed, h.DestX, h.DestY, vt, false)
                            || _sim.SpawnExternalVehicle(name, h.X, h.Y, h.Heading, h.Speed, h.DestX, h.DestY, null, false);
                if (took) { _plain.Add(h.NetworkId); _refused.Remove(h.NetworkId); _switched.Enqueue(h.NetworkId); }
                else _refused[h.NetworkId] = _sim.Time;
                Fdp.Core.Logging.FdpLog<TrafficSession>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"[Traffic] switch: vehicle {h.NetworkId} {(took ? "is now SUMO's" : "refused by SUMO")} at ({h.X:0.0}, {h.Y:0.0}) to ({h.DestX:0.0}, {h.DestY:0.0})"));
                continue;
            }
            _wanted.Add(h.NetworkId);
            if (_shadows.TryGetValue(h.NetworkId, out var intent) && intent == h.IntentId) continue;   // driving, or arrived for this intent
            if (_shadows.ContainsKey(h.NetworkId))
            {
                // ⭐ CE-15058 — a NEW Traffic intent: the SAME SUMO car gets the new destination. 📐 tx-cruise: taken out and spawned anew it was gone for a step, the taxi waiting for it at the
                //   junction pulled out, and they touched; our body stood for half a second and hopped 5 m. Taken out only where SUMO cannot re-aim it (inside a junction, arrived) or its priority or type changed.
                if (_kinds.TryGetValue(h.NetworkId, out var kind) && kind == (h.Priority, h.VType))
                {
                    var (toX, toY) = WhereTo(h);
                    if (_sim.RetargetExternalVehicle(TrafficShadowFollowSystem.ShadowIdOf(h.NetworkId), h.X, h.Y, SameCarMetres, toX, toY))
                    {
                        _shadows[h.NetworkId] = h.IntentId;
                        _refused.Remove(h.NetworkId);
                        Fdp.Core.Logging.FdpLog<TrafficSession>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                            $"[Traffic] SUMO re-aims vehicle {h.NetworkId} at ({h.X:0.0}, {h.Y:0.0}) to ({h.DestX:0.0}, {h.DestY:0.0})"));
                        continue;
                    }
                }
                _sim.DespawnExternalVehicle(TrafficShadowFollowSystem.ShadowIdOf(h.NetworkId));
                _shadows.Remove(h.NetworkId);
            }
            if (_refused.TryGetValue(h.NetworkId, out var at) && _sim.Time - at < RetrySeconds) continue;
            string id = TrafficShadowFollowSystem.ShadowIdOf(h.NetworkId);
            // ⭐ CE-9000 (C-2) — a PRIORITY handover (a convoy's escort, beacon and siren on) spawns the type's priority twin (SumoSharp H17,
            //   `eb88338`): a blue light, red ignored at the front, approaching junction foes ignored; a queue at a red still holds it until green
            var (destX, destY) = WhereTo(h);
            bool ok = h.VType is { } t && _sim.SpawnExternalVehicle(id, h.X, h.Y, h.Heading, h.Speed, destX, destY, t, h.Priority)
                      || _sim.SpawnExternalVehicle(id, h.X, h.Y, h.Heading, h.Speed, destX, destY, null, h.Priority);   // an unmapped type: SUMO's default car
            if (ok)
            {
                Fdp.Core.Logging.FdpLog<TrafficSession>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,   // ⭐ CE-11072 — every hand-over SUMO takes (cold: once per spawn)
                    $"[Traffic] SUMO took vehicle {h.NetworkId} at ({h.X:0.0}, {h.Y:0.0}) to ({h.DestX:0.0}, {h.DestY:0.0}){(_refused.ContainsKey(h.NetworkId) ? " after refusing it" : "")}"));
                _shadows[h.NetworkId] = h.IntentId; _kinds[h.NetworkId] = (h.Priority, h.VType); _refused.Remove(h.NetworkId); _capped.Remove(h.NetworkId);
            }
            else
            {
                if (!_refused.ContainsKey(h.NetworkId))   // ⭐ CE-11072 — the FIRST refusal of a hand-over is logged (a retry every RetrySeconds is not)
                    Fdp.Core.Logging.FdpLog<TrafficSession>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                        $"[Traffic] SUMO refused to take vehicle {h.NetworkId} at ({h.X:0.0}, {h.Y:0.0}) to ({h.DestX:0.0}, {h.DestY:0.0}) — no lane near it or no open route; retried every {RetrySeconds} s"));
                _refused[h.NetworkId] = _sim.Time;
            }
        }
        // ⭐ CE-9000 (C-6) — a convoy's escort slows while its column is stretched: its shadow's top speed is capped (H17 SetExternalVehicleMaxSpeed);
        //   null restores what it had. Told only when the cap changed.
        foreach (var h in want)
        {
            if (!_shadows.ContainsKey(h.NetworkId)) continue;
            bool had = _capped.TryGetValue(h.NetworkId, out var told);
            if (h.MaxSpeed is double cap ? had && Math.Abs(told - cap) < 0.05 : !had) continue;
            if (_sim.SetExternalVehicleMaxSpeed(TrafficShadowFollowSystem.ShadowIdOf(h.NetworkId), h.MaxSpeed))
            {
                if (h.MaxSpeed is double c) _capped[h.NetworkId] = c; else _capped.Remove(h.NetworkId);
            }
        }
        _drop.Clear();
        foreach (var id in _shadows.Keys) if (!_wanted.Contains(id)) _drop.Add(id);
        foreach (var id in _refused.Keys) if (!_wanted.Contains(id)) _drop.Add(id);
        foreach (var id in _drop)
        {
            if (_shadows.Remove(id)) _sim.DespawnExternalVehicle(TrafficShadowFollowSystem.ShadowIdOf(id));   // the intent changed: take it back
            _refused.Remove(id);
            _capped.Remove(id);
            _kinds.Remove(id);
        }
    }

    /// <summary>⭐ CE-15058 — our body follows its SUMO car up to two steps behind (≤ 14 m): farther apart, it was moved and starts from where it is.</summary>
    public const double SameCarMetres = 20.0;

    private readonly Dictionary<int, (bool Priority, string? VType)> _kinds = new();   // what each shadow was spawned as

    /// <summary>⭐ CE-13444 — a place in the middle of the street is reached on the quicker side; a priority vehicle goes to the very place.</summary>
    private (double X, double Y) WhereTo(TrafficHandover h)
        => h.Priority ? (h.DestX, h.DestY)
         : StreetSide.Quicker(_sim.Network, _router ??= new Sim.Ingest.NetworkRouter(_sim.Network), h.X, h.Y, h.Heading, h.DestX, h.DestY);

    /// <summary>The bodies, and the handed-over vehicles SUMO does not drive now and will not take over in this step.</summary>
    private TrafficBody[] WithTheStanding(TrafficBody[] bodies)
    {
        _standing.Clear();
        foreach (var b in _handed)
        {
            uint? intent = null;
            foreach (var h in _handovers) if (h.NetworkId == b.NetworkId) { intent = h.IntentId; break; }
            bool ended = intent is { } i && _shadows.TryGetValue(b.NetworkId, out var had) && had == i && !_sim.IsExternalVehicleLive(TrafficShadowFollowSystem.ShadowIdOf(b.NetworkId));
            bool refused = _refused.TryGetValue(b.NetworkId, out var at) && _sim.Time - at < RetrySeconds;
            if (ended || refused) _standing.Add(b);
        }
        if (_standing.Count == 0) return bodies;
        var all = new TrafficBody[bodies.Length + _standing.Count];
        bodies.CopyTo(all, 0);
        _standing.CopyTo(all, bodies.Length);
        return all;
    }
    private readonly List<TrafficBody> _standing = new();

    private TrafficBody[]? _applied;
    private Sim.Core.Bridge.ExternalBody[] _external = Array.Empty<Sim.Core.Bridge.ExternalBody>();

    // ⭐ SumoSharp H12 (f91c0f4): a vehicle becomes a moving obstacle on every vehicle lane its footprint overlaps, anything else a
    //   crowd disc that cars brake for. Told only when the snapshot changed (the main thread writes a new array each frame).
    private void ApplyBodies()
    {
        var bodies = _bodies;
        if (_handed.Length == 0 && ReferenceEquals(bodies, _applied)) return;
        _applied = bodies;
        if (_handed.Length > 0) bodies = WithTheStanding(bodies);
        if (_external.Length != bodies.Length) _external = new Sim.Core.Bridge.ExternalBody[bodies.Length];
        for (int i = 0; i < bodies.Length; i++)
        {
            var b = bodies[i];
            _external[i] = new Sim.Core.Bridge.ExternalBody(b.NetworkId,
                b.Kind == TrafficBodyKind.Vehicle ? Sim.Core.Bridge.ExternalBodyKind.Vehicle : Sim.Core.Bridge.ExternalBodyKind.Person,
                b.X, b.Y, b.Vx, b.Vy, b.Length, b.Width);
        }
        _sim.SetExternalBodies(_external);
        // ⭐ CE-4025 — what SUMO MADE of our bodies, logged when it changes: lane obstacles (vehicles on a lane) and crowd discs
        if (_sim.ExternalBodies is { } feed && (feed.ObstacleCount != _obstacles || feed.DiscCount != _discs))
        {
            _obstacles = feed.ObstacleCount; _discs = feed.DiscCount;
            Fdp.Core.Logging.FdpLog<TrafficSession>.Info("[Traffic] SUMO holds {0} lane obstacles and {1} crowd discs from {2} of our bodies",
                _obstacles, _discs, bodies.Length);
        }
    }
    private int _obstacles = -1, _discs = -1;

    /// <summary>Steps SUMO until its clock reaches <paramref name="clusterTime"/> (at most <see cref="MaxStepsPerCall"/> steps). A target
    /// that does not move — the cluster paused — steps nothing.</summary>
    /// <returns>The steps taken.</returns>
    public int StepTo(double clusterTime)
    {
        lock (_gate)
        {
            if (_disposed) return 0;
            int steps = 0;
            while (steps < MaxStepsPerCall && _sim.Time + _sim.Dt <= clusterTime + 1e-9)
            {
                if (steps == 0) { ApplyBodies(); ApplyHandovers(); }   // ⭐ AQ93 §13/§14 — before SUMO moves its cars
                _sim.Step();
                steps++;
            }
            Volatile.Write(ref _time, _sim.Time);
            return steps;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _sim.Dispose();
            _dds?.Dispose();
            _ddsPeds?.Dispose();
        }
    }
}

/// <summary>What a <see cref="TrafficSession"/> is built from: the terrain's net (path + content hash), the scenario's demand, and a
/// generation that a rewind bumps (SUMO cannot run backwards, so a clock that jumps back restarts it).</summary>
public sealed record TrafficSessionKey(string NetFile, string Folder, string NetHash, TrafficDemand Demand, int Generation);

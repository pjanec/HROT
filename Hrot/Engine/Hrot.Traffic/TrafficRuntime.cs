using Fdp.Toolkit.Traffic;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ AQ93 EM-5 (R-4045) — the hand-off between the MAIN thread (which decides what SUMO should run and how far) and the STEPPING
/// thread (which builds and steps it). One per node that SERVES traffic.
/// </summary>
/// <remarks>
/// ⭐ <b>The one invariant that makes it safe:</b> only the main thread writes the REQUEST; the stepping thread disposes a session
/// only when its key no longer equals the request, and the main thread only touches a session whose key equals it. So no session
/// is ever pumped after it was disposed. The car wire between them is SumoSharp's thread-safe queue.
/// </remarks>
[Fdp.Core.ExternalState("owns the SUMO (LiveCitySim) session and stepping thread")]
public sealed class TrafficRuntime : IDisposable
{
    private readonly TrafficServeOptions _options;
    private TrafficSessionKey? _requested;
    private IReadOnlyList<TrafficVehicleType> _types = Array.Empty<TrafficVehicleType>();
    private TrafficSession? _session;
    private TrafficSessionKey? _targetKey;
    private double _target;
    private TrafficSessionKey? _failed;
    private readonly object _targetGate = new();

    private readonly TrafficIdReservoir _ids;

    public TrafficRuntime(TrafficServeOptions options)
    {
        if (options is null) throw new ArgumentNullException(nameof(options));
        _ids = new TrafficIdReservoir(options.NextNetworkId);
        _options = options with { NextNetworkId = _ids.Take };   // the stepping thread never calls the allocator itself (N2)
    }

    /// <summary>Ids ready for SUMO's next cars (diagnostics and rails).</summary>
    public int IdsReady => _ids.Count;

    /// <summary>The session the stepping thread built last (may lag the request by a tick or two).</summary>
    public TrafficSession? Session => Volatile.Read(ref _session);

    /// <summary>The session the main thread asked for; null ⇒ no SUMO at all.</summary>
    public TrafficSessionKey? Requested => Volatile.Read(ref _requested);

    /// <summary>SUMO steps taken so far, for diagnostics and rails.</summary>
    public long StepsTaken => Interlocked.Read(ref _steps);
    private long _steps;

    // ── main thread ────────────────────────────────────────────────────────────────────────────

    /// <summary>Asks for <paramref name="key"/> (null stops SUMO), its cars drawn from <paramref name="types"/> (T1, read from the TKB on
    /// the main thread). ⛔ Main thread only.</summary>
    public void Request(TrafficSessionKey? key, IReadOnlyList<TrafficVehicleType>? types = null)
    {
        if (Equals(Volatile.Read(ref _requested), key)) return;
        Volatile.Write(ref _types, types ?? Array.Empty<TrafficVehicleType>());
        Volatile.Write(ref _requested, key);
    }

    /// <summary>The session for the current request, once the stepping thread has built it. ⛔ Main thread only.</summary>
    public TrafficSession? Current
    {
        get
        {
            var s = Volatile.Read(ref _session);
            var want = Volatile.Read(ref _requested);
            return s is not null && want is not null && Equals(s.Key, want) ? s : null;
        }
    }

    /// <summary>Allocates network ids ahead of SUMO, enough for <paramref name="targetCars"/> to depart at once (a new session's first
    /// catch-up). ⛔ Main thread only: it is the one caller of the cluster's allocator.</summary>
    public void TopUpIds(int targetCars) => _ids.TopUp(Math.Max(0, targetCars) + IdHeadroom);

    /// <summary>Ids kept beyond the target car count.</summary>
    public const int IdHeadroom = 64;

    /// <summary>⭐ AQ93 §13 F4 — our bodies, as of this frame (net coordinates); the stepping thread tells SUMO before its next step.
    /// One volatile write of an array nobody mutates afterwards. ⛔ Main thread only.</summary>
    /// <param name="handed">⭐ CE-13444 — our vehicles handed to SUMO, where they stand: <see cref="TrafficSession.SetBodies"/>.</param>
    public void SetBodies(TrafficBody[] bodies, TrafficBody[]? handed = null)
    {
        Volatile.Write(ref _handed, handed ?? Array.Empty<TrafficBody>());
        Volatile.Write(ref _bodies, bodies ?? Array.Empty<TrafficBody>());
    }
    private TrafficBody[] _handed = Array.Empty<TrafficBody>();

    /// <summary>The bodies the stepping thread will hand SUMO next (rails, diagnostics).</summary>
    public IReadOnlyList<TrafficBody> Bodies => Volatile.Read(ref _bodies);
    private TrafficBody[] _bodies = Array.Empty<TrafficBody>();

    /// <summary>⭐ AQ93 §14 G3 — our vehicles handed to SUMO, as of this frame; the stepping thread spawns and despawns their shadows.
    /// ⛔ Main thread only.</summary>
    public void SetHandovers(TrafficHandover[] handovers) => Volatile.Write(ref _handovers, handovers ?? Array.Empty<TrafficHandover>());
    private TrafficHandover[] _handovers = Array.Empty<TrafficHandover>();

    /// <summary>⭐ CE-13446 B-1 — SUMO's background car target for now (the demand × the hour's weight, minus the household cars on the road); −1 = leave the demand's own.</summary>
    public void SetCarTarget(int target) => Volatile.Write(ref _carTarget, target);
    private int _carTarget = -1;

    /// <summary>⭐ T-7b (CE-4423) — the SUMO edges closed as of this frame (a fallen bridge's); the stepping thread tells the session. One volatile write of an array nobody mutates afterwards. ⛔ Main thread only.</summary>
    public void SetClosedEdges(string[] edges) => Volatile.Write(ref _closedEdges, edges ?? Array.Empty<string>());

    /// <summary>The edges the stepping thread will tell SUMO are closed (rails, diagnostics).</summary>
    public IReadOnlyList<string> ClosedEdges => Volatile.Read(ref _closedEdges);
    private string[] _closedEdges = Array.Empty<string>();

    private readonly System.Collections.Concurrent.ConcurrentQueue<TrafficIncident> _incidents = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<TrafficConversion> _converted = new();
    private readonly List<TrafficConversion> _convertScratch = new();

    /// <summary>⭐ AQ93 §15 K4 — a shot or blast for the stepping thread, which gives up the pedestrians it frightens. ⛔ Main thread.</summary>
    public void ReportIncident(in TrafficIncident incident) => _incidents.Enqueue(incident);

    /// <summary>⭐ AQ93 §15 K7 — one of SUMO's agents was hit: the stepping thread gives it up. ⛔ Main thread.</summary>
    public void ReportHit(in TrafficHit hit) => _hits.Enqueue(hit);
    private readonly System.Collections.Concurrent.ConcurrentQueue<TrafficHit> _hits = new();

    /// <summary>⭐ AQ93 §15 K5 — the pedestrians SUMO gave up since the last call, APPENDED to <paramref name="into"/>. ⛔ Main thread.</summary>
    public void TakeConversions(List<TrafficConversion> into)
    {
        while (_converted.TryDequeue(out var c)) into.Add(c);
    }

    /// <summary>How far SUMO may run (cluster sim time); also the time a NEW session starts at (N3). ⛔ Main thread only.</summary>
    public void SetTarget(TrafficSessionKey key, double clusterTime)
    {
        lock (_targetGate) { _targetKey = key; _target = clusterTime; }
    }

    // ── stepping thread ────────────────────────────────────────────────────────────────────────

    /// <summary>One stepping tick: (re)build the requested session if needed, then step it to its target.</summary>
    public void SteppingTick()
    {
        var want = Volatile.Read(ref _requested);
        var have = Volatile.Read(ref _session);
        if (have is not null && !Equals(have.Key, want))
        {
            Volatile.Write(ref _session, null);
            have.Dispose();
            have = null;
        }
        if (want is null) return;

        double target;
        bool targeted;
        lock (_targetGate) { targeted = Equals(_targetKey, want); target = _target; }
        if (!targeted) return;   // the main thread has not said WHEN yet: a session must start at the cluster time (N3)

        if (have is null)
        {
            if (Equals(_failed, want)) return;   // a net SUMO could not load is not retried every tick
            try
            {
                have = new TrafficSession(want, _options, Volatile.Read(ref _types), target);
                Volatile.Write(ref _session, have);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or ArgumentException
                                          or System.Xml.XmlException or UnauthorizedAccessException)
            {
                _failed = want;
                Fdp.Core.Logging.FdpLog<TrafficRuntime>.Warn("[Traffic] SUMO could not start on '{0}': {1}", want.NetFile, ex.Message);
                return;
            }
        }
        have.SetBodies(Volatile.Read(ref _bodies), Volatile.Read(ref _handed));
        have.SetHandovers(Volatile.Read(ref _handovers));
        have.SetCarTarget(Volatile.Read(ref _carTarget));   // ⭐ CE-13446 B-1 — the hour's background target (−1 = the demand's own)
        have.SetClosedEdges(Volatile.Read(ref _closedEdges));   // ⭐ T-7b — a session built after a closure (a rewind, a reload) starts with it
        while (_incidents.TryDequeue(out var incident))   // ⭐ §15 K4/K5 — between steps, so even a paused cluster converts
        {
            _convertScratch.Clear();
            have.Convert(incident, _convertScratch);
            foreach (var c in _convertScratch) _converted.Enqueue(c);
        }
        while (_hits.TryDequeue(out var hit))
        {
            _convertScratch.Clear();
            have.ConvertHit(hit, _convertScratch);
            foreach (var c in _convertScratch) _converted.Enqueue(c);
        }
        Interlocked.Add(ref _steps, have.StepTo(target));
    }

    public void Dispose()
    {
        Volatile.Write(ref _requested, null);
        Interlocked.Exchange(ref _session, null)?.Dispose();
    }
}

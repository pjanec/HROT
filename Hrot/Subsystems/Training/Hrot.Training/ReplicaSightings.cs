namespace Hrot.Training;

/// <summary>
/// ⭐ CE-4730 (stations §23 RS-3, E-28) — the seam the service asks whether a station's tracker has HEARD a physical replica: a host that has a sighting source
/// passes it to <see cref="TrainingService"/> (the editor's verify run, the real replica adapter when built); with none, a non-virtual replica is not seen.
/// </summary>
public interface IReplicaSighting
{
    /// <summary>True when replica <paramref name="replicaId"/> was heard by <paramref name="station"/>'s side within the signal window.</summary>
    bool Seen(string station, string replicaId);
}

/// <summary>
/// ⭐ CE-4730 (stations §23 RS-2) — the station side's record of when each replica was last heard, keyed by replica id (a device need not exist yet, which is
/// why the device's own input merge cannot answer at check-in). <see cref="Heard"/> is fed by every replica input source (the fake replica today); a replica is
/// <see cref="Seen"/> when heard within <c>window</c> seconds of <c>now</c> — the window is <c>DeviceInputMerge.SignalSeconds</c> (passed by the host, which
/// owns the Fdp reference) and <c>now</c> is the device clock the replica feeds run on (<c>DeviceClock</c>), so a verify run is reproducible. Thread-safe.
/// </summary>
public sealed class ReplicaSightings : IReplicaSighting
{
    private readonly object _gate = new();
    private readonly Dictionary<string, double> _heardAt = new(StringComparer.Ordinal);
    private readonly Func<double> _now;
    private readonly double _window;

    public ReplicaSightings(Func<double> now, double windowSeconds)
    {
        _now = now ?? throw new ArgumentNullException(nameof(now));
        _window = windowSeconds;
    }

    /// <summary>A frame from <paramref name="replicaId"/> arrived at <paramref name="now"/> (the device clock, s).</summary>
    public void Heard(string replicaId, double now) { lock (_gate) _heardAt[replicaId] = now; }

    /// <summary>Was <paramref name="replicaId"/> heard within the window before <paramref name="now"/>?</summary>
    public bool Seen(string replicaId, double now)
    {
        lock (_gate) return _heardAt.TryGetValue(replicaId, out double at) && now - at <= _window;
    }

    /// <inheritdoc/>
    public bool Seen(string station, string replicaId) => Seen(replicaId, _now());
}

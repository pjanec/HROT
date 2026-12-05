namespace Hrot.Training.Hosting;

/// <summary>
/// The service's clock in a host (CE-4722, D-3): the system UTC plus an offset, so a test or an operator can move the service's NOW (past a lockout, an
/// abandon window, a cool-down) without touching the simulation's time. Live: it keeps running after a move. ⭐ CE-4723 (TG-5): a verify run's clock is
/// <see cref="Freeze">FROZEN</see> — it stands still until a scenario's <c>clock</c> row moves it, so expect values are stable.
/// </summary>
public sealed class AdjustableTrainingClock : ITrainingClock
{
    private long _offsetTicks;
    private long _frozenTicks;   // 0 = live

    public DateTime UtcNow => _frozenTicks != 0 ? new DateTime(Interlocked.Read(ref _frozenTicks), DateTimeKind.Utc) : DateTime.UtcNow.AddTicks(Interlocked.Read(ref _offsetTicks));

    public bool IsFrozen => Interlocked.Read(ref _frozenTicks) != 0;

    /// <summary>How far <see cref="UtcNow"/> is from the system's now.</summary>
    public TimeSpan Offset => UtcNow - DateTime.UtcNow;

    /// <summary>Makes <see cref="UtcNow"/> read <paramref name="utc"/> now (and run on from there, unless frozen).</summary>
    public void Set(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("A training time must be UTC.", nameof(utc));
        if (IsFrozen) Interlocked.Exchange(ref _frozenTicks, utc.Ticks);
        else Interlocked.Exchange(ref _offsetTicks, (utc - DateTime.UtcNow).Ticks);
    }

    public void Add(TimeSpan by)
    {
        if (IsFrozen) Interlocked.Add(ref _frozenTicks, by.Ticks);
        else Interlocked.Add(ref _offsetTicks, by.Ticks);
    }

    /// <summary>Stands the clock still at <paramref name="utc"/>; <see cref="Set"/> and <see cref="Add"/> then move it, nothing else does.</summary>
    public void Freeze(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("A training time must be UTC.", nameof(utc));
        Interlocked.Exchange(ref _frozenTicks, utc.Ticks);
    }
}

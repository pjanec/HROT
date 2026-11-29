namespace Hrot.Training.Hosting;

/// <summary>
/// The service's clock in a host (CE-4722, D-3): the system UTC plus an offset, so a test or an operator can move the service's NOW (past a lockout, an
/// abandon window, a cool-down) without touching the simulation's time. It keeps running after a move.
/// </summary>
public sealed class AdjustableTrainingClock : ITrainingClock
{
    private long _offsetTicks;

    public DateTime UtcNow => DateTime.UtcNow.AddTicks(Interlocked.Read(ref _offsetTicks));

    public TimeSpan Offset => TimeSpan.FromTicks(Interlocked.Read(ref _offsetTicks));

    /// <summary>Makes <see cref="UtcNow"/> read <paramref name="utc"/> now (and run on from there).</summary>
    public void Set(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc) throw new ArgumentException("A training time must be UTC.", nameof(utc));
        Interlocked.Exchange(ref _offsetTicks, (utc - DateTime.UtcNow).Ticks);
    }

    public void Add(TimeSpan by) => Interlocked.Add(ref _offsetTicks, by.Ticks);
}

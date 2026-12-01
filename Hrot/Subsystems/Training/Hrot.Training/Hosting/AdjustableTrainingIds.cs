namespace Hrot.Training.Hosting;

/// <summary>
/// The service's id source in a host (CE-4791), beside <see cref="AdjustableTrainingClock"/>: random until <see cref="Sequence"/> — a verify run's host calls it where it freezes the clock,
/// so a check-in id is the same in two identical runs.
/// </summary>
public sealed class AdjustableTrainingIds : ITrainingIds
{
    private volatile ITrainingIds _source = new RandomTrainingIds();
    public bool IsSequential => _source is SequentialTrainingIds;
    /// <summary>From now on ids come from a fresh counter.</summary>
    public void Sequence() => _source = new SequentialTrainingIds();
    public string Next(string prefix) => _source.Next(prefix);
}

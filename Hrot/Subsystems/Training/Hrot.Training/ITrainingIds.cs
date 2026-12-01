namespace Hrot.Training;

/// <summary>
/// ⭐ CE-4791 — where the service's ids (check-in <c>ci-</c>, session <c>s-</c>, instructor <c>i-</c>, event <c>ev-</c>) come from, injectable as the clock is (<see cref="ITrainingClock"/>).
/// The default is random; a verify / deterministic run takes a sequence, because a check-in id lands in the recorded <c>TraineeOf.CheckIn</c> and two identical runs must hash alike.
/// </summary>
public interface ITrainingIds
{
    /// <summary>The next id with <paramref name="prefix"/> (eight hex digits after it).</summary>
    string Next(string prefix);
}

public sealed class RandomTrainingIds : ITrainingIds
{
    public string Next(string prefix) => prefix + Guid.NewGuid().ToString("N").Substring(0, 8);
}

/// <summary><c>prefix</c> + a per-source counter in eight hex digits, in the order the ids are asked for: the same calls mint the same ids.</summary>
public sealed class SequentialTrainingIds : ITrainingIds
{
    private int _n;
    public string Next(string prefix) => prefix + Interlocked.Increment(ref _n).ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
}

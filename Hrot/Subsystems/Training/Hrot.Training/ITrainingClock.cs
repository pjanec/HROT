namespace Hrot.Training;

/// <summary>Injectable time (the rules' rails, the dev test clock).</summary>
public interface ITrainingClock
{
    DateTime UtcNow { get; }
}

public sealed class SystemTrainingClock : ITrainingClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

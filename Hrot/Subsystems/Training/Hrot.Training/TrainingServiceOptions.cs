namespace Hrot.Training;

/// <summary>§23 SV-2 / SV-5 — the numbers are LEANS (no design gave them), so they are options.</summary>
public sealed record TrainingServiceOptions
{
    public int MaxFailedLogins { get; init; } = 5;
    public int LockoutMinutes { get; init; } = 15;
    /// <summary>An attempt started and never recorded within this many hours is written Abandoned (SV-5).</summary>
    public int AbandonAfterHours { get; init; } = 24;
    public int SessionIdleHours { get; init; } = 12;
    /// <summary>§18.1: the stored <c>runKey</c> is <c>&lt;runId&gt;@&lt;role&gt;</c>, so the editor and a cluster node of the same run never share one.</summary>
    public string HostRole { get; init; } = "editor";
}

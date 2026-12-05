namespace Hrot.Training;

/// <summary>private/credentials/&lt;key&gt;.json — INTERNAL: no public member of this assembly returns it (§19 ST-3).</summary>
internal sealed record CredentialFile
{
    public int SchemaVersion { get; init; } = 1;
    public string Subject { get; init; } = "";
    public string Algorithm { get; init; } = SecretHasher.AlgorithmName;
    public int Iterations { get; init; }
    public string Salt { get; init; } = "";
    public string Hash { get; init; } = "";
    public int FailedAttempts { get; init; }
    public DateTime? LockedUntil { get; init; }
    public DateTime ChangedUtc { get; init; }
    public int Version { get; init; }
}

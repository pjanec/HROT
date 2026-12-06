namespace Hrot.Training;

/// <summary>The lockout state of a credential — WITHOUT the salt or hash (§19 ST-3). <c>Version</c> is the credential's concurrency version.</summary>
public sealed record LockoutState(int FailedAttempts, DateTime? LockedUntil, int Version);

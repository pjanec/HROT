namespace Hrot.Training.Contracts;

/// <summary>"Deleted, not erased" (§19 ST-4).</summary>
public sealed record DeletedStamp(DateTime Utc, string By);

// §4.3 trainees/<key>.json
public sealed record TraineeRecord
{
    public int SchemaVersion { get; init; } = 1;
    public string Key { get; init; } = "";
    public string MilitaryId { get; init; } = "";
    public string FirstName { get; init; } = "";
    public string? MiddleName { get; init; }
    public string LastName { get; init; } = "";
    public string Unit { get; init; } = "";
    public string[] Plans { get; init; } = Array.Empty<string>();
    public bool Active { get; init; } = true;
    public bool Dev { get; init; }
    public DeletedStamp? Deleted { get; init; }
    public int Version { get; init; }
}

// §4.4 instructors/<login>.json
public sealed record InstructorRecord
{
    public int SchemaVersion { get; init; } = 1;
    public string Login { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>"instructor" | "admin"</summary>
    public string Role { get; init; } = "instructor";
    public string[] Units { get; init; } = Array.Empty<string>();
    public bool Active { get; init; } = true;
    public bool Dev { get; init; }
    public int Version { get; init; }
}

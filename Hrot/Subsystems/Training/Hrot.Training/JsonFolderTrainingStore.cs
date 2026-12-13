using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// ⭐ The ONLY class that touches the NAS <c>training/</c> tree (DESIGN_Training_Data_And_Rules §19, CE-4716). One in-process lock around every public
/// call (T-72: only the service writes, so a version check is a lock in one process); atomic writes (temp beside, then move over); no caching across
/// calls (the tree is the truth); paths come from validated keys only. Never ticked — called on a person's action, off every hot path.
/// </summary>
public sealed class JsonFolderTrainingStore : ITrainingStore
{
    private readonly string _root;
    private readonly ITrainingClock _clock;
    private readonly object _gate = new();

    private const string TraineePrefix = "trainee:";
    private const string InstructorPrefix = "instructor:";

    public JsonFolderTrainingStore(string root, ITrainingClock clock)
    {
        _root = root ?? throw new ArgumentNullException(nameof(root));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    // ───────────────────────────── definitions ─────────────────────────────

    public Result<AreasRecord> Areas()
    {
        lock (_gate) return ReadOne<AreasRecord>(Path.Combine(_root, "areas.json"), "areas");
    }

    public Result<int> PutAreas(AreasRecord areas)
    {
        lock (_gate)
        {
            Write(Path.Combine(_root, "areas.json"), areas);
            return Result<int>.Success(1);
        }
    }

    public Result<PlanRecord> Plan(string id)
    {
        lock (_gate)
        {
            if (!IsSafe(id)) return Bad<PlanRecord>("plan id", id);
            return ReadOne<PlanRecord>(PlanPath(id), $"plan '{id}'");
        }
    }

    public PlanRecord[] Plans()
    {
        lock (_gate) return ReadAll<PlanRecord>(Path.Combine(_root, "plans"), SearchOption.TopDirectoryOnly).OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
    }

    public Result<int> PutPlan(PlanRecord plan, int expectedVersion)
    {
        lock (_gate)
        {
            if (!IsSafe(plan.Id)) return Bad<int>("plan id", plan.Id);
            return PutVersioned(PlanPath(plan.Id), plan, expectedVersion, p => p.Version, (p, v) => p with { Version = v });
        }
    }

    // ⭐ CE-3567 (§50) — drafts and the installed copy

    public Result<PlanRecord> Draft(string id)
    {
        lock (_gate)
        {
            if (!IsSafe(id)) return Bad<PlanRecord>("plan id", id);
            return ReadOne<PlanRecord>(DraftPath(id), $"draft of plan '{id}'");
        }
    }

    public PlanRecord[] Drafts()
    {
        lock (_gate) return ReadAll<PlanRecord>(Path.Combine(_root, "plans", "drafts"), SearchOption.TopDirectoryOnly).OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
    }

    public Result<int> PutDraft(PlanRecord draft, int expectedVersion)
    {
        lock (_gate)
        {
            if (!IsSafe(draft.Id)) return Bad<int>("plan id", draft.Id);
            return PutVersioned(DraftPath(draft.Id), draft, expectedVersion, p => p.Version, (p, v) => p with { Version = v });
        }
    }

    public Result<bool> DeleteDraft(string id)
    {
        lock (_gate)
        {
            if (!IsSafe(id)) return Bad<bool>("plan id", id);
            string path = DraftPath(id);
            if (!File.Exists(path)) return Result<bool>.Fail(RefusalCode.NotFound, $"There is no draft of plan '{id}'.");
            File.Delete(path);
            return Result<bool>.Success(true);
        }
    }

    public DateTime? DraftSavedUtc(string id)
    {
        lock (_gate)
        {
            if (!IsSafe(id) || !File.Exists(DraftPath(id))) return null;
            return DateTime.SpecifyKind(File.GetLastWriteTimeUtc(DraftPath(id)), DateTimeKind.Utc);
        }
    }

    public Result<PlanRecord> Installed(string id)
    {
        lock (_gate)
        {
            if (!IsSafe(id)) return Bad<PlanRecord>("plan id", id);
            return ReadOne<PlanRecord>(Path.Combine(_root, "plans", "installed", id + ".json"), $"installed copy of plan '{id}'");
        }
    }

    // ───────────────────────────── people ─────────────────────────────

    public Result<TraineeRecord> Trainee(string key)
    {
        lock (_gate)
        {
            if (!IsSafe(key)) return Bad<TraineeRecord>("trainee key", key);
            return ReadOne<TraineeRecord>(TraineePath(key), $"trainee '{key}'");
        }
    }

    public TraineeRecord[] Trainees(bool includeDeleted)
    {
        lock (_gate)
        {
            return ReadAll<TraineeRecord>(Path.Combine(_root, "trainees"), SearchOption.TopDirectoryOnly)
                .Where(t => includeDeleted || t.Deleted is null)
                .OrderBy(t => t.Key, StringComparer.Ordinal).ToArray();
        }
    }

    /// <summary>The stored <c>Deleted</c> stamp is kept: only <see cref="MarkDeleted"/> / <see cref="Restore"/> change it.</summary>
    public Result<int> PutTrainee(TraineeRecord trainee, int expectedVersion)
    {
        lock (_gate)
        {
            if (!IsSafe(trainee.Key)) return Bad<int>("trainee key", trainee.Key);
            string path = TraineePath(trainee.Key);
            DeletedStamp? kept = File.Exists(path) ? Read<TraineeRecord>(path).Deleted : null;
            return PutVersioned(path, trainee with { Deleted = kept }, expectedVersion, t => t.Version, (t, v) => t with { Version = v });
        }
    }

    public Result<int> MarkDeleted(string key, string by, int expectedVersion)
    {
        lock (_gate) return SetDeleted(key, by, expectedVersion, deleting: true);
    }

    public Result<int> Restore(string key, string by, int expectedVersion)
    {
        lock (_gate) return SetDeleted(key, by, expectedVersion, deleting: false);
    }

    private Result<int> SetDeleted(string key, string by, int expectedVersion, bool deleting)
    {
        if (!IsSafe(key)) return Bad<int>("trainee key", key);
        string path = TraineePath(key);
        if (!File.Exists(path)) return Result<int>.Fail(RefusalCode.NotFound, $"There is no trainee '{key}'.");
        var current = Read<TraineeRecord>(path);
        if (current.Version != expectedVersion) return Stale<int>(current.Version);
        if (deleting && current.Deleted is not null) return Result<int>.Fail(RefusalCode.Deleted, "The trainee is already deleted.");
        if (!deleting && current.Deleted is null) return Result<int>.Fail(RefusalCode.InvalidInput, "The trainee is not deleted.");

        DateTime now = _clock.UtcNow;
        var evt = new ProgressEventRecord
        {
            Id = Guid.NewGuid().ToString("N"), Trainee = key, Utc = now, By = by,
            Kind = deleting ? "deactivate" : "restore",
        };
        var appended = AppendEventCore(evt);
        if (!appended.Ok) return Result<int>.Fail(appended.Refusal!);

        int next = current.Version + 1;
        Write(path, current with { Deleted = deleting ? new DeletedStamp(now, by) : null, Version = next });
        return Result<int>.Success(next);
    }

    public Result<InstructorRecord> Instructor(string login)
    {
        lock (_gate)
        {
            if (!IsSafe(login)) return Bad<InstructorRecord>("instructor login", login);
            return ReadOne<InstructorRecord>(InstructorPath(login), $"instructor '{login}'");
        }
    }

    public InstructorRecord[] Instructors()
    {
        lock (_gate) return ReadAll<InstructorRecord>(Path.Combine(_root, "instructors"), SearchOption.TopDirectoryOnly).OrderBy(i => i.Login, StringComparer.Ordinal).ToArray();
    }

    public Result<int> PutInstructor(InstructorRecord instructor, int expectedVersion)
    {
        lock (_gate)
        {
            if (!IsSafe(instructor.Login)) return Bad<int>("instructor login", instructor.Login);
            return PutVersioned(InstructorPath(instructor.Login), instructor, expectedVersion, i => i.Version, (i, v) => i with { Version = v });
        }
    }

    // ───────────────────────────── secrets ─────────────────────────────

    public Result<int> SetSecret(string subject, string pin, int expectedVersion)
    {
        lock (_gate)
        {
            if (!TryCredentialPath(subject, out string path)) return Bad<int>("subject", subject);
            if (!SecretHasher.IsAcceptablePin(pin)) return Result<int>.Fail(RefusalCode.InvalidInput, "A PIN is at least 6 digits.");
            if (File.Exists(path) && Read<CredentialFile>(path).Subject != subject)
                return Result<int>.Fail(RefusalCode.NotFound, "There is no secret for that subject.");
            var (salt, hash) = SecretHasher.Create(pin);
            var fresh = new CredentialFile
            {
                Subject = subject, Iterations = SecretHasher.Iterations, Salt = salt, Hash = hash,
                FailedAttempts = 0, LockedUntil = null, ChangedUtc = _clock.UtcNow,
            };
            return PutVersioned(path, fresh, expectedVersion, c => c.Version, (c, v) => c with { Version = v });
        }
    }

    public bool VerifySecret(string subject, string pin)
    {
        lock (_gate)
        {
            if (!TryCredentialPath(subject, out string path) || pin is null || !File.Exists(path)) return false;
            var c = Read<CredentialFile>(path);
            if (c.Subject != subject) return false;
            return SecretHasher.Verify(pin, c.Salt, c.Hash, c.Iterations);
        }
    }

    public Result<LockoutState> Lockout(string subject)
    {
        lock (_gate)
        {
            if (!TryCredentialPath(subject, out string path)) return Bad<LockoutState>("subject", subject);
            if (!File.Exists(path)) return Result<LockoutState>.Fail(RefusalCode.NotFound, "There is no secret for that subject.");
            var c = Read<CredentialFile>(path);
            if (c.Subject != subject) return Result<LockoutState>.Fail(RefusalCode.NotFound, "There is no secret for that subject.");
            return Result<LockoutState>.Success(new LockoutState(c.FailedAttempts, c.LockedUntil, c.Version));
        }
    }

    public Result<int> PutLockout(string subject, LockoutState state)
    {
        lock (_gate)
        {
            if (!TryCredentialPath(subject, out string path)) return Bad<int>("subject", subject);
            if (!File.Exists(path)) return Result<int>.Fail(RefusalCode.NotFound, "There is no secret for that subject.");
            var c = Read<CredentialFile>(path);
            if (c.Subject != subject) return Result<int>.Fail(RefusalCode.NotFound, "There is no secret for that subject.");
            if (c.Version != state.Version) return Stale<int>(c.Version);
            int next = c.Version + 1;
            Write(path, c with { FailedAttempts = state.FailedAttempts, LockedUntil = state.LockedUntil, Version = next });
            return Result<int>.Success(next);
        }
    }

    // ───────────────────────────── history (append-only) ─────────────────────────────

    public Result<int> AppendAttempt(AttemptRecord attempt)
    {
        lock (_gate)
        {
            if (!IsSafe(attempt.Trainee)) return Bad<int>("trainee key", attempt.Trainee);
            if (!IsSafe(attempt.Id)) return Bad<int>("attempt id", attempt.Id);
            string path = Path.Combine(_root, "attempts", attempt.Trainee, attempt.StartedUtc.Year.ToString("0000", System.Globalization.CultureInfo.InvariantCulture), attempt.Id + ".json");
            if (File.Exists(path)) return Result<int>.Fail(RefusalCode.AlreadyExists, $"Attempt '{attempt.Id}' is already recorded.");
            Write(path, attempt);
            return Result<int>.Success(1);
        }
    }

    public Result<AttemptRecord[]> Attempts(string traineeKey)
    {
        lock (_gate)
        {
            if (!IsSafe(traineeKey)) return Bad<AttemptRecord[]>("trainee key", traineeKey);
            var list = new List<AttemptRecord>();
            string dir = Path.Combine(_root, "attempts", traineeKey);
            if (Directory.Exists(dir))
                foreach (string f in JsonFiles(dir, SearchOption.AllDirectories)) list.Add(ReadAttempt(f));
            return Result<AttemptRecord[]>.Success(list.OrderBy(a => a.StartedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToArray());
        }
    }

    public Result<int> AppendEvent(ProgressEventRecord evt)
    {
        lock (_gate) return AppendEventCore(evt);
    }

    private Result<int> AppendEventCore(ProgressEventRecord evt)
    {
        if (!IsSafe(evt.Trainee)) return Bad<int>("trainee key", evt.Trainee);
        if (!IsSafe(evt.Id)) return Bad<int>("event id", evt.Id);
        string path = Path.Combine(_root, "events", evt.Trainee, evt.Utc.Year.ToString("0000", System.Globalization.CultureInfo.InvariantCulture), evt.Id + ".json");
        if (File.Exists(path)) return Result<int>.Fail(RefusalCode.AlreadyExists, $"Event '{evt.Id}' is already recorded.");
        Write(path, evt);
        return Result<int>.Success(1);
    }

    public Result<ProgressEventRecord[]> Events(string traineeKey)
    {
        lock (_gate)
        {
            if (!IsSafe(traineeKey)) return Bad<ProgressEventRecord[]>("trainee key", traineeKey);
            string dir = Path.Combine(_root, "events", traineeKey);
            var list = Directory.Exists(dir)
                ? JsonFiles(dir, SearchOption.AllDirectories).Select(Read<ProgressEventRecord>).ToList()
                : new List<ProgressEventRecord>();
            return Result<ProgressEventRecord[]>.Success(list.OrderBy(e => e.Utc).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray());
        }
    }

    public Result<ProgressEventRecord[]> AllEvents()
    {
        lock (_gate)
        {
            string dir = Path.Combine(_root, "events");
            var list = Directory.Exists(dir) ? JsonFiles(dir, SearchOption.AllDirectories).Select(Read<ProgressEventRecord>).ToList() : new List<ProgressEventRecord>();
            return Result<ProgressEventRecord[]>.Success(list.OrderBy(e => e.Utc).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray());
        }
    }

    // ───────────────────────────── the cache ─────────────────────────────

    public Result<ProgressCacheRecord> Progress(string traineeKey)
    {
        lock (_gate)
        {
            if (!IsSafe(traineeKey)) return Bad<ProgressCacheRecord>("trainee key", traineeKey);
            return ReadOne<ProgressCacheRecord>(ProgressPath(traineeKey), $"progress of '{traineeKey}'");
        }
    }

    public Result<int> PutProgress(ProgressCacheRecord progress, int expectedVersion)
    {
        lock (_gate)
        {
            if (!IsSafe(progress.Trainee)) return Bad<int>("trainee key", progress.Trainee);
            return PutVersioned(ProgressPath(progress.Trainee), progress, expectedVersion, p => p.Version, (p, v) => p with { Version = v });
        }
    }

    // ───────────────────────────── paths ─────────────────────────────

    private string PlanPath(string id) => Path.Combine(_root, "plans", id + ".json");
    private string DraftPath(string id) => Path.Combine(_root, "plans", "drafts", id + ".json");
    private string TraineePath(string key) => Path.Combine(_root, "trainees", key + ".json");
    private string InstructorPath(string login) => Path.Combine(_root, "instructors", login + ".json");
    private string ProgressPath(string key) => Path.Combine(_root, "progress", key + ".json");

    private bool TryCredentialPath(string subject, out string path)
    {
        path = "";
        string? key = null, kind = null;
        if (subject is not null)
        {
            if (subject.StartsWith(TraineePrefix, StringComparison.Ordinal)) { key = subject.Substring(TraineePrefix.Length); kind = "trainee"; }
            else if (subject.StartsWith(InstructorPrefix, StringComparison.Ordinal)) { key = subject.Substring(InstructorPrefix.Length); kind = "instructor"; }
        }
        if (!IsSafe(key)) return false;
        path = Path.Combine(_root, "private", "credentials", kind!, key + ".json");
        return true;
    }

    /// <summary>ST-8: a key / login / id becomes part of a path, so it must never carry a separator, a "..", or a character a file name cannot hold.</summary>
    private static bool IsSafe(string? s) => SafeKey.IsSafe(s);

    // ───────────────────────────── file plumbing (all IO is here) ─────────────────────────────

    private static Result<T> Bad<T>(string what, string? value) =>
        Result<T>.Fail(RefusalCode.InvalidInput, $"'{value}' is not a valid {what}.");

    private static Result<T> Stale<T>(int currentVersion) =>
        Result<T>.Fail(RefusalCode.StaleWrite, $"Changed by another edit since you read it (now version {currentVersion}).");

    private static T Read<T>(string path) =>
        TrainingJson.FromBytes<T>(File.ReadAllBytes(path)) ?? throw new InvalidDataException($"'{path}' holds no record.");

    private static Result<T> ReadOne<T>(string path, string what) =>
        File.Exists(path) ? Result<T>.Success(Read<T>(path)) : Result<T>.Fail(RefusalCode.NotFound, $"There is no {what}.");

    private static IEnumerable<string> JsonFiles(string dir, SearchOption option) =>
        Directory.EnumerateFiles(dir, "*", option).Where(f => f.EndsWith(".json", StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal);

    private static List<T> ReadAll<T>(string dir, SearchOption option)
    {
        var list = new List<T>();
        if (Directory.Exists(dir)) foreach (string f in JsonFiles(dir, option)) list.Add(Read<T>(f));
        return list;
    }

    private Result<int> PutVersioned<T>(string path, T record, int expected, Func<T, int> versionOf, Func<T, int, T> withVersion) where T : class
    {
        int current = File.Exists(path) ? versionOf(Read<T>(path)) : 0;
        if (current != expected) return Stale<int>(current);
        int next = expected + 1;
        Write(path, withVersion(record, next));
        return Result<int>.Success(next);
    }

    /// <summary>Serialise first (a non-UTC time throws before anything is touched), write a temp beside the file, then move it over (ST-6).</summary>
    private void Write<T>(string path, T record)
    {
        byte[] bytes = TrainingJson.ToBytes(record);
        EnsureSchemaFile();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        WriteAtomic(path, bytes);
    }

    /// <summary>Temp beside the file, then one move over it (ST-6). Shared with <see cref="AttemptSpool"/>.</summary>
    internal static void WriteAtomic(string path, byte[] bytes)
    {
        // ⭐ CE-4756 — the ONE atomic write (a unique temp: two writers may race on one file)
        Fdp.Core.IO.AtomicFile.WriteAllBytes(path, bytes, uniqueTemp: true);
    }

    private void EnsureSchemaFile()
    {
        string p = Path.Combine(_root, "schema.json");
        if (File.Exists(p)) return;
        Directory.CreateDirectory(_root);
        WriteAtomic(p, TrainingJson.ToBytes(new SchemaFile(1)));
    }

    private sealed record SchemaFile(int SchemaVersion);

    // ───────────────────────────── attempt schemaVersion 1 (§17 S-6) ─────────────────────────────

    private static AttemptRecord ReadAttempt(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        int version;
        using (var doc = JsonDocument.Parse(bytes))
            version = doc.RootElement.TryGetProperty("schemaVersion", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 2;
        if (version >= 2) return TrainingJson.FromBytes<AttemptRecord>(bytes) ?? throw new InvalidDataException($"'{path}' holds no record.");

        var o = TrainingJson.FromBytes<AttemptV1>(bytes) ?? throw new InvalidDataException($"'{path}' holds no record.");
        string? file = o.RecordingRef is { ValueKind: JsonValueKind.String } r ? r.GetString() : null;
        return new AttemptRecord
        {
            SchemaVersion = 1, Id = o.Id, Trainee = o.Trainee, Unit = o.Unit, Session = o.Session, Station = o.Station, Plan = o.Plan,
            Run = new ScenarioRunStamp(o.Id, o.Scenario),
            RunKey = "scenario:" + o.Scenario.Path,
            Area = o.Area, Level = o.Level, Kind = o.Kind, StartedUtc = o.StartedUtc, EndedUtc = o.EndedUtc,
            Sim = new SimWindow(0, o.SimSeconds),
            VerdictSource = VerdictSource.MemberRoot, Outcome = o.Outcome, EndReason = o.EndReason, RootScore = o.RootScore,
            Indicators = o.Indicators, Summary = o.Summary, Recording = file is null ? null : new RunRecordingRef(file),
        };
    }

    private sealed record AttemptV1
    {
        public string Id { get; init; } = "";
        public string Trainee { get; init; } = "";
        public string Unit { get; init; } = "";
        public string Session { get; init; } = "";
        public string Station { get; init; } = "";
        public PlanStamp Plan { get; init; } = new();
        public ContentRef Scenario { get; init; } = new("", 0, "");
        public string Area { get; init; } = "";
        public int Level { get; init; }
        public string Kind { get; init; } = "training";
        public DateTime StartedUtc { get; init; }
        public DateTime EndedUtc { get; init; }
        public double SimSeconds { get; init; }
        public Outcome Outcome { get; init; }
        public string EndReason { get; init; } = "";
        public double? RootScore { get; init; }
        public IndicatorValue[] Indicators { get; init; } = Array.Empty<IndicatorValue>();
        public JsonElement? Summary { get; init; }
        public JsonElement? RecordingRef { get; init; }
    }
}

using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>One spooled attempt: the session it was recorded under, the draft, and when it was written (§25 SP-1).</summary>
public sealed record SpoolEntry(string Session, AttemptDraft Draft, DateTime WrittenUtc);

/// <summary>
/// §25 SP-4 — the durable outbox: ONE file per attempt, <c>&lt;folder&gt;/&lt;attemptId&gt;.json</c>, written atomically (temp + move) through <see cref="TrainingJson"/>.
/// The station's LOCAL data folder, never the NAS. ⭐ The only class of the spool that touches files.
/// </summary>
public sealed class AttemptSpool
{
    private readonly string _folder;
    private readonly object _gate = new();

    public AttemptSpool(string folder) => _folder = folder ?? throw new ArgumentNullException(nameof(folder));

    public string Folder => _folder;

    /// <summary>True when the attempt id may name a file (the store's path rule).</summary>
    public static bool IsSafeId(string? id) => SafeKey.IsSafe(id);

    private string PathOf(string id) => Path.Combine(_folder, id + ".json");

    /// <summary>
    /// Writes the entry. An id already spooled keeps its FIRST file (its write time orders the resend): putting the same draft again is not a second entry.
    /// Returns false when the id is not path-safe (nothing written).
    /// </summary>
    public bool Put(SpoolEntry entry)
    {
        if (!IsSafeId(entry.Draft.Id.Value)) return false;
        lock (_gate)
        {
            string path = PathOf(entry.Draft.Id.Value);
            if (File.Exists(path)) return true;
            byte[] bytes = TrainingJson.ToBytes(entry);
            Directory.CreateDirectory(_folder);
            JsonFolderTrainingStore.WriteAtomic(path, bytes);
            return true;
        }
    }

    /// <summary>Every spooled attempt, oldest first (by write time, then id). A file that cannot be read is skipped, never dropped.</summary>
    public IReadOnlyList<SpoolEntry> All()
    {
        lock (_gate)
        {
            var list = new List<SpoolEntry>();
            if (!Directory.Exists(_folder)) return list;
            foreach (string f in Directory.EnumerateFiles(_folder, "*.json", SearchOption.TopDirectoryOnly))
            {
                try { if (TrainingJson.FromBytes<SpoolEntry>(File.ReadAllBytes(f)) is { } e) list.Add(e); }
                catch (System.Text.Json.JsonException) { }
                catch (IOException) { }
            }
            return list.OrderBy(e => e.WrittenUtc).ThenBy(e => e.Draft.Id.Value, StringComparer.Ordinal).ToList();
        }
    }

    public int Count
    {
        get { lock (_gate) return Directory.Exists(_folder) ? Directory.EnumerateFiles(_folder, "*.json", SearchOption.TopDirectoryOnly).Count() : 0; }
    }

    public void Remove(string attemptId)
    {
        if (!IsSafeId(attemptId)) return;
        lock (_gate)
        {
            string path = PathOf(attemptId);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}

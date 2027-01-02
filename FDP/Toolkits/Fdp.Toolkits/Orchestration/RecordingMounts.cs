using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fdp.Core.FlightRecorder.Metadata;

namespace Fdp.Toolkit.Orchestration
{
    /// <summary>
    /// ⭐⭐ <c>CE-13467</c> (docs/DESIGN_Replay_Browser_Debug_Http.md §8 G14; the user: <i>"the read-only open from a path wherever it is without copying"</i>) — recordings this process reads WHERE THEY LIE, outside
    /// its own store: exercise id → the files. ⛔ READ-ONLY: nothing is written beside them (the timeline index goes to this store's own cache, <see cref="CacheFileFor"/>), and every read shares the
    /// file with the HROT that owns it. ⚠ Of THIS process: a node in another process does not know a mount and listens.
    /// </summary>
    public static class RecordingMounts
    {
        /// <param name="Folder">The folder the files lie in.</param>
        /// <param name="Files">The recordings by the node that made each.</param>
        /// <param name="Finished">The recorder closed every file (its sidecar names a length); false ⇒ still recording, or cut off: read up to the last complete frame.</param>
        /// <param name="AnyNode">This host is one node: it reads the only file whichever node made it.</param>
        public sealed record Mount(Guid ExerciseId, string Folder, IReadOnlyDictionary<int, string> Files, bool Finished, bool AnyNode, RecordingMetadata Meta);

        private static readonly ConcurrentDictionary<Guid, Mount> Mounts = new();

        /// <summary>
        /// Opens <paramref name="path"/> — an exercise's folder, or one <c>.fdp</c> file — for reading where it is. Returns why not, or null.
        /// </summary>
        /// <param name="anyNode">This host is ONE node (the editor): a recording another node made is read too; with several files and none of <paramref name="node"/>'s, one must be named.</param>
        public static string? Open(string path, bool anyNode, int node, out Mount? mount)
        {
            mount = null;
            string full;
            try { full = Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return $"'{path}' is not a path: {ex.Message}"; }
            string[] found;
            try
            {
                if (File.Exists(full)) found = new[] { full };
                else if (Directory.Exists(full)) found = Directory.GetFiles(full, "*.fdp", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive });
                else return $"there is no file or folder '{full}' on this machine.";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return $"'{full}' cannot be read: {ex.Message}"; }
            if (found.Length == 0) return $"'{full}' holds no recording (*.fdp): name an exercise's own folder (…/exercises/<id>/).";

            var files = new SortedDictionary<int, string>();
            RecordingMetadata? first = null;
            bool finished = true;
            foreach (var file in found.OrderBy(f => f, StringComparer.Ordinal))
            {
                if (RecordingSidecar.Read(file) is not { } meta || meta.ExerciseId == Guid.Empty) continue;   // the sidecar says what it is, ⛔ never the folder's name
                if (first != null && first.ExerciseId != meta.ExerciseId) return $"'{full}' holds recordings of several exercises: name one file.";
                first ??= meta;
                files[(int)meta.NodeId] = file;
                finished &= meta.Duration > TimeSpan.Zero;
            }
            if (first == null) return $"'{full}': no recording there says which exercise it is (its .meta.json is written with the first frame).";
            if (anyNode && files.Count > 1 && !files.ContainsKey(node))
                return $"'{full}' holds the recordings of nodes {string.Join(", ", files.Keys)}: name the file of the one to read ({string.Join(", ", files.Values.Select(Path.GetFileName))}).";
            mount = new Mount((Guid)first.ExerciseId, Path.GetDirectoryName(files.Values.First())!, files, finished, anyNode, first);
            Mounts[mount.ExerciseId] = mount;
            return null;
        }

        public static Mount? Of(Guid exerciseId) => Mounts.TryGetValue(exerciseId, out var m) ? m : null;

        /// <summary>The mounted recording node <paramref name="node"/> replays for <paramref name="exerciseId"/>; null: not mounted, or none of its own.</summary>
        public static string? FileFor(Guid exerciseId, int node)
            => Of(exerciseId) is not { } m ? null : m.Files.TryGetValue(node, out var own) ? own : m.AnyNode && m.Files.Count == 1 ? m.Files.Values.First() : null;

        /// <summary>Forgets a mount (its exercise is replayed from this store again).</summary>
        public static void Release(Guid exerciseId) => Mounts.TryRemove(exerciseId, out _);

        public static IReadOnlyCollection<Mount> All => Mounts.Values.ToArray();

        /// <summary>Is <paramref name="fdpPath"/> a mounted file — one nothing may be written beside?</summary>
        public static bool IsMounted(string fdpPath)
        {
            foreach (var m in Mounts.Values)
                foreach (var f in m.Files.Values)
                    if (string.Equals(f, fdpPath, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Where what is derived from a mounted recording is kept: this store's own cache, keyed by the file's place.</summary>
        public static string CacheFileFor(string fdpPath, string extension)
        {
            string key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(fdpPath)))[..24];
            return Path.Combine(OrchestrationConstants.ResolveStagingRoot(), "cache", "mounted-recordings", key + extension);
        }
    }
}

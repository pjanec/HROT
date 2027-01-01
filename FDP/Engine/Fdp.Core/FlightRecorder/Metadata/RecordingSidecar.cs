using System;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace Fdp.Core.FlightRecorder.Metadata
{
    /// <summary>
    /// ⭐ <c>CE-13467</c> (docs/DESIGN_Replay_Browser_Debug_Http.md §8 G14) — reads a recording's <c>.meta.json</c> WITHOUT getting in the way of the process that records it: the recorder rewrites it at every
    /// checkpoint. ⛔ <c>File.ReadAllText</c> opens with <c>FileShare.Read</c> ("nobody may write meanwhile"): on Windows the recorder's write then fails and its recording ends in an error.
    /// A half-written file (read in the middle of a rewrite) is read again.
    /// </summary>
    public static class RecordingSidecar
    {
        public static string PathFor(string fdpPath) => fdpPath + ".meta.json";

        /// <summary>The sidecar of <paramref name="fdpPath"/>, or null: none there, or it cannot be read.</summary>
        public static RecordingMetadata? Read(string fdpPath)
        {
            string path = PathFor(fdpPath);
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (attempt > 0) Thread.Sleep(25);
                try
                {
                    if (!File.Exists(path)) return null;
                    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using var reader = new StreamReader(stream);
                    return MetadataSerializer.Deserialize(reader.ReadToEnd());
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException) { }
            }
            return null;
        }
    }
}

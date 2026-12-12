using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Hrot.Training.Hosting;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ CE-3566 (DESIGN_Training_Data_And_Rules §49 DM-5 / DM-6, R-3124) — the DEMO trainees' history: each <c>training/demo/&lt;key&gt;.history.json</c> holds one history object in the
    /// MR-1 do-row's own JSON (<see cref="TrainingHistory.Parse"/>), written by THE MR-1 writer (<see cref="TrainingHistory.Apply"/>) ONCE — when its trainee is a DEV trainee whose
    /// store holds NO attempt and NO event. ⇒ a second start writes nothing (SD-4's reason: no history is ever rewritten), a real trainee is never touched, and the times are
    /// relative to the first start (the rehearsal cool-down and the fading proficiency look fresh).
    /// ⛔ Called for a node's OWN host only (<see cref="TrainingComposition.Start"/>): a verify run's fresh host never gets it (DM-7).
    /// </summary>
    public static class DemoHistory
    {
        /// <summary>The folder under the NAS training tree.</summary>
        public const string Folder = "demo";

        /// <summary>The suffix of a demo history file.</summary>
        public const string Suffix = ".history.json";

        /// <summary>Applies every demo file whose trainee qualifies; returns what it wrote (trainee keys) and the problems.</summary>
        public static (IReadOnlyList<string> Written, IReadOnlyList<string> Problems) ApplyOnce(TrainingHost host)
        {
            var written = new List<string>();
            var problems = new List<string>();
            string dir = Path.Combine(host.NasRoot, "training", Folder);
            if (!Directory.Exists(dir)) return (written, problems);
            var files = Directory.GetFiles(dir, "*" + Suffix);
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var file in files)
            {
                string where = "training/" + Folder + "/" + Path.GetFileName(file);
                JsonNode? node;
                try { node = JsonNode.Parse(File.ReadAllText(file)); }
                catch (Exception e) when (e is IOException or System.Text.Json.JsonException) { problems.Add($"{where}: {e.Message}"); continue; }
                var history = TrainingHistory.Parse(node, where, problems);
                if (history is null) continue;
                var trainee = host.Store.Trainee(history.Trainee);
                if (!trainee.Ok) { problems.Add($"{where}: no trainee '{history.Trainee}'"); continue; }
                if (!trainee.Value!.Dev) { problems.Add($"{where}: '{history.Trainee}' is not a dev trainee — a demo history is never written over a real one"); continue; }
                bool empty = (host.Store.Attempts(history.Trainee).Value?.Length ?? 0) == 0 && (host.Store.Events(history.Trainee).Value?.Length ?? 0) == 0;
                if (!empty) continue;   // ⭐ once: it already has a history (the demo's, or what someone did with it since)
                foreach (var p in TrainingHistory.Apply(host, history)) problems.Add($"{where}: {p}");
                written.Add(history.Trainee);
            }
            return (written, problems);
        }
    }
}

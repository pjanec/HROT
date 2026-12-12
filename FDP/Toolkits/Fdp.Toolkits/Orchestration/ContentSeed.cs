using System;
using System.Collections.Generic;
using System.IO;

namespace Fdp.Toolkit.Orchestration
{
    /// <summary>
    /// ⭐⭐⭐ <b>THE CONTENT SEED — the repository is the DEVELOPMENT SEED of the NAS</b> (<c>CE-4089</c>, R-4097, docs/DESIGN_Content_Layout.md §2, L4;
    /// moved here by <c>CE-3340</c> ③ so the ONE host start can call it). A dev start copies the repository's <c>scenarios/</c>, <c>assets/</c> and
    /// <c>recipes/</c> (<see cref="ContentLayout.SeededDirectories"/>) into the NAS root, each file by the CE-1365 atomic replace-if-different
    /// write; every node then reads ONLY the NAS. A production install has no source tree (<see cref="ContentLayout.TryFindSourceTree"/> is
    /// <c>null</c>), so the seed does nothing. ⛔ Nothing is ever deleted.
    /// <para>⭐ <b>Called from exactly one place:</b> <see cref="Runner.SubsystemOrchestrator.Initialize"/> — every host's start (the cluster runner,
    /// the editor inside it, the in-process test harnesses) passes through it, before any subsystem initialises. The reverse direction (<i>Save to
    /// Git</i>, repository ← NAS) stays in <c>CuratedScenarios</c> (Hrot.Presentation), which reuses <see cref="CopyTree"/> and
    /// <see cref="CuratedRelPaths"/>.</para>
    /// </summary>
    public static class ContentSeed
    {
        /// <summary>The marker file that makes a folder a scenario (matches the runtime enumerator).</summary>
        public const string MarkerFileName = "scenario.json";

        /// <summary>
        /// <b>Copy the repository's <c>scenarios/</c>, <c>assets/</c> and <c>recipes/</c> into the NAS root</b> — each file only when its bytes differ.
        /// Returns the NAS-relative paths (<c>/</c>-separated) that were WRITTEN: empty when nothing differed, and empty (never an error) when there is
        /// no source tree — a deployed build has nothing to seed.
        /// </summary>
        /// <param name="nasRoot">The NAS root (<see cref="ContentLayout.NasRoot"/>), NOT its <c>scenarios/</c> folder.</param>
        /// <param name="sourceSearchStartDirs">Where the repository walk-up starts; none ⇒ the working directory, then the app's base directory.</param>
        public static IReadOnlyList<string> SeedIntoNas(string nasRoot, params string[] sourceSearchStartDirs)
        {
            if (string.IsNullOrWhiteSpace(nasRoot)) throw new ArgumentException("A NAS root is required.", nameof(nasRoot));

            var tree = ContentLayout.TryFindSourceTree(sourceSearchStartDirs);
            return tree is null ? Array.Empty<string>() : SeedTreeFrom(tree, nasRoot);
        }

        /// <summary>
        /// The pure copy behind <see cref="SeedIntoNas"/> — exposed so the behaviour is testable without depending on the walk-up's result.
        /// <c>scenarios/</c>: the curated names (every folder holding a <see cref="MarkerFileName"/>); <c>assets/</c> and <c>recipes/</c>: every file.
        /// </summary>
        public static IReadOnlyList<string> SeedTreeFrom(string sourceTree, string nasRoot)
        {
            var written = new List<string>();
            foreach (var top in ContentLayout.SeededDirectories)
            {
                var source = Path.Combine(sourceTree, top);
                var target = Path.Combine(nasRoot, top);
                if (!Directory.Exists(source)) continue;

                if (top == ContentLayout.TrainingDirectoryName)
                    SeedTraining(source, target, written);
                else if (top == ContentLayout.ScenariosDirectoryName)
                    foreach (var rel in CuratedRelPaths(source))
                    {
                        MoveAsideStaleTopLevelCopy(nasRoot, target, rel);
                        CopyTree(Path.Combine(source, rel), Path.Combine(target, rel), top + "/" + rel, written);
                    }
                else
                    CopyTree(source, target, top, written);
            }
            return written;
        }

        /// <summary>The NAS folder a superseded top-level scenario copy is moved to (outside <c>scenarios/</c>, so no lister or Save-to-Git sees it).</summary>
        // ── the training tree (CE-4719, DESIGN_Training_Data_And_Rules §22 SD-2) ─────────────────────────────

        /// <summary>
        /// ⭐ <c>areas.json</c> always (a definition, <see cref="ReplaceIfDifferent"/>); ⭐ CE-3567: <c>plans/*.json</c> ONLY when the target plan is absent, plus every repo plan always into <c>plans/installed/</c> (the app owns a published plan); <c>trainees/</c>, <c>instructors/</c> and
        /// <c>private/credentials/**</c> ONLY when the SOURCE record says <c>"dev": true</c> (⭐ CE-3566: and <c>demo/**</c>, the demo history SOURCE, always) (a credential: its subject's record) AND the TARGET is absent or also dev.
        /// ⛔ Nothing else — never <c>attempts/</c>, <c>events/</c>, <c>progress/</c>, <c>index/</c>, never a real trainee or a credential that is not provably dev.
        /// ⚠ Fdp.Toolkits must not reference Hrot.Training: the flag is read straight from the JSON.
        /// </summary>
        /// <summary>
        /// ⭐ CE-4723 (TG-5) — the training seed rule alone, over a source <c>training/</c> folder and a target one: definitions always, the DEV roster only.
        /// A verify run copies the NAS's training tree through it, so a run never inherits attempts, events, progress or a real trainee.
        /// </summary>
        public static IReadOnlyList<string> SeedTrainingTree(string sourceTraining, string targetTraining)
        {
            var written = new List<string>();
            if (Directory.Exists(sourceTraining)) SeedTraining(sourceTraining, targetTraining, written);
            return written;
        }

        private static void SeedTraining(string source, string target, List<string> written)
        {
            const string label = ContentLayout.TrainingDirectoryName;
            Directory.CreateDirectory(target);

            var areas = Path.Combine(source, "areas.json");
            if (File.Exists(areas) && ReplaceIfDifferent(areas, Path.Combine(target, "areas.json"))) written.Add(label + "/areas.json");

            // ⭐ CE-3567 (training §50 PE-6) — the plans are MAINTAINED IN THE WEB APP now: a repo plan seeds the NAS's published plan ONLY when that is absent (as stations.json below) — ⛔ never over an in-app edit —
            //   and ALWAYS lands in plans/installed/<id>.json (replaced when different): the release's copy, which the app offers as "newer installed" and loads as a DRAFT, never a trainee-visible plan
            var plans = Path.Combine(source, "plans");
            if (Directory.Exists(plans))
                foreach (var file in Directory.EnumerateFiles(plans, "*.json", SearchOption.TopDirectoryOnly).OrderBy(f => f, StringComparer.Ordinal))
                {
                    var name = Path.GetFileName(file);
                    var published = Path.Combine(target, "plans", name);
                    if (!File.Exists(published))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(published)!);
                        if (ReplaceIfDifferent(file, published)) written.Add(label + "/plans/" + name);
                    }
                    var installed = Path.Combine(target, "plans", "installed", name);
                    Directory.CreateDirectory(Path.GetDirectoryName(installed)!);
                    if (ReplaceIfDifferent(file, installed)) written.Add(label + "/plans/installed/" + name);
                }

            // ⭐ CE-3566 (training §49 DM-6) — the demo trainees' history SOURCE (definitions: replaced when different). ⛔ Not history itself: the training host writes it ONCE
            //   into its own store (DemoHistory), and a verify run never applies it
            var demo = Path.Combine(source, "demo");
            if (Directory.Exists(demo)) CopyTree(demo, Path.Combine(target, "demo"), label + "/demo", written);

            // ⭐ CE-4730 (training data-and-rules §22 SD-6, stations §8 / §9) — the EQUIPMENT files are the INSTALLER'S (measured calibrations, the site's
            //   stations and replicas): the repo's dev files are copied ONLY when the target has none — ⛔ an existing one is never overwritten
            foreach (var rel in new[] { "stations.json", Path.Combine("equipment", "replicas.json") })
            {
                var src = Path.Combine(source, rel);
                var dst = Path.Combine(target, rel);
                if (!File.Exists(src) || File.Exists(dst)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(src, dst);
                written.Add(label + "/" + rel.Replace('\\', '/'));
            }

            // the roster first, so a credential's target record is judged after it
            foreach (var folder in new[] { "trainees", "instructors" })
                foreach (var file in JsonFilesIn(Path.Combine(source, folder)))
                {
                    var dst = Path.Combine(target, folder, Path.GetFileName(file));
                    if (IsDev(file) && (!File.Exists(dst) || IsDev(dst)) && CopyDev(file, dst))
                        written.Add(label + "/" + folder + "/" + Path.GetFileName(file));
                }

            foreach (var kind in new[] { "trainee", "instructor" })
            {
                var records = kind == "trainee" ? "trainees" : "instructors";
                foreach (var file in JsonFilesIn(Path.Combine(source, "private", "credentials", kind)))
                {
                    var key = SubjectKey(file, kind + ":");
                    if (key is null || !IsSafeKey(key)) continue;
                    var dst = Path.Combine(target, "private", "credentials", kind, Path.GetFileName(file));
                    var subjectSource = Path.Combine(source, records, key + ".json");
                    var subjectTarget = Path.Combine(target, records, key + ".json");
                    if (!IsDev(subjectSource)) continue;                                              // the source subject must be dev
                    if (File.Exists(subjectTarget) && !IsDev(subjectTarget)) continue;                // a real person under a dev key never gets the dev PIN, credential or not
                    if (File.Exists(dst) && !IsDev(subjectTarget)) continue;                          // an existing credential whose subject record is missing or corrupt stays untouched
                    if (CopyDev(file, dst)) written.Add(label + "/private/credentials/" + kind + "/" + Path.GetFileName(file));
                }
            }
        }

        private static bool CopyDev(string file, string dst)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            return ReplaceIfDifferent(file, dst);
        }

        private static IEnumerable<string> JsonFilesIn(string dir)
        {
            if (!Directory.Exists(dir)) return Array.Empty<string>();
            var files = new List<string>(Directory.EnumerateFiles(dir, "*.json", SearchOption.TopDirectoryOnly));
            files.Sort(StringComparer.Ordinal);
            return files;
        }

        /// <summary>True only when the file parses and its top-level <c>dev</c> is the JSON value <c>true</c>; absent, unreadable or corrupt ⇒ NOT dev.</summary>
        private static bool IsDev(string file)
        {
            try
            {
                if (!File.Exists(file)) return false;
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(file));
                return doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("dev", out var v) && v.ValueKind == System.Text.Json.JsonValueKind.True;
            }
            catch (Exception e) when (e is System.Text.Json.JsonException || e is IOException || e is UnauthorizedAccessException) { return false; }
        }

        private static string? SubjectKey(string credentialFile, string prefix)
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(credentialFile));
                if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object
                    || !doc.RootElement.TryGetProperty("subject", out var s) || s.ValueKind != System.Text.Json.JsonValueKind.String) return null;
                var subject = s.GetString();
                return subject != null && subject.StartsWith(prefix, StringComparison.Ordinal) ? subject.Substring(prefix.Length) : null;
            }
            catch (Exception e) when (e is System.Text.Json.JsonException || e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        private static bool IsSafeKey(string key) =>
            key.Length > 0 && key.IndexOfAny(new[] { '/', '\\', ':' }) < 0 && !key.Contains("..") && key.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

        public const string SupersededDirectoryName = ".superseded-scenarios";

        /// <summary>
        /// ⭐ CE-4360 (docs/DESIGN_Content_Layout.md §6, b) — a scenario FILED in a sub-folder of the source tree (<c>demos/air/x</c>, <paramref name="rel"/> has a
        /// <c>/</c>) whose old TOP-LEVEL copy (<c>scenarios/x</c>) survives in the NAS from before the move would win the lookup (the top level wins) and shadow the
        /// filed one. So the seed moves that stale top-level copy ASIDE (to <see cref="SupersededDirectoryName"/>, never deleted — an unsaved edit stays
        /// recoverable). ⛔ Only when the source has the leaf FILED (a leaf is unique, so the top-level folder is the old home of this very scenario); a top-level
        /// scenario the source does not file is user-made content and is never touched.
        /// </summary>
        private static void MoveAsideStaleTopLevelCopy(string nasRoot, string nasScenarios, string rel)
        {
            var slash = rel.LastIndexOf('/');
            if (slash <= 0) return;
            var leaf = rel.Substring(slash + 1);
            var stale = Path.Combine(nasScenarios, leaf);
            if (!File.Exists(Path.Combine(stale, MarkerFileName))) return;
            var aside = Path.Combine(nasRoot, SupersededDirectoryName, leaf);
            try
            {
                if (Directory.Exists(aside)) Directory.Delete(aside, recursive: true);
                Directory.CreateDirectory(Path.GetDirectoryName(aside)!);
                Directory.Move(stale, aside);
            }
            catch (IOException) { /* another host's seed is moving it right now — it is gone or will be */ }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// The scenario-only overlay — every curated name of <paramref name="sourceRoot"/> into <paramref name="workingRoot"/>, force-overwriting only
        /// those names. Returns the curated relative paths copied.
        /// </summary>
        public static IReadOnlyList<string> SeedFrom(string sourceRoot, string workingRoot)
        {
            var copied = new List<string>();
            foreach (var rel in CuratedRelPaths(sourceRoot))
            {
                CopyTree(Path.Combine(sourceRoot, rel), Path.Combine(workingRoot, rel), rel, null);
                copied.Add(rel);
            }
            return copied;
        }

        /// <summary>
        /// The curated relative paths under <paramref name="root"/> — every folder that contains a <see cref="MarkerFileName"/>, forward-slash
        /// normalized and ordinally sorted. Supports nesting (e.g. <c>Combat/Ambush</c>), matching the runtime enumerator.
        /// </summary>
        public static IReadOnlyList<string> CuratedRelPaths(string root)
        {
            if (!Directory.Exists(root)) return Array.Empty<string>();

            var rels = new List<string>();
            foreach (var marker in Directory.EnumerateFiles(root, MarkerFileName, SearchOption.AllDirectories))
            {
                var dir = Path.GetDirectoryName(marker);
                if (dir is null) continue;
                var rel = Path.GetRelativePath(root, dir).Replace('\\', '/');
                if (rel != ".") rels.Add(rel);
            }
            rels.Sort(StringComparer.Ordinal);
            return rels;
        }

        /// <summary>
        /// Copy a folder (all its files, recursively) from <paramref name="src"/> to <paramref name="dst"/>, each file by
        /// <see cref="ReplaceIfDifferent"/>. Creates <paramref name="dst"/> and any subdirectories; never deletes. ⛔ Skips the temp files the
        /// atomic write itself leaves beside a target (<c>*.tmp</c>), and ⛔ CE-4818 a held lock file (<c>*.lock</c>, e.g. the terrain importer's
        /// <c>.&lt;name&gt;.import.lock</c>, held <c>FileShare.None</c> for a whole import): a lock is not content, and reading it while held threw and
        /// killed every host that started during an import. Appends the label-relative path of every file WRITTEN to
        /// <paramref name="written"/> when given.
        /// </summary>
        public static void CopyTree(string src, string dst, string label, List<string>? written)
        {
            Directory.CreateDirectory(dst);
            foreach (var file in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
            {
                if (file.EndsWith(".tmp", StringComparison.Ordinal) || file.EndsWith(".lock", StringComparison.Ordinal)) continue;
                var rel = Path.GetRelativePath(src, file);
                var target = Path.Combine(dst, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (ReplaceIfDifferent(file, target))
                    written?.Add(label + "/" + rel.Replace('\\', '/'));
            }
        }

        /// <summary>
        /// ⭐ CE-1365 — the NAS root is SHARED (every editor and test host on the machine seeds the same one), so a copy must never be
        /// seen half-written: identical bytes are left alone (returns <c>false</c>), anything else is written to a unique temp file beside the
        /// target and RENAMED over it (atomic on one volume; returns <c>true</c>). ⛔ Was <c>File.Copy(overwrite)</c> in place — two parallel seeds
        /// raced on <c>golden.json</c> and a reader between them read a truncated file.
        /// </summary>
        private static bool ReplaceIfDifferent(string source, string target)
        {
            var bytes = File.ReadAllBytes(source);
            try
            {
                if (File.Exists(target) && File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes)) return false;
            }
            catch (IOException) { /* being replaced right now — write our own copy below */ }
            // ⭐ CE-4756 — the ONE atomic write (a unique temp: two hosts may seed one NAS at once); compare-first stays here
            Fdp.Core.IO.AtomicFile.WriteAllBytes(target, bytes, uniqueTemp: true);
            return true;
        }
    }
}

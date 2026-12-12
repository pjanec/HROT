using System.Text.Json;
using Fdp.Toolkit.Orchestration;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;

namespace Hrot.Training.Tests;

/// <summary>CE-4719 — the training seed through the one <c>ContentSeed</c> (DESIGN_Training_Data_And_Rules §22).</summary>
public class SeedRails
{
    private const string Pin = "000000";
    private static readonly string[] Trainees = { "dev-trainee-1", "dev-trainee-2", "dev-trainee-3" };
    private static readonly string[] Instructors = { "dev-instructor", "dev-admin" };

    private static string RepoRoot()
    {
        string? dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "HROT.sln"))) dir = Path.GetDirectoryName(dir);
        return dir ?? throw new InvalidOperationException("HROT.sln not found above " + AppContext.BaseDirectory);
    }

    private static string RepoTraining() => Path.Combine(RepoRoot(), "training");

    private sealed class Dirs : IDisposable
    {
        public string Parent = Path.Combine(Path.GetTempPath(), "hrot-seed-" + Guid.NewGuid().ToString("N"));
        public string Source => Path.Combine(Parent, "src");
        public string Nas => Path.Combine(Parent, "nas");
        public string NasTraining => Path.Combine(Nas, "training");
        public Dirs() { Directory.CreateDirectory(Source); Directory.CreateDirectory(Nas); }
        public void Dispose() { try { Directory.Delete(Parent, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    /// <summary>A source tree holding a COPY of the real <c>&lt;repo&gt;/training/</c> (and nothing else, so the seed does not drag the repo's scenarios along).</summary>
    private static Dirs WithRepoSource()
    {
        var d = new Dirs();
        CopyDir(RepoTraining(), Path.Combine(d.Source, "training"));
        return d;
    }

    private static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            string dst = Path.Combine(to, Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(f, dst);
        }
    }

    private static JsonFolderTrainingStore StoreOf(Dirs d) => new(d.NasTraining, new FakeClock());

    // ───────────────────────────── the generator (run by hand; the committed files are what it wrote) ─────────────────────────────

    /// <summary>
    /// Regenerates <c>&lt;repo&gt;/training/</c> THROUGH THE STORE (so the files are exactly what it writes, SD-3). Remove the Skip, run it once, restore it.
    /// ⛔ Each run draws fresh salts, so the credential files change.
    /// </summary>
    [Fact(Skip = "generator — run by hand to regenerate <repo>/training/ (CE-4719, SD-3)")]
    public void Generate_RepoTrainingSeed()
    {
        string root = RepoTraining();
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        var store = new JsonFolderTrainingStore(root, new FakeClock());

        Assert.True(store.PutAreas(new AreasRecord
        {
            Areas = new[]
            {
                new AreaRecord
                {
                    Id = "navigation", Name = "Checkpoint navigation", Domain = "tactics", Icon = "route",
                    Levels = new[] { new LevelRecord(1, "Basic"), new LevelRecord(2, "Qualified") },
                    Skills = new[]
                    {
                        new SkillRecord("navigation.route", "Finding the checkpoints"), new SkillRecord("navigation.pace", "Pace"),
                        new SkillRecord("navigation.discipline", "Keeping out of forbidden ground"),
                    },
                    Params = new AreaParams { Alpha = 0.3, FadeHalfLifeDays = 60, Ready = 0.8, Nearly = 0.6, RehearsalCooldownHours = 24, RetrainingRuns = 2, ValidityMonths = null },
                },
            },
        }).Ok);

        static JsonElement J(string s) => Samples.Json(s);
        const string readyOrReleased = """{ "anyOf": [ { "proficiency": { "skillsOf": "{0}", "atLeast": "ready" } }, { "released": true } ] }""";
        Assert.Equal(1, store.PutPlan(new PlanRecord
        {
            Id = "nav-basic", Name = "Checkpoint navigation — basic course",
            Recommend = new RecommendSettings { Policy = "weakest-skill", RehearsalWhen = "ready", MaxSuggestions = 3, StaleDays = 21 }, Guided = false,
            Parts = new[]
            {
                new PlanPart
                {
                    Id = "p1", Name = "Level 1", Unlock = J("""{ "always": true }"""), Steps = new[]
                    {
                        new PlanStep { Id = "N-1", Run = new PlanRun { Scenario = "training/navigation/nav-n1-three-checkpoints" }, Unlock = J("""{ "always": true }""") },
                        new PlanStep { Id = "N-2", Run = new PlanRun { Scenario = "rehearsal/navigation/nav-n2-three-checkpoints" }, Unlock = J(readyOrReleased.Replace("{0}", "N-1")) },
                    },
                },
                new PlanPart
                {
                    Id = "p2", Name = "Level 2", Unlock = J("""{ "levelHeld": { "area": "navigation", "level": 1 } }"""), Steps = new[]
                    {
                        new PlanStep { Id = "N-3", Run = new PlanRun { Scenario = "training/navigation/nav-n3-five-checkpoints" }, Unlock = J("""{ "always": true }""") },
                        new PlanStep { Id = "N-4", Run = new PlanRun { Scenario = "rehearsal/navigation/nav-n4-five-checkpoints" }, Unlock = J(readyOrReleased.Replace("{0}", "N-3")) },
                    },
                },
            },
        }, 0).Value);

        for (int i = 0; i < Trainees.Length; i++)
        {
            Assert.Equal(1, store.PutTrainee(new TraineeRecord
            {
                Key = Trainees[i], MilitaryId = "DEV-00" + (i + 1), FirstName = "Dev", LastName = "Trainee " + (i + 1), Unit = "dev",
                Plans = new[] { "nav-basic" }, Active = true, Dev = true,
            }, 0).Value);
            Assert.Equal(1, store.SetSecret("trainee:" + Trainees[i], Pin, 0).Value);
        }
        var locked = store.Lockout("trainee:dev-trainee-3").Value!;
        Assert.Equal(2, store.PutLockout("trainee:dev-trainee-3", locked with { FailedAttempts = 5, LockedUntil = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc) }).Value);

        foreach (var (login, role) in new[] { ("dev-instructor", "instructor"), ("dev-admin", "admin") })
        {
            Assert.Equal(1, store.PutInstructor(new InstructorRecord { Login = login, Name = "Dev " + role, Role = role, Units = new[] { "dev" }, Active = true, Dev = true }, 0).Value);
            Assert.Equal(1, store.SetSecret("instructor:" + login, Pin, 0).Value);
        }
        File.Delete(Path.Combine(root, "schema.json"));   // the store writes it on the NAS at the first write; it is not part of the seed
    }

    /// <summary>
    /// ⭐ CE-3566 (§49 DM-5) — ADDS the two DEMO trainees (unit <c>demo</c>, PIN 000000) and puts <c>demo</c> in the dev instructors' scope, THROUGH THE STORE (SD-3), without
    /// touching anything else in <c>&lt;repo&gt;/training/</c> (⛔ unlike <see cref="Generate_RepoTrainingSeed"/>, which rewrites the tree). Their history is
    /// <c>training/demo/*.history.json</c> (hand-written, the MR-1 row's JSON). Remove the Skip, run it once, restore it.
    /// </summary>
    [Fact(Skip = "generator — run by hand to add the demo trainees to <repo>/training/ (CE-3566)")]
    public void Generate_DemoTrainees()
    {
        string root = RepoTraining();
        var store = new JsonFolderTrainingStore(root, new FakeClock());
        foreach (var (key, mil, first, last, plans) in DemoTrainees)
        {
            if (store.Trainee(key).Ok) continue;
            Assert.Equal(1, store.PutTrainee(new TraineeRecord { Key = key, MilitaryId = mil, FirstName = first, LastName = last, Unit = "demo", Plans = plans, Active = true, Dev = true }, 0).Value);
            Assert.Equal(1, store.SetSecret("trainee:" + key, Pin, 0).Value);
        }
        foreach (var login in Instructors)
        {
            var i = store.Instructor(login).Value!;
            if (i.Units.Contains("demo")) continue;
            Assert.True(store.PutInstructor(i with { Units = i.Units.Append("demo").ToArray() }, i.Version).Ok);
        }
        File.Delete(Path.Combine(root, "schema.json"));
    }

    /// <summary>⭐ CE-3566 — the demo trainees (key, military id, names, plans).</summary>
    private static readonly (string Key, string MilitaryId, string First, string Last, string[] Plans)[] DemoTrainees =
    {
        ("demo-trainee-1", "DEMO-001", "Alex", "Morgan", new[] { "nav-basic", "mk-basic", "dr-basic" }),
        ("demo-trainee-2", "DEMO-002", "Sam", "Rivera", new[] { "nav-basic" }),
    };

    // ───────────────────────────── the rails ─────────────────────────────

    [Fact]
    public void Seed_FreshNas()
    {
        using var d = WithRepoSource();
        var written = ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        Assert.Contains("training/areas.json", written);
        Assert.Contains("training/plans/nav-basic.json", written);
        Assert.DoesNotContain(written, w => w.Contains("attempts") || w.Contains("events") || w.Contains("progress"));

        var store = StoreOf(d);
        Assert.Equal(new[] { "navigation", "marksmanship", "drone", "firecontrol" }, store.Areas().Value!.Areas.Select(a => a.Id).ToArray());   // four areas are intended (CE-4816; drone added by CE-2520; firecontrol by CE-4826 FC-1): the rails below name the one they test
        var plan = store.Plan("nav-basic").Value!;
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4" }, plan.Parts.SelectMany(p => p.Steps).Select(s => s.Id).ToArray());
        Assert.Equal(Trainees.Concat(DemoTrainees.Select(d => d.Key)).OrderBy(x => x, StringComparer.Ordinal), store.Trainees(includeDeleted: false).Select(t => t.Key).OrderBy(x => x, StringComparer.Ordinal));   // ⭐ CE-3566 — and the two demo trainees
        Assert.All(DemoTrainees, d => Assert.Equal("demo", store.Trainee(d.Key).Value!.Unit));   // never unit "dev": a unit view of dev does not move
        Assert.Contains("training/demo/demo-trainee-1.history.json", written);                    // the demo history SOURCE is seeded (the host applies it once)
        Assert.Equal(new[] { "nav-basic", "mk-test", "mk-basic" }, store.Trainee("dev-trainee-1").Value!.Plans);   // the seeded plans per dev trainee (navigation, then the marksmanship pair)
        Assert.Equal(new[] { "nav-basic", "mk-basic", "fc-courses" }, store.Trainee("dev-trainee-2").Value!.Plans);   // ⭐ CE-4826 — the cabin GUNNER of the fire-control feature scenarios: his courses keep attempts
        Assert.Equal(new[] { "nav-basic", "mk-basic" }, store.Trainee("dev-trainee-3").Value!.Plans);
        Assert.Equal(Instructors.OrderBy(x => x, StringComparer.Ordinal), store.Instructors().Select(i => i.Login));
        Assert.Equal("admin", store.Instructor("dev-admin").Value!.Role);
        Assert.Equal("instructor", store.Instructor("dev-instructor").Value!.Role);

        foreach (string t in Trainees) Assert.True(store.VerifySecret("trainee:" + t, Pin), t);
        foreach (var d0 in DemoTrainees) Assert.True(store.VerifySecret("trainee:" + d0.Key, Pin), d0.Key);
        foreach (string i in Instructors) Assert.Contains("demo", store.Instructor(i).Value!.Units);   // ⭐ CE-3566 — the dev instructors see the demo trainees
        foreach (string i in Instructors) Assert.True(store.VerifySecret("instructor:" + i, Pin), i);
        Assert.False(store.VerifySecret("trainee:dev-trainee-1", "111111"));

        Assert.Equal(new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc), store.Lockout("trainee:dev-trainee-3").Value!.LockedUntil);
        Assert.Null(store.Lockout("trainee:dev-trainee-1").Value!.LockedUntil);
        Assert.Empty(store.Attempts("dev-trainee-1").Value!);
    }

    [Fact]
    public void Seed_SecondStart_KeepsHistory()
    {
        using var d = WithRepoSource();
        ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        var store = StoreOf(d);

        Assert.True(store.AppendAttempt(Samples.ScenarioAttempt("a1", "dev-trainee-1")).Ok);
        Assert.True(store.AppendEvent(Samples.Event("e1", "dev-trainee-1")).Ok);
        Assert.True(store.PutProgress(Samples.Progress("dev-trainee-1"), 0).Ok);
        var dev = store.Trainee("dev-trainee-1").Value!;
        Assert.Equal(2, store.PutTrainee(dev with { Unit = "changed at run time" }, dev.Version).Value);   // a dev trainee's runtime version bump

        var second = ContentSeed.SeedTreeFrom(d.Source, d.Nas);

        Assert.Equal("a1", store.Attempts("dev-trainee-1").Value!.Single().Id);
        Assert.Equal("e1", store.Events("dev-trainee-1").Value!.Single().Id);
        Assert.True(store.Progress("dev-trainee-1").Ok);
        var back = store.Trainee("dev-trainee-1").Value!;
        Assert.Equal("dev", back.Unit);                      // a dev file is refreshed from the seed, runtime change and version bump included
        Assert.Equal(dev.Version, back.Version);
        Assert.Contains("training/trainees/dev-trainee-1.json", second);
        Assert.DoesNotContain(second, w => w.Contains("attempts") || w.Contains("events") || w.Contains("progress"));
        Assert.True(store.VerifySecret("trainee:dev-trainee-1", Pin));
    }

    /// <summary>⭐ CE-3567 PE-6 — the repo plans seed the NAS's PUBLISHED plan only when it is absent (the app owns it), and ALWAYS land in <c>plans/installed/</c> (the release's copy, replaced when different).
    /// 🔴 Red-proof (compiles): the seed copying <c>plans/*.json</c> over an existing one again (<c>ReplaceIfDifferent</c> on the published path) ⇒ the in-app edit is wiped ⇒ red.</summary>
    [Fact]
    public void Seed_Plans_CopiedOnlyWhenAbsent_InstalledAlways()
    {
        using var d = WithRepoSource();
        var first = ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        Assert.Contains("training/plans/nav-basic.json", first);
        Assert.Contains("training/plans/installed/nav-basic.json", first);
        var store = StoreOf(d);
        int repoPlans = Directory.GetFiles(Path.Combine(RepoTraining(), "plans"), "*.json").Length;
        Assert.Equal(repoPlans, store.Plans().Length);                                                  // the published folder holds the repo's plans, not the installed copies
        Assert.Equal(TrainingJson.Serialize(store.Plan("nav-basic").Value!), TrainingJson.Serialize(store.Installed("nav-basic").Value!));   // identical on a fresh NAS

        // an Admin edits a published plan in the app …
        var live = store.Plan("nav-basic").Value!;
        Assert.True(store.PutPlan(live with { Name = "Edited in the app" }, live.Version).Ok);
        // … and the next release ships a changed nav-basic and a brand-new plan
        string src = Path.Combine(d.Source, "training", "plans");
        File.WriteAllText(Path.Combine(src, "nav-basic.json"), File.ReadAllText(Path.Combine(src, "nav-basic.json")).Replace("Checkpoint navigation — basic course", "The release's name"));
        File.WriteAllText(Path.Combine(src, "nav-new.json"), File.ReadAllText(Path.Combine(src, "nav-basic.json")).Replace("\"id\": \"nav-basic\"", "\"id\": \"nav-new\""));

        var second = ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        Assert.Equal("Edited in the app", store.Plan("nav-basic").Value!.Name);                         // never over an edit
        Assert.Equal("The release's name", store.Installed("nav-basic").Value!.Name);                   // the release's copy is always current
        Assert.DoesNotContain("training/plans/nav-basic.json", second);
        Assert.Contains("training/plans/installed/nav-basic.json", second);
        Assert.Contains("training/plans/nav-new.json", second);                                         // a plan the NAS does not have yet is published from the repo
        Assert.Equal("nav-new", store.Plan("nav-new").Value!.Id);
        Assert.Equal(repoPlans + 1, store.Plans().Length);

        var third = ContentSeed.SeedTreeFrom(d.Source, d.Nas);                                          // idempotent
        Assert.DoesNotContain(third, w => w.Contains("/plans/"));
    }

    [Fact]
    public void Seed_NeverTouchesARealTrainee()
    {
        using var d = WithRepoSource();
        // a source that also carries a NON-dev trainee and credential: they must never reach the NAS
        File.WriteAllText(Path.Combine(d.Source, "training", "trainees", "real-1.json"), TrainingJson.Serialize(Samples.Trainee("real-1") with { Dev = false, Version = 1 }));
        string credDir = Path.Combine(d.Source, "training", "private", "credentials", "trainee");
        File.Copy(Path.Combine(credDir, "dev-trainee-1.json"), Path.Combine(credDir, "real-1.json"));
        File.WriteAllText(Path.Combine(credDir, "real-1.json"), File.ReadAllText(Path.Combine(credDir, "real-1.json")).Replace("trainee:dev-trainee-1", "trainee:real-1"));

        // the NAS already holds a REAL trainee (dev: false) under the SAME key as a source dev file, with his own credential
        var store = StoreOf(d);
        Assert.True(store.PutTrainee(Samples.Trainee("dev-trainee-1") with { Dev = false, Unit = "real unit" }, 0).Ok);
        Assert.True(store.SetSecret("trainee:dev-trainee-1", "135790", 0).Ok);
        string traineeFile = Path.Combine(d.NasTraining, "trainees", "dev-trainee-1.json");
        string credFile = Path.Combine(d.NasTraining, "private", "credentials", "trainee", "dev-trainee-1.json");
        byte[] t0 = File.ReadAllBytes(traineeFile), c0 = File.ReadAllBytes(credFile);

        var written = ContentSeed.SeedTreeFrom(d.Source, d.Nas);

        Assert.Equal(t0, File.ReadAllBytes(traineeFile));
        Assert.Equal(c0, File.ReadAllBytes(credFile));
        Assert.True(store.VerifySecret("trainee:dev-trainee-1", "135790"));
        Assert.False(store.VerifySecret("trainee:dev-trainee-1", Pin));
        Assert.DoesNotContain(written, w => w.Contains("dev-trainee-1"));
        Assert.False(File.Exists(Path.Combine(d.NasTraining, "trainees", "real-1.json")));                          // a non-dev source file is not copied
        Assert.False(File.Exists(Path.Combine(d.NasTraining, "private", "credentials", "trainee", "real-1.json")));
        Assert.True(store.Trainee("dev-trainee-2").Ok);                                                              // the other dev files still arrived
        Assert.True(store.VerifySecret("trainee:dev-trainee-2", Pin));
    }

    [Fact]
    public void Seed_NeverGivesARealTraineeADevPin()
    {
        using var d = WithRepoSource();
        // real people (dev: false) under the dev keys, with NO credential yet: the seed must not hand them the dev PIN
        var store = StoreOf(d);
        Assert.True(store.PutTrainee(Samples.Trainee("dev-trainee-2") with { Dev = false }, 0).Ok);
        Assert.True(store.PutInstructor(Samples.Instructor("dev-admin") with { Dev = false }, 0).Ok);
        string tCred = Path.Combine(d.NasTraining, "private", "credentials", "trainee", "dev-trainee-2.json");
        string iCred = Path.Combine(d.NasTraining, "private", "credentials", "instructor", "dev-admin.json");
        Assert.False(File.Exists(tCred)); Assert.False(File.Exists(iCred));

        var written = ContentSeed.SeedTreeFrom(d.Source, d.Nas);

        Assert.False(File.Exists(tCred)); Assert.False(File.Exists(iCred));
        Assert.False(store.VerifySecret("trainee:dev-trainee-2", Pin)); Assert.False(store.VerifySecret("instructor:dev-admin", Pin));
        Assert.DoesNotContain(written, w => w.Contains("dev-trainee-2") || w.Contains("dev-admin"));
        Assert.False(store.Trainee("dev-trainee-2").Value!.Dev);
        Assert.True(store.VerifySecret("trainee:dev-trainee-1", Pin));   // the dev subjects that are not taken still get theirs
    }

    [Fact]
    public void Seed_RepoTreeIsValid()
    {
        string root = RepoTraining();
        Assert.True(Directory.Exists(root), root);
        foreach (string forbidden in new[] { "attempts", "events", "progress", "index" })
            Assert.False(Directory.Exists(Path.Combine(root, forbidden)), forbidden + " must not be in the repository");

        var devSubjects = new HashSet<string>(); var credentials = new List<(string Kind, string Key, byte[] Bytes)>();
        var demoHistories = new List<(string Rel, byte[] Bytes)>();
        int files = 0;
        foreach (string f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            files++;
            string rel = Path.GetRelativePath(root, f).Replace('\\', '/');
            byte[] bytes = File.ReadAllBytes(f);
            Assert.EndsWith(".json", rel);
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, rel + " has a BOM");
            Assert.DoesNotContain("\"000000\"", System.Text.Encoding.UTF8.GetString(bytes));                          // no clear PIN in git

            // "the exact shape TrainingJson writes": read it into its record and write it back byte-identical
            static void Same<T>(string rel, byte[] bytes, Action<T>? check = null)
            {
                var rec = TrainingJson.FromBytes<T>(bytes);
                Assert.NotNull(rec);
                Assert.Equal(bytes, TrainingJson.ToBytes(rec));
                check?.Invoke(rec!);
            }
            if (rel == "areas.json") Same<AreasRecord>(rel, bytes, a => Assert.Contains(a.Areas, x => x.Id == "navigation"));
            else if (rel.StartsWith("plans/"))
                Same<PlanRecord>(rel, bytes, p =>
                {
                    Assert.Equal(Path.GetFileNameWithoutExtension(rel), p.Id);
                    foreach (var part in p.Parts)
                    {
                        Assert.True(UnlockParser.ParseOptional(part.Unlock).Ok, rel + " part " + part.Id);
                        foreach (var s in part.Steps) Assert.True(UnlockParser.ParseOptional(s.Unlock).Ok, rel + " step " + s.Id);
                    }
                });
            else if (rel.StartsWith("trainees/"))
                Same<TraineeRecord>(rel, bytes, t => { Assert.Equal(Path.GetFileNameWithoutExtension(rel), t.Key); if (t.Dev) devSubjects.Add("trainee:" + t.Key); });
            else if (rel.StartsWith("instructors/"))
                Same<InstructorRecord>(rel, bytes, i => { Assert.Equal(Path.GetFileNameWithoutExtension(rel), i.Login); if (i.Dev) devSubjects.Add("instructor:" + i.Login); });
            else if (rel.StartsWith("private/credentials/trainee/") || rel.StartsWith("private/credentials/instructor/"))
                credentials.Add((rel.Split('/')[2], Path.GetFileNameWithoutExtension(rel), bytes));
            else if (rel == EquipmentCatalog.StationsPath) Same<StationsFile>(rel, bytes);          // ⭐ CE-4730 — the dev stations (EquipmentRails validates them)
            else if (rel == EquipmentCatalog.ReplicasPath) Same<ReplicasFile>(rel, bytes);          // ⭐ CE-4730 — the dev replicas
            else if (rel.StartsWith("demo/") && rel.EndsWith(".history.json"))                       // ⭐ CE-3566 — a demo history: the MR-1 row's JSON, for a DEV trainee (checked below)
                demoHistories.Add((rel, bytes));
            else Assert.Fail("unexpected file in the training seed: " + rel);
        }
        Assert.True(files >= 10);

        // credentials: the store's shape (PBKDF2, 600 000 iterations, salt + hash), named for a DEV subject that exists
        Assert.Equal(7, credentials.Count);   // ⭐ CE-3566 — 3 dev trainees + 2 demo trainees + 2 instructors
        Assert.Equal(2, demoHistories.Count);
        foreach (var (rel, bytes) in demoHistories)
        {
            using var doc = JsonDocument.Parse(bytes);
            Assert.Contains("trainee:" + doc.RootElement.GetProperty("trainee").GetString(), devSubjects);   // a demo history is only ever for a DEV trainee
        }
        foreach (var (kind, key, bytes) in credentials)
        {
            using var doc = JsonDocument.Parse(bytes);
            var e = doc.RootElement;
            Assert.Equal($"{kind}:{key}", e.GetProperty("subject").GetString());
            Assert.Contains(e.GetProperty("subject").GetString()!, devSubjects);
            Assert.Equal("PBKDF2-SHA256", e.GetProperty("algorithm").GetString());
            Assert.Equal(600000, e.GetProperty("iterations").GetInt32());
            Assert.Equal(16, Convert.FromBase64String(e.GetProperty("salt").GetString()!).Length);
            Assert.Equal(32, Convert.FromBase64String(e.GetProperty("hash").GetString()!).Length);
            Assert.True(e.GetProperty("version").GetInt32() >= 1);
        }
    }

    /// <summary>
    /// ⭐ CE-4826 (FC-S3) — every step of every seeded plan RESOLVES: its scenario file exists; an episode step's course macro exists with a header <c>training</c> block, its host exists with a valid
    /// <c>Training</c> block of the SAME area and kind, and every evaluation library either names (the course's site <c>MemberEvaluation</c>, the host's trainee evaluation) exists and carries the
    /// macro <c>Training</c> block a trainee library needs (a missing one REFUSES the check-in). 🔴 Mutation: a step naming a course or host that is not in the tree ⇒ red.
    /// </summary>
    [Fact]
    public void Seed_EveryPlanStep_ResolvesItsEpisodeHostAndEvaluationLibraries()
    {
        string repo = RepoRoot();
        int steps = 0;
        static JsonElement? Prop(JsonElement e, string name) { foreach (var p in e.EnumerateObject()) if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value; return null; }
        JsonDocument Load(string rel) { string f = Path.Combine(repo, rel.Replace('/', Path.DirectorySeparatorChar)); Assert.True(File.Exists(f), rel + " does not exist"); return JsonDocument.Parse(File.ReadAllBytes(f)); }
        void Library(string lib, string owner)
        {
            string rel = lib.TrimEnd('/') + "/Default/scenario.json";
            if (!File.Exists(Path.Combine(repo, rel))) rel = lib.TrimEnd('/') + "/scenario.json";
            string f = Path.Combine(repo, rel);
            Assert.True(File.Exists(f), $"{owner}: the evaluation library {lib} has no file");
            var parsed = TrainingBlocks.ParseMacroDocument(rel, File.ReadAllBytes(f));
            Assert.True(parsed.Ok, $"{owner}: {lib} is not a trainee library: {parsed.Refusal?.Message}");
        }
        void Libraries(JsonDocument doc, string owner)
        {
            if (Prop(doc.RootElement, "entities") is not { ValueKind: JsonValueKind.Object } ents) return;
            foreach (var e in ents.EnumerateObject())
            {
                if (Prop(e.Value, "Behavior") is not { ValueKind: JsonValueKind.Object } b || Prop(b, "Name")?.GetString() != "MemberEvaluation" || Prop(b, "Params") is not { } prm) continue;
                JsonElement pe = prm;
                using var inner = prm.ValueKind == JsonValueKind.String ? JsonDocument.Parse(prm.GetString()!) : null;
                if (inner is not null) pe = inner.RootElement;
                if (Prop(pe, "library")?.GetString() is { Length: > 0 } lib) Library(lib, owner);
            }
        }
        foreach (string f in Directory.EnumerateFiles(Path.Combine(RepoTraining(), "plans"), "*.json"))
        {
            var plan = TrainingJson.FromBytes<PlanRecord>(File.ReadAllBytes(f))!;
            foreach (var step in plan.Parts.SelectMany(x => x.Steps))
            {
                steps++;
                string owner = $"{plan.Id}/{step.Id}";
                string? scenario = step.Run?.Scenario ?? step.Scenario;
                if (scenario is not null) { using var sd = Load("scenarios/" + scenario + "/scenario.json"); }
                if (step.Run?.Episode is not { } episode) continue;
                using var course = Load("macros/" + episode + "/scenario.json");
                var ctr = Prop(course.RootElement, "header") is { } ch ? Prop(ch, "training") : null;
                Assert.True(ctr is { ValueKind: JsonValueKind.Object }, owner + ": the course " + episode + " has no header training block");
                Libraries(course, owner + " course " + episode);
                Assert.False(string.IsNullOrEmpty(step.Run.Host), owner + ": an episode step names its host");
                using var host = Load("scenarios/" + step.Run.Host + "/scenario.json");
                var htr = TrainingBlocks.ParseScenario(Prop(host.RootElement, "header") is { } hh ? Prop(hh, "training") : null, step.Run.Host!);
                Assert.True(htr.Ok, $"{owner}: host {step.Run.Host}: {htr.Refusal?.Message}");
                Assert.Equal(Prop(ctr!.Value, "area")!.Value.GetString(), htr.Value!.Area);                                  // one area for the course and its host
                Assert.Equal(Prop(ctr.Value, "kind")!.Value.GetString(), htr.Value.Kind);                                     // a rehearsal course on a rehearsal host
                Libraries(host, owner + " host " + step.Run.Host);
            }
        }
        Assert.True(steps >= 11, "the seeded plans have steps: " + steps);
    }

    /// <summary>⭐ CE-4730 (§22 SD-6) — the EQUIPMENT files reach a NAS that has none (the editor's catalogue then knows the dev stations), and an INSTALLER'S
    /// file is never overwritten by a later seed. 🔴 Mutation: the "only when absent" check dropped ⇒ the installer's edit is lost ⇒ red.</summary>
    [Fact]
    public void Seed_Equipment_OnlyWhenAbsent_NeverOverTheInstallers()
    {
        using var d = WithRepoSource();
        ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        string stations = Path.Combine(d.NasTraining, EquipmentCatalog.StationsPath), replicas = Path.Combine(d.NasTraining, EquipmentCatalog.ReplicasPath);
        Assert.True(File.Exists(stations)); Assert.True(File.Exists(replicas));
        Assert.Equal(File.ReadAllBytes(Path.Combine(d.Source, "training", EquipmentCatalog.StationsPath)), File.ReadAllBytes(stations));
        File.WriteAllText(stations, "{ \"schemaVersion\": 1, \"stations\": [] }");   // the installer's own file
        ContentSeed.SeedTreeFrom(d.Source, d.Nas);
        Assert.Equal("{ \"schemaVersion\": 1, \"stations\": [] }", File.ReadAllText(stations));
    }
}

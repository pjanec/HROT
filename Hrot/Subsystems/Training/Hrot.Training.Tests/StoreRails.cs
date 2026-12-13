using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Hrot.Training.Contracts;

namespace Hrot.Training.Tests;

/// <summary>CE-4716 — the store's rails (DESIGN_Training_Data_And_Rules §19). Each test has its own temp folder.</summary>
public class StoreRails
{
    private const string Subject = "trainee:7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90";
    private const string Pin = "90743158";

    [Fact]
    public void Pin_Never_Readable()
    {
        using var t = new TempStore();
        Assert.True(t.Store.PutTrainee(Samples.Trainee(), 0).Ok);
        Assert.Equal(1, t.Store.SetSecret(Subject, Pin, 0).Value);

        Assert.True(t.Store.VerifySecret(Subject, Pin));
        Assert.False(t.Store.VerifySecret(Subject, "11223344"));
        Assert.False(t.Store.VerifySecret("trainee:nobody", Pin));

        var files = t.AllFiles().ToList();
        Assert.Contains(files, f => f.Contains("credentials"));
        foreach (string f in files)
            Assert.DoesNotContain(Pin, File.ReadAllText(f));

        // by the type system: no public member of either assembly exposes a salt or a hash, and the credential type is not public
        var assemblies = new[] { typeof(JsonFolderTrainingStore).Assembly, typeof(TrainingJson).Assembly };
        var secretName = new Regex("salt|^(password|secret|pin|credential)?hash$", RegexOptions.IgnoreCase);
        foreach (var asm in assemblies)
            foreach (var type in asm.GetExportedTypes())
                foreach (var m in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    Assert.False(secretName.IsMatch(m.Name), $"{type.FullName}.{m.Name} exposes a secret-shaped member");

        Assert.False(typeof(JsonFolderTrainingStore).Assembly.GetType("Hrot.Training.CredentialFile")!.IsPublic);
        Assert.DoesNotContain(typeof(ITrainingStore).GetMethods().Select(m => m.ReturnType.ToString()), n => n.Contains("CredentialFile"));
        Assert.Null(typeof(LockoutState).GetProperty("Hash"));
    }

    [Fact]
    public void Secret_TraineeAndInstructor_NeverShare()
    {
        using var t = new TempStore();
        Assert.Equal(1, t.Store.SetSecret("trainee:abc123", "111111", 0).Value);
        Assert.Equal(1, t.Store.SetSecret("instructor:abc123", "222222", 0).Value);
        Assert.True(t.Store.VerifySecret("trainee:abc123", "111111"));
        Assert.False(t.Store.VerifySecret("trainee:abc123", "222222"));
        Assert.True(t.Store.VerifySecret("instructor:abc123", "222222"));
        Assert.False(t.Store.VerifySecret("instructor:abc123", "111111"));
        Assert.Equal(2, t.AllFiles().Count(f => f.Contains("credentials")));

        // defence in depth: a file whose stored subject is not the requested one is not served
        string tf = Path.Combine(t.Root, "private", "credentials", "trainee", "abc123.json");
        string forged = File.ReadAllText(tf).Replace("trainee:abc123", "instructor:abc123");
        File.WriteAllText(tf, forged);
        Assert.False(t.Store.VerifySecret("trainee:abc123", "111111"));
        Assert.Equal(RefusalCode.NotFound, t.Store.Lockout("trainee:abc123").Refusal!.Code);
        Assert.Equal(RefusalCode.NotFound, t.Store.PutLockout("trainee:abc123", new LockoutState(1, null, 1)).Refusal!.Code);
        Assert.Equal(RefusalCode.NotFound, t.Store.SetSecret("trainee:abc123", "333333", 1).Refusal!.Code);
    }

    [Fact]
    public void Pin_Rules_And_Lockout()
    {
        using var t = new TempStore();
        Assert.Equal(RefusalCode.InvalidInput, t.Store.SetSecret(Subject, "12345", 0).Refusal!.Code);   // too short
        Assert.Equal(RefusalCode.InvalidInput, t.Store.SetSecret(Subject, "12345a", 0).Refusal!.Code);  // not all digits
        Assert.Equal(RefusalCode.InvalidInput, t.Store.SetSecret("someone:x", Pin, 0).Refusal!.Code);   // unknown subject kind
        Assert.False(t.AllFiles().Any());

        t.Store.SetSecret(Subject, Pin, 0);
        var lo = t.Store.Lockout(Subject).Value!;
        Assert.Equal(new LockoutState(0, null, 1), lo);
        var until = t.Clock.UtcNow.AddMinutes(5);
        Assert.Equal(2, t.Store.PutLockout(Subject, lo with { FailedAttempts = 3, LockedUntil = until }).Value);
        Assert.Equal(RefusalCode.StaleWrite, t.Store.PutLockout(Subject, lo).Refusal!.Code);
        Assert.Equal(new LockoutState(3, until, 2), t.Store.Lockout(Subject).Value);
        Assert.Equal(RefusalCode.StaleWrite, t.Store.SetSecret(Subject, "55667788", 1).Refusal!.Code);
        Assert.Equal(3, t.Store.SetSecret(Subject, "55667788", 2).Value);
        Assert.Equal(0, t.Store.Lockout(Subject).Value!.FailedAttempts);   // a new PIN clears the lockout
        Assert.True(t.Store.VerifySecret(Subject, "55667788"));
        Assert.False(t.Store.VerifySecret(Subject, Pin));
    }

    [Fact]
    public void Deleted_Trainee()
    {
        using var t = new TempStore();
        var tr = Samples.Trainee();
        Assert.Equal(1, t.Store.PutTrainee(tr, 0).Value);
        Assert.True(t.Store.AppendAttempt(Samples.ScenarioAttempt("a1", tr.Key)).Ok);
        Assert.True(t.Store.AppendEvent(Samples.Event("e1", tr.Key)).Ok);
        Assert.Single(t.Store.Trainees(includeDeleted: false));

        t.Clock.Advance(TimeSpan.FromHours(10));
        Assert.Equal(2, t.Store.MarkDeleted(tr.Key, "instructor:novak.p", 1).Value);
        Assert.Empty(t.Store.Trainees(includeDeleted: false));
        var shown = Assert.Single(t.Store.Trainees(includeDeleted: true));
        Assert.Equal(new DeletedStamp(t.Clock.UtcNow, "instructor:novak.p"), shown.Deleted);
        Assert.Single(t.Store.Attempts(tr.Key).Value!);
        var ev = t.Store.Events(tr.Key).Value!;
        Assert.Equal(new[] { "release", "deactivate" }, ev.Select(e => e.Kind).ToArray());
        Assert.Equal(RefusalCode.Deleted, t.Store.MarkDeleted(tr.Key, "x", 2).Refusal!.Code);
        Assert.Equal(RefusalCode.StaleWrite, t.Store.Restore(tr.Key, "x", 1).Refusal!.Code);

        // a plain put cannot bring him back
        Assert.True(t.Store.PutTrainee(shown with { Deleted = null, Unit = "3coy" }, 2).Ok);
        Assert.NotNull(t.Store.Trainee(tr.Key).Value!.Deleted);

        t.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(4, t.Store.Restore(tr.Key, "instructor:novak.p", 3).Value);
        Assert.Single(t.Store.Trainees(includeDeleted: false));
        Assert.Null(t.Store.Trainee(tr.Key).Value!.Deleted);
        Assert.Equal(new[] { "release", "deactivate", "restore" }, t.Store.Events(tr.Key).Value!.Select(e => e.Kind).ToArray());
        Assert.Single(t.Store.Attempts(tr.Key).Value!);
    }

    [Fact]
    public void Plan_Versioning()
    {
        using var t = new TempStore();
        Assert.Equal(1, t.Store.PutPlan(Samples.Plan(), 0).Value);
        var v1 = t.Store.Plan("nav-basic").Value!;
        Assert.Equal(1, v1.Version);

        Assert.True(t.Store.AppendAttempt(Samples.ScenarioAttempt("a1", "t1", planVersion: v1.Version)).Ok);

        Assert.Equal(2, t.Store.PutPlan(v1 with { Name = "Renamed" }, 1).Value);
        Assert.Equal(2, t.Store.Plan("nav-basic").Value!.Version);
        Assert.Equal(1, t.Store.Attempts("t1").Value!.Single().Plan.Version);   // history keeps the version it was made under

        string path = Path.Combine(t.Root, "plans", "nav-basic.json");
        string before = File.ReadAllText(path);
        var stale = t.Store.PutPlan(v1 with { Name = "Lost edit" }, 1);
        Assert.Equal(RefusalCode.StaleWrite, stale.Refusal!.Code);
        Assert.Equal(before, File.ReadAllText(path));
        Assert.Single(t.Store.Plans());
    }

    [Fact]
    public void Formats_Invariant()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture; var ui = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("cs-CZ");
            Assert.Equal(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);   // the culture really is Czech

            using var t = new TempStore();
            var tr = Samples.Trainee();
            var started = new DateTime(2026, 11, 29, 14, 2, 11, 250, DateTimeKind.Utc);
            Assert.True(t.Store.AppendAttempt(Samples.ScenarioAttempt("a1", tr.Key, started: started)).Ok);
            Assert.True(t.Store.AppendAttempt(Samples.EpisodeAttempt("a2", tr.Key)).Ok);
            Assert.True(t.Store.AppendEvent(Samples.Event("e1", tr.Key, started)).Ok);
            Assert.True(t.Store.PutTrainee(tr, 0).Ok);
            Assert.True(t.Store.PutInstructor(Samples.Instructor(), 0).Ok);
            Assert.True(t.Store.PutPlan(Samples.Plan(), 0).Ok);
            Assert.True(t.Store.PutAreas(Samples.Areas()).Ok);
            Assert.True(t.Store.PutProgress(Samples.Progress(tr.Key), 0).Ok);
            Assert.True(t.Store.SetSecret(Subject, Pin, 0).Ok);

            // every record kind round-trips equal (compared as the one canonical text, since records hold arrays)
            static string J<T>(T v) => TrainingJson.Serialize(v);
            Assert.Equal(J(Samples.ScenarioAttempt("a1", tr.Key, started: started)), J(t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a1")));
            Assert.Equal(J(Samples.EpisodeAttempt("a2", tr.Key)), J(t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2")));
            Assert.IsType<EpisodeRunStamp>(t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2").Run);
            var stamp = Assert.IsType<EpisodeRunStamp>(t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2").Run);
            Assert.Equal(7, stamp.Variant); Assert.Equal(Guid.Parse("5a170000-0000-4000-8000-000000000042"), stamp.DrawSeed);   // ⭐ CE-2515 B — the draw round-trips the store's JSON
            Assert.Equal("gamepad", t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2").Input);   // ⭐ CE-2514 (DT4-5) — the input kind round-trips the store
            Assert.Equal(new[] { "drone.link-loss", "drone.wind-gust" }, t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2").Malfunctions);   // ⭐ CE-2515 C — the kinds met round-trip the store
            Assert.Equal("keyboard on a stick step", t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a2").Uncounted);                      // ⭐ CE-2514 DT4-6 — and why it does not count
            Assert.Empty(t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a1").Malfunctions);                                                // an attempt without them (an old record) reads empty
            Assert.Equal("", t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a1").Uncounted);
            Assert.Equal("", t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a1").Input);          // ... and an attempt that never had one reads ""
            Assert.Equal(J(Samples.Event("e1", tr.Key, started)), J(t.Store.Events(tr.Key).Value![0]));
            Assert.Equal(J(Samples.Trainee() with { Version = 1 }), J(t.Store.Trainee(tr.Key).Value!));
            Assert.Equal(J(Samples.Instructor() with { Version = 1 }), J(t.Store.Instructor("novak.p").Value!));
            Assert.Equal(J(Samples.Plan() with { Version = 1 }), J(t.Store.Plan("nav-basic").Value!));
            Assert.Equal(J(Samples.Areas()), J(t.Store.Areas().Value!));
            Assert.Equal(J(Samples.Progress(tr.Key) with { Version = 1 }), J(t.Store.Progress(tr.Key).Value!));
            var a1r = t.Store.Attempts(tr.Key).Value!.Single(a => a.Id == "a1");
            Assert.Equal(started, a1r.StartedUtc);
            Assert.Equal(DateTimeKind.Utc, a1r.StartedUtc.Kind);

            // the written files: decimal points, no decimal comma, every time ends in Z
            var time = new Regex(@"""\d{4}-\d{2}-\d{2}T[0-9:.]+(?<z>Z?)""");
            int times = 0;
            foreach (string f in t.AllFiles())
            {
                string text = File.ReadAllText(f);
                Assert.DoesNotMatch(@"\d,\d", text);
                foreach (Match m in time.Matches(text)) { Assert.Equal("Z", m.Groups["z"].Value); times++; }
                Assert.False(text.Length > 0 && text[0] == '﻿', "no BOM");
            }
            Assert.True(times >= 8);
            string a1 = File.ReadAllText(t.AllFiles().First(f => f.EndsWith("a1.json")));
            Assert.Contains("448.6", a1);
            Assert.Contains("\"startedUtc\": \"2026-11-29T14:02:11.25Z\"", a1);
            Assert.Contains("\"outcome\": \"noGo\"", a1);
            Assert.Contains("\"kind\": \"scenario\"", a1);
            Assert.Contains("10.5", File.ReadAllText(t.AllFiles().First(f => f.EndsWith("nav-basic.json"))));

            // a non-UTC time is refused at write, and nothing is written for it
            var local = Samples.ScenarioAttempt("a3", tr.Key) with { StartedUtc = DateTime.SpecifyKind(Samples.T0, DateTimeKind.Local) };
            Assert.Throws<InvalidOperationException>(() => t.Store.AppendAttempt(local));
            Assert.DoesNotContain(t.AllFiles(), f => f.EndsWith("a3.json") || f.EndsWith(".tmp"));
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = culture; System.Globalization.CultureInfo.CurrentUICulture = ui; }
    }

    [Fact]
    public void Store_StaleWrite()
    {
        using var t = new TempStore();
        var tr = Samples.Trainee();
        for (int v = 0; v < 4; v++) Assert.Equal(v + 1, t.Store.PutTrainee(tr with { Unit = "u" + v }, v).Value);
        var readA = t.Store.Trainee(tr.Key).Value!; var readB = t.Store.Trainee(tr.Key).Value!;
        Assert.Equal(4, readA.Version);

        Assert.Equal(5, t.Store.PutTrainee(readA with { Unit = "first" }, 4).Value);
        string path = Path.Combine(t.Root, "trainees", tr.Key + ".json");
        string afterFirst = File.ReadAllText(path);
        var second = t.Store.PutTrainee(readB with { Unit = "second" }, 4);
        Assert.False(second.Ok);
        Assert.Equal(RefusalCode.StaleWrite, second.Refusal!.Code);
        Assert.Contains("version 5", second.Refusal.Message);
        Assert.Equal(afterFirst, File.ReadAllText(path));
        Assert.Equal("first", t.Store.Trainee(tr.Key).Value!.Unit);

        // 0 = create: an existing file refuses it
        Assert.Equal(RefusalCode.StaleWrite, t.Store.PutTrainee(tr, 0).Refusal!.Code);
        Assert.DoesNotContain(t.AllFiles(), f => f.EndsWith(".tmp"));
    }

    [Fact]
    public void Store_AppendOnly()
    {
        using var t = new TempStore();
        var a = Samples.ScenarioAttempt("a1", "t1");
        Assert.True(t.Store.AppendAttempt(a).Ok);
        var again = t.Store.AppendAttempt(a with { Outcome = Outcome.Go });
        Assert.Equal(RefusalCode.AlreadyExists, again.Refusal!.Code);
        Assert.Equal(Outcome.NoGo, t.Store.Attempts("t1").Value!.Single().Outcome);

        var e = Samples.Event("e1", "t1");
        Assert.True(t.Store.AppendEvent(e).Ok);
        Assert.Equal(RefusalCode.AlreadyExists, t.Store.AppendEvent(e with { Kind = "levelSet" }).Refusal!.Code);
        Assert.Equal("release", t.Store.Events("t1").Value!.Single().Kind);

        // the layout of §2: attempts/<trainee>/<yyyy of StartedUtc>/<id>.json
        Assert.True(File.Exists(Path.Combine(t.Root, "attempts", "t1", "2026", "a1.json")));
        Assert.True(File.Exists(Path.Combine(t.Root, "events", "t1", "2026", "e1.json")));
    }

    [Fact]
    public void Store_Reads_SchemaVersion1_Attempt_AsAScenarioRun()
    {
        using var t = new TempStore();
        string dir = Path.Combine(t.Root, "attempts", "t1", "2026");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "old.json"), """
        { "schemaVersion": 1, "id": "old", "trainee": "t1", "unit": "2coy", "session": "s", "station": "x",
          "plan": { "id": "nav-basic", "version": 2, "step": "N-2" },
          "scenario": { "path": "rehearsal/navigation/nav-n2", "trainingVersion": 3, "contentHash": "sha256:aa" },
          "area": "navigation", "level": 1, "kind": "rehearsal",
          "startedUtc": "2026-11-29T14:02:11Z", "endedUtc": "2026-11-29T14:09:40Z", "simSeconds": 448.6,
          "outcome": "NoGo", "endReason": "time limit", "rootScore": 0.62,
          "indicators": [ { "id": "cp", "skill": "navigation.route", "value": 2, "unit": "count", "score": 0.67, "state": "Failed" } ],
          "summary": null, "recordingRef": null }
        """);
        var a = t.Store.Attempts("t1").Value!.Single();
        var run = Assert.IsType<ScenarioRunStamp>(a.Run);
        Assert.Equal("rehearsal/navigation/nav-n2", run.Scenario.Path);
        Assert.Equal("scenario:rehearsal/navigation/nav-n2", a.RunKey);
        Assert.Equal(Outcome.NoGo, a.Outcome);
        Assert.Equal(448.6, a.Sim.End);
        Assert.Equal(VerdictSource.MemberRoot, a.VerdictSource);
    }

    [Fact]
    public void Store_OnlyTheStoreTouchesFiles()
    {
        string dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "HROT.sln"))) dir = Path.GetDirectoryName(dir)!;
        Assert.NotNull(dir);
        var io = new Regex(@"\b(System\.IO\.)?(File|Directory|FileStream|FileInfo|DirectoryInfo)\.|\bnew\s+(FileStream|FileInfo|DirectoryInfo)\b");
        int scanned = 0;
        foreach (string project in new[] { "Hrot.Training", "Hrot.Training.Contracts" })
        {
            string pdir = Path.Combine(dir, "Hrot", "Subsystems", "Training", project);
            Assert.True(Directory.Exists(pdir), pdir);
            foreach (string f in Directory.EnumerateFiles(pdir, "*.cs", SearchOption.AllDirectories))
            {
                string rel = f.Substring(pdir.Length);
                if (rel.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) || rel.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)) continue;
                scanned++;
                if (Path.GetFileName(f) is "JsonFolderTrainingStore.cs" or "AttemptSpool.cs" or "HeaderStepCatalog.cs") continue;   // the store, (CE-4721) the spool, and (CE-4725 HB-5) the header catalogue — which reads CONTENT, never the training store
                Assert.False(io.IsMatch(File.ReadAllText(f)), $"{f} touches the file system");
            }
        }
        Assert.True(scanned >= 10);
    }

    [Fact]
    public void Store_PathEscape()
    {
        using var t = new TempStore();
        foreach (string bad in new[] { "../x", "..", "a/b", "a\\b", "..\\evil", "a..b", "/abs", "", ".hidden", "a:b", "x\0y" })
        {
            Assert.Equal(RefusalCode.InvalidInput, t.Store.PutTrainee(Samples.Trainee(bad), 0).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.Trainee(bad).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.PutInstructor(Samples.Instructor(bad), 0).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.PutPlan(Samples.Plan(bad), 0).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.AppendAttempt(Samples.ScenarioAttempt("a1", bad)).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.AppendAttempt(Samples.ScenarioAttempt(bad, "t1")).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.AppendEvent(Samples.Event(bad, "t1")).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.Attempts(bad).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.Events(bad).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.Progress(bad).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.SetSecret("trainee:" + bad, Pin, 0).Refusal?.Code);
            Assert.Equal(RefusalCode.InvalidInput, t.Store.MarkDeleted(bad, "x", 1).Refusal?.Code);
            Assert.False(t.Store.VerifySecret("instructor:" + bad, Pin));
        }
        // nothing was written anywhere: not in the root, not beside it
        Assert.Empty(t.AllFiles());
        Assert.Empty(Directory.EnumerateFileSystemEntries(t.Parent, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void Store_Lists_And_Plain_Reads()
    {
        using var t = new TempStore();
        Assert.False(t.Store.Trainee("nobody").Ok);
        Assert.Equal(RefusalCode.NotFound, t.Store.Trainee("nobody").Refusal!.Code);
        Assert.Empty(t.Store.Trainees(true)); Assert.Empty(t.Store.Plans()); Assert.Empty(t.Store.Attempts("nobody").Value!);
        Assert.True(t.Store.PutAreas(Samples.Areas()).Ok);
        Assert.Equal("navigation", t.Store.Areas().Value!.Areas.Single().Id);
        Assert.True(File.Exists(Path.Combine(t.Root, "schema.json")));
        // attempts of two years are both listed, oldest first
        var tr = "t1";
        t.Store.AppendAttempt(Samples.ScenarioAttempt("late", tr, started: new DateTime(2027, 1, 2, 0, 0, 0, DateTimeKind.Utc)));
        t.Store.AppendAttempt(Samples.ScenarioAttempt("early", tr, started: new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(new[] { "early", "late" }, t.Store.Attempts(tr).Value!.Select(a => a.Id).ToArray());
        Assert.Equal(1, t.Store.PutProgress(Samples.Progress(tr), 0).Value);
        Assert.Equal(RefusalCode.StaleWrite, t.Store.PutProgress(Samples.Progress(tr), 0).Refusal!.Code);
    }

    /// <summary>⭐ CE-3567 PE-3 / PE-6 — a plan's DRAFT lives beside the published plan, versioned on its own (two Admins cannot overwrite each other), invisible to <c>Plans()</c>; the installed copy is read-only; plan events (key <c>-</c>) are listed with all the others.
    /// 🔴 Red-proof (compiles): <c>Plans()</c> reading the sub-folders too ⇒ the draft shows as a plan ⇒ red.</summary>
    [Fact]
    public void Store_Draft_VersionedBesideThePlan_InstalledReadOnly()
    {
        using var t = new TempStore();
        var s = t.Store;
        Assert.Equal(RefusalCode.NotFound, s.Draft("nav-basic").Refusal!.Code);
        Assert.Null(s.DraftSavedUtc("nav-basic"));

        Assert.Equal(1, s.PutDraft(Samples.Plan(), 0).Value);
        Assert.Equal(RefusalCode.StaleWrite, s.PutDraft(Samples.Plan(), 0).Refusal!.Code);              // a second writer that read nothing
        Assert.Equal(2, s.PutDraft(Samples.Plan() with { Name = "second" }, 1).Value);
        Assert.Equal("second", s.Draft("nav-basic").Value!.Name);
        Assert.Equal(2, s.Draft("nav-basic").Value!.Version);
        Assert.NotNull(s.DraftSavedUtc("nav-basic"));
        Assert.Empty(s.Plans());                                                                         // a draft is not a published plan
        Assert.Single(s.Drafts());

        Assert.Equal(1, s.PutPlan(Samples.Plan(), 0).Value);
        Assert.Single(s.Plans());
        Assert.Equal(RefusalCode.InvalidInput, s.PutDraft(Samples.Plan("../x"), 0).Refusal!.Code);

        Assert.True(s.DeleteDraft("nav-basic").Ok);
        Assert.Equal(RefusalCode.NotFound, s.DeleteDraft("nav-basic").Refusal!.Code);
        Assert.Single(s.Plans());                                                                        // the published plan is untouched

        Assert.Equal(RefusalCode.NotFound, s.Installed("nav-basic").Refusal!.Code);
        string dir = Path.Combine(t.Root, "plans", "installed"); Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "nav-basic.json"), TrainingJson.ToBytes(Samples.Plan() with { Name = "installed" }));
        Assert.Equal("installed", s.Installed("nav-basic").Value!.Name);
        Assert.Single(s.Plans());                                                                        // …and never listed as a plan

        // plan events belong to no trainee: key "-", listed with the rest
        Assert.True(s.AppendEvent(new ProgressEventRecord { Id = "pe-1", Trainee = "-", Utc = Samples.T0, By = "instructor:admin", Kind = "planPublish" }).Ok);
        Assert.True(s.AppendEvent(new ProgressEventRecord { Id = "te-1", Trainee = "k1", Utc = Samples.T0.AddMinutes(1), By = "instructor:admin", Kind = "release" }).Ok);
        Assert.Equal(new[] { "pe-1", "te-1" }, s.AllEvents().Value!.Select(e => e.Id).ToArray());
        Assert.Equal(new[] { "pe-1" }, s.Events("-").Value!.Select(e => e.Id).ToArray());
    }
}

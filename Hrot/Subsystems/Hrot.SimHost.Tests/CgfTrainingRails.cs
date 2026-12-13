using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using Hrot.CGF;
using Hrot.Training.Contracts;
using Hrot.Training.Http;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4761 part 2 (DESIGN_Training_Data_And_Rules §41 CL-1 / CL-3) — the CGF node's training: the ELECTED deploy server carries the training gate (a trainee check-in spawns there, as on the editor), and the training HTTP host starts
    /// only when <c>HROT_TRAINING_HTTP_PORT</c> says so. The node cannot stand up headless, so the composition <c>CgfNodeBootstrapper</c> calls — <see cref="Hrot.Training.Station.TrainingComposition.Compose"/> — is what the rails build and read
    /// (the silent-default rule: asserted on the CONSTRUCTED pack and host); a source check pins that the bootstrapper calls it.
    /// </summary>
    public sealed class CgfTrainingRails : IDisposable
    {
        private readonly string _nas = Path.Combine(Path.GetTempPath(), "cgf-training-" + Guid.NewGuid().ToString("N"));
        private readonly System.Collections.Generic.List<IDisposable> _live = new();

        public void Dispose() { foreach (var d in _live) d.Dispose(); try { Directory.Delete(_nas, true); } catch (IOException) { } }

        private Hrot.Training.Station.TrainingComposition Compose(string? port = null, string? webRoot = null)
        {
            var t = Hrot.Training.Station.TrainingComposition.Compose(new Hrot.Training.Station.TrainingCompositionOptions { NasRoot = _nas, HostRole = "cgf", NodeId = 4, NodeName = () => "cgf-4", HttpPort = port, WebRoot = webRoot });
            _live.Add(t);
            return t;
        }

        private static int FreePort() { var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); int p = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop(); return p; }

        /// <summary>The deploy-server pack the Brain composes holds THIS node's gate, over THIS node's one training host.
        /// 🔴 Red-proof (compiles): <c>ServerPack</c> building the pack without <c>training:</c> ⇒ <c>Training</c> is null ⇒ red.</summary>
        [Fact]
        public void Cgf_DeployServer_HasTheTrainingGate()
        {
            var training = Compose();
            var pack = training.ServerPack(election: null, creation: null);

            Assert.NotNull(pack.Training);
            Assert.Same(training.Gate, pack.Training);
            Assert.Same(training.Host.Service, pack.Training!.Service);                       // the gate asks the node's one host
            Assert.NotNull(training.Gate.ValidateParams);                                      // the strict device-params check (CE-4735) …
            Assert.NotNull(training.Gate.CloseEvaluation);                                     // … and the lost-station close (CE-4733) are wired, as on the editor
            Assert.Equal(new[] { "the behaviour registry is not ready" }, training.Gate.ValidateParams!("X", "{}"));   // no registry yet ⇒ refused, never waved through

            // and the bootstrapper builds its pack through it — not by hand
            string src = File.ReadAllText(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!, "Hrot/Subsystems/Hrot.CGF/CgfNodeBootstrapper.cs"));
            Assert.Contains("Training(context).ServerPack(", src);
            Assert.DoesNotContain("new Hrot.Gameplay.GameplayServerPack(", src);
        }

        /// <summary>⭐ CE-4815 C-1 — ONE gate construction: <c>new TrainingGate(</c> is written in <c>TrainingComposition</c> and nowhere else in production (the editor's former inline copy and <c>CgfTraining</c> are gone), and neither
        /// bootstrapper builds a pack by hand around a gate of its own. 🔴 Red-proof (compiles): a second <c>new Hrot.Gameplay.TrainingGate(</c> in any production file ⇒ the count is 2 ⇒ red.</summary>
        [Fact]
        public void TheTrainingGate_IsConstructedInOnePlace_TheComposition()
        {
            string root = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!;
            var hits = new System.Collections.Generic.List<string>();
            foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "Hrot"), "*.cs", SearchOption.AllDirectories))
            {
                string rel = f.Replace('\\', '/');
                if (rel.Contains("/obj/") || rel.Contains("/bin/") || rel.Contains(".Tests/") || rel.Contains("/Tests/")) continue;
                foreach (var line in File.ReadLines(f))
                    if (System.Text.RegularExpressions.Regex.IsMatch(line, @"new\s+(Hrot\.Gameplay\.)?TrainingGate\s*\(") && !line.TrimStart().StartsWith("//") && !line.TrimStart().StartsWith("///")) hits.Add(Path.GetFileName(f));
            }
            Assert.Equal(new[] { "TrainingComposition.cs" }, hits.ToArray());
        }

        [Fact]
        public void Cgf_TrainingHttp_OffByDefault()
        {
            Assert.Null(Compose().Http);                         // no env ⇒ nothing constructed, nothing listens
            Assert.Null(Compose(port: "").Http);
            Assert.Null(Compose(port: "not-a-port").Http);
            Assert.Null(Compose(port: "0").Http);
        }

        [Fact]
        public async System.Threading.Tasks.Task Cgf_TrainingHttp_StartsOnThePort()
        {
            int port = FreePort();
            string web = Path.Combine(_nas, "web"); Directory.CreateDirectory(web); File.WriteAllText(Path.Combine(web, "index.html"), "<html>APP</html>");
            var training = Compose(port: port.ToString(), webRoot: web);

            var http = Assert.IsType<TrainingHttpEndpoint>(training.Http);
            Assert.Equal(port, http.Port);
            Assert.Equal(web, http.WebRoot);
            var client = new HttpTrainingServiceClient(new Uri($"http://localhost:{port}/"));
            var r = await ((IInstructorService)client).LogInInstructorAsync("nobody", "x");
            Assert.NotEqual(RefusalCode.Unavailable, r.Refusal!.Code);                          // answered by the node's training service, over HTTP
            using var h = new System.Net.Http.HttpClient();
            Assert.Equal("<html>APP</html>", await h.GetStringAsync($"http://localhost:{port}/units/x"));   // and serves the app

            training.Dispose();                                                                    // the node's shutdown stops it
            Assert.Equal(RefusalCode.Unavailable, (await ((IInstructorService)client).LogInInstructorAsync("nobody", "x")).Refusal!.Code);
        }

        // ── ⭐ CE-3566 (DESIGN_Training_Data_And_Rules §49 DM-5…DM-7) — the demo trainees' history ─────────────────────────────

        private static string RepoRoot()
        {
            string? dir = AppContext.BaseDirectory;
            while (dir is not null && !File.Exists(Path.Combine(dir, "HROT.sln"))) dir = Path.GetDirectoryName(dir);
            return dir ?? throw new InvalidOperationException("HROT.sln not found");
        }

        /// <summary>The repo's training tree seeded into this rail's NAS (the seed's own rule), the host over it reading the repo's scenarios.</summary>
        private Hrot.Training.Hosting.TrainingHost SeededHost()
        {
            Fdp.Toolkit.Orchestration.ContentSeed.SeedTrainingTree(Path.Combine(RepoRoot(), "training"), Path.Combine(_nas, "training"));
            return Hrot.Training.Hosting.TrainingHost.ForNas(_nas, stations: Hrot.Training.Http.TrainingEquipment.Read(Path.Combine(_nas, "training")), contentRoot: RepoRoot());
        }

        /// <summary>⭐ DM-6 — every demo file is written, completely (each attempt resolves in the catalogue), and ONCE: a second pass writes nothing.
        /// 🔴 Red-proof: drop the "empty" check in <c>DemoHistory</c> ⇒ the second pass appends again ⇒ red.</summary>
        [Fact]
        public void CE3566_TheDemoHistory_IsWrittenCompletely_AndOnce()   // 🔴 also: no indicator on the drone attempt when the writer ignores run.episode
        {
            var host = SeededHost();
            var first = Hrot.Training.Station.DemoHistory.ApplyOnce(host);
            Assert.Empty(first.Problems);
            Assert.Equal(new[] { "demo-trainee-1", "demo-trainee-2" }, first.Written);
            Assert.Equal(15, host.Store.Attempts("demo-trainee-1").Value!.Length);
            Assert.Equal(2, host.Store.Events("demo-trainee-1").Value!.Length);
            Assert.Equal(3, host.Store.Attempts("demo-trainee-2").Value!.Length);
            // ⭐ an EPISODE step's attempt is scored by its course's per-trainee evaluation (the drone courses: route, battery, link, landing, reaction)
            var drone = host.Store.Attempts("demo-trainee-1").Value!.First(x => x.Plan.Step == "DR-BASIC-T");
            Assert.Contains(drone.Indicators, i => i.Skill == "drone.fly");
            Assert.Equal("training/drone/dr-basic-t-course", Assert.IsType<Hrot.Training.Contracts.ScenarioRunStamp>(drone.Run).Scenario.Path);

            var second = Hrot.Training.Station.DemoHistory.ApplyOnce(host);
            Assert.Empty(second.Written);
            Assert.Equal(15, host.Store.Attempts("demo-trainee-1").Value!.Length);

            // ⭐ the history READS: the demo trainee logs in with the dev PIN and has progress in navigation
            var session = host.Service.LogInAsync("DEMO-001", "000000", "desk-01").GetAwaiter().GetResult();
            Assert.True(session.Ok, session.Refusal?.Message);
            var progress = host.Service.GetProgressAsync(session.Value!.Token).GetAwaiter().GetResult();
            Assert.True(progress.Ok, progress.Refusal?.Message);
        }

        /// <summary>⭐ CE-3566 — an EPISODE step trains the skills of its course's per-trainee evaluation (the library its MemberEvaluation names), as a scenario step trains its evaluation
        /// library's. 🔴 Before: always none — a "skillsOf" unlock on an episode step answered "trains no skills" (only a release opened M-6 / M-9 / M-11). Mutation: EpisodeStep with no skills ⇒ red.</summary>
        [Fact]
        public void CE3566_AnEpisodeStep_TrainsItsCoursesEvaluationSkills()
        {
            var host = SeededHost();
            var info = host.Headers.Step("dr-basic", "DR-BASIC-T");
            Assert.NotNull(info);
            Assert.Equal("drone", info!.Area);
            Assert.Contains("drone.fly", info.Skills);
            Assert.Contains("drone.manage", info.Skills);
            var eval = host.Headers.EpisodeEvaluation("training/drone/dr-basic-t-course");
            Assert.True(eval.Ok, eval.Refusal?.Message);
            Assert.Equal(new[] { "route", "batt", "link", "land", "react" }, eval.Value!.Indicators.Select(i => i.Id).ToArray());
            Assert.False(host.Headers.EpisodeEvaluation("training/drone/no-such-course").Ok);
        }

        /// <summary>⭐ DM-6 — a trainee under a demo key that is NOT a dev trainee is never written (a real person keeps his record).</summary>
        [Fact]
        public void CE3566_TheDemoHistory_NeverTouchesARealTrainee()
        {
            var host = SeededHost();
            var t = host.Store.Trainee("demo-trainee-2").Value!;
            Assert.True(host.Store.PutTrainee(t with { Dev = false }, t.Version).Ok);
            var r = Hrot.Training.Station.DemoHistory.ApplyOnce(host);
            Assert.DoesNotContain("demo-trainee-2", r.Written);
            Assert.Contains(r.Problems, p => p.Contains("not a dev trainee"));
            Assert.Empty(host.Store.Attempts("demo-trainee-2").Value!);
        }

        /// <summary>⭐ DM-7 — the composition writes it into the node's OWN store; a verify run's fresh host (the editor's slot) never gets it.
        /// 🔴 Red-proof: apply it in <c>TrainingHost.ForNas</c> instead ⇒ the run's host has the demo events ⇒ red.</summary>
        [Fact]
        public void CE3566_TheComposition_WritesTheDemoHistory_ToItsOwnHost_NeverToAVerifyRun()
        {
            Fdp.Toolkit.Orchestration.ContentSeed.SeedTrainingTree(Path.Combine(RepoRoot(), "training"), Path.Combine(_nas, "training"));
            var t = Hrot.Training.Station.TrainingComposition.Compose(new Hrot.Training.Station.TrainingCompositionOptions { NasRoot = _nas, PerRunSlot = true });
            _live.Add(t);
            Assert.Equal(2, t.Host.Store.Events("demo-trainee-1").Value!.Length);   // the events need no catalogue: written even over a NAS without scenarios
            var run = t.Slot!.BeginRun();
            try
            {
                Assert.Empty(run.Store.Events("demo-trainee-1").Value!);
                Assert.Empty(run.Store.Attempts("demo-trainee-1").Value!);
            }
            finally { t.Slot.EndRun(); }
        }

        // ── ⭐ CE-3566 (§49 DM-2…DM-4) — File › Training management… ─────────────────────────────

        /// <summary>⭐ DM-3 — not running ⇒ a click starts the HTTP host on the port over the published app and opens its URL; a second click reuses it (no second host).
        /// 🔴 Mutation: StartAndOpen not opening the URL ⇒ the first row reds; a fresh start on every click ⇒ the "same host" row reds (the port is taken).</summary>
        [Fact]
        public void CE3566_TrainingManagement_StartsTheBackendOnce_AndOpensItsUrl()
        {
            string web = Path.Combine(_nas, "web"); Directory.CreateDirectory(web); File.WriteAllText(Path.Combine(web, "index.html"), "<html>training</html>");
            Assert.Equal(Hrot.Training.Http.TrainingHttpComposition.DefaultPort,
                Hrot.Training.Station.TrainingComposition.Compose(new Hrot.Training.Station.TrainingCompositionOptions { NasRoot = _nas, HostRole = "cgf" }).ManagementPort);   // no env port ⇒ 8180

            int port = FreePort();
            var t = Hrot.Training.Station.TrainingComposition.Compose(new Hrot.Training.Station.TrainingCompositionOptions { NasRoot = _nas, HostRole = "cgf", WebRoot = web, ManagementDefaultPort = port });
            _live.Add(t);
            Assert.Null(t.Http);                                                          // off until asked (§38)
            Assert.Null(t.TrainingManagementDisabledReason());

            var opened = new System.Collections.Generic.List<string>();
            t.OpenTrainingManagement(opened.Add);                                         // a click: not running ⇒ start, then open
            Assert.Equal(new[] { $"http://localhost:{port}/" }, opened);
            Assert.NotNull(t.Http);
            using (var client = new System.Net.Http.HttpClient())
                Assert.Contains("training", client.GetStringAsync($"http://localhost:{port}/").GetAwaiter().GetResult());   // the app is served
            var first = t.Http;
            t.OpenTrainingManagement(opened.Add);                                         // a second click
            Assert.Same(first, t.Http);                                                   // reused, never a second host
            Assert.Equal(2, opened.Count);
        }

        /// <summary>⭐ DM-4 — neither a published app nor a source tree to publish from ⇒ greyed with the reason (never a click that does nothing silently).</summary>
        [Fact]
        public void CE3566_TrainingManagement_IsGreyed_WithoutAnAppOrASourceTree()
        {
            var t = Hrot.Training.Station.TrainingComposition.Compose(new Hrot.Training.Station.TrainingCompositionOptions { NasRoot = _nas, HostRole = "cgf", RepoRoot = _nas });
            _live.Add(t);
            Assert.Contains("not published", t.TrainingManagementDisabledReason());
            Assert.True(Hrot.Training.Http.TrainingWebPublish.CanPublish(RepoRoot()));     // the repository CAN publish: there the item is enabled
        }

        /// <summary>⭐ the silent-default rule — both hosts that compose training pass the composition to the core (the item would be greyed "no training host" otherwise).</summary>
        [Fact]
        public void CE3566_BothHosts_PassTheCompositionToTheCore()
        {
            string root = RepoRoot();
            Assert.Contains("Composition: () => _trainingComposition", File.ReadAllText(Path.Combine(root, "Hrot", "Subsystems", "Hrot.Editor", "EditorSubsystem.cs")));
            Assert.Contains("Composition: () => composition", File.ReadAllText(Path.Combine(root, "Hrot", "Subsystems", "Hrot.CGF", "CgfSubsystem.cs")));
        }
    }
}

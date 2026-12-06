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
    }
}

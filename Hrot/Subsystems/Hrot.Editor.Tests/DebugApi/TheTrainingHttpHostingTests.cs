using System;
using System.IO;
using System.Net.Http;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Runner;
using Hrot.Training.Contracts;
using Hrot.Training.Http;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>A headless editor started through the ONE host start with the training HTTP env vars as given (null = unset), the environment restored afterwards.</summary>
public sealed class TrainingHttpEditor : IDisposable
{
    public EditorSubsystem Editor { get; } = new();
    public int Port { get; } = DebugApiTestHost.FreePort();
    public string? WebRoot { get; }

    public TrainingHttpEditor(bool on, string? webRoot = null)
    {
        WebRoot = webRoot;
        string? p0 = Environment.GetEnvironmentVariable("HROT_TRAINING_HTTP_PORT"), w0 = Environment.GetEnvironmentVariable("HROT_TRAINING_WEBROOT");
        Environment.SetEnvironmentVariable("HROT_TRAINING_HTTP_PORT", on ? Port.ToString() : null);
        Environment.SetEnvironmentVariable("HROT_TRAINING_WEBROOT", webRoot);
        try { new SubsystemOrchestrator(new ISubsystem[] { Editor }, new RunnerOptions { Headless = true }).Initialize(); }
        finally { Environment.SetEnvironmentVariable("HROT_TRAINING_HTTP_PORT", p0); Environment.SetEnvironmentVariable("HROT_TRAINING_WEBROOT", w0); }
    }

    public HttpTrainingServiceClient Client => new(new Uri($"http://localhost:{Port}/"));
    public void Dispose() => Editor.Shutdown();
}

/// <summary>
/// ⭐ CE-4761 (DESIGN_Training_Data_And_Rules §38) — the editor hosts the training HTTP host only when asked, over a forwarder that follows the slot's CURRENT host,
/// and finds the web app by convention. Assertions are on the CONSTRUCTED object (the silent-default rule).
/// 🔴 Red-proof (compiles): <c>TrainingHttpComposition.Start</c> capturing <c>slot.Current</c> once ⇒ <c>Editor_TrainingHttp_ServesTheSlotsCurrentService</c> red.
/// </summary>
[Collection(TrainingEditorCollection.Name)]
public sealed class TheTrainingHttpHostingTests
{
    [Fact(Timeout = 180_000)]
    public void Editor_TrainingHttp_OffByDefault()
    {
        using var e = new TrainingHttpEditor(on: false);
        Assert.Null(e.Editor.TrainingHttpForTest);                                                   // nothing constructed …
        Assert.True(e.Client.LogInAsync("DEV-001", "000000", "lane-3").GetAwaiter().GetResult().Refusal!.Code == RefusalCode.Unavailable);   // … and nothing listens
    }

    [Fact(Timeout = 180_000)]
    public void Editor_TrainingHttp_ServesTheSlotsCurrentService()
    {
        using var e = new TrainingHttpEditor(on: true);
        var http = e.Editor.TrainingHttpForTest!;
        var slot = e.Editor.TrainingSlotForTest!;
        Assert.Equal(e.Port, http.Port);

        string mil = "ZZ-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), key = mil.ToLowerInvariant();   // the editor's NAS outlives a run
        var client = e.Client;
        var inst = (IInstructorService)client;
        var admin = inst.LogInInstructorAsync("dev-admin", "000000").GetAwaiter().GetResult();
        Assert.True(admin.Ok, admin.Refusal?.Message);
        // a trainee that exists ONLY in the editor's own store
        var made = inst.CreateTraineeAsync(admin.Value!, new NewTrainee(mil, "Rail", null, "Trainee", "dev")).GetAwaiter().GetResult();
        Assert.True(made.Ok, made.Refusal?.Message);
        // each host keeps its own instructor sessions, so every phase signs in again and asks the SAME question: "is this trainee in your store?"
        bool Knows() { var i = inst.LogInInstructorAsync("dev-admin", "000000").GetAwaiter().GetResult(); Assert.True(i.Ok, i.Refusal?.Message); return inst.GetTraineeAsync(i.Value!, key).GetAwaiter().GetResult().Ok; }
        Assert.True(Knows());                                                                             // answered from the editor's own host
        Assert.Same(slot.Current.Service, ForwardedService(http));                                        // the forwarder resolves the slot's host …

        slot.BeginRun();
        Assert.True(slot.InRun);
        Assert.False(Knows());                                                                            // … the run's fresh host has never heard of him
        Assert.Same(slot.Current.Service, ForwardedService(http));
        slot.EndRun();
        Assert.True(Knows());                                                                             // and after EndRun the editor's own answers again
    }

    private static object ForwardedService(Hrot.Editor.Director.TrainingHttpEndpoint http) =>
        typeof(Hrot.Editor.Director.TrainingSlotForwarder).GetField("_current", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(http.Service) is Func<Hrot.Training.Hosting.TrainingHost> f ? f().Service : throw new InvalidOperationException();

    [Fact(Timeout = 180_000)]
    public void Editor_TrainingHttp_WebRootConvention()
    {
        string root = Path.Combine(Path.GetTempPath(), "hrot-webroot-" + Guid.NewGuid().ToString("N"));
        string repo = Path.Combine(Path.GetTempPath(), "hrot-repo-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(root); File.WriteAllText(Path.Combine(root, "index.html"), "<html>APP</html>");
            // the pure convention
            Assert.Equal(root, Hrot.Editor.Director.TrainingHttpComposition.ResolveWebRoot(root, repo));                       // the env var wins
            Assert.Null(Hrot.Editor.Director.TrainingHttpComposition.ResolveWebRoot(null, repo));                              // no env, no folder ⇒ no app
            Assert.Null(Hrot.Editor.Director.TrainingHttpComposition.ResolveWebRoot("", null));
            string conv = Path.Combine(repo, "artifacts", "training-web", "wwwroot"); Directory.CreateDirectory(conv);
            Assert.Equal(conv, Hrot.Editor.Director.TrainingHttpComposition.ResolveWebRoot(null, repo));                       // the convention, once published
            // the constructed host serves it
            using var e = new TrainingHttpEditor(on: true, webRoot: root);
            Assert.Equal(root, e.Editor.TrainingHttpForTest!.WebRoot);
            using var h = new HttpClient();
            Assert.Equal("<html>APP</html>", h.GetStringAsync($"http://localhost:{e.Port}/units/anything").GetAwaiter().GetResult());   // the SPA fallback comes with it
        }
        finally { foreach (var d in new[] { root, repo }) try { Directory.Delete(d, true); } catch (IOException) { } }
    }
}

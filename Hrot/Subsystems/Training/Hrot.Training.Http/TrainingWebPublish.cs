using System.Diagnostics;

namespace Hrot.Training.Http;

/// <summary>
/// ⭐ CE-3566 (DESIGN_Training_Data_And_Rules §49 DM-4) — the instructor web app published ONCE, on first use, where the editor finds it by convention
/// (<c>&lt;repo&gt;/artifacts/training-web/wwwroot</c>, <see cref="TrainingHttpComposition.ResolveWebRoot"/>): the same command as <c>scripts/publish-training-web.sh</c>
/// (measured 40 s, 15 MB). ⛔ Never part of the ordinary build (WA-3): only File › Training management… calls it, and only in a source checkout that has no published app.
/// </summary>
public static class TrainingWebPublish
{
    /// <summary>The web project, relative to the repository root.</summary>
    public const string ProjectPath = "Hrot/Subsystems/Training/Hrot.Training.Web";

    /// <summary>Whether <paramref name="repoRoot"/> is a source checkout that can publish the app (the web project is there).</summary>
    public static bool CanPublish(string? repoRoot)
        => !string.IsNullOrWhiteSpace(repoRoot) && File.Exists(Path.Combine(repoRoot, ProjectPath, "Hrot.Training.Web.csproj"));

    /// <summary>Publishes the app; the web root on success, else null with the reason.</summary>
    public static async Task<(string? WebRoot, string? Error)> PublishAsync(string repoRoot, CancellationToken ct = default)
    {
        string output = Path.Combine(repoRoot, "artifacts", "training-web");
        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repoRoot, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
        };
        foreach (var a in new[] { "publish", ProjectPath, "-c", "Release", "-o", output, "-nologo", "-v", "q" }) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi) ?? throw new InvalidOperationException("dotnet did not start");
            var stdout = p.StandardOutput.ReadToEndAsync(ct);
            var stderr = p.StandardError.ReadToEndAsync(ct);
            await p.WaitForExitAsync(ct).ConfigureAwait(false);
            string log = (await stdout.ConfigureAwait(false)) + (await stderr.ConfigureAwait(false));
            string root = Path.Combine(output, "wwwroot");
            if (p.ExitCode == 0 && Directory.Exists(root)) return (root, null);
            string last = log.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.Trim() ?? "";
            return (null, $"publishing the web app failed (exit {p.ExitCode}){(last.Length > 0 ? ": " + last : "")}");
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            return (null, "publishing the web app needs the .NET SDK (" + e.Message + ") — or run scripts/publish-training-web.sh");
        }
    }
}

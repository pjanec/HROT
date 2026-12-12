using System;
using System.IO;

namespace Hrot.Presentation.Tests.Audio;

/// <summary>Where the rails find the repository's sound models (<c>assets/audio/models</c>) — the folder a dev start seeds into the NAS.</summary>
internal static class ModelFixtures
{
    private static readonly object Gate = new();
    private static string? _audio;

    /// <summary>
    /// ⭐ R-1065 — ONE audio asset folder for the whole test run (a temp folder with the repository's models under <c>models/</c>): the first test that needs a clip renders and writes it there, every later one finds it (a warm start).
    /// Never the developer's own <c>assets/audio</c>.
    /// </summary>
    public static string AudioFolder()
    {
        lock (Gate)
        {
            if (_audio != null) return _audio;
            string dir = Path.Combine(Path.GetTempPath(), "hrot-test-audio-" + Environment.ProcessId);
            CopyModels(dir);
            return _audio = dir;
        }
    }

    /// <summary>A fresh audio folder holding only the named models (rails that count renders).</summary>
    public static string FreshAudioFolder(params string[] models)
    {
        string dir = Path.Combine(Path.GetTempPath(), "hrot-audio-rig-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "models"));
        foreach (var m in models) File.Copy(Path.Combine(Folder(), m + ".json"), Path.Combine(dir, "models", m + ".json"));
        return dir;
    }

    private static void CopyModels(string dir)
    {
        string models = Path.Combine(dir, "models");
        Directory.CreateDirectory(models);
        foreach (var f in Directory.GetFiles(Folder(), "*.json")) File.Copy(f, Path.Combine(models, Path.GetFileName(f)), overwrite: true);
    }

    public static string Folder()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            string p = Path.Combine(d.FullName, "assets", "audio", "models");
            if (Directory.Exists(p)) return p;
        }
        throw new DirectoryNotFoundException("assets/audio/models not found above " + AppContext.BaseDirectory);
    }
}

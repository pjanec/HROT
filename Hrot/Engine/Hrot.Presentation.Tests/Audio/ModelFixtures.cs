using System;
using System.IO;

namespace Hrot.Presentation.Tests.Audio;

/// <summary>Where the rails find the repository's sound models (<c>assets/audio/models</c>) — the folder a dev start seeds into the NAS.</summary>
internal static class ModelFixtures
{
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

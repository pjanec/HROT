using System;
using System.Runtime.CompilerServices;
using Hrot.Presentation.Tests.Audio;

namespace Hrot.Presentation.Tests;

/// <summary>Runs once before any test of this assembly: the audio layer's asset folder (where it writes the sounds' WAV files, R-1065) is a throw-away temp folder holding the repository's sound models — never the developer's own <c>assets/audio</c>.</summary>
internal static class TestEnvironment
{
    [ModuleInitializer]
    internal static void Init()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HROT_AUDIO_ASSETS")))
            Environment.SetEnvironmentVariable("HROT_AUDIO_ASSETS", ModelFixtures.AudioFolder());
    }
}

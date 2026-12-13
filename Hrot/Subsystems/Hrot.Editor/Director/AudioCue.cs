using System.Globalization;
using Hrot.Core.Tkb;
using Hrot.UI.Common.Audio;

namespace Hrot.Editor.Director;

/// <summary>
/// ⭐ R-4277 (docs/DESIGN_Scenario_Regression.md §3) — the <c>on: "audio"</c> cue: how many times the sound <c>path</c> STARTED so far in the run (a one-shot played, a loop begun), by <c>source</c> (<c>model</c> — a
/// measured procedural model, <c>synth</c> — the generated placeholder; absent = either), compared by <c>count</c> <c>[op, n]</c>. <c>path</c> is the sound TYPE id (<c>7313</c>) or its catalogue name
/// (<c>shot large</c> / <c>Sound: shot large</c>; the animals' <c>Animal s0 l0</c>). The ONE source of the answer is <see cref="SoundVerifyLog"/> (the mixer writes it); this class only parses the path.
/// ⚠ Presentation state: a scenario with an audio cue says <c>"windowed": true</c> (the map's <c>AudioLayer</c> exists only in a window) and <c>"listener": [x, y, z]</c> (where it listens from).
/// </summary>
internal static class AudioCue
{
    public const string Form = "<sound type id | catalogue name>";

    public static bool TryParse(string path, out long type)
    {
        type = 0;
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (long.TryParse(path, NumberStyles.None, CultureInfo.InvariantCulture, out type)) return type > 0;
        string want = path.StartsWith("Sound: ", System.StringComparison.OrdinalIgnoreCase) ? path : "Sound: " + path;
        foreach (var (id, (name, _)) in SoundTkbCatalog.BuiltIn)
            if (string.Equals(name, want, System.StringComparison.OrdinalIgnoreCase)) { type = id; return true; }
        foreach (var (id, species, line) in AnimalSoundCatalog.All())
            if (string.Equals($"Animal s{species} l{line}", path, System.StringComparison.OrdinalIgnoreCase)) { type = id; return true; }
        return false;
    }
}

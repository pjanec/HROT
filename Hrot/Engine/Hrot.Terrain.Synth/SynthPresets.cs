namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-3881</c> (zones handoff ②) — the DESIGNED presets (a layout, not a profile: no seed, no counts), named in ONE place for both the
/// <c>hrot-terrain-synth --preset</c> tool and the scenario suite, which generates a scenario's missing input set from its committed recipe
/// (<c>assets/terrain-input/&lt;name&gt;.synth.json</c>, <c>ScenarioTerrains</c>). ⭐ A new designed preset is added HERE and both see it.
/// </summary>
public static class SynthPresets
{
    public static bool IsDesigned(string preset) =>
        preset is CoastSynth.Name or AirfieldSynth.Name or OpenSeaSynth.Name or SparseLandMiniSynth.Name or SparseSeaMiniSynth.Name or SparseSeaTinySynth.Name or BigLandSynth.Name
            or ArchipelagoSynth.Name
            or ArchipelagoSynth.Peleliu or ArchipelagoSynth.Phawt or ArchipelagoSynth.Lipe;

    /// <summary>Writes the designed <paramref name="preset"/> into <paramref name="dir"/>; <paramref name="args"/> are the tool's own flags (<c>--cell M</c>, <c>--sparse</c>).
    /// Returns the problems (none = written).</summary>
    public static IReadOnlyList<string> Write(string preset, string dir, IReadOnlyList<string> args, TextWriter log)
    {
        int ci = IndexOf(args, "--cell");   // ⭐ CE-5090 — the open-sea measurement terrain's height grid cell (default 20 m)
        double cell = ci >= 0 && ci + 1 < args.Count ? double.Parse(args[ci + 1], System.Globalization.CultureInfo.InvariantCulture) : OpenSeaSynth.DefaultCell;
        return preset switch
        {
            SparseLandMiniSynth.Name => SparseLandMiniSynth.Write(dir, log),
            SparseSeaMiniSynth.Name => SparseSeaMiniSynth.Write(dir, log),
            SparseSeaTinySynth.Name => SparseSeaTinySynth.Write(dir, log),
            AirfieldSynth.Name => AirfieldSynth.Write(dir, log),
            OpenSeaSynth.Name => OpenSeaSynth.Write(dir, log, cell, IndexOf(args, "--sparse") >= 0),
            CoastSynth.Name => CoastSynth.Write(dir, log),
            BigLandSynth.Name => BigLandSynth.Write(dir, log),   // ⭐ CE-5500 — always sparse
            ArchipelagoSynth.Name => ArchipelagoSynth.Write(dir, log),   // ⭐ CE-5502 — the three real islands in one sea (sparse)
            ArchipelagoSynth.Peleliu or ArchipelagoSynth.Phawt or ArchipelagoSynth.Lipe => ArchipelagoSynth.WriteIsland(dir, preset, log),   // ⭐ CE-5504 — one island alone (one grid)
            _ => new[] { $"'{preset}' is not a designed preset" },
        };
    }

    private static int IndexOf(IReadOnlyList<string> args, string flag)
    {
        for (int i = 0; i < args.Count; i++) if (args[i] == flag) return i;
        return -1;
    }
}

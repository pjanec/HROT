namespace Hrot.Tools.TerrainSynth;

public static class Program
{
    public static int Main(string[] args)
    {
        // ⭐ CE-13104 (DESIGN_Water_And_Boats §3b) the coastal and CE-13132 (DESIGN_Airfields_And_Runways §14) the airfield test terrain: a designed layout, not a profile (no seed, no counts)
        int at = Array.IndexOf(args, "--preset");
        if (at >= 0 && at + 1 < args.Length && args[at + 1] is CoastSynth.Name or AirfieldSynth.Name or OpenSeaSynth.Name or SparseLandMiniSynth.Name or BigLandSynth.Name or SparseSeaMiniSynth.Name or SparseSeaTinySynth.Name)
        {
            string name = args[at + 1];
            int o = Array.IndexOf(args, "--out");
            string dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine("artifacts", "terrain-synth", name);
            // ⭐ CE-5090 — the open-sea measurement terrain; --cell M sets its height grid's cell (default 20 m)
            int ci = Array.IndexOf(args, "--cell");
            double cell = ci >= 0 && ci + 1 < args.Length ? double.Parse(args[ci + 1], System.Globalization.CultureInfo.InvariantCulture) : OpenSeaSynth.DefaultCell;
            var problems = name == SparseLandMiniSynth.Name ? SparseLandMiniSynth.Write(dir, Console.Out)
                         : name == BigLandSynth.Name ? BigLandSynth.Write(dir, Console.Out)   // ⭐ CE-5500 — always sparse (--sparse accepted, changes nothing)
                         : name == SparseSeaMiniSynth.Name ? SparseSeaMiniSynth.Write(dir, Console.Out)
                         : name == SparseSeaTinySynth.Name ? SparseSeaTinySynth.Write(dir, Console.Out)
                         : name == AirfieldSynth.Name ? AirfieldSynth.Write(dir, Console.Out)
                         : name == OpenSeaSynth.Name ? OpenSeaSynth.Write(dir, Console.Out, cell, Array.IndexOf(args, "--sparse") >= 0)
                         : CoastSynth.Write(dir, Console.Out);
            foreach (var p in problems) Console.Error.WriteLine("PROBLEM " + p);
            Console.Out.WriteLine($"{name}: written to {dir}" + (problems.Count == 0 ? "" : $" with {problems.Count} problem(s)"));
            return problems.Count == 0 ? 0 : 1;
        }
        // ⭐ a LIGHT test terrain cut from a real input set (TerrainCrop): --crop SRC --box minX,minY,maxX,maxY --name N [--out DIR]
        int crop = Array.IndexOf(args, "--crop");
        if (crop >= 0 && crop + 1 < args.Length)
        {
            string Arg(string k, string? d = null) { int i = Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : d ?? throw new ArgumentException(k + " is required"); }
            var box = Arg("--box").Split(',').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            string name = Arg("--name");
            var problems = TerrainCrop.Write(args[crop + 1], Arg("--out", Path.Combine("artifacts", "terrain-crop", name)), name, box[0], box[1], box[2], box[3], Console.Out);
            foreach (var p in problems) Console.Error.WriteLine("PROBLEM " + p);
            return problems.Count == 0 ? 0 : 1;
        }
        SynthOptions options;
        try
        {
            options = SynthOptions.Parse(args);
        }
        catch (ArgumentException e)
        {
            Console.Error.WriteLine(e.Message);
            Console.Error.WriteLine("usage: hrot-terrain-synth [--preset tiny|full|coast|airfield|bigland] [--seed N] [--out DIR] [--size M] [--height-spacing M] [--buildings N] [--trees N]");
            return 2;
        }
        return TerrainSynthesizer.Run(options, Console.Out);
    }
}

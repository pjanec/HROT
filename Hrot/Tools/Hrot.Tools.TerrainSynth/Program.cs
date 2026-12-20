namespace Hrot.Tools.TerrainSynth;

public static class Program
{
    public static int Main(string[] args)
    {
        // ⭐ CE-13104 (DESIGN_Water_And_Boats §3b) — the coastal test terrain: a designed layout, not a profile (no seed, no counts)
        int at = Array.IndexOf(args, "--preset");
        if (at >= 0 && at + 1 < args.Length && args[at + 1] == "coast")
        {
            int o = Array.IndexOf(args, "--out");
            string dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine("artifacts", "terrain-synth", "coast");
            var problems = CoastSynth.Write(dir, Console.Out);
            foreach (var p in problems) Console.Error.WriteLine("PROBLEM " + p);
            Console.Out.WriteLine($"coast: written to {dir}" + (problems.Count == 0 ? "" : $" with {problems.Count} problem(s)"));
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
            Console.Error.WriteLine("usage: hrot-terrain-synth [--preset tiny|full|coast] [--seed N] [--out DIR] [--size M] [--height-spacing M] [--buildings N] [--trees N]");
            return 2;
        }
        return TerrainSynthesizer.Run(options, Console.Out);
    }
}

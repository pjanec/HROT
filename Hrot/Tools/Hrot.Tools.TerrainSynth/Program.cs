namespace Hrot.Tools.TerrainSynth;

public static class Program
{
    public static int Main(string[] args)
    {
        // ⭐ CE-13104 (DESIGN_Water_And_Boats §3b) the coastal and CE-13132 (DESIGN_Airfields_And_Runways §14) the airfield test terrain: a designed layout, not a profile (no seed, no counts)
        int at = Array.IndexOf(args, "--preset");
        if (at >= 0 && at + 1 < args.Length && args[at + 1] is CoastSynth.Name or AirfieldSynth.Name)
        {
            string name = args[at + 1];
            int o = Array.IndexOf(args, "--out");
            string dir = o >= 0 && o + 1 < args.Length ? args[o + 1] : Path.Combine("artifacts", "terrain-synth", name);
            var problems = name == AirfieldSynth.Name ? AirfieldSynth.Write(dir, Console.Out) : CoastSynth.Write(dir, Console.Out);
            foreach (var p in problems) Console.Error.WriteLine("PROBLEM " + p);
            Console.Out.WriteLine($"{name}: written to {dir}" + (problems.Count == 0 ? "" : $" with {problems.Count} problem(s)"));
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
            Console.Error.WriteLine("usage: hrot-terrain-synth [--preset tiny|full|coast|airfield] [--seed N] [--out DIR] [--size M] [--height-spacing M] [--buildings N] [--trees N]");
            return 2;
        }
        return TerrainSynthesizer.Run(options, Console.Out);
    }
}

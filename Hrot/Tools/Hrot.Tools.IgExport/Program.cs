// CE-11121 (R-11026) — hrot-ig-export: ONE export tool for any DPS image generator (Unreal is the first).
//
//   hrot-ig-export panels <terrain folder> <out.json>
//   hrot-ig-export roads  <terrain folder> <out folder> [--tile 500] [--lift 0.08]
//   hrot-ig-export ground <terrain folder> <out folder> [--core-cell 1] [--band-cell 40] [--band-extent 4000]
//   hrot-ig-export parts  <terrain folder> <out.json>        (CE-13041: the derived terrain parts - trench boards, thin roofs, nets)
//   hrot-ig-export surfaces <terrain folder> <out.geojson>   (CE-5506: the loaded world's surfaces - water, forest, sand, the expanded runway)
//   hrot-ig-export all    <terrain folder> <out folder>      (panels.json, parts.json, surfaces.geojson, roads/, ground/)
//
// Every verb loads the terrain the way a node does (TerrainFolderWorld.ReadWorld, the folder -> world step of TerrainResidency.Prepare) and calls the rule HROT already runs;
// nothing here re-derives geometry or heights. Culture-invariant, byte-identical for the same terrain.
using System.Globalization;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

const string Usage = """
    usage: hrot-ig-export <verb> <terrain folder> <output> [options]
      panels <terrain folder> <out.json>
      roads  <terrain folder> <out folder> [--tile 500] [--lift 0.08]
      ground <terrain folder> <out folder> [--core-cell 1] [--band-cell 40] [--band-extent 4000]
      parts  <terrain folder> <out.json>
      surfaces <terrain folder> <out.geojson>
      all    <terrain folder> <out folder>        (panels.json, parts.json, surfaces.geojson, roads/, ground/)
    """;

if (args.Length == 0) { Console.Error.WriteLine(Usage); return 1; }
try
{
    return args[0] switch
    {
        "panels" => PanelsVerb.Run(args),
        "roads" => RoadsVerb.Run(args),
        "ground" => GroundVerb.Run(args),
        "parts" => PartsVerb.Run(args),
        "surfaces" => SurfacesVerb.Run(args),
        "all" => AllVerb.Run(args),
        _ => Fail($"unknown verb '{args[0]}'\n{Usage}"),
    };
}
catch (ExportException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static int Fail(string msg) { Console.Error.WriteLine(msg); return 1; }

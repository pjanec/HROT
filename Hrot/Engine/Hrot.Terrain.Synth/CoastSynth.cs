using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐⭐ <c>CE-13104</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3b) — the COASTAL TEST TERRAIN <c>coast</c>, synthesized (user, <c>2026-12-20</c>:
/// <i>"go ahead with both leans"</i> — a real coast has no bathymetry in the DEM, and every feature must sit where the naval scenarios need it). A
/// 2 × 2 km input set written through the shared writers (heights, water, roads, trees, the manifest), the same files a real import reads:
/// <list type="bullet">
/// <item>the SEA (level 0 m) to the south; a gentle SANDY BEACH in the west (land 1 : 25, sea bed 1 : 40 — a landing craft can beach);</item>
/// <item>a steep ROCKY SHORE in the east (a 16 m cliff, the bed dropping to 25 m — a boat runs aground, men climb);</item>
/// <item>a QUAY in the east (x 450…600): a flat apron 2 m up, a vertical wall, 4.5 m of water at its foot; the ladder spot <see cref="QuayLadder"/>
/// (a template / placed ladder, link traversal LT-4, once those are built);</item>
/// <item>a RIVER flowing south into the sea in a flat valley (its water at sea level): a DEEP reach (3 m — swimming), a FORD (0.6 m — wading), the upper river;
/// ⭐ CE-13127 its channel runs on 3 m deep through the beach (an estuary);</item>
/// <item>⭐ CE-13126 (§9g NB-8) — a LAGOON east of the river's deep reach (an ISLAND in it), joined to the reach by a 2.5 m CHANNEL — sea → river → lake
/// for a boat; and a TARN on the hill east, joined to nothing (unreachable by water);</item>
/// <item>⭐ CE-5105 — a BROOK in the west: across the road (a culvert: the road stays dry), then an S down to just short of the beach;</item>
/// <item>a little ROAD behind the beach (and a lane down to it), a lane to the quay; lone trees on the hills.</item>
/// </list>
/// Pure and deterministic: no random stream, no input. ⭐ Every number the rails check is a constant here.
/// </summary>
public static class CoastSynth
{
    public const string Name = "coast";
    public const double MinX = -1000, MinY = -1000, MaxX = 1000, MaxY = 1000, Cell = 2.0;

    /// <summary>The sea's level, m (absolute).</summary>
    public const double SeaLevel = 0.0;
    /// <summary>The river's surface (an estuary at sea level), m.</summary>
    public const double RiverLevel = 0.0;
    /// <summary>The flat valley floor the river runs in, m.</summary>
    public const double ValleyFloor = 1.2;
    /// <summary>The river's half width, m.</summary>
    public const double RiverHalfWidth = 15;
    /// <summary>The ford: the river between these y (input frame) is <see cref="FordDepth"/> deep.</summary>
    public const double FordFromY = -120, FordToY = -90, FordDepth = 0.6;
    /// <summary>⭐ CE-3846 (V-0b) — the ford's authored bank cut slope (rise per metre from the waterline): 1 : 3.</summary>
    public const double FordBank = 1.0 / 3;
    /// <summary>The quay: its wall runs along y = <see cref="QuayY"/> between these x; the apron is <see cref="QuayApron"/> m up, the water at its foot <see cref="QuayFoot"/> m deep.</summary>
    public const double QuayFromX = 450, QuayToX = 600, QuayY = -180, QuayApron = 2.0, QuayFoot = 4.5;
    /// <summary>The ladder spot on the quay wall (input frame): the top at the apron, facing the water (south).</summary>
    public static readonly (double X, double Y) QuayLadder = (525, -180);

    /// <summary>⭐ CE-13127 — the estuary channel through the beach in front of the river's mouth: half-width and depth (m).</summary>
    public const double EstuaryHalfWidth = 18, EstuaryDepth = 3;
    /// <summary>⭐ CE-13126 — the LAGOON: an ellipse west of the river's deep reach (input frame), its water at sea level, its floor flat at
    /// <see cref="ValleyFloor"/> before the carve; a 1 : 3 bed to <see cref="LagoonDepth"/>.</summary>
    /// ⚠ EAST of the river (input x −450…−250): west of it the lagoon lay behind the landing beach at x −700, where the landing scenarios' men walk ashore.
    public static readonly (double X, double Y) LagoonCentre = (-350, -230);
    public const double LagoonRx = 100, LagoonRy = 40, LagoonDepth = 4, LagoonSlope = 1.0 / 3;   // the slope is depth per metre (WaterBed.DepthAt): 1 : 3
    /// <summary>The lagoon's island: a round hill <see cref="IslandRadius"/> m wide at its foot, <see cref="IslandTop"/> m high, at the lagoon's centre.</summary>
    public const double IslandRadius = 14, IslandTop = 4;
    /// <summary>The channel from the lagoon's WEST end to the river's EAST bank: a river 2.5 m deep (1 : 3).</summary>
    public const double ChannelDepth = 2.5;
    /// <summary>The lagoon's end of the channel (the chord at this fraction of the half-width WEST of the centre).</summary>
    private const double ChannelChord = 0.88;
    /// <summary>The river's east-bank vertices the channel meets lie between these y.</summary>
    private const double ChannelFromY = -247, ChannelToY = -213;
    /// <summary>⭐ CE-13126 — the TARN: a round lake on the eastern hill, joined to no other water; its floor flat at the hill's height there.</summary>
    public static readonly (double X, double Y) TarnCentre = (150, 260);

    /// <summary>
    /// ⭐ <c>CE-13123</c> (behaviors, a cross-lane edit; DESIGN_Small_Boat_Raids SR-10) — the COVE on the rocky shore east of the quay (input frame): a SPIT
    /// (<see cref="CoveSpitFromX"/>…<see cref="CoveSpitToX"/>, <see cref="CoveSpitNearY"/>…<see cref="CoveSpitFarY"/>, <see cref="CoveTop"/> high) joined to the
    /// shore at its west end encloses a BASIN; a HEADLAND from <see cref="CoveHeadFromX"/> to the map's east edge reaches <see cref="CoveHeadToY"/> out to sea,
    /// so the basin's way out is a dog-leg PASSAGE between the spit's end and the headland. ⭐ Why: a target at the back of the basin
    /// (<see cref="CoveTarget"/>) is seen from no water 300 m or more away (the gunboat's stand-off ring) — every water point it sees is in the basin or the
    /// passage, all within ~275 m — yet a boat running along the basin past it sees it: the test ground for the FIRING PASS. 📐 Before it the coast had none:
    /// the 1 : 40 beach is seen from everywhere, the 15.7 m rock face hides a prone man from everywhere. Far east of every coast scenario (all at input x ≤ 400).
    /// </summary>
    public const double CoveSpitFromX = 620, CoveSpitToX = 900, CoveSpitNearY = -265, CoveSpitFarY = -290, CoveHeadFromX = 950, CoveHeadToY = -340, CoveTop = 8;
    /// <summary>⭐ <c>CE-13123</c> — the target spot at the back of the cove: on the rock shelf 3 m up from the waterline (input frame).</summary>
    public static (double X, double Y) CoveTarget => (700, ShoreY(700) + 3);

    /// <summary>⭐ <c>CE-13123</c> — the cove's land at (x, y) out at sea (m), or <see cref="double.NaN"/>: the spit (with its root to the shore) and the headland,
    /// their sides falling over 6 m to the bed.</summary>
    private static double CoveLand(double x, double y, double bed)
    {
        double inside;
        if (x >= CoveSpitFromX && x <= CoveSpitToX && y <= ShoreY(x) && y >= CoveSpitFarY)
            inside = x <= CoveSpitFromX + 30 ? Math.Min(x - CoveSpitFromX, y - CoveSpitFarY)                                    // the root: shore to the spit
                   : y > CoveSpitNearY ? double.NaN                                                                           // the basin
                   : Math.Min(Math.Min(CoveSpitNearY - y, y - CoveSpitFarY), Math.Min(x - CoveSpitFromX, CoveSpitToX - x));   // the spit
        else if (x >= CoveHeadFromX && y <= ShoreY(x) && y >= CoveHeadToY)
            inside = Math.Min(x - CoveHeadFromX, y - CoveHeadToY);
        else return double.NaN;
        if (double.IsNaN(inside)) return double.NaN;
        return bed + (CoveTop - bed) * Math.Clamp(inside / 6.0, 0, 1);
    }
    public const double TarnRadius = 45, TarnDepth = 3, TarnSlope = 1.0 / 3;
    /// <summary>⭐ CE-5105 — the brook's width and depth (m).</summary>
    public const double BrookWidth = 5, BrookDepth = 0.4;
    /// <summary>⭐ CE-5105 — the brook ends this far short of the shore (m).</summary>
    public const double BrookShortOfShore = 10;

    /// <summary>
    /// ⭐ <c>CE-5105</c> — the brook's centreline, upstream first (input frame): from just north of the tertiary road, over it at a slant (west of the beach lane
    /// at x −800), then an S down the western beach slope to just short of the sea. 📐 Laid gently so that it HOLDS WATER (a reach has one still level): straight down this slope is 4 % (10 % north of the road), and it goes across it
    /// at about 60°. West of the landing beach (x −700) throughout.
    /// </summary>
    public static (double X, double Y)[] BrookLine() => new (double, double)[]
    {
        (-800, -126), (-822, -131), (-836, -140), (-852, -158), (-880, -173), (-910, -183), (-938, -191), (-960, -201), (-968, -213), (-960, -225),
        (-938, -235), (-910, -245), (-882, -256), (-858, -269), (-848, ShoreY(-848) + BrookShortOfShore),
    };

    /// <summary>The shoreline's y at x: the beach (west), the rocky shore (east), the quay's straight wall, blended between x 0 and 200.</summary>
    public static double ShoreY(double x)
    {
        if (x >= QuayFromX && x <= QuayToX) return QuayY;
        double beach = -300 + 15 * Math.Sin(x / 180.0), rocky = -200 + 10 * Math.Sin(x / 90.0);
        double t = Math.Clamp(x / 200.0, 0, 1);
        return beach + (rocky - beach) * t;
    }

    /// <summary>The river's centre line x at y.</summary>
    public static double RiverX(double y) => -520 + 35 * Math.Sin((y + 300) / 220.0);

    /// <summary>How rocky the shore is at x: 0 the beach, 1 the rocks.</summary>
    private static double Rocky(double x) => Math.Clamp(x / 200.0, 0, 1);

    private static bool AtQuay(double x) => x >= QuayFromX && x <= QuayToX;

    /// <summary>The ground (and the sea bed) at (x, y), m — the input set's heights.</summary>
    public static float Height(double x, double y) => Height(x, y, true);

    private static float Height(double x, double y, bool withTarn)
    {
        double s = y - ShoreY(x);   // + inland, − out at sea
        double rock = Rocky(x);
        if (s < 0)
        {
            double d = -s;
            double beach = -d / 40.0, rocks = -Math.Min(25, 2 + d * 0.6);
            double bed = beach + (rocks - beach) * rock;
            // ⭐ CE-13127 (§9g) — the ESTUARY: the river's channel runs on through the beach, 3 m deep out to where the beach is as deep (a river scours
            //   its mouth; 📐 without it the 1 : 40 beach left 0.4 m in front of the mouth and no boat path joined the sea to the river)
            double off = Math.Abs(x - RiverX(-300));
            if (off < EstuaryHalfWidth + 6) bed = Math.Min(bed, -EstuaryDepth * Math.Clamp((EstuaryHalfWidth + 6 - off) / 6.0, 0, 1));
            // ⭐ CE-5104 — the quay wall's foot is deep at once, and the sea beyond deepens as everywhere else: the DEEPER of the two (📐 the foot's formula alone
            //   capped the quay's x-range at 8 m out to the map's edge — a strip the old carve hid, and a carrier could not cross)
            if (AtQuay(x)) return (float)Math.Min(-Math.Min(8, QuayFoot + d * 0.05), bed);
            double cove = CoveLand(x, y, bed);   // ⭐ CE-13123 — the cove's spit and headland
            if (!double.IsNaN(cove)) return (float)cove;
            return (float)bed;
        }
        double beachLand = s <= 100 ? 0.4 + s / 25.0 : 4.4 + (s - 100) * 0.03;
        double rockLand = s <= 17 ? 0.4 + s * 0.9 : 15.7 + (s - 17) * 0.02;
        double land = beachLand + (rockLand - beachLand) * rock;
        double inland = Math.Clamp((s - 120) / 200.0, 0, 1);
        land += inland * (6 * Math.Sin(x / 230.0) * Math.Cos(y / 310.0) + 4 * Math.Sin((x + y) / 170.0) + 10);
        if (AtQuay(x) && s < 90) land = s < 60 ? QuayApron : QuayApron + (land - QuayApron) * (s - 60) / 30.0;
        // the river's flat valley: the floor at the river's edges, banks rising 1 : 4 beyond 20 m
        double v = Math.Abs(x - RiverX(y)) - RiverHalfWidth;
        if (v < 80) land = Math.Min(land, ValleyFloor + Math.Max(0, v - 20) * 0.25);
        // ⭐ CE-13123 — the spit's root runs on up into the cliff: the rock face starts 0.4 m high, and a root that ended at the shoreline left a NOTCH there
        //   that far water saw the basin's back through (532 m, a standing man)
        if (x > CoveSpitFromX && x <= CoveSpitFromX + 30 && s < 12) land = Math.Max(land, CoveTop * Math.Clamp((x - CoveSpitFromX) / 6.0, 0, 1));
        // ⭐ CE-13126 — the lagoon and its channel lie on the valley floor (a margin round them, so the carve finds a flat bank); the island rises from it
        if (LagoonZone(x, y) < 12 || ChannelZone(x, y)) land = Math.Min(land, ValleyFloor);
        double di = Math.Sqrt((x - LagoonCentre.X) * (x - LagoonCentre.X) + (y - LagoonCentre.Y) * (y - LagoonCentre.Y));
        if (di < IslandRadius + 6) land = Math.Max(land, ValleyFloor + (IslandTop - ValleyFloor) * Math.Clamp((IslandRadius + 6 - di) / 8.0, 0, 1));
        // the tarn: flat at the hill's height at its centre, out to its rim and 10 m beyond
        double dt = Math.Sqrt((x - TarnCentre.X) * (x - TarnCentre.X) + (y - TarnCentre.Y) * (y - TarnCentre.Y));
        if (withTarn && dt < TarnRadius + 10) land = TarnFloor;
        return (float)land;
    }

    /// <summary>The water bodies: the sea (level 0), the river's deep reach, its ford (0.6 m) and the upper river (all at the estuary's level); ⭐ CE-13126 the channel,
    /// the lagoon (sea level) and the tarn (its own level, on the hill).</summary>
    public static List<AreaFeature> Water()
    {
        double mouth = ShoreY(RiverX(-300));   // where the river meets the sea
        var list = new List<AreaFeature>
        {
            new(SeaRing(), "sea") { Level = SeaLevel },
            new(Reach(mouth, FordFromY, atTheSea: true), "river") { Level = RiverLevel },
            // ⭐ CE-3846 (DESIGN_Vehicles_In_Water §13 V-0b) — the TEST ford's banks authored at 1 : 3 (18.4°, under the 20° wheeled grade) through terrain's per-body bank (CE-5105): a place a
            //   vehicle gets in for V-2 … V-4 and the vf-* scenarios (a real big river fords where a road crosses — V-6)
            new(Reach(FordFromY, FordToY), "river") { Level = RiverLevel, Depth = FordDepth, Bank = FordBank },
            new(Reach(FordToY, MaxY), "river") { Level = RiverLevel },
            // ⭐ CE-13126 — the channel SHARES its edges with the deep reach (its west-bank vertices) and with the lagoon (the chord): touching, never
            //   overlapping, so each keeps its own kind and depth (overlapping bodies merge into the largest, CE-5069)
            new(Channel(mouth), "river") { Level = RiverLevel, Depth = ChannelDepth },
            new(Lagoon(), "lake") { Level = RiverLevel, Depth = LagoonDepth, Slope = LagoonSlope },
            new(Tarn(), "lake") { Level = TarnFloor - 0.15, Depth = TarnDepth, Slope = TarnSlope },
        };
        // ⭐ CE-5105 (§3c) — the BROOK, along <see cref="BrookLine"/>, as reaches (no authored level — each takes its own from the ground, so it follows
        //   the slope down)
        foreach (var ring in BrookReaches.Split(BrookLine(), BrookWidth))
            list.Add(new AreaFeature(ring, "stream") { Depth = BrookDepth });
        return list;
    }

    /// <summary>The tarn's flat floor (m): the hill's height at its centre.</summary>
    public static double TarnFloor => Height(TarnCentre.X, TarnCentre.Y, false);

    /// <summary>How far (m, &lt; 0 inside) (x, y) is from the lagoon's ellipse — approximately (the ellipse's normalised radius, scaled by its short axis).</summary>
    private static double LagoonZone(double x, double y)
    {
        double u = (x - LagoonCentre.X) / LagoonRx, w = (y - LagoonCentre.Y) / LagoonRy;
        return (Math.Sqrt(u * u + w * w) - 1) * LagoonRy;
    }

    /// <summary>Whether (x, y) is in the channel's strip (with a 10 m margin): between the lagoon's chord and the river, the band the channel spans.</summary>
    private static bool ChannelZone(double x, double y)
    {
        var (a, b) = ChannelChordEnds();
        return x <= a.X + 5 && x >= RiverX(y) + RiverHalfWidth - 2 && y >= Math.Min(a.Y, ChannelFromY) - 10 && y <= Math.Max(b.Y, ChannelToY) + 10;
    }

    /// <summary>The chord where the channel leaves the lagoon: (south end, north end), both on the ellipse.</summary>
    private static ((double X, double Y) South, (double X, double Y) North) ChannelChordEnds()
    {
        double dx = -ChannelChord * LagoonRx, dy = LagoonRy * Math.Sqrt(1 - ChannelChord * ChannelChord);
        return ((LagoonCentre.X + dx, LagoonCentre.Y - dy), (LagoonCentre.X + dx, LagoonCentre.Y + dy));
    }

    /// <summary>⭐ CE-13126 — the lagoon: the ellipse every 6°, counter-clockwise from the chord's SOUTH end round the east side to its north end (the chord
    /// closes it — the edge it shares with the channel).</summary>
    private static List<(double, double)> Lagoon()
    {
        var (south, north) = ChannelChordEnds();
        double aS = Math.Atan2((south.Y - LagoonCentre.Y) / LagoonRy, (south.X - LagoonCentre.X) / LagoonRx);   // ~ −151°
        double aN = Math.Atan2((north.Y - LagoonCentre.Y) / LagoonRy, (north.X - LagoonCentre.X) / LagoonRx);   // ~ +151°
        var ring = new List<(double, double)> { south };
        for (double a = aS + Math.PI / 30; a < aN - 1e-6; a += Math.PI / 30)
            ring.Add((LagoonCentre.X + LagoonRx * Math.Cos(a), LagoonCentre.Y + LagoonRy * Math.Sin(a)));
        ring.Add(north);
        ring.Add(south);
        return Ccw(ring);
    }

    /// <summary>⭐ CE-13126 — the channel: the lagoon's chord (south → north), then west to the river's EAST bank, along it through the deep reach's OWN
    /// vertices (north → south), so the two edges it shares are exactly the neighbours' edges.</summary>
    private static List<(double, double)> Channel(double mouth)
    {
        var (south, north) = ChannelChordEnds();
        var reach = Reach(mouth, FordFromY, atTheSea: true);
        var bank = reach.Where(p => p.Item2 >= ChannelFromY && p.Item2 <= ChannelToY && p.Item1 > RiverX(p.Item2)).OrderByDescending(p => p.Item2).ToList();
        var ring = new List<(double, double)> { south, north };
        ring.AddRange(bank);
        ring.Add(south);
        return Ccw(ring);
    }

    /// <summary>⭐ CE-13126 — the tarn: a circle every 10°.</summary>
    private static List<(double, double)> Tarn()
    {
        var ring = new List<(double, double)>();
        for (int k = 0; k < 36; k++) ring.Add((TarnCentre.X + TarnRadius * Math.Cos(k * Math.PI / 18), TarnCentre.Y + TarnRadius * Math.Sin(k * Math.PI / 18)));
        ring.Add(ring[0]);
        return Ccw(ring);
    }

    /// <summary>The sea: the shoreline west to east every 10 m (the quay's corners exact), then the far corners — a simple ring.</summary>
    private static List<(double, double)> SeaRing()
    {
        var shore = new List<(double X, double Y)>();
        for (double x = MinX; x <= MaxX + 1e-9; x += 10)
        {
            if (x > QuayFromX - 10 && x < QuayFromX) { shore.Add((x, ShoreY(x))); shore.Add((QuayFromX - 0.01, ShoreY(QuayFromX - 0.01))); shore.Add((QuayFromX, QuayY)); continue; }
            if (x > QuayToX && x < QuayToX + 10) { shore.Add((QuayToX, QuayY)); shore.Add((QuayToX + 0.01, ShoreY(QuayToX + 0.01))); shore.Add((x, ShoreY(x))); continue; }
            // ⭐ CE-13123 — the shoreline goes ROUND the cove's land: out along the spit's root, round the spit and back, and out round the headland to the
            //   map's edge. 📐 Without it the import carved the sea's bed under the whole sea ring (1 : 40) and the spit came out 2 m UNDER water.
            if (x > CoveSpitFromX - 10 && x <= CoveSpitFromX)
            {
                shore.Add((CoveSpitFromX, ShoreY(CoveSpitFromX))); shore.Add((CoveSpitFromX, CoveSpitFarY)); shore.Add((CoveSpitToX, CoveSpitFarY));
                shore.Add((CoveSpitToX, CoveSpitNearY)); shore.Add((CoveSpitFromX + 30, CoveSpitNearY)); shore.Add((CoveSpitFromX + 30, ShoreY(CoveSpitFromX + 30)));
                continue;
            }
            if (x > CoveSpitFromX && x <= CoveSpitFromX + 30) continue;   // on the spit's root
            if (x > CoveHeadFromX - 10 && x <= CoveHeadFromX) { shore.Add((CoveHeadFromX, ShoreY(CoveHeadFromX))); shore.Add((CoveHeadFromX, CoveHeadToY)); shore.Add((MaxX, CoveHeadToY)); break; }
            shore.Add((x, ShoreY(x)));
        }
        var ring = new List<(double, double)>(shore) { (MaxX, MinY), (MinX, MinY), shore[0] };
        return Ccw(ring);
    }

    /// <summary>The river between two y (input frame): its two banks every 10 m, closed.</summary>
    /// <remarks>⭐ CE-5069 — the reach <paramref name="atTheSea"/> begins ON the sea's own shoreline (its 10 m vertices, <see cref="SeaShore"/>): the two
    /// bodies SHARE that edge. A straight mouth overlapped the sea's curved shore by a square metre or two, and the import (one body per water) merged the
    /// river into the sea.</remarks>
    private static List<(double, double)> Reach(double fromY, double toY, bool atTheSea = false)
    {
        var west = new List<(double, double)>(); var east = new List<(double, double)>();
        double xw = RiverX(fromY) - RiverHalfWidth, xe = RiverX(fromY) + RiverHalfWidth;
        if (atTheSea) { west.Add((xw, SeaShore(xw))); east.Add((xe, SeaShore(xe))); fromY = Math.Max(SeaShore(xw), SeaShore(xe)) + 10; }
        for (double y = fromY; ; y = Math.Min(toY, y + 10))
        {
            double cx = RiverX(y);
            west.Add((cx - RiverHalfWidth, y)); east.Add((cx + RiverHalfWidth, y));
            if (y >= toY) break;
        }
        east.Reverse();
        var ring = new List<(double, double)>(west); ring.AddRange(east);
        if (atTheSea)   // back along the shore, east to west, through the sea's own vertices
            for (double x = Math.Floor(xe / 10) * 10; x > xw; x -= 10) if (x < xe) ring.Add((x, ShoreY(x)));
        ring.Add(west[0]);
        return Ccw(ring);
    }

    /// <summary>The sea polygon's shoreline at x: its 10 m vertices joined straight (what <see cref="SeaRing"/> writes), not the smooth <see cref="ShoreY"/>.</summary>
    private static double SeaShore(double x)
    {
        double x0 = Math.Floor(x / 10) * 10;
        return ShoreY(x0) + (ShoreY(x0 + 10) - ShoreY(x0)) * (x - x0) / 10;
    }

    /// <summary>A closed ring turned counter-clockwise (the input set's rule) — reversed when its signed area is negative.</summary>
    private static List<(double, double)> Ccw(List<(double X, double Y)> ring)
    {
        double a = 0;
        for (int i = 0; i + 1 < ring.Count; i++) a += ring[i].X * ring[i + 1].Y - ring[i + 1].X * ring[i].Y;
        if (a < 0) ring.Reverse();
        return ring.Select(p => (p.X, p.Y)).ToList();
    }

    /// <summary>The roads: one behind the beach (west of the river) with a lane down to the beach, and a lane to the quay.</summary>
    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (-990, -150), (-800, -150), (-650, -150), (-580, -150) }),
        (RoadClass.Unclassified, new (double, double)[] { (-800, -150), (-800, -260) }),
        (RoadClass.Unclassified, new (double, double)[] { (525, 600), (525, 200), (525, -120) }),
    };

    /// <summary>Lone trees on the hills (inland, off the river and the roads), on a fixed lattice.</summary>
    public static List<(double X, double Y, double Z)> Trees()
    {
        var trees = new List<(double, double, double)>();
        for (double x = -950; x <= 950; x += 97)
            for (double y = 0; y <= 950; y += 89)
            {
                double jx = x + 23 * Math.Sin(y), jy = y + 19 * Math.Cos(x);
                if (Math.Abs(jx - RiverX(jy)) < 120 || Math.Abs(jx - 525) < 30 || Math.Abs(jy + 150) < 30) continue;
                if (LagoonZone(jx, jy) < 20 || Math.Sqrt((jx - TarnCentre.X) * (jx - TarnCentre.X) + (jy - TarnCentre.Y) * (jy - TarnCentre.Y)) < TarnRadius + 20) continue;   // ⭐ CE-13126
                trees.Add((jx, jy, Height(jx, jy)));
            }
        return trees;
    }

    /// <summary>
    /// Writes the input set to <paramref name="dir"/> (heights, water, roads — the net through netconvert when it is installed —, trees, empty
    /// buildings / walls, the manifest) and returns the problems <see cref="InputSetChecks"/> finds (none for a good set).
    /// </summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 4790000);
        int cols = (int)Math.Round((MaxX - MinX) / Cell) + 1, rows = (int)Math.Round((MaxY - MinY) / Cell) + 1;
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(MinX, MinY, Cell, cols, rows, frame)))
        {
            var row = new float[cols];
            for (int r = 0; r < rows; r++)
            {
                double y = MinY + (rows - 1 - r) * Cell;   // the first row is the north one
                for (int c = 0; c < cols; c++) row[c] = Height(MinX + c * Cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), Trees());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads());
        string roads = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, roads);
        SumoWriter.TryNetconvert(roads, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, MinX, MinY, MaxX, MaxY), "generator", w => { w.WriteString("name", "coast"); w.WriteString("design", "docs/designs/naval/DESIGN_Water_And_Boats.md §3b"); });
        return InputSetChecks.Check(dir);
    }
}

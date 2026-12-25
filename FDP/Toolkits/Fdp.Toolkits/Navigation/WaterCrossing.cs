using System;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-1, VW-3, VW-6, VW-8) — THE ONE RULE of a vehicle in water: the vehicle layer's water areas, a type's
    /// BAND, whether an area is OPEN to a band (with or without the order) and what a metre of it COSTS. Read by the query filter (<c>DoorAwareQueryFilter.WithFording</c>), the
    /// request builder (<see cref="NavLayerSelection.For"/>) and — when V-2 / V-4 / V-6 land — the vehicle bake, terrain's outer bake, the step and the road router, so every reader
    /// agrees BY CONSTRUCTION. Pure functions of their arguments; allocation-free.
    /// ⏳ The bake's half (the areas' stamping, <c>IsWaterCell</c>, the brook table) waits on V-2, held at V-0 (§12).
    /// </summary>
    public static class WaterCrossing
    {
        /// <summary>The six FORD bands' tops (m) — a vehicle's unprepared fording depths cluster here (§4 ③). Band <c>k</c> (1…6) is water no deeper than <c>BandTopM[k − 1]</c>.
        /// ⭐ <c>CE-3865</c> — the tops ARE the fleet's authored depths (0.3 cars · 0.7 pickups · 0.76 HMMWV · 1.0 bulldozer · 1.2 tanks · 1.4 T-62), so a type crosses any water no deeper
        /// than its own figure; only the Bradley / M109 (1.07) is rounded down, by 0.07 m. ⛔ Was 0.3 · 0.5 · 0.75 · 1.0 · 1.2 · 1.5: a 0.7 m pickup was refused 0.6 m water.</summary>
        public static ReadOnlySpan<float> BandTopM => new[] { 0.3f, 0.7f, 0.76f, 1.0f, 1.2f, 1.4f };

        /// <summary>The band value of a body that FLOATS (an amphibian): every water area is within its reach.</summary>
        public const int Floats = 7;

        /// <summary>The deepest ford band.</summary>
        public const int FordBands = 6;

        // ── the vehicle layer's water areas (VW-3, §4 ②): free ids, 2–15 in use, 63 the ground; the area field is 6 bits ─────────────────────────────────
        /// <summary>Ford band 1 (≤ 0.3 m); bands 2…6 follow (17…21).</summary>
        public const int Ford1Area = 16;
        /// <summary>Water deeper than the deepest ford band (&gt; 1.4 m) — a floater's alone.</summary>
        public const int DeepWaterArea = 22;
        /// <summary>Brook band 1 (≤ 0.3 m); bands 2, 3 follow (24, 25: ≤ 0.7, ≤ 0.76 m).</summary>
        public const int Brook1Area = 23;
        /// <summary>The minefield composites of 16…25: the same order, offset by <see cref="MinefieldOffset"/> (26…35).</summary>
        public const int MinefieldOffset = 10;
        /// <summary>The first and last vehicle-water area id (plain and composite).</summary>
        public const int FirstArea = Ford1Area, LastArea = Brook1Area + 2 + MinefieldOffset;

        /// <summary>Is <paramref name="area"/> the vehicle layer's water (a ford, deep water or a brook — plain or under a minefield)?</summary>
        public static bool IsVehicleWater(int area) => area >= FirstArea && area <= LastArea;

        /// <summary>Is <paramref name="area"/> a minefield composite of vehicle water (26…35)?</summary>
        public static bool IsMinefield(int area) => area >= Ford1Area + MinefieldOffset && area <= LastArea;

        /// <summary>The plain area of a vehicle-water area (a composite's water, 16…25).</summary>
        public static int PlainOf(int area) => IsMinefield(area) ? area - MinefieldOffset : area;

        // ── ⏳ the user's open questions as ONE-LINE SWITCHES (DECISIONS_Backend CE-3837) ────────────────────────────────────────────────────────────────
        /// <summary>⏳ VW-6a — may a FLOATER enter water WITHOUT an order? Lean: yes (swimming is what it is built for; deep water is priced ×3, so a near bridge still wins).
        /// ⭐ Then it may enter ANY water unordered (it would be odd to swim a deep reach freely and need an order for a shallow ford of the same river).</summary>
        public static readonly bool FloaterWithoutOrder = true;

        /// <summary>⏳ VW-13 (user) — may a vehicle cross a ROAD ford (a road built through the water) WITHOUT an order, when deep enough? Lean: yes — it is the road's own crossing (a brook's rule).</summary>
        public static readonly bool RoadFordWithoutOrder = true;

        /// <summary>
        /// ⭐ VW-13 — does a ROAD segment through water <paramref name="depth"/> deep (≤ 0: its kept posts are dry) open to a mover of <paramref name="band"/>, ordered (<paramref name="mayEnter"/>) or
        /// not? Its depth must be within the band (a band's top at least the depth; deeper than every ford band: a floater only), and — unless <see cref="RoadFordWithoutOrder"/> — the move ordered.
        /// </summary>
        /// <summary>⭐ CE-3853 (R-3134) — <see cref="OpensRoadFord"/> for a crossing that carries its depth as a ford AREA (an outer Ford link: <see cref="AreaOf"/> of its deepest water):
        /// the band the area needs, ⛔ deep water never (but to a floater).</summary>
        public static bool OpensRoadFordArea(int area, int band, bool mayEnter)
        {
            int a = PlainOf(area);
            if (a < Ford1Area || a > DeepWaterArea) return false;
            if (a == DeepWaterArea) return band >= Floats && (mayEnter || FloaterWithoutOrder);
            return OpensRoadFord(BandTopM[a - Ford1Area], band, mayEnter);
        }

        public static bool OpensRoadFord(float depth, int band, bool mayEnter)
        {
            if (band <= 0) return false;
            if (band >= Floats) return mayEnter || FloaterWithoutOrder || RoadFordWithoutOrder;
            var tops = BandTopM;
            int needed = 0;
            for (int i = 0; i < tops.Length; i++) if (depth <= tops[i] + 1e-4f) { needed = i + 1; break; }
            if (needed == 0 || band < needed) return false;
            return RoadFordWithoutOrder || mayEnter;
        }

        /// <summary>
        /// The BAND of a type: <see cref="Floats"/> for a floater; else the deepest ford band whose top is within its fording depth (rounded DOWN — §4 ③); 0 when it fords
        /// nothing (under 0.3 m, or no figure). A tiny tolerance keeps an authored 0.3 / 1.2 in its band despite float rounding.
        /// </summary>
        public static int BandOf(float fordingDepthM, bool floats)
        {
            if (floats) return Floats;
            var tops = BandTopM;
            int band = 0;
            for (int i = 0; i < tops.Length; i++)
                if (tops[i] <= fordingDepthM + 1e-4f) band = i + 1;
            return band;
        }

        /// <summary>The top (m) of a plain vehicle-water area: a ford's or a brook's band top; <see cref="float.PositiveInfinity"/> for deep water; NaN for anything else.</summary>
        public static float TopOf(int area)
        {
            int a = PlainOf(area);
            if (a >= Ford1Area && a < Ford1Area + FordBands) return BandTopM[a - Ford1Area];
            if (a == DeepWaterArea) return float.PositiveInfinity;
            if (a >= Brook1Area && a <= Brook1Area + 2) return BandTopM[a - Brook1Area];
            return float.NaN;
        }

        /// <summary>
        /// ⭐ VW-6 — is <paramref name="area"/> OPEN to a mover of <paramref name="band"/>, ordered (<paramref name="mayEnter"/>: <c>MaySwim</c>, read as "may enter water") or not?
        /// A BROOK band its depth allows: always. A FORD band its depth allows: only when ordered (or already in it — the request's own <c>MaySwim</c>, PathRequests ④). DEEP
        /// water: only a floater. A floater: every water area, unordered when <see cref="FloaterWithoutOrder"/>. Anything else that is not vehicle water: not this rule's (true).
        /// </summary>
        public static bool Opens(int area, int band, bool mayEnter)
        {
            if (!IsVehicleWater(area)) return true;
            if (band <= 0) return false;
            if (band >= Floats) return mayEnter || FloaterWithoutOrder;
            int a = PlainOf(area);
            if (a == DeepWaterArea) return false;
            if (a >= Brook1Area) return a - Brook1Area + 1 <= band;     // a brook: by depth alone (R-3132)
            return mayEnter && a - Ford1Area + 1 <= band;               // a ford: by depth AND the order (R-3132)
        }

        /// <summary>⭐ VW-8 — the factors: up to half the type's depth (a hull wades it at ~4 m/s against a reference 8 m/s), deeper (~2 m/s), afloat.</summary>
        public const float ShallowFordCost = 2f, DeepFordCost = 4f, AfloatCost = 3f;

        /// <summary>
        /// ⭐ VW-8 — what a metre of <paramref name="area"/> costs a mover of <paramref name="band"/> (a factor ≥ 1 — the A* heuristic stays admissible): ×2 up to half its depth,
        /// ×4 deeper; a floater ×3 where the water is deeper than its float depth (<see cref="FloatDepthM"/>) and the ford prices shallower. 1 for anything
        /// that is not vehicle water. Only an OPEN area is priced (<see cref="Opens"/> first).
        /// </summary>
        public static float CostOf(int area, int band)
        {
            if (!IsVehicleWater(area) || band <= 0) return 1f;
            float top = TopOf(area);
            float depth = band >= Floats ? FloatDepthM : BandTopM[Math.Min(band, FordBands) - 1];
            if (band >= Floats && top > depth) return AfloatCost;
            return top <= depth * 0.5f + 1e-4f ? ShallowFordCost : DeepFordCost;
        }

        // ── ⭐ VW-7 — the brook ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
        /// <summary>⭐ VW-7 — a brook is no deeper than this (m): a creek a section crosses on foot and a 4 × 4 drives through without engineers.</summary>
        public const float BrookMaxDepthM = 0.75f;
        /// <summary>⭐ VW-7 — the FALLBACK test's width (m), for a body with no kind (an old terrain): narrower than this ⇒ a brook (2·ΣA / ΣP over its reach group).</summary>
        public const float BrookMaxWidthM = 8f;
        /// <summary>⭐ VW-7 (coordinator `2026-12-24`) — the kind a stream imports as (terrain's CE-5105, <c>WaterBed.Stream</c>).</summary>
        public const string StreamKind = Fdp.Toolkit.Terrain.WaterBed.Stream;

        /// <summary>
        /// ⭐ VW-3 — the vehicle layer's AREA of a water cell <paramref name="depth"/> deep (m; ≤ 0 = a carved bed's dry rim — band 1 of its kind): a brook band (23…25) in a brook, else a
        /// ford band (16…21) up to the deepest ford top, else deep water (22).
        /// </summary>
        public static int AreaOf(float depth, bool brook)
        {
            var tops = BandTopM;
            if (brook)
            {
                for (int i = 0; i < 3; i++) if (depth <= tops[i] + 1e-4f) return Brook1Area + i;
                return Brook1Area + 2;   // a brook is ≤ 0.75 m by definition (band 3's top is 0.76)
            }
            for (int i = 0; i < tops.Length; i++) if (depth <= tops[i] + 1e-4f) return Ford1Area + i;
            return DeepWaterArea;
        }

        /// <summary>⭐ VW-9 — a vehicle's speed in water (m/s): up to half its fording depth, and deeper.</summary>
        public const float ShallowWaterSpeedMps = 4f, DeepWaterSpeedMps = 2f;

        /// <summary>⭐ VW-9 — the speed cap of a vehicle of <paramref name="fordingDepthM"/> in water <paramref name="depth"/> deep (m; ≤ 0 = a dry rim — the shallow cap).</summary>
        public static float SpeedCapMps(float depth, float fordingDepthM) => depth <= fordingDepthM * 0.5f + 1e-4f ? ShallowWaterSpeedMps : DeepWaterSpeedMps;

        /// <summary>The float depth used to price a floater's water (m) — the amphibian class default.</summary>
        public const float FloatDepthM = Fdp.Toolkit.Motion.Locomotions.AmphibiousFloatDepthM;
    }
}

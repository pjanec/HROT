using System.Numerics;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-3781</c> (docs/designs/naval/DESIGN_Water_And_Boats.md §9 W2; docs/blueprints/batches/NOTE_Backend_To_Ui_Boat_Kits.md) — the shape kits of the BOATS: the patrol craft (the Swift boat 124 and
/// the CB90 125 share one kit, sized by their TKB boxes), the landing craft (126) and the speedboat (127).
/// <para>⭐ THE FRAME. A kit's parts are fractions of the type's box like every kit's, measured from the box's BOTTOM — and a boat's box runs from its KEEL up to its top
/// (<c>Body.Geometry</c>: <c>Height = top + draught</c>, the body frame's z = 0 the WATER LINE; <see cref="KitFromTkb"/> / <c>EntityBodyLayer3D</c> shift the kit by <c>BodyCentreZ − height/2</c>).
/// So a kit z of <c>draught</c> (m) is the water line.</para>
/// <para>⭐ The LANDING CRAFT's kit is ALSO backend's part kit (CE-3751): <see cref="LandingCraftPartNames"/> names its parts, in order. The well is OPEN (men stand in it): the hull is a bottom, two sides, a
/// stern wall and a deck — never one solid box; the bow is left open — the RAMP is the type's bow OPENING (<c>OpeningDto</c>: hinge, length, width), posed by the fittings pass, not a part.</para>
/// </summary>
public static class BoatKits
{
    // ── the landing craft: the TKB's box (Hull(16.1, 4.9, draft 1.45, top 3.6)) — the numbers of assets/buildings/lcm-well.building.json ──────────────
    /// <summary>The LCM's length, beam, height (keel to the tower's top) and draught (m): the TKB 126's body box.</summary>
    public const float LcL = 16.1f, LcW = 4.9f, LcH = 5.05f, LcDraught = 1.45f;

    /// <summary>One landing-craft part in BODY metres (x forward, y left, z ABOVE THE WATER LINE), as the fractions of the box a part is.</summary>
    private static KitPart Lc(float x, float y, float z, float lx, float ly, float lz, ColourRole c)
        => ShapeKits.Box(x / LcL, y / LcW, (z + LcDraught) / LcH, lx / LcL, ly / LcW, lz / LcH, c);

    /// <summary>The landing craft's parts with their names — ONE list, so the names can never drift from the parts (rail).</summary>
    private static (string Name, KitPart Part)[] LandingCraftNamed() => new[]
    {
        // the hull: a bottom slab with a skeg, two sides and a stern wall of the well, a deck over the voids (the fuel lies in between)
        ("Bottom",       Lc(0f, 0f, -1.0f, 16.1f, 4.3f, 0.2f, ColourRole.Dark)),         // the flat bottom (z −1.1 … −0.9); runs on to the bow lip
        ("Skeg",         Lc(-1.0f, 0f, -1.275f, 9.0f, 0.3f, 0.35f, ColourRole.Dark)),    // the keel down to the 1.45 m draught
        ("SideLeft",     Lc(1.47f, 2.375f, 0.385f, 12.14f, 0.15f, 2.97f, ColourRole.Body)),   // the well's gunwale: z −1.1 … 1.87 (1.6 m over the deck, as the layout)
        ("SideRight",    Lc(1.47f, -2.375f, 0.385f, 12.14f, 0.15f, 2.97f, ColourRole.Body)),
        ("WellRear",     Lc(-4.525f, 0f, 0.385f, 0.15f, 4.6f, 2.97f, ColourRole.Body)),  // the stern wall of the well (the layout's hull-rear)
        ("WellDeck",     Lc(1.47f, 0f, 0.17f, 12.14f, 4.6f, 0.2f, ColourRole.Dark)),     // the floor men stand on: its top is the layout's frameZ 0.27
        // the fuel: two tanks between the bottom and the deck, under the well
        ("FuelLeft",     Lc(1.0f, 0.9f, -0.4f, 3.0f, 1.2f, 0.8f, ColourRole.Metal)),
        ("FuelRight",    Lc(1.0f, -0.9f, -0.4f, 3.0f, 1.2f, 0.8f, ColourRole.Metal)),
        // aft of the well: the engine house (a deck, two sides, an aft wall, a roof) with the ENGINE inside, and the coxswain's tower on it
        ("AftDeck",      Lc(-6.325f, 0f, 0.17f, 3.45f, 4.9f, 0.2f, ColourRole.Body)),
        ("AftSideLeft",  Lc(-6.325f, 2.375f, 0.65f, 3.45f, 0.15f, 3.5f, ColourRole.Body)),
        ("AftSideRight", Lc(-6.325f, -2.375f, 0.65f, 3.45f, 0.15f, 3.5f, ColourRole.Body)),
        ("AftWall",      Lc(-7.975f, 0f, 0.65f, 0.15f, 4.6f, 3.5f, ColourRole.Body)),
        ("AftRoof",      Lc(-6.325f, 0f, 2.35f, 3.45f, 4.9f, 0.1f, ColourRole.Body)),
        ("Engine",       Lc(-6.4f, 0f, 0.9f, 2.4f, 2.0f, 1.2f, ColourRole.Dark)),        // inside the house: never seen, struck by a round that gets there
        ("TowerCab",     Lc(-6.2f, 0f, 2.85f, 1.4f, 1.8f, 0.9f, ColourRole.Body)),       // the coxswain's tower …
        ("TowerGlass",   Lc(-5.48f, 0f, 2.9f, 0.03f, 1.6f, 0.6f, ColourRole.Glass)),     // … its windows, forward …
        ("TowerRoof",    Lc(-6.2f, 0f, 3.55f, 1.6f, 2.0f, 0.1f, ColourRole.Body)),       // … and its roof at the 3.6 m top
    };

    /// <summary>⭐ The landing craft's part names, in kit order (the order backend's <c>Combat.BodyZones</c> indexes — the colliding parts are all of them: every part is a hull part).</summary>
    public static readonly string[] LandingCraftPartNames = NamesOf(LandingCraftNamed());

    /// <summary>⭐ CE-3781 — the landing craft: see <see cref="LandingCraftNamed"/>. No turret; the bow ramp is the type's opening.</summary>
    public static readonly ShapeKit LandingCraft = new(PartsOf(LandingCraftNamed()), default);

    // ── the patrol craft (Swift / CB90) and the speedboat: fractions of the box (x forward, y left, z up from the KEEL) ──────────────────────────────
    /// <summary>The patrol craft's parts with their names — ONE list, so the names can never drift from the parts (rail). ⭐ CE-3751 / CE-3764: ALSO backend's
    /// part kit, at most 16 parts (a ship groups its compartments) — the ENGINE room aft, the FUEL amidships and the MAGAZINE under the pilot house lie inside the hull,
    /// never seen, struck by what gets in.</summary>
    private static (string Name, KitPart Part)[] PatrolNamed() => new[]
    {
        ("Hull",        ShapeKits.Box(-0.06f, 0f, 0.14f, 0.82f, 0.96f, 0.27f, ColourRole.Body)),                 // the hull
        ("Bow",         ShapeKits.Box(0.38f, 0f, 0.14f, 0.24f, 0.56f, 0.24f, ColourRole.Body)),                  // the narrowing bow
        ("Transom",     ShapeKits.Box(-0.46f, 0f, 0.05f, 0.06f, 0.9f, 0.10f, ColourRole.Dark)),                  // the transom, down to the screws
        ("PilotHouse",  ShapeKits.Box(0.10f, 0f, 0.41f, 0.30f, 0.56f, 0.18f, ColourRole.Body)),                  // the pilot house
        ("Windscreen",  ShapeKits.Box(0.255f, 0f, 0.43f, 0.015f, 0.50f, 0.09f, ColourRole.Glass)),               // its windscreen
        ("PilotRoof",   ShapeKits.Box(0.10f, 0f, 0.51f, 0.34f, 0.62f, 0.025f, ColourRole.Dark)),                 // its roof
        ("GunTub",      ShapeKits.Cyl(PartAxis.Z, 0.20f, 0f, 0.55f, 0.07f, 0f, 0.07f, ColourRole.Metal)),        // the gun tub
        ("BarrelLeft",  ShapeKits.Cyl(PartAxis.X, 0.245f, 0.012f, 0.58f, 0.09f, 0f, 0.012f, ColourRole.Metal)),  // the twin barrels
        ("BarrelRight", ShapeKits.Cyl(PartAxis.X, 0.245f, -0.012f, 0.58f, 0.09f, 0f, 0.012f, ColourRole.Metal)),
        ("AftMount",    ShapeKits.Cyl(PartAxis.Z, -0.30f, 0f, 0.34f, 0.04f, 0f, 0.12f, ColourRole.Metal)),       // the pedestal gun aft
        ("AftBarrel",   ShapeKits.Cyl(PartAxis.X, -0.34f, 0f, 0.40f, 0.07f, 0f, 0.012f, ColourRole.Metal)),
        ("Mast",        ShapeKits.Box(-0.12f, 0f, 0.74f, 0.022f, 0.022f, 0.48f, ColourRole.Metal)),              // the mast
        ("RadarBar",    ShapeKits.Box(-0.12f, 0f, 0.93f, 0.02f, 0.18f, 0.025f, ColourRole.Metal)),               // its radar bar
        // inside the hull (z 0.005 … 0.275 of the box): never seen
        ("Engine",      ShapeKits.Box(-0.36f, 0f, 0.13f, 0.14f, 0.50f, 0.18f, ColourRole.Dark)),                 // the engine room aft, over the screws
        ("Fuel",        ShapeKits.Box(-0.22f, 0f, 0.10f, 0.10f, 0.70f, 0.12f, ColourRole.Metal)),                // the tanks forward of it
        ("Magazine",    ShapeKits.Box(0.15f, 0f, 0.14f, 0.08f, 0.30f, 0.14f, ColourRole.Dark)),                  // the ammunition, under the pilot house and the forward gun
    };

    /// <summary>⭐ The patrol craft's part names, in kit order (every part is a hull part: the kit is not articulated).</summary>
    public static readonly string[] PatrolCraftPartNames = NamesOf(PatrolNamed());

    /// <summary>⭐ CE-3781 — the patrol craft (class <c>PatrolCraft</c>, the Swift boat): see <see cref="PatrolNamed"/>. No turret (the CB90's is <see cref="CombatBoat"/>).</summary>
    public static readonly ShapeKit PatrolCraft = new(PartsOf(PatrolNamed()), default);

    // ── ⭐ CE-6564 — the CB90: the patrol kit's frame (fractions of the box 15.8 × 4.4 × 5.2, z from the KEEL), a turret with twin barrels that turns. The TKB's
    //   TurretDto (pivot (−0.99, −0.03, 1.51) from the water line = 2.41 m above the keel; trunnion +1.72, +0.54) places the turret part (KitFromTkb). ≤ 16 parts, named like the patrol craft's.
    private static (string Name, KitPart Part)[] CombatBoatNamed()
    {
        var p = PatrolNamed();
        KitPart Patrol(string name) { foreach (var x in p) if (x.Name == name) return x.Part; throw new System.InvalidOperationException(name); }
        return new[]
        {
            ("Hull",        Patrol("Hull")), ("Bow", Patrol("Bow")), ("Transom", Patrol("Transom")),
            ("PilotHouse",  ShapeKits.Box(0.18f, 0f, 0.42f, 0.20f, 0.62f, 0.29f, ColourRole.Body)),            // forward, its roof under the barrels
            ("Windscreen",  ShapeKits.Box(0.282f, 0f, 0.47f, 0.015f, 0.56f, 0.09f, ColourRole.Glass)),
            ("PilotRoof",   ShapeKits.Box(0.18f, 0f, 0.575f, 0.23f, 0.68f, 0.025f, ColourRole.Dark)),
            ("TurretRing",  ShapeKits.Cyl(PartAxis.Z, -0.063f, 0f, 0.37f, 0.19f, 0f, 0.13f, ColourRole.Metal)),   // the barbette, deck to the turret
            ("Turret",      ShapeKits.Box(-0.063f, 0f, 0.56f, 0.19f, 0.50f, 0.19f, ColourRole.Body, role: PartRole.Turret)),
            ("BarrelLeft",  ShapeKits.Box(0.134f, 0.041f, 0.631f, 0.177f, 0.04f, 0.027f, ColourRole.Metal, role: PartRole.Gun)),   // 0.73 … 3.52 m: trunnion to muzzle
            ("BarrelRight", ShapeKits.Box(0.134f, -0.041f, 0.631f, 0.177f, 0.04f, 0.027f, ColourRole.Metal, role: PartRole.Gun)),
            ("Mast",        ShapeKits.Box(-0.25f, 0f, 0.79f, 0.022f, 0.022f, 0.42f, ColourRole.Metal)),
            ("RadarBar",    ShapeKits.Box(-0.25f, 0f, 0.98f, 0.02f, 0.18f, 0.025f, ColourRole.Metal)),
            ("Engine",      Patrol("Engine")), ("Fuel", Patrol("Fuel")), ("Magazine", Patrol("Magazine")),
        };
    }

    /// <summary>The CB90's part names, in kit order (⚠ kept in step with <see cref="PatrolCraftPartNames"/>' compartments — Engine, Fuel, Magazine).</summary>
    public static readonly string[] CombatBoatPartNames = NamesOf(CombatBoatNamed());

    /// <summary>⭐ CE-6564 — the CB90: articulated, pivots from the TKB (<see cref="KitFromTkb"/>); the default pivots are the TKB's own numbers as fractions of the box.</summary>
    public static readonly ShapeKit CombatBoat = new(PartsOf(CombatBoatNamed()), new KitPivots(new Vector2(-0.063f, -0.007f), new Vector2(0.046f, 0.567f)));

    private static string[] NamesOf((string Name, KitPart Part)[] n) { var r = new string[n.Length]; for (int i = 0; i < n.Length; i++) r[i] = n[i].Name; return r; }
    private static KitPart[] PartsOf((string Name, KitPart Part)[] n) { var r = new KitPart[n.Length]; for (int i = 0; i < n.Length; i++) r[i] = n[i].Part; return r; }

    private static KitPart[] MotorboatParts() => new[]
    {
        ShapeKits.Box(-0.02f, 0f, 0.15f, 0.92f, 0.96f, 0.30f, ColourRole.Body),                 // the hull
        ShapeKits.Box(0.40f, 0f, 0.17f, 0.20f, 0.60f, 0.26f, ColourRole.Body),                  // the bow
        ShapeKits.Box(0.14f, 0f, 0.46f, 0.02f, 0.80f, 0.20f, ColourRole.Glass),                 // the windscreen
        ShapeKits.Box(0.10f, 0.20f, 0.34f, 0.10f, 0.22f, 0.16f, ColourRole.Dark),               // the driver's and the passenger's seats
        ShapeKits.Box(0.10f, -0.20f, 0.34f, 0.10f, 0.22f, 0.16f, ColourRole.Dark),
        ShapeKits.Box(-0.30f, 0f, 0.34f, 0.12f, 0.80f, 0.14f, ColourRole.Dark),                 // the stern bench
        ShapeKits.Box(-0.47f, 0f, 0.38f, 0.06f, 0.16f, 0.34f, ColourRole.Metal),                // the outboard motor
    };

    /// <summary>⭐ CE-3781 — the speedboat (class <c>Motorboat</c>): see <see cref="MotorboatParts"/>.</summary>
    public static readonly ShapeKit Motorboat = new(MotorboatParts(), default);

    /// <summary>A boat's box when the TKB gives none: the Swift boat's 15.4 × 4.5 and a mast's height (the TKB's own wins).</summary>
    public static Vector3 SizeOf(VisualFamily family) => family switch
    {
        VisualFamily.LandingCraft => new Vector3(LcL, LcW, LcH),
        VisualFamily.CombatBoat => new Vector3(15.8f, 4.4f, 5.2f),
        VisualFamily.Motorboat => new Vector3(6.7f, 2.1f, 1.4f),
        _ => new Vector3(15.6f, 4.5f, 6.5f),
    };
}

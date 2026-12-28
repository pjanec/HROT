using System.Numerics;
using Fdp.Toolkit.Tkb.Domain;
using static Hrot.UI.Common.Map3D.ShapeKits;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-1457 (<c>docs/DESIGN_Map_3D_Mode.md</c> §6ad-3, TC2) — seven block kits for the wheeled road vehicles a TKB type names by
/// <see cref="CarBodyStyle"/>, in the <see cref="ShapeKits"/> vocabulary (fractions of the type's size; x forward, y across, z up; wheels
/// 0.42 of the height across, so the roll animation and the ground contact are the car kit's). Each is its own silhouette — a bus is not a
/// stretched car.
/// </summary>
public static class CarKits
{
    /// <summary>A typical size (length, width, height in metres) of a style — what the TKB types are authored at.</summary>
    public static Vector3 TypicalSize(CarBodyStyle style) => style switch
    {
        CarBodyStyle.Sedan => new(4.6f, 1.8f, 1.45f),
        CarBodyStyle.Estate => new(4.7f, 1.82f, 1.5f),
        CarBodyStyle.SmallHatch => new(3.7f, 1.66f, 1.5f),
        CarBodyStyle.Suv => new(4.6f, 1.9f, 1.75f),
        CarBodyStyle.Van => new(5.3f, 2.0f, 2.3f),
        CarBodyStyle.Bus => new(12.0f, 2.55f, 3.0f),
        CarBodyStyle.FireEngine => new(9.5f, 2.5f, 3.3f),
        _ => new(8.0f, 2.5f, 3.4f),
    };

    /// <summary>The kit of a style.</summary>
    public static ShapeKit For(CarBodyStyle style) => style switch
    {
        CarBodyStyle.Sedan => Sedan,
        CarBodyStyle.Estate => Estate,
        CarBodyStyle.SmallHatch => SmallHatch,
        CarBodyStyle.Suv => Suv,
        CarBodyStyle.Van => Van,
        CarBodyStyle.Bus => Bus,
        CarBodyStyle.FireEngine => FireEngine,
        _ => BoxTruck,
    };

    /// <summary>The style a type names (<see cref="VisualDefinitionDto.BodyStyle"/>), or null for none / an unknown name.</summary>
    public static CarBodyStyle? Parse(string? name)
        => !string.IsNullOrWhiteSpace(name) && System.Enum.TryParse<CarBodyStyle>(name, ignoreCase: true, out var s) && System.Enum.IsDefined(s) ? s : null;

    /// <summary>Four wheels on two axles at fractions <paramref name="xf"/> / <paramref name="xr"/> of the length, each with its spoke (as long as the wheel is wide across).</summary>
    private static KitPart[] Wheels(CarBodyStyle style, float xf, float xr, float track, float width)
    {
        var size = TypicalSize(style);
        float spoke = 0.42f * size.Z / size.X;   // the wheel's diameter, as a fraction of the length
        var parts = new List<KitPart>(8);
        foreach (float x in new[] { xf, xr })
            foreach (float y in new[] { track, -track })
            {
                parts.Add(Cyl(PartAxis.Y, x, y, 0.21f, 0f, width, 0.42f, ColourRole.Dark));
                parts.Add(new KitPart(PartShape.Box, new Vector3(x, y, 0.21f), new Vector3(spoke, width * 1.06f, 0.03f), ColourRole.Metal, Role: PartRole.WheelSpoke));
            }
        return parts.ToArray();
    }

    private static ShapeKit Make(CarBodyStyle style, float xf, float xr, float track, float width, params KitPart[] body)
        => new(body.Concat(Wheels(style, xf, xr, track, width)).ToArray(), default);

    /// <summary>Three boxes: a bonnet, a cabin, a boot.</summary>
    public static readonly ShapeKit Sedan = Make(CarBodyStyle.Sedan, 0.32f, -0.32f, 0.45f, 0.12f,
        Box(0f, 0f, 0.36f, 1.0f, 1.0f, 0.32f, ColourRole.Body),
        Box(0.37f, 0f, 0.56f, 0.26f, 0.98f, 0.08f, ColourRole.Body),               // bonnet
        Box(-0.37f, 0f, 0.58f, 0.26f, 0.98f, 0.12f, ColourRole.Body),              // boot
        Box(-0.06f, 0f, 0.72f, 0.46f, 0.88f, 0.30f, ColourRole.Glass),             // cabin
        Box(-0.06f, 0f, 0.89f, 0.44f, 0.86f, 0.04f, ColourRole.Body));             // roof

    /// <summary>A long roof running to the tail.</summary>
    public static readonly ShapeKit Estate = Make(CarBodyStyle.Estate, 0.32f, -0.32f, 0.45f, 0.12f,
        Box(0f, 0f, 0.36f, 1.0f, 1.0f, 0.32f, ColourRole.Body),
        Box(0.38f, 0f, 0.56f, 0.24f, 0.98f, 0.08f, ColourRole.Body),               // bonnet
        Box(-0.13f, 0f, 0.72f, 0.70f, 0.90f, 0.32f, ColourRole.Glass),             // a long cabin, to the tail
        Box(-0.13f, 0f, 0.90f, 0.70f, 0.88f, 0.04f, ColourRole.Body));             // the long roof

    /// <summary>Short and tall, a steep tail.</summary>
    public static readonly ShapeKit SmallHatch = Make(CarBodyStyle.SmallHatch, 0.30f, -0.30f, 0.45f, 0.12f,
        Box(0f, 0f, 0.36f, 1.0f, 1.0f, 0.34f, ColourRole.Body),
        Box(0.38f, 0f, 0.56f, 0.22f, 0.98f, 0.08f, ColourRole.Body),               // a short bonnet
        Box(-0.08f, 0f, 0.74f, 0.54f, 0.90f, 0.40f, ColourRole.Glass),             // a tall cabin
        Box(-0.08f, 0f, 0.95f, 0.50f, 0.88f, 0.04f, ColourRole.Body),              // roof
        Box(-0.38f, 0f, 0.70f, 0.14f, 0.90f, 0.40f, ColourRole.Glass, pitch: -28f)); // the steep tail

    /// <summary>High and upright, a big cabin.</summary>
    public static readonly ShapeKit Suv = Make(CarBodyStyle.Suv, 0.31f, -0.31f, 0.46f, 0.14f,
        Box(0f, 0f, 0.46f, 1.0f, 1.0f, 0.46f, ColourRole.Body),
        Box(-0.05f, 0f, 0.82f, 0.74f, 0.92f, 0.34f, ColourRole.Glass),             // a tall, boxy cabin
        Box(-0.05f, 0f, 0.995f, 0.72f, 0.90f, 0.03f, ColourRole.Body));            // roof (+ the spare wheel below)

    /// <summary>One box with a short bonnet.</summary>
    public static readonly ShapeKit Van = Make(CarBodyStyle.Van, 0.32f, -0.30f, 0.45f, 0.12f,
        Box(-0.06f, 0f, 0.56f, 0.88f, 1.0f, 0.80f, ColourRole.Body),               // the one box
        Box(0.44f, 0f, 0.34f, 0.12f, 0.98f, 0.26f, ColourRole.Body),               // a short bonnet
        Box(0.375f, 0f, 0.74f, 0.04f, 0.90f, 0.32f, ColourRole.Glass),             // the windscreen
        Box(0.22f, 0f, 0.76f, 0.26f, 1.02f, 0.22f, ColourRole.Glass));             // the cab's side windows

    /// <summary>The wheels' names, in <see cref="Wheels"/>' order (front then rear axle, left then right, each wheel then its spoke).</summary>
    private static readonly string[] WheelNames =
        { "WheelFrontLeft", "SpokeFrontLeft", "WheelFrontRight", "SpokeFrontRight", "WheelRearLeft", "SpokeRearLeft", "WheelRearRight", "SpokeRearRight" };

    /// <summary>A long box, a window band, a flat front, two long-spaced axles — ⭐ CE-3756 / CE-3751: with its ENGINE at the rear and its FUEL tank, inside the body (never seen).</summary>
    private static readonly (string Name, KitPart Part)[] BusBody =
    {
        ("Body",       Box(0f, 0f, 0.53f, 1.0f, 1.0f, 0.72f, ColourRole.Body)),
        ("Windows",    Box(-0.01f, 0f, 0.69f, 0.94f, 1.02f, 0.26f, ColourRole.Glass)),             // the window band
        ("Windscreen", Box(0.497f, 0f, 0.68f, 0.012f, 0.92f, 0.34f, ColourRole.Glass)),            // the flat windscreen
        ("RoofGear",   Box(0f, 0f, 0.905f, 0.98f, 0.9f, 0.04f, ColourRole.Dark)),                  // roof gear
        ("Engine",     Box(-0.42f, 0f, 0.32f, 0.12f, 0.70f, 0.22f, ColourRole.Dark)),              // the rear engine, under the back seats
        ("Fuel",       Box(0.05f, -0.36f, 0.24f, 0.08f, 0.20f, 0.08f, ColourRole.Metal)),          // the tank, low on the right between the axles
    };

    /// <summary>⭐ The bus's part names, in kit order (the wheels and their spokes after the body).</summary>
    public static readonly string[] BusPartNames = NamesOf(BusBody);

    public static readonly ShapeKit Bus = Make(CarBodyStyle.Bus, 0.33f, -0.30f, 0.46f, 0.07f, PartsOf(BusBody));

    /// <summary>A cab and a separate cargo box — ⭐ CE-3756 / CE-3751: the ENGINE under the cab, the FUEL tank on the frame between the cab and the box.</summary>
    private static readonly (string Name, KitPart Part)[] BoxTruckBody =
    {
        ("Chassis",  Box(0f, 0f, 0.27f, 1.0f, 0.86f, 0.10f, ColourRole.Dark)),                   // the chassis
        ("Cab",      Box(0.38f, 0f, 0.55f, 0.24f, 0.96f, 0.78f, ColourRole.Body)),               // the cab
        ("CabGlass", Box(0.42f, 0f, 0.70f, 0.17f, 0.98f, 0.30f, ColourRole.Glass)),              // its windows
        ("CargoBox", Box(-0.14f, 0f, 0.62f, 0.68f, 1.0f, 0.82f, ColourRole.Body)),               // the cargo box, apart from the cab
        ("Engine",   Box(0.38f, 0f, 0.40f, 0.16f, 0.60f, 0.18f, ColourRole.Dark)),               // under the cab
        ("Fuel",     Box(0.23f, -0.40f, 0.30f, 0.05f, 0.12f, 0.08f, ColourRole.Metal)),          // in the gap between the cab and the box, on the right
    };

    /// <summary>⭐ The box truck's part names, in kit order (the wheels and their spokes after the body).</summary>
    public static readonly string[] BoxTruckPartNames = NamesOf(BoxTruckBody);

    public static readonly ShapeKit BoxTruck = Make(CarBodyStyle.BoxTruck, 0.36f, -0.30f, 0.45f, 0.08f, PartsOf(BoxTruckBody));

    /// <summary>⭐ CE-3902 look (flame §9.7 V-7) — a pumper: a red cab and body, silver locker shutters, a roof ladder, a light bar; the roof monitor is the TKB's turret.</summary>
    public static readonly ShapeKit FireEngine = Make(CarBodyStyle.FireEngine, 0.34f, -0.28f, 0.45f, 0.10f,
        Box(0f, 0f, 0.27f, 1.0f, 0.92f, 0.10f, ColourRole.Dark),                        // the chassis
        Box(-0.14f, 0f, 0.56f, 0.68f, 1.0f, 0.50f, ColourRole.Body),                    // the pump body
        Box(-0.34f, 0f, 0.56f, 0.20f, 1.02f, 0.40f, ColourRole.Bone),                   // locker shutters (silver-white), rear
        Box(-0.12f, 0f, 0.56f, 0.20f, 1.02f, 0.40f, ColourRole.Bone),                   // locker shutters, middle
        Box(0.10f, 0f, 0.56f, 0.16f, 1.02f, 0.40f, ColourRole.Bone),                    // locker shutters, front
        Box(0.36f, 0f, 0.59f, 0.28f, 1.0f, 0.62f, ColourRole.Body),                     // the cab
        Box(0.42f, 0f, 0.73f, 0.17f, 1.02f, 0.26f, ColourRole.Glass),                   // its windows
        Box(0.36f, 0f, 0.935f, 0.08f, 0.82f, 0.07f, ColourRole.Amber),                  // the light bar
        Box(-0.14f, 0.30f, 0.84f, 0.66f, 0.04f, 0.03f, ColourRole.Bone),                // the roof ladder's rails
        Box(-0.14f, 0.40f, 0.84f, 0.66f, 0.04f, 0.03f, ColourRole.Bone),
        Box(-0.36f, 0.35f, 0.84f, 0.012f, 0.12f, 0.02f, ColourRole.Bone),               // and its rungs
        Box(-0.24f, 0.35f, 0.84f, 0.012f, 0.12f, 0.02f, ColourRole.Bone),
        Box(-0.12f, 0.35f, 0.84f, 0.012f, 0.12f, 0.02f, ColourRole.Bone),
        Box(0.00f, 0.35f, 0.84f, 0.012f, 0.12f, 0.02f, ColourRole.Bone),
        Box(0.12f, 0.35f, 0.84f, 0.012f, 0.12f, 0.02f, ColourRole.Bone),
        // the roof monitor (turret 0: KitFromTkb places it at the TKB's pivot, 3.4 m up, and its barrel to the muzzle offset)
        Box(0.05f, 0f, 0.93f, 0.06f, 0.20f, 0.22f, ColourRole.Metal, role: PartRole.Turret),   // its pedestal, down to the roof
        new KitPart(PartShape.Cylinder, new Vector3(0.10f, 0f, 1.05f), new Vector3(0.08f, 0.09f, 0.05f), ColourRole.Metal, PartAxis.X, Role: PartRole.Gun));

    private static string[] NamesOf((string Name, KitPart Part)[] body)
    {
        var r = new string[body.Length + WheelNames.Length];
        for (int i = 0; i < body.Length; i++) r[i] = body[i].Name;
        WheelNames.CopyTo(r, body.Length);
        return r;
    }

    private static KitPart[] PartsOf((string Name, KitPart Part)[] body) { var r = new KitPart[body.Length]; for (int i = 0; i < body.Length; i++) r[i] = body[i].Part; return r; }
}

using System.Numerics;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-3781</c> — two small kits the modern front added: the combat ROBOT (class <c>Ugv</c> — the gun robot 129 and the kamikaze robot 130; docs/designs/modern-front/DESIGN_Combat_Ugv.md) and the DRONE TEAM
/// POST (class <c>DroneTeamPost</c>, TKB 8828; DESIGN_Drone_War_Behaviours §12.1). Fractions of the TKB's box (x forward, y left, z up from the ground).
/// </summary>
public static class UgvKits
{
    private static KitPart[] UgvParts() => new[]
    {
        ShapeKits.Box(0f, 0.38f, 0.19f, 1.00f, 0.24f, 0.38f, ColourRole.Dark),                  // the track, left
        ShapeKits.Box(0f, -0.38f, 0.19f, 1.00f, 0.24f, 0.38f, ColourRole.Dark),                 // the track, right
        ShapeKits.Box(0f, 0f, 0.46f, 0.86f, 0.62f, 0.30f, ColourRole.Body),                     // the hull
        ShapeKits.Box(0.42f, 0f, 0.42f, 0.14f, 0.60f, 0.20f, ColourRole.Body, pitch: 30f),      // the sloped front
        ShapeKits.Box(-0.10f, 0f, 0.65f, 0.40f, 0.44f, 0.08f, ColourRole.Dark),                 // the top plate (the weapon station / the charge's cover)
        ShapeKits.Cyl(PartAxis.Z, 0.20f, 0f, 0.80f, 0.05f, 0f, 0.30f, ColourRole.Metal),        // the camera mast
        ShapeKits.Box(0.20f, 0f, 0.93f, 0.10f, 0.14f, 0.10f, ColourRole.Glass),                 // the camera head
    };

    /// <summary>⭐ CE-3781 — the combat robot: tracks, a hull, a sloped front, a camera mast. No turret: the gun is the station's weapon, drawn as one.</summary>
    public static readonly ShapeKit Ugv = new(UgvParts(), default);

    private static KitPart[] PostParts() => new[]
    {
        ShapeKits.Box(0f, 0f, 0.28f, 1.00f, 1.00f, 0.56f, ColourRole.Body),                     // the log-and-earth mound
        ShapeKits.Box(0f, 0f, 0.62f, 0.90f, 0.90f, 0.14f, ColourRole.Dark),                     // the log roof
        ShapeKits.Box(0.49f, 0f, 0.26f, 0.02f, 0.28f, 0.40f, ColourRole.Dark),                  // the doorway
        ShapeKits.Cyl(PartAxis.Z, -0.30f, 0.30f, 0.79f, 0.02f, 0f, 0.40f, ColourRole.Metal),    // three antenna masts
        ShapeKits.Cyl(PartAxis.Z, -0.30f, -0.30f, 0.79f, 0.02f, 0f, 0.40f, ColourRole.Metal),
        ShapeKits.Cyl(PartAxis.Z, 0.10f, 0f, 0.74f, 0.02f, 0f, 0.50f, ColourRole.Metal),
        ShapeKits.Box(0.10f, 0f, 0.95f, 0.02f, 0.30f, 0.025f, ColourRole.Metal),                // the cross bar of the tall one
    };

    /// <summary>⭐ CE-3781 — the drone team's post: a mound with a roof and three antenna masts.</summary>
    public static readonly ShapeKit DroneTeamPost = new(PostParts(), default);

    private static KitPart[] StationParts() => new[]
    {
        ShapeKits.Cyl(PartAxis.Z, 0f, 0f, 0.35f, 0.15f, 0.15f, 0.70f, ColourRole.Metal),          // the pole
        ShapeKits.Box(0f, 0f, 0.84f, 0.30f, 1.00f, 0.32f, ColourRole.Body),                     // the sign board
        ShapeKits.Box(0f, 0f, 0.02f, 0.80f, 0.80f, 0.04f, ColourRole.Dark),                     // the base plate
    };

    /// <summary>⭐ CE-13294 — a station's post: a sign board on a pole.</summary>
    public static readonly ShapeKit StationPost = new(StationParts(), default);
}

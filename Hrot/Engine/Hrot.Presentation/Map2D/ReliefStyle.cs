using System.Numerics;

namespace Hrot.UI.Common.Map2D;

/// <summary>⭐ CE-6515 S-1 (docs/DESIGN_Map2D_Relief_Background.md §8 "what the mockup fixed", RB-4, RB-6) — the relief's look: one place for the numbers the shader and the rails share.</summary>
public static class ReliefStyle
{
    /// <summary>The base sand (RB-6), 0..255.</summary>
    public static readonly Vector3 Sand = new(235f, 228f, 205f);
    /// <summary>The contour brown (§8), 0..255.</summary>
    public static readonly Vector3 Brown = new(120f, 90f, 55f);

    /// <summary>shade = clamp(<see cref="ShadeFlat"/> + <see cref="ShadeGain"/> · lit, <see cref="ShadeMin"/>, 1), light from the north-west (§8).</summary>
    public const float ShadeFlat = 0.74f, ShadeGain = 1.25f, ShadeMin = 0.34f;

    /// <summary>Contour opacity: a normal line, an index line (every <see cref="IndexEvery"/>th, <see cref="IndexWidth"/>× as wide).</summary>
    public const float LineOpacity = 0.55f, IndexOpacity = 0.8f, IndexWidth = 1.6f;
    public const int IndexEvery = 5;

    /// <summary>The zoom (screen px per metre) below which the interval is <see cref="FarInterval"/>, and below which <see cref="MidInterval"/> (RB-4; never finer than <see cref="NearInterval"/>).</summary>
    public const float FarBelowZoom = 0.3f, MidBelowZoom = 1.5f;
    public const float FarInterval = 50f, MidInterval = 20f, NearInterval = 10f;

    /// <summary>The contour interval (m) at a zoom (screen pixels per metre): 50 · 20 · 10.</summary>
    public static float IntervalFor(float zoom) => zoom < FarBelowZoom ? FarInterval : zoom < MidBelowZoom ? MidInterval : NearInterval;

    /// <summary>⭐ S-3 — the tier (0 far / 1 middle / 2 near) of a zoom, and the contour interval of a tier: the same cut-offs as <see cref="IntervalFor"/>.</summary>
    public static int TierOf(float zoom) => zoom < FarBelowZoom ? 0 : zoom < MidBelowZoom ? 1 : 2;
    public static float IntervalOfTier(int tier) => tier == 0 ? FarInterval : tier == 1 ? MidInterval : NearInterval;

    /// <summary>The colour a FLAT terrain is tinted: the sand at the flat shade.</summary>
    public static Vector3 FlatColour => Sand * ShadeFlat;
}

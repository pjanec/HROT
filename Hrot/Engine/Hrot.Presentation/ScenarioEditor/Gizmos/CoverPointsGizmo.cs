using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Spatial.Eqs;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ Stage 7a (<c>CE-3134</c>, §3l C7) — the terrain's COVER DATABASE: every point of the <see cref="ICoverProvider"/> world
/// singleton that terrain residency publishes (<see cref="TerrainCoverProvider"/>), cover green and window firing positions blue,
/// a dot sized by stance (prone · crouch · stand) at the point's own Z, and a short tick toward the wall it faces. Nothing showed
/// cover before, so a wrong point was invisible. Has data = can draw: SimHost, Editor, CGF, IG, and the Replay Browser (which
/// mirrors the provider with the terrain). ⭐ <c>CE-3143</c>: plus the points beside every standing vehicle, lighter green (live, never in
/// the database). Toggled by the <c>Cover</c> layer (off by default — a town holds hundreds of points).
/// 📄 docs/DESIGN_Building_Interiors.md §3l.
/// </summary>
[GizmoProjector]
public sealed class CoverPointsGizmo : IGlobalStatelessGizmo
{
    public static readonly Rgba32 CoverColor  = new(0, 200, 80, 220);
    public static readonly Rgba32 WindowColor = new(0, 140, 255, 230);

    /// <summary>⭐ <c>CE-3143</c> — a point beside a STANDING vehicle (P-7a O5): live, gone when the vehicle drives off.</summary>
    public static readonly Rgba32 VehicleColor = new(150, 255, 150, 220);

    private readonly System.Collections.Generic.List<CoverPoint> _vehicle = new();

    /// <summary>The tick toward the wall, metres.</summary>
    public const float FacingTick = 0.6f;

    public void Draw(ISimulationView view, IDebugDrawBuilder draw)
    {
        if (!draw.IsLayerActive(DebugTraceLayers.Cover)) return;   // ⭐ CE-1071 — hidden: no points, no live vehicle cover query
        if (view is not EntityRepository repo || !repo.HasSingletonManaged<ICoverProvider>()) return;
        // ⭐ Only the terrain database enumerates its points; a designer-placed provider (tests) draws nothing.
        if (repo.GetSingletonManaged<ICoverProvider>() is not TerrainCoverProvider cover) return;
        var filter = GizmoViews.Of(draw);   // null (a headless host, a rail): everything in view, every detail
        bool in3D = filter is { Active: true, Is3D: true };
        // ⭐ CE-6522 — in 3-D the DATABASE is CoverLayer3D's retained mesh, built once per database (a new TerrainCoverProvider object each committed bake):
        //   📐 emitted here it was every point every frame (≈ 46 000 on city-battle), each a sphere re-built in immediate mode plus a wire sphere draw call.
        if (!in3D)
        {
            // ⭐ CE-6522 — in 2-D: only the points in view, and the facing tick only while it is at least ~6 px long (the dot alone shows cover at a distance)
            bool active = filter is { Active: true };
            bool tick = !active || filter!.MetresPerPixel <= 0f || filter.MetresPerPixel <= TickUpToMetresPerPixel;
            var points = cover.Points;
            // ⭐ CE-6522 — zoomed out, a dot is under ~2 px: at most ONE point per screen-pixel-sized cell (ThinnedOf, cached per database and zoom band)
            int[]? keep = active && filter!.MetresPerPixel > ThinFromMetresPerPixel ? ThinnedOf(cover, filter.MetresPerPixel) : null;
            int count = keep?.Length ?? points.Count;
            for (int j = 0; j < count; j++)   // ⛔ no foreach over the IReadOnlyList: it boxes an enumerator every frame (CLAUDE.md HOT PATH)
            {
                var p = points[keep != null ? keep[j] : j];
                if (active)
                {
                    var c = new Vector2(p.PositionX, p.PositionY);
                    var r = new Vector2(FacingTick, FacingTick);
                    if (!filter!.Overlaps(c - r, c + r)) continue;
                }
                Dot(draw, p, p.Kind == CoverKind.WindowFiring ? WindowColor : CoverColor, tick);
            }
        }

        // ⭐ CE-3143 — the points beside standing vehicles, from the SAME producer the cover query uses (VehicleCover.StandingPoints):
        //   they are in no database (a vehicle is read live, R-243/R-245), so without this the map showed less cover than the AI saw. A handful: drawn here in both views.
        _vehicle.Clear();
        if (VehicleCover.StandingPoints(view, EqsTerrainSight.World(view), _vehicle))
            for (int i = 0; i < _vehicle.Count; i++) Dot(draw, _vehicle[i], VehicleColor, tick: true);
    }

    /// <summary>⭐ CE-6522 — from this scale on (a standing dot, 0.7 m, is then under ~2 px) the 2-D map thins the database to one point per cell of about a pixel.</summary>
    public const float ThinFromMetresPerPixel = 0.35f;

    /// <summary>The cell of zoom band 0 (metres); band k is <c>ThinBaseCell · 2^k</c>.</summary>
    public const float ThinBaseCell = 0.5f;
    private const int ThinBands = 16;
    private TerrainCoverProvider? _thinFor;
    private readonly int[]?[] _thin = new int[]?[ThinBands];

    /// <summary>
    /// ⭐ CE-6522 — the indices of <paramref name="cover"/>'s points kept at <paramref name="metresPerPixel"/>: one per cell of the smallest band at least a pixel wide, a window
    /// firing position before a plain cover point (so the blue still shows). Built on first use of a band and kept until the database is replaced (a new provider object —
    /// every bake publishes one), so a steady frame allocates nothing.
    /// </summary>
    public int[] ThinnedOf(TerrainCoverProvider cover, float metresPerPixel)
    {
        if (!ReferenceEquals(cover, _thinFor)) { System.Array.Clear(_thin); _thinFor = cover; }
        int band = 0;
        float cell = ThinBaseCell;
        while (cell < metresPerPixel && band < ThinBands - 1) { cell *= 2f; band++; }
        if (_thin[band] is { } cached) return cached;
        var points = cover.Points;
        var taken = new System.Collections.Generic.HashSet<long>();
        var kept = new System.Collections.Generic.List<int>();
        for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                if ((p.Kind == CoverKind.WindowFiring) != (pass == 0)) continue;
                long key = ((long)(int)System.MathF.Floor(p.PositionX / cell) << 32) ^ (uint)(int)System.MathF.Floor(p.PositionY / cell);
                if (taken.Add(key)) kept.Add(i);
            }
        kept.Sort();
        return _thin[band] = kept.ToArray();
    }

    /// <summary>⭐ CE-6522 — the 2-D map draws the facing tick (<see cref="FacingTick"/> m) only up to this scale: beyond it the tick is under ~6 px.</summary>
    public const float TickUpToMetresPerPixel = 0.1f;

    private static void Dot(IDebugDrawBuilder draw, in CoverPoint p, Rgba32 color, bool tick)
    {
        var at = new Vector3(p.PositionX, p.PositionY, p.PositionZ + 0.05f);
        draw.DrawSphere(at, RadiusOf(p.StanceHeight), color, layer: DebugTraceLayers.Cover, fillColor: color);
        if (tick)
            draw.DrawLine(at, at + new Vector3(p.DirectionX, p.DirectionY, 0f) * FacingTick, color, 2f, SizeMode.ScreenPixels,
                layer: DebugTraceLayers.Cover);
    }

    /// <summary>The dot's radius by stance: prone 0.15 · crouch 0.25 · stand 0.35 m.</summary>
    public static float RadiusOf(byte stance) => stance switch { 0 => 0.15f, 1 => 0.25f, _ => 0.35f };
}

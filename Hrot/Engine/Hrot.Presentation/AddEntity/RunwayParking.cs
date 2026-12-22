using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-13144</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §17) — a plane placed near a runway's pad parks on the nearest FREE <see cref="TerrainRunway.Spot"/>, nose along the runway (the ladder's snap pattern,
/// CE-6565; Ctrl: free). The spots are the terrain's own (the ones the muscle parks on); a spot with a body within <see cref="TakenM"/> is taken. Asked every cursor move: 0 B steady.
/// </summary>
public sealed class RunwayParking
{
    /// <summary>A spot the ghost stands on: where, the parked plane's heading (rad, counter-clockwise from +X), and the runway it belongs to (the plane's home runway).</summary>
    public readonly record struct ParkSpot(Vector2 At, float Yaw, TerrainRunway Runway);

    /// <summary>How near (m) a spot the cursor must be; how near (m) a body makes a spot taken.</summary>
    public const float ReachM = 60f, TakenM = 12f;

    /// <summary>The line at the cursor while the ghost stands on a spot.</summary>
    public const string Hint = "snapped: a parking spot · Ctrl: free";

    private EntityRepository? _queried;
    private EntityQuery? _bodies;

    /// <summary>The free spot nearest <paramref name="cursor"/>, or null when none is within <see cref="ReachM"/>.</summary>
    public ParkSpot? Find(EntityRepository? world, Vector2 cursor)
    {
        if (world is null || !world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return null;
        var runways = terrain.Runways;
        ParkSpot? best = null;
        float bestD2 = ReachM * ReachM;
        for (int i = 0; i < runways.Count; i++)
        {
            var r = runways[i];
            for (int end = 0; end < 2; end++)
                for (int k = 0; k < r.SpotsPerPad; k++)
                {
                    var s = r.Spot(end, k);
                    var at = new Vector2(s.X, s.Y);
                    float d2 = Vector2.DistanceSquared(at, cursor);
                    if (d2 >= bestD2 || Taken(world, at)) continue;
                    var h = r.Heading(end);
                    bestD2 = d2; best = new ParkSpot(at, MathF.Atan2(h.Y, h.X), r);
                }
        }
        return best;
    }

    private bool Taken(EntityRepository world, Vector2 spot)
    {
        if (!world.IsComponentTypeRegistered<SimTransform>()) return false;
        if (!ReferenceEquals(_queried, world)) { _queried = world; _bodies = world.Query().With<SimTransform>().Build(); }
        bool features = world.IsComponentTypeRegistered<TerrainFeature>();
        foreach (var e in _bodies!)
        {
            if (features && world.HasComponent<TerrainFeature>(e)) continue;
            var p = world.GetComponentRO<SimTransform>(e).Position;
            float dx = p.X - spot.X, dy = p.Y - spot.Y;
            if (dx * dx + dy * dy < TakenM * TakenM) return true;
        }
        return false;
    }
}

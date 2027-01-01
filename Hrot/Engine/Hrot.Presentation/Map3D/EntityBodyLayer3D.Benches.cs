using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-13406</c> (docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §11, PB-11) — the benches: a seat plank and a back at every bench spot of the terrain, by THE seat rule
/// (<see cref="BenchSeats"/>), so a person sitting on a place is drawn on wood. The boxes are built once per terrain.
/// </summary>
public sealed partial class EntityBodyLayer3D
{
    /// <summary>The height a person sits at (m) — the IG's seat height too.</summary>
    public const float SeatHeightM = 0.45f;
    private const float PlankM = 0.06f, SeatDepthM = 0.4f, BackHeightM = 0.45f;
    private static readonly Color BenchWood = new(132, 92, 56, 255);

    private TerrainWorld? _benchTerrain;
    private Matrix4x4[] _benchBoxes = Array.Empty<Matrix4x4>();

    /// <summary>Benches drawn this frame.</summary>
    public int BenchesDrawn { get; private set; }
    /// <summary>People drawn sitting on a bench this frame, and the world height of the last one's hips.</summary>
    public int SittersDrawn { get; private set; }
    public float LastSitterHipZ { get; private set; }

    private void DrawBenches(EntityRepository world)
    {
        BenchesDrawn = 0;
        if (!world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
        if (!ReferenceEquals(terrain, _benchTerrain)) { _benchTerrain = terrain; _benchBoxes = BenchBoxes(world, terrain); }
        for (int i = 0; i < _benchBoxes.Length; i++)
            Submit(_cube, HrotToRaylib.ModelFromHrot(_benchBoxes[i]), BenchWood, BodySurface.PlainData);
        BenchesDrawn = _benchBoxes.Length / 2;
    }

    private static Matrix4x4[] BenchBoxes(EntityRepository world, TerrainWorld terrain)
    {
        var boxes = new List<Matrix4x4>();
        var query = Fdp.Toolkit.World.WorldQuery.Of(world);
        for (int i = 0; i < terrain.Pois.Count; i++)
        {
            var poi = terrain.Pois[i];
            int places = BenchSeats.Count(poi);
            if (places == 0) continue;
            var facing = Vector2.Normalize(poi.Facing!.Value);
            var at = Matrix4x4.CreateRotationZ(MathF.Atan2(facing.Y, facing.X))
                     * Matrix4x4.CreateTranslation(poi.At.X, poi.At.Y, query?.GroundHeightAt(poi.At.X, poi.At.Y) ?? 0f);
            float length = places * BenchSeats.SpacingM;
            boxes.Add(Matrix4x4.CreateScale(SeatDepthM, length, PlankM) * Matrix4x4.CreateTranslation(-0.05f, 0f, SeatHeightM - PlankM) * at);
            boxes.Add(Matrix4x4.CreateScale(PlankM, length, BackHeightM) * Matrix4x4.CreateTranslation(-0.28f, 0f, SeatHeightM + BackHeightM / 2f) * at);
        }
        return boxes.ToArray();
    }

    /// <summary>Is he a living person sitting on a bench (not riding, carried or down)?</summary>
    private static bool BenchSitter(EntityRepository world, Entity e, in FigureCarriage carriage)
        => carriage.Kind == CarriageKind.Free
           && Fdp.Toolkit.Combat.Gestures.Of(world, e) is Fdp.Toolkit.Combat.GestureKind.Sitting or Fdp.Toolkit.Combat.GestureKind.SittingTalking
           && !Fdp.Toolkit.Combat.CombatLife.IsDestroyed(world, e)
           && DrawnStanceOf(world, e) == StanceId.Standing;
}

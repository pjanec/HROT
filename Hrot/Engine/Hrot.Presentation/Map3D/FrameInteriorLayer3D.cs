using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-6571</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3e) — the INSIDE of a vehicle with a deck on the 3-D map: the floors, inner
/// walls and stairs its model does not draw (<see cref="FrameInteriorMeshes"/>) at the vehicle's transform, and its own doors as posed leaves
/// (<see cref="DoorLeaf3D"/>). The hull stays the vehicle's shape kit (<see cref="EntityBodyLayer3D"/>), so the inside is seen only through an opening.
/// Read from the view's <see cref="FramePoses"/> — the same poses, door states and frame damage the simulation's readers use.
/// <para>⚠ Hot path: no allocation in the steady state.</para>
/// </summary>
public sealed class FrameInteriorLayer3D : ISceneLayer, IDisposable
{
    private readonly Func<EntityRepository?> _world;
    private readonly Func<bool>? _visible;
    private readonly DoorSwing _swing = new();
    private readonly HashSet<Entity> _drawn = new();
    private EntityRepository? _seen;
    private TerrainWorld? _seenTerrain;
    private Mesh _cube;
    private bool _hasCube;

    public FrameInteriorLayer3D(Func<EntityRepository?> world, Func<bool>? visible = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _visible = visible;
        DrawInterior = static (mesh, model) => Raylib.DrawMesh(mesh, LitShader.Shared.Tinted(Color.White), model);
        DrawLeaf = DrawLeafOnGpu;
    }

    public string Name => "Vehicle interiors (3-D)";
    public int LayerBitIndex => -1;
    public bool Has3D => true;

    /// <summary>The interior meshes (shared per template, a damaged vehicle's own).</summary>
    public FrameInteriorMeshes Meshes { get; } = new();

    /// <summary>Interiors and door leaves drawn by the last frame (rails).</summary>
    public int InteriorsDrawn { get; private set; }
    public int LeavesDrawn { get; private set; }

    /// <summary>The two GPU draws (rails replace them: no window there).</summary>
    internal Action<Mesh, Matrix4x4> DrawInterior;
    internal Action<Color, Matrix4x4> DrawLeaf;

    public void Update(float dt) { }
    public void Draw(RenderContext ctx) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    public void Draw3D(RenderContext ctx)
    {
        InteriorsDrawn = LeavesDrawn = 0;
        if (_visible != null && !_visible()) return;
        if (_world() is not { } world || !world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
        if (!ReferenceEquals(world, _seen) || !ReferenceEquals(terrain, _seenTerrain))
        {
            Meshes.Clear(); _seen = world; _seenTerrain = terrain;   // another world's entity ids, another terrain's templates
        }
        var poses = Fdp.Toolkit.Terrain.FramePoses.Of(world, terrain.FrameAssets);
        double simTime = world.HasSingletonUnmanaged<GlobalTime>() ? world.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
        _drawn.Clear();
        for (int i = 0; i < poses.Count; i++)
        {
            ref readonly var pose = ref poses[i];
            _drawn.Add(pose.Entity);
            var body = Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position);
            if (Meshes.MeshFor(pose.Pieces, pose.Entity, pose.Doors?.Damage) is { Triangles: > 0 } mesh)
            {
                DrawInterior(mesh.Mesh, HrotToRaylib.ModelFromHrot(body));
                InteriorsDrawn++;
            }
            DrawDoors(pose, body, simTime);
        }
        Meshes.EndFrame(_drawn);
        _swing.EndFrame(_drawn);
    }

    /// <summary>The vehicle's own door leaves, each swung toward its state's angle (sim time, the world doors' <see cref="DoorSwing"/>).</summary>
    private void DrawDoors(in FramePose pose, in Matrix4x4 body, double simTime)
    {
        var local = pose.Pieces.Local;
        if (local.Doors.Count == 0) return;
        var leaves = local.DoorLeaves;
        Span<(Vector3 Centre, Quaternion Rotation, Vector3 Half)> boxes = stackalloc (Vector3, Quaternion, Vector3)[DoorLeaf3D.MaxBoxes];
        for (int d = 0; d < local.Doors.Count && d < leaves.Count; d++)
        {
            var state = pose.Doors is { } doors && d < doors.Count ? doors[d] : local.Doors[d].Initial;
            if (leaves[d].Footprint.Length < 4 || DoorLeaf3D.TargetAngle(state) is not { } target) continue;
            int count = DoorLeaf3D.Boxes(leaves[d], local.Doors[d].Kind, _swing.Angle(pose.Entity, target, simTime, d), boxes);   // ⭐ CE-13291 D-10
            for (int i = 0; i < count; i++)
            {
                var model = Matrix4x4.CreateScale(boxes[i].Half * 2f) * Matrix4x4.CreateFromQuaternion(boxes[i].Rotation) * Matrix4x4.CreateTranslation(boxes[i].Centre) * body;
                DrawLeaf(DoorLeaf3D.ColourOf(state), HrotToRaylib.ModelFromHrot(model));
                LeavesDrawn++;
            }
        }
    }

    private void DrawLeafOnGpu(Color colour, Matrix4x4 model)
    {
        if (!_hasCube) { _cube = Raylib.GenMeshCube(1f, 1f, 1f); _hasCube = true; }
        Raylib.DrawMesh(_cube, LitShader.Shared.Tinted(colour), model);
    }

    public void Dispose()
    {
        Meshes.Dispose();
        if (_hasCube) { Raylib.UnloadMesh(_cube); _hasCube = false; }
    }
}

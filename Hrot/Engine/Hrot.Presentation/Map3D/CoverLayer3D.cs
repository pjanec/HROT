using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Layers;
using Fdp.Toolkit.Vis3D;
using Hrot.ScenarioEditor.Gizmos;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-6522</c> (docs/DESIGN_Map_3D_Mode.md §6al.9) — the terrain's COVER DATABASE in the 3-D map (Tactical Map Layers ▸ Map ▸ Cover): every point of the
/// <see cref="TerrainCoverProvider"/> as a small marker (cover green, window firing positions blue, sized by stance) with its short tick toward the wall, as ONE
/// retained mesh, built on a worker (<see cref="BackgroundMeshBuild{TStreams}"/>) once per DATABASE and drawn with one call.
/// 📐 Why: as gizmos every point was re-sent every frame — a sphere rebuilt in immediate mode (≈ 1 150 vertices) plus a wire-sphere draw call each;
/// ≈ 46 000 points on city-battle took a 3-D frame from ≈ 240 ms to 1 100–11 000 ms (software GL, measured `2026-12-11`). <see cref="CoverPointsGizmo"/> now emits
/// the database in 2-D only; the points beside standing vehicles (live, a handful) stay gizmos in both views.
/// <para>⭐ "Has cover changed?" is the provider's IDENTITY: every committed static-obstacle bake — a breach, a crater, a moved obstacle, a fallen tree, a building
/// edit — builds a NEW immutable <see cref="TerrainCoverProvider"/> and publishes it (<c>TerrainResidency.CommitObstacles</c>); nothing edits one in place. So the
/// mesh follows every input without knowing any of them.</para>
/// <para>Shown while the Cover layer is on (the gizmo buffer's <c>IsLayerActive</c>); in a film pass only when the film's layers hold Cover — as the gizmo layer decides.</para>
/// </summary>
public sealed class CoverLayer3D : ISceneLayer, IDisposable   // the world: filmed (its film layers decide)
{
    /// <summary>The vertex streams of one mesh (Raylib space, un-indexed): the markers' triangles and the ticks' hair-thin triangles.</summary>
    public sealed record Streams(Vector3[] Fill, Color[] FillColours, Vector3[] Ticks, Color[] TickColours);

    private readonly Func<EntityRepository?> _world;
    private readonly DebugGizmoLayer? _gizmos;
    private readonly BackgroundMeshBuild<Streams> _build = new();

    private Mesh _fill, _ticks;
    private bool _hasFill, _hasTicks;
    private Material _material;
    private bool _hasMaterial;
    private IntPtr _window;

    public CoverLayer3D(Func<EntityRepository?> world, DebugGizmoLayer? gizmos)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _gizmos = gizmos;
    }

    public string Name => "Cover (3-D)";
    public int LayerBitIndex => _gizmos?.LayerBitIndex ?? -1;   // shown and hidden with the gizmo layer it stands in for
    public bool Has3D => true;

    /// <summary>Points in the uploaded mesh (a rail; 0 before the first build).</summary>
    public int Points { get; private set; }
    /// <summary>How many meshes were uploaded (a rail: once per cover database).</summary>
    public int MeshBuilds { get; private set; }
    /// <summary>The build's state (a rail).</summary>
    public MeshBuildState State => _build.State;

    public void Update(float dt) { }
    public void Draw(RenderContext ctx) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    public unsafe void Draw3D(RenderContext ctx)
    {
        if (ctx.DrawBuilder is not { } builder || !builder.IsLayerActive(DebugTraceLayers.Cover)) return;
        if (ctx.Film && (_gizmos == null || !_gizmos.FilmLayers.IsSet(DebugTraceLayers.Cover))) return;
        if (_world() is not { } repo || !repo.HasSingletonManaged<ICoverProvider>() || repo.GetSingletonManaged<ICoverProvider>() is not TerrainCoverProvider cover)
        {
            ReleaseMeshes(); _build.Reset(); return;
        }

        var window = (IntPtr)Raylib.GetWindowHandle();
        if (window != _window) { _window = window; _hasFill = _hasTicks = _hasMaterial = false; _build.Reset(); }   // a new GL context: the old meshes are gone with their window

        if (!_build.IsBuiltFor(cover)) _build.Request(cover, () => BuildStreams(cover.Points));   // ⭐ the identity: a new provider object = a new database
        _build.Pump(Upload);   // the previous mesh keeps drawing until the new one is uploaded
        if (!_hasFill && !_hasTicks) return;

        if (!_hasMaterial) { _material = Raylib.LoadMaterialDefault(); _hasMaterial = true; }   // raylib's own program: vertex colour, as DrawSphereEx drew the dots
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableBackfaceCulling();
        if (_hasFill) Raylib.DrawMesh(_fill, _material, Matrix4x4.Identity);
        if (_hasTicks)
        {
            Rlgl.EnableWireMode();
            Raylib.DrawMesh(_ticks, _material, Matrix4x4.Identity);
            Rlgl.DisableWireMode();
        }
        Rlgl.EnableBackfaceCulling();
    }

    private void Upload(Streams s)
    {
        ReleaseMeshes();
        _hasFill = UploadMesh(s.Fill, s.FillColours, out _fill);
        _hasTicks = UploadMesh(s.Ticks, s.TickColours, out _ticks);
        Points = s.Fill.Length / FillVerticesPerPoint;
        MeshBuilds++;
    }

    /// <summary>An octahedron: 8 triangles. ⭐ The dot is 0.3–0.7 m across: a UV sphere's 320 triangles drew no more than these 8 at any map distance.</summary>
    public const int FillVerticesPerPoint = 8 * 3;

    private static readonly Vector3[] Octa = { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1) };
    private static readonly int[] OctaFaces = { 0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4, 2, 0, 5, 1, 2, 5, 3, 1, 5, 0, 3, 5 };

    /// <summary>
    /// The mesh streams for <paramref name="points"/> — pure (a worker builds it; a rail reads it). Per point: an octahedron of <see cref="CoverPointsGizmo.RadiusOf"/> at the
    /// gizmo's spot (its Z + 0.05 m), in the gizmo's colour by kind; and the facing tick (<see cref="CoverPointsGizmo.FacingTick"/> m toward the wall) as a hair-thin
    /// triangle (A, B, B + ε) that wire mode rasterises as the A–B line (RoadNetworkLayer3D's technique).
    /// </summary>
    public static Streams BuildStreams(IReadOnlyList<CoverPoint> points)
    {
        int n = points.Count;
        var fill = new Vector3[n * FillVerticesPerPoint]; var fillC = new Color[fill.Length];
        var ticks = new Vector3[n * 3]; var tickC = new Color[ticks.Length];
        for (int i = 0; i < n; i++)
        {
            var p = points[i];
            var rgba = p.Kind == CoverKind.WindowFiring ? CoverPointsGizmo.WindowColor : CoverPointsGizmo.CoverColor;
            var colour = new Color(rgba.R, rgba.G, rgba.B, rgba.A);
            var at = new Vector3(p.PositionX, p.PositionY, p.PositionZ + 0.05f);
            float r = CoverPointsGizmo.RadiusOf(p.StanceHeight);
            int o = i * FillVerticesPerPoint;
            for (int k = 0; k < OctaFaces.Length; k++)
            {
                fill[o + k] = HrotToRaylib.Position(at + Octa[OctaFaces[k]] * r);
                fillC[o + k] = colour;
            }
            var a = HrotToRaylib.Position(at);
            var b = HrotToRaylib.Position(at + new Vector3(p.DirectionX, p.DirectionY, 0f) * CoverPointsGizmo.FacingTick);
            ticks[i * 3] = a; ticks[i * 3 + 1] = b; ticks[i * 3 + 2] = b + new Vector3(0f, 1e-4f, 0f);   // ⚠ GL discards a zero-area triangle even in wire mode
            tickC[i * 3] = tickC[i * 3 + 1] = tickC[i * 3 + 2] = colour;
        }
        return new Streams(fill, fillC, ticks, tickC);
    }

    private static bool UploadMesh(Vector3[] positions, Color[] colours, out Mesh uploaded)
    {
        uploaded = default;
        int tris = positions.Length / 3;
        if (tris == 0) return false;
        var mesh = new Mesh(positions.Length, tris);
        mesh.AllocVertices();
        mesh.AllocColors();
        positions.AsSpan().CopyTo(mesh.VerticesAs<Vector3>());
        colours.AsSpan().CopyTo(mesh.ColorsAs<Color>());
        Raylib.UploadMesh(ref mesh, false);
        uploaded = mesh;
        return true;
    }

    private void ReleaseMeshes()
    {
        if (_hasFill) Raylib.UnloadMesh(_fill);
        if (_hasTicks) Raylib.UnloadMesh(_ticks);
        _hasFill = _hasTicks = false;
        Points = 0;
    }

    public void Dispose() => ReleaseMeshes();
}

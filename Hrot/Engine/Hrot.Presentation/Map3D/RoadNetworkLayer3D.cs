using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Road;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Layers;
using Fdp.Toolkit.Vis3D;
using Hrot.ScenarioEditor.Gizmos;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-11095</c> (docs/DESIGN_Map_3D_Mode.md §6al.8) — the terrain's ROAD NETWORK in the 3-D map (Tactical Map Layers ▸ Map ▸ Roads): the grey band at its full
/// lane width and the yellow centre line that <see cref="RoadNetworkGizmo"/> draws, as two RETAINED meshes built once per (net, terrain) from the gizmo's own cache
/// (<see cref="RoadPolylineCache"/>: the same curve samples on the same ground) and drawn with one call each.
/// 📐 Why: as gizmos the 3-D map received the WHOLE net every frame (the view filter's <c>Overlaps</c> is true in 3-D), every ribbon triangle re-sent in immediate mode
/// twice — 77 of 93 ms a frame on Štěchovice (measured `2026-12-11`). The gizmo now emits them in 2-D only; the 2-D map is unchanged.
/// <para>The picture is the gizmo's: the band from <see cref="GizmoRenderer3D.RibbonCorners"/> at the width the primitive stores
/// (<see cref="GizmoRenderer3D.StoredWorldWidth"/>), unlit through the flat program biased toward the eye with depth writes off (<see cref="RaylibGizmoSink3D.Flush"/>'s fills);
/// the centre line as one-pixel GL lines — hair-thin triangles in wire mode, the wire sphere's technique. A band narrower than
/// <see cref="GizmoRenderer3D.RibbonFromMetres"/> is a line in the road colour, as the gizmo renderer draws it.</para>
/// <para>Shown while the Roads layer is on (the gizmo buffer's own <c>IsLayerActive</c>, the row the user toggles); in a film pass only when the film's layers hold Roads
/// (<see cref="DebugGizmoLayer.FilmLayers"/>, as the gizmo layer decides). Drawn just before the gizmo layer, in its place in the 3-D order. The mesh build reads the
/// cache on the frame thread when the net or the terrain is replaced — the height lookups the gizmo already did there (CE-11046); a steady frame is two draws, 0 B.</para>
/// </summary>
public sealed class RoadNetworkLayer3D : ISceneLayer, IDisposable   // the world: filmed (its film layers decide)
{
    private readonly Func<EntityRepository?> _world;
    private readonly DebugGizmoLayer? _gizmos;
    private readonly RoadPolylineCache _cache = new();

    private Mesh _band, _lines;
    private bool _hasBand, _hasLines;
    private Material _bandMaterial, _lineMaterial;
    private bool _hasMaterials;
    private IntPtr _window;          // the GL context the meshes live in
    private int _builtFrom = -1;     // the cache's Rebuilds the meshes were built from

    public RoadNetworkLayer3D(Func<EntityRepository?> world, DebugGizmoLayer? gizmos)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _gizmos = gizmos;
    }

    public string Name => "Roads (3-D)";
    public int LayerBitIndex => _gizmos?.LayerBitIndex ?? -1;   // shown and hidden with the gizmo layer it stands in for
    public bool Has3D => true;

    /// <summary>Triangles in the band mesh / segments in the line mesh (a rail; 0 before the first 3-D frame with roads).</summary>
    public int BandTriangles { get; private set; }
    /// <inheritdoc cref="BandTriangles"/>
    public int LineSegments { get; private set; }
    /// <summary>How many times the meshes were built (a rail: once per net or terrain).</summary>
    public int MeshBuilds { get; private set; }

    public void Update(float dt) { }
    public void Draw(RenderContext ctx) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    public unsafe void Draw3D(RenderContext ctx)
    {
        if (ctx.DrawBuilder is not { } builder || !builder.IsLayerActive(DebugTraceLayers.Roads)) return;
        if (ctx.Film && (_gizmos == null || !_gizmos.FilmLayers.IsSet(DebugTraceLayers.Roads))) return;
        if (_world() is not { } repo || !repo.HasSingleton<ZoneEnvironmentData>()) { ReleaseMeshes(); return; }
        var network = repo.GetSingleton<ZoneEnvironmentData>().RoadNetwork;
        var terrain = repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
        if (!_cache.Refresh(in network, terrain) || _cache.SegmentCount == 0) { ReleaseMeshes(); return; }

        var window = (IntPtr)Raylib.GetWindowHandle();
        if (window != _window) { _window = window; _hasBand = _hasLines = _hasMaterials = false; _builtFrom = -1; }   // a new GL context: the old meshes are gone with their window
        if (_builtFrom != _cache.Rebuilds) Rebuild();
        if (!_hasBand && !_hasLines) return;

        EnsureMaterials();
        var lit = LitShader.Shared;
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableBackfaceCulling();   // both windings, as the gizmo fills draw: a band seen from below still shows
        if (_hasBand)
        {
            if (lit.FlatIsValid) lit.SetFlatDepthBias(MapCamera3D.GroundBiasNdc);   // CE-1196 — over the ground it lies on, at every distance
            Rlgl.DisableDepthMask();
            Raylib.DrawMesh(_band, _bandMaterial, Matrix4x4.Identity);
            Rlgl.EnableDepthMask();
        }
        if (_hasLines)
        {
            Rlgl.EnableWireMode();
            Raylib.DrawMesh(_lines, _lineMaterial, Matrix4x4.Identity);
            Rlgl.DisableWireMode();
        }
        Rlgl.EnableBackfaceCulling();
    }

    private void Rebuild()
    {
        ReleaseMeshes();
        BuildStreams(_cache, out var bandPos, out var bandCol, out var linePos, out var lineCol);
        _hasBand = Upload(bandPos, bandCol, out _band);
        _hasLines = Upload(linePos, lineCol, out _lines);
        BandTriangles = bandPos.Length / 3;
        LineSegments = linePos.Length / 3;
        _builtFrom = _cache.Rebuilds;
        MeshBuilds++;
    }

    /// <summary>
    /// The two meshes' un-indexed vertex streams in Raylib space — pure, a rail compares it with the gizmo path. The band: two triangles per curve piece
    /// (<see cref="GizmoRenderer3D.RibbonCorners"/>, (al, ar, br) and (al, br, bl)) in <see cref="RoadNetworkGizmo.RoadColor"/>. The lines: per segment
    /// A–B a hair-thin triangle (A, B, B + ε) — in wire mode it rasterises as the A–B line; the centre line in <see cref="RoadNetworkGizmo.CentreColor"/>, and
    /// a band too narrow for a ribbon in the road colour.
    /// </summary>
    public static void BuildStreams(RoadPolylineCache cache, out Vector3[] bandPositions, out Color[] bandColours, out Vector3[] linePositions, out Color[] lineColours)
    {
        var road = ToColour(RoadNetworkGizmo.RoadColor);
        var centre = ToColour(RoadNetworkGizmo.CentreColor);
        var bp = new List<Vector3>(); var bc = new List<Color>();
        var lp = new List<Vector3>(); var lc = new List<Color>();
        for (int s = 0; s < cache.SegmentCount; s++)
        {
            var pts = cache.SamplesOf(s);
            float width = GizmoRenderer3D.StoredWorldWidth(cache.WidthOf(s));
            bool ribbon = width >= GizmoRenderer3D.RibbonFromMetres;
            for (int k = 1; k < pts.Length; k++)
            {
                var a = pts[k - 1]; var b = pts[k];
                if (ribbon)
                {
                    if (GizmoRenderer3D.RibbonCorners(a, b, width, out var al, out var ar, out var bl, out var br))
                    {
                        AddTriangle(bp, bc, al, ar, br, road);
                        AddTriangle(bp, bc, al, br, bl, road);
                    }
                }
                else AddLine(lp, lc, a, b, road);
                AddLine(lp, lc, a, b, centre);
            }
        }
        bandPositions = bp.ToArray(); bandColours = bc.ToArray();
        linePositions = lp.ToArray(); lineColours = lc.ToArray();
    }

    private static Color ToColour(Rgba32 c) => new(c.R, c.G, c.B, c.A);

    private static void AddTriangle(List<Vector3> p, List<Color> c, Vector3 a, Vector3 b, Vector3 d, Color colour)
    {
        p.Add(HrotToRaylib.Position(a)); p.Add(HrotToRaylib.Position(b)); p.Add(HrotToRaylib.Position(d));
        c.Add(colour); c.Add(colour); c.Add(colour);
    }

    /// <summary>A–B as (A, B, B + ε) — ⚠ GL discards a ZERO-area triangle before rasterising, even in wireframe (measured for the wire sphere, RaylibGizmoSink3D).</summary>
    private static void AddLine(List<Vector3> p, List<Color> c, Vector3 aHrot, Vector3 bHrot, Color colour)
    {
        var a = HrotToRaylib.Position(aHrot); var b = HrotToRaylib.Position(bHrot);
        var d = b - a;
        var side = Vector3.Cross(d, MathF.Abs(d.Y) < 0.9f * d.Length() ? Vector3.UnitY : Vector3.UnitX);
        side = side.LengthSquared() > 0f ? Vector3.Normalize(side) * 1e-4f : new Vector3(1e-4f, 0f, 0f);
        p.Add(a); p.Add(b); p.Add(b + side);
        c.Add(colour); c.Add(colour); c.Add(colour);
    }

    private static bool Upload(Vector3[] positions, Color[] colours, out Mesh uploaded)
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

    private void EnsureMaterials()
    {
        if (_hasMaterials) return;
        _bandMaterial = Raylib.LoadMaterialDefault();
        var lit = LitShader.Shared;
        if (lit.FlatIsValid) _bandMaterial.Shader = lit.Flat;   // the gizmo fills' program: vertex colour, unlit, biased toward the eye
        _lineMaterial = Raylib.LoadMaterialDefault();   // raylib's own program: vertex colour, as the gizmo lines draw
        _hasMaterials = true;
    }

    private void ReleaseMeshes()
    {
        if (_hasBand) Raylib.UnloadMesh(_band);
        if (_hasLines) Raylib.UnloadMesh(_lines);
        _hasBand = _hasLines = false;
        BandTriangles = LineSegments = 0;
        _builtFrom = -1;
    }

    public void Dispose() => ReleaseMeshes();
}

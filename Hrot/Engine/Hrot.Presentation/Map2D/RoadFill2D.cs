using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Hrot.Traffic;
using Hrot.UI.Common.Roads;
using Raylib_cs;
using Sim.Scene;

namespace Hrot.UI.Common.Map2D;

/// <summary>
/// ⭐⭐ <c>CE-6515</c> S-2 (docs/DESIGN_Map2D_Relief_Background.md RB-7, RB-8, RB-9) — <b>the 2-D map's roads at their REAL width</b>, from the same road scene the 3-D map draws
/// (<see cref="TrafficNetCache.Roads"/>, geometry through the shared <see cref="RoadMeshBuild"/>): three uploaded meshes per net instance, three draw calls, whatever the net's size —
/// the CASING (the outline of the asphalt + junction surface: edges used by one triangle, a screen-constant 1.5–2 px line made in the vertex shader), the FILL (asphalt, sidewalks and
/// junction fills in one cream, so the intersections join), the MARKINGS (lane paint and crosswalks, from <see cref="MarkingsMinZoom"/>). Drawn from <see cref="RoadFillMinZoom"/>
/// (a 6 m road is 3 px wide); below it the symbol (<c>TrafficRoadGizmo</c>) draws, and above it the symbol's centrelines stop.
/// <para>Registered after the relief and before the plan (RB-9: ground → roads → woods, water and buildings), gated by the existing Traffic switch. The geometry is built on a worker
/// (<see cref="BackgroundMeshBuild{TStreams}"/>) and uploaded on the frame thread; the picture goes through the shared <see cref="FrameCache{TKey}"/>, so a still camera is one blit.
/// 2-D only (<see cref="Has3D"/> false: the 3-D map draws <c>TrafficLayer3D</c>). ⛔ Never through the gizmo buffer; ⛔ never a call per triangle.</para>
/// </summary>
public sealed class RoadFill2D : ISceneLayer, IDisposable
{
    /// <summary>Screen px per metre from which the fills draw (0.4 = 2.5 m/px = <see cref="TrafficRoadGizmo.RoadFillMaxMetresPerPixel"/> — the ONE constant; the mockup's middle panel is at 2.4 m/px).</summary>
    public const float RoadFillMinZoom = 1f / TrafficRoadGizmo.RoadFillMaxMetresPerPixel;
    /// <summary>Screen px per metre from which lane markings and crosswalks draw.</summary>
    public const float MarkingsMinZoom = 1f;

    /// <summary>The zoom from which THIS layer draws (default <see cref="RoadFillMinZoom"/>; a rail lowers it to compare with a mockup panel drawn at 2.4 m/px).</summary>
    public float MinZoom { get; set; } = RoadFillMinZoom;

    /// <summary>The casing outline's VISIBLE width on screen (pixels, beside the fill): 1 px far out (below 1 px/m: the mockup's 1.6 m is under a pixel there), 1.5 px, 2 px from 2 px/m.</summary>
    public static float CasingPx(float zoom) => 1f;   // ⭐ CE-6515 — one thin line at every zoom, as the mockup (user: its look is the target)

    public static readonly Color Casing = new(70, 60, 50, 255);
    public static readonly Color Fill = new(236, 226, 196, 255);
    public static readonly Color Marking = new(255, 255, 255, 230);
    /// <summary>The meshes' depth: inside the 2-D projection's clip range (as the plan's fills).</summary>
    private const float MeshZ = -0.5f;

    private readonly Func<EntityRepository?> _world;
    private readonly Func<bool> _visible;
    private readonly Func<MapCamera?> _camera;
    private readonly BackgroundMeshBuild<Streams> _build = new();
    private readonly FrameCache<CacheKey> _cache = new();
    private readonly Action<RenderContext, MapCamera> _drawMeshes;
    private readonly Action<Streams> _upload;
    private TrafficNetCache? _requested;

    private sealed record Streams(Vector3[] Casing, Vector2[] CasingOffsets, Vector3[] Fill, Color[] FillColors, Vector3[] Marks, Color[] MarkColors, int CasingEdges);

    private nint _glWindow;
    private Mesh _casingMesh, _fillMesh, _markMesh;
    private bool _hasCasing, _hasFill, _hasMarks;
    private Shader _casingShader;
    private bool _hasShader, _shaderFailed;
    private int _locHalfWidth, _locColour;
    private Material _casingMaterial, _material;
    private bool _hasMaterials;
    private int _tier;
    private float _zoom;

    public RoadFill2D(Func<EntityRepository?> world, Func<bool> visible, Func<MapCamera?>? camera = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _visible = visible ?? throw new ArgumentNullException(nameof(visible));
        _camera = camera ?? (() => null);
        _drawMeshes = (c, cam) => DrawMeshes();
        _upload = UploadStreams;   // made once: a method group converted per frame allocates
    }

    public string Name => "Roads (2-D)";
    public int LayerBitIndex => -1;
    public void Update(float dt) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    /// <summary>Draw through the cache (the rail turns it off to compare the two pictures).</summary>
    public bool UseCache { get; set; } = true;

    /// <summary>How many times the roads were rendered into the cache (a still view: once).</summary>
    public int CacheRenders => _cache.Renders;
    /// <summary>The mesh draw calls of the last render (casing, fill, markings: ≤ 3).</summary>
    public int MeshDraws { get; private set; }
    /// <summary>Triangles in the uploaded fill mesh, the casing's boundary edges, the marking triangles (telemetry; a rail).</summary>
    public int FillTriangles { get; private set; }
    public int CasingEdges { get; private set; }
    public int MarkingTriangles { get; private set; }
    /// <summary>How many nets were uploaded (once per net instance).</summary>
    public int Uploads { get; private set; }
    /// <summary>Why the worker's build failed, or null (a rail reads it).</summary>
    public string? BuildFailure => _build.Failure;
    /// <summary>False when the casing program did not compile (the layer then draws no casing).</summary>
    public bool ShaderWorks => _hasShader && !_shaderFailed;

    public unsafe void Draw(RenderContext ctx)
    {
        if (!_visible()) return;
        var camera = _camera();
        float zoom = camera?.Zoom ?? 0f;
        if (zoom < MinZoom) return;                      // far out the symbol draws (RB-8)
        var repo = _world();
        var net = repo != null ? TrafficNetCache.Of(repo) : null;
        if (net == null) { if (_requested != null) { Release(); _build.Reset(); _requested = null; } return; }
        if (!ReferenceEquals(net, _requested)) { _requested = net; RequestBuild(net); }
        if (!Raylib.IsWindowReady()) return;
        nint window = (nint)Raylib.GetWindowHandle();
        bool newWindow = window != _glWindow;
        if (newWindow) { _hasShader = false; _hasMaterials = false; _hasCasing = _hasFill = _hasMarks = false; _glWindow = window; _shaderFailed = false; }   // a closed window's objects died with it
        _build.Pump(_upload);
        if (newWindow && _lastStreams != null) UploadStreams(_lastStreams);   // the same geometry onto the new context
        if (!_hasFill && !_hasCasing && !_hasMarks) return;      // still building
        if (!EnsureShader()) return;
        _tier = zoom >= MarkingsMinZoom ? 2 : 1; _zoom = zoom;

        if (UseCache && !ctx.Film && camera != null
            && _cache.Draw(ctx, camera, new CacheKey(camera.Offset, camera.Target, camera.Zoom, ctx.TargetSize, net, _tier, _glWindow), _drawMeshes))
            return;
        DrawMeshes();
    }

    private readonly record struct CacheKey(Vector2 Offset, Vector2 Target, float Zoom, Vector2 TargetSize, TrafficNetCache Net, int Tier, nint Window);

    private Streams? _lastStreams;

    private void RequestBuild(TrafficNetCache net)
    {
        _lastStreams = null;
        _build.Request(net, () =>
        {
            var roads = net.Roads;
            RoadMeshBuild.Unindexed(roads, k => RoadMeshBuild.IsSurface(k), m => (Fill, MeshZ), out var fill, out var fillColors);
            RoadMeshBuild.Unindexed(roads, k => RoadMeshBuild.IsPaint(k), m => (Marking, MeshZ), out var marks, out var markColors);
            for (int i = 0; i < fill.Length; i++) fill[i].Z = MeshZ;      // flat: the scene's own heights would leave the 2-D projection's clip range
            for (int i = 0; i < marks.Length; i++) marks[i].Z = MeshZ;
            var edges = RoadMeshBuild.BoundaryEdges(roads);
            // a quad per edge, six vertices: each corner displaced along ±normal (± the edge direction, a square cap) by the shader, a screen-constant half width
            var pos = new Vector3[edges.Length * 6];
            var off = new Vector2[edges.Length * 6];
            for (int e = 0; e < edges.Length; e++)
            {
                var (a, b) = edges[e];
                var d = b - a; float len = d.Length();
                d = len > 1e-6f ? d / len : Vector2.UnitX;
                var n = new Vector2(-d.Y, d.X);
                Vector2 an = -d + n, am = -d - n, bn = d + n, bm = d - n;   // corners' displacement directions
                int o = e * 6;
                pos[o + 0] = new Vector3(a, MeshZ); off[o + 0] = an;
                pos[o + 1] = new Vector3(a, MeshZ); off[o + 1] = am;
                pos[o + 2] = new Vector3(b, MeshZ); off[o + 2] = bn;
                pos[o + 3] = new Vector3(a, MeshZ); off[o + 3] = am;
                pos[o + 4] = new Vector3(b, MeshZ); off[o + 4] = bm;
                pos[o + 5] = new Vector3(b, MeshZ); off[o + 5] = bn;
            }
            return new Streams(pos, off, fill, fillColors, marks, markColors, edges.Length);
        });
    }

    /// <summary>FRAME THREAD (the pump's callback, and a new window's re-upload): the finished streams onto the GPU, replacing the previous meshes.</summary>
    private void UploadStreams(Streams s)
    {
        _lastStreams = s;
        ReleaseMeshes();
        _hasCasing = UploadMesh(s.Casing, s.CasingOffsets, null, out _casingMesh);
        _hasFill = UploadMesh(s.Fill, null, s.FillColors, out _fillMesh);
        _hasMarks = UploadMesh(s.Marks, null, s.MarkColors, out _markMesh);
        FillTriangles = s.Fill.Length / 3; CasingEdges = s.CasingEdges; MarkingTriangles = s.Marks.Length / 3;
        Uploads++;
    }

    private static bool UploadMesh(Vector3[] positions, Vector2[]? texcoords, Color[]? colors, out Mesh uploaded)
    {
        uploaded = default;
        int tris = positions.Length / 3;
        if (tris == 0) return false;
        var mesh = new Mesh(positions.Length, tris);
        mesh.AllocVertices();
        positions.AsSpan().CopyTo(mesh.VerticesAs<Vector3>());
        if (texcoords != null) { mesh.AllocTexCoords(); texcoords.AsSpan().CopyTo(mesh.TexCoordsAs<Vector2>()); }
        if (colors != null) { mesh.AllocColors(); colors.AsSpan().CopyTo(mesh.ColorsAs<Color>()); }
        Raylib.UploadMesh(ref mesh, false);
        uploaded = mesh;
        return true;
    }

    private unsafe bool EnsureShader()
    {
        if (!_hasShader)
        {
            _casingShader = Raylib.LoadShaderFromMemory(Vertex, Fragment);
            _hasShader = true;
            _shaderFailed = _casingShader.Id == 0 || _casingShader.Id == Rlgl.GetShaderIdDefault();
            if (_shaderFailed) Console.Error.WriteLine("[RoadFill2D] the casing program did not compile — the 2-D roads draw no casing");
            else { _locHalfWidth = Raylib.GetShaderLocation(_casingShader, "halfWidth"); _locColour = Raylib.GetShaderLocation(_casingShader, "casing"); }
        }
        if (!_hasMaterials)
        {
            _material = Raylib.LoadMaterialDefault();
            _casingMaterial = Raylib.LoadMaterialDefault();
            if (!_shaderFailed) _casingMaterial.Shader = _casingShader;
            _hasMaterials = true;
        }
        return true;
    }

    /// <summary>The three draws, in the painter's order: casing → fills → markings (RB-9).</summary>
    private unsafe void DrawMeshes()
    {
        MeshDraws = 0;
        Rlgl.DrawRenderBatchActive();
        Rlgl.DisableBackfaceCulling();
        if (_hasCasing && !_shaderFailed)
        {
            float half = CasingPx(_zoom) / _zoom;                         // metres: a screen-constant line, centred on the edge: its OUTER half (CasingPx wide) shows, the inner half is under the fill
            Vector4 colour = new(Casing.R / 255f, Casing.G / 255f, Casing.B / 255f, 1f);
            Raylib.SetShaderValue(_casingShader, _locHalfWidth, &half, ShaderUniformDataType.Float);
            Raylib.SetShaderValue(_casingShader, _locColour, &colour, ShaderUniformDataType.Vec4);
            Raylib.DrawMesh(_casingMesh, _casingMaterial, Matrix4x4.Identity); MeshDraws++;
        }
        if (_hasFill) { Raylib.DrawMesh(_fillMesh, _material, Matrix4x4.Identity); MeshDraws++; }
        if (_tier >= 2 && _hasMarks) { Raylib.DrawMesh(_markMesh, _material, Matrix4x4.Identity); MeshDraws++; }
    }

    private void ReleaseMeshes()
    {
        if (_hasCasing) Raylib.UnloadMesh(_casingMesh);
        if (_hasFill) Raylib.UnloadMesh(_fillMesh);
        if (_hasMarks) Raylib.UnloadMesh(_markMesh);
        _hasCasing = _hasFill = _hasMarks = false;
    }

    private void Release() { ReleaseMeshes(); FillTriangles = CasingEdges = MarkingTriangles = 0; }

    public unsafe void Dispose()
    {
        _cache.Dispose();
        if (Raylib.IsWindowReady() && (nint)Raylib.GetWindowHandle() == _glWindow)
        {
            Release();
            if (_hasMaterials) { Raylib.UnloadMaterial(_material); _hasMaterials = false; }
            if (_hasShader && !_shaderFailed) Raylib.UnloadShader(_casingShader);
        }
        _hasShader = false;
    }

    private const string Vertex = @"#version 330
in vec3 vertexPosition;
in vec2 vertexTexCoord;
uniform mat4 mvp;
uniform float halfWidth;
void main()
{
    gl_Position = mvp * vec4(vertexPosition.xy + vertexTexCoord * halfWidth, vertexPosition.z, 1.0);
}";

    private const string Fragment = @"#version 330
uniform vec4 casing;
out vec4 finalColor;
void main() { finalColor = casing; }";
}

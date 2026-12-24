using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map2D;

/// <summary>
/// ⭐⭐ <c>CE-6515</c> S-1 (docs/DESIGN_Map2D_Relief_Background.md §3–§5, RB-1…RB-4, RB-9…RB-12) — <b>the 2-D map's relief background</b>: the ground's shading and contour
/// lines, drawn by ONE fragment shader over ONE quad covering the terrain's rectangle. The heights are an R32 texture uploaded once per <see cref="TerrainHeightGrid"/>
/// INSTANCE (<see cref="ReliefSource"/>); the shader reads the 4 × 4 posts around each pixel, takes the bicubic (Catmull-Rom) height and its exact gradient, shades by a
/// north-west light (<see cref="ReliefStyle"/>) and lays brown contour lines ≈ 1 px wide wherever <c>fract(z / interval)</c> crosses (every 5th an index line, 1.6×),
/// the interval chosen by the zoom (<see cref="ReliefStyle.IntervalFor"/>). A terrain with no grid draws the sand tint only (RB-10).
/// <para>Drawn to the FRAME (never into <see cref="TerrainLayer2D"/>'s cache), registered by <c>MapInteractionPack</c> BEFORE it, so the plan's woods, water and
/// buildings sit on the ground (RB-9). Two switches: <see cref="DebugTraceLayers.Relief"/> (everything) and <see cref="DebugTraceLayers.Contours"/> (the lines; off leaves the
/// shading). 2-D only (<see cref="Has3D"/> false — the 3-D map draws its own ground).</para>
/// <para>⛔ Hot path (CLAUDE.md, RB-12): the frame sets cached uniform locations and draws one quad — 0 B steady; allocation only per grid instance.</para>
/// </summary>
public sealed class ReliefLayer2D : ISceneLayer, IDisposable
{
    private readonly Func<EntityRepository?> _world;
    private readonly Func<bool> _relief, _contours;
    private readonly Func<MapCamera?> _camera;

    private object? _groundBuilt;
    private TerrainWorld? _terrainBuilt;
    private bool _built;
    // ⭐ CE-5103 (§12) — one entry per relief PART, in draw order (a one-grid terrain: one)
    private ReliefPart[] _parts = Array.Empty<ReliefPart>();
    private ReliefSource[] _sources = { ReliefSource.Flat };
    private Texture2D[] _textures = Array.Empty<Texture2D>();
    private bool[] _hasTextures = Array.Empty<bool>();
    private ReliefSource _source => _sources[0];

    // GL objects (die with their window — as TerrainLayer2D's cache)
    private nint _glWindow;
    private Shader _shader;
    private bool _hasShader, _shaderFailed;
    private readonly FrameCache<CacheKey> _cache = new();
    private readonly Action<RenderContext, MapCamera> _drawQuad;
    private readonly BackgroundMeshBuild<LabelSets> _labelBuild = new();
    private readonly Action<LabelSets> _takeLabels;
    private ContourLabel[][] _labels = Array.Empty<ContourLabel[]>();
    private object? _labelsFor;
    private Vector2 _viewSize;

    /// <summary>The three tiers' labels, built on a worker per grid instance.</summary>
    private sealed record LabelSets(ContourLabel[][] Tiers);
    private Vector2 _rectMin, _rectMax;
    private float _interval;
    private bool _lines;
    private int _locTap, _locSs;
    private float _ss = 1f;
    private float _zoomNow = 1f;
    private int _locHeights, _locOrigin, _locCell, _locSize, _locInterval, _locContours, _locFlat;

    /// <param name="world">The world whose <see cref="TerrainWorld"/> singleton's ground is drawn.</param>
    /// <param name="relief">The "Relief" row — the map buffer's <see cref="DebugTraceLayers.Relief"/> bit.</param>
    /// <param name="contours">The "Contours" row — the buffer's <see cref="DebugTraceLayers.Contours"/> bit.</param>
    /// <param name="camera">The map camera (its zoom picks the contour interval); null ⇒ the nearest tier.</param>
    public ReliefLayer2D(Func<EntityRepository?> world, Func<bool> relief, Func<bool> contours, Func<MapCamera?>? camera = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _relief = relief ?? throw new ArgumentNullException(nameof(relief));
        _contours = contours ?? throw new ArgumentNullException(nameof(contours));
        _camera = camera ?? (() => null);
        _drawQuad = (c, cam) => { _ss = _cache.Factor; DrawQuadAndLabels(c, cam); _ss = 1f; };   // the factor THIS cache chose (FrameCache.FactorFor: capped by its memory budget)
        _takeLabels = sets => { _labels = sets.Tiers; LabelsVersion++; };
    }

    public string Name => "Relief (2-D)";
    /// <summary>Always drawn by the canvas; the layer gates itself by the two map-buffer bits.</summary>
    public int LayerBitIndex => -1;
    public void Update(float dt) { }
    public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
    public Entity? PickEntity(Vector2 worldPos) => null;

    /// <summary>How many times a grid was packed (once per grid instance).</summary>
    public int Builds { get; private set; }
    /// <summary>How many times the height texture was uploaded to the GPU (a rail: a new grid instance uploads, the same one does not).</summary>
    public int Uploads { get; private set; }
    /// <summary>The contour interval (m) of the last frame drawn; 0 before one, or when the contours were off.</summary>
    public float LastInterval { get; private set; }
    /// <summary>How many times the quad was drawn (into the cache, or straight to the frame).</summary>
    public int Draws { get; private set; }
    /// <summary>The source last built (a rail's read).</summary>
    public ReliefSource Source => _source;
    /// <summary>False when the program did not compile on this machine (the layer then draws nothing).</summary>
    public bool ShaderWorks => _hasShader && !_shaderFailed;

    public unsafe void Draw(RenderContext ctx)
    {
        if (!_relief()) return;
        var repo = _world();
        var terrain = repo != null && repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
        if (terrain == null) return;
        var (min, max, valid) = terrain.GroundRect;
        if (!valid) return;
        if (!Raylib.IsWindowReady()) return;
        nint window = (nint)Raylib.GetWindowHandle();
        if (window != _glWindow) { _hasShader = false; Array.Clear(_hasTextures); _shaderFailed = false; _glWindow = window; }   // a closed window's objects died with it
        // ⭐ CE-5103 (§12) — rebuilt once per GROUND (TerrainWorld.GroundKey: a one-grid terrain's grid instance, or its inset list), never per frame
        var ground = terrain.GroundKey;
        if (!_built || !ReferenceEquals(ground, _groundBuilt) || (ground == null && !ReferenceEquals(terrain, _terrainBuilt))) RebuildParts(terrain, ground);
        if (!ReferenceEquals(_labelsFor, _sources))
        {
            _labelsFor = _sources; _labels = Array.Empty<ContourLabel[]>(); var srcs = _sources; var parts = _parts;
            _labelBuild.Request(srcs, () => { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); var sets = new LabelSets(TraceParts(parts, srcs)); LabelBuildMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; return sets; });
        }
        _labelBuild.Pump(_takeLabels);
        if (!EnsureShader()) return;
        for (int i = 0; i < _sources.Length; i++) if (!_sources[i].IsFlat && !_hasTextures[i]) UploadTexture(i);

        var camera = _camera();
        float zoom = camera?.Zoom ?? ReliefStyle.MidBelowZoom;
        _zoomNow = MathF.Max(zoom, 1e-3f);
        _lines = _contours() && AnyRelief();
        _interval = ReliefStyle.IntervalFor(zoom);
        LastInterval = _lines ? _interval : 0f;
        _rectMin = min; _rectMax = max; _viewSize = ctx.TargetSize;

        // ⭐ CE-6515 follow-up A (the CE-4559 cache, shared): the relief is rendered into a screen-size texture only when what it depends on changed — the camera, the target, the
        //   terrain and its grid instance, the two switches (the interval follows the zoom) — else one quad. A film's pass draws into its own target, directly.
        if (UseCache && !ctx.Film && camera != null
            && _cache.Draw(ctx, camera, new CacheKey(camera.Offset, camera.Target, camera.Zoom, ctx.TargetSize, terrain, _groundBuilt, _lines, _source.IsFlat, _glWindow, DrawLabels ? LabelsVersion : -1), _drawQuad))
            return;
        DrawQuadAndLabels(ctx, camera);
    }

    /// <summary>⭐ <c>CE-5103</c> (§12) — the parts of a new ground (<see cref="ReliefParts.Of"/>): a source per part, the old textures released. Allocates — once per ground.</summary>
    private void RebuildParts(TerrainWorld terrain, object? ground)
    {
        ReleaseTextures();
        _parts = ReliefParts.Of(terrain);
        _sources = new ReliefSource[_parts.Length];
        for (int i = 0; i < _parts.Length; i++) _sources[i] = ReliefSource.From(_parts[i].Grid);
        _textures = new Texture2D[_parts.Length];
        _hasTextures = new bool[_parts.Length];
        _groundBuilt = ground; _terrainBuilt = terrain; _built = true; Builds++;
    }

    /// <summary>⭐ <c>CE-5103</c> — the three tiers' labels of every part, a part's dropped where a later part is drawn over it (worker thread; allocates).</summary>
    private static ContourLabel[][] TraceParts(ReliefPart[] parts, ReliefSource[] sources)
    {
        if (sources.Length == 1) return sources[0].IsFlat ? Array.Empty<ContourLabel[]>() : ContourLabels.TraceTiers(sources[0]);
        var tiers = new System.Collections.Generic.List<ContourLabel>[0];
        for (int p = 0; p < sources.Length; p++)
        {
            if (sources[p].IsFlat) continue;
            var t = ContourLabels.TraceTiers(sources[p]);
            if (tiers.Length < t.Length) { var grown = new System.Collections.Generic.List<ContourLabel>[t.Length]; Array.Copy(tiers, grown, tiers.Length); for (int k = tiers.Length; k < t.Length; k++) grown[k] = new(); tiers = grown; }
            for (int k = 0; k < t.Length; k++)
                foreach (var l in t[k]) if (ReliefParts.LabelVisible(parts, p, l.Position)) tiers[k].Add(l);
        }
        var result = new ContourLabel[tiers.Length][];
        for (int k = 0; k < tiers.Length; k++) result[k] = tiers[k].ToArray();
        return result;
    }

    private readonly record struct CacheKey(Vector2 Offset, Vector2 Target, float Zoom, Vector2 TargetSize, TerrainWorld Terrain, object? Ground, bool Lines, bool Flat, nint Window, int Labels);

    /// <summary>Draw through the cache (the rail turns it off to compare the two pictures).</summary>
    public bool UseCache { get; set; } = true;

    /// <summary>How many times the relief was rendered into its cache (a still view: once).</summary>
    public int CacheRenders => _cache.Renders;

    /// <summary>How many times the label sets were taken from the worker (a rail: once per grid instance).</summary>
    public int LabelsVersion { get; private set; }
    /// <summary>The worker's build time of the three tiers' labels (ms), 0 before it finished.</summary>
    public double LabelBuildMs { get; private set; }
    /// <summary>The labels of a tier (a rail's read; empty until the worker is done).</summary>
    public ContourLabel[] LabelsOf(int tier) => tier >= 0 && tier < _labels.Length ? _labels[tier] : Array.Empty<ContourLabel>();
    /// <summary>Draw the labels (default on; a rail turns them off to look at the lines under them).</summary>
    public bool DrawLabels { get; set; } = true;
    /// <summary>The labels the last render drew.</summary>
    public int LabelsDrawn { get; private set; }

    /// <summary>The labels' size on screen (pixels) and their colours: the ground's sand for the halo, the contour's dark brown for the digits (mockup panels 2-3).</summary>
    public const float LabelPx = 11f;
    public static readonly Color LabelInk = new(95, 65, 35, 255), LabelHalo = new(235, 228, 205, 255);
    /// <summary>A label closer to the view's edge than this (pixels) is left out.</summary>
    private const float LabelMarginPx = 18f;

    private void DrawQuadAndLabels(RenderContext ctx, MapCamera? camera)
    {
        DrawQuad();
        LabelsDrawn = 0;
        if (!_lines || !DrawLabels || camera == null) return;
        int tier = ReliefStyle.TierOf(camera.Zoom);
        if (tier >= _labels.Length) return;
        var labels = _labels[tier];
        if (labels.Length == 0) return;
        // the world rectangle in view (north-up flips y, so both corners of each axis are taken)
        var a = camera.ScreenToWorld(Vector2.Zero); var b = camera.ScreenToWorld(_viewSize);
        float pad = LabelMarginPx / camera.Zoom;
        float minX = MathF.Min(a.X, b.X) + pad, maxX = MathF.Max(a.X, b.X) - pad, minY = MathF.Min(a.Y, b.Y) + pad, maxY = MathF.Max(a.Y, b.Y) - pad;
        Rlgl.DrawRenderBatchActive();
        var font = GizmoMap.Presentation.GizmoTextDraw.Font;
        float inv = 1f / camera.Zoom, px = LabelPx * inv, spacing = inv;
        for (int i = 0; i < labels.Length; i++)
        {
            ref readonly var l = ref labels[i];
            if (l.Position.X < minX || l.Position.X > maxX || l.Position.Y < minY || l.Position.Y > maxY) continue;
            Rlgl.PushMatrix();
            Rlgl.Translatef(l.Position.X, l.Position.Y, 0f);
            Rlgl.Rotatef(l.AngleDeg, 0f, 0f, 1f);
            Rlgl.Scalef(1f, -1f, 1f);                       // the north-up map mirrors y: un-flip, so the digits read upright (as the gizmo renderer does)
            var size = Raylib.MeasureTextEx(font, l.Text, px, spacing);
            var at = new Vector2(-size.X * 0.5f, -size.Y * 0.5f);
            float r = MathF.Max(1f, 1.2f) * inv;            // a 1.2 px halo in the sand
            for (int k = 0; k < 8; k++) Raylib.DrawTextEx(font, l.Text, at + new Vector2(HaloX[k], HaloY[k]) * r, px, spacing, LabelHalo);
            Raylib.DrawTextEx(font, l.Text, at, px, spacing, LabelInk);
            Rlgl.PopMatrix();
            LabelsDrawn++;
        }
    }
    private static readonly float[] HaloX = { 1f, -1f, 0f, 0f, 0.707f, -0.707f, 0.707f, -0.707f };
    private static readonly float[] HaloY = { 0f, 0f, 1f, -1f, 0.707f, 0.707f, -0.707f, -0.707f };

    private bool AnyRelief() { for (int i = 0; i < _sources.Length; i++) if (!_sources[i].IsFlat) return true; return false; }

    /// <summary>⭐ CE-5103 (§12) — the quads, one per part in draw order (a one-grid terrain: one, over its ground rectangle) — 0 B.</summary>
    private void DrawQuad()
    {
        for (int i = 0; i < _sources.Length; i++)
        {
            var (min, max) = _parts.Length == _sources.Length ? (_parts[i].Min, _parts[i].Max) : (_rectMin, _rectMax);
            if (_sources.Length == 1) { min = _rectMin; max = _rectMax; }   // one part: exactly the ground rectangle, as before
            DrawPart(i, min, max);
        }
    }

    /// <summary>One part's quad — the shader over its rectangle, with the frame's uniforms (0 B).</summary>
    private unsafe void DrawPart(int i, Vector2 rectMin, Vector2 rectMax)
    {
        var src = _sources[i];
        Raylib.BeginShaderMode(_shader);
        float flat = src.IsFlat ? 1f : 0f, on = _lines && !src.IsFlat ? 1f : 0f, cell = src.CellSize, interval = _interval;
        Vector2 origin = src.Origin, size = new(src.Cols, src.Rows);
        Raylib.SetShaderValue(_shader, _locFlat, &flat, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _locContours, &on, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _locInterval, &interval, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _locCell, &cell, ShaderUniformDataType.Float);
        // ⭐ S-4 — the shading's five taps sit this far from the pixel (m): 0.4 of a post, but never under 2 screen pixels — an imported terrain's grid is 1–2 m, whose taps would smooth nothing
        float tap = MathF.Max(0.4f * cell, 2f / _zoomNow);
        Raylib.SetShaderValue(_shader, _locTap, &tap, ShaderUniformDataType.Float);
        float ss = _ss; Raylib.SetShaderValue(_shader, _locSs, &ss, ShaderUniformDataType.Float);
        Raylib.SetShaderValue(_shader, _locOrigin, &origin, ShaderUniformDataType.Vec2);
        Raylib.SetShaderValue(_shader, _locSize, &size, ShaderUniformDataType.Vec2);
        if (!src.IsFlat) Raylib.SetShaderValueTexture(_shader, _locHeights, _textures[i]);
        Rlgl.DisableBackfaceCulling();
        Rlgl.Begin(DrawMode.Quads);
        Rlgl.Color4ub(255, 255, 255, 255);
        Quad(rectMin.X, rectMin.Y); Quad(rectMax.X, rectMin.Y); Quad(rectMax.X, rectMax.Y); Quad(rectMin.X, rectMax.Y);
        Rlgl.End();
        Raylib.EndShaderMode();
        Draws++;
    }

    /// <summary>One vertex: the world position goes through the texture coordinate so the fragment shader knows where on the ground it is.</summary>
    private static void Quad(float x, float y)
    {
        Rlgl.TexCoord2f(x, y);
        Rlgl.Vertex3f(x, y, FillZ);
    }

    /// <summary>The quad's depth: inside the 2-D projection's clip range (as <c>TerrainLayer2D</c>'s fills).</summary>
    private const float FillZ = -0.6f;

    private bool EnsureShader()
    {
        if (_hasShader) return !_shaderFailed;
        _shader = Raylib.LoadShaderFromMemory(Vertex, Fragment);
        _hasShader = true;
        _shaderFailed = _shader.Id == 0 || _shader.Id == Rlgl.GetShaderIdDefault();
        if (_shaderFailed) { Console.Error.WriteLine("[ReliefLayer2D] the relief program did not compile — the 2-D map draws no relief"); return false; }
        _locHeights = Raylib.GetShaderLocation(_shader, "heights"); _locOrigin = Raylib.GetShaderLocation(_shader, "gridOrigin");
        _locCell = Raylib.GetShaderLocation(_shader, "cell"); _locSize = Raylib.GetShaderLocation(_shader, "gridSize");
        _locInterval = Raylib.GetShaderLocation(_shader, "interval"); _locContours = Raylib.GetShaderLocation(_shader, "contours");
        _locFlat = Raylib.GetShaderLocation(_shader, "flatGround"); _locTap = Raylib.GetShaderLocation(_shader, "tapRadius"); _locSs = Raylib.GetShaderLocation(_shader, "ss");
        return true;
    }

    private unsafe void UploadTexture(int i)
    {
        var src = _sources[i];
        fixed (float* p = src.Heights)
        {
            var image = new Image { Data = p, Width = src.Cols, Height = src.Rows, Mipmaps = 1, Format = PixelFormat.UncompressedR32 };
            _textures[i] = Raylib.LoadTextureFromImage(image);
        }
        Raylib.SetTextureFilter(_textures[i], TextureFilter.Point);   // texelFetch reads the posts exactly; the bicubic is the shader's
        Raylib.SetTextureWrap(_textures[i], TextureWrap.Clamp);
        _hasTextures[i] = true;
        Uploads++;
    }

    /// <summary>The parts' textures, released (a new ground, or the layer disposed) — only in the window that made them.</summary>
    private unsafe void ReleaseTextures()
    {
        bool mine = Raylib.IsWindowReady() && (nint)Raylib.GetWindowHandle() == _glWindow;
        for (int i = 0; i < _hasTextures.Length; i++) { if (_hasTextures[i] && mine) Raylib.UnloadTexture(_textures[i]); _hasTextures[i] = false; }
    }

    public unsafe void Dispose()
    {
        _cache.Dispose();
        if (Raylib.IsWindowReady() && (nint)Raylib.GetWindowHandle() == _glWindow)
        {
            ReleaseTextures();
            if (_hasShader && !_shaderFailed) Raylib.UnloadShader(_shader);
        }
        Array.Clear(_hasTextures); _hasShader = false;
    }

    private const string Vertex = @"#version 330
in vec3 vertexPosition;
in vec2 vertexTexCoord;
uniform mat4 mvp;
out vec2 world;
void main()
{
    world = vertexTexCoord;
    gl_Position = mvp * vec4(vertexPosition, 1.0);
}";

    // Catmull-Rom bicubic on the R32 posts (the CPU twin comes with S-3's ReliefBicubic): z and its exact gradient from the same 16 posts.
    private const string Fragment = @"#version 330
in vec2 world;
out vec4 finalColor;
uniform sampler2D heights;
uniform vec2 gridOrigin;
uniform float cell;
uniform vec2 gridSize;
uniform float interval;
uniform float contours;
uniform float flatGround;
uniform float tapRadius;
uniform float ss;                                // texels per screen pixel: 1 on the frame, FrameCache.Supersample into the cache
const vec3 sand = vec3(235.0, 228.0, 205.0) / 255.0;
const vec3 brown = vec3(120.0, 90.0, 55.0) / 255.0;

vec4 wts(float t)  { float t2 = t * t, t3 = t2 * t; return vec4(-0.5 * t3 + t2 - 0.5 * t, 1.5 * t3 - 2.5 * t2 + 1.0, -1.5 * t3 + 2.0 * t2 + 0.5 * t, 0.5 * t3 - 0.5 * t2); }
vec4 dwts(float t) { float t2 = t * t; return vec4(-1.5 * t2 + 2.0 * t - 0.5, 4.5 * t2 - 5.0 * t, -4.5 * t2 + 4.0 * t + 0.5, 1.5 * t2 - t); }
float post(ivec2 p) { return texelFetch(heights, clamp(p, ivec2(0), ivec2(gridSize) - 1), 0).r; }

// z and its exact gradient (world metres per metre) of the bicubic at a world position, from the 16 posts around it
vec3 surface(vec2 w)
{
    vec2 g = (w - gridOrigin) / cell;
    ivec2 i0 = ivec2(floor(g));
    vec2 t = g - floor(g);
    vec4 wx = wts(t.x), dwx = dwts(t.x), wy = wts(t.y), dwy = dwts(t.y);
    float z = 0.0, dzx = 0.0, dzy = 0.0;
    for (int j = 0; j < 4; j++)
        for (int i = 0; i < 4; i++)
        {
            float h = post(i0 + ivec2(i - 1, j - 1));
            z += h * wx[i] * wy[j];
            dzx += h * dwx[i] * wy[j];
            dzy += h * wx[i] * dwy[j];
        }
    return vec3(z, dzx / cell, dzy / cell);
}

float litOf(vec2 d) { return (0.7 * d.x - 0.7 * d.y) / sqrt(1.0 + dot(d, d)); }   // light from the north-west

void main()
{
    float shade = 0.74;
    float z = 0.0;
    if (flatGround < 0.5)
    {
        vec3 s = surface(world);
        z = s.x;
        // the lit side is the mean over the centre and four taps 0.4 of a post away: a 30 m DEM's cell-scale speckle is smoothed to what the mockup shows (map2d-relief.svg)
        float o = tapRadius;
        float lit = 0.2 * (litOf(s.yz) + litOf(surface(world + vec2(o, o)).yz) + litOf(surface(world + vec2(-o, o)).yz)
                         + litOf(surface(world + vec2(o, -o)).yz) + litOf(surface(world + vec2(-o, -o)).yz));
        shade = clamp(0.74 + 1.25 * lit, 0.34, 1.0);
    }
    vec3 col = sand * shade;
    if (contours > 0.5 && flatGround < 0.5)
    {
        float f = z / interval;
        float fw = max(fwidth(f), 1e-6);                 // contour numbers per TEXEL
        float k = floor(f + 0.5);
        float d = abs(f - k) / fw;                       // pixels to the nearest line
        bool index = mod(k, 5.0) == 0.0;
        float halfWidth = (index ? 0.8 : 0.5) * ss;     // 1 screen px; the index line 1.6 px — in texels
        float cover = clamp(halfWidth + 0.5 - d, 0.0, 1.0);
        cover *= 1.0 - smoothstep(0.2, 0.4, fw * ss);         // lines closer than ~3 px fade out instead of smearing
        col = mix(col, brown, cover * (index ? 0.8 : 0.55));
    }
    finalColor = vec4(col, 1.0);
}";
}

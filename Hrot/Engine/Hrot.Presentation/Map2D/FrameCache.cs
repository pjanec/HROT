using System;
using System.Numerics;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Raylib_cs;

namespace Hrot.UI.Common.Map2D;

/// <summary>
/// ⭐ CE-4559 (render-perf G-5), lifted out of <see cref="TerrainLayer2D"/> for CE-6515 — <b>a map layer's picture cached in a screen-size render texture</b>: the layer's
/// own <typeparamref name="TKey"/> says what its picture depends on (camera, plan, switches …); while the key is unchanged the frame is ONE textured quad, when it changes the
/// layer's <c>content</c> is rendered into the texture again. The mechanics every such layer shares live here once: the texture sized to the framebuffer (re-made when it
/// changes), the unload that a closed window's texture must NOT get, the premultiplied blend that makes a translucent fill blend once when composited, the camera's own
/// transform while rendering, and the blit under an identity view. A film's pass draws into its own target already, so the caller draws directly there.
/// </summary>
public sealed class FrameCache<TKey> : IDisposable where TKey : struct, IEquatable<TKey>
{
    /// <summary>
    /// ⭐ The cache's size over the screen's: <b>2</b> (CE-6515 S-5). The window has 4× MSAA but a plain render texture has none, so the cached layers' fills lost their edge smoothing ("pixelized
    /// edges"); rendered at 2× and blitted with the bilinear filter at exactly 2 : 1 — every screen pixel lands on the corner between four texels, a correct 2 × 2 box average — every edge gets
    /// graded pixels. It is done with the VIEWPORT (the logical projection stays; the texture has twice the texels), so no drawer changes. ⚠ CE-4559 measured the cost of 1 → 2: a GL LINE is one texel wide whatever the scale, so after the average it is half strength. Nothing here draws one: strokes are
    /// <c>DrawLineEx</c> quads (logical-pixel widths, rasterised at twice the texels), the casing a shader quad, the labels text; the relief's contour lines are measured in TEXELS by the shader and
    /// told the factor (<c>ReliefLayer2D</c>'s <c>ss</c> uniform). A rail measures a 1-px outline's darkness, cached against direct.
    /// </summary>
    public static readonly int Supersample = Math.Clamp(Fdp.Core.EnvVars.Int(Fdp.Core.EnvVars.HrotMapSupersample, 4), 1, 4);   // ⭐ CE-6515 — 4, chosen against the mockup in map2d-sandbox (user: "the first one acceptable")
    /// <summary>⭐ CE-6515 — one cache texture's budget: the factor steps down (4 → 3 → 2 → 1) until the texture fits — full HD keeps 4×, a 4K screen 2× (about as sharp physically).</summary>
    public const long MaxTextureBytes = 160L * 1024 * 1024;
    /// <summary>The factor used for a framebuffer of <paramref name="fw"/> × <paramref name="fh"/>: <see cref="Supersample"/>, lowered to fit <see cref="MaxTextureBytes"/>.</summary>
    public static int FactorFor(int fw, int fh) { int f = Supersample; while (f > 1 && (long)fw * fh * f * f * 4 > MaxTextureBytes) f--; return f; }
    /// <summary>The factor the last render used (a drawer that measures in texels reads it).</summary>
    public int Factor { get; private set; } = 1;

    private const int GlSrcAlpha = 0x0302, GlOneMinusSrcAlpha = 0x0303, GlOne = 1, GlFuncAdd = 0x8006;

    private TKey _key;
    private RenderTexture2D _texture;
    private bool _has;
    private int _w, _h, _fw, _fh;
    private nint _window;

    /// <summary>How many times the cache was rendered (a rail: a still view renders it once).</summary>
    public int Renders { get; private set; }

    /// <summary>Draws the layer through the cache: renders <paramref name="content"/> into the texture when <paramref name="key"/> (or the framebuffer) changed, then blits it.
    /// False when there is no framebuffer to cache for — the caller draws directly. <paramref name="content"/> is a delegate the layer made ONCE (0 B per frame).</summary>
    public unsafe bool Draw(RenderContext ctx, MapCamera camera, in TKey key, Action<RenderContext, MapCamera> content)
    {
        // ⚠ the window's own render size, never rlgl's framebuffer state: BeginTextureMode sets THAT to the (2×) texture's, and a size read from it would double every re-render
        int fw = Raylib.GetRenderWidth(), fh = Raylib.GetRenderHeight();
        if (fw <= 0 || fh <= 0) return false;
        _fw = fw; _fh = fh;
        nint window = (nint)Raylib.GetWindowHandle();
        int f = FactorFor(fw, fh); Factor = f;
        int w = fw * f, h = fh * f;
        bool remade = false;
        if (_has && (w != _w || h != _h || window != _window))
        {
            if (window == _window) Raylib.UnloadRenderTexture(_texture);   // a texture of a closed window died with it
            _has = false;
        }
        if (!_has)
        {
            _texture = Raylib.LoadRenderTexture(w, h);
            Raylib.SetTextureFilter(_texture.Texture, f > 2 ? TextureFilter.Trilinear : TextureFilter.Bilinear);
            _w = w; _h = h; _window = window; _has = true; remade = true;
        }
        if (remade || !_key.Equals(key)) { Render(ctx, camera, content); _key = key; Renders++; }
        Blit(fw, fh);
        return true;
    }

    private void Render(RenderContext ctx, MapCamera camera, Action<RenderContext, MapCamera> content)
    {
        Rlgl.DrawRenderBatchActive();
        var view = Rlgl.GetMatrixModelview();
        var projection = Rlgl.GetMatrixProjection();
        Raylib.BeginTextureMode(_texture);
        Raylib.ClearBackground(new Color(0, 0, 0, 0));
        // ⭐ CE-6515 S-5 — SUPERSAMPLE BY VIEWPORT, not by matrix: BeginTextureMode set the viewport to the (2×) texture and a projection of the texture's size; the SCREEN's own projection is put back, so
        //   the viewport stretches the same logical picture over twice the texels. Every drawer keeps working in screen pixels — and a drawer that begins its own camera mode (the gizmo renderer calls
        //   BeginMode2D, which loads the camera's matrix over the whole modelview) lands in the same place: a scale put into the modelview would be wiped by it, and the plan would draw in one quarter.
        Rlgl.SetMatrixProjection(projection);
        SetModelview(view);
        Rlgl.DisableBackfaceCulling();
        // colour blended as on screen, alpha accumulated as coverage: the texture holds premultiplied colour, so a translucent fill is blended ONCE when composited
        Rlgl.SetBlendFactorsSeparate(GlSrcAlpha, GlOneMinusSrcAlpha, GlOne, GlOneMinusSrcAlpha, GlFuncAdd, GlFuncAdd);
        Raylib.BeginBlendMode(BlendMode.CustomSeparate);
        content(ctx, camera);
        Raylib.EndBlendMode();
        Fdp.Presentation.Raylib.TextureModes.End();   // ⭐ CE-6693 — the framebuffer size is the window's again
        // ⭐ above 2× a bilinear tap cannot average the texels under a screen pixel: build the mip chain once per re-render, so the blit samples level log2(Supersample) — an exact box average
        if (Factor > 2) { Raylib.GenTextureMipmaps(ref _texture.Texture); Raylib.SetTextureFilter(_texture.Texture, TextureFilter.Trilinear); }   // ⚠ raylib applies the mipmap filter only to a texture that HAS mipmaps: set it after they exist
        Rlgl.SetMatrixProjection(projection);
        SetModelview(view);
        Rlgl.DisableBackfaceCulling();
    }

    /// <summary>rlgl's modelview set to <paramref name="m"/> (Raylib-cs binds no <c>rlSetMatrixModelview</c>: identity, then multiplied by it).</summary>
    private static void SetModelview(Matrix4x4 m)
    {
        Rlgl.MatrixMode(MatrixMode.ModelView);
        Rlgl.LoadIdentity();
        Rlgl.MultMatrixf(m);
    }

    private void Blit(int fw, int fh)
    {
        Rlgl.DrawRenderBatchActive();
        var view = Rlgl.GetMatrixModelview();
        var projection = Rlgl.GetMatrixProjection();
        // the screen rectangle the projection spans (an orthographic one: 2 / width, −2 / height)
        float sw = projection.M11 != 0f ? 2f / MathF.Abs(projection.M11) : fw, sh = projection.M22 != 0f ? 2f / MathF.Abs(projection.M22) : fh;
        Rlgl.LoadIdentity();
        Raylib.BeginBlendMode(BlendMode.AlphaPremultiply);
        Raylib.DrawTexturePro(_texture.Texture, new Rectangle(0f, 0f, _w, -_h), new Rectangle(0f, 0f, sw, sh), Vector2.Zero, 0f, Color.White);
        Raylib.EndBlendMode();
        Rlgl.DrawRenderBatchActive();
        SetModelview(view);
    }

    public void Dispose()
    {
        if (_has) { Raylib.UnloadRenderTexture(_texture); _has = false; }
    }
}

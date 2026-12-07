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
    /// <summary>⭐ The cache's size over the screen's. ⚠ 1, measured (CE-4559): at 2 the plan's 1-px outlines — GL lines, one texel wide whatever the scale — came out at half strength.</summary>
    public const int Supersample = 1;

    private const int GlSrcAlpha = 0x0302, GlOneMinusSrcAlpha = 0x0303, GlOne = 1, GlFuncAdd = 0x8006;

    private TKey _key;
    private RenderTexture2D _texture;
    private bool _has;
    private int _w, _h;
    private nint _window;

    /// <summary>How many times the cache was rendered (a rail: a still view renders it once).</summary>
    public int Renders { get; private set; }

    /// <summary>Draws the layer through the cache: renders <paramref name="content"/> into the texture when <paramref name="key"/> (or the framebuffer) changed, then blits it.
    /// False when there is no framebuffer to cache for — the caller draws directly. <paramref name="content"/> is a delegate the layer made ONCE (0 B per frame).</summary>
    public unsafe bool Draw(RenderContext ctx, MapCamera camera, in TKey key, Action<RenderContext, MapCamera> content)
    {
        int fw = Rlgl.GetFramebufferWidth(), fh = Rlgl.GetFramebufferHeight();
        if (fw <= 0 || fh <= 0) return false;
        nint window = (nint)Raylib.GetWindowHandle();
        int w = fw * Supersample, h = fh * Supersample;
        bool remade = false;
        if (_has && (w != _w || h != _h || window != _window))
        {
            if (window == _window) Raylib.UnloadRenderTexture(_texture);   // a texture of a closed window died with it
            _has = false;
        }
        if (!_has)
        {
            _texture = Raylib.LoadRenderTexture(w, h);
            Raylib.SetTextureFilter(_texture.Texture, TextureFilter.Bilinear);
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
        // the camera's own transform (MapCamera.BeginMode, north-up mirror included), then scaled to the supersampled texture
        SetModelview(Raymath.MatrixMultiply(view, Raymath.MatrixScale(Supersample, Supersample, 1f)));
        Rlgl.DisableBackfaceCulling();
        // colour blended as on screen, alpha accumulated as coverage: the texture holds premultiplied colour, so a translucent fill is blended ONCE when composited
        Rlgl.SetBlendFactorsSeparate(GlSrcAlpha, GlOneMinusSrcAlpha, GlOne, GlOneMinusSrcAlpha, GlFuncAdd, GlFuncAdd);
        Raylib.BeginBlendMode(BlendMode.CustomSeparate);
        content(ctx, camera);
        Raylib.EndBlendMode();
        Raylib.EndTextureMode();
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

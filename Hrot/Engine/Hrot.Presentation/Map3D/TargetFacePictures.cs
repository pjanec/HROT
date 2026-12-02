using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Tkb.Domain;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-4806 (docs/designs/training/DESIGN_Marksmanship_Training.md §5b U1-2, T-42) — THE face picture of a target type: ONE <see cref="Image"/> per type, shared by the 3-D quad and the debrief (U-2), so the two can never show
/// different faces. This is the T-42 FALLBACK — DRAWN FROM THE ZONES of the type's <see cref="ScoringFaceDto"/> (the face reader's own, <c>TargetScoring.FaceOf</c>): white paper, the zones from the outermost in, each filled in a light tint
/// with a dark outline (a silhouette's zones are its body); a ring's number in each ring wide enough for it; a no-shoot face in a civilian tint under a red NO SHOOT band. A committed art texture per type can replace it later with no
/// code change (Q-34). Image: <see cref="PixelsPerMetre"/> px per metre, <c>Width × Height</c> of the face; x right as the SHOOTER sees (u = 0 at his left), y down (v = 0 at the top). Pixels are rasterised on the CPU (no GL, no
/// font — a 5 × 7 pixel font carries the digits and the band's letters); cached per type: asking again allocates nothing. <see cref="TextureOf"/> uploads it once (needs a GL context).
/// </summary>
public static class TargetFacePictures
{
    /// <summary>Resolution of every face picture.</summary>
    public const int PixelsPerMetre = 400;

    private static readonly Dictionary<int, Image> Images = new();
    private static readonly Dictionary<int, Texture2D> Textures = new();
    private static readonly Dictionary<int, Image> DebriefImages = new();
    private static readonly Dictionary<int, Texture2D> DebriefTextures = new();
    /// <summary>The debrief picture's resolution (px per metre) and the cap of its longer side (px).</summary>
    public const int DebriefPixelsPerMetre = 1600, DebriefMaxSide = 2048;
    private static readonly object Gate = new();

    // light tints, outermost zone → innermost (paper white under them all)
    private static readonly Color Paper = new(250, 248, 240, 255), Outline = new(40, 40, 40, 255), Civilian = new(150, 190, 235, 255), Band = new(200, 30, 30, 255);
    private static readonly Color[] Tints = { new(205, 214, 224, 255), new(224, 226, 190, 255), new(240, 214, 170, 255), new(244, 190, 160, 255), new(240, 160, 150, 255) };

    /// <summary>The tint of zone <paramref name="index"/> of <paramref name="count"/> (0 = the innermost, drawn last): from the paper-grey outside to the warm centre.</summary>
    public static Color TintOf(int index, int count, bool noShoot)
    {
        if (noShoot) return Civilian;
        if (count <= 1) return Tints[^1];
        float t = (count - 1 - index) / (float)(count - 1);   // 0 = outermost, 1 = innermost
        return Tints[Math.Clamp((int)MathF.Round(t * (Tints.Length - 1)), 0, Tints.Length - 1)];
    }

    /// <summary>The picture of <paramref name="type"/> (cached; the SAME image every time — the debrief draws it too).</summary>
    public static Image PictureOf(int type, ScoringFaceDto face)
    {
        lock (Gate)
        {
            if (Images.TryGetValue(type, out var have)) return have;
            return Images[type] = Draw(face, PixelsPerMetre);
        }
    }

    /// <summary>The GPU texture of <paramref name="type"/>'s picture, uploaded once. Needs a GL context.</summary>
    public static Texture2D TextureOf(int type, ScoringFaceDto face)
    {
        lock (Gate)
        {
            if (Textures.TryGetValue(type, out var tex)) return tex;
            var image = PictureOf(type, face);
            tex = Raylib.LoadTextureFromImage(image);
            Raylib.SetTextureFilter(tex, TextureFilter.Bilinear);
            return Textures[type] = tex;
        }
    }

    /// <summary>The resolution the debrief picture of <paramref name="face"/> is drawn at: <see cref="DebriefPixelsPerMetre"/>, the longer side capped at <see cref="DebriefMaxSide"/> px.</summary>
    public static int DebriefResolutionOf(ScoringFaceDto face)
        => Math.Clamp((int)MathF.Floor(DebriefMaxSide / MathF.Max(0.01f, MathF.Max(face.Width, face.Height))), PixelsPerMetre, DebriefPixelsPerMetre);

    /// <summary>
    /// The SHARP texture of <paramref name="type"/>'s picture for the debrief's zoomed target view: the SAME drawing routine at <see cref="DebriefResolutionOf"/> (anti-aliased edges), uploaded once on first use (a user action).
    /// The 3-D body layer and the overview strip keep <see cref="TextureOf"/>.
    /// </summary>
    public static Texture2D DebriefTextureOf(int type, ScoringFaceDto face)
    {
        lock (Gate)
        {
            if (DebriefTextures.TryGetValue(type, out var tex)) return tex;
            var image = Draw(face, DebriefResolutionOf(face));
            DebriefImages[type] = image;
            tex = Raylib.LoadTextureFromImage(image);
            Raylib.SetTextureFilter(tex, TextureFilter.Bilinear);
            return DebriefTextures[type] = tex;
        }
    }

    /// <summary>Whether <paramref name="type"/>'s texture has been uploaded (a verify run reads it).</summary>
    public static bool Loaded(int type) { lock (Gate) return Textures.TryGetValue(type, out var t) && t.Id != 0; }

    /// <summary>Whether <paramref name="type"/>'s sharp debrief texture has been uploaded (the target view uploads it on first draw).</summary>
    public static bool DebriefLoaded(int type) { lock (Gate) return DebriefTextures.TryGetValue(type, out var t) && t.Id != 0; }

    /// <summary>Forgets every picture and texture (rails; a lost GL context).</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            foreach (var t in Textures.Values) if (t.Id != 0) Raylib.UnloadTexture(t);
            foreach (var i in Images.Values) Raylib.UnloadImage(i);
            foreach (var t in DebriefTextures.Values) if (t.Id != 0) Raylib.UnloadTexture(t);
            foreach (var i in DebriefImages.Values) Raylib.UnloadImage(i);
            Textures.Clear(); Images.Clear(); DebriefTextures.Clear(); DebriefImages.Clear();
        }
    }

    // ── the drawing: a CPU raster of the zones ───────────────────────────────────────────────────────────────────────────

    private static Image Draw(ScoringFaceDto face, int ppm)
    {
        float k = ppm / (float)PixelsPerMetre;                      // 1 at the 3-D resolution
        bool hi = ppm > PixelsPerMetre;                             // the sharp path: anti-aliased edges (the 400 px/m bytes stay as they were)
        int w = Math.Max(8, (int)MathF.Round(face.Width * ppm)), h = Math.Max(8, (int)MathF.Round(face.Height * ppm));
        var px = new Color[w * h];
        Array.Fill(px, Paper);
        var zones = face.Zones;
        // the zones from the OUTERMOST in (the list is inner first): a later fill covers the earlier
        for (int zi = zones.Count - 1; zi >= 0; zi--)
        {
            var z = zones[zi];
            var fill = TintOf(zi, zones.Count, face.NoShoot);
            if (hi) { FillSmooth(px, w, h, z, fill, ppm); continue; }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!Inside(z, (x + 0.5f - w / 2f) / ppm, (h / 2f - (y + 0.5f)) / ppm)) continue;
                    bool edge = !Inside(z, (x + 0.5f - w / 2f + 2f) / ppm, (h / 2f - (y + 0.5f)) / ppm) || !Inside(z, (x + 0.5f - w / 2f - 2f) / ppm, (h / 2f - (y + 0.5f)) / ppm)
                             || !Inside(z, (x + 0.5f - w / 2f) / ppm, (h / 2f - (y + 0.5f) + 2f) / ppm) || !Inside(z, (x + 0.5f - w / 2f) / ppm, (h / 2f - (y + 0.5f) - 2f) / ppm);
                    px[y * w + x] = edge ? Outline : fill;
                }
        }
        // the ring numbers: a circle zone whose name is a number, in the annulus between it and the next-inner circle, above the centre, where the annulus is wide enough
        int ts = Math.Max(1, (int)MathF.Round(2 * k));              // the pixel-font scale
        for (int zi = 0; zi < zones.Count; zi++)
        {
            var z = zones[zi];
            if (z.Shape != ZoneShape.Circle || z.Name.Length == 0 || z.Name.Length > 2 || !int.TryParse(z.Name, out _)) continue;
            float inner = zi > 0 && zones[zi - 1].Shape == ZoneShape.Circle ? zones[zi - 1].SizeX : 0f;
            float widthPx = (z.SizeX - inner) * ppm, glyphW = (5 * z.Name.Length + (z.Name.Length - 1)) * (float)ts;
            if (widthPx < 18f * k || glyphW > 2f * MathF.Sqrt(MathF.Max(0f, MathF.Pow(z.SizeX * ppm, 2) - MathF.Pow((inner + z.SizeX) / 2f * ppm + 7f * k, 2)))) continue;
            float cy = (inner + z.SizeX) / 2f * ppm;
            Text(px, w, h, z.Name, (int)(w / 2f - glyphW / 2f), (int)(h / 2f - z.CentreY * ppm - cy - 7f * k), ts, Outline);
        }
        if (face.NoShoot)
        {
            int bandH = Math.Max((int)(24 * k), h / 12), y0 = h / 2 - bandH / 2;
            for (int y = y0; y < y0 + bandH; y++) for (int x = 0; x < w; x++) px[y * w + x] = Band;
            const string label = "NO SHOOT";
            int cells = 5 * label.Length + (label.Length - 1), scale = Math.Max(1, Math.Min(bandH / 10, (w - 8) / cells)), tw = cells * scale;
            Text(px, w, h, label, Math.Max(0, w / 2 - tw / 2), y0 + (bandH - 7 * scale) / 2, scale, new Color(255, 255, 255, 255));
        }
        // → a raylib Image (RGBA8): the pixels copied into a fresh image
        var img = Raylib.GenImageColor(w, h, Paper);
        if (!hi) { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) Raylib.ImageDrawPixel(ref img, x, y, px[y * w + x]); }
        else unsafe { new ReadOnlySpan<Color>(px).CopyTo(new Span<Color>(img.Data, w * h)); }
        return img;
    }

    /// <summary>
    /// The sharp path's zone fill: the zone in <paramref name="fill"/> with a ~4 px dark outline, both edges anti-aliased by COVERAGE — a pixel near the boundary takes 4 × 4 samples (inside / inside the eroded core / outside) and blends
    /// outline, fill and what was under it by their shares. A pixel clear of the boundary costs five tests.
    /// </summary>
    private static void FillSmooth(Color[] px, int w, int h, ScoringZoneDto z, Color fill, int ppm)
    {
        const float W = 4f;                                           // the outline's width in px
        const int N = 4;                                              // N × N samples
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = x + 0.5f - w / 2f, cy = h / 2f - (y + 0.5f);
                float r = W + 1f;
                bool c = Inside(z, cx / ppm, cy / ppm);
                bool near = c != Inside(z, (cx + r) / ppm, cy / ppm) || c != Inside(z, (cx - r) / ppm, cy / ppm) || c != Inside(z, cx / ppm, (cy + r) / ppm) || c != Inside(z, cx / ppm, (cy - r) / ppm);
                if (!near) { if (c) px[y * w + x] = Core(z, cx, cy, ppm, W) ? fill : Outline; continue; }
                float rf = 0, gf = 0, bf = 0, under = 0, nf = 0, no = 0;
                for (int sy = 0; sy < N; sy++)
                    for (int sx = 0; sx < N; sx++)
                    {
                        float sxp = cx + (sx + 0.5f) / N - 0.5f, syp = cy + (sy + 0.5f) / N - 0.5f;
                        if (!Inside(z, sxp / ppm, syp / ppm)) { under++; continue; }
                        if (Core(z, sxp, syp, ppm, W)) nf++; else no++;
                    }
                var old = px[y * w + x];
                float total = N * N;
                rf = (under * old.R + nf * fill.R + no * Outline.R) / total;
                gf = (under * old.G + nf * fill.G + no * Outline.G) / total;
                bf = (under * old.B + nf * fill.B + no * Outline.B) / total;
                px[y * w + x] = new Color((byte)MathF.Round(rf), (byte)MathF.Round(gf), (byte)MathF.Round(bf), (byte)255);
            }
    }

    /// <summary>Whether a point (px from the centre, y up) is inside the zone eroded by <paramref name="w"/> px (the fill; the rest of the zone is its outline).</summary>
    private static bool Core(ScoringZoneDto z, float cx, float cy, int ppm, float w)
        => Inside(z, (cx + w) / ppm, cy / ppm) && Inside(z, (cx - w) / ppm, cy / ppm) && Inside(z, cx / ppm, (cy + w) / ppm) && Inside(z, cx / ppm, (cy - w) / ppm);

    /// <summary>Whether (x, y) — metres from the face centre, y up — lies in <paramref name="z"/>.</summary>
    internal static bool Inside(ScoringZoneDto z, float x, float y)
    {
        float dx = x - z.CentreX, dy = y - z.CentreY;
        switch (z.Shape)
        {
            case ZoneShape.Circle: return dx * dx + dy * dy <= z.SizeX * z.SizeX;
            case ZoneShape.Ellipse: return z.SizeX > 0f && z.SizeY > 0f && (dx * dx) / (z.SizeX * z.SizeX) + (dy * dy) / (z.SizeY * z.SizeY) <= 1f;
            case ZoneShape.Rect: return MathF.Abs(dx) <= z.SizeX && MathF.Abs(dy) <= z.SizeY;
            default:
            {
                var p = z.Points; bool inside = false;
                for (int i = 0, j = p.Count / 2 - 1; i < p.Count / 2; j = i++)
                {
                    float xi = p[2 * i], yi = p[2 * i + 1], xj = p[2 * j], yj = p[2 * j + 1];
                    if ((yi > dy) != (yj > dy) && dx < (xj - xi) * (dy - yi) / (yj - yi) + xi) inside = !inside;
                }
                return inside;
            }
        }
    }

    // a 5 × 7 pixel font: the digits and the letters of NO SHOOT, one row per byte (bit 4 = the left column)
    private static readonly Dictionary<char, byte[]> Font = new()
    {
        ['0'] = new byte[] { 14, 17, 19, 21, 25, 17, 14 }, ['1'] = new byte[] { 4, 12, 4, 4, 4, 4, 14 }, ['2'] = new byte[] { 14, 17, 1, 2, 4, 8, 31 }, ['3'] = new byte[] { 31, 2, 4, 2, 1, 17, 14 },
        ['4'] = new byte[] { 2, 6, 10, 18, 31, 2, 2 }, ['5'] = new byte[] { 31, 16, 30, 1, 1, 17, 14 }, ['6'] = new byte[] { 6, 8, 16, 30, 17, 17, 14 }, ['7'] = new byte[] { 31, 1, 2, 4, 8, 8, 8 },
        ['8'] = new byte[] { 14, 17, 17, 14, 17, 17, 14 }, ['9'] = new byte[] { 14, 17, 17, 15, 1, 2, 12 },
        ['N'] = new byte[] { 17, 25, 25, 21, 19, 19, 17 }, ['O'] = new byte[] { 14, 17, 17, 17, 17, 17, 14 }, ['S'] = new byte[] { 15, 16, 16, 14, 1, 1, 30 },
        ['H'] = new byte[] { 17, 17, 17, 31, 17, 17, 17 }, ['T'] = new byte[] { 31, 4, 4, 4, 4, 4, 4 }, [' '] = new byte[] { 0, 0, 0, 0, 0, 0, 0 },
    };

    private static void Text(Color[] px, int w, int h, string text, int x0, int y0, int scale, Color colour)
    {
        int x = x0;
        foreach (char c in text)
        {
            if (Font.TryGetValue(c, out var rows))
                for (int r = 0; r < 7; r++) for (int col = 0; col < 5; col++)
                    if ((rows[r] & (16 >> col)) != 0)
                        for (int dy = 0; dy < scale; dy++) for (int dx = 0; dx < scale; dx++)
                        {
                            int X = x + col * scale + dx, Y = y0 + r * scale + dy;
                            if (X >= 0 && X < w && Y >= 0 && Y < h) px[Y * w + X] = colour;
                        }
            x += 6 * scale;
        }
    }
}

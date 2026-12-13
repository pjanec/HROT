using System.Numerics;
using NodeEditor.UI.Picker;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-4967</c> (W-2) — the picker cache's ONE resident lookup: the embedded entity atlas (<c>atlas:entities/&lt;stem&gt;</c>, CE-4271) and a unit's NATO symbol (<c>symbol/&lt;code&gt;</c>, the map's and the ORBAT's own cached texture,
/// <c>SymbolRenderer.TextureOf</c> — no second drawing). Both are shared textures: no load budget, never evicted, never unloaded.
/// </summary>
public sealed class ResidentPickerImages
{
    /// <summary>The frame height a symbol tile is rasterised at (the tile scales it to fit).</summary>
    public const float SymbolHeightPx = 72f;

    /// <summary>The atlas half.</summary>
    public ThumbnailAtlas Atlas { get; }

    /// <summary>Creates the lookup over <paramref name="atlas"/>.</summary>
    public ResidentPickerImages(ThumbnailAtlas atlas) => Atlas = atlas ?? throw new ArgumentNullException(nameof(atlas));

    /// <summary>The image of <paramref name="key"/>, or null when it is neither an atlas picture nor a symbol.</summary>
    public PickerImage? TryGetImage(string key)
    {
        if (key.StartsWith("symbol/", StringComparison.Ordinal))
        {
            if (!GizmoMap.Contracts.Symbology.SymbolCode.TryParse(key.AsSpan(7), out var symbol)) return null;
            var (texture, aspect) = GizmoMap.Presentation.SymbolRenderer.TextureOf(symbol, SymbolHeightPx);
            int h = (int)SymbolHeightPx;
            return new PickerImage(texture, Math.Max(1, (int)MathF.Round(h * aspect)), h, Vector2.Zero, Vector2.One);
        }
        return Atlas.TryGetImage(key);
    }
}

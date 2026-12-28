namespace Hrot.Presentation.Tests.Map2D;

/// <summary>⭐ CE-6680 — the app's map font for one rail, the one before put back after: the window (and so the font) now lives on for the next rail, which measures with its own.</summary>
internal sealed class GizmoFontScope : System.IDisposable
{
    private readonly Raylib_cs.Font? _before = GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont;
    public GizmoFontScope() => Fdp.Presentation.Fonts.GizmoFont.Load();
    public void Dispose() => GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = _before;
}

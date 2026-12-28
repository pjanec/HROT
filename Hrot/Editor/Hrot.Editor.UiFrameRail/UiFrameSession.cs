using System;
using System.IO;
using System.Threading;
using ImGuiNET;
using Raylib_cs;
using rlImGui_cs;

namespace Hrot.Editor.UiFrameRail;

/// <summary>
/// ⭐⭐ <b>One rail's use of the rendered window</b> (its own ImGui context; on Linux the process's ONE window, kept between rails —
/// <c>CE-1039</c>, see <see cref="UiFrameHarness.KeepsWindow"/>). ⛔ Created only through
/// <see cref="UiFrameHarness.Begin"/>, which holds the process-wide gate Raylib's non-re-entrancy
/// requires.
/// </summary>
public sealed class UiFrameSession : IDisposable
{
    private readonly SemaphoreSlim _gate;
    private bool _disposed;
    private readonly IDisposable _canvases;   // ⭐ CE-6664 — every map canvas a rail builds in this session is disposed with it

    /// <summary>⭐ How many frames <see cref="Step"/> has rendered. ⭐ A rail surface — a session that
    /// rendered zero frames asserted nothing, and that is worth being able to check.</summary>
    public int FramesRendered { get; private set; }

    internal UiFrameSession(int width, int height, SemaphoreSlim gate)
    {
        _gate = gate;
        _canvases = Fdp.Toolkit.Vis2D.MapCanvas.OwnCreated();

        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        // ⛔ No VSync flag: a rail renders a handful of frames and must not wait on a refresh interval.
        // ⭐ CE-1039: the process's one window, bound on this thread (opened the first time).
        UiFrameHarness.OpenOrBind(width, height);

        Fdp.Presentation.Raylib.ImGuiRenderer.Setup(true);
        // ⭐ CE-4814 S-3 — the PRODUCT's fonts, through the ONE loader, as the editor bakes them at startup (RaylibPresentationShell.SetupImGui: EditorFontService.Initialize at the window's DPI, user scale 1):
        //   ImGui's built-in font is ASCII-only, so a rail's evidence frame drew "?" for any "—" or "⇒" the editor's own fonts carry.
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(dpiScale: Raylib.GetWindowScaleDPI().X, userScale: 1f);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>Renders ONE real frame, running <paramref name="draw"/> inside it.</b>
    ///
    /// <para>⭐ Assertions belong <b>inside</b> <paramref name="draw"/> — that is the whole point:
    /// <c>GetContentRegionAvail()</c> outside a frame is meaningless, and inside one it is the number
    /// the designer's dialog actually got.</para>
    ///
    /// <para>⚠ <b>An exception inside the callback must not leave ImGui mid-frame</b>, or every later
    /// rail in the process dies with a confusing error instead of this one. ⇒ the <c>finally</c> closes
    /// the frame before it propagates.</para>
    /// </summary>
    public void Step(Action draw)
    {
        if (draw is null) throw new ArgumentNullException(nameof(draw));
        ThrowIfDisposed();

        Raylib.BeginDrawing();
        Fdp.Presentation.Raylib.HiddenWindow.BeginFrame();   // ⭐ CE-4386 — hidden mode: into the off-screen target (no-op otherwise)
        Raylib.ClearBackground(Color.DarkGray);
        Fdp.Presentation.Raylib.WindowInput.BeginFrame();   // ⭐ CE-1994 — the rail's frame is a frame too
        Fdp.Presentation.Raylib.ImGuiInput.Begin();
        try     { draw(); }
        finally { UiFrameAbCompare.EndImGui(); Fdp.Presentation.Raylib.HiddenWindow.EndFrame(); Raylib.EndDrawing(); Fdp.Presentation.Raylib.HiddenWindow.AfterFrame(); FramesRendered++; }
    }

    /// <summary>
    /// ⭐⭐ <b>Renders <paramref name="frames"/> frames.</b> ⚠ ImGui needs a few frames to settle a popup
    /// — a modal opened in frame 0 is not laid out until 1–2 frames later, and a <c>WidthStretch</c>
    /// column inside an auto-resized window settles later still. ⭐ <b>3–6 is enough</b>; ⛔ this is not
    /// a game loop, and software GL is slow.
    /// </summary>
    /// <summary>⭐ <c>CE-3208</c> / <c>CE-6678</c> — the bytes this thread allocates per steady frame of <paramref name="draw"/>: the least of three windows of
    /// <paramref name="frames"/> frames (<see cref="UiFrameHarness.LeastOfThreeWindows"/>), so a one-off runtime event in one window is not read as the frame's.</summary>
    public long SteadyBytesPerFrame(Action draw, int frames = 20)
        => UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < frames; i++) Step(draw);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }) / frames;

    public void StepN(int frames, Action draw)
    {
        for (int i = 0; i < frames; i++) Step(draw);
    }

    /// <summary>
    /// ⭐ <b>EVIDENCE, not a gate</b> — 📌 <c>R-124</c>: prefer measuring inside the frame; goldens drift
    /// with fonts and drivers. ⚠ <c>TakeScreenshot</c> writes beside Raylib's START-UP working directory, NOT
    /// the current one (📌 measured, CE-1033 S1: changing the CWD first left every shot in the test's bin
    /// folder, silently) — so the screen is read and exported to the resolved absolute path directly.
    /// </summary>
    public void Screenshot(string path)
    {
        ThrowIfDisposed();

        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        var image = Raylib.LoadImageFromScreen();
        try     { Raylib.ExportImage(image, full); }
        finally { Raylib.UnloadImage(image); }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(UiFrameSession));
    }

    /// <summary>⭐ Shuts the session's ImGui down, releases the window (its GL context, or the window itself where it is not kept)
    /// and the process-wide gate. ⛔ Skipping any of them strands every later rail in the assembly.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _canvases.Dispose();   // ⭐ CE-6664 — while the context is bound: their meshes and textures leave the ONE kept window
            rlImGui.Shutdown();
            UiFrameHarness.Leave();   // CE-1039: release the kept window's context (or close the window off GLX)
        }
        finally { _gate.Release(); }
    }
}

/// <summary>
/// ⭐⭐ <b>The assertions, named so a rail reads as a claim about the UI.</b>
/// ⛔ Every one of these is only meaningful <b>inside</b> a <see cref="UiFrameSession.Step"/> callback.
/// </summary>
public static class UiProbe
{
    /// <summary>⭐ The width the CURRENT container has left — the number the `100b` defect got wrong.</summary>
    public static float AvailWidth() => ImGui.GetContentRegionAvail().X;

    /// <summary>⭐ The width the last submitted widget actually occupied.</summary>
    public static float LastItemWidth() => ImGui.GetItemRectSize().X;

    /// <summary>
    /// ⭐⭐ Whether a popup with this id is open <b>right now, in this frame</b>.
    /// ⚠ 📌 <c>100c</c>: the interesting question is not this frame but the NEXT one — a modal that
    /// reopens what <c>[x]</c> closed is <b>true, false, true</b> across three frames.
    /// </summary>
    public static bool IsPopupOpen(string id) => ImGui.IsPopupOpen(id);
}

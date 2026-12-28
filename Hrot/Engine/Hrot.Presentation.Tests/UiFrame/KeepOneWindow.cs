using Hrot.Editor.UiFrameRail;

namespace Hrot.Presentation.Tests.UiFrame;

/// <summary>⭐ CE-6680 — this project's rails draw through process-wide GL caches (map frame caches, lit shader, meshes): its window is resized, never re-created.</summary>
internal static class KeepOneWindow
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Set() => UiFrameHarness.ResizeKeptWindow = true;
}

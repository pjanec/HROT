using System.Numerics;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-6664</c> — the frame harness keeps ONE GL context per process (CE-1039), so what a rail's layers upload stays until it is unloaded: a canvas that draws inside a
/// session is disposed with the session, its layers with it. Without this the 3-D rails grew ~1 GB of native memory a minute and the full run was OOM-killed.
/// ⛔ SKIPS without a display. 🔴 Red-proofs: <c>UiFrameSession.Dispose</c> not disposing its canvases, or a canvas joining only when built after <c>Begin</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class FrameSessionReleasesCanvasesTests
{
    [SkippableFact]
    public void CE6664_ACanvasThatDrewInASession_IsDisposedWithIt_AlsoWhenItWasBuiltBeforeTheSession()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        using var world = Map3DTests.WorldWith(terrain);
        var layer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var canvas = new MapCanvas(input: null);   // ⭐ BEFORE Begin, as a rail's field initializer builds it
        using (var frame = UiFrameHarness.Begin(640, 400))
        {
            var two = new MapCamera();
            canvas.Camera = two;
            canvas.AddLayer(layer);
            var view = new MapViewSwitch(canvas, two);
            view.Set(true, animate: false);
            for (int i = 0; i < 200 && layer.TriangleCount == 0; i++) { frame.Step(() => { canvas.Update(1f / 30f); canvas.Draw(); }); System.Threading.Thread.Sleep(10); }
            Assert.True(layer.TriangleCount > 0, "the terrain mesh was built");
        }
        Assert.Equal(0, layer.TriangleCount);   // unloaded with the session
        Assert.Empty(canvas.Layers);
    }
}

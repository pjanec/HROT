using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Presentation.Raylib;
using Fdp.Toolkit.Diagnostics.Gizmos;
using GizmoMap.Network;
using Hrot.Editor.UiFrameRail;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐ <c>CE-6592</c> (docs/UX/DESIGN_Map_Interaction.md: <i>"the editors DO receive the cursor on a plain move"</i>) — the map terminal streams the pointer to a tool that
/// holds the input with NO button held. 📌 CE-18029 narrowed it to a held button: every placement ghost, its level hint and every pick preview then sat at the world origin.
/// </summary>
public sealed class HoverStreamTests
{
    private sealed class Still : IWindowHardware
    {
        public bool KeyDown(int key) => false;
        public bool KeyPressed(int key) => false;
        public bool KeyReleased(int key) => false;
        public int NextKeyPressed() => 0;
        public int NextCharPressed() => 0;
        public bool ButtonDown(int button) => false;
        public bool ButtonPressed(int button) => false;
        public bool ButtonReleased(int button) => false;
        public Vector2 MousePosition => new(100, 100);
        public Vector2 MouseDelta => Vector2.Zero;
        public Vector2 Wheel => Vector2.Zero;
        public void SetMousePosition(Vector2 position) { }
    }

    [SkippableFact]
    public void CE6592_AToolHoldingTheInput_GetsThePointer_WithNoButtonHeld()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var saved = WindowInput.Current;
        try
        {
            var input = new InputFrame(new Still());
            WindowInput.Current = input;
            var layer = new GizmoMap.Presentation.DebugGizmoLayer(null!);
            var capture = new[] { DebugPrimitive.MakeInputCaptureBinding(networkId: 7, subElementId: 0, exclusive: true, wantsRawInput: true) };
            var names = new StringInternMap();
            var seen = new List<Vector3>();
            var camera = new Camera2D { Zoom = 1f };
            using var frame = UiFrameHarness.Begin();
            input.Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: new Vector2(300, 200)));
            frame.Step(() =>
            {
                layer.HandleInput(capture, names, camera, (_, kind, at, _, _) =>
                {
                    if (kind == GizmoInteractionEventKind.DragUpdate) seen.Add(at);
                });
            });
            var moved = Assert.Single(seen);
            Assert.Equal(new Vector2(300, 200), new Vector2(moved.X, moved.Y));
        }
        finally { WindowInput.Current = saved; }
    }
}

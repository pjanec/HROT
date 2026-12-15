using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Fdp.Presentation.Raylib;
using Xunit;

namespace Hrot.Presentation.Tests.Input;

/// <summary>
/// ⭐⭐ CE-1994 / TI-2 (docs/DESIGN_Simulated_User_Input.md §5 U-R1, §7.1, §9) — the process's ONE input frame (<see cref="InputFrame"/>): injected events look like
/// hardware (edges and levels), merge with it, the queues are read once per frame, the position and held-key rules, 0 B per steady frame — and NOTHING in the
/// product reads raylib's keyboard / mouse except through it (user `2026-11-30`: <i>"nothing should read keyboard and mouse directly"</i>).
/// </summary>
public sealed class WindowInputTests
{
    private sealed class FakeHardware : IWindowHardware
    {
        public readonly HashSet<int> Down = new(), Pressed = new(), Released = new(), Buttons = new();
        public readonly Queue<int> Keys = new(), Chars = new();
        public Vector2 Position { get; set; } = new(10, 10);
        public Vector2 Delta { get; set; }
        public bool KeyDown(int key) => Down.Contains(key);
        public bool KeyPressed(int key) => Pressed.Contains(key);
        public bool KeyReleased(int key) => Released.Contains(key);
        public int NextKeyPressed() => Keys.Count > 0 ? Keys.Dequeue() : 0;
        public int NextCharPressed() => Chars.Count > 0 ? Chars.Dequeue() : 0;
        public bool ButtonDown(int button) => Buttons.Contains(button);
        public bool ButtonPressed(int button) => false;
        public bool ButtonReleased(int button) => false;
        public Vector2 MousePosition => Position;
        public Vector2 MouseDelta => Delta;
        public Vector2 Wheel => Vector2.Zero;
        public void SetMousePosition(Vector2 position) => Position = position;
    }

    private const int P = 80, B = 66;

    [Fact]
    public void AnInjectedPress_IsPressedAndDownOneFrame_ReleasedTheNext_ExactlyAsHardware()
    {
        var f = new InputFrame(new FakeHardware());
        f.PressKey(P);
        Assert.False(f.IsKeyDown(P));                                   // queued, not applied before the frame
        f.BeginFrame();
        Assert.True(f.IsKeyPressed(P)); Assert.True(f.IsKeyDown(P)); Assert.False(f.IsKeyReleased(P));
        f.BeginFrame();
        Assert.False(f.IsKeyPressed(P)); Assert.False(f.IsKeyDown(P)); Assert.True(f.IsKeyReleased(P));
        f.BeginFrame();
        Assert.False(f.IsKeyReleased(P));
        Assert.Equal(2, f.Applied);
    }

    [Fact]
    public void AClick_MovesFirst_PressesTheNextFrame_ReleasesTheOneAfter_SoACaptureJudgedAFrameBehindSeesThePointerThere()
    {
        var f = new InputFrame(new FakeHardware());
        f.Click(new Vector2(300, 200));
        f.BeginFrame();
        Assert.Equal(new Vector2(300, 200), f.MousePosition);
        Assert.Equal(new Vector2(290, 190), f.MouseDelta);              // the move's delta from the real pointer
        Assert.False(f.IsButtonDown(0));
        f.BeginFrame();
        Assert.True(f.IsButtonPressed(0)); Assert.True(f.IsButtonDown(0));
        Assert.Equal(Vector2.Zero, f.MouseDelta);
        f.BeginFrame();
        Assert.True(f.IsButtonReleased(0)); Assert.False(f.IsButtonDown(0));
        Assert.Equal(new Vector2(300, 200), f.MousePosition);           // held after the click
    }

    [Fact]
    public void CE4960_ADrag_PressesAtTheStart_HoldsWhileThePointerTravels_ReleasesAtTheEnd()
    {
        var f = new InputFrame(new FakeHardware());
        int span = f.Drag(new Vector2(100, 100), new Vector2(200, 300), button: 0, steps: 4, holdFrames: 0);
        Assert.Equal(7, span);
        f.BeginFrame();
        Assert.Equal(new Vector2(100, 100), f.MousePosition); Assert.False(f.IsButtonDown(0));
        f.BeginFrame();
        Assert.True(f.IsButtonPressed(0)); Assert.Equal(new Vector2(100, 100), f.MousePosition);   // pressed where the drag starts
        var seen = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < 4; i++) { f.BeginFrame(); Assert.True(f.IsButtonDown(0)); seen.Add(f.MousePosition); }   // held while it travels
        Assert.Equal(new Vector2(125, 150), seen[0]);
        Assert.Equal(new Vector2(200, 300), seen[3]);
        f.BeginFrame();
        Assert.True(f.IsButtonReleased(0)); Assert.False(f.IsButtonDown(0));
        Assert.Equal(new Vector2(200, 300), f.MousePosition);                                    // released at the end
    }

    /// <summary>⭐ CE-4978 (walk 5) — by default a drag HOLDS the press where it starts for <c>DefaultDragHoldFrames</c> before it travels (the map's pick answers a
    /// few frames after the press; a drag that moved at once grabbed nothing), and it ends with no button held. 🔴 Red-proof: the moves start right after the press ⇒ red.</summary>
    [Fact]
    public void CE4978_ADrag_HoldsThePressWhereItStarts_BeforeItTravels_AndLeavesNoButtonHeld()
    {
        var f = new InputFrame(new FakeHardware());
        int hold = InputFrame.DefaultDragHoldFrames;
        Assert.True(hold >= 1);
        int span = f.Drag(new Vector2(100, 100), new Vector2(200, 300), button: 0, steps: 4);
        Assert.Equal(7 + hold, span);
        f.BeginFrame();
        f.BeginFrame();
        Assert.True(f.IsButtonPressed(0));
        for (int i = 0; i < hold; i++) { f.BeginFrame(); Assert.True(f.IsButtonDown(0)); Assert.Equal(new Vector2(100, 100), f.MousePosition); }   // held, not moved
        f.BeginFrame();
        Assert.Equal(new Vector2(125, 150), f.MousePosition);                                    // then it travels
        for (int i = 0; i < 3; i++) f.BeginFrame();
        Assert.Equal(new Vector2(200, 300), f.MousePosition);
        f.BeginFrame();
        Assert.True(f.IsButtonReleased(0));
        f.BeginFrame();
        Assert.False(f.IsButtonDown(0));                                                         // nothing left held
    }

    [Fact]
    public void HardwareAndInjected_Merge_NeitherHidesTheOther()
    {
        var hw = new FakeHardware();
        var f = new InputFrame(hw);
        hw.Down.Add(B);
        f.HoldKey(P);
        f.BeginFrame();
        Assert.True(f.IsKeyDown(B));                                    // the person's key
        Assert.True(f.IsKeyDown(P));                                    // the agent's key
        hw.Buttons.Add(0);
        Assert.True(f.IsButtonDown(0));
    }

    [Fact]
    public void TheInjectedPosition_Holds_UntilTheRealMouseMoves_WithTheCursorFree_NeverWhileLocked()
    {
        var hw = new FakeHardware();
        var f = new InputFrame(hw);
        f.Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: new Vector2(50, 60)));
        f.BeginFrame();
        f.BeginFrame();
        Assert.True(f.PositionInjected);
        Assert.Equal(new Vector2(50, 60), f.MousePosition);
        f.CursorLocked = true; hw.Delta = new Vector2(3, 0);
        f.BeginFrame();
        Assert.True(f.PositionInjected);                                // a locked cursor's motion is look, not "the person took the pointer"
        f.CursorLocked = false;
        f.BeginFrame();
        Assert.False(f.PositionInjected);                               // ⭐ the real mouse moved: it takes the pointer back
        Assert.Equal(hw.Position, f.MousePosition);
    }

    [Fact]
    public void TheQueues_AreDrainedOncePerFrame_HardwareThenInjected_OneSharedCursor_AndTheFeedReadsThemWithoutPopping()
    {
        var hw = new FakeHardware();
        var f = new InputFrame(hw);
        hw.Keys.Enqueue(65); hw.Keys.Enqueue(66);
        hw.Chars.Enqueue('x');
        f.PressKey(67);
        f.Type("é");
        f.BeginFrame();
        Assert.Equal(new[] { 65, 66, 67 }, f.KeysPressedThisFrame.ToArray());
        Assert.Equal(new[] { 'x', (int)'é' }, f.CharsThisFrame.ToArray());
        Assert.Equal(65, f.GetKeyPressed()); Assert.Equal(66, f.GetKeyPressed()); Assert.Equal(67, f.GetKeyPressed()); Assert.Equal(0, f.GetKeyPressed());
        Assert.Equal(3, f.KeysPressedThisFrame.Length);                 // popping does not empty the feed's view
        Assert.Equal('x', f.GetCharPressed());
        f.BeginFrame();
        Assert.Equal(0, f.KeysPressedThisFrame.Length);
        Assert.Equal(0, f.GetKeyPressed());
    }

    [Fact]
    public void AHeldInjectedKey_IsReleasedAfterTheTimeout()
    {
        var f = new InputFrame(new FakeHardware()) { HeldKeyTimeout = TimeSpan.Zero };
        f.HoldKey(P);
        f.BeginFrame();
        Assert.True(f.IsKeyDown(P));
        System.Threading.Thread.Sleep(2);
        f.BeginFrame();
        Assert.False(f.IsKeyDown(P));
        Assert.True(f.IsKeyReleased(P));
    }

    [Fact]
    public void ABatchsDelays_AreRelativeToItsFirstFrame()
    {
        var f = new InputFrame(new FakeHardware());
        f.BeginFrame();
        f.PressKey(P, delay: 2);
        f.BeginFrame(); Assert.False(f.IsKeyDown(P));
        f.BeginFrame(); Assert.False(f.IsKeyDown(P));
        f.BeginFrame(); Assert.True(f.IsKeyPressed(P));
        Assert.Equal(f.Frame, f.LastAppliedFrame);
        Assert.Equal(SyntheticInputKind.KeyDown, f.LastApplied(1)[0].Event.Kind);
    }

    /// <summary>⭐ Hot path (CLAUDE.md, R-2084): the frame boundary and the reads allocate NOTHING in the steady state — idle, and while a press is applied.</summary>
    [Fact]
    public void TheFrameBoundaryAndTheReads_AllocateNothing_InTheSteadyState()
    {
        var f = new InputFrame(new FakeHardware());
        for (int i = 0; i < 10; i++) { f.PressKey(P); f.BeginFrame(); f.BeginFrame(); }   // warm (the pending array at its size)
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            if (i % 2 == 0) f.PressKey(P);
            f.BeginFrame();
            _ = f.IsKeyDown(P) | f.IsKeyPressed(P) | f.IsButtonDown(0);
            _ = f.MousePosition + f.MouseDelta + f.Wheel;
            while (f.GetKeyPressed() != 0) { }
            _ = f.KeysPressedThisFrame.Length + f.CharsThisFrame.Length;
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>
    /// ⭐⭐⭐ R-4 (user `2026-11-30`: <i>"nothing should read keyboard and mouse directly"</i>) — no product source reads raylib's keyboard / mouse except
    /// <see cref="RaylibHardware"/>, and no host starts ImGui through <c>rlImGui.Begin</c> (it reads raylib). ⭐ Allowed: the Windows click latch's three
    /// button reads (it compensates the HARDWARE's dropped clicks, before the frame). Demos and examples are not the product.
    /// 🔴 Red-proof (compiles): one retargeted read put back (<c>MapStatsOverlay</c>'s <c>Raylib.GetMousePosition()</c>) ⇒ red, naming the file and line.
    /// </summary>
    [Fact]
    public void NoProductSource_ReadsRaylibsKeyboardOrMouse_ExceptThroughTheOneInputFrame()
    {
        var root = Fdp.Testing.TestRepo.Root;
        var raw = new Regex(@"(?<![\w.])(?:Raylib_cs\.)?Raylib\.(IsKeyDown|IsKeyPressed|IsKeyReleased|IsKeyUp|IsKeyPressedRepeat|IsMouseButtonDown|IsMouseButtonPressed|IsMouseButtonReleased|IsMouseButtonUp|GetMousePosition|GetMouseDelta|GetMouseX|GetMouseY|GetMouseWheelMove|GetMouseWheelMoveV|GetKeyPressed|GetCharPressed)\b");
        var imguiBegin = new Regex(@"rlImGui\.Begin\s*\(");
        string[] roots = { "Hrot", "FDP/Engine", "FDP/Toolkits", "FDP/ExtDeps/GizmoMap/GizmoMap.Presentation" };
        var offenders = new List<string>();
        int scanned = 0;
        foreach (var r in roots)
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, r), "*.cs", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
                if (rel.Contains("/bin/") || rel.Contains("/obj/") || rel.Contains("Tests/") || rel.Contains(".Tests") || rel.Contains("/Examples/") || rel.Contains("UiFrameRail/UiFrameAbCompare")) continue;
                if (rel.EndsWith("Input/InputFrame.cs")) continue;   // RaylibHardware — THE one hardware reader
                scanned++;
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    var t = lines[i].TrimStart();
                    if (t.StartsWith("//") || t.StartsWith("*")) continue;
                    if (raw.IsMatch(lines[i]) && !(lines[i].Contains("IsMouseButtonDown(Raylib_cs.MouseButton.") && Latch(lines, i))) offenders.Add($"{rel}:{i + 1}: {t}");
                    if (imguiBegin.IsMatch(lines[i])) offenders.Add($"{rel}:{i + 1}: {t}");
                }
            }
        Assert.True(scanned > 1000, $"scanned only {scanned} files — the repo root is wrong");
        Assert.True(offenders.Count == 0, "direct raylib keyboard / mouse reads (route them through Fdp.Presentation.Raylib.WindowInput):\n" + string.Join("\n", offenders));

        static bool Latch(string[] lines, int i)
        {
            for (int j = Math.Max(0, i - 3); j <= i; j++) if (lines[j].Contains("clickLatch.Tick(")) return true;
            return false;
        }
    }
}

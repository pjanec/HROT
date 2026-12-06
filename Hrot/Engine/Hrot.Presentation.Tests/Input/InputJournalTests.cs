using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Presentation.Raylib;
using Xunit;

namespace Hrot.Presentation.Tests.Input;

/// <summary>
/// ⭐⭐ CE-1995 / TI-3 (docs/DESIGN_Simulated_User_Input.md §12, user `2026-11-30`: <i>"approved, build TI-3 with your leans"</i>) — the PLAYER'S INPUT journal on the one
/// input frame: the always-on flight recorder notes a person's edges and every injected event; a session; the JSON Lines file round-trips; a replay, paced by
/// frames, applies the SAME events frame for frame (the handoff's acceptance); another window size is refused; an exclusive replay mutes the person; 0 B per
/// steady frame with the recorder on.
/// </summary>
public sealed class InputJournalTests
{
    private sealed class Hw : IWindowHardware
    {
        public readonly HashSet<int> Down = new(), ButtonsPressed = new(), ButtonsReleased = new();
        public readonly Queue<int> Keys = new(), Chars = new();
        public Vector2 Position { get; set; } = new(10, 10);
        public float WheelY;
        public bool KeyDown(int key) => Down.Contains(key);
        public bool KeyPressed(int key) => false;
        public bool KeyReleased(int key) => false;
        public int NextKeyPressed() => Keys.Count > 0 ? Keys.Dequeue() : 0;
        public int NextCharPressed() => Chars.Count > 0 ? Chars.Dequeue() : 0;
        public bool ButtonDown(int b) => false;
        public bool ButtonPressed(int b) => ButtonsPressed.Contains(b);
        public bool ButtonReleased(int b) => ButtonsReleased.Contains(b);
        public Vector2 MousePosition => Position;
        public Vector2 MouseDelta => Vector2.Zero;
        public Vector2 Wheel => new(0, WheelY);
        public void SetMousePosition(Vector2 p) => Position = p;
    }

    private static (SyntheticInputKind, int, Vector2, float)[] Shape(IEnumerable<JournalEvent> events)
        => events.Select(e => (e.Kind, e.Code, e.Position, e.Wheel)).ToArray();

    /// <summary>⭐ The flight recorder notes a PERSON'S edges (a key down via raylib's queue and its release, a button, the pointer's move, the wheel, a character)
    /// and every INJECTED event, each with its frame and source. 🔴 Red-proof (compiles): <c>NoteHardware</c> not called ⇒ no person event ⇒ red.</summary>
    [Fact]
    public void TheFlightRecorder_NotesThePersonsEdgesAndTheInjectedEvents()
    {
        var hw = new Hw();
        var f = new InputFrame(hw, new InputJournal());
        f.BeginFrame();                                                        // the pointer's first position is known, not a move
        hw.Keys.Enqueue(66); hw.Down.Add(66); hw.Chars.Enqueue('b');
        f.BeginFrame();
        hw.Down.Remove(66); hw.ButtonsPressed.Add(0); hw.Position = new Vector2(40, 50); hw.WheelY = 1;
        f.PressKey(80);
        f.BeginFrame();
        var e = f.Journal!.Dump();
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.KeyDown && x.Code == 66 && x.Frame == 2);
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.Char && x.Code == 'b');
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.KeyUp && x.Code == 66 && x.Frame == 3);
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.ButtonDown && x.Code == 0);
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.Move && x.Position == new Vector2(40, 50));
        Assert.Contains(e, x => x.Person && x.Kind == SyntheticInputKind.Wheel && x.Wheel == 1f);
        Assert.Contains(e, x => !x.Person && x.Kind == SyntheticInputKind.KeyDown && x.Code == 80);
        Assert.DoesNotContain(e, x => x.Frame == 1);                           // nothing happened on the first frame
    }

    /// <summary>⭐⭐ The handoff's acceptance: a session of injected input (a key, a click, text) written to the file and REPLAYED into a fresh frame applies the SAME
    /// events, in the same frame offsets. 🔴 Red-proof (compiles): the replay's due test <c>&lt;=</c> → <c>&lt;</c> ⇒ every event a frame late ⇒ red.</summary>
    [Fact]
    public void ASessionWrittenAndReplayed_AppliesTheSameEvents_FrameForFrame()
    {
        var a = new InputFrame(new Hw(), new InputJournal());
        a.BeginFrame();
        a.Journal!.Start();
        a.PressKey(66);
        a.Click(new Vector2(300, 200), 1, delay: 2);
        a.Type("ok", delay: 5);
        a.Enqueue(new SyntheticInput(SyntheticInputKind.Wheel, Wheel: -2f, Delay: 6));
        for (int i = 0; i < 9; i++) a.BeginFrame();
        var session = a.Journal.Stop();
        Assert.Equal(8, session.Length);

        var path = Path.Combine(Path.GetTempPath(), "hrot-input-tests", Guid.NewGuid().ToString("N") + ".jsonl");
        try
        {
            JournalFile.Write(path, new JsonObject { ["viewport"] = new JsonArray(1280, 720) }, session);
            var (header, events) = JournalFile.Read(path);
            Assert.Equal(1, header["journal"]!.GetValue<int>());
            Assert.Equal(Shape(session), Shape(events));
            Assert.Equal(session.Select(e => e.Frame - session[0].Frame), events.Select(e => e.Frame));   // frame offsets from 0

            var b = new InputFrame(new Hw(), new InputJournal());
            b.BeginFrame();
            b.StartReplay(new JournalReplay(events));
            long armed = b.Frame + 1;                                           // the replay starts on the NEXT frame
            for (int i = 0; i < 9; i++) b.BeginFrame();
            Assert.Null(b.Replay);                                              // done ⇒ cleared
            var applied = b.LastApplied(64);
            Assert.Equal(Shape(session), applied.Select(x => (x.Event.Kind, x.Event.Code, x.Event.Position, x.Event.Wheel)).ToArray());
            long a0 = session[0].Frame;
            Assert.Equal(session.Select(e => e.Frame - a0), applied.Select(x => x.Frame - armed));   // ⭐ frame for frame, from the frame it was armed — a uniformly late replay is red too
        }
        finally { try { File.Delete(path); } catch (IOException) { } }
    }

    /// <summary>⭐ §12 lean ③ — a journal from another window size is refused (both sizes named) unless forced; the same size passes.</summary>
    [Fact]
    public void AnotherWindowSize_IsRefused_UnlessForced()
    {
        var header = new JsonObject { ["viewport"] = new JsonArray(2200, 1200) };
        Assert.Null(JournalFile.ViewportRefusal(header, new Vector2(2200, 1200), force: false));
        var refused = JournalFile.ViewportRefusal(header, new Vector2(1600, 1000), force: false);
        Assert.Contains("2200 × 1200", refused);
        Assert.Contains("1600 × 1000", refused);
        Assert.Null(JournalFile.ViewportRefusal(header, new Vector2(1600, 1000), force: true));
    }

    /// <summary>⭐ §12 lean ② — a replay merges with the person by default; EXCLUSIVE mutes the hardware while it plays, and the hardware is heard again after.</summary>
    [Fact]
    public void AnExclusiveReplay_MutesThePerson_UntilItEnds()
    {
        var hw = new Hw();
        hw.Down.Add(65);
        var f = new InputFrame(hw, new InputJournal());
        f.BeginFrame();
        Assert.True(f.IsKeyDown(65));
        var events = new[] { new JournalEvent(0, 0, SyntheticInputKind.KeyDown, 66, default, 0, false), new JournalEvent(3, 0.05, SyntheticInputKind.KeyUp, 66, default, 0, false) };
        f.StartReplay(new JournalReplay(events, exclusive: true));
        f.BeginFrame();
        Assert.False(f.IsKeyDown(65));                                         // ⭐ the person muted
        Assert.True(f.IsKeyDown(66));                                          // the replay heard
        f.BeginFrame(); f.BeginFrame(); f.BeginFrame();
        Assert.Null(f.Replay);
        Assert.True(f.IsKeyDown(65));                                          // heard again
        f.StartReplay(new JournalReplay(events));
        f.BeginFrame();
        Assert.True(f.IsKeyDown(65) && f.IsKeyDown(66));                       // merged
    }

    /// <summary>⭐ Hot path (R-2084): the flight recorder is always on — a steady frame (nothing pressed) and a frame where the person's pointer moves allocate 0 B.</summary>
    [Fact]
    public void TheFlightRecorder_AllocatesNothing_PerFrame()
    {
        var hw = new Hw();
        var f = new InputFrame(hw, new InputJournal());
        for (int i = 0; i < 20; i++) { hw.Position = new Vector2(i, i); f.BeginFrame(); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 500; i++)
        {
            if (i % 2 == 0) hw.Position = new Vector2(i, 3);
            f.BeginFrame();
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(f.Journal!.Count >= 250);
    }
}

using System;
using System.Diagnostics;
using System.Numerics;
using Raylib_cs;

// ⭐ CE-1994 / TI-2 (docs/DESIGN_Simulated_User_Input.md §2, §9) — lives in GizmoMap.Presentation, the lowest raylib + ImGui assembly every host references
// (the ImGui feed and the gizmo layer live here or below Fdp.Presentation), beside ImGuiRenderer and in its namespace.
namespace Fdp.Presentation.Raylib;

/// <summary>What the hardware says — raylib in a window (<see cref="RaylibHardware"/>), a fake in a rail. Polled by raylib once per frame (in <c>EndDrawing</c>), so a
/// level or an edge read twice in one frame answers the same.</summary>
public interface IWindowHardware
{
    bool KeyDown(int key);
    bool KeyPressed(int key);
    bool KeyReleased(int key);
    /// <summary>Raylib's key-press QUEUE (destructive): the next key, 0 when empty.</summary>
    int NextKeyPressed();
    /// <summary>Raylib's character QUEUE (destructive): the next code point, 0 when empty.</summary>
    int NextCharPressed();
    bool ButtonDown(int button);
    bool ButtonPressed(int button);
    bool ButtonReleased(int button);
    Vector2 MousePosition { get; }
    Vector2 MouseDelta { get; }
    Vector2 Wheel { get; }
    void SetMousePosition(Vector2 position);
}

/// <summary>The real window (raylib).</summary>
public sealed class RaylibHardware : IWindowHardware
{
    public bool KeyDown(int key) => Raylib_cs.Raylib.IsKeyDown((KeyboardKey)key);
    public bool KeyPressed(int key) => Raylib_cs.Raylib.IsKeyPressed((KeyboardKey)key);
    public bool KeyReleased(int key) => Raylib_cs.Raylib.IsKeyReleased((KeyboardKey)key);
    public int NextKeyPressed() => Raylib_cs.Raylib.GetKeyPressed();
    public int NextCharPressed() => Raylib_cs.Raylib.GetCharPressed();
    public bool ButtonDown(int button) => Raylib_cs.Raylib.IsMouseButtonDown((MouseButton)button);
    public bool ButtonPressed(int button) => Raylib_cs.Raylib.IsMouseButtonPressed((MouseButton)button);
    public bool ButtonReleased(int button) => Raylib_cs.Raylib.IsMouseButtonReleased((MouseButton)button);
    public Vector2 MousePosition => Raylib_cs.Raylib.GetMousePosition();
    public Vector2 MouseDelta => Raylib_cs.Raylib.GetMouseDelta();
    public Vector2 Wheel => Raylib_cs.Raylib.GetMouseWheelMoveV();
    public void SetMousePosition(Vector2 position) => Raylib_cs.Raylib.SetMousePosition((int)position.X, (int)position.Y);
}

/// <summary>One synthetic input event. <see cref="Delay"/> = frames after the frame its batch is first applied in (a press is down at 0, up at 1).</summary>
public readonly record struct SyntheticInput(SyntheticInputKind Kind, int Code = 0, Vector2 Position = default, float Wheel = 0f, int Delay = 0);

public enum SyntheticInputKind : byte { KeyDown, KeyUp, ButtonDown, ButtonUp, Move, Wheel, Char }

/// <summary>An applied event, as <c>GET /ui/input</c> reports it.</summary>
public readonly record struct AppliedInput(long Frame, SyntheticInput Event);

/// <summary>
/// ⭐⭐⭐ <b>THE window's input, ONE per process</b> (CE-1994, <c>docs/DESIGN_Simulated_User_Input.md</c>): the hardware AND injected events, merged. ⛔ Nothing reads
/// raylib's keyboard or mouse except through this (user `2026-11-30`: <i>"nothing should read keyboard and mouse directly"</i>) — the providers
/// (<c>RaylibInputProvider</c>), the ImGui feed (<see cref="ImGuiInput"/>) and every former direct reader go through <see cref="WindowInput"/>, so a person and an
/// agent drive ONE input, in parallel, with the window hidden or shown.
/// <list type="bullet">
/// <item><b>Levels and edges:</b> hardware OR injected. An injected press is down for one frame and up the next — the edges exactly as hardware gives them.</item>
/// <item><b>The queues</b> (raylib's key-press and character queues are DESTRUCTIVE): drained ONCE in <see cref="BeginFrame"/> into this frame's lists, injected presses
/// and characters appended; <see cref="GetKeyPressed"/> / <see cref="GetCharPressed"/> pop ONE shared cursor (raylib's semantics, so two consumers still share the
/// queue as before), the ImGui feed reads the lists without popping.</item>
/// <item><b>The position</b> (§7.1): an injected move holds until the REAL mouse moves (a non-zero hardware delta while the cursor is free).</item>
/// <item><b>A held injected key</b> is released after <see cref="HeldKeyTimeout"/> (an agent that never sent the up).</item>
/// </list>
/// ⭐ Thread-safe <see cref="Enqueue"/> (any thread); everything else on the UI thread. ⛔ 0 B per steady frame (hot path, CLAUDE.md).
/// </summary>
public sealed class InputFrame
{
    public const int MaxKeys = 512, MaxButtons = 8, QueueCapacity = 64, LogCapacity = 128;
    /// <summary>§7.1 — an injected key held this long is released (5 s; a rail shortens it).</summary>
    public TimeSpan HeldKeyTimeout { get; set; } = TimeSpan.FromSeconds(5);

    private readonly IWindowHardware _hw;
    private readonly object _gate = new();
    private SyntheticInput[] _pending = new SyntheticInput[32];
    private int _pendingCount;

    private readonly bool[] _key = new bool[MaxKeys], _keyPrev = new bool[MaxKeys];
    private readonly long[] _keySince = new long[MaxKeys];
    private readonly bool[] _btn = new bool[MaxButtons], _btnPrev = new bool[MaxButtons];
    private bool _posHeld;
    private Vector2 _pos, _moveDelta, _wheel;
    private bool _movedThisFrame, _cursorLocked;

    private readonly int[] _keysPressed = new int[QueueCapacity], _chars = new int[QueueCapacity];
    private int _keysCount, _keysCursor, _charsCount, _charsCursor;

    private readonly AppliedInput[] _log = new AppliedInput[LogCapacity];
    private int _logNext;
    private long _logCount;

    // ⭐ CE-1995 / TI-3 — the journal (the flight recorder + a session), a replay, the person's hardware muted for an exclusive replay
    private JournalReplay? _replay;
    private bool _muted;
    private readonly ApplyEvent _apply;
    private readonly int[] _hwDown = new int[QueueCapacity];
    private int _hwDownCount;
    private Vector2 _lastHwPos;
    private bool _hwPosKnown;

    /// <summary>Applies one event (the replay's hand into the frame).</summary>
    internal delegate void ApplyEvent(in SyntheticInput e);

    public InputFrame(IWindowHardware hardware, InputJournal? journal = null)
    {
        _hw = hardware ?? throw new ArgumentNullException(nameof(hardware));
        Journal = journal;
        _apply = Apply;   // ⭐ one delegate, made once: the replay's feed allocates nothing per frame
    }

    /// <summary>⭐ CE-1995 — the input journal (null: none). The process's frame has one, always on (the flight recorder, §12 lean ④).</summary>
    public InputJournal? Journal { get; set; }
    /// <summary>⭐ CE-1995 — the replay playing, or null.</summary>
    public JournalReplay? Replay => _replay;
    /// <summary>⭐ CE-1995 — the person's hardware is muted (an exclusive replay).</summary>
    public bool HardwareMuted => _muted;

    /// <summary>⭐ CE-1995 — plays <paramref name="replay"/> from the next frame (a running one is replaced).</summary>
    public void StartReplay(JournalReplay replay) { _replay = replay; _muted = replay.Exclusive; }

    /// <summary>⭐ CE-1995 — stops the replay (the hardware heard again).</summary>
    public void StopReplay() { _replay = null; _muted = false; }

    /// <summary>Frames begun.</summary>
    public long Frame { get; private set; }
    /// <summary>Injected events still waiting (rails, <c>GET /ui/input</c>).</summary>
    public int Pending { get { lock (_gate) return _pendingCount; } }
    /// <summary>Injected events applied so far.</summary>
    public long Applied => _logCount;
    /// <summary>Whether an injected position holds the pointer now.</summary>
    public bool PositionInjected => _posHeld;
    /// <summary>The last frame an injected event was applied in, or −1.</summary>
    public long LastAppliedFrame { get; private set; } = -1;
    /// <summary>The cursor is locked (first person) — set by the provider's <c>SetCursorLocked</c>.</summary>
    public bool CursorLocked { get => _cursorLocked; set => _cursorLocked = value; }

    // ── injection (any thread) ──────────────────────────────────────────────────────────────

    /// <summary>Queues <paramref name="e"/>; applied at the start of the next frame (+ its <see cref="SyntheticInput.Delay"/>).</summary>
    public void Enqueue(in SyntheticInput e)
    {
        lock (_gate)
        {
            if (_pendingCount == _pending.Length) Array.Resize(ref _pending, _pending.Length * 2);   // growth only (a burst), never steady
            _pending[_pendingCount++] = e;
        }
    }

    /// <summary>A key press: down this frame, up the next.</summary>
    public void PressKey(int key, int delay = 0)
    {
        Enqueue(new SyntheticInput(SyntheticInputKind.KeyDown, key, Delay: delay));
        Enqueue(new SyntheticInput(SyntheticInputKind.KeyUp, key, Delay: delay + 1));
    }

    /// <summary>A key held until <see cref="ReleaseKey"/> (or the held-key timeout).</summary>
    public void HoldKey(int key, int delay = 0) => Enqueue(new SyntheticInput(SyntheticInputKind.KeyDown, key, Delay: delay));
    /// <summary>Releases a held key.</summary>
    public void ReleaseKey(int key, int delay = 0) => Enqueue(new SyntheticInput(SyntheticInputKind.KeyUp, key, Delay: delay));

    /// <summary>A click at <paramref name="at"/>: the move this frame, the button down the next, up the one after — so every reader that judges "is the pointer
    /// over a panel" (ImGui's capture, a frame behind) has seen the pointer there before the press.</summary>
    public void Click(Vector2 at, int button = 0, int delay = 0)
    {
        Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: at, Delay: delay));
        Enqueue(new SyntheticInput(SyntheticInputKind.ButtonDown, button, Delay: delay + 1));
        Enqueue(new SyntheticInput(SyntheticInputKind.ButtonUp, button, Delay: delay + 2));
    }

    /// <summary>⭐ A DRAG from <paramref name="from"/> to <paramref name="to"/> with <paramref name="button"/> held: the move to the start this frame, the button down
    /// the next, then <paramref name="steps"/> moves one frame apart along the line, and the button up the frame after the last — what a person's hand does,
    /// so a reader that needs the button held while the pointer travels (an ImGui drag-and-drop, a map drag, a gizmo handle) sees it. Returns the frames it spans.</summary>
    /// <param name="holdFrames">⭐ CE-4978 (walk 5) — frames the button stays down AT <paramref name="from"/> before the first move
    /// (<see cref="DefaultDragHoldFrames"/>; 0 = press and travel at once).</param>
    public int Drag(Vector2 from, Vector2 to, int button = 0, int steps = 10, int delay = 0, int holdFrames = DefaultDragHoldFrames)
    {
        if (steps < 1) steps = 1;
        if (holdFrames < 0) holdFrames = 0;
        Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: from, Delay: delay));
        Enqueue(new SyntheticInput(SyntheticInputKind.ButtonDown, button, Delay: delay + 1));
        for (int i = 1; i <= steps; i++)
            Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: Vector2.Lerp(from, to, i / (float)steps), Delay: delay + 1 + holdFrames + i));
        Enqueue(new SyntheticInput(SyntheticInputKind.ButtonUp, button, Delay: delay + 2 + holdFrames + steps));
        return steps + holdFrames + 3;
    }

    /// <summary>⭐ CE-4978 — the frames an injected drag holds the press before it moves. 📐 Measured live (tut-2): 0 already grabs a man, selected or not
    /// (the walk's failed drag was the squad's group, not the timing — CE-4977); 2 is a margin for a slow frame, not a measured need.</summary>
    public const int DefaultDragHoldFrames = 2;

    /// <summary>Text, one character per frame-batch (all applied in one frame: ImGui takes several characters a frame).</summary>
    public void Type(string text, int delay = 0)
    {
        foreach (var r in text.EnumerateRunes()) Enqueue(new SyntheticInput(SyntheticInputKind.Char, r.Value, Delay: delay));
    }

    /// <summary>The last applied events, oldest first (copied — a route's answer, not the hot path).</summary>
    public AppliedInput[] LastApplied(int max = 32)
    {
        int n = (int)Math.Min(Math.Min(max, LogCapacity), _logCount);
        var r = new AppliedInput[n];
        for (int i = 0; i < n; i++) r[i] = _log[((_logNext - n + i) % LogCapacity + LogCapacity) % LogCapacity];
        return r;
    }

    // ── the frame boundary (UI thread) ──────────────────────────────────────────────────────

    /// <summary>⭐ ONCE per process frame, before anything reads input (beside the click latch, at the loop's top): snapshots raylib's queues, applies the due
    /// injected events, ages the rest. 0 B.</summary>
    public void BeginFrame()
    {
        Frame++;
        Array.Copy(_key, _keyPrev, MaxKeys);
        Array.Copy(_btn, _btnPrev, MaxButtons);
        _keysCount = _keysCursor = _charsCount = _charsCursor = 0;
        _moveDelta = Vector2.Zero;
        _wheel = Vector2.Zero;
        _movedThisFrame = false;

        int k;
        var journal = Journal;
        while ((k = _hw.NextKeyPressed()) != 0)
        {
            if (_muted) continue;   // an exclusive replay: the person's key is drained, not heard
            if (_keysCount < QueueCapacity) _keysPressed[_keysCount++] = k;
            if (journal != null)
            {
                journal.Note(Frame, SyntheticInputKind.KeyDown, k, default, 0f, person: true);
                if (_hwDownCount < QueueCapacity) _hwDown[_hwDownCount++] = k;
            }
        }
        while ((k = _hw.NextCharPressed()) != 0)
        {
            if (_muted) continue;
            if (_charsCount < QueueCapacity) _chars[_charsCount++] = k;
            journal?.Note(Frame, SyntheticInputKind.Char, k, default, 0f, person: true);
        }
        if (journal != null && !_muted) NoteHardware(journal);

        // ⭐ CE-1995 — a replay's due events, paced by frames (§12 lean ①), applied as injected input — before this frame's own pending events
        if (_replay is { } replay)
        {
            replay.Feed(Frame, _apply);
            if (replay.Done) StopReplay();
        }

        lock (_gate)
        {
            int keep = 0;
            for (int i = 0; i < _pendingCount; i++)
            {
                var e = _pending[i];
                if (e.Delay > 0) { _pending[keep++] = e with { Delay = e.Delay - 1 }; continue; }
                Apply(e);
            }
            _pendingCount = keep;
        }

        // §7.1 — the REAL mouse moved (the cursor free) ⇒ it takes the pointer back
        if (_posHeld && !_movedThisFrame && !_cursorLocked && _hw.MouseDelta != Vector2.Zero) _posHeld = false;
        // §7.1 — an injected key held past the timeout is released
        long now = Stopwatch.GetTimestamp(), limit = (long)(HeldKeyTimeout.TotalSeconds * Stopwatch.Frequency);
        for (int i = 0; i < MaxKeys; i++) if (_key[i] && _keyPrev[i] && now - _keySince[i] > limit) _key[i] = false;
    }

    /// <summary>⭐ CE-1995 — the person's other edges, journaled: a key released, a button, the pointer's move, the wheel. Only keys the journal saw go down are
    /// asked about (a short list), so the steady frame costs a few reads and 0 B.</summary>
    private void NoteHardware(InputJournal journal)
    {
        for (int i = _hwDownCount - 1; i >= 0; i--)
        {
            int key = _hwDown[i];
            if (_hw.KeyDown(key)) continue;
            journal.Note(Frame, SyntheticInputKind.KeyUp, key, default, 0f, person: true);
            _hwDown[i] = _hwDown[--_hwDownCount];
        }
        for (int b = 0; b < 3; b++)
        {
            if (_hw.ButtonPressed(b)) journal.Note(Frame, SyntheticInputKind.ButtonDown, b, default, 0f, person: true);
            if (_hw.ButtonReleased(b)) journal.Note(Frame, SyntheticInputKind.ButtonUp, b, default, 0f, person: true);
        }
        var pos = _hw.MousePosition;
        if (!_hwPosKnown || pos != _lastHwPos)
        {
            if (_hwPosKnown) journal.Note(Frame, SyntheticInputKind.Move, 0, pos, 0f, person: true);
            _lastHwPos = pos;
            _hwPosKnown = true;
        }
        float wheel = _hw.Wheel.Y;
        if (wheel != 0f) journal.Note(Frame, SyntheticInputKind.Wheel, 0, default, wheel, person: true);
    }

    private void Apply(in SyntheticInput e)
    {
        Journal?.Note(Frame, e.Kind, e.Code, e.Position, e.Wheel, person: false);   // ⭐ CE-1995
        switch (e.Kind)
        {
            case SyntheticInputKind.KeyDown when (uint)e.Code < MaxKeys:
                if (!_key[e.Code]) { _key[e.Code] = true; _keySince[e.Code] = Stopwatch.GetTimestamp(); if (_keysCount < QueueCapacity) _keysPressed[_keysCount++] = e.Code; }
                break;
            case SyntheticInputKind.KeyUp when (uint)e.Code < MaxKeys: _key[e.Code] = false; break;
            case SyntheticInputKind.ButtonDown when (uint)e.Code < MaxButtons: _btn[e.Code] = true; break;
            case SyntheticInputKind.ButtonUp when (uint)e.Code < MaxButtons: _btn[e.Code] = false; break;
            case SyntheticInputKind.Move:
                _moveDelta += e.Position - (_posHeld ? _pos : _hw.MousePosition);
                _pos = e.Position; _posHeld = true; _movedThisFrame = true;
                break;
            case SyntheticInputKind.Wheel: _wheel.Y += e.Wheel; break;
            case SyntheticInputKind.Char: if (_charsCount < QueueCapacity) _chars[_charsCount++] = e.Code; break;
        }
        _log[_logNext] = new AppliedInput(Frame, e);
        _logNext = (_logNext + 1) % LogCapacity;
        _logCount++;
        LastAppliedFrame = Frame;
    }

    // ── the reads (raylib's names and meanings) ─────────────────────────────────────────────

    // ⭐ CE-1995 — an exclusive replay mutes the hardware (`!_muted && …`): the person's input is not heard while it plays
    public bool IsKeyDown(int key) => (!_muted && _hw.KeyDown(key)) || ((uint)key < MaxKeys && _key[key]);
    public bool IsKeyPressed(int key) => (!_muted && _hw.KeyPressed(key)) || ((uint)key < MaxKeys && _key[key] && !_keyPrev[key]);
    public bool IsKeyReleased(int key) => (!_muted && _hw.KeyReleased(key)) || ((uint)key < MaxKeys && !_key[key] && _keyPrev[key]);
    public bool IsButtonDown(int b) => (!_muted && _hw.ButtonDown(b)) || ((uint)b < MaxButtons && _btn[b]);
    public bool IsButtonPressed(int b) => (!_muted && _hw.ButtonPressed(b)) || ((uint)b < MaxButtons && _btn[b] && !_btnPrev[b]);
    public bool IsButtonReleased(int b) => (!_muted && _hw.ButtonReleased(b)) || ((uint)b < MaxButtons && !_btn[b] && _btnPrev[b]);
    public Vector2 MousePosition => _posHeld ? _pos : _hw.MousePosition;
    public Vector2 MouseDelta => (_muted ? Vector2.Zero : _hw.MouseDelta) + _moveDelta;
    public Vector2 Wheel => (_muted ? Vector2.Zero : _hw.Wheel) + _wheel;

    /// <summary>Raylib's key queue: the next key pressed this frame (hardware, then injected), 0 when none — one shared cursor, as raylib's own queue.</summary>
    public int GetKeyPressed() => _keysCursor < _keysCount ? _keysPressed[_keysCursor++] : 0;
    /// <summary>Raylib's character queue — one shared cursor.</summary>
    public int GetCharPressed() => _charsCursor < _charsCount ? _chars[_charsCursor++] : 0;
    /// <summary>This frame's pressed keys, without popping (the ImGui feed).</summary>
    public ReadOnlySpan<int> KeysPressedThisFrame => _keysPressed.AsSpan(0, _keysCount);
    /// <summary>This frame's characters, without popping (the ImGui feed).</summary>
    public ReadOnlySpan<int> CharsThisFrame => _chars.AsSpan(0, _charsCount);

    /// <summary>Puts the pointer at <paramref name="position"/> — the injected one too while it holds.</summary>
    public void SetMousePosition(Vector2 position)
    {
        if (_posHeld) _pos = position;
        _hw.SetMousePosition(position);
    }
}

/// <summary>⭐ The process's ONE <see cref="InputFrame"/> (CE-1994). Built on first use over the real window; a rail swaps <see cref="Current"/>.</summary>
public static class WindowInput
{
    private static InputFrame? _current;

    /// <summary>The process's input. ⛔ Read raylib's keyboard / mouse through this, never <c>Raylib.Is*</c>.</summary>
    public static InputFrame Current
    {
        get => _current ??= new InputFrame(new RaylibHardware(), new InputJournal());   // ⭐ CE-1995 — the flight recorder, always on
        set => _current = value;
    }

    /// <summary>Whether a frame loop ever began a frame (a headless process: never).</summary>
    public static bool Running => _current is { Frame: > 0 };

    /// <summary>⭐ The frame loops call this ONCE per frame, before input is read (beside the click latch).</summary>
    public static void BeginFrame() => Current.BeginFrame();

    public static bool IsKeyDown(KeyboardKey key) => Current.IsKeyDown((int)key);
    public static bool IsKeyPressed(KeyboardKey key) => Current.IsKeyPressed((int)key);
    public static bool IsKeyReleased(KeyboardKey key) => Current.IsKeyReleased((int)key);
    public static bool IsMouseButtonDown(MouseButton b) => Current.IsButtonDown((int)b);
    public static bool IsMouseButtonPressed(MouseButton b) => Current.IsButtonPressed((int)b);
    public static bool IsMouseButtonReleased(MouseButton b) => Current.IsButtonReleased((int)b);
    public static Vector2 GetMousePosition() => Current.MousePosition;
    public static Vector2 GetMouseDelta() => Current.MouseDelta;
    public static float GetMouseWheelMove() => Current.Wheel.Y;
    public static Vector2 GetMouseWheelMoveV() => Current.Wheel;
    public static int GetKeyPressed() => Current.GetKeyPressed();
    public static int GetCharPressed() => Current.GetCharPressed();
    public static void SetMousePosition(Vector2 p) => Current.SetMousePosition(p);
}

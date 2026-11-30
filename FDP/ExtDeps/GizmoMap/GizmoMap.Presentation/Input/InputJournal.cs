using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;

namespace Fdp.Presentation.Raylib;

/// <summary>One journaled input: the frame it was applied in, seconds since the journal began, what it was, and whether a PERSON (the hardware) or an
/// injection (an agent, a scenario row, a replay) gave it.</summary>
public readonly record struct JournalEvent(long Frame, double Seconds, SyntheticInputKind Kind, int Code, Vector2 Position, float Wheel, bool Person);

/// <summary>
/// ⭐⭐ CE-1995 / TI-3 (docs/DESIGN_Simulated_User_Input.md §12, user `2026-11-30`: <i>"approved, build TI-3 with your leans"</i>) — <b>the input JOURNAL of the
/// one input frame</b>: every applied input — a person's (hardware edges, the pointer's moves, the wheel, typed characters) and every injected one.
/// <list type="bullet">
/// <item>⭐ <b>The flight recorder</b> (lean ④): ALWAYS on — the last <see cref="RingSeconds"/> in a preallocated ring of structs (0 B per frame), dumped on request
/// (<c>POST /ui/input/record {action:"dump"}</c>), because a bug is noticed after it happens. ⚠ The PLAYER'S INPUT only — never the world (the ECS recorder's
/// <c>.fdp</c> records that).</item>
/// <item>⭐ <b>A session</b>: <see cref="Start"/> … <see cref="Stop"/> keeps every event between them (a list that grows on a user action — not the steady frame).</item>
/// </list>
/// </summary>
public sealed class InputJournal
{
    /// <summary>⭐ lean ④ — the flight recorder's window.</summary>
    public const double RingSeconds = 120d;
    private readonly JournalEvent[] _ring;
    private int _next;
    private long _count;
    private readonly long _t0 = Stopwatch.GetTimestamp();
    private List<JournalEvent>? _session;

    /// <param name="capacity">ring slots — 2 minutes at 60 frames a second leaves ~4 events a frame (the steady frame notes none).</param>
    public InputJournal(int capacity = 32768) => _ring = new JournalEvent[capacity];

    /// <summary>Seconds since the journal began.</summary>
    public double Now => (Stopwatch.GetTimestamp() - _t0) / (double)Stopwatch.Frequency;
    /// <summary>Events noted so far (the ring keeps the newest <c>capacity</c>).</summary>
    public long Count => _count;
    /// <summary>Whether a session is recording.</summary>
    public bool Recording => _session != null;
    /// <summary>Events in the running session.</summary>
    public int SessionCount => _session?.Count ?? 0;

    /// <summary>Notes one applied event (0 B: a struct into the ring; the session list grows only while one records).</summary>
    public void Note(long frame, SyntheticInputKind kind, int code, Vector2 position, float wheel, bool person)
    {
        var e = new JournalEvent(frame, Now, kind, code, position, wheel, person);
        _ring[_next] = e;
        _next = (_next + 1) % _ring.Length;
        _count++;
        _session?.Add(e);
    }

    /// <summary>Starts a session (a running one restarts).</summary>
    public void Start() => _session = new List<JournalEvent>(1024);

    /// <summary>Ends the session and returns its events (empty when none ran).</summary>
    public JournalEvent[] Stop()
    {
        var r = _session?.ToArray() ?? Array.Empty<JournalEvent>();
        _session = null;
        return r;
    }

    /// <summary>The flight recorder: the ring's events of the last <paramref name="seconds"/>, oldest first.</summary>
    public JournalEvent[] Dump(double seconds = RingSeconds)
    {
        int n = (int)Math.Min(_count, _ring.Length);
        double from = Now - seconds;
        var r = new List<JournalEvent>(n);
        for (int i = 0; i < n; i++)
        {
            var e = _ring[((_next - n + i) % _ring.Length + _ring.Length) % _ring.Length];
            if (e.Seconds >= from) r.Add(e);
        }
        return r.ToArray();
    }
}

/// <summary>
/// ⭐ CE-1995 — the journal's FILE: JSON Lines, readable and diffable. Line 1 the header (<c>journal</c> version, <c>startedUtc</c>, the window's <c>viewport</c>,
/// what the host adds); then one line per frame that had input: <c>{"f": frame offset, "t": seconds, "e": [[kind, …, source]]}</c> — kinds <c>kd</c> / <c>ku</c>
/// (key), <c>bd</c> / <c>bu</c> (button), <c>mv</c> (x, y), <c>wh</c> (notches), <c>ch</c> (a code point); source <c>p</c> a person, <c>i</c> injected. Invariant numbers.
/// </summary>
public static class JournalFile
{
    public const int Version = 1;

    public static void Write(string path, JsonObject header, IReadOnlyList<JournalEvent> events)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var w = new StreamWriter(path, false, new UTF8Encoding(false));
        header["journal"] = Version;
        header["events"] = events.Count;
        w.WriteLine(header.ToJsonString());
        if (events.Count == 0) return;
        long f0 = events[0].Frame;
        double t0 = events[0].Seconds;
        for (int i = 0; i < events.Count;)
        {
            long frame = events[i].Frame;
            var sb = new StringBuilder();
            sb.Append("{\"f\":").Append((frame - f0).ToString(CultureInfo.InvariantCulture))
              .Append(",\"t\":").Append((events[i].Seconds - t0).ToString("0.###", CultureInfo.InvariantCulture)).Append(",\"e\":[");
            bool first = true;
            for (; i < events.Count && events[i].Frame == frame; i++)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append(Entry(events[i]));
            }
            w.WriteLine(sb.Append("]}").ToString());
        }
    }

    private static string Entry(in JournalEvent e)
    {
        string src = e.Person ? "\"p\"" : "\"i\"";
        string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        return e.Kind switch
        {
            SyntheticInputKind.KeyDown => $"[\"kd\",{e.Code},{src}]",
            SyntheticInputKind.KeyUp => $"[\"ku\",{e.Code},{src}]",
            SyntheticInputKind.ButtonDown => $"[\"bd\",{e.Code},{src}]",
            SyntheticInputKind.ButtonUp => $"[\"bu\",{e.Code},{src}]",
            SyntheticInputKind.Move => $"[\"mv\",{F(e.Position.X)},{F(e.Position.Y)},{src}]",
            SyntheticInputKind.Wheel => $"[\"wh\",{F(e.Wheel)},{src}]",
            _ => $"[\"ch\",{e.Code},{src}]",
        };
    }

    /// <summary>Reads a journal: its header and its events (frame offsets from 0).</summary>
    public static (JsonObject Header, JournalEvent[] Events) Read(string path)
    {
        using var r = new StreamReader(path, Encoding.UTF8);
        var header = JsonNode.Parse(r.ReadLine() ?? throw new InvalidDataException("an empty journal")) as JsonObject
                     ?? throw new InvalidDataException("the journal's first line is not its header");
        if (header["journal"]?.GetValue<int>() is not Version) throw new InvalidDataException($"not a version-{Version} input journal");
        var events = new List<JournalEvent>();
        string? line;
        while ((line = r.ReadLine()) != null)
        {
            if (line.Length == 0) continue;
            var o = (JsonObject)JsonNode.Parse(line)!;
            long f = o["f"]!.GetValue<long>();
            double t = o["t"]!.GetValue<double>();
            foreach (var x in (JsonArray)o["e"]!)
            {
                var a = (JsonArray)x!;
                string k = a[0]!.GetValue<string>();
                bool person = a[^1]!.GetValue<string>() == "p";
                events.Add(k switch
                {
                    "kd" => new JournalEvent(f, t, SyntheticInputKind.KeyDown, a[1]!.GetValue<int>(), default, 0f, person),
                    "ku" => new JournalEvent(f, t, SyntheticInputKind.KeyUp, a[1]!.GetValue<int>(), default, 0f, person),
                    "bd" => new JournalEvent(f, t, SyntheticInputKind.ButtonDown, a[1]!.GetValue<int>(), default, 0f, person),
                    "bu" => new JournalEvent(f, t, SyntheticInputKind.ButtonUp, a[1]!.GetValue<int>(), default, 0f, person),
                    "mv" => new JournalEvent(f, t, SyntheticInputKind.Move, 0, new Vector2(a[1]!.GetValue<float>(), a[2]!.GetValue<float>()), 0f, person),
                    "wh" => new JournalEvent(f, t, SyntheticInputKind.Wheel, 0, default, a[1]!.GetValue<float>(), person),
                    "ch" => new JournalEvent(f, t, SyntheticInputKind.Char, a[1]!.GetValue<int>(), default, 0f, person),
                    _ => throw new InvalidDataException($"an unknown entry '{k}' at frame {f}"),
                });
            }
        }
        return (header, events.ToArray());
    }

    /// <summary>⭐ lean ③ — a journal from another window size is refused (its clicks would land on other widgets: the docked panels do not scale), unless forced.
    /// Null when it fits.</summary>
    public static string? ViewportRefusal(JsonObject header, Vector2 current, bool force)
    {
        if (force || header["viewport"] is not JsonArray v || v.Count != 2) return null;
        static float Num(JsonNode n) => float.Parse(n.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture);   // an int or a float, parsed or built in memory
        var recorded = new Vector2(Num(v[0]!), Num(v[1]!));
        return recorded == current ? null
            : $"the journal was recorded in a {recorded.X:0} × {recorded.Y:0} window, this one is {current.X:0} × {current.Y:0} — its clicks would land elsewhere (force: true replays anyway).";
    }
}

/// <summary>
/// ⭐ CE-1995 — a journal played back INTO the input frame as injected input (§7.1: in parallel with a person, or <see cref="Exclusive"/>), paced by UI FRAMES
/// (lean ①): an event recorded <c>n</c> frames after the first is applied <c>n</c> frames after the replay was armed. A person's events become injected ones.
/// </summary>
public sealed class JournalReplay
{
    private readonly JournalEvent[] _events;
    private readonly long _first;
    private long _armedAt = -1;
    private int _cursor;

    public JournalReplay(JournalEvent[] events, bool exclusive = false)
    {
        _events = events;
        _first = events.Length > 0 ? events[0].Frame : 0;
        Exclusive = exclusive;
    }

    /// <summary>The person's hardware is muted while it plays (lean ②'s option).</summary>
    public bool Exclusive { get; }
    public int Total => _events.Length;
    public int Played => _cursor;
    public bool Done => _cursor >= _events.Length;

    /// <summary>Called by the input frame at each frame start, before its own pending events: applies this frame's due events through <paramref name="apply"/>.</summary>
    internal void Feed(long frame, InputFrame.ApplyEvent apply)
    {
        if (_armedAt < 0) _armedAt = frame;
        long due = frame - _armedAt + _first;
        while (_cursor < _events.Length && _events[_cursor].Frame <= due)
        {
            ref readonly var e = ref _events[_cursor++];
            apply(new SyntheticInput(e.Kind, e.Code, e.Position, e.Wheel));
        }
    }
}

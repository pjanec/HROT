using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using ImGuiNET;

namespace Fdp.Presentation.Raylib;

/// <summary>
/// ⭐⭐ CE-1994 / TI-2 §7.2 option A (docs/DESIGN_Simulated_User_Input.md, user `2026-11-30`: <i>"A first (or maybe only A as long as we can live with that)"</i>) —
/// <b>an ImGui widget by its ID PATH</b>, activated by ImGui itself: <c>"Window/Label"</c>, a <c>PushID</c> scope in between (<c>"Window/scope/Label"</c>, an integer
/// scope as <c>#3</c>), a child window by its name (<c>"Window/child/Label"</c>). The id is the one ImGui computes (the window's id seeds the label's hash, as
/// Dear ImGui's Test Engine addresses widgets); <c>igActivateItemByID</c> then activates it on the next frame as a navigation activation — a button pressed, a
/// checkbox toggled, a tree node opened, a text field put into editing. ⭐ No coordinates, ⭐ no <c>NavEnableKeyboard</c> (the map's arrows unchanged).
/// <para>⭐ Uses the internals the shipped native <c>cimgui</c> exports (ImGui.NET 1.91.6.1: <c>igImHashStr</c>, <c>igFindWindowByName</c>, <c>igActivateItemByID</c>,
/// <c>igFocusWindow</c>). ⚠ Limits (stated, §7.2): no listing (the caller knows the path); a widget not submitted on the next frame (a clipped row, a closed
/// header) is not activated — the answer is "requested". UI thread only, inside a running ImGui context.</para>
/// </summary>
public static unsafe class ImGuiElements
{
    private const string Lib = "cimgui";

    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern uint igImHashStr(byte* data, nuint size, uint seed);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern uint igImHashData(void* data, nuint size, uint seed);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr igFindWindowByName(byte* name);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern void igActivateItemByID(uint id);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern void igFocusWindow(IntPtr window, int flags);
    [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] private static extern void igFindHoveredWindowEx(System.Numerics.Vector2 pos, [MarshalAs(UnmanagedType.U1)] bool findFirstAndInAnyViewport, IntPtr* outHovered, IntPtr* outHoveredUnderMoving);

    /// <summary>The dock-space host every shell draws its panels into (<c>Program.cs</c>, <c>"##DockSpace"</c>): its central node is the MAP — the pointer
    /// over it is over the map, not over a panel.</summary>
    public const string DockSpaceHost = "##DockSpace";

    /// <summary>
    /// ⭐ CE-1994 (§6 R-2, §10) — the name of the ImGui window ImGui would hover at <paramref name="pos"/> (window pixels), or null over none: ImGui's own hover
    /// lookup (<c>FindHoveredWindowEx</c>, the rule <c>WantCaptureMouse</c> follows). A machine answer to "is the map covered here?". Reads the window's
    /// <c>Name</c> (imgui 1.91 <c>ImGuiWindow</c>: <c>Ctx</c>, then <c>Name</c> — measured by the rail). UI thread, inside a context.
    /// </summary>
    public static string? WindowAt(System.Numerics.Vector2 pos)
    {
        if (ImGui.GetCurrentContext() == IntPtr.Zero) return null;
        IntPtr hovered = IntPtr.Zero, under = IntPtr.Zero;
        igFindHoveredWindowEx(pos, false, &hovered, &under);
        if (hovered == IntPtr.Zero) return null;
        var name = *(byte**)((byte*)hovered + IntPtr.Size);
        return name == null ? null : Marshal.PtrToStringUTF8((IntPtr)name);
    }

    /// <summary>The panel covering the map at <paramref name="pos"/>: the hovered window when it is not the dock-space host (whose central node is the map), else null.</summary>
    public static string? PanelOver(System.Numerics.Vector2 pos)
        => WindowAt(pos) is { } name && !name.StartsWith(DockSpaceHost, StringComparison.Ordinal) ? name : null;

    /// <summary>A resolved path: the window it lives in and the item id.</summary>
    public readonly record struct Resolved(string Window, uint Id);

    /// <summary>Hashes <paramref name="text"/> as ImGui does (<c>ImHashStr</c>, <c>###</c> handling included).</summary>
    public static uint Hash(string text, uint seed)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* p = bytes) return igImHashStr(p, (nuint)bytes.Length, seed);
    }

    /// <summary>Hashes an integer scope as <c>PushID(int)</c> does.</summary>
    public static uint Hash(int value, uint seed) => igImHashData(&value, (nuint)sizeof(int), seed);

    /// <summary>Whether a window of this exact (full) name exists.</summary>
    public static bool WindowExists(string name) => Window(name) != IntPtr.Zero;

    /// <summary>
    /// ⭐⭐ CE-18000 (docs/DESIGN_Simulated_User_Input.md §7.2a) — registers a source of addressable ImGui window names, so a miss can SAY
    /// them instead of leaving the caller to read engine source for a <c>##id</c>.
    /// <para>⚠ <b>Best effort, never exhaustive.</b> ImGui.NET exports no enumeration (<c>igFindWindowByName</c> only looks one up), and
    /// reading <c>ImGuiContext.Windows</c> by offset was rejected in §7.2a. ⛔ An absence here is never evidence that a window is closed.</para>
    /// <para>⭐ ONE registry, filled BY CONSTRUCTION: the window manager registers its open managed windows from its constructor, the one
    /// picker factory registers the open picker — ⛔ not each host remembering to wire it.</para>
    /// </summary>
    public static void AddWindowNameSource(Func<IEnumerable<WindowName>> source)
    {
        if (source is null) return;
        lock (_windowNameLock) { if (!_windowNameSources.Contains(source)) _windowNameSources.Add(source); }
    }

    /// <summary>⭐ CE-18000 — forgets every registered source (a rail's teardown; ⛔ never production).</summary>
    public static void ClearWindowNameSources() { lock (_windowNameLock) _windowNameSources.Clear(); }

    // ⚠ A window manager is CONSTRUCTED on whatever thread its host runs on — the frame rails build several on pool threads
    //   (CE-1039) — so registration is locked. ⛔ It is NOT a hot path: a source is added once per host, and the list is read
    //   only when a /ui/imgui call misses. ⭐ Reads take a snapshot so a registration mid-read cannot tear the enumeration.
    private static readonly object _windowNameLock = new();
    private static readonly List<Func<IEnumerable<WindowName>>> _windowNameSources = new();

    /// <summary>⭐ CE-18000 — every source's names, de-duplicated and ordered; a source that throws is skipped, never fatal.</summary>
    public static IReadOnlyList<WindowName> AddressableWindows()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var all = new List<WindowName>();
        Func<IEnumerable<WindowName>>[] sources;
        lock (_windowNameLock) sources = _windowNameSources.ToArray();
        foreach (var source in sources)
        {
            IEnumerable<WindowName> got;
            try { got = source() ?? Array.Empty<WindowName>(); }
            catch (Exception) { continue; }   // ⛔ one bad source must not blind the whole list
            foreach (var n in got)
                if (!string.IsNullOrEmpty(n.Name) && seen.Add(n.Name)) all.Add(n);
        }
        all.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        return all;
    }

    /// <summary>An addressable ImGui window name and where the host learned it (<c>"managed window"</c>, <c>"picker"</c>, …).</summary>
    public readonly record struct WindowName(string Name, string Source);

    /// <summary>⭐ CE-18000 — the message a window miss answers with: the name asked for, then the names the host knows, each with its source.</summary>
    public static string WindowMiss(string window)
    {
        var names = AddressableWindows();
        if (names.Count == 0)
            return $"No ImGui window named '{window}'. ⛔ No open window is reported on this host — either none is open, or no source is "
                 + "registered. The name is the window's TITLE plus its id (a managed window is 'Title###id', the asset picker is 'Title##picker').";
        var sb = new StringBuilder();
        sb.Append("No ImGui window named '").Append(window).Append("'. Open windows the host knows (BEST EFFORT — not exhaustive, so an absence here is not evidence): ");
        for (int i = 0; i < names.Count; i++)
        {
            if (i > 0) sb.Append(" · ");
            sb.Append('\'').Append(names[i].Name).Append("' (").Append(names[i].Source).Append(')');
        }
        return sb.ToString();
    }

    private static IntPtr Window(string name)
    {
        var bytes = Encoding.UTF8.GetBytes(name + "\0");
        fixed (byte* p = bytes) return igFindWindowByName(p);
    }

    /// <summary>Resolves <paramref name="path"/> to its window and item id, or says why not.</summary>
    /// <remarks>⚠ CE-18003: the path is SPLIT ON <c>/</c>, so an id that CONTAINS a slash (a picker folder's full path, <c>"A/B"</c>)
    /// cannot be written here — <c>PushID</c> hashes the whole string, this reads it as two scopes. ⭐ Use
    /// <see cref="Resolve(IReadOnlyList{string})"/> for those: the caller gives the segments already separated.</remarks>
    public static (Resolved? Resolved, string? Error) Resolve(string path)
        => Resolve(path.Split('/'));

    /// <summary>
    /// ⭐⭐ CE-18003 (docs/DESIGN_Simulated_User_Input.md §7.2a) — resolves ALREADY-SEPARATED segments: the window, then each
    /// <c>PushID</c> scope or child window, then the label.
    /// <para>⭐ Unambiguous by construction: a segment may contain <c>/</c>, which the string form cannot express. The picker panel
    /// publishes exactly these (<c>windowName</c>, a row's <c>activateScope</c>, its <c>activateLabel</c>).</para>
    /// </summary>
    public static (Resolved? Resolved, string? Error) Resolve(IReadOnlyList<string> segments)
    {
        if (ImGui.GetCurrentContext() == IntPtr.Zero) return (null, "No ImGui context (a headless host).");
        if (segments is null || segments.Count < 2) return (null, "A path is 'Window/…/Label' — at least a window and a label.");
        string window = segments[0];
        if (!WindowExists(window)) return (null, WindowMiss(window));
        uint seed = Hash(window, 0);
        for (int i = 1; i < segments.Count - 1; i++)
        {
            var s = segments[i];
            if (s.Length > 1 && s[0] == '#' && int.TryParse(s.AsSpan(1), out int n)) { seed = Hash(n, seed); continue; }
            uint id = Hash(s, seed);
            var child = $"{window}/{s}_{id:X8}";   // BeginChild's window name (imgui 1.91: "%s/%s_%08X")
            if (WindowExists(child)) { window = child; seed = Hash(child, 0); continue; }
            seed = id;                             // a PushID(string) scope
        }
        return (new Resolved(window, Hash(segments[segments.Count - 1], seed)), null);
    }

    /// <summary>Activates the widget at <paramref name="path"/> on the next frame (and focuses its window).</summary>
    public static (Resolved? Resolved, string? Error) Activate(string path)
        => Activate(path.Split('/'));

    /// <summary>⭐ CE-18003 — activates the widget named by already-separated <paramref name="segments"/> (a segment may contain <c>/</c>).</summary>
    public static (Resolved? Resolved, string? Error) Activate(IReadOnlyList<string> segments)
    {
        var (r, error) = Resolve(segments);
        if (r is not { } ok) return (null, error);
        Focus(ok.Window);
        igActivateItemByID(ok.Id);
        return (ok, null);
    }

    /// <summary>Focuses the window <paramref name="name"/> (then layer ① keys go to it).</summary>
    public static bool Focus(string name)
    {
        var w = Window(name);
        if (w == IntPtr.Zero) return false;
        igFocusWindow(w, 0);
        return true;
    }
}

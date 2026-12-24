using System.Numerics;

namespace NodeEditor.Core.Widgets;

/// <summary>
/// For RAILS only (like <see cref="FormGrid.ColumnWidthOf"/>): the screen rectangle of the kit's inner clickables as last drawn — popup menu rows, picker rows, a list row's handle / body / ⋮ — so a frame rail can click
/// them (the popups' windows are not reachable through ImGui.NET). A fixed array of 64 slots written with two <c>Vector2</c> stores: nothing is allocated, nothing in the product reads it.
/// </summary>
public static class KitProbe
{
    /// <summary>ListBlock's ⋮ menu rows: slot = the row's index (0 … 8).</summary>
    public const int MenuRow = 0;
    /// <summary>ListBlock's <i>Add ▾</i> kinds popup: slot = 16 + kind index.</summary>
    public const int KindRow = 16;
    /// <summary>EntityField's candidate rows: slot = 32 + row (first 8).</summary>
    public const int CandidateRow = 32;
    /// <summary>EntityField's entries: 48 = Pick on the map · 49 = By key · 50 = Clear · 51 = the search box.</summary>
    public const int Entry = 48;
    /// <summary>The LAST list row drawn by <c>ListBlock.ItemBegin</c>: 56 = handle · 57 = body · 58 = ⋮ button.</summary>
    public const int ListHandle = 56, ListBody = 57, ListMenuButton = 58;
    /// <summary>ChipRow: slots 40 … 46 = the first seven chips · 47 = the ⊕.</summary>
    public const int Chip = 40, ChipAdd = 47;
    /// <summary>The long list's header: 59 = filter box · 60 = ‹ · 61 = › · 62 = the ▸/▾ fold button.</summary>
    public const int HeaderFilter = 59, HeaderPrev = 60, HeaderNext = 61, HeaderFold = 62;

    /// <summary>The struct table's cells: 64 = the last text cell · 65 … 72 = flag chips · 73 = the nullable's set box · 74 = the last ↺ · 75 = the last show-on-map glyph.</summary>
    public const int TextCell = 64, FlagChip = 65, SetBox = 73, ResetMark = 74, ShowOnMap = 75;

    /// <summary>76 = the last entity field's chip (closed).</summary>
    public const int EntityChip = 76;

    /// <summary>77 = the last list / grid's <i>Add</i> chip.</summary>
    public const int ListAdd = 77;

    /// <summary>⭐ CE-4955 — 78 = the last location row's <i>Pick Map</i> button (a rail reads that it is not clipped at the panel's edge).</summary>
    public const int PickMap = 78;

    /// <summary>⭐ CE-4979 — 79 = the params form's <i>Pick sector on map</i> button.</summary>
    public const int PickSector = 79;

    private static readonly Vector4[] Rects = new Vector4[80];
    private static readonly bool[] Has = new bool[80];
    private static readonly int[] Frames = new int[80];

    /// <summary>
    /// ⭐⭐ CE-18020 — the frame a slot was last written in. 📌 Why: <c>Has[]</c> is NEVER cleared, so a slot drawn once stays forever and a
    /// caller cannot tell a chip drawn THIS frame from one drawn minutes ago in a panel that has since closed. ⛔ For a rail that never
    /// mattered (it draws and reads in the same frame); for <c>GET /ui/probe</c>, which an agent uses to decide WHERE TO CLICK, a stale slot
    /// is an invented affordance — measured on the Orders tab's <c>list.add</c>, where a click on the published point did nothing.
    /// <para>⭐ Stamped from ImGui's own frame counter at <see cref="Set"/>; 0 for a slot never drawn.</para>
    /// </summary>
    public static int FrameOf(int slot) => Frames[slot];

    /// <summary>⭐ CE-18020 — ImGui's frame counter, which this assembly can read directly (the kit draws ImGui widgets).</summary>
    public static int CurrentFrame => ImGuiNET.ImGui.GetFrameCount();

    public static void Set(int slot, Vector2 min, Vector2 max)
    {
        Rects[slot] = new Vector4(min.X, min.Y, max.X, max.Y); Has[slot] = true; Frames[slot] = ImGuiNET.ImGui.GetFrameCount();
    }

    public static bool TryGet(int slot, out Vector2 min, out Vector2 max)
    {
        var r = Rects[slot];
        min = new Vector2(r.X, r.Y); max = new Vector2(r.Z, r.W);
        return Has[slot];
    }

    public static Vector2 Center(int slot) => TryGet(slot, out var a, out var b) ? (a + b) * 0.5f : new Vector2(float.NaN, float.NaN);
}

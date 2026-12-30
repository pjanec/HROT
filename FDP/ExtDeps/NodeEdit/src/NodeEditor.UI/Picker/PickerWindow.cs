using ImGuiNET;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker.Layouts;
using System.Numerics;

namespace NodeEditor.UI.Picker;

/// <summary>
/// Internal concrete implementation of <see cref="IPickerRenderContext"/>.
/// </summary>
internal sealed class PickerRenderContext : IPickerRenderContext
{
    public required IIconProvider Icons { get; init; }
    public required IEditorTheme Theme { get; init; }
    public IReadOnlyList<int>? MatchPositions { get; set; }
}

/// <summary>
/// The single floating picker window. Shared across all picker invocations;
/// a new Open() call cancels the previous one.
/// </summary>
public sealed class PickerWindow
{
    // ── session ───────────────────────────────────────────────────────────────

    private bool _isOpen;
    private string _title    = "";
    private string _windowTitle = "##picker";   // ⭐ CE-4359 — built once per open (a concat per frame allocates)
    private PickerLayout _layout;
    private PickerSelectionMode _selectionMode;
    private Vector2? _screenPos;
    private CategoryNode? _categoryRoot;
    private bool _foldSingleChildFolders;
    private bool _showPreview;

    // ⭐ CE-4168 (AQ108 D26) — the opt-in extensions of the open request (all null/false for a classic picker).
    private bool _sidePaneOn;
    private float _paneWidth = 280f;
    private Action<PickerEntry, PickerPaneContext>? _drawPane;
    private bool _drawPaneAfterDefault;
    private Action<PickerEntry, PickerPaneContext>? _drawUnderHeader;
    private PickerPaneContext? _paneCtx;
    private PickerEntry? _paneEntryCached;
    private Func<PickerEntry?, object?>? _capturePaneState;
    private Action<PickerEntry?>? _drawFooterExtra;   // ⭐ CE-4953 — the footer extra: a row above the action buttons
    private IReadOnlyList<PickerAction>? _actions;
    private IReadOnlyList<PickerLayout>? _layoutChoices;

    // Entry-driven path (OpenFromRequest).
    private PickerEntry[]? _requestEntries;
    private System.Action<PickerResult>? _onPickResult;

    // Source-driven path (Open from IPickerRegistry).
    private IPickerSourceAdapter? _adapter;
    private IReadOnlyDictionary<string, object?>? _adapterContext;
    private System.Action<object>? _onPickRaw;
    private System.Action? _onCancel;

    private readonly PickerState _state = new();

    // ── services (injected by PickerRegistry) ─────────────────────────────────

    internal IIconProvider? Icons;
    internal IEditorTheme? Theme;

    /// <summary>⭐ CE-4098 — the Recent lists this window reads and pushes (a host swaps in its persisted store; default in-memory).</summary>
    internal RecentStore Recent { get => _state.Recent; set => _state.Recent = value ?? new RecentStore(); }

    /// <summary>⭐ CE-4168 (P1/P4) — the remembered layout choice and side-pane width per context (a host swaps in its persisted store; default in-memory).</summary>
    internal PickerViewStore View { get; set; } = new();

    /// <summary>⭐ CE-4168 (P5) — the shared lazy image cache of this window (a host swaps in one wired to its texture loader).</summary>
    internal PickerImageCache Images { get => _state.Images; set => _state.Images = value ?? new PickerImageCache(); }

    /// <summary>The layout the open picker draws now (after a P4 toggle) — for the headless rails.</summary>
    internal PickerLayout CurrentLayout => _layout;

    /// <summary>The window size the open picker asks for (a request's <c>DefaultSize</c>, else the layout's rule) — for the headless rails.</summary>
    internal Vector2 DefaultSizeForRail => GetDefaultSize();

    /// <summary>True when the open request shows the side pane — for the headless rails.</summary>
    internal bool SidePaneOn => _sidePaneOn;

    /// <summary>The side-pane width now — for the headless rails.</summary>
    internal float PaneWidth => _paneWidth;

    /// <summary>The session state — for the headless rails (PickerState is internal).</summary>
    internal PickerState State => _state;

    // ── size helpers ──────────────────────────────────────────────────────────

    private Vector2? _requestSize;   // ⭐ CE-4141 — PickerRequest.DefaultSize

    private Vector2 GetDefaultSize() => _requestSize ?? _layout switch
    {
        PickerLayout.Compact => new Vector2(320f, 360f),
        PickerLayout.Wide    => new Vector2(800f, 600f),
        PickerLayout.Grid    => new Vector2(600f, 500f),
        _                    => new Vector2(520f, 520f),
    };

    // ── open (entry-driven) ───────────────────────────────────────────────────

    /// <summary>Open the picker from a <see cref="PickerRequest"/>.</summary>
    public void Open(PickerRequest request, System.Action<PickerResult> onChosen)
    {
        Cancel(); // cancel any open session

        _title          = request.Title;
        _windowTitle    = request.Title + "##picker";
        _layoutChoices  = request.LayoutChoices is { Count: > 1 } ? request.LayoutChoices : null;
        _layout         = View.ResolveLayout(request.ContextKey, request.Layout, _layoutChoices);
        _selectionMode  = request.SelectionMode;
        _screenPos      = request.AnchorScreen;
        _categoryRoot   = request.CategoryRoot;
        _foldSingleChildFolders = request.FoldSingleChildFolders;
        _showPreview    = request.ShowPreview;
        _sidePaneOn     = request.ShowSidePane || request.DrawPane is not null;
        _requestSize    = request.DefaultSize;
        _paneWidth      = View.GetPaneWidth(request.ContextKey) ?? request.SidePaneWidth;
        _drawPane       = request.DrawPane;
        _drawPaneAfterDefault = request.DrawPaneAfterDefault;
        _drawUnderHeader = request.DrawUnderHeader;
        _capturePaneState = request.CapturePaneState;
        _drawFooterExtra = request.DrawFooterExtra;
        _actions        = request.Actions is { Count: > 0 } ? request.Actions : null;
        _actionLabels   = null;
        _requestEntries = request.ItemsProvider().ToArray();
        _adapter        = null;
        _adapterContext = null;
        _onPickResult   = onChosen;
        _onPickRaw      = null;
        _onCancel       = null;

        _hostSearch = false;
        _state.Reset(request.ContextKey, request.InitialQuery, request.SelectionMode);
        _state.Groups = request.GroupSidebar;
        if (!string.IsNullOrEmpty(request.InitialGroup)) _state.SelectedCategory = request.InitialGroup;
        _state.TileWidth = Math.Clamp(View.GetTileWidth(request.ContextKey) ?? PickerState.DefaultTileWidth,
                                      PickerState.MinTileWidth, PickerState.MaxTileWidth);
        _state.AllEntries = _requestEntries;
        _state.FolderOrder = request.FolderOrder;
        foreach (var f in View.GetOpenFolders(request.ContextKey)) _state.FolderOpen[f] = true;   // ⭐ CE-6694 — the path the user left open
        if (request.InitiallyOpenFolders is { } open) foreach (var f in open) _state.FolderOpen[f] = true;
        _state.KeepEntryOrder = request.KeepEntryOrder;
        _state.HideToggle = request.HideToggle;
        if (request.HideToggle is { } ht)
        {
            int hidden = 0;
            foreach (var e in _requestEntries) if (ht.Hides(e)) hidden++;
            _state.HideToggleText = ht.Label + " (" + hidden + ")"; _state.HideToggleLabel = _state.HideToggleText + "##picker_hidden";
        }
        _state.Refilter();
        if (!_state.ApplyInitialSelection(request.InitialSelectionId) && request.RecentFallback is { } fallback)   // ⭐ CE-6694
        {
            foreach (int i in _state.RecentFilteredIndices())
                if (fallback(_state.Filtered[i].Entry) && _state.ApplyInitialSelection(_state.Filtered[i].Entry.Id)) break;
        }

        _isOpen = true;
    }

    // ── open (source-driven from IPickerRegistry) ─────────────────────────────

    /// <summary>Open the picker using a registered <see cref="IPickerSourceAdapter"/>.</summary>
    internal void OpenFromAdapter(
        IPickerSourceAdapter adapter,
        string contextKey,
        Vector2 screenPos,
        System.Action<object> onPick,
        System.Action? onCancel,
        IReadOnlyDictionary<string, object?>? context)
    {
        Cancel(); // cancel any open session

        _adapter        = adapter;
        _adapterContext = context;
        _title          = adapter.Title;
        _windowTitle    = adapter.Title + "##picker";
        _layout         = adapter.PreferredLayout;
        _selectionMode  = adapter.SelectionMode;
        _screenPos      = screenPos;
        _categoryRoot   = null;
        _foldSingleChildFolders = false;
        _showPreview    = false;
        _sidePaneOn     = false;
        _requestSize    = null;
        _drawPane       = null;
        _capturePaneState = null;
        _drawFooterExtra = null;
        _actions        = null;
        _layoutChoices  = null;
        _requestEntries = null;
        _onPickRaw      = onPick;
        _onPickResult   = null;
        _onCancel       = onCancel;

        _hostSearch = false;
        _state.Reset(contextKey, "", adapter.SelectionMode);

        // For cheap/sync sources, pre-load items immediately.
        if (!adapter.IsAsync)
        {
            var items = adapter.Query("", context);
            _state.AllEntries = items.Select(it => new PickerEntry(
                it.Key, it.SearchText, it.Description, it.Category, null, null, it.Raw, it.IconKey)).ToArray();
            _state.Refilter();
        }

        _isOpen = true;
    }

    /// <summary>
    /// ⭐⭐ CE-18000 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the ImGui window NAME this picker draws under while it is open
    /// (<c>"{Title}##picker"</c>), or <c>null</c> when it is closed.
    /// <para>⚠ It is the full name, <c>##picker</c> included, because that — not the visible title — is what addresses the window
    /// (<c>igFindWindowByName</c>, and so every <c>/ui/imgui/*</c> route). A walking agent had no way to learn it but to read this file.</para>
    /// <para>⛔ A plain property on purpose: <c>NodeEditor.UI</c> references <c>NodeEditor.Core</c> and ImGui.NET only, and must gain no
    /// dependency on FDP diagnostics — the HROT side reads this and publishes it.</para>
    /// </summary>
    public string? OpenWindowName => _isOpen ? _windowTitle : null;

    /// <summary>⭐ CE-18000 — the picker's visible title while it is open (no <c>##picker</c>), or <c>null</c> when closed.</summary>
    public string? OpenTitle => _isOpen ? _title : null;

    // ── DrawFrame ─────────────────────────────────────────────────────────────

    /// <summary>Render the picker window. Call once per ImGui frame.</summary>
    public void DrawFrame()
    {
        if (!_isOpen) return;

        _state.Images.BeginFrame();
        _drawnButtons.Clear();   // ⭐ CE-18004 — rebuilt each frame from what is actually submitted
        var size = GetDefaultSize();
        ImGui.SetNextWindowSize(size, ImGuiCond.Appearing);

        if (_screenPos.HasValue)
        {
            // Clamp to viewport.
            var vp    = ImGui.GetMainViewport();
            var pos   = _screenPos.Value;
            var maxP  = vp.Pos + vp.Size - size;
            pos = Vector2.Clamp(pos, vp.Pos, maxP);
            ImGui.SetNextWindowPos(pos, ImGuiCond.Appearing);
        }

        var flags = ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings;

        bool windowOpen = true;
        bool visible    = ImGui.Begin(_windowTitle, ref windowOpen, flags);

        try
        {
            if (!windowOpen)
            {
                Cancel();
                return;
            }

            if (!visible)
            {
                return;
            }

            DrawContent();
        }
        finally
        {
            ImGui.End();
        }
    }

    // ── content ───────────────────────────────────────────────────────────────

    private void DrawContent()
    {
        // Lazily refilter when query changed.
        if (_state.SearchText != _state.LastQuery)
            _state.Refilter();

        DrawSearchBar();
        ImGui.Separator();
        DrawBody();
        ImGui.Separator();
        DrawFooter();
    }

    private void DrawSearchBar()
    {
        // ⭐ CE-4168 (P4) — the layout toggle sits at the right end of the search row.
        float toggleW = _layoutChoices is null ? 0f : LayoutToggleWidth();
        ImGui.SetNextItemWidth(-(toggleW > 0f ? toggleW + ImGui.GetStyle().ItemSpacing.X : 1f));

        if (_state.FocusSearchNextFrame)
        {
            ImGui.SetKeyboardFocusHere();
            _state.FocusSearchNextFrame = false;
        }

        float tickW = _state.HideToggle is null ? 0f : ImGui.CalcTextSize(_state.HideToggleText).X + ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X + ImGui.GetStyle().ItemSpacing.X;
        if (tickW > 0f) ImGui.SetNextItemWidth(-(toggleW > 0f ? toggleW + ImGui.GetStyle().ItemSpacing.X : 0f) - tickW);
        string buf = _state.SearchText;
        if (_hostSearch)   // ⭐ CE-4398 — a host's SetSearch (a rail's typing): the box shows it, disabled, until the picker is reopened — a focused box would hand back its own stale text
        {
            ImGui.BeginDisabled();
            ImGui.InputText("##picker_search", ref buf, 256);
            ImGui.EndDisabled();
        }
        else if (ImGui.InputText("##picker_search", ref buf, 256))
            _state.SearchText = buf;
        if (_state.HideToggle is not null)
        {
            ImGui.SameLine();
            bool show = _state.ShowHidden;
            if (ImGui.Checkbox(_state.HideToggleLabel, ref show)) { _state.ShowHidden = show; _state.Refilter(); }   // ⭐ CE-4359 — reveals the hidden entries
        }

        if (_layoutChoices is not null)
        {
            ImGui.SameLine();
            DrawLayoutToggle();
        }

        // ESC handled in footer / key polling.
    }

    // ── CE-4168 (P4) layout toggle ────────────────────────────────────────────

    /// <summary>The label of a layout in the toggle: thumbnails for Grid, a list for everything else.</summary>
    internal static string LayoutLabel(PickerLayout l) => l == PickerLayout.Grid ? "Thumbnails" : "List";

    private float LayoutToggleWidth()
    {
        float w = 0f;
        foreach (var c in _layoutChoices!) w += ImGui.CalcTextSize(LayoutLabel(c)).X + ImGui.GetStyle().FramePadding.X * 2f;
        return w + ImGui.GetStyle().ItemInnerSpacing.X * (_layoutChoices!.Count - 1);
    }

    private void DrawLayoutToggle()
    {
        for (int i = 0; i < _layoutChoices!.Count; i++)
        {
            var choice = _layoutChoices[i];
            bool active = choice == _layout;
            if (i > 0) ImGui.SameLine(0f, ImGui.GetStyle().ItemInnerSpacing.X);
            if (active)
                ImGui.PushStyleColor(ImGuiCol.Button, BuildRenderContext().Theme.SelectionAccent with { W = 0.55f });
            bool clicked = ImGui.Button(LayoutLabel(choice) + "##layout_" + choice);
            if (active) ImGui.PopStyleColor();
            if (clicked) SetLayout(choice);
        }
    }

    /// <summary>
    /// ⭐ CE-4168 (P4) — switches the open picker to <paramref name="layout"/> (one of the request's <see cref="PickerRequest.LayoutChoices"/>)
    /// and remembers it for this context. The current entry stays selected and is revealed in the new layout. False when not allowed.
    /// </summary>
    internal bool SetLayout(PickerLayout layout)
    {
        if (!_isOpen || _layoutChoices is null || !_layoutChoices.Contains(layout)) return false;
        if (layout == _layout) return true;
        _layout = layout;
        View.SetLayout(_state.ContextKey, layout);
        if (_state.CurrentEntry() is { } cur)
        {
            int idx = _state.Filtered.FindIndex(r => r.Entry.Id == cur.Id);
            _state.KeyboardFocusIndex = idx;
            _state.RevealCategory = cur.Category;
            _state.FocusLeafOnDraw = idx;
            _state.ScrollToFocus = true;
        }
        return true;
    }

    private void DrawBody()
    {
        var ctx = BuildRenderContext();
        if (!_sidePaneOn)
        {
            DrawLayout(ctx);
            return;
        }

        // ⭐ CE-4168 (P1) — the layout left, a draggable splitter, the pane right. The split's children end above the footer row,
        // so the layout inside reserves nothing more (PickerState.InSidePane).
        var style = ImGui.GetStyle();
        var avail = ImGui.GetContentRegionAvail();
        float height = Math.Max(avail.Y - ImGui.GetFrameHeightWithSpacing() * (_drawFooterExtra is not null && _actions is not null ? 2f : 1f), 40f);   // ⭐ CE-4953 — a footer extra is a second row
        const float splitterW = 6f;
        _paneWidth = ClampPaneWidth(_paneWidth, avail.X, splitterW);
        float leftW = Math.Max(avail.X - _paneWidth - splitterW, 40f);

        if (ImGui.BeginChild("##picker_split_left", new Vector2(leftW, height), ImGuiChildFlags.None))
        {
            _state.InSidePane = true;
            try { DrawLayout(ctx); }
            finally { _state.InSidePane = false; ImGui.EndChild(); }
        }
        else ImGui.EndChild();

        ImGui.SameLine(0f, 0f);
        ImGui.InvisibleButton("##picker_splitter", new Vector2(splitterW, height));
        if (ImGui.IsItemHovered() || ImGui.IsItemActive())
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEW);
        if (ImGui.IsItemActive())
            _paneWidth = ClampPaneWidth(_paneWidth - ImGui.GetIO().MouseDelta.X, avail.X, splitterW);
        if (ImGui.IsItemDeactivated())
            View.SetPaneWidth(_state.ContextKey, _paneWidth);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        float lx = (min.X + max.X) * 0.5f;
        ImGui.GetWindowDrawList().AddLine(new Vector2(lx, min.Y), new Vector2(lx, max.Y),
            ImGui.GetColorU32(ImGui.IsItemActive() ? ctx.Theme.SelectionAccent : ctx.Theme.TextMuted with { W = 0.4f }));

        ImGui.SameLine(0f, 0f);
        if (ImGui.BeginChild("##picker_side_pane", new Vector2(0f, height), ImGuiChildFlags.Borders))
        {
            try { DrawSidePane(ctx); }
            finally { ImGui.EndChild(); }
        }
        else ImGui.EndChild();
    }

    /// <summary>Pane width kept within [<see cref="MinPaneWidth"/>, 70 % of the body] so neither side can be dragged away.</summary>
    internal static float ClampPaneWidth(float width, float bodyWidth, float splitterWidth)
    {
        float max = Math.Max(MinPaneWidth, (bodyWidth - splitterWidth) * 0.7f);
        return Math.Clamp(width, MinPaneWidth, max);
    }

    internal const float MinPaneWidth = 160f;

    /// <summary>The entry the side pane shows: the focused tree leaf, else the keyboard-focused entry.</summary>
    private PickerEntry? PaneEntry()
    {
        int idx = _layout == PickerLayout.Tree ? TreeLayout.FocusedLeafIndex(_state) : _state.KeyboardFocusIndex;
        return idx >= 0 && idx < _state.Filtered.Count ? _state.Filtered[idx].Entry : null;
    }

    private void BuildPaneContext(PickerEntry entry, PickerRenderContext ctx, float width)
    {
        _paneEntryCached = entry;
        void UnderHeader() => _drawUnderHeader?.Invoke(entry, _paneCtx!);
        void DrawDefaultFor() => PickerPaneContent.DrawDefault(entry, ctx, _state.Images, _paneCtx!.Width, _drawUnderHeader is null ? null : UnderHeader);
        _paneCtx = new PickerPaneContext { Width = width, Theme = ctx.Theme, Icons = ctx.Icons, Images = _state.Images, DrawDefault = DrawDefaultFor };
    }

    private void DrawSidePane(PickerRenderContext ctx)
    {
        var entry = PaneEntry();
        if (entry is null)
        {
            PickerPaneContent.DrawMuted(ctx.Theme, "(no selection)");
            return;
        }

        float width = ImGui.GetContentRegionAvail().X;
        // ⭐ CE-4359 (HOT PATH) — the pane's context and its closures are rebuilt only when the entry or the width changes
        if (_paneCtx is null || !ReferenceEquals(_paneEntryCached, entry)) BuildPaneContext(entry, ctx, width);   // ⭐ CE-4359 — in its own method: a closure in THIS one would be allocated on every call, even the early return
        var pane = _paneCtx!;
        pane.Width = width;   // the width follows the splitter without a new context
        System.Action DrawDefault = pane.DrawDefault;
        if (_drawPane is null) { DrawDefault(); return; }

        if (_drawPaneAfterDefault) { DrawDefault(); ImGui.Separator(); }
        _drawPane(entry, pane);
    }

    private void DrawLayout(PickerRenderContext ctx)
    {
        DrawLayoutCore(ctx);
        if (_state.TileWidthChanged)
        {
            _state.TileWidthChanged = false;
            View.SetTileWidth(_state.ContextKey, _state.TileWidth);
        }
    }

    private void DrawLayoutCore(PickerRenderContext ctx)
    {
        switch (_layout)
        {
            case PickerLayout.Compact:
                CompactLayout.Draw(_state, ctx);
                break;

            case PickerLayout.Wide:
                WideLayout.Draw(_state, ctx);
                break;

            case PickerLayout.Grid:
                GridLayout.Draw(_state, ctx);
                break;

            case PickerLayout.Tree:
                TreeLayout.Draw(_state, ctx, _categoryRoot, _foldSingleChildFolders, _showPreview && !_sidePaneOn);
                break;

            default: // Standard
                StandardLayout.Draw(_state, ctx);
                break;
        }
    }

    private void DrawFooter()
    {
        HandleKeyboardNavigation();
        if (_actions is not null) _drawFooterExtra?.Invoke(_state.CurrentEntry());   // ⭐ CE-4953 — its OWN row above the buttons (the body reserved it)

        bool enterPressed = ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter);

        // Tree layout: Enter on a folder expands it (if collapsed) instead of confirming.
        if (enterPressed && _layout == PickerLayout.Tree && _state.VisualRows.Count > 0)
        {
            int tf = _state.TreeFocusRow;
            if (tf >= 0 && tf < _state.VisualRows.Count)
            {
                var focusRow = _state.VisualRows[tf];
                if (focusRow.IsFolder)
                {
                    // Request expand via one-shot toggle (A16).
                    _state.PendingToggleFolderPath = focusRow.FolderPath;
                    _state.PendingToggleOpen = true;
                    enterPressed = false; // suppress confirm
                }
            }
        }

        // Architecturally modified: Enter universally confirms the picker
        // regardless of Single or Multi-Select mode.
        bool shouldConfirm;
        if (_actions is null)
        {
            bool okPressed = ImGui.Button("OK");
            RecordButton("OK", "OK", enabled: true);
            shouldConfirm = _state.Confirmed || okPressed || enterPressed;
        }
        else
        {
            // ⭐ CE-4168 (P3) — the request's actions replace OK; Enter / double-click take the default one.
            if (DrawActionButtons() is { } clicked)
            {
                Confirm(clicked);
                return;
            }
            shouldConfirm = _state.Confirmed || enterPressed;
        }

        if (shouldConfirm)
        {
            Confirm();
            return;
        }

        ImGui.SameLine();

        bool cancelPressed = ImGui.Button("Cancel");
        RecordButton("Cancel", "Cancel", enabled: true);
        if (cancelPressed || ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            Cancel();
            return;
        }

        if (_state.SelectedFilteredIndices.Count > 0)
        {
            ImGui.SameLine();
            int nSel = _state.SelectedFilteredIndices.Count;
            if (nSel != _selectedTextFor) { _selectedTextFor = nSel; _selectedText = nSel + " selected"; }   // ⭐ CE-4359 — cached per count
            ImGui.TextColored(BuildRenderContext().Theme.TextMuted, _selectedText);
        }
    }

    /// <summary>Draws the action buttons (disabled ones greyed with their reason as a tooltip); the id of the one clicked, else null.</summary>
    private int _selectedTextFor = -1; private string _selectedText = "";
    private string[]? _actionLabels; private string? _actionDefaultId;
    private string? DrawActionButtons()
    {
        string? clicked = null;
        var entry = _state.CurrentEntry();
        var theme = BuildRenderContext().Theme;
        // ⭐ CE-4359 (HOT PATH) — the button ids and the default are built once per open, not per frame
        if (_actionLabels is null || _actionLabels.Length != _actions!.Count)
        {
            _actionLabels = new string[_actions!.Count];
            for (int i = 0; i < _actionLabels.Length; i++) _actionLabels[i] = _actions[i].Label + "##act_" + _actions[i].Id;
            _actionDefaultId = (_actions.FirstOrDefault(a => a.IsDefault) ?? _actions[0]).Id;
        }
        var defaultId = _actionDefaultId!;
        for (int ai = 0; ai < _actions!.Count; ai++)
        {
            var a = _actions[ai];
            string? reason = a.DisabledReason?.Invoke(entry);
            bool isDefault = a.Id == defaultId;
            ImGui.BeginDisabled(reason is not null);
            if (isDefault) ImGui.PushStyleColor(ImGuiCol.Button, theme.SelectionAccent with { W = 0.6f });
            if (ImGui.Button(_actionLabels[ai])) clicked = a.Id;
            RecordButton(a.Label, _actionLabels[ai], enabled: reason is null);
            if (isDefault) ImGui.PopStyleColor();
            ImGui.EndDisabled();
            if (reason is not null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(reason);
                ImGui.EndTooltip();
            }
            ImGui.SameLine();
        }
        return clicked;
    }

    private void HandleKeyboardNavigation()
    {
        if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows | ImGuiFocusedFlags.RootWindow))
            return;

        // ── Tree layout: navigate visual rows (folders + leaves in DFS order) ──
        if (_layout == PickerLayout.Tree && _state.VisualRows.Count > 0)
        {
            HandleTreeKeyboardNavigation();
            return;
        }

        // ── ⭐ CE-4142: the gallery Grid moves over the tiles it DREW (arrows are 2-D) ──
        if (_layout == PickerLayout.Grid && _state.Groups is not null && _state.VisibleFiltered.Count > 0)
        {
            HandleGridKeyboardNavigation();
            return;
        }

        // ── Flat layouts (Standard/Compact/Wide/Grid): Filtered-index navigation ──
        int count = _state.Filtered.Count;
        if (count == 0) return;

        bool shift = ImGui.GetIO().KeyShift;

        if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            MoveFocus(-1, count, shift);
        else if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            MoveFocus(1, count, shift);
        else if (ImGui.IsKeyPressed(ImGuiKey.PageUp))
            MoveFocus(-10, count, shift);
        else if (ImGui.IsKeyPressed(ImGuiKey.PageDown))
            MoveFocus(10, count, shift);
        else if (ImGui.IsKeyPressed(ImGuiKey.Home))
            SetFocus(0, shift);
        else if (ImGui.IsKeyPressed(ImGuiKey.End))
            SetFocus(count - 1, shift);

        if (_state.SelectionMode != PickerSelectionMode.Single)
        {
            // Enter no longer toggles. Only Space manipulates the checklist state.
            if (ImGui.IsKeyPressed(ImGuiKey.Space))
            {
                // Target all highlighted rows, or just the focused one if no highlight span exists
                var targets = _state.HighlightedIndices.Count > 0
                    ? _state.HighlightedIndices
                    : new HashSet<int> { _state.KeyboardFocusIndex };

                // Intelligent batch toggle: if ANY target is unchecked, check them all. Otherwise uncheck all.
                bool anyUnchecked = targets.Any(idx => !_state.SelectedFilteredIndices.Contains(idx));

                foreach (var idx in targets)
                {
                    if (idx >= 0 && idx < count)
                    {
                        if (anyUnchecked)
                            _state.SelectedFilteredIndices.Add(idx);
                        else
                            _state.SelectedFilteredIndices.Remove(idx);
                    }
                }
            }
        }
    }

    private void HandleGridKeyboardNavigation()
    {
        var vis = _state.VisibleFiltered;
        int cols = Math.Max(1, _state.GridColumns);
        int pos = Math.Max(0, vis.IndexOf(_state.KeyboardFocusIndex));
        int next = pos;
        if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow)) next = pos - 1;
        else if (ImGui.IsKeyPressed(ImGuiKey.RightArrow)) next = pos + 1;
        else if (ImGui.IsKeyPressed(ImGuiKey.UpArrow)) next = pos - cols;
        else if (ImGui.IsKeyPressed(ImGuiKey.DownArrow)) next = pos + cols;
        else if (ImGui.IsKeyPressed(ImGuiKey.Home)) next = 0;
        else if (ImGui.IsKeyPressed(ImGuiKey.End)) next = vis.Count - 1;
        next = Math.Clamp(next, 0, vis.Count - 1);
        if (next != pos || !vis.Contains(_state.KeyboardFocusIndex)) SetFocus(vis[next], extendSelection: false);
    }

    private void HandleTreeKeyboardNavigation()
    {
        int count = _state.VisualRows.Count;
        if (count == 0) return;

        ref int focusRow = ref _state.TreeFocusRow;
        int oldFocusRow = focusRow;

        // ↑/↓ — move focus through visual rows.
        if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            focusRow = Math.Max(0, focusRow - 1);
        else if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            focusRow = Math.Min(count - 1, focusRow + 1);
        else if (ImGui.IsKeyPressed(ImGuiKey.PageUp))
            focusRow = Math.Max(0, focusRow - 10);
        else if (ImGui.IsKeyPressed(ImGuiKey.PageDown))
            focusRow = Math.Min(count - 1, focusRow + 10);
        else if (ImGui.IsKeyPressed(ImGuiKey.Home))
            focusRow = 0;
        else if (ImGui.IsKeyPressed(ImGuiKey.End))
            focusRow = count - 1;

        // One-shot scroll to the newly focused row (BATCH-52: only on keyboard focus change).
        if (focusRow != oldFocusRow)
            _state.ScrollToFocus = true;

        // → — request expand for focused folder (A16).
        if (ImGui.IsKeyPressed(ImGuiKey.RightArrow))
        {
            var row = _state.VisualRows[focusRow];
            if (row.IsFolder)
            {
                _state.PendingToggleFolderPath = row.FolderPath;
                _state.PendingToggleOpen = true;
            }
        }

        // ← — request collapse for focused folder (A16).
        if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow))
        {
            var row = _state.VisualRows[focusRow];
            if (row.IsFolder)
            {
                _state.PendingToggleFolderPath = row.FolderPath;
                _state.PendingToggleOpen = false;
            }
        }

        // Sync KeyboardFocusIndex from tree focus: mirror leaf's FilteredIndex
        // so the existing leaf highlight + default-confirm logic continues to work;
        // clear it when a folder is focused.
        SyncTreeFocusToLeaf();
    }

    private void SyncTreeFocusToLeaf()
    {
        if (_state.VisualRows.Count == 0) return;

        int tf = _state.TreeFocusRow;
        if (tf < 0 || tf >= _state.VisualRows.Count) return;

        var row = _state.VisualRows[tf];
        if (row.IsFolder)
        {
            _state.KeyboardFocusIndex = -1;
            if (_state.SelectionMode == PickerSelectionMode.Single)
                _state.SelectedFilteredIndices.Clear();
        }
        else
        {
            _state.KeyboardFocusIndex = row.FilteredIndex;
            if (_state.SelectionMode == PickerSelectionMode.Single)
            {
                _state.SelectedFilteredIndices.Clear();
                _state.SelectedFilteredIndices.Add(row.FilteredIndex);
            }
        }
    }

    private void MoveFocus(int delta, int count, bool extendSelection)
        => SetFocus(Math.Clamp(_state.KeyboardFocusIndex + delta, 0, count - 1), extendSelection);

    private void SetFocus(int idx, bool extendSelection)
    {
        if (_state.SelectionMode == PickerSelectionMode.Single)
        {
            _state.SelectedFilteredIndices.Clear();
            _state.SelectedFilteredIndices.Add(idx);
        }
        else
        {
            if (extendSelection)
            {
                // Anchor geometrically to the start of the Shift sequence
                int anchor = _state.SelectionAnchorIndex;
                int lo = Math.Min(anchor, idx);
                int hi = Math.Max(anchor, idx);
                _state.HighlightedIndices.Clear();
                for (int k = lo; k <= hi; k++)
                    _state.HighlightedIndices.Add(k);
            }
            else
            {
                // Establish a new anchor point
                _state.SelectionAnchorIndex = idx;
                _state.HighlightedIndices.Clear();
                _state.HighlightedIndices.Add(idx);
            }
        }
        _state.KeyboardFocusIndex = idx;
        _state.ScrollToFocus = true;
    }

    // ── confirm / cancel ──────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ CE-4098 — the Recent section of the OPEN picker as <see cref="PickerEntry"/>s, last picked first: what a layout draws before
    /// any other row. Empty when the picker is closed.
    /// </summary>
    /// <summary>⭐ CE-4359 — the Tree layout's rows as last drawn (a rail's measurement): folders by their last path segment, leaves by name, each with its depth. Empty when closed.</summary>
    /// <summary>
    /// ⭐⭐ CE-18004 (docs/DESIGN_Simulated_User_Input.md §7.2a) — a footer button of the open picker, as last drawn.
    /// </summary>
    /// <param name="Label">What a PERSON reads (<c>OK</c>, <c>Cancel</c>, an action's label).</param>
    /// <param name="ActivateLabel">⭐ The widget's FULL ImGui label — an action's is <c>"{Label}##act_{Id}"</c>, which no caller could guess.</param>
    /// <param name="Enabled">False when the picker greys it (an action's <c>DisabledReason</c>); ⛔ activating a disabled button does nothing.</param>
    /// <param name="Rect">Its rectangle in window pixels (minX, minY, maxX, maxY).</param>
    public readonly record struct PickerButton(string Label, string ActivateLabel, bool Enabled, Vector4 Rect);

    private readonly List<PickerButton> _drawnButtons = new();

    /// <summary>
    /// ⭐⭐ CE-18007 — the id and name of the entry the picker considers CHOSEN right now (the selection, else the keyboard focus),
    /// or null when none is. ⛔ Without it a walker cannot tell "my click did not select" from "the confirm button did nothing".
    /// </summary>
    internal (string Id, string Name)? CurrentChoice()
        => _isOpen && _state.CurrentEntry() is { } e ? (e.Id, e.Name) : null;

    /// <summary>⭐ CE-18007 — the Tree layout's focused ROW index (the row a confirm would act on), or -1.</summary>
    internal int FocusedRow => _isOpen ? _state.TreeFocusRow : -1;

    /// <summary>
    /// ⭐⭐ CE-18014 — what the search box HOLDS, so a caller can tell an empty box from a dirty one.
    /// <para>⚠ <c>POST /ui/imgui/type</c> APPENDS, so without this a second search silently looks for both strings glued together
    /// (measured: <c>route</c> then <c>Route</c> searched <c>routeRoute</c> and listed nothing).</para>
    /// </summary>
    internal string SearchText => _isOpen ? _state.SearchText : "";

    /// <summary>⭐ CE-18014 — the layout in force (<c>Tree</c>, <c>Grid</c>, <c>Standard</c> …): the TREE rows are published only for Tree.</summary>
    internal string LayoutName => _isOpen ? _layout.ToString() : "";

    /// <summary>
    /// ⭐⭐ CE-18014 — the entries the current filter LISTS, in rank order, whatever the layout.
    /// <para>📌 The Tree rows cover the tree only; a Grid / Standard picker (the <i>Add Map Graphic</i> one) published nothing at all, so a
    /// walker could not see what it offered. ⛔ These carry no rectangle — they say WHAT is listed, not where it is drawn.</para>
    /// </summary>
    internal IReadOnlyList<(string Id, string Name, Vector4 Rect)> ListedEntries()
    {
        if (!_isOpen) return System.Array.Empty<(string, string, Vector4)>();
        var all = new List<(string, string, Vector4)>(_state.Filtered.Count);
        for (int i = 0; i < _state.Filtered.Count; i++)
        {
            var e = _state.Filtered[i].Entry;
            // ⭐ CE-18014 — the GRID layout records each tile's rectangle; other layouts leave it zero (the Tree publishes its own rows)
            var rect = default(Vector4);
            for (int t = 0; t < _state.TileRects.Count; t++)
                if (string.Equals(_state.TileRects[t].Id, e.Id, System.StringComparison.Ordinal)) { rect = _state.TileRects[t].Rect; break; }
            all.Add((e.Id, e.Name, rect));
        }
        return all;
    }

    /// <summary>⭐ CE-18004 — the footer buttons as last drawn; empty when the picker is closed.</summary>
    internal IReadOnlyList<PickerButton> Buttons() => _isOpen ? _drawnButtons : System.Array.Empty<PickerButton>();

    /// <summary>⭐ CE-18004 — records a button just submitted (its rect comes from ImGui), reusing the list: ⛔ no per-frame allocation.</summary>
    private void RecordButton(string label, string activateLabel, bool enabled)
    {
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        _drawnButtons.Add(new PickerButton(label, activateLabel, enabled, new Vector4(min.X, min.Y, max.X, max.Y)));
    }

    /// <summary>⭐ CE-18003 — the label <c>TreeRow.Draw</c> gives a folder row's tree node (shared by every tree in the app).</summary>
    public const string TreeRowActivateLabel = "##row";

    /// <summary>⭐ CE-18003 — the label the Tree layout gives an entry row's selectable.</summary>
    public const string EntryRowActivateLabel = "##sel";

    internal IReadOnlyList<PickerTreeRow> TreeRows()
    {
        var rows = new List<PickerTreeRow>(_state.VisualRows.Count);
        if (!_isOpen) return rows;
        foreach (var r in _state.VisualRows)
        {
            // ⭐⭐ CE-18003 — each row also carries HOW TO ACTIVATE IT: the ImGui PushID scope the row is drawn inside, and the widget's
            //   own label. ⛔ Neither is the display label: a folder is PushID(fullPath) + TreeNodeEx("##row") (TreeRow.Draw), an entry is
            //   PushID(entry.Id) + Selectable("##sel") below. A walker had to read this file to learn that; now it does not.
            //   ⚠ Two strings, never a list: this runs per frame while a picker is open and must not allocate per row (R-2084).
            if (r.IsFolder) { int slash = r.FolderPath.LastIndexOf('/'); rows.Add(new PickerTreeRow(true, slash < 0 ? r.FolderPath : r.FolderPath.Substring(slash + 1), r.Depth, r.FolderPath, TreeRowActivateLabel, r.Rect, r.ToggleX)); }
            else if (r.FilteredIndex >= 0 && r.FilteredIndex < _state.Filtered.Count) rows.Add(new PickerTreeRow(false, _state.Filtered[r.FilteredIndex].Entry.Name, r.Depth, _state.Filtered[r.FilteredIndex].Entry.Id, EntryRowActivateLabel, r.Rect, r.ToggleX));
        }
        return rows;
    }

    /// <summary>⭐ CE-4359 — selects entry <paramref name="id"/> as a click on its row does (a rail's stand-in); false when it is not listed.</summary>
    internal bool SelectEntry(string id)
    {
        if (!_isOpen || _state.Filtered.FindIndex(r => r.Entry.Id == id) < 0) return false;
        _state.ApplyInitialSelection(id);   // the same path the request's InitialSelectionId takes: its folders open, its row focused
        return true;
    }

    /// <summary>⭐ CE-4398 — types <paramref name="text"/> into the search box (a rail's stand-in); the next drawn frame refilters.</summary>
    internal void SetSearch(string text) { _state.SearchText = text; _hostSearch = true; }
    private bool _hostSearch;

    /// <summary>⭐ CE-4359 — opens the Tree folder at <paramref name="path"/> (a rail's stand-in for the click on its chevron).</summary>
    internal void ExpandFolder(string path) => _state.FolderOpen[path] = true;

    /// <summary>⭐ CE-4359 — the hide tick's state (the task picker's <i>Show tests and demos</i>) and how many entries the picker lists now.</summary>
    internal bool ShowHidden { get => _state.ShowHidden; set { _state.ShowHidden = value; _state.Refilter(); } }
    internal int ListedCount => _state.Filtered.Count;

    internal IReadOnlyList<PickerEntry> RecentSection()
        => _isOpen
            ? _state.RecentFilteredIndices().Select(i => _state.Filtered[i].Entry).ToList()
            : Array.Empty<PickerEntry>();

    /// <summary>
    /// ⭐ CE-4098 — confirms the entry <paramref name="id"/> exactly as OK / double-click / Enter would (same <see cref="Confirm"/>: a disabled
    /// entry never confirms; the pick is recorded in its kind's Recent list; the host's callback runs). False when the picker is closed or
    /// the entry is not listed — a headless rail's stand-in for the click.
    /// </summary>
    internal bool ConfirmEntry(string id, string? actionId = null)
    {
        if (!_isOpen) return false;
        int idx = _state.Filtered.FindIndex(r => r.Entry.Id == id);
        if (idx < 0) return false;
        _state.SelectedFilteredIndices.Clear();
        _state.SelectedFilteredIndices.Add(idx);
        _state.KeyboardFocusIndex = idx;
        _state.TreeFocusRow = -1;   // ⭐ CE-4359 — the click this stands in for moves the tree focus onto the leaf; a folder row in focus would only expand (Confirm's guard)
        Confirm(actionId);
        return !_isOpen;
    }

    /// <param name="actionId">⭐ CE-4168 (P3) — the footer action clicked; null = Enter / double-click ⇒ the request's default action.</param>
    private void Confirm(string? actionId = null)
    {
        // Tree layout guard: if the focused row is a folder, expand it instead of
        // confirming a wrong item (e.g. when user clicks OK while a folder is focused).
        if (_layout == PickerLayout.Tree && _state.VisualRows.Count > 0)
        {
            int tf = _state.TreeFocusRow;
            if (tf >= 0 && tf < _state.VisualRows.Count && _state.VisualRows[tf].IsFolder)
            {
                var path = _state.VisualRows[tf].FolderPath;
                _state.PendingToggleFolderPath = path;
                _state.PendingToggleOpen = true;
                return;
            }
        }

        // Default confirm (nothing selected): the focused item. Disabled entries never confirm; if ONLY
        // disabled ones were picked, stay open rather than return an empty choice.
        var selected = _state.ConfirmableSelection(out bool onlyDisabled);
        if (onlyDisabled)
        {
            _state.Confirmed = false;
            return;
        }

        // ⭐ CE-4168 (P3) — with actions, the confirm runs one of them; a disabled (or unknown) action never confirms.
        var action = PickerAction.Resolve(_actions, actionId, selected.FirstOrDefault()?.Entry, out bool blocked, out _);
        if (blocked)
        {
            _state.Confirmed = false;
            return;
        }

        // Update recent store (⭐ CE-4098: each entry's own kind list).
        _state.RecordPick(selected);
        RememberFolders();

        if (_onPickResult is not null)
        {
            var result = new PickerResult(selected.Select(r => r.Entry).ToArray())
            {
                ActionId  = action?.Id,
                PaneState = _capturePaneState?.Invoke(selected.FirstOrDefault()?.Entry),
            };
            _isOpen = false;
            _onPickResult(result);
        }
        else if (_onPickRaw is not null && selected.Count > 0)
        {
            var raw = selected[0].Entry.Tag;
            _isOpen = false;
            if (raw is not null) _onPickRaw(raw);
        }
        else
        {
            _isOpen = false;
        }
    }

    /// <summary>⭐ CE-6694 — a Tree picker remembers its open folders when it closes.</summary>
    private void RememberFolders()
    {
        if (_layout != PickerLayout.Tree) return;
        var open = new List<string>();
        foreach (var kv in _state.FolderOpen) if (kv.Value) open.Add(kv.Key);
        View.SetOpenFolders(_state.ContextKey, open);
    }

    private void Cancel()
    {
        if (!_isOpen) return;
        RememberFolders();
        _isOpen = false;
        _onCancel?.Invoke();
        _onPickResult?.Invoke(new PickerResult(Array.Empty<PickerEntry>()));
        _onPickResult = null;
        _onPickRaw    = null;
        _onCancel     = null;
        _adapter      = null;
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    // ⭐ CE-4359 (HOT PATH) — one context per (icons, theme), not one per call: a drawn frame allocates nothing
    private PickerRenderContext? _ctxCache;
    private PickerRenderContext BuildRenderContext()
    {
        var icons = Icons ?? NullIconProvider.Instance;
        var theme = Theme ?? DefaultPickerTheme.Instance;
        if (_ctxCache is null || !ReferenceEquals(_ctxCache.Icons, icons) || !ReferenceEquals(_ctxCache.Theme, theme))
            _ctxCache = new PickerRenderContext { Icons = icons, Theme = theme };
        _ctxCache.MatchPositions = null;
        return _ctxCache;
    }
}

// ── null-object helpers ───────────────────────────────────────────────────────

file sealed class NullIconProvider : IIconProvider
{
    public static readonly NullIconProvider Instance = new();
    public bool TryGet(string key, out IconHandle handle) { handle = default; return false; }
}

file sealed class DefaultPickerTheme : IEditorTheme
{
    public static readonly DefaultPickerTheme Instance = new();
    public Vector4 BackgroundColor         => new(0.12f, 0.12f, 0.12f, 1f);
    public Vector4 GridMinorColor          => new(0.2f, 0.2f, 0.2f, 1f);
    public Vector4 GridMajorColor          => new(0.3f, 0.3f, 0.3f, 1f);
    public Vector4 SelectionAccent         => new(0.26f, 0.59f, 0.98f, 1f);
    public Vector4 PrimarySelectionAccent  => new(0.26f, 0.59f, 0.98f, 1f);
    public Vector4 ErrorColor              => new(1f, 0.3f, 0.3f, 1f);
    public Vector4 WarningColor            => new(1f, 0.8f, 0.2f, 1f);
    public Vector4 TextDefault             => new(0.9f, 0.9f, 0.9f, 1f);
    public Vector4 TextMuted               => new(0.6f, 0.6f, 0.6f, 0.8f);
    public float NodeCornerRadius          => 4f;
    public float NodeBorderThickness       => 1.5f;
    public float NodeHeaderHeight          => 24f;
    public float PinGlyphSize              => 8f;
    public float WireThicknessExec         => 3f;
    public float WireThicknessData         => 2f;
    public Vector4 GetCategoryHeaderColor(NodeEditor.Primitives.NodeCategory c) => new(0.2f, 0.2f, 0.3f, 1f);
    public nint GetFontForSize(float targetPixelSize) => 0;
}

/// <summary>⭐ CE-4359 — one row of the Tree layout as last drawn.</summary>
/// <summary>
/// ⭐ CE-4359 — one row of the Tree layout as last drawn. ⭐⭐ CE-18003 adds the two strings that say how to CLICK it
/// (docs/DESIGN_Simulated_User_Input.md §7.2a): the ImGui <c>PushID</c> scope the row lives in and the widget's own label, so an
/// agent composes the activate path <c>window / scope / label</c> without reading engine source.
/// </summary>
/// <param name="IsFolder">A folder row rather than a pickable entry.</param>
/// <param name="Label">⭐ What a PERSON reads — ⛔ never the widget's id.</param>
/// <param name="Depth">Indent level, 0 at the root.</param>
/// <param name="ActivateScope">⭐ The <c>PushID</c> scope: a folder's FULL PATH, an entry's ID.</param>
/// <param name="ActivateLabel">⭐ The widget's label: <c>##row</c> for a folder, <c>##sel</c> for an entry.</param>
/// <param name="Rect">⭐⭐ CE-18004 — the row's rectangle in window pixels (minX, minY, maxX, maxY) as last drawn: where to CLICK it.</param>
/// <param name="ToggleX">⭐ A folder's chevron centre X (0 for an entry): clicking there opens or closes the folder, which a nav
/// activation cannot do.</param>
public readonly record struct PickerTreeRow(bool IsFolder, string Label, int Depth, string ActivateScope, string ActivateLabel,
    System.Numerics.Vector4 Rect, float ToggleX);

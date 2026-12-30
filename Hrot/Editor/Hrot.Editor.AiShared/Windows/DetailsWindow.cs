using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Fdp.Diagnostics.Contracts.Panels;
using Fdp.Presentation.WindowManager;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;

namespace Hrot.Editor.AiShared.Windows;

/// <summary>
/// ⭐⭐⭐ <b>U-obs-5 — this shell's OWN decision, dumped.</b> 📄 <c>docs/DESIGN_UI_Observability_Snapshot.md</c>
/// §Example.
///
/// <para>⚠ <b>Deliberately narrower than the chosen view's full paint</b> — the same limit
/// <see cref="DetailsViewWindow"/>'s conversion states: the content is delegated to an
/// <c>IDetailsViewInstance.Draw</c> with no returned model, a separate conversion (group 2). ⭐ What IS
/// this shell's own decision — which view is chosen, the whole offer set, the empty-state reason, the
/// toolbar affordances' visibility, and the resolved context's summary — is captured whole.</para>
/// </summary>
/// <summary>
/// ⭐⭐ CE-18010 (docs/DESIGN_Simulated_User_Input.md §7.2a) — one Details tab as last drawn: which view it chooses, and WHERE it is.
/// <para>📌 Why: an ImGui tab responds to a CLICK, not to a nav activation, so <c>POST /ui/imgui/activate</c> cannot switch a Details
/// view (measured on the T8a walk: activating <i>Crew &amp; cargo</i> answers ok and the view does not change). Without the rectangle a
/// walker cannot reach any tabbed form — and the carrier's <i>Crew &amp; cargo</i> form is where <i>Put aboard…</i> lives.</para>
/// </summary>
/// <param name="ViewId">The view this tab chooses (<c>form.crew</c>, <c>orders</c> …).</param>
/// <param name="Title">What a person reads on the tab.</param>
/// <param name="Selected">Whether it is the shown one.</param>
/// <param name="Enabled">False for a greyed tab (its reason is in <c>GreyedViews</c>).</param>
/// <param name="X">Left edge in window pixels.</param>
/// <param name="Y">Top edge.</param>
/// <param name="X2">Right edge.</param>
/// <param name="Y2">Bottom edge.</param>
public readonly record struct DetailsTabRect(string ViewId, string Title, bool Selected, bool Enabled,
    float X, float Y, float X2, float Y2);

/// <summary>
/// ⭐⭐ CE-18026 (docs/DESIGN_Simulated_User_Input.md §7.2a) — one FORM FIELD of the shown view, with its label and the rectangle its
/// control occupies.
/// <para>📌 Why: a form's controls are the editor's main way of changing anything (a scenario's fibre-optic share, a unit's attributes),
/// and until now an agent could read every VALUE and change none of them — nothing published where a field's slider or box is, and
/// <c>/ui/imgui/activate</c> does not work on a slider or an input (it works on a plain Button; measured CE-18020).</para>
/// <para>⭐⭐ The rectangles already EXISTED: <c>FormView.ItemRects</c> records them for the FIDELITY RAILS, but only while
/// <c>CaptureLayout</c> is set, which production never set. ⇒ this turns that flag on for the shown view and publishes what it records —
/// the seam law again, no new recording and ONE change for EVERY form (Unit · Scenario · Crew &amp; cargo · Weather · Shape).</para>
/// </summary>
/// <param name="Label">The field's label as a person reads it, e.g. <c>Fibre-optic drones (%)</c>.</param>
public readonly record struct DetailsFieldRect(string Label, float X, float Y, float X2, float Y2);

/// <summary>⭐ CE-18043 — a shown view that is no <c>FormView</c> but draws labelled controls adds their rectangles here, as last drawn (the Brain tab and its sections).</summary>
public interface IPublishesFieldRects
{
    void AddFieldRects(List<DetailsFieldRect> into);
}

public sealed record DetailsWindowPanelViewModel(
    string PanelId,
    string PanelKind,
    string? ChosenViewId,
    IReadOnlyList<string> OfferedViewIds,
    string? EmptyState,
    bool ShowsViewSwitch,
    bool ShowsFloatAndPin,
    Guid? AssetId,
    string? AssetName,
    string Perspective,
    string Mode,
    string Focus,
    int SelectionCount,
    int EntityCount,
    string Layout = "Tabs",
    IReadOnlyList<string>? GreyedViews = null,
    IReadOnlyList<DetailsTabRect>? Tabs = null,
    IReadOnlyList<DetailsFieldRect>? Fields = null) : IPanelViewModel   // ⭐ B-11 A7 — "viewId: reason" of each tab shown greyed; ⭐ CE-18010 — where each tab IS; ⭐ CE-18026 — where each FIELD is
{
    /// <inheritdoc/>
    public JsonNode Dump() => PanelDump.Of(this);
}

/// <summary>⭐ <c>BP-515</c> DS-1 (DESIGN_Details_Panel_View_Switching.md §8) — how the shell lays out its offered views.</summary>
public enum DetailsLayout
{
    /// <summary>One tab per view; the selected tab is the chosen view.</summary>
    Tabs,
    /// <summary>Every view in its own collapsing header, one under another.</summary>
    Stacked,
}

/// <summary>
/// ⭐⭐⭐ <b><c>L2.1</c> — THE DETAILS SHELL: one window, N views, chosen by a predicate.</b>
/// 📄 <c>DESIGN_Details_Panel_View_Switching.md</c> §4 *(<i>"⭐⭐⭐ grow this into
/// <c>DetailsWindow</c>"</i> — the measured verdict among three candidate shells)* · §2's
/// <c>classDiagram</c> *(<c>DetailsWindow o-- DetailsViewRegistry</c> · <c>o-- IDetailsContextSource</c>
/// · <c>*-- "0..1" IDetailsViewInstance</c>)* · §2b's four sequences · §6 <c>L2</c>.
///
/// <para>⭐⭐ <b>Was <c>AiDetailsWindow</c>.</b> 📌 §6 <c>L2.1</c> names the rename, and the old name is
/// now false: this is the shell for EVERY perspective, not an <i>"AI"</i> one. ⚠ The ImGui <b>id</b>
/// is unchanged *(<c>ai_details_&lt;suffix&gt;</c>)* — ⛔ it is persisted in saved layouts, and §5 is
/// explicit that a bare key rename <i>"silently resets layouts"</i>. ⇒ ⭐ the TYPE renames, the KEY does
/// not.</para>
///
/// <para>⭐⭐⭐ <b>What actually changed under the rename:</b> the window no longer decides WHAT to draw.
/// It asks a <see cref="DetailsViewRegistry"/> which views claim this frame's context, and a
/// <see cref="DetailsViewSelector"/> which of those to show. ⛔ 📌 <c>R-112</c> — <b>no
/// <c>AssetKind</c> switch</b>, which is the mistake §4 dissolves <c>RuntimeInspectorWindow</c> for.</para>
///
/// <para>⭐⭐ <b>It reads no store</b> — 📌 §2: <i>"only the workspace builds a context."</i> The context
/// arrives through <see cref="IDetailsContextSource"/>, which is also the ONLY thing that will
/// distinguish this window from <c>L4</c>'s float and pin *(<c>R-119</c>)*.</para>
///
/// <para>⭐⭐ <b>Both collaborators are CONSTRUCTOR arguments, not attach-later fields.</b> 📌 the
/// <c>2026-08-16</c> rule — <i>"a production caller that HAS a dependency must PASS it"</i>: the
/// registrar holds the registry, the store and the run-state source at the line where it builds this
/// window. ⛔ An <c>AttachShell(…)</c> setter would be a tenth silent default waiting to happen.</para>
///
/// <para>⚠ <b>The variables section is still hosted directly</b> *(<see cref="Variables"/>,
/// <see cref="ShowVariables"/>)* because the outline routes INTO it — ⭐ re-pointing that at the context
/// is <c>L3</c>'s job. ⛔ It is not a second draw path: the section is drawn only through the registry,
/// as <c>VariablesDetailsView</c>.</para>
/// </summary>
public sealed class DetailsWindow
    : ManagedWindow, IVariableDetailsHost, Variables.IVariableTableHost, Shell.IDetailsViewSource,
      Variables.IVariablePropertiesFormHost
{
    /// <summary>⭐ <c>U-obs-5</c> — THE KIND. ⛔ Local literal, not a <c>PanelIds</c> constant — adding a
    /// cross-host constant is a <c>PanelIds.cs</c> change, which the sweep's STOP-AND-REPORT list names
    /// explicitly; flagged in the final report rather than done unilaterally.</summary>
    internal const string Kind = Fdp.Diagnostics.Contracts.Panels.PanelIds.Details;

    // ────────────────────────────────────────────────────────────────────────────────────────────
    // ⭐⭐⭐ S1 — THE "PROPERTIES…" FORM, AS AN INJECTED DELEGATE.
    // ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐ <b>The host's custom Properties form, or <see langword="null"/> when this perspective has
    /// none.</b> 📌 <c>R-109</c>: Properties is a CUSTOM form, ⛔ not a StructEdit session, so the
    /// gesture binder cannot open one and the host that HAS one must.
    ///
    /// <para>⛔⛔ <b>A DELEGATE, and that is a reference-wall fact rather than a preference.</b>
    /// 📐 <c>VariablePropertiesModal</c> lives in <c>Hrot.Blueprints.Editor</c> and depends on
    /// <c>Hrot.Blueprints.Core.Compiler.Catalogs</c> — <b>ABOVE</b> this assembly *(§3's reference
    /// wall)*. ⇒ ⭐ the host supplies the form; this shell never learns what a blueprint type is.
    /// 📌 Exactly the shape <c>W4</c>'s <c>ResolveStagedField</c> and <c>L6.5</c>'s brain signal use,
    /// for the same reason.</para>
    ///
    /// <para>⚠ <b>Retired with <c>BlueprintDetailsWindow</c>:</b> that class implemented
    /// <see cref="Variables.IVariablePropertiesFormHost"/> directly and OWNED the modal. ⭐ The form
    /// itself did not move — only who holds the reference.</para>
    /// </summary>
    private Func<Variables.VariableRow, bool, bool>? _propertiesForm;

    /// <summary>
    /// ⭐⭐⭐ <b>Install this perspective's Properties form.</b> ⚠ Called even with <see langword="null"/>
    /// is <b>not</b> the contract — ⛔ a host with no form simply never calls this, and
    /// <see cref="HasPropertiesForm"/> is then honestly <c>false</c>.
    /// </summary>
    public void SetPropertiesForm(Func<Variables.VariableRow, bool, bool> form)
        => _propertiesForm = form ?? throw new ArgumentNullException(nameof(form));

    /// <summary>
    /// ⭐⭐⭐ <b>Does this shell actually have a form?</b> ⛔ Asked of the CONSTRUCTED object, which is the
    /// control the <c>2026-08-16</c> silent-default rule prescribes.
    ///
    /// <para>⚠⚠ <b>This replaces a TYPE test.</b> 📌 <c>TheDialogOpensOnEveryHostTests</c> used to ask
    /// <c>window is IVariablePropertiesFormHost</c>, which worked only while Blueprint had a
    /// <b>different window class</b>. ⭐ One shell for four perspectives makes the type test meaningless
    /// and this one strictly better: it reads what the composition root actually wired.</para>
    /// </summary>
    public bool HasPropertiesForm => _propertiesForm is not null;

    /// <inheritdoc/>
    /// <remarks>⭐ <c>false</c> when no form was installed — 📌 the interface's own contract: <i>"no host
    /// ⇒ the gesture opens nothing, and that is honest"</i>. ⛔ Never a dialog that does nothing.</remarks>
    public bool OpenVariableProperties(Variables.VariableRow row, bool editable)
        => _propertiesForm is { } form && form(row, editable);

    /// <summary>
    /// ⭐⭐ <b>Batch 100 (<c>100f</c>) — the row gestures this surface offers.</b>
    /// ⭐ An AUTHORING surface — the Details panel is where a designer edits a declaration.
    /// <para>⛔ Answered explicitly because <c>IVariableTableHost.Gestures</c> has
    /// <b>no default body</b> — 📌 <c>U-5</c>/<c>BP-230</c>: <i>"a default body is the
    /// interface volunteering to lie on an implementer's behalf."</i></para>
    /// </summary>
    public Hrot.Editor.AiShared.Variables.VariableTableGestures Gestures => Hrot.Editor.AiShared.Variables.VariableTableGestures.Default;

    private readonly VariableDetailsSection _variables;
    private readonly string                 _drawId;
    private readonly DetailsViewRegistry    _views;
    private readonly IDetailsContextSource  _context;
    private readonly DetailsViewSelector    _selector = new();

    /// <summary>⭐ <c>BP-515</c> DS-4 — the live instance of each DRAWN view: one in tabs, one per open header when stacked.</summary>
    private readonly Dictionary<string, IDetailsViewInstance> _instances = new(StringComparer.Ordinal);
    private string?               _instanceId;

    // ⭐ BP-515 DS-6 — a request for a view, pending until the view is offered; then the view to REVEAL on the next draw.
    private string? _requestedViewId;
    private int     _requestFramesLeft;
    private string? _revealViewId;
    // ⭐ BP-515 DS-2 — the tab ImGui last showed, so a choice changed from outside is pushed to the tab bar.
    private string? _shownTabId;

    /// <param name="id">Unique ImGui window id (e.g. <c>"ai_details_btree"</c>). ⚠ Persisted — see the
    /// class remarks on the rename.</param>
    /// <param name="owningPerspective">Perspective key — <c>"BTree"</c> or <c>"HSM"</c>.</param>
    /// <param name="formatter">
    /// ⭐ <b>The one value formatter</b>, shared with the standalone table and the Watch. ⛔ Building a
    /// second one here would be a second place to fix a rendering rule — 📌 <c>C8</c>/<c>BP-01</c>.
    /// </param>
    /// <param name="views">
    /// ⭐⭐ <b>This perspective's view catalogue</b> — §2's <c>DetailsWindow o-- DetailsViewRegistry</c>.
    /// ⚠ The SAME instance this window contributes its own descriptor to *(<c>L1.2</c>'s claim chain)*,
    /// so registration order does not matter: the registry is read at DRAW time, not here.
    /// </param>
    /// <param name="context">
    /// ⭐⭐ <b>Where this frame's context comes from</b> — <c>Live</c> for a docked shell.
    /// 📌 <c>R-119</c>: this argument is the whole difference between docked, float and pin.
    /// </param>
    /// <param name="columns">
    /// Defaults to <see cref="VariableTableColumns.Details"/>, the same set Blueprint's Details uses.
    /// </param>
    public DetailsWindow(
        string id,
        string owningPerspective,
        VariableValueFormatter formatter,
        DetailsViewRegistry views,
        IDetailsContextSource context,
        VariableTableColumns? columns = null)
        : base(id, "Details", owningPerspective, WindowScope.PerspectiveBound)
    {
        if (formatter is null) throw new ArgumentNullException(nameof(formatter));

        _views     = views   ?? throw new ArgumentNullException(nameof(views));
        _context   = context ?? throw new ArgumentNullException(nameof(context));
        _variables = new VariableDetailsSection(formatter, columns);
        _drawId    = $"{id}_variables";
        IsOpen     = false;

        // ⭐⭐⭐ U-obs-5 — DECLARED AT CONSTRUCTION, ALWAYS, ungated on CaptureEnabled.
        PanelSnapshot.DeclareInstrumented(Id);
    }

    /// <summary>
    /// ⭐ The hosted list. Exposed so a rail can assert on the CONSTRUCTED object rather than on
    /// whatever wired it — 📌 <c>R-67</c>.
    /// </summary>
    public VariableDetailsSection Variables => _variables;

    /// <summary>
    /// ⭐⭐⭐ <b><c>L1.3</c>/<c>L1.2</c> — this window CONTRIBUTES the variables view to its
    /// perspective's catalogue.</b> 📄 §6 <c>L1.3</c>
    /// *("<c>VariableDetailsSection</c> becomes the first descriptor")*.
    ///
    /// <para>⭐⭐ <b>The window declares it; the registrar's claim chain collects it</b> — 📌 §6
    /// <c>L1.2</c>: <i>"registration through the existing claim chain, ⛔ no new root argument"</i>
    /// *(<c>R-67</c>)*. ⇒ ⛔ <c>EditorSubsystem</c> gains nothing to forget.</para>
    ///
    /// <para>⚠ Read ONCE at registration, so this is a fresh descriptor over the SAME section — ⭐ the
    /// section stays the one the registrar wires with run-state, gestures and the live projection.</para>
    /// </summary>
    public IEnumerable<Shell.DetailsViewDescriptor> DetailsViews
    {
        get { yield return Shell.VariablesDetailsViewDescriptor.For(_variables); }
    }

    /// <summary>⭐ What the panel is currently showing, or null. A rail surface.</summary>
    public string? Heading => _variables.Heading;

    /// <summary>⭐ True when a list is shown; false means the empty arm draws instead.</summary>
    public bool ShowingVariables => _variables.HasContent;

    /// <inheritdoc/>
    /// <remarks>
    /// ⭐⭐ Forwarded from the hosted section, so the registrar's ONE attach loop reaches this table
    /// without knowing that a Details WINDOW hosts a Details SECTION — the same forwarding
    /// <c>BlueprintDetailsWindow</c> does. ⛔ Not a second table.
    /// </remarks>
    VariableTableControl? Variables.IVariableTableHost.VariableTable
        => ((Variables.IVariableTableHost)_variables).VariableTable;

    /// <inheritdoc/>
    /// <remarks>⭐ <c>W4</c> — forwarded for the same reason and by the same route as the table above.
    /// ⛔ Not a second model.</remarks>
    Variables.VariableTableModel? Variables.IVariableTableHost.TableModel
        => ((Variables.IVariableTableHost)_variables).TableModel;

    /// <inheritdoc/>
    /// <remarks>⭐ Row 58 — forwarded to the hosted list, which is what renders the Value column.</remarks>
    public void SetRunStateSource(Func<VariableRunState> runState)
        => _variables.SetRunStateSource(runState);

    /// <inheritdoc/>
    /// <remarks>
    /// ⭐⭐ 📌 <c>Q32</c> ruling 2 — <i>"selection routes"</i>. ⛔ A selection with no rows CLEARS the
    /// list rather than leaving a stale one beside an unrelated selection, exactly as on Blueprint.
    /// </remarks>
    public void ShowVariables(VariableOutlineSelection selection)
    {
        if (selection.HasRows) _variables.Show(selection);
        else                   _variables.Clear();
    }

    // ────────────────────────────────────────────────────────────────────────────────────────────
    // ⭐⭐⭐ L2.1 — THE FRAME. Everything the shell decides, as a VALUE.
    // ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐⭐ <b>What this window would draw right now</b> — context, chosen view, and the grey line if
    /// there is nothing to show.
    ///
    /// <para>⭐⭐ <b>This exists so <c>L2</c> is railable at all.</b> 📌 §6: <i>"every task's rail asserts
    /// on a store or a returned MODEL — the draw is unrailed by construction"</i> *(<c>R-21</c>/
    /// <c>R-62</c>)*. ⇒ <see cref="DrawClientArea"/> is a thin renderer over this, so a rail and the
    /// pixels cannot disagree about WHICH view is showing.</para>
    /// </summary>
    /// <param name="Context">⭐ This frame's context, from the source. ⛔ Never null.</param>
    /// <param name="Choice">⭐ §2b's state plus the whole <c>Rank</c>-ordered offer set.</param>
    /// <param name="EmptyState">
    ///   ⭐ The grey line, or <see langword="null"/> when a view is showing. ⚠ Non-null <b>exactly</b>
    ///   when <c>Choice.State == EmptyOffer</c> — 📌 <c>R-117</c>, and the reason it is a STRING here
    ///   rather than a <c>TextDisabled</c> call three frames away.
    /// </param>
    public readonly record struct DetailsFrame(
        DetailsContext            Context,
        DetailsViewSelector.Choice Choice,
        string?                   EmptyState);

    /// <summary>
    /// ⭐⭐ Resolve this frame. ⚠ Builds the context ONCE and asks the selector ONCE — ⛔ a second
    /// <c>Current()</c> inside the draw could see a different selection mid-frame and put a toolbar
    /// above a view it does not belong to.
    /// </summary>
    public DetailsFrame Frame()
    {
        var ctx    = _context.Current();
        var choice = _selector.Resolve(_views, ctx);
        return new DetailsFrame(
            ctx,
            choice,
            choice.State == DetailsViewSelector.Mode.EmptyOffer ? DetailsEmptyState.For(ctx) : null);
    }

    /// <summary>
    /// ⭐⭐ <b><c>L2.2</c> — the designer picked a view from the toolbar.</b> Exposed so the gesture is
    /// railable without ImGui *(the button is a draw; the CONSEQUENCE is this)*.
    /// </summary>
    public void Pick(DetailsContext context, string viewId) => _selector.Pick(context, viewId);

    /// <summary>⭐ <c>L2.2</c> — forget this context's pick and go back to the <c>Rank</c> default.</summary>
    public void ClearPick(DetailsContext context) => _selector.ClearPick(context);

    /// <summary>
    /// ⭐ Which view is instantiated right now, or null before the first draw. ⚠ A rail surface for
    /// §2's <c>*-- "0..1" IDetailsViewInstance</c> — ⛔ the multiplicity is a claim about lifetime, and
    /// this is what makes it checkable.
    /// </summary>
    public string? InstantiatedViewId => _instanceId;

    /// <summary>
    /// ⭐⭐ The live instance for a descriptor, created on first need and REUSED while the choice holds.
    ///
    /// <para>⚠⚠ <b>A different view DISPOSES the old instance; an empty offer does NOT.</b> ⭐ An empty
    /// offer is usually transient *(a marquee, a click on blank canvas)*, and throwing the instance away
    /// would lose the designer's scroll position every time they deselect. ⛔ Switching views is a
    /// deliberate act and the old view has no business surviving it — 📌 <c>R-120</c>: a view owns no
    /// state anyone else can see.</para>
    /// </summary>
    private IDetailsViewInstance InstanceFor(DetailsViewDescriptor descriptor)
    {
        // ⭐ BP-515 DS-4 — one view drawn (tabs): every OTHER instance is disposed, as the single slot always did
        foreach (var id in _instances.Keys.Where(k => !string.Equals(k, descriptor.Id, StringComparison.Ordinal)).ToList())
        {
            _instances[id].Dispose();
            _instances.Remove(id);
        }
        _instanceId = descriptor.Id;
        return StackedInstanceFor(descriptor);
    }

    /// <summary>⭐ <c>BP-515</c> DS-4 — the instance of one of SEVERAL drawn views (stacked): created on first need, the others kept.</summary>
    private IDetailsViewInstance StackedInstanceFor(DetailsViewDescriptor descriptor)
    {
        if (_instances.TryGetValue(descriptor.Id, out var live)) return live;
        var created = descriptor.Create()
                      ?? throw new InvalidOperationException(
                          $"Details view '{descriptor.Id}' returned a null instance from its factory.");
        _instances[descriptor.Id] = created;
        return created;
    }

    /// <summary>⭐ <c>BP-515</c> DS-4 — disposes the instances of views no longer offered. ⚠ An EMPTY offer disposes nothing (as before).</summary>
    private void PruneInstances(IReadOnlyList<DetailsViewDescriptor> offered)
    {
        if (offered.Count == 0) return;
        foreach (var id in _instances.Keys.Where(k => !offered.Any(d => string.Equals(d.Id, k, StringComparison.Ordinal))).ToList())
        {
            _instances[id].Dispose();
            _instances.Remove(id);
            if (string.Equals(_instanceId, id, StringComparison.Ordinal)) _instanceId = null;
        }
    }

    /// <summary>⭐ <c>BP-515</c> — every view instantiated right now (a rail surface: one in tabs, one per open header when stacked).</summary>
    public IReadOnlyCollection<string> InstantiatedViewIds => _instances.Keys;

    // ────────────────────────────────────────────────────────────────────────────────────────────
    // ⭐⭐⭐ BP-515 — THE LAYOUT AND THE REQUEST FOR A VIEW (DESIGN_Details_Panel_View_Switching.md §8)
    // ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>⭐ <c>BP-515</c> DS-1 — tabs (one per view) or stacked collapsing headers; tabs by default. Remembered for the session.</summary>
    public DetailsLayout Layout { get; set; } = DetailsLayout.Tabs;

    /// <summary>⭐ <c>BP-515</c> DS-6 — how many frames a request waits for its view to be offered (the selection lands a frame later).</summary>
    public const int RequestFrames = 120;

    /// <summary>
    /// ⭐ <c>BP-515</c> DS-6 — ask this shell to SHOW <paramref name="viewId"/>: pending until the view is offered (at most
    /// <see cref="RequestFrames"/>), then picked and revealed — its tab selected, or its header opened and scrolled into view.
    /// 🔒 User, 2026-10-22: <i>"'Properties…' … should open the 'Details' panel"</i> — the Editor's Properties handler asks for the
    /// Components view through this. ⚠ Not a <see cref="Pick"/>: the selector drops a pick for a view not offered yet.
    /// </summary>
    public void RequestView(string viewId)
    {
        _requestedViewId   = viewId ?? throw new ArgumentNullException(nameof(viewId));
        _requestFramesLeft = RequestFrames;
    }

    /// <summary>⭐ The view a request is still waiting for, or null (a rail surface).</summary>
    public string? PendingViewRequest => _requestedViewId;

    /// <summary>⭐ The view the next draw reveals, or null (a rail surface).</summary>
    public string? RevealViewId => _revealViewId;

    /// <summary>⭐ <c>BP-515</c> DS-6 — this frame, with a pending request applied once its view is offered (re-resolved after the pick).</summary>
    public DetailsFrame FrameForDraw()
    {
        var frame = Frame();
        if (_requestedViewId is not { } wanted) return frame;
        foreach (var d in frame.Choice.Offered)
        {
            if (!string.Equals(d.Id, wanted, StringComparison.Ordinal)) continue;
            Pick(frame.Context, wanted);
            _revealViewId    = wanted;
            _requestedViewId = null;
            return Frame();
        }
        if (--_requestFramesLeft <= 0) _requestedViewId = null;
        return frame;
    }

    /// <summary>
    /// ⭐⭐⭐ <b>U-obs-5: BUILD · CAPTURE.</b> 📄 <c>docs/DESIGN_UI_Observability_Snapshot.md</c> §Example.
    /// ⛔⛔ No ImGui — <see cref="Frame"/>, <see cref="ShowsViewSwitch"/> and <see cref="ShowsFloatAndPin"/>
    /// were already pure, published before any render call.
    /// </summary>
    private static IReadOnlyList<string> GreyedOf(in DetailsViewSelector.Choice choice)
    {
        if (choice.Greyed is not { Count: > 0 } greyed) return System.Array.Empty<string>();
        var rows = new string[greyed.Count];
        for (int i = 0; i < rows.Length; i++) rows[i] = greyed[i].View.Id + ": " + greyed[i].Reason;
        return rows;
    }

    private DetailsWindowPanelViewModel BuildAndPublish(in DetailsFrame frame)
    {
        var ctx = frame.Context;
        var vm = new DetailsWindowPanelViewModel(
            Id, Kind,
            frame.Choice.View?.Id,
            frame.Choice.Offered.Select(d => d.Id).ToList(),
            frame.EmptyState,
            ShowsViewSwitch(frame),
            ShowsFloatAndPin,
            ctx.Asset?.AssetId, ctx.Asset?.Name, ctx.Perspective,
            ctx.Mode.ToString(), ctx.Focus.ToString(),
            ctx.Selection.Count, ctx.Entities.Count,
            Layout.ToString(),
            GreyedOf(frame.Choice),
            _tabRects.Count > 0 ? _tabRects.ToArray() : null,   // ⭐ CE-18010 — a snapshot: the live list is rebuilt next frame
            FieldRectsOf(frame.Choice));                        // ⭐ CE-18026 — where each FORM FIELD's control is

        if (PanelSnapshot.CaptureEnabled) PanelSnapshot.Register(vm);
        return vm;
    }

    /// <summary>
    /// ⭐⭐ <c>BP-484</c> — the id scope this shell hands its hosted views, so a reader can COMPOSE a
    /// view's address instead of guessing it. ⛔ Exposed rather than duplicated: the composition rule
    /// (<c>idScope + "/" + ViewId</c>) has one owner.
    /// </summary>
    public string VariablesIdScope => _drawId;

    /// <summary>
    /// ⭐ Test hook — the BUILD + CAPTURE portion, callable with no live ImGui context.
    ///
    /// <para>⚠⚠ <b><c>BP-484</c> — it now drives the CHOSEN VIEW's publish too, and that was a real
    /// gap.</b> 📐 Before this it published only the SHELL's model, so a headless reader saw which view
    /// was chosen and never what that view SHOWS — ⛔ the hosted view's own <c>BuildAndPublish</c> runs
    /// inside <see cref="IDetailsViewInstance.Draw"/>, which only <see cref="DrawClientArea"/> called.
    /// ⇒ the hook claimed to be "the BUILD + CAPTURE portion" while capturing half of it.</para>
    ///
    /// <para>⭐ Safe headless: every view in this family publishes BEFORE its own ImGui guard, which is
    /// the AS-BUILT deviation ① the whole contract rests on.</para>
    /// </summary>
    internal DetailsWindowPanelViewModel SimulateDrawClientArea()
    {
        var frame = FrameForDraw();
        var vm    = BuildAndPublish(frame);

        // ⛔ An empty shell hosts no view — there is nothing further to publish, and inventing an entry
        //   would claim a panel the user cannot see.
        if (frame.EmptyState == null && frame.Choice.View != null)
        {
            _revealViewId = null;   // ⭐ BP-515 — what a draw consumes, the headless draw consumes too
            InstanceFor(frame.Choice.View).Draw(frame.Context, _drawId);
        }

        return vm;
    }

    /// <remarks>
    /// ⭐⭐⭐ <b>A thin renderer over <see cref="Frame"/>.</b> ⛔ It decides nothing — every branch below
    /// is a rendering of a value a rail can build itself.
    /// </remarks>
    protected override void DrawClientArea()
    {
        var frame = FrameForDraw();
        _drawFrame = frame;
        try { DrawResolved(frame); }
        finally { _drawFrame = null; }
    }

    private void DrawResolved(in DetailsFrame frame)
    {
        BuildAndPublish(frame);

        if (frame.EmptyState != null)
        {
            // ⭐ L2.3 — 📌 R-117: "a blank panel is a defect". This replaces the old
            //   "No variable selected.", which named ONE view's precondition as if it were the
            //   panel's only reason to be empty.
            ImGuiNET.ImGui.TextDisabled(frame.EmptyState);
            return;
        }

        // ⭐⭐ BP-515 — the switch is a TAB BAR or STACKED HEADERS (DS-1…DS-5); ⛔ the radio buttons are gone
        if (Layout == DetailsLayout.Stacked) DrawStacked(frame);
        else                                 DrawTabs(frame);
    }

    // ────────────────────────────────────────────────────────────────────────────────────────────
    // ⭐⭐⭐ L4.2 / L4.3 / L4.4 — FLOAT AND PIN. The shell is where both gestures start.
    // ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐⭐ <b><c>L4.2</c> — the CONTEXTUAL FLOAT id, and it is STABLE.</b>
    /// 📄 §6 <c>L4.2</c>: <i>"contextual float — live context, <c>IsVolatile = false</c>, stable
    /// id."</i>
    /// <para>⚠ <b>Stable means it does NOT include the selection</b> — ⛔ an id that moved with the
    /// selection could never be restored from a saved layout, which is the whole point of
    /// <c>IsVolatile = false</c>.</para>
    /// </summary>
    public static string FloatIdFor(string perspective, string viewId)
        => $"details_float_{perspective}_{viewId}".ToLowerInvariant();

    /// <summary>
    /// ⭐⭐⭐ <b><c>L4.3</c> — the PIN id: §2b's <c>viewId + assetId + selectionKey</c>.</b>
    /// ⭐ The selection key is <see cref="DetailsViewSelector.KeyOf"/> — 📌 <b>the same key the toolbar
    /// remembers picks by</b>, ⛔ not a second key-builder (ruling 9). ⚠ It already carries the
    /// perspective and the asset id, so the id is exactly §2b's triple.
    /// </summary>
    public static string PinIdFor(DetailsContext context, string viewId)
        => $"details_pin_{viewId}_{DetailsViewSelector.KeyOf(context)}";

    /// <summary>
    /// ⭐⭐⭐ <b><c>L4.2</c> — open the CURRENT view in its own window</b>, following the live context.
    /// 📄 §2b's float sequence.
    ///
    /// <para>⭐ Returns the existing window if one is already open for this view — ⚠ the same
    /// <c>TryGetWindow</c>-then-focus shape §2b gives the pin, because a second identical float is
    /// never what the designer meant.</para>
    ///
    /// <para>⛔ Returns <see langword="null"/> when nothing is showing — ⚠ there is no view to float,
    /// and 📌 <c>R-117</c>'s grey line is already the shell's answer.</para>
    /// </summary>
    /// <summary>
    /// ⭐⭐ <b><c>VC-1</c> — the descriptor this shell is showing right now, or <see langword="null"/>.</b>
    /// ⭐ Extracted so the View-menu items can be greyed with a REASON rather than acting and failing
    /// silently — 📌 the user's <c>2026-08-17</c> tooltip ruling. ⛔ It is the SAME question
    /// <see cref="OpenFloat"/> asks, so there is one answer, not two *(<c>R-13</c>)*.
    /// </summary>
    public DetailsViewDescriptor? CurrentDescriptor() => (_drawFrame ?? Frame()).Choice.View;

    /// <summary>⭐ CE-2386 (T5; DESIGN_Evaluation_Cost_And_Cadence §4 B4) — the frame THIS draw resolved, while the draw runs: the toolbar's
    /// <see cref="ShowsFloatAndPin"/> (asked twice per draw) reuses it instead of resolving again — every resolve runs every view's
    /// <c>AppliesTo</c>, and RV-7's built the whole rules model (CE-4259). ⭐ Null outside a draw, so a rail or the API always resolves fresh.</summary>
    private DetailsFrame? _drawFrame;

    /// <summary>
    /// ⭐⭐⭐ <b><c>VC-1</c> — DOES THE TOOLBAR DRAW THE VIEW SWITCH?</b> ⭐ More than one view applies.
    /// ⚠ With a single offer the row would be one permanently-pressed button that does nothing, and the
    /// view's own heading already names it. ⛔ Nothing is lost — the SELECTOR still runs, so the moment
    /// a second view claims the context the switch appears.
    /// </summary>
    public bool ShowsViewSwitch(in DetailsFrame frame) => frame.Choice.Offered.Count >= 2;

    /// <summary>
    /// ⭐⭐⭐ <b><c>VC-1</c> — DOES THE TOOLBAR DRAW FLOAT AND PIN?</b> A view is showing and this shell
    /// has a manager to register the new window with.
    ///
    /// <para>⛔⛔ <b>These two questions used to be ONE.</b> 📐 <c>DrawToolbar</c> opened with
    /// <c>if (offered.Count &lt; 2) return;</c> — written for the SWITCH — and the float/pin block sat
    /// below it, so a context offering exactly one view had neither affordance. ⚠ That is the user's
    /// <c>VC-1</c> finding on any single-view context, and §6 <c>L4.4</c>'s reason for entry points
    /// *("so a float is reachable")* says nothing about how many views apply.</para>
    ///
    /// <para>⭐⭐ <b>Why a PROPERTY and not just fixed control flow:</b> 📌 <c>R-21</c>/<c>R-62</c> — the
    /// draw itself cannot be railed, so a fix living only in the draw is a fix a probe cannot redden
    /// *(<c>BP-402</c> ①: my first attempt at this rail was exactly that, and it stayed green through
    /// the reverted bug)*. ⭐ Naming the decision moves it into the MODEL, where re-fusing it with
    /// <see cref="ShowsViewSwitch"/> turns red.</para>
    ///
    /// <para>⚠ <b>Stated limit:</b> this proves the DECISION, ⛔ not that a button appears on screen —
    /// that half stays with the visual check.</para>
    /// </summary>
    public bool ShowsFloatAndPin => _windowManager is not null && CurrentDescriptor() is not null;

    public DetailsViewWindow? OpenFloat(WindowManager windowManager)
    {
        ArgumentNullException.ThrowIfNull(windowManager);
        return Frame().Choice.View is { } descriptor ? OpenFloat(windowManager, descriptor) : null;
    }

    /// <summary>⭐ <c>BP-515</c> DS-5 — float THIS view (a stacked header's own button), not necessarily the chosen one.</summary>
    public DetailsViewWindow? OpenFloat(WindowManager windowManager, DetailsViewDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(windowManager);
        ArgumentNullException.ThrowIfNull(descriptor);

        var id = FloatIdFor(OwningPerspective, descriptor.Id);
        if (windowManager.TryGetWindow(id, out var existing))
        {
            windowManager.FocusWindow(id);
            return existing as DetailsViewWindow;
        }

        var window = new DetailsViewWindow(
            id:                id,
            title:             descriptor.Title,
            owningPerspective: OwningPerspective,
            descriptor:        descriptor,
            // ⭐⭐ LIVE — 📌 R-119: the source is the only thing that makes this a float and not a pin.
            context:           _context,
            isVolatile:        false);

        windowManager.RegisterWindow(window);
        return window;
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>L4.3</c> — PIN the current view at the CURRENT context.</b> 📄 §2b's pin sequence ·
    /// 📌 <c>R-100</c>: <i>"a pin is one titled, volatile instance; a duplicate FOCUSES."</i>
    ///
    /// <para>⭐⭐ <b>The snapshot is taken HERE, once</b> — <c>D-&gt;&gt;D: snapshot = current ctx</c> —
    /// and handed to a <see cref="FrozenContextSource"/>. ⛔ The window itself has no idea it is
    /// pinned.</para>
    ///
    /// <para>⭐ <b>Pinning the same view at the same context FOCUSES the existing pin</b> rather than
    /// stacking a second identical window — ⚠ which is what the id's selection key is FOR.</para>
    /// </summary>
    public DetailsViewWindow? Pin(WindowManager windowManager)
    {
        ArgumentNullException.ThrowIfNull(windowManager);
        return Frame().Choice.View is { } descriptor ? Pin(windowManager, descriptor) : null;
    }

    /// <summary>⭐ <c>BP-515</c> DS-5 — pin THIS view at the current context (a stacked header's own button).</summary>
    public DetailsViewWindow? Pin(WindowManager windowManager, DetailsViewDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(windowManager);
        ArgumentNullException.ThrowIfNull(descriptor);

        var frame = Frame();
        var id = PinIdFor(frame.Context, descriptor.Id);
        if (windowManager.TryGetWindow(id, out var existing))
        {
            windowManager.FocusWindow(id);
            return existing as DetailsViewWindow;
        }

        var window = new DetailsViewWindow(
            id:                id,
            // ⚠ TITLED, so two pins of one view are told apart — 📌 R-100's "one titled instance".
            title:             $"{descriptor.Title} (pinned)",
            owningPerspective: OwningPerspective,
            descriptor:        descriptor,
            // ⭐⭐ FROZEN at this moment. That is the entire difference from OpenFloat above.
            context:           new FrozenContextSource(frame.Context),
            isVolatile:        true);

        windowManager.RegisterWindow(window);
        return window;
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>BP-515</c> DS-2 — the TABBED layout.</b> 📌 <c>R-98</c>: <i>"the toolbar is a panel switch"</i> — still: the
    /// selected tab IS the selector's choice, and a click on a tab is <see cref="Pick"/>. One tab per offered view, in <c>Rank</c>
    /// order, drawn even for one view: the bar carries the layout, float and pin buttons (DS-5, trailing).
    ///
    /// <para>⚠ ImGui keeps its own selected tab. ⇒ when the CHOICE changed from outside (a <c>Rank</c> fallback, a request) the
    /// chosen tab is pushed with <c>SetSelected</c>; a frame where ImGui shows a different tab WITHOUT a push is the designer's
    /// click.</para>
    /// <para>⛔ The radio buttons' "click the active one to clear the pick" is gone — a tab does not toggle; the <c>Rank</c> default
    /// still returns when the pick stops applying (unchanged).</para>
    /// </summary>
    /// <summary>⭐ CE-18010 — the tabs as last drawn, rebuilt each frame (⛔ no per-frame allocation: the list is reused).</summary>
    /// <summary>
    /// ⭐⭐ CE-18026 — the shown view's form fields with their labels and rectangles, when that view is a FORM.
    /// <para>⭐ `FormView` already records them for the fidelity rails (`ItemRects`), but only while `CaptureLayout` is set — production
    /// never set it, so an agent could read every field's value and change none. This turns it on for the shown view and publishes what
    /// it records: ONE change for every form in the editor (the seam law).</para>
    /// </summary>
    private readonly List<DetailsFieldRect> _fieldRects = new();

    private IReadOnlyList<DetailsFieldRect>? FieldRectsOf(in DetailsViewSelector.Choice choice)
    {
        // ⛔⛔ CE-18032 — this used to RETURN EARLY on the 'then' combos, which SHADOWED every form's fields whenever
        //   `OrdersTab.ThenRects` still held a stale entry (it is static and only the Orders tab clears it). ⇒ the Crew
        //   form published `fields: []` and the walk could not find anything on it. ⭐ Now: the form first, the 'then'
        //   combos APPENDED — one list, nothing hidden.
        _fieldRects.Clear();
        if (choice.View != null && _instances.TryGetValue(choice.View.Id, out var inst) && inst is Hrot.Editor.AiShared.Shell.FormDetailsView fv)
        {
            fv.View.CaptureLayout = true;   // ⭐ from the next frame; the rails' own flag, now on for the shown form
            var decl = fv.Form;
            var rects = fv.View.ItemRects;
            for (int i = 0; i < rects.Count; i++)
            {
                var (field, min, max) = rects[i];
                if ((uint)field >= (uint)decl.Fields.Count) continue;
                _fieldRects.Add(new DetailsFieldRect(decl.Fields[field].Label ?? "", min.X, min.Y, max.X, max.Y));
            }
            // ⭐⭐ CE-18032 — and each LIST's add button by the label it SHOWS ("From the ORBAT…", "Equip…", "List…"),
            //   which is the only way a walker can tell one form list's button from another's.
            var lb = fv.View.ListButtonRects;
            for (int i = 0; i < lb.Count; i++)
                _fieldRects.Add(new DetailsFieldRect("button: " + lb[i].Label, lb[i].Min.X, lb[i].Min.Y, lb[i].Max.X, lb[i].Max.Y));
            // ⭐⭐ CE-18109 — and the rows of a Choice combo that is OPEN, so a walk can PICK a value. 📌 Found walking T90:
            //   a man's `Weapon` is a Choice and clicking it published nothing, because the popup is a transient ImGui
            //   window the host does not list. ⭐ The row's own rectangle is the way in — the recipe already proven on the
            //   Home runway pick (CE-18105) and the tool strips (CE-18110).
            var cr = fv.View.ChoiceRows;
            for (int i = 0; i < cr.Count; i++)
                _fieldRects.Add(new DetailsFieldRect(
                    "choice: " + cr[i].Label + (cr[i].Chosen ? " (chosen)" : ""),
                    cr[i].Min.X, cr[i].Min.Y, cr[i].Max.X, cr[i].Max.Y));
        }
        else if (choice.View != null && _instances.TryGetValue(choice.View.Id, out var shown) && shown is IPublishesFieldRects pub)
            pub.AddFieldRects(_fieldRects);   // ⭐ CE-18043
        // ⛔⛔ CE-18034 — the Orders tab's rects live in STATICS, and a static outlives the tab that filled it: measured, the
        //   SCENARIO form published its own 13 fields PLUS a stale `task: Location` and `then: when done`. ⚠ That is the same
        //   shadowing CE-18032 fixed, re-made with new statics. ⇒ publish them ONLY while the Orders view is the chosen one,
        //   and CLEAR them otherwise, so no other form can inherit them.
        bool ordersShown = choice.View?.Id is { } vid && vid.Contains("orders", System.StringComparison.OrdinalIgnoreCase);
        if (ordersShown)
        {
            var pf = Hrot.Presentation.Behavior.BehaviorParamsForm.LastFieldRects;
            for (int i = 0; i < pf.Count; i++)
                _fieldRects.Add(new DetailsFieldRect("task: " + pf[i].Label, pf[i].Min.X, pf[i].Min.Y, pf[i].Max.X, pf[i].Max.Y));
            var tr = Hrot.Editor.AiShared.Shell.OrdersTab.ThenRects;
            for (int i = 0; i < tr.Count; i++)
                _fieldRects.Add(new DetailsFieldRect("then: " + tr[i].Preset, tr[i].Min.X, tr[i].Min.Y, tr[i].Max.X, tr[i].Max.Y));
            // ⭐ CE-18035 — Apply / Revert, with enabled-ness and the refusal in the label, so a walk can press Apply or say why not.
            var br = Hrot.Editor.AiShared.Shell.OrdersTab.ButtonRects;
            for (int i = 0; i < br.Count; i++)
                _fieldRects.Add(new DetailsFieldRect(
                    "button: " + br[i].Label + (br[i].Enabled ? "" : " (disabled" + (br[i].Refusal is { } r ? ": " + r : "") + ")"),
                    br[i].Min.X, br[i].Min.Y, br[i].Max.X, br[i].Max.Y));
        }
        else
        {
            Hrot.Editor.AiShared.Shell.OrdersTab.ThenRects.Clear();
            Hrot.Editor.AiShared.Shell.OrdersTab.ButtonRects.Clear();
            Hrot.Presentation.Behavior.BehaviorParamsForm.ClearLastFieldRects();
        }
        return _fieldRects.Count > 0 ? _fieldRects.ToArray() : null;
    }

    private readonly List<DetailsTabRect> _tabRects = new();

    /// <summary>⭐ CE-18010 — the tabs of the last drawn frame; empty when none were drawn.</summary>
    public IReadOnlyList<DetailsTabRect> TabRects => _tabRects;

    /// <summary>⭐ CE-18010 — records the tab just submitted, with the rectangle ImGui gave it.</summary>
    private void RecordTab(string viewId, string title, bool selected, bool enabled)
    {
        var min = ImGuiNET.ImGui.GetItemRectMin();
        var max = ImGuiNET.ImGui.GetItemRectMax();
        _tabRects.Add(new DetailsTabRect(viewId, title, selected, enabled, min.X, min.Y, max.X, max.Y));
    }

    private void DrawTabs(in DetailsFrame frame)
    {
        _tabRects.Clear();   // ⭐ CE-18010 — rebuilt from what is actually submitted this frame
        var chosen = frame.Choice.View!;
        bool push = _revealViewId != null || !string.Equals(_shownTabId, chosen.Id, StringComparison.Ordinal);
        _revealViewId = null;

        DetailsViewDescriptor? shown = null;
        float barLeft = ImGuiNET.ImGui.GetCursorScreenPos().X, barTop = ImGuiNET.ImGui.GetCursorScreenPos().Y;
        float barWidth = ImGuiNET.ImGui.GetContentRegionAvail().X;
        if (NodeEditor.Core.Widgets.IconTab.BeginBar($"##{Id}_tabs", ImGuiNET.ImGuiTabBarFlags.FittingPolicyScroll))   // ⭐ U-2: the shared neutral-palette tab bar
        {
            foreach (var d in frame.Choice.Offered)
            {
                var flags = push && ReferenceEquals(d, chosen) ? ImGuiNET.ImGuiTabItemFlags.SetSelected : ImGuiNET.ImGuiTabItemFlags.None;
                bool open = NodeEditor.Core.Widgets.IconTab.Begin(d.Id, d.Title, TabIconOf(d.Title), flags);   // ⭐ U-2/CE-4286: the ONE no-close-box tab (icons per the Details forms design, later)
                RecordTab(d.Id, d.Title, selected: open, enabled: true);   // ⭐ CE-18010 — where the tab is, so a walker can CLICK it (a tab ignores a nav activation)
                if (open)
                {
                    shown = d;
                    ImGuiNET.ImGui.EndTabItem();
                }
            }
            // ⭐ B-11 A7 — a tab that applies but is greyed (this mode, this seat, this host): drawn AFTER the offered ones, disabled, with its reason on hover
            //   (the precedent: BeginDisabled + a tooltip that still shows — SimHostControlPanels, ParametersDrawer). It never selects and never draws.
            if (frame.Choice.Greyed is { Count: > 0 } greyed)
                for (int g = 0; g < greyed.Count; g++)
                {
                    ImGuiNET.ImGui.BeginDisabled(true);
                    bool gOpen = NodeEditor.Core.Widgets.IconTab.Begin(greyed[g].View.Id, greyed[g].View.Title, TabIconOf(greyed[g].View.Title), ImGuiNET.ImGuiTabItemFlags.None);
                    RecordTab(greyed[g].View.Id, greyed[g].View.Title, selected: gOpen, enabled: false);   // ⭐ CE-18010 — a greyed tab is published too, so "it is there but refuses" is visible
                    if (gOpen)
                        ImGuiNET.ImGui.EndTabItem();
                    ImGuiNET.ImGui.EndDisabled();
                    if (ImGuiNET.ImGui.IsItemHovered(ImGuiNET.ImGuiHoveredFlags.AllowWhenDisabled)) ImGuiNET.ImGui.SetTooltip(greyed[g].Reason);
                }
            NodeEditor.Core.Widgets.IconTab.EndBar();
        }

        // ⭐ DS-5 — the buttons RIGHT-ALIGNED on the tab bar's row (ImGui's "trailing" tab buttons would sit right after the tabs):
        //   the layout switch, then float and pin of the shown tab's view. ⚠ Many wide tabs can run under them — four views fit.
        var target = shown ?? chosen;
        var after = ImGuiNET.ImGui.GetCursorScreenPos();
        // ⭐ U-3 (Colour Icons §3) — coloured glyph buttons on the neutral background, through the ONE icon map
        var layoutIcon = NodeEditor.Core.Widgets.Icons.Get("details/layout-stacked");
        var floatIcon = NodeEditor.Core.Widgets.Icons.Get("details/float");
        var pinIcon = NodeEditor.Core.Widgets.Icons.Get("details/pin");
        bool floatPin = ShowsFloatAndPin && _windowManager is not null;
        float spacing = ImGuiNET.ImGui.GetStyle().ItemSpacing.X;
        float width = NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(layoutIcon)
                      + (floatPin ? NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(floatIcon) + NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(pinIcon) + spacing * 2f : 0f);
        ImGuiNET.ImGui.SetCursorScreenPos(new System.Numerics.Vector2(barLeft + barWidth - width, barTop));
        if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_layout", layoutIcon, "Show the views stacked, each in its own header")) Layout = DetailsLayout.Stacked;
        if (floatPin && _windowManager is { } wm)
        {
            ImGuiNET.ImGui.SameLine();
            if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_float", floatIcon, $"Float {target.Title} in its own window (follows the selection)")) OpenFloat(wm, target);
            ImGuiNET.ImGui.SameLine();
            if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_pin", pinIcon, $"Pin {target.Title} at this selection")) Pin(wm, target);
        }
        ImGuiNET.ImGui.SetCursorScreenPos(after);

        var draw = target;
        if (!push && !ReferenceEquals(draw, chosen)) Pick(frame.Context, draw.Id);   // ⭐ the designer clicked a tab
        _shownTabId = draw.Id;
        InstanceFor(draw).Draw(frame.Context, _drawId);
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>BP-515</c> DS-3 — the STACKED layout:</b> every offered view in its own collapsing header, <c>Rank</c> order. On
    /// first sight only the chosen view's header is open (ImGui keeps each header's state after); OPENING a header is
    /// <see cref="Pick"/>; a requested view's header is opened and scrolled into view (DS-6). Float and pin are right-aligned on
    /// EACH header and act on THAT view (DS-5, allow-overlap).
    /// </summary>
    private void DrawStacked(in DetailsFrame frame)
    {
        var reveal = _revealViewId;
        _revealViewId = null;
        PruneInstances(frame.Choice.Offered);
        float right = ImGuiNET.ImGui.GetCursorPosX() + ImGuiNET.ImGui.GetContentRegionAvail().X;   // the content's right edge (window-local)

        // the layout switch, right-aligned above the headers
        var tabsIcon = NodeEditor.Core.Widgets.Icons.Get("details/layout-tabs");
        ImGuiNET.ImGui.SetCursorPosX(MathF.Max(ImGuiNET.ImGui.GetCursorPosX(), right - NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(tabsIcon)));
        if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_layout", tabsIcon, "Show the views as tabs")) Layout = DetailsLayout.Tabs;

        bool buttons = ShowsFloatAndPin && _windowManager is not null;
        float spacing = ImGuiNET.ImGui.GetStyle().ItemSpacing.X;
        foreach (var d in frame.Choice.Offered)
        {
            if (string.Equals(reveal, d.Id, StringComparison.Ordinal)) ImGuiNET.ImGui.SetNextItemOpen(true, ImGuiNET.ImGuiCond.Always);
            else ImGuiNET.ImGui.SetNextItemOpen(ReferenceEquals(d, frame.Choice.View), ImGuiNET.ImGuiCond.Once);
            ImGuiNET.ImGui.SetNextItemAllowOverlap();
            bool open = NodeEditor.Core.Widgets.SectionHeader.Draw($"{Id}_hdr_{d.Id}", d.Title, TabIconOf(d.Title) is { } ti ? NodeEditor.Core.Widgets.RowIcon.OfGlyph(ti) : NodeEditor.Core.Widgets.RowIcon.None, ImGuiNET.ImGuiTreeNodeFlags.AllowOverlap);
            bool opened = open && ImGuiNET.ImGui.IsItemToggledOpen();
            if (string.Equals(reveal, d.Id, StringComparison.Ordinal)) ImGuiNET.ImGui.SetScrollHereY(0f);
            if (buttons && _windowManager is { } wm)
            {
                var floatIcon = NodeEditor.Core.Widgets.Icons.Get("details/float");
                var pinIcon = NodeEditor.Core.Widgets.Icons.Get("details/pin");
                float w = NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(floatIcon) + NodeEditor.Core.Widgets.GlyphWidgets.WidthOf(pinIcon) + spacing;
                ImGuiNET.ImGui.SameLine(right - w);
                if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_float_{d.Id}", floatIcon, $"Float {d.Title} in its own window (follows the selection)")) OpenFloat(wm, d);
                ImGuiNET.ImGui.SameLine();
                if (NodeEditor.Core.Widgets.GlyphWidgets.GlyphButton($"##{Id}_pin_{d.Id}", pinIcon, $"Pin {d.Title} at this selection")) Pin(wm, d);
            }
            if (opened) Pick(frame.Context, d.Id);
            if (!open) continue;
            ImGuiNET.ImGui.PushID(d.Id);
            StackedInstanceFor(d).Draw(frame.Context, _drawId);
            ImGuiNET.ImGui.PopID();
        }
    }

    /// <summary>⭐ U-3 (Colour Icons §3.1) — the coloured icon of a Details tab whose TITLE is one the design's table names (Scenario · Event · Components); the others (Variables, Summary, Mission, Zones …) have no row there and draw no icon.</summary>
    internal static NodeEditor.Core.Widgets.IconGlyph? TabIconOf(string title) => title switch
    {
        "Scenario"   => NodeEditor.Core.Widgets.Icons.Get("tab/scenario"),
        "Event"      => NodeEditor.Core.Widgets.Icons.Get("tab/event"),
        "Components" => NodeEditor.Core.Widgets.Icons.Get("tab/components"),
        "Slots"      => NodeEditor.Core.Widgets.Icons.Get("tab/slots"),       // ⭐ CE-8612 (UI-7, mockup ②) — a stochastic unit's slot table
        "Device"     => NodeEditor.Core.Widgets.Icons.Get("device/binoculars"),   // ⭐ SD-S5e (mockup 30) — a device's tab
        "Block"      => NodeEditor.Core.Widgets.Icons.Get("terrain/block"),   // ⭐ terrain authoring (mockup 2): the placed block's tab
        "Door"       => NodeEditor.Core.Widgets.Icons.Get("door/close"),      // ⭐ CE-6641 (door-state-visual.svg B): a terrain door's tab
        "Ground"     => NodeEditor.Core.Widgets.Icons.Get("earth/mound"),     // ⭐ CE-4592 (mockup ground-shaping C): a ground shape's tab
        "Malfunctions" => NodeEditor.Core.Widgets.Icons.Get("tab/malfunctions"),   // ⭐ CE-2507 (malfunctions-instructor.svg) — the instructor's tab
        _ => null,
    };

    /// <summary>⭐ <c>BP-515</c> — the real draw, for a frame rail inside a live ImGui frame (the window manager is not needed).</summary>
    internal void DrawClientAreaForRail() => DrawClientArea();

    private static void Tooltip(string text)
    {
        if (ImGuiNET.ImGui.IsItemHovered()) ImGuiNET.ImGui.SetTooltip(text);
    }

    /// <summary>
    /// ⭐⭐ <b><c>L4.4</c> — the window manager the float/pin affordances act on.</b>
    /// ⭐ Set by <see cref="OnRegistered"/>, so <b>every</b> registration path supplies it.
    /// ⛔ Still nullable: a hand-built <c>DetailsWindow</c> in a rail is never registered, and the
    /// gestures themselves take the manager as an argument and are railed without this.
    /// </summary>
    private WindowManager? _windowManager;

    /// <summary>
    /// ⭐⭐⭐ <b><c>VC-1</c> — the shell SELF-WIRES on registration.</b>
    ///
    /// <para>🔴 <b>The defect this replaces, measured <c>2026-08-22</c>:</b> the manager arrived through
    /// an explicit <c>AttachWindowManager</c> call with <b>exactly one caller</b>
    /// *(<c>PerspectiveWorkspaceRegistrar</c>)*. ⛔ The Scenario Details host is built at the composition
    /// root instead, so it never got one ⇒ <b>its float/pin buttons could not draw at all</b> — the
    /// user's <c>VC-1</c> finding. ⚠ That is the <c>2026-08-16</c> silent-default shape again *(the
    /// caller HELD the manager and did not pass it)*, and it was MY omission in <c>L6.1c</c>.</para>
    ///
    /// <para>⭐⭐ <b>Registration is the one event both roots already perform</b>, so hanging the wiring
    /// off it makes forgetting unrepresentable — 📌 <c>R-126</c>'s PULL argument, one floor up.</para>
    ///
    /// <para>⭐ <c>CE-1150</c> (canvas-context-menu-design §12 HA-7) — ⛔ SUPERSEDED: it also registered the View ▸ Details menu items
    /// here (<c>BP-403</c>). 🔒 User, 2026-10-22: <i>"Windows themselves should not answer, they should have no idea there is any
    /// 'Properties...' menu or some global ui actions"</i> ⇒ the items are actions registered by <c>EntityDetailsBundle</c>, which acts on
    /// this shell's public <see cref="OpenFloat(WindowManager)"/> / <see cref="Pin(WindowManager)"/>.</para>
    /// </summary>
    public override void OnRegistered(WindowManager manager)
        => _windowManager = manager ?? throw new ArgumentNullException(nameof(manager));
}

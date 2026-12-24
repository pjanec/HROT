using Fdp.Diagnostics.Contracts.Panels;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ CE-18006 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the open save-as dialog, published as a panel so a refused confirm says WHY.
/// <para>📌 Measured on the T8a walk: the harness typed a name that already existed, pressed Enter, and the scenario never loaded. The
/// dialog was sitting on its duplicate-name path and NOTHING in the API could say so — the third silent "it did nothing" of the day.</para>
/// <para>⛔ <c>IsValid</c> is the load-bearing field: the confirm button is drawn inside <c>BeginDisabled(!isValid)</c>, and activating a
/// disabled button does nothing, silently — indistinguishable from a click that missed.</para>
/// </summary>
public static class SaveAsDialogPanel
{
    /// <summary>⭐ The panel id (a singleton per host: one save-as dialog at a time).</summary>
    public const string PanelIdLiteral = "save_as_dialog";

    /// <summary>⭐⭐ The KIND — the same on every host, so a cross-host comparison groups by it.</summary>
    public const string PanelKindLiteral = "save-as-dialog";

    /// <summary>⭐ Publishes the dialog, or an explicitly CLOSED model when none is open (⛔ silence would mean "never instrumented").</summary>
    public static void Publish(NodeEditor.UI.Dialogs.SaveAsBrowserDialog dialog)
    {
        PanelSnapshot.DeclareInstrumented(PanelIdLiteral);
        if (!PanelSnapshot.CaptureEnabled) return;

        if (dialog.OpenWindowName is not { Length: > 0 } window || dialog.OpenState is not { } st)
        {
            PanelSnapshot.Register(new SaveAsDialogPanelViewModel(PanelIdLiteral, PanelKindLiteral, false, null, null, null, null, false, false, null));
            return;
        }
        PanelSnapshot.Register(new SaveAsDialogPanelViewModel(PanelIdLiteral, PanelKindLiteral, true, window,
            st.Name, st.Destination, st.ValidationError, st.IsValid, st.PendingOverwrite, st.ConfirmLabel));
    }
}

/// <summary>⭐⭐ CE-18006 — what the open save-as dialog is showing.</summary>
/// <param name="PanelId">The declared literal <c>save_as_dialog</c>.</param>
/// <param name="PanelKind"><c>save-as-dialog</c>.</param>
/// <param name="IsOpen">⛔ false is published too, so silence means "not instrumented".</param>
/// <param name="WindowName">⭐ The full ImGui window name — the key every <c>/ui/imgui/*</c> route needs.</param>
/// <param name="Name">The name currently typed.</param>
/// <param name="Destination">The folder it would be created in.</param>
/// <param name="ValidationError">The validator's message, or null.</param>
/// <param name="IsValid">⛔ false ⇒ the confirm button is disabled and pressing it does nothing.</param>
/// <param name="PendingOverwrite">⭐ The name already exists: the dialog wants its <i>Replace?</i> answered.</param>
/// <param name="ConfirmLabel">The confirm button's label, for <c>/ui/imgui/activate</c>.</param>
public sealed record SaveAsDialogPanelViewModel(
    string PanelId,
    string PanelKind,
    bool IsOpen,
    string? WindowName,
    string? Name,
    string? Destination,
    string? ValidationError,
    bool IsValid,
    bool PendingOverwrite,
    string? ConfirmLabel) : IPanelViewModel
{
    /// <summary>⭐ The whole public shape, camelCase, through the shared serialiser.</summary>
    public System.Text.Json.Nodes.JsonNode Dump() => PanelDump.Of(this);
}

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ CE-18005 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the ONE way a host makes a <see cref="NodeEditor.UI.Dialogs.SaveAsBrowserDialog"/>,
/// so the dialog is ADDRESSABLE BY NAME wherever it is used.
/// <para>📌 Why it exists: the dialog is not a managed window, so the window manager cannot name it, and a walking agent met the same
/// wall as CE-18000 — <i>New Scenario</i> ▸ a terrain ▸ OK left the editor on Start with no scenario and nothing to address, because
/// the naming dialog that had opened could not be found. ⛔ Registering it at each construction site would be the silent-default
/// pattern this repo keeps re-learning; composing it in one place makes every host agree by construction.</para>
/// </summary>
public static class SaveAsBrowsers
{
    /// <summary>⭐ The source name this dialog reports itself under in a <c>/ui/imgui/*</c> miss.</summary>
    public const string WindowSource = "save-as dialog";

    /// <summary>⭐ Creates the dialog, registers its open window name (CE-18005) and publishes its state as a panel (CE-18006).
    /// ⛔ A host must not <c>new</c> one directly.</summary>
    public static NodeEditor.UI.Dialogs.SaveAsBrowserDialog Create()
    {
        var dialog = new NodeEditor.UI.Dialogs.SaveAsBrowserDialog();
        Fdp.Presentation.Raylib.ImGuiElements.AddWindowNameSource(() => dialog.OpenWindowName is { Length: > 0 } name
            ? new[] { new Fdp.Presentation.Raylib.ImGuiElements.WindowName(name, WindowSource) }
            : System.Array.Empty<Fdp.Presentation.Raylib.ImGuiElements.WindowName>());
        // ⭐⭐ CE-18006 — and it publishes its state every frame, so a refused confirm says WHY (the name is taken, the name is invalid,
        //   the confirm is disabled) instead of looking exactly like a click that missed.
        dialog.FrameObserver = SaveAsDialogPanel.Publish;
        return dialog;
    }
}

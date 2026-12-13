using ImGuiNET;

namespace Hrot.UI.Common.RunMode;

/// <summary>
/// ⭐⭐ <c>CE-6545</c> — <b>the ONE draw of what makes the run choice's door BUSY</b>: the one toast (what a refused move says), the running unsaved-changes check with its Cancel (R-4001: no timeout, the operator gives up
/// waiting) and the pending confirmation (<see cref="ConfirmationModal"/>). ⭐ Drawn by the toolbar's time control AND by the Start surface — ⛔ before this only the toolbar drew them, and the Start screen shows no toolbar:
/// a question or a check left standing there was invisible and every later click on a Recent row was swallowed (<c>ScenarioDoor.Admit</c> returns while busy).
/// </summary>
public static class RunBusyView
{
    /// <summary>What is shown while the unsaved-changes round runs.</summary>
    public const string CheckingUnsavedText = "Checking every node for unsaved edits…";

    /// <summary>⭐ The screen rectangle of the check's Cancel as last drawn (a rail's measurement that it is on screen where it is shown).</summary>
    internal static (System.Numerics.Vector2 Min, System.Numerics.Vector2 Max) CheckingCancelRect { get; private set; }

    /// <summary>Draws the toast, the check and the confirmation of <paramref name="choice"/>. <paramref name="inline"/>: each part continues the current line (the toolbar); else the parts start their own line (the Start surface).</summary>
    public static void Draw(RunModeChoice? choice, bool inline)
    {
        if (choice is null) return;
        if (choice.Toast is { } toast)
        {
            if (inline) ImGui.SameLine();
            if (toast.Actions is { Count: > 0 }) { if (ImGui.SmallButton(toast.Title + "##mt_toast")) choice.ReplayLastExercise(); }
            else ImGui.TextDisabled(toast.Title);
        }
        if (choice.IsCheckingUnsaved)
        {
            if (inline) ImGui.SameLine();
            ImGui.TextDisabled(CheckingUnsavedText);
            ImGui.SameLine();
            if (ImGui.SmallButton("Cancel##mt_check_cancel")) choice.CancelCheck();
            CheckingCancelRect = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        ConfirmationModal.Draw(choice.Pending);
    }
}

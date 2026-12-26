using ImGuiNET;

namespace Hrot.UI.Common.RunMode;

/// <summary>
/// ⭐⭐ <c>CE-6545</c> — <b>the ONE draw of what makes the run choice's door BUSY</b>: the one toast (what a refused move says), the running unsaved-changes check with its Cancel (R-4001: no timeout, the operator gives up
/// waiting) and the pending confirmation (<see cref="ConfirmationModal"/>). ⭐ Drawn by the toolbar's time control AND by the Start surface — ⛔ before this only the toolbar drew them, and the Start screen shows no toolbar:
/// a question or a check left standing there was invisible and every later click on a Recent row was swallowed (<c>ScenarioDoor.Admit</c> returns while busy).
/// </summary>
public static class RunBusyView
{
    private const float FailureWrap = 640f;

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
        // ⭐ CE-6636 — the Start surface says why the load it came back from was refused (the toolbar's hosts have the status bar's section)
        if (!inline && choice.LastLoadFailureLine is { Length: > 0 } failed)
        {
            // over the wallpaper: wrapped, on the panel's own dark backing
            var at = ImGui.GetCursorScreenPos();
            var size = ImGui.CalcTextSize(failed, false, FailureWrap);
            ImGui.GetWindowDrawList().AddRectFilled(at - new System.Numerics.Vector2(8f, 4f), at + size + new System.Numerics.Vector2(8f, 4f), 0xE6000000u, 4f);
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + FailureWrap);
            ImGui.TextColored(new System.Numerics.Vector4(1f, 0.45f, 0.4f, 1f), failed);
            ImGui.PopTextWrapPos();
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(choice.LastLoadError);
        }
        ConfirmationModal.Draw(choice.Pending);
    }
}

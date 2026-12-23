using System;
using System.IO;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.RunMode;
using Xunit;

namespace Hrot.Presentation.Tests.RunMode;

/// <summary>
/// ⭐ CE-4330 ③ (docs/DESIGN_Recording_Storage.md §3 P1; mockup ③ in <c>docs/UX/recording-storage-visual.svg</c>) — the ONE confirmation drawer
/// (<see cref="ConfirmationModal"/>) draws the close question's radios on a real frame: each with its key's coloured glyph, its label and its muted
/// detail line, Archive preselected, then <i>Close session</i> / Cancel. The frame goes to <c>HROT_RAIL_SHOTS</c> (default: the temp folder's
/// <c>hrot-frames</c>) for the side-by-side with the mockup.
/// </summary>
public sealed class TheCloseQuestionIsDrawnTests
{
    [SkippableFact]
    public void TheCloseQuestionDrawsItsThreeChoices_OnARealFrame()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var ask = RunModeConfirmation.WithChoices("Night attack · exercise — 18:40, recorded. Every station returns to the Start screen.", null,
            "Close the live session", "mt_run_confirm", RunModeConfirmation.CancelLabel, RunModeChoice.CloseChoices, 0,
            new RunModeConfirmation.Button("Close session", null));

        using var frame = UiFrameHarness.Begin(900, 400);
        frame.StepN(6, () => ConfirmationModal.Draw(ask));
        Assert.Equal(0, ask.Selected);                                     // drawing does not move the default
        var dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");
        Directory.CreateDirectory(dir);
        frame.Screenshot(Path.Combine(dir, "ce4330-close-question.png"));
    }

    /// <summary>
    /// ⭐ CE-6587 (the M1 tutorial walk, R-4434) — a pending question whose popup another modal displaced (measured live: the door's question raised as <i>New Scenario</i>'s modal closed) is
    /// opened again while it waits: before, the one-shot open left it invisible and the door busy forever. 🔴 Red-proof (compiles): the re-open condition back to <c>!pending.PopupShown</c> only ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE6587_APendingQuestionThatLostItsPopup_IsOpenedAgain()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var ask = RunModeConfirmation.WithCancel("Save the changes to 'tut-walk-m1'?", null, "Unsaved changes", "mt_run_confirm", new RunModeConfirmation.Button("Discard", null));
        const string id = "Unsaved changes###mt_run_confirm";
        bool open = false;
        using var frame = UiFrameHarness.Begin(900, 400);
        frame.StepN(2, () => { ConfirmationModal.Draw(ask); open = ImGuiNET.ImGui.IsPopupOpen(id); });
        Assert.True(open, "the question is up");
        frame.Step(() =>   // another modal at the same level displaces it (as the closing New Scenario modal did)
        {
            ImGuiNET.ImGui.OpenPopup("Other");
            if (ImGuiNET.ImGui.BeginPopupModal("Other")) { ImGuiNET.ImGui.CloseCurrentPopup(); ImGuiNET.ImGui.EndPopup(); }
            open = ImGuiNET.ImGui.IsPopupOpen(id);
        });
        Assert.False(open, "the displacement happened (else this rail proves nothing)");
        frame.StepN(3, () => { ConfirmationModal.Draw(ask); open = ImGuiNET.ImGui.IsPopupOpen(id); });
        Assert.True(open, "the still-pending question is drawn again");
    }
}

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ 📄 docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19a.2 (CE-4755, EP-1) — who owns the END of a run on a host. Today only <see cref="OnEnded"/>: called ONCE when the exercise goes
/// Running → Ended. With no station flow composed the default is the host's end-of-run summaries (<c>EndOfRunSummaries</c>); a host whose station runs a self-training flow passes it, and then the summaries stay
/// shut — the flow's own debrief page is the end. (<c>OwnsIdleScreen</c> / <c>DrawIdle</c> of T-27 come when the deploy flow is put behind this seam: demand-driven.)
/// </summary>
public interface IStationFlow
{
    /// <summary>The exercise has just ended (once per end).</summary>
    void OnEnded();
}

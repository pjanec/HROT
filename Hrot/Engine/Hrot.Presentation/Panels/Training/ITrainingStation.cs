using Hrot.Training.Contracts;

namespace Hrot.UI.Common.Panels;

/// <summary>⭐ trainee §19a.3 RP-1 — one replica of the station's rack, as the T1 list and the T4 weapon line show it: its id, display name and kind (<c>rifle</c> · <c>pistol</c> · <c>binoculars</c> · <c>rangefinder</c>, the <see cref="Hrot.UI.Common.Rules.IndicatorIcons"/> name).</summary>
public sealed record RackItem(string Id, string Name, string Kind);

/// <summary>Where a station's training flow stands, in the screens' own words (the editor adapter maps its <c>TrainingFlowState</c> onto it by name).</summary>
public enum StationScreenState { Idle, Choosing, Briefing, Loading, WaitingLive, Spawning, Running, Debriefing, Saving, Unloading, OnSite }

/// <summary>How the trainee arrived: logged in at the station (<see cref="Self"/>) or checked in by the instructor's scenario (<see cref="InstructorLed"/>).</summary>
public enum TrainingStationMode { None, Self, InstructorLed }

/// <summary>The verdict the flow built, as the debrief page shows it.</summary>
public sealed record StationVerdictView(Outcome Outcome, double Score, bool Recorded, string? SaveNote);

/// <summary>What the station screens need of the flow's snapshot — immutable; a new instance only when something in it changed.</summary>
public sealed record TrainingFlowView(StationScreenState State, TrainingStationMode Mode, string? Trainee, string LastRefusal, StationVerdictView? Verdict);

/// <summary>
/// ⭐ 📄 docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19a (SS-1…SS-6) — the PORT the trainee-station screens draw through, as <c>IDeployFlow</c> is the deploy screen's.
/// The screens hold NO training logic: every value is the flow's snapshot or a read of the service; a verb answers null when accepted, else why not. Read-only data members are null
/// while a read is pending (or no session). Editor adapter: <c>Hrot.Training.Station.StationSession</c>.
/// </summary>
public interface ITrainingStation
{
    /// <summary>The flow's picture (cheap: cached until something changes).</summary>
    TrainingFlowView? Snapshot { get; }
    /// <summary>The skill areas of the trainee's plan (null while the read is pending).</summary>
    AreaOverview[]? Areas { get; }
    /// <summary>What to do next in the first area (null while pending).</summary>
    Offer? Offer { get; }
    /// <summary>The area whose offer <see cref="Offer"/> holds (null while a read is pending).</summary>
    string? OfferArea { get; }
    /// <summary>The weekly history of <see cref="HistoryArea"/> (T7); null while the read is pending.</summary>
    ProgressHistory? History { get; }
    /// <summary>The area <see cref="History"/> is for (null while pending).</summary>
    string? HistoryArea { get; }
    /// <summary>Asks for the last 12 weeks of <paramref name="area"/> by week (T7): ONE read replaces <see cref="History"/>.</summary>
    void ShowHistory(string area);
    /// <summary>Asks for the offer of <paramref name="area"/> (T3): ONE read replaces <see cref="Offer"/>; <see cref="OfferArea"/> says which area it is for once it arrives.</summary>
    void ShowArea(string area);
    /// <summary>The briefing of the step he chose (null before one is chosen).</summary>
    Briefing? Briefing { get; }
    /// <summary>His progress (null while pending).</summary>
    ProgressSnapshot? Progress { get; }

    string? LogIn(string militaryId, string pin);
    /// <summary>⭐ RP-1 / RP-2 — log in holding <paramref name="replicas"/> (the rack ids he ticked); the flow keeps them for the session. The 2-argument form is <c>replicas = []</c>.</summary>
    string? LogIn(string militaryId, string pin, string[] replicas) => LogIn(militaryId, pin);
    /// <summary>⭐ RP-1 — the station's rack (the replicas normally kept there; inactive or unknown entries skipped), built once per bound station; null when there is no station or no catalogue.</summary>
    RackItem[]? Rack => null;
    /// <summary>⭐ CE-3566 (training §49 DM-1) — T1's hint naming the DEV accounts and their PIN; null when the host's roster holds none.</summary>
    string? DevAccountsHint => null;
        /// <summary>The bound station's id (the T1 rack header); null when unbound.</summary>
    string? StationId => null;
    /// <summary>⭐ RP-4 — the first replica he picked at log-in (T4's weapon line); null when none.</summary>
    RackItem? Weapon => null;
    string? LogOut();
    /// <summary>⭐ CE-4814 ST-6 (§19a.5) — closes the station: the seat's flow goes, the page stops drawing and the host's Start surface shows. Null when accepted, else why not (e.g. a run is active). Default: not closable here.</summary>
    string? CloseStation() => "this station cannot be closed here";
    string? Choose(string stepId);
    string? Back();
    string? Start();
    string? GiveUp();
    /// <summary>⭐ CE-6685 — a run the trainee may end by hand is going (<see cref="GiveUp"/> would act): the screens draw the Give up button.</summary>
    bool CanGiveUp => false;
    string? CloseDebrief();
    /// <summary>What the attempt changes in his progress (T6); null until the service answers, or when none was asked.</summary>
    AttemptPreview? Preview { get; }
    /// <summary>Repeat / Next: close the debrief, and once the flow is back at Choosing, choose <paramref name="stepId"/> (one queued choice; the flow has no such verb). Null when the close was accepted.</summary>
    string? CloseAndChoose(string stepId);
    /// <summary>⭐ §5c (U-4) — Watch replay can start now: the debrief is up, the run was recorded and nothing is being reviewed.</summary>
    bool CanWatchReplay { get; }
    /// <summary>Why <see cref="CanWatchReplay"/> is false (the tooltip); null when it is true.</summary>
    string? WatchReplayReason { get; }
    /// <summary>The cluster shows a review of the run (the station's page yields to it).</summary>
    bool InReview { get; }
    /// <summary>Reviews the run from <paramref name="at"/> sim seconds (the cluster's During Action Review). Null when asked, else why not.</summary>
    string? WatchReplay(double at);
    /// <summary>Ends the review: back to the live run and its debrief. Null when asked, else why not.</summary>
    string? BackToDebrief();
    /// <summary>The run's start on the sim axis (null when there is no run).</summary>
    double? RunStartSim { get; }
    /// <summary>⭐ U-2 (§5e) — the debrief controller of the attempt: begun when the flow enters Debriefing, kept through the review, null outside Debriefing / Saving. Null here ⇒ the screen draws the old generic body.</summary>
    IDebriefController? Debrief => null;
}

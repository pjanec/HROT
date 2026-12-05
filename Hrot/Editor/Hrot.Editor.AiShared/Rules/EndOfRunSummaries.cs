using System;
using Hrot.Common.Infrastructure;
using Hrot.Presentation.Windows;
using Hrot.UI.Common.Panels;

namespace Hrot.Editor.AiShared.Rules;

/// <summary>
/// ⭐ 📄 DESIGN_Trainee_Training_And_Assessment.md §19a.2 (CE-4755, EP-2) — the DEFAULT <see cref="IStationFlow"/>: what a host does when its exercise ends, MOVED unchanged from <see cref="RulesBundle"/>.
/// The Player (<c>TraineeOnly</c>): its OWN summary by the scenario's profile (PH-8) — the trainee debrief under training, the game summary under game; a window with nothing to say is not opened beside one that has, and when
/// NEITHER has content the first profile-on window opens so its why-not shows (R-6). Every other host: Mission summary is focused. <see cref="Openings"/> counts the windows opened (the rails read it through
/// <see cref="RulesBundle.SummaryOpenings"/>). The rising-end DETECTION stays in the bundle (it reads the host's run choice).
/// </summary>
public sealed class EndOfRunSummaries : IStationFlow
{
    private readonly Func<Fdp.Presentation.WindowManager.WindowManager?> _windows;
    private readonly MissionSummaryWindow _mission; private readonly TraineeDebriefWindow _trainee; private readonly GameSummaryWindow _game;
    private readonly bool _traineeOnly; private readonly Func<string, bool>? _featureOn;

    public EndOfRunSummaries(Func<Fdp.Presentation.WindowManager.WindowManager?> windows, MissionSummaryWindow mission, TraineeDebriefWindow trainee, GameSummaryWindow game, bool traineeOnly, Func<string, bool>? featureOn)
    {
        _windows = windows; _mission = mission; _trainee = trainee; _game = game; _traineeOnly = traineeOnly; _featureOn = featureOn;
    }

    /// <summary>How many times an end opened a summary window.</summary>
    public int Openings { get; private set; }

    public void OnEnded()
    {
        var windows = _windows();
        if (!_traineeOnly) { windows?.FocusWindow(_mission.Id); Openings++; return; }
        Func<string, bool> on = _featureOn ?? (_ => true);
        bool training = HudFeatures.TrainingProfile(on), game = HudFeatures.GameProfile(on);
        bool t = training && _trainee.HasContent(), g = game && _game.HasContent();
        if (!t && !g) { if (training) t = true; else if (game) g = true; }
        if (t) { windows?.FocusWindow(_trainee.Id); Openings++; }
        if (g) { windows?.FocusWindow(_game.Id); Openings++; }
    }
}

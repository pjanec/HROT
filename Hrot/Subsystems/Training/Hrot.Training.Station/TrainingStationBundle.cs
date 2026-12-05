using System;
using Fdp.Toolkit.Runner;
using Hrot.UI.Common.Panels;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ CE-4815 C-2a (§19a.6 CF-2 / RV-1) — the trainee station's SCREENS as a UI bundle: <c>RegisterInto</c> registers ONLY <see cref="TrainingStationScreens"/> (a status-bar section drawn every frame through the port over seat 1's
    /// flow). Everything else — the seats, the flow, the end owner, the tick — is the NON-UI <see cref="TrainingStationCore"/>, which a headless host composes too. The <c>Self-training…</c> command is NOT here (RV-7): it lives in the shared
    /// <c>ScenarioMenuCommands.Register</c>. ⛔ Per §3.2 a bundle registers no module, system or participant.
    /// </summary>
    public sealed class TrainingStationBundle : IUiBundle
    {
        private readonly TrainingStationCore _core;
        private readonly Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> _debriefBody;

        /// <summary>The screens this bundle registered (a rail reads them; null before <see cref="RegisterInto"/>).</summary>
        public TrainingStationScreens? Screens { get; private set; }

        /// <param name="core">The host's station core (read through <see cref="TrainingStationCore.StationOf1"/>).</param>
        /// <param name="debriefBody">SS-5 — the existing trainee debrief the generic debrief body wraps.</param>
        public TrainingStationBundle(TrainingStationCore core, Func<Hrot.Presentation.Windows.TraineeDebriefWindow?> debriefBody)
        {
            _core = core ?? throw new ArgumentNullException(nameof(core));
            _debriefBody = debriefBody ?? throw new ArgumentNullException(nameof(debriefBody));
        }

        /// <summary>The core the screens read (a rail asserts it is the host's ONE core).</summary>
        public TrainingStationCore Core => _core;

        public string Name => "TrainingStation";

        public void RegisterInto(UiBundleContext ctx)
        {
            // ⛔ never creates a seat to draw: with no seat-1 flow the section draws nothing and allocates nothing
            Screens = TrainingStationScreens.Register(ctx.Windows.StatusBar, _core.StationOf1, _debriefBody);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;
using Hrot.UI.Common.Adapters;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.RunMode;
using static Hrot.Presentation.Tests.RunChoiceRig;
using System.IO;
using ImGuiNET;
using Hrot.Editor.UiFrameRail;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests;

/// <summary>
/// ⭐⭐⭐ CE-3329 row 21 (user, `2026-10-26`: <i>"One facade."</i>) — <see cref="ClusterTimeTransportAdapter"/> is THE time facade on every
/// host, the editor included: Play / Step / Stop of a dry run are the cluster's transition, ■ in a review returns to live (R-3060), and the
/// session members publish the intents the debug HTTP routes publish (<see cref="ReplaySessionIntents"/>). Also the replay rails of the
/// retired <c>EditorTimeTransportFacade</c> (CE-4051 / CE-4052): the readout is the master's clock and a step reaches the master.
/// 📄 docs/DESIGN_Replay_Time_Axis_And_Review.md §12m.
/// </summary>
[Collection(ImGuiTestCollection.Name)]   // ⭐ CE-4115: the loading-screen frame rails below drive real ImGui frames
public sealed class TheOneTimeFacadeTests
{
    private static (ClusterTimeTransportAdapter Facade, FdpEventBus Bus) In(ClusterState state, ReplayAxis axis = ReplayAxis.Sim,
                                                                           ReplaySession? session = null, double clock = 0, bool running = false)
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);   // ⭐ CE-1436 — the node's ONE cluster view, advanced by its owner (here the test, as ClusterSlave.Tick does)
        var facade = new ClusterTimeTransportAdapter(bus, () => view, () => clock);
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, ReplayAxis = axis });
        if (session != null) bus.PublishManaged(new ReplaySessionUpdateEvent { Session = session });
        bus.Publish(new SwitchTimeModeEvent { TargetMode = running ? Fdp.ModuleHost.Time.TimeMode.Continuous : Fdp.ModuleHost.Time.TimeMode.Deterministic });   // paused unless `running`
        bus.SwapBuffers();
        view.Update();
        facade.Update();
        bus.SwapBuffers();   // drop the setup; what the facade publishes next is all the read buffer holds
        return (facade, bus);
    }

    private static T Published<T>(FdpEventBus bus)
    {
        bus.SwapBuffers();
        var all = bus.ReadManaged<T>().ToList();
        Assert.True(all.Count == 1, $"expected exactly one {typeof(T).Name}, saw {all.Count}");
        return all[0];
    }

    [Fact]
    public void PlayFromEdit_IsTheDryRun_Running_StepFromEdit_IsTheDryRun_Paused()
    {
        var (facade, bus) = In(ClusterState.OperatingEdit);
        facade.TogglePlayPause();
        var play = Published<TransitionStateIntent>(bus);
        Assert.Equal(ClusterState.OperatingPreview, play.TargetState);
        Assert.Equal("Continuous", play.TimeMode);

        var (stepper, bus2) = In(ClusterState.OperatingEdit);
        stepper.Step();
        var step = Published<TransitionStateIntent>(bus2);
        Assert.Equal(ClusterState.OperatingPreview, step.TargetState);
        Assert.Equal("Deterministic", step.TimeMode);
    }

    /// <summary>
    /// ⭐ <c>CE-4054</c> (second half) — Play / Pause in a LIVE run, a replay or a review drive the CLUSTER'S clock (resume / pause intent) and
    /// NEVER start a dry run on top of the run; only Edit's Play is the dry run (the test above). 📄 docs/DESIGN_Replay_Time_Axis_And_Review.md §9a.
    /// 🔴 Red-proof: the Edit guard in <c>TogglePlayPause</c> widened to every state but Idle ⇒ these rows publish a dry-run Enter.
    /// </summary>
    [Theory]
    [InlineData(ClusterState.OperatingLive)]
    [InlineData(ClusterState.OperatingReplay)]
    [InlineData(ClusterState.OperatingReview)]
    public void PlayAndPause_InARun_DriveTheClusterClock_NeverTheDryRun(ClusterState state)
    {
        var (paused, pausedBus) = In(state);
        paused.TogglePlayPause();
        pausedBus.SwapBuffers();
        Assert.Empty(pausedBus.ReadManaged<TransitionStateIntent>());   // no dry run entered on top of the run
        Assert.Single(pausedBus.ReadManaged<ResumeTimeIntent>());

        var (running, runningBus) = In(state, running: true);
        running.TogglePlayPause();
        runningBus.SwapBuffers();
        Assert.Empty(runningBus.ReadManaged<TransitionStateIntent>());
        Assert.Single(runningBus.ReadManaged<PauseTimeIntent>());
    }

    [Theory]
    [InlineData(ClusterState.OperatingPreview, ClusterState.OperatingEdit)]   // a dry run goes back to edit
    [InlineData(ClusterState.OperatingReview,  ClusterState.OperatingLive)]   // R-3060 — ■ in a review = back to live
    [InlineData(ClusterState.OperatingLive,    ClusterState.Idle)]
    [InlineData(ClusterState.OperatingReplay,  ClusterState.Idle)]
    public void Stop_LeavesWhatRuns(ClusterState from, ClusterState to)
    {
        var (facade, bus) = In(from);
        Assert.True(facade.IsStopEnabled);
        facade.Stop();
        Assert.Equal(to, Published<TransitionStateIntent>(bus).TargetState);
    }

    [Fact]
    public void Stop_IsNotOfferedInEdit_LeavingEditIsUnloading()
        => Assert.False(In(ClusterState.OperatingEdit).Facade.IsStopEnabled);

    [Theory]
    [InlineData(ClusterState.OperatingEdit,    TransportMode.Edit)]
    [InlineData(ClusterState.OperatingPreview, TransportMode.Preview)]
    [InlineData(ClusterState.OperatingLive,    TransportMode.Live)]
    [InlineData(ClusterState.OperatingReview,  TransportMode.Review)]
    [InlineData(ClusterState.LoadingReview,    TransportMode.Review)]
    [InlineData(ClusterState.OperatingReplay,  TransportMode.Replay)]
    [InlineData(ClusterState.Idle,             TransportMode.Idle)]
    public void Mode_FollowsTheClusterState(ClusterState state, TransportMode mode)
        => Assert.Equal(mode, In(state).Facade.Mode);

    /// <summary>⭐ CE-4100 ③ (AQ108 D9) — a DAR always has an explicit start: the facade has no "live end" entry (the old <c>EnterReview()</c> default is gone), so every entry names its moment —
    /// even 0 s on the Sim axis is a sim target, not "the live point". 🔴 Red-proof: <c>EnterReview</c> dropping the position (the old null branch) ⇒ both assertions see no target.</summary>
    [Fact]
    public void EnterReview_AlwaysNamesTheMomentItWasAskedFor()
    {
        var (sim, simBus) = In(ClusterState.OperatingLive, ReplayAxis.Sim);
        sim.EnterReview(0);
        var intent = Published<TransitionStateIntent>(simBus);
        Assert.Equal(ClusterState.OperatingReview, intent.TargetState);
        Assert.Equal(0d, intent.TargetSimSeconds);                     // a moment (the run's start), not "the live end"

        var (wall, wallBus) = In(ClusterState.OperatingLive, ReplayAxis.Wall);
        wall.EnterReview(4);
        var w = Published<TransitionStateIntent>(wallBus);
        Assert.Null(w.TargetSimSeconds);
        Assert.Equal(4 * TimeSpan.TicksPerSecond, w.TargetWallTicks);
    }

    [Fact]
    public void EnterReview_AndSeek_MeanTheActiveAxis()
    {
        var (sim, simBus) = In(ClusterState.OperatingLive, ReplayAxis.Sim);
        sim.EnterReview(12.5);
        var simEntry = Published<TransitionStateIntent>(simBus);
        Assert.Equal(12.5, simEntry.TargetSimSeconds);
        Assert.Equal(0, simEntry.TargetWallTicks);

        var (wall, wallBus) = In(ClusterState.OperatingReview, ReplayAxis.Wall);
        wall.Seek(3.0);
        var seek = Published<SeekReplayIntent>(wallBus);
        Assert.Null(seek.TargetSimSeconds);
        Assert.Equal(3 * TimeSpan.TicksPerSecond, seek.TargetWallTicks);

        var (simSeeker, simSeekBus) = In(ClusterState.OperatingReplay, ReplayAxis.Sim);
        simSeeker.Seek(7.25);
        Assert.Equal(7.25, Published<SeekReplayIntent>(simSeekBus).TargetSimSeconds);
    }

    /// <summary>⭐ CE-3330 E3 — a review from LIVE goes by the run's sim seconds (no session, no wall zero there), on either axis.</summary>
    [Theory]
    [InlineData(ReplayAxis.Sim)]
    [InlineData(ReplayAxis.Wall)]
    public void EnterReviewAtSim_PublishesAReviewEntryWithTheSimTarget_OnEitherAxis(ReplayAxis axis)
    {
        var (facade, bus) = In(ClusterState.OperatingLive, axis);
        facade.EnterReviewAtSim(95.5);
        var intent = Published<TransitionStateIntent>(bus);
        Assert.Equal(ClusterState.OperatingReview, intent.TargetState);
        Assert.Equal(95.5, intent.TargetSimSeconds);
        Assert.Equal(0, intent.TargetWallTicks);
    }

    [Fact]
    public void TheFacadeExposesTheSessionLayer()
    {
        var session = new ReplaySession { Active = true, IsReview = true };
        Assert.Same(session, In(ClusterState.OperatingReview, ReplayAxis.Sim, session).Facade.Session);
        Assert.False(In(ClusterState.OperatingLive).Facade.Session is { Active: true });   // CE-1436: the view's empty session, not a null
    }

    [Fact]
    public void ExitReview_AndSetAxis_AreTheMastersIntents()
    {
        var (facade, bus) = In(ClusterState.OperatingReview);
        facade.ExitReview();
        Assert.Equal(ClusterState.OperatingLive, Published<TransitionStateIntent>(bus).TargetState);

        var (axisFacade, axisBus) = In(ClusterState.OperatingReplay);
        axisFacade.SetAxis(ReplayAxis.Wall);
        Assert.Equal(ReplayAxis.Wall, Published<SetReplayAxisIntent>(axisBus).Axis);
    }

    /// <summary>⭐ CE-3329 §12n — a loop is asked of the master in the ACTIVE axis's unit: sim bounds on Sim (no wall bounds), wall bounds
    /// on Wall (no sim bounds); clearing is the all-null request. The facade holds nothing — the master does.</summary>
    [Fact]
    public void SetLoop_AndClearLoop_AreTheMastersIntents_OnTheActiveAxis()
    {
        var (sim, simBus) = In(ClusterState.OperatingReplay, ReplayAxis.Sim);
        sim.SetLoop(2, 5);
        var onSim = Published<SetReplayLoopIntent>(simBus);
        Assert.Equal(2, onSim.FromSimSeconds); Assert.Equal(5, onSim.ToSimSeconds);
        Assert.Null(onSim.FromSeconds); Assert.Null(onSim.ToSeconds);

        var (wall, wallBus) = In(ClusterState.OperatingReplay, ReplayAxis.Wall);
        wall.SetLoop(2, 5);
        var onWall = Published<SetReplayLoopIntent>(wallBus);
        Assert.Equal(2, onWall.FromSeconds); Assert.Equal(5, onWall.ToSeconds);
        Assert.Null(onWall.FromSimSeconds); Assert.Null(onWall.ToSimSeconds);

        var (clearer, clearBus) = In(ClusterState.OperatingReplay, ReplayAxis.Sim);
        clearer.ClearLoop();
        var cleared = Published<SetReplayLoopIntent>(clearBus);
        Assert.Null(cleared.FromSeconds); Assert.Null(cleared.ToSeconds);
        Assert.Null(cleared.FromSimSeconds); Assert.Null(cleared.ToSimSeconds);
    }

    /// <summary>⭐ CE-3329 §12n — <c>Loop</c> reads the session's bounds (wall seconds after the zero): as they are on Wall, through the
    /// session's map on Sim, and as wall when there is no sim axis; nothing without a loop or a session.</summary>
    [Fact]
    public void Loop_IsTheSessionsBounds_OnTheActiveAxis()
    {
        const long zero = 1_000_000L;
        var map = Fdp.Core.FlightRecorder.ReplayTimeMap.FromFrames(
            new[] { zero, zero + 10 * TimeSpan.TicksPerSecond }, new[] { 0.0, 5.0 },     // sim runs at half the wall's pace
            new[] { Fdp.Core.FlightRecorder.FrameFlags.None, Fdp.Core.FlightRecorder.FrameFlags.None });
        Assert.True(map.HasSimTime);
        var session = new ReplaySession { Active = true, ZeroWallTicks = zero, TimeMap = map, LoopFromSeconds = 2, LoopToSeconds = 4 };

        Assert.Equal((2.0, 4.0), In(ClusterState.OperatingReplay, ReplayAxis.Wall, session).Facade.Loop);
        var onSim = In(ClusterState.OperatingReplay, ReplayAxis.Sim, session).Facade.Loop!.Value;
        Assert.Equal(1.0, onSim.From, 6); Assert.Equal(2.0, onSim.To, 6);

        var noMap = new ReplaySession { Active = true, ZeroWallTicks = zero, LoopFromSeconds = 2, LoopToSeconds = 4 };
        Assert.Equal((2.0, 4.0), In(ClusterState.OperatingReplay, ReplayAxis.Sim, noMap).Facade.Loop);   // v6: the wall values

        Assert.Null(In(ClusterState.OperatingReplay, ReplayAxis.Sim, new ReplaySession { Active = true, ZeroWallTicks = zero, TimeMap = map }).Facade.Loop);
        Assert.Null(In(ClusterState.OperatingReplay, ReplayAxis.Sim).Facade.Loop);                       // no session yet
    }

    [Fact]
    public void LivePoint_IsTheSessionsOnTheActiveAxis_AndNothingOutsideAReview()
    {
        var review = new ReplaySession { Active = true, IsReview = true, LivePointSimSeconds = 31.4, LivePointSeconds = 38.2 };
        Assert.Equal(31.4, In(ClusterState.OperatingReview, ReplayAxis.Sim, review).Facade.LivePoint);
        Assert.Equal(38.2, In(ClusterState.OperatingReview, ReplayAxis.Wall, review).Facade.LivePoint);

        var replay = new ReplaySession { Active = true, IsReview = false };
        Assert.Null(In(ClusterState.OperatingReplay, ReplayAxis.Sim, replay).Facade.LivePoint);
        Assert.Null(In(ClusterState.OperatingLive).Facade.LivePoint);
    }

    /// <summary>The retired editor facade's replay rails (CE-4051 / CE-4052), on the one facade: the readout is the clock it is given (the
    /// master's), not a recorded frame's, and a step while paused is a step intent for the master — not another pause.</summary>
    [Fact]
    public void InAReplay_TheReadoutIsTheMastersClock_AndAPausedStepReachesTheMaster()
    {
        var (facade, bus) = In(ClusterState.OperatingReplay, clock: 42.5);
        Assert.Equal(42.5, facade.TotalTime, 6);
        Assert.True(facade.IsPaused);
        facade.StepBy(1f / 60f);
        Assert.Equal(1f / 60f, Published<StepTimeIntent>(bus).DeltaSeconds, 5);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3351</c> — in a review / replay the cluster clock is WALL seconds after the session's zero; <c>TotalTime</c> (the run's sim clock, what the
    /// readout, the branch question and the "behind live" count read) is the session's map at that moment, and <c>ClockSeconds</c> keeps the raw clock
    /// (the timeline cursor's). 📐 Measured before the fix: a sim seek to 4.0 read 4.449. No map (a v6 recording) and outside a replay: the clock as is.
    /// </summary>
    [Fact]
    public void CE3351_InAReplayOrReview_TotalTimeIsTheSimOfTheClocksWallMoment_ClockSecondsIsTheClock()
    {
        const long zero = 1_000_000L;
        var map = Fdp.Core.FlightRecorder.ReplayTimeMap.FromFrames(
            new[] { zero, zero + 10 * TimeSpan.TicksPerSecond }, new[] { 0.0, 5.0 },     // sim runs at half the wall's pace
            new[] { Fdp.Core.FlightRecorder.FrameFlags.None, Fdp.Core.FlightRecorder.FrameFlags.None });
        var session = new ReplaySession { Active = true, ZeroWallTicks = zero, TimeMap = map };

        foreach (var state in new[] { ClusterState.OperatingReplay, ClusterState.OperatingReview })
            foreach (var axis in new[] { ReplayAxis.Sim, ReplayAxis.Wall })   // the run's sim time whatever the timeline's axis
            {
                var facade = In(state, axis, session, clock: 8).Facade;
                Assert.Equal(4.0, facade.TotalTime, 6);
                Assert.Equal(8.0, facade.ClockSeconds, 6);
            }

        var v6 = In(ClusterState.OperatingReplay, ReplayAxis.Sim, new ReplaySession { Active = true, ZeroWallTicks = zero }, clock: 8).Facade;
        Assert.Equal(8.0, v6.TotalTime, 6);
        var live = In(ClusterState.OperatingLive, ReplayAxis.Sim, session, clock: 8).Facade;   // live: the kernel's clock IS sim
        Assert.Equal(8.0, live.TotalTime, 6);
    }

    // ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════
    // ⭐⭐⭐ CE-4097 (AQ108 §2.8) — the run choice: ▶ / ■ from Edit follow the ARMED mode (R1–R3), through the ONE facade.
    // The scenario actions are the session's (IRunScenarioControl, faked here); the cluster is the real adapter on a real bus.
    // ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// ⭐ CE-3405 (AQ108 §0 R1′) — SWITCH NOW: ▶ from Edit is ALWAYS the dry run, whatever is armed; the indicator's <c>Choose(Live)</c> switches at once — unchanged ⇒ exactly one <c>LoadForLive(loaded scenario)</c> and NO resume (the
    /// briefing, paused at 0:00); changed ⇒ the door's "Save / Discard / Cancel" (Save = SaveCurrent THEN LoadForLive, Discard = LoadForLive, Cancel = nothing, the armed mode unchanged); never saved ⇒ "Save as… and go live / Cancel"; <c>Choose(AAR)</c> ⇒
    /// <c>OpenRecording(LastExercise)</c> at its start.
    /// 🔴 Red-proof: SwitchToLive's door call dropped ⇒ no load; the Save arm dropping SaveCurrent; Play's Preview arm not entering the dry run; the load going out with the resume ⇒ the Resumes assert.
    /// </summary>
    [Fact]
    public void CE3405_PlayFromEdit_IsAlwaysThePreview_AndTheIndicatorSwitchesTheModeAtOnce()
    {
        var armedLive = With(ClusterState.OperatingEdit, RunArmed.Live);
        armedLive.F.UserPlayPause();
        Assert.Equal(ClusterState.OperatingPreview, Sent<TransitionStateIntent>(armedLive).Single().TargetState);   // ▶ never follows the armed mode
        Assert.Empty(armedLive.C.Calls);

        var live = With(ClusterState.OperatingEdit, RunArmed.Preview, UnsavedAnswer.Unchanged);
        live.Choice.Choose(RunArmed.Live);
        Assert.Equal(new[] { "LoadForLive:hill-attack" }, live.C.Calls);   // exactly one, at once
        Assert.Null(live.Choice.Pending);
        Assert.Equal(RunArmed.Live, live.Choice.Armed);                    // the switch sets the armed fact too
        Assert.Empty(Sent<TransitionStateIntent>(live));
        Hear(live, ClusterState.OperatingLive);
        Assert.Empty(Resumes(live));                                       // ⛔ no resume: the briefing, paused at 0:00

        var changed = With(ClusterState.OperatingEdit, RunArmed.Preview, UnsavedAnswer.Changed);
        changed.Choice.Choose(RunArmed.Live);
        Assert.Empty(changed.C.Calls);                                      // nothing until the user answers
        var ask = changed.Choice.Pending!;
        Assert.Equal(new[] { "Save", "Discard", "Cancel" }, ask.Buttons.Select(b => b.Label));
        ask.Resolve(ask.Buttons[2]);                                        // Cancel
        Assert.Empty(changed.C.Calls);
        Assert.Equal(RunArmed.Preview, changed.Choice.Armed);               // a cancelled switch changes nothing
        changed.Choice.Choose(RunArmed.Live);
        changed.Choice.Pending!.Resolve(changed.Choice.Pending.Buttons[0]); // Save
        Assert.Equal(new[] { "SaveCurrent", "LoadForLive:hill-attack" }, changed.C.Calls);   // in THAT order
        var discard = With(ClusterState.OperatingEdit, RunArmed.Preview, UnsavedAnswer.Changed);
        discard.Choice.Choose(RunArmed.Live);
        discard.Choice.Pending!.Resolve(discard.Choice.Pending.Buttons[1]); // Discard
        Assert.Equal(new[] { "LoadForLive:hill-attack" }, discard.C.Calls);

        // never saved: today's "Save as… and go live" (the door would only offer Discard)
        var never = With(ClusterState.OperatingEdit, RunArmed.Preview, UnsavedAnswer.NeverSaved);
        never.C.LoadedScenarioName = null;
        string? asked = null;
        never.Choice.SaveAsPrompt = onNamed => { asked = "prompted"; onNamed("fresh-one"); };
        never.Choice.Choose(RunArmed.Live);
        var naming = never.Choice.Pending!;
        Assert.Equal(new[] { "Save as… and go live", "Cancel" }, naming.Buttons.Select(b => b.Label));
        Assert.Empty(never.C.Calls);
        naming.Resolve(naming.Buttons[0]);
        Assert.Equal("prompted", asked);
        Assert.Equal(new[] { "LoadForLive:fresh-one" }, never.C.Calls);   // the host's dialog saved; the choice loads THAT name live

        // AAR: the last exercise (set by ■ in a live run) at its start
        var aar = With(ClusterState.OperatingLive, RunArmed.Live);
        aar.F.Stop();                                                       // no ender on this host: today's ■ — LastExercise = RunId
        aar.C.Calls.Clear();
        Hear(aar, ClusterState.OperatingEdit);
        aar.Choice.Choose(RunArmed.AAR);
        Assert.Equal(new[] { $"OpenRecording:{RunId}" }, aar.C.Calls);
        Assert.Equal(RunArmed.AAR, aar.Choice.Armed);
    }

    /// <summary>⭐ a switch asked while a confirmation is open does not stack a second question or load (the dialog is modal).</summary>
    [Fact]
    public void CE4097_PlayWhileAConfirmationIsOpen_IsIgnored()
    {
        var rig = With(ClusterState.OperatingEdit, RunArmed.Live, UnsavedAnswer.Changed);
        rig.Choice.Choose(RunArmed.Live);
        var first = rig.Choice.Pending;
        rig.Choice.Choose(RunArmed.Live);
        Assert.Same(first, rig.Choice.Pending);
        Assert.Equal(1, rig.Q.Asked);
    }

    /// <summary>
    /// ⭐ R2 / AQ108 D5 — ■ goes back to where the run came from, the armed mode stays: Preview → the dry run's exit and Review → live (both TODAY's
    /// intents); Live → <c>OpenForEdit(the active exercise's scenario)</c> with Live still armed, <c>LastExercise</c> = the run, and the cluster
    /// NEVER sent to plain Idle; Replay → seek to 0, still AAR. The scenario is the INVENTORY's, not whatever the session last loaded.
    /// 🔴 Red-proof: StopLive's <c>OpenForEdit</c> replaced by <c>_transport.StopRaw()</c> ⇒ the Live row publishes an Idle transition.
    /// </summary>
    [Fact]
    public void CE4097_Stop_FollowsR2()
    {
        var preview = With(ClusterState.OperatingPreview, RunArmed.Preview);
        preview.F.Stop();
        Assert.Equal(ClusterState.OperatingEdit, Sent<TransitionStateIntent>(preview).Single().TargetState);
        Assert.Empty(preview.C.Calls);

        var review = With(ClusterState.OperatingReview, RunArmed.Live);
        review.F.Stop();
        Assert.Equal(ClusterState.OperatingLive, Sent<TransitionStateIntent>(review).Single().TargetState);
        Assert.Empty(review.C.Calls);

        var live = With(ClusterState.OperatingLive, RunArmed.Live, clock: 754, inventoryScenario: "from-the-inventory");
        live.C.LoadedScenarioName = "something-else";
        live.F.Stop();
        Assert.Equal(new[] { "OpenForEdit:from-the-inventory" }, live.C.Calls);
        Assert.Empty(Sent<TransitionStateIntent>(live));                    // ⛔ never Idle
        Assert.Equal(RunArmed.Live, live.Choice.Armed);
        Assert.Equal(RunId, live.Choice.LastExercise);
        Assert.Equal("Exercise recorded (12:34) — open the AAR", live.Choice.Toast!.Title);

        var replay = With(ClusterState.OperatingReplay, RunArmed.AAR);
        replay.F.Stop();
        var seek = Sent<SeekReplayIntent>(replay).Single();
        Assert.Equal(0, seek.TargetWallTicks);
        Assert.Equal(0, seek.TargetSimSeconds ?? 0);
        Assert.Empty(Sent<TransitionStateIntent>(replay));
        Assert.Equal(RunArmed.AAR, replay.Choice.Armed);
    }

    private sealed class FakeEnder : IExerciseEnder
    {
        public bool CanEnd { get; set; } = true;
        public bool HasEnded { get; set; }
        public int Ended;
        public bool End() { Ended++; return true; }
    }

    /// <summary>⭐ CE-4322 (L-3, LC-17) — with an ender on the host, ■ in Live asks ONCE "End the exercise? / Keep running": Keep running changes nothing; End asks the ender.
    /// ⭐ CE-3413 (R2″) — and the world STAYS in Live (the end no longer leaves it). ✅ Red-proof: Stop ignoring the ender ⇒ OpenForEdit at once, no question ⇒ red.</summary>
    [Fact]
    public void CE4322_StopInLive_AsksToEndTheExercise_AndStaysInLive()
    {
        var live = With(ClusterState.OperatingLive, RunArmed.Live, clock: 754, inventoryScenario: "from-the-inventory");
        var ender = new FakeEnder();
        live.F.Ender = ender;
        live.F.Stop();
        var ask = live.Choice.Pending!;
        Assert.Equal(new[] { "End the exercise", "Keep running" }, ask.Buttons.Select(b => b.Label));   // ⭐ R-8: the closing button is worded as story ⑤ says
        Assert.Contains("Keep running cancels", ask.Text);
        Assert.Empty(live.C.Calls);                                                   // nothing yet
        ask.Resolve(ask.Buttons[1]);                                                  // Cancel: keep running
        Assert.Empty(live.C.Calls);
        Assert.Equal(0, ender.Ended);

        live.F.Stop();
        live.Choice.Pending!.Resolve(live.Choice.Pending.Buttons[0]);                 // End the exercise
        Assert.Equal(1, ender.Ended);
        ender.CanEnd = false;                                                         // the result is written…
        for (int i = 0; i < 400; i++) live.Choice.Update();                           // …and however long we wait, ⛔ nothing leaves Live by itself (R2″)
        Assert.Empty(live.C.Calls);
        Assert.Empty(Sent<TransitionStateIntent>(live));

        var noEnder = With(ClusterState.OperatingLive, RunArmed.Live, inventoryScenario: "from-the-inventory");
        noEnder.F.Stop();
        Assert.Equal(new[] { "OpenForEdit:from-the-inventory" }, noEnder.C.Calls);    // no ender on the host: today's ■
    }

    /// <summary>⭐ D14 — with recording OFF the same ■ ends the run with the plain note and offers no replay.</summary>
    [Fact]
    public void CE4097_StopInAnUnrecordedLiveRun_SaysTheRunEnded_WithNoReplay()
    {
        var live = With(ClusterState.OperatingLive, RunArmed.Live, runNotRecorded: true);
        live.F.Stop();
        Assert.Equal("Live run ended", live.Choice.Toast!.Title);
        Assert.Null(live.Choice.Toast!.Actions);
    }

    /// <summary>⭐ A host with NO scenario session keeps today's ■ in a live run (to Idle) — hosts without a session are unchanged.</summary>
    [Fact]
    public void CE4097_AHostWithNoSession_KeepsTodaysStopInLive()
    {
        var live = With(ClusterState.OperatingLive, RunArmed.Live, withControl: false);
        live.F.Stop();
        Assert.Equal(ClusterState.Idle, Sent<TransitionStateIntent>(live).Single().TargetState);
    }

    /// <summary>
    /// ⭐ R1 — no ▶ / Step / ■ ever changes the armed mode; only <c>Choose</c> does. Checked in every running state with Live armed.
    /// 🔴 Red-proof: StopLive setting <c>Armed = RunArmed.Preview</c>.
    /// </summary>
    [Theory]
    [InlineData(ClusterState.OperatingEdit)]
    [InlineData(ClusterState.OperatingPreview)]
    [InlineData(ClusterState.OperatingLive)]
    [InlineData(ClusterState.OperatingReview)]
    [InlineData(ClusterState.OperatingReplay)]
    public void CE4097_R1_NoPlayStepOrStopChangesTheArmedMode(ClusterState state)
    {
        var rig = With(state, RunArmed.Live);
        rig.F.UserPlayPause();
        rig.F.UserStep();
        if (state != ClusterState.OperatingEdit) rig.F.Stop();
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);

        var edit = With(ClusterState.OperatingEdit, RunArmed.Live);
        edit.Choice.PickRecording = () => { };
        edit.Choice.Choose(RunArmed.AAR);                                   // …and Choose is the one thing that does
        Assert.Equal(RunArmed.AAR, edit.Choice.Armed);
    }

    // ── ⭐ CE-3341 (AQ108 §2.14, D12a) — the armed mode is the CLUSTER's: READ from its view, written ONLY by the indicator (⭐ CE-1443 / R-1043: no open sends it) ─────────────────────────

    private static List<SetRunSettingsIntent> Ops(Rig rig) => Sent<SetRunSettingsIntent>(rig);

    /// <summary>
    /// S1 — the choice reads the cluster's armed mode: the master's BOOTSTRAP mode (what its first broadcast says) shows, the view's value wins whenever it CHANGES; an unchanged cluster value never overrides what this host armed.
    /// 🔴 Red-proof: <c>Armed</c> returning the local value only (the cluster branch removed) ⇒ the <c>Hear</c> rows.
    /// </summary>
    [Theory]
    [InlineData(RunArmed.Live, ClusterArmedMode.Preview, RunArmed.Preview)]
    [InlineData(RunArmed.Preview, ClusterArmedMode.AAR, RunArmed.AAR)]
    public void CE3341_S1_TheChoiceReadsTheClustersArmedMode(RunArmed initial, ClusterArmedMode heard, RunArmed expected)
    {
        var rig = With(ClusterState.OperatingEdit, initial);
        Assert.Equal(initial, rig.Choice.Armed);                            // the master's bootstrap armed mode shows (R-1043: there is no host default on the choice)
        Hear(rig, ClusterState.OperatingEdit, armed: heard);
        Assert.Equal(expected, rig.Choice.Armed);
        Hear(rig, ClusterState.OperatingEdit, armed: ClusterArmedMode.Live);
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);                      // …and back: the bootstrap mode does not pull it
        Assert.Empty(Ops(rig));                                             // reading sends nothing
    }

    /// <summary>
    /// S2 — the indicator's <c>Choose(Live)</c> from Edit publishes exactly ONE <c>SetRunSettingsIntent{Armed=Live}</c>, shows Live at once, and a LATER cluster change wins.
    /// 🔴 Red-proof: <c>Arm</c> without <c>SendArmed</c> ⇒ the count; the optimistic local removed ⇒ the first assert; the change detector removed ⇒ the last.
    /// </summary>
    [Fact]
    public void CE3341_S2_ChooseSendsOneOp_ShowsAtOnce_AndALaterClusterChangeWins()
    {
        var rig = With(ClusterState.OperatingEdit, RunArmed.Preview);
        Hear(rig, ClusterState.OperatingEdit, armed: ClusterArmedMode.Preview);   // the cluster agrees with the editor's default
        rig.Choice.Choose(RunArmed.Live);
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);                      // optimistic: before any broadcast
        var op = Assert.Single(Ops(rig));
        Assert.Equal(ClusterArmedMode.Live, op.Armed);
        Assert.Null(op.RecordLiveRuns);                                     // one setting only: the other is "no change"
        Hear(rig, ClusterState.OperatingEdit, armed: ClusterArmedMode.Live);      // the master echoes our op
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);
        Hear(rig, ClusterState.OperatingEdit, armed: ClusterArmedMode.Preview);   // another host armed Preview afterwards
        Assert.Equal(RunArmed.Preview, rig.Choice.Armed);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1443</c> S3 (R-1043) — a scenario LOAD goes into the cluster's CURRENT armed mode, resolved ONCE (<c>RunModeChoice.LoadTarget</c> → <c>ScenarioDoor.Load</c>): Live armed ⇒ the live load, Preview armed ⇒ the edit open,
    /// AAR armed ⇒ the last load's mode (its own rail, <c>R1043_WithAarArmed_ALoadGoesIntoTheLastLoadsMode</c>). It SENDS no armed mode (S4), for the operator's door call and for an HTTP caller's own asker alike.
    /// 🔴 Red-proofs: <c>LoadTarget</c> always <c>Scenario</c> ⇒ the Live row; always <c>Live</c> ⇒ the Preview / AAR rows; <c>Door.Load</c> ignoring <c>LoadTarget</c> ⇒ the same; the door's <c>LoadTarget</c> not bound by the choice ⇒ the Live row.
    /// </summary>
    [Theory]
    [InlineData(RunArmed.Live, "LoadForLive:other")]
    [InlineData(RunArmed.Preview, "OpenForEdit:other")]
    public void CE1443_S3_ALoadGoesIntoTheClustersArmedMode(RunArmed armed, string raw)
    {
        var rig = With(ClusterState.OperatingEdit, armed, withDoor: true);
        Assert.Equal(armed == RunArmed.Live ? DoorOpen.Live : DoorOpen.Scenario, rig.Choice.LoadTarget);
        rig.Choice.Door!.Load("other");
        Assert.Equal(new[] { raw }, rig.C.Calls);

        var http = With(ClusterState.OperatingEdit, armed, withDoor: true);
        http.Choice.Door!.Load("other", new RefusingAsker());
        Assert.Equal(new[] { raw }, http.C.Calls);                           // the same resolution for every caller of the one load
    }

    /// <summary>
    /// ⭐⭐ R-1043 (user-approved) — with AAR armed a Load goes into the mode the cluster's LAST load went into (<c>ClusterView.LastLoadMode</c>, the master's), so every host resolves it alike.
    /// 🔴 Mutation: <c>LoadTarget</c>'s AAR arm back to "always editing" ⇒ the Live row ⇒ red.
    /// </summary>
    [Theory]
    [InlineData(ClusterArmedMode.Live, DoorOpen.Live)]
    [InlineData(ClusterArmedMode.Preview, DoorOpen.Scenario)]
    public void R1043_WithAarArmed_ALoadGoesIntoTheLastLoadsMode(ClusterArmedMode lastLoad, DoorOpen expected)
    {
        var rig = With(ClusterState.OperatingEdit, RunArmed.AAR, withDoor: true);
        Hear(rig, ClusterState.OperatingEdit, armed: ClusterArmedMode.AAR, lastLoad: lastLoad);
        Assert.Equal(expected, rig.Choice.LoadTarget);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1443</c> S4 (R-1043; withdraws CE-3341 decision ③) — NO open sends an armed mode: not the load of any armed mode, not an edit open, not a live load, not a recording open (which keeps its <c>LastExercise</c> bookkeeping for every caller);
    /// the indicator's <c>Choose</c> is still the one writer (S2). The armed mode a load found is the armed mode it leaves.
    /// 🔴 Red-proofs: any open calling <c>SendArmed</c> (the withdrawn hook back) ⇒ the op count; <c>RecordingOpening</c> removed ⇒ the <c>LastExercise</c> row.
    /// </summary>
    [Fact]
    public void CE1443_S4_NoOpenSendsAnArmedMode_OnlyTheIndicatorDoes()
    {
        foreach (var armed in new[] { RunArmed.Live, RunArmed.Preview, RunArmed.AAR })
        {
            var rig = With(ClusterState.OperatingEdit, armed, withDoor: true);
            rig.Choice.Door!.Load("a");
            rig.Choice.OpenScenario("b");
            rig.Choice.Door!.LoadLive("c");
            rig.Choice.OpenRecording(RunId);
            Assert.Equal(4, rig.C.Calls.Count);
            Assert.Empty(Ops(rig));                                          // not one SetRunSettingsIntent
            Assert.Equal(armed, rig.Choice.Armed);                           // and the mode is where the cluster had it
            Assert.Equal(RunId, rig.Choice.LastExercise);                    // the bookkeeping is unchanged
        }
        var choose = With(ClusterState.OperatingEdit, RunArmed.Preview, withDoor: true);
        choose.Choice.Choose(RunArmed.Live);
        Assert.Single(Ops(choose));                                          // the indicator still writes it
    }

    /// <summary>
    /// S5 — ■ in Live returns to editing through the RAW open: no armed op, and Live stays armed (R2) through the Idle → Edit that follows. S6 — reaching OperatingEdit no longer resets
    /// the armed mode (the D12 hook is gone): the bootstrap mode is Preview, a load later it is still Live. A dry run's exit keeps its armed mode too.
    /// 🔴 Red-proofs: StopLive arming ⇒ the ■ op row; the D12 reset restored in <c>OnClusterState</c> ⇒ the S6 rows.
    /// </summary>
    [Fact]
    public void CE3341_S5_S6_StopInLiveSendsNothing_AndReachingEditNoLongerResetsTheArmedMode()
    {
        var live = With(ClusterState.OperatingEdit, RunArmed.Preview);
        live.Choice.Choose(RunArmed.Live);
        Ops(live);                                                          // (drain the arming op)
        Hear(live, ClusterState.OperatingLive, armed: ClusterArmedMode.Live);
        live.F.Stop();
        Assert.Empty(Ops(live));                                            // S5: ■ sends no armed mode …
        Assert.Contains("OpenForEdit:hill-attack", live.C.Calls);           // … it is the raw return to the scenario
        Assert.Equal(RunArmed.Live, live.Choice.Armed);
        Hear(live, ClusterState.Idle);
        Hear(live, ClusterState.OperatingEdit);                             // S6: the scenario is up for editing again
        Assert.Equal(RunArmed.Live, live.Choice.Armed);                     // the bootstrap mode is Preview — not applied
        Hear(live, ClusterState.Idle);
        Hear(live, ClusterState.OperatingEdit);                             // …nor by any later load (no open sends an armed mode, R-1043)
        Assert.Equal(RunArmed.Live, live.Choice.Armed);

        // a dry run's exit is Edit again: the mode armed through the preview's confirmation stays
        var preview = With(ClusterState.OperatingEdit, RunArmed.Preview);
        Hear(preview, ClusterState.OperatingPreview);
        preview.Choice.Choose(RunArmed.Live);
        preview.Choice.Pending!.Resolve(preview.Choice.Pending.Buttons[0]);
        Hear(preview, ClusterState.OperatingEdit);
        Assert.Equal(RunArmed.Live, preview.Choice.Armed);
    }

    /// <summary>⭐ CE-3405 — a host with no scenario session (SimHost, IG) keeps ▶ greyed in Edit with its reason (it has nothing of its own to preview), and the switch to Live is greyed with ITS reason (Choose does nothing).</summary>
    [Fact]
    public void CE3405_AHostWithNoSession_KeepsPlayGreyedInEdit_AndGreysTheSwitchToLiveWithAReason()
    {
        var rig = With(ClusterState.OperatingEdit, RunArmed.Live, withControl: false);
        Assert.False(rig.F.IsUserPlayEnabled());
        Assert.False(rig.F.IsUserStepEnabled());
        Assert.Equal(RunModeChoice.NoSessionPlayReason, rig.Choice.PlayDisabledReason);
        rig.F.UserPlayPause();
        Assert.Empty(Sent<TransitionStateIntent>(rig));
        var live = rig.Choice.Moves().Single(m => m.Target == RunArmed.Live);
        Assert.False(live.Enabled);
        Assert.Contains("No scenario session", live.DisabledReason);
        rig.Choice.Choose(RunArmed.Live);
        Assert.Null(rig.Choice.Pending);
        Assert.Empty(Sent<SetRunSettingsIntent>(rig));                      // nothing armed either
        Assert.True(With(ClusterState.OperatingLive, withControl: false, clock: 5).F.IsUserPlayEnabled());   // only EDIT is greyed: a run on such a host plays
    }

    /// <summary>⭐ A facade with NO run choice attached keeps today's Step from Edit (hosts that attach none are unchanged).</summary>
    [Fact]
    public void CE4097_WithoutAChoice_StepFromEditIsStillTheDryRunPaused()
    {
        var (facade, bus) = In(ClusterState.OperatingEdit);
        Assert.Null(facade.RunChoice);
        facade.Step();
        Assert.Equal("Deterministic", Published<TransitionStateIntent>(bus).TimeMode);
    }

    /// <summary>
    /// ⭐ The readings the choice and the indicator need come off the broadcasts the adapter already drains: <c>RecordsLiveRuns</c> (a run: not
    /// <c>RunNotRecorded</c>; before one: the setting, not <c>RecordLiveRunsOff</c>) and <c>ActiveExerciseScenario</c> (broadcast exercise → inventory item).
    /// 🔴 Red-proof: <c>RecordsLiveRuns</c> ignoring <c>_runNotRecorded</c>.
    /// </summary>
    [Fact]
    public void CE4097_TheFacadeReadsRecordingAndTheRunsScenarioFromTheBroadcasts()
    {
        Assert.True(With(ClusterState.OperatingLive).F.RecordsLiveRuns);
        Assert.False(With(ClusterState.OperatingLive, runNotRecorded: true).F.RecordsLiveRuns);
        Assert.True(With(ClusterState.OperatingEdit, recordLiveRunsOff: false).F.RecordsLiveRuns);
        Assert.False(With(ClusterState.OperatingEdit, recordLiveRunsOff: true).F.RecordsLiveRuns);
        Assert.True(With(ClusterState.OperatingLive, runNotRecorded: false, recordLiveRunsOff: true).F.RecordsLiveRuns);   // a run's own flag, not the setting

        Assert.Equal("hill-attack", With(ClusterState.OperatingLive).F.ActiveExerciseScenario);
        Assert.Null(With(ClusterState.OperatingLive, inventoryScenario: null).F.ActiveExerciseScenario);
        Assert.Equal(RunId, With(ClusterState.OperatingLive).F.ActiveExercise);
    }

    /// <summary>
    /// ⭐ CE-3405 — the switch to Live lands PAUSED at 0:00 (the briefing): the clock does NOT resume when Live is up; ▶ in that Live is the facade's own resume — exactly one <c>ResumeTimeIntent</c>.
    /// The picker's <i>Open and go live</i> (<c>OpenAndGoLive</c>, D25) still means run: its load resumes once Live is up, and ONLY a load this choice started (a load from elsewhere gets no surprise resume).
    /// 🔴 Red-proof: GoLive setting <c>_resumeWhenLive</c> ⇒ the first Resumes assert; OnClusterState never resuming for OpenAndGoLive ⇒ the second.
    /// </summary>
    [Fact]
    public void CE3405_TheSwitchToLive_LandsPaused_AndPlayThenResumes_OpenAndGoLiveStillRuns()
    {
        var rig = With(ClusterState.OperatingEdit, RunArmed.Preview);
        rig.Choice.Choose(RunArmed.Live);
        Hear(rig, ClusterState.Idle);
        Hear(rig, ClusterState.OperatingLive);
        Assert.Empty(Resumes(rig));                                         // the briefing: paused, nothing resumed
        Assert.True(rig.F.IsPaused);
        rig.F.UserPlayPause();                                              // ▶ in a paused Live = resume
        Assert.Single(Sent<ResumeTimeIntent>(rig));

        var go = With(ClusterState.OperatingEdit, RunArmed.Preview);
        go.Choice.OpenAndGoLive("hill-attack");
        Hear(go, ClusterState.Idle);
        Assert.Empty(Resumes(go));
        Hear(go, ClusterState.OperatingLive);
        Assert.Single(Resumes(go));
        Hear(go, ClusterState.OperatingReview);
        Hear(go, ClusterState.OperatingLive);                               // back from a DAR: no second resume
        Assert.Empty(Resumes(go));

        var other = With(ClusterState.OperatingEdit, RunArmed.Live);
        Hear(other, ClusterState.OperatingLive);                            // someone else's live load
        Assert.Empty(Resumes(other));
    }

    // ══ ⭐ CE-4097 part two ═══════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// ⭐ AQ108 D22 — the facade's RAW Play and Step from Edit are the dry run on every host WHATEVER mode is armed: this is what <c>POST /sim/play</c> and <c>/sim/step</c> call,
    /// and a route does what it names. With Live armed an HTTP play must never load a live run (the core had made the facade follow the armed mode).
    /// 🔴 Red-proof: <c>TogglePlayPause</c> / <c>StepBy</c> calling <c>_run.Play(…)</c> again ⇒ Live armed publishes no dry-run intent and calls <c>LoadForLive</c>.
    /// </summary>
    [Theory]
    [InlineData(RunArmed.Live)]
    [InlineData(RunArmed.AAR)]
    [InlineData(RunArmed.Preview)]
    public void CE4097_D22_TheFacadesRawPlayAndStepFromEdit_AreTheDryRun_WhateverIsArmed(RunArmed armed)
    {
        var rig = With(ClusterState.OperatingEdit, armed, UnsavedAnswer.Unchanged);

        rig.F.TogglePlayPause();                                            // POST /sim/play
        var play = Sent<TransitionStateIntent>(rig).Single();
        Assert.Equal(ClusterState.OperatingPreview, play.TargetState);
        Assert.Equal("Continuous", play.TimeMode);

        rig.F.Step();                                                       // POST /sim/step
        var step = Sent<TransitionStateIntent>(rig).Single();
        Assert.Equal(ClusterState.OperatingPreview, step.TargetState);
        Assert.Equal("Deterministic", step.TimeMode);

        Assert.Empty(rig.C.Calls);                                          // never a live load, never a recording
        Assert.Equal(0, rig.Q.Asked);                                       // and no unsaved check: a dry run leaves nothing
        Assert.True(rig.F.IsPlayPauseEnabled);                              // the raw answer: a host with no scenario session is enabled too …
        Assert.True(With(ClusterState.OperatingEdit, RunArmed.Live, withControl: false).F.IsPlayPauseEnabled);
        Assert.False(With(ClusterState.OperatingEdit, RunArmed.Live, withControl: false).F.IsUserPlayEnabled());   // … only the USER's ▶ is disabled there (no session: nothing to preview)
    }

    /// <summary>
    /// ⭐ D22 — ■ keeps delegating (<c>POST /sim/stop</c> = the same Stop as ■); ⭐ CE-3405 — and a USER's ▶ from Edit is the Preview even with Live armed (the toolbar's, the status bar's and Space share
    /// <see cref="UserTransport"/>). 🔴 Red-proof: <c>Play</c> dispatching on <c>Armed</c> again ⇒ Live armed loads live instead of the dry run.
    /// </summary>
    [Fact]
    public void CE4097_D22_AUsersPlayWithLiveArmed_IsThePreview_AndTheFacadesStopStillFollowsR2()
    {
        var live = With(ClusterState.OperatingEdit, RunArmed.Live, UnsavedAnswer.Unchanged);
        live.F.UserPlayPause();
        Assert.Empty(live.C.Calls);
        Assert.Equal(ClusterState.OperatingPreview, Sent<TransitionStateIntent>(live).Single().TargetState);

        var running = With(ClusterState.OperatingLive, RunArmed.Live);
        running.F.Stop();                                                   // what POST /sim/stop calls (no ender on this host)
        Assert.Equal(new[] { "OpenForEdit:hill-attack" }, running.C.Calls); // today's ■ on a host with no ender — back to the scenario, never plain Idle
        Assert.Empty(Sent<TransitionStateIntent>(running));
    }

    /// <summary>
    /// ⭐ AQ108 D20 / CE-4093 — the switch to Live asks the MASTER'S round: ONE <c>CheckUnsavedIntent</c> on the host's bus, no decision until the answer arrives (polled from the
    /// choice's per-frame update — nothing blocks), then unchanged ⇒ the load; changed ⇒ <i>Save / Discard / Cancel</i>. 🔴 Red-proof: <c>ClusterUnsavedChangesQuery.Ask</c> replying
    /// <c>Unchanged</c> at once (the old name-only answer) ⇒ the load happens before any answer and a changed world loads unprompted.
    /// </summary>
    [Fact]
    public void CE4097_TheUnsavedCheck_IsTheMastersOneRound_PolledNeverWaitedOn()
    {
        var rig = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live);
        rig.Choice.Choose(RunArmed.Live);
        var asked = Sent<CheckUnsavedIntent>(rig);
        Assert.Single(asked);                                               // ONE round for the move
        Assert.Empty(rig.C.Calls);                                          // undecided until the answer
        Assert.Null(rig.Choice.Pending);
        Frame(rig); Frame(rig);                                             // frames pass with no answer: still waiting, still nothing
        Assert.Empty(rig.C.Calls);
        rig.Choice.Choose(RunArmed.Live);                                  // the switch again while the round is out does not ask a second round
        Assert.Empty(Sent<CheckUnsavedIntent>(rig));

        rig.R.Answer(asked, changed: false);
        Frame(rig);
        Assert.Equal(new[] { "LoadForLive:hill-attack" }, rig.C.Calls);

        var edited = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live);
        edited.Choice.Choose(RunArmed.Live);
        edited.R.Answer(Sent<CheckUnsavedIntent>(edited), changed: true);
        Frame(edited);
        Assert.Empty(edited.C.Calls);
        Assert.Equal(new[] { "Save", "Discard", "Cancel" }, edited.Choice.Pending!.Buttons.Select(b => b.Label));
    }

    /// <summary>
    /// ⭐ NOTE rules, each a row: a host that observes nothing (<c>ObservesUnsavedChecks</c> false) asks NO round and counts the scenario as unchanged; NeverSaved stays decided by an empty loaded
    /// name — also without asking; a master's refusal (not editing) reads as unchanged; ⚠ no answer within the deadline fails CLOSED to the Save-first prompt.
    /// 🔴 Red-proof: dropping the <c>Observes()</c> guard publishes a round nobody can answer (the ▶ then waits for an answer that cannot come); dropping the deadline arm never answers.
    /// </summary>
    [Fact]
    public void CE4097_TheUnsavedCheck_NotObserved_NeverSaved_Refused_AndNoTimeout_OnlyACancel()
    {
        var blind = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live, observes: false);
        blind.Choice.Choose(RunArmed.Live);
        Assert.Empty(Sent<CheckUnsavedIntent>(blind));                      // asks nothing …
        Assert.Equal(new[] { "LoadForLive:hill-attack" }, blind.C.Calls);   // … and goes on as unchanged

        var fresh = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live, loadedName: null);
        string? named = null;
        fresh.Choice.SaveAsPrompt = onNamed => { named = "prompted"; };
        fresh.Choice.Choose(RunArmed.Live);
        Assert.Empty(Sent<CheckUnsavedIntent>(fresh));                      // the world has no file: nothing to compare
        Assert.Equal(new[] { "Save as… and go live", "Cancel" }, fresh.Choice.Pending!.Buttons.Select(b => b.Label));

        var refused = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live);
        refused.Choice.Choose(RunArmed.Live);
        refused.R.Answer(Sent<CheckUnsavedIntent>(refused), changed: null);
        Frame(refused);
        Assert.Equal(new[] { "LoadForLive:hill-attack" }, refused.C.Calls);

        // ⭐ R-4001 — NO timeout: an unanswered round stays open (shown as checking), however long; the operator cancels it
        var waiting = WithCheckRound(ClusterState.OperatingEdit, RunArmed.Live);
        waiting.Choice.Choose(RunArmed.Live);
        for (int i = 0; i < 1000; i++) Frame(waiting);
        Assert.True(waiting.F.RunChoice!.IsCheckingUnsaved);                 // still waiting — nothing timed it out
        Assert.Null(waiting.F.RunChoice.Pending);                            // ⛔ and no Save-first question was invented
        Assert.Empty(waiting.C.Calls);                                       // nothing proceeded
        waiting.F.RunChoice.CancelCheck();
        Assert.False(waiting.F.RunChoice.IsCheckingUnsaved);
        waiting.R.Answer(Sent<CheckUnsavedIntent>(waiting), changed: false);   // a late answer after the cancel
        Frame(waiting);
        Assert.Empty(waiting.C.Calls);                                       // the cancelled move is not made
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1438</c> (R-3066 audit #6) — File › Open Scenario over a RUN asks <i>Stop &amp; Load</i> INSIDE the choice (so every host with one warns): a live run and a dry run ask
    /// (the dry run's text names the restore point it forgets), a DAR / an AAR / Idle do not; Confirm stops-then-loads (<c>OpenForEdit</c>), Cancel and a second open while asking do nothing.
    /// The confirmation is the ONE <see cref="RunModeConfirmation"/> shape.
    /// 🔴 Red-proof: <c>OpenScenario</c> without its <c>AskStopAndLoad</c> line ⇒ the Live / Preview rows have no <c>Pending</c>; <c>Confirm</c> not calling the open ⇒ the call list is empty.
    /// </summary>
    [Fact]
    public void CE1438_OpenScenarioOverARun_AsksStopAndLoad_InTheChoice()
    {
        foreach (var (state, text) in new[] { (ClusterState.OperatingLive, "stops the live run"), (ClusterState.OperatingPreview, "forgets its restore point") })
        {
            var rig = With(state);
            rig.Choice.OpenScenario("other");
            var ask = Assert.IsType<RunModeConfirmation>(rig.Choice.Pending);
            Assert.Equal(new[] { "Stop & Load", "Cancel" }, ask.Buttons.Select(b => b.Label));
            Assert.Contains(text, ask.Text);
            Assert.Contains("'other'", ask.Text);
            Assert.Empty(rig.C.Calls);                       // asked, not loaded
            Assert.Equal(0, rig.Q.Asked);                    // a run holds no scenario of its own: no unsaved round

            rig.Choice.OpenScenario("third");                // a question is open: another open does not stack one
            Assert.Same(ask, rig.Choice.Pending);

            ask.Resolve(ask.Buttons[0]);                     // Stop & Load
            Assert.Equal(new[] { "OpenForEdit:other" }, rig.C.Calls);
            Assert.Null(rig.Choice.Pending);

            var cancel = With(state);
            cancel.Choice.OpenScenario("other");
            cancel.Choice.Pending!.Cancel();
            Assert.Empty(cancel.C.Calls);                    // Cancel: the run is untouched
        }

        foreach (var state in new[] { ClusterState.OperatingReview, ClusterState.OperatingReplay, ClusterState.Idle })
        {
            var rig = With(state);
            rig.Choice.OpenScenario("other");
            Assert.Null(rig.Choice.Pending);                 // not a run to stop here (CE-1025: unchanged)
            Assert.Equal(new[] { "OpenForEdit:other" }, rig.C.Calls);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1438</c> (audit #7) — "a run is running" has ONE definition: for every facade <see cref="TransportMode"/>, <see cref="RunModeRunGuard.Of"/> says a run is running exactly when
    /// the choice asks <i>Stop &amp; Load</i> (and the cluster state reaches the same answer through <c>ClusterReplayControls.ModeOf</c>, which is what HTTP's <c>stoppedRun</c> reads).
    /// 🔴 Red-proof: <c>Of</c> answering <c>null</c> for <c>Live</c> ⇒ the Live row asks while the definition says no run.
    /// </summary>
    [Fact]
    public void CE1438_TheRunGuardAndTheChoice_AgreeForEveryMode()
    {
        foreach (var state in Enum.GetValues<ClusterState>())
        {
            var rig = With(state);
            var mode = ClusterReplayControls.ModeOf(state);
            Assert.Equal(rig.F.Mode, mode);
            var running = RunModeRunGuard.Of(mode);
            rig.Choice.OpenScenario("x");
            if (mode == TransportMode.Edit) continue;                    // editing asks the unsaved round, not the run guard
            Assert.True((running is not null) == (rig.Choice.Pending is { } p && p.Buttons[0].Label == RunModeRunGuard.StopAndLoad),
                        $"{state}: the definition says '{running}', the choice asked={rig.Choice.Pending is not null}");
        }
        Assert.Equal("a live run", RunModeRunGuard.Of(TransportMode.Live));
        Assert.Equal("a dry run", RunModeRunGuard.Of(TransportMode.Preview));
        Assert.Equal("a dry run", RunModeRunGuard.Of(TransportMode.Live, inDryRun: true));   // a live run can read as "in preview" (CE-4054)
    }

    /// <summary>
    /// ⭐ ONLY a move that LEAVES EDITING asks (the master refuses a round elsewhere): opening a recording from a Live run, a DAR or an AAR publishes no round; from Edit it asks ONE and, with
    /// unsaved edits, offers <i>Save / Discard / Cancel</i> (Save = SaveCurrent THEN the open; Discard = the open; Cancel = nothing). Opening another scenario asks the same way.
    /// 🔴 Red-proof: <c>LeavingEditing</c> without its <c>Mode != Edit</c> guard ⇒ the Live row publishes a round; the Save arm dropping <c>SaveCurrent</c>.
    /// </summary>
    [Fact]
    public void CE4097_OnlyAMoveThatLeavesEditing_AsksTheRound_AndTheChangedAnswerOffersSaveDiscardCancel()
    {
        foreach (var state in new[] { ClusterState.OperatingLive, ClusterState.OperatingReplay, ClusterState.OperatingPreview })
        {
            var running = WithCheckRound(state);
            running.Choice.OpenRecording(RunId);
            Assert.Empty(Sent<CheckUnsavedIntent>(running));                // not editing: nothing of the scenario to lose
            // ⭐ CE-1438 — a live run / a dry run is stopped by the open, so the choice asks Stop & Load first (no unsaved round); a replay is not a run to stop
            if (state is ClusterState.OperatingLive or ClusterState.OperatingPreview)
            {
                Assert.Empty(running.C.Calls);
                running.Choice.Pending!.Resolve(running.Choice.Pending.Buttons[0]);
            }
            Assert.Equal(new[] { $"OpenRecording:{RunId}" }, running.C.Calls);
        }

        var edit = WithCheckRound(ClusterState.OperatingEdit);
        edit.Choice.OpenRecording(RunId);
        edit.R.Answer(Sent<CheckUnsavedIntent>(edit), changed: true);
        Frame(edit);
        Assert.Empty(edit.C.Calls);
        var ask = edit.Choice.Pending!;
        Assert.Equal(new[] { "Save", "Discard", "Cancel" }, ask.Buttons.Select(b => b.Label));
        ask.Resolve(ask.Buttons[0]);
        Assert.Equal(new[] { "SaveCurrent", $"OpenRecording:{RunId}" }, edit.C.Calls);   // in THAT order
        Assert.Equal(RunArmed.Live, edit.Choice.Armed);   // ⭐ CE-1443 (R-1043): rewritten — a recording open no longer arms AAR (was AAR); the armed mode is the indicator's

        var discard = WithCheckRound(ClusterState.OperatingEdit);
        discard.Choice.OpenScenario("other");
        discard.R.Answer(Sent<CheckUnsavedIntent>(discard), changed: true);
        Frame(discard);
        discard.Choice.Pending!.Resolve(discard.Choice.Pending.Buttons[1]);
        Assert.Equal(new[] { "OpenForEdit:other" }, discard.C.Calls);       // Discard opens without saving

        var cancel = WithCheckRound(ClusterState.OperatingEdit);
        cancel.Choice.OpenScenario("other");
        cancel.R.Answer(Sent<CheckUnsavedIntent>(cancel), changed: true);
        Frame(cancel);
        cancel.Choice.Pending!.Resolve(cancel.Choice.Pending.Buttons[^1]);
        Assert.Empty(cancel.C.Calls);
    }

    /// <summary>
    /// ⭐ D14 — a run that was NOT recorded offers no AAR: ■ says <i>Live run ended</i> (no button), the indicator's "AAR the last exercise" (▶ in AAR armed) is greyed
    /// <i>this run was not recorded</i>, <c>ReplayLastExercise</c> opens nothing, and DAR is greyed with the same reason in the Live menu. A RECORDED run's toast button opens
    /// the run at its start through the guarded open (D6). 🔴 Red-proof: <c>_lastExerciseRecorded</c> never cleared ⇒ the unrecorded row offers the run.
    /// </summary>
    [Fact]
    public void CE4097_AnUnrecordedRun_OffersNoAarAndNoDar_ARecordedOneOffersItsToastButton()
    {
        var unrecorded = With(ClusterState.OperatingLive, RunArmed.Live, runNotRecorded: true);
        Assert.Equal("this run was not recorded", unrecorded.Choice.DarDisabledReason);
        unrecorded.F.Stop();
        Assert.Null(unrecorded.Choice.Toast!.Actions);               // "Live run ended" — no AAR button
        Hear(unrecorded, ClusterState.OperatingEdit);
        var aarMove = unrecorded.Choice.Moves().Single(m => m.Target == RunArmed.AAR);   // ⭐ CE-3405: the SWITCH to AAR is what is greyed (▶ in Edit is the Preview)
        Assert.False(aarMove.Enabled);
        Assert.Equal("this run was not recorded", aarMove.DisabledReason);
        unrecorded.C.Calls.Clear();
        unrecorded.Choice.Choose(RunArmed.AAR);
        unrecorded.Choice.ReplayLastExercise();
        Assert.Empty(unrecorded.C.Calls);

        var recorded = With(ClusterState.OperatingLive, RunArmed.Live);
        Assert.Null(recorded.Choice.DarDisabledReason);
        recorded.F.Stop();
        var toast = recorded.Choice.Toast!;
        Assert.Equal(RunModeChoice.ReplayActionId, Assert.Single(toast.Actions!).CommandId);
        Assert.StartsWith("Exercise recorded (0:00)", toast.Title);
        Assert.DoesNotContain("Replay", toast.Title);                        // the user's word is AAR (D17)
        Hear(recorded, ClusterState.OperatingEdit);
        recorded.C.Calls.Clear();
        recorded.Choice.ReplayLastExercise();                               // the toast's button
        Assert.Equal(new[] { $"OpenRecording:{RunId}" }, recorded.C.Calls);
        Assert.Equal(RunArmed.Live, recorded.Choice.Armed);   // ⭐ CE-1443 (R-1043): rewritten — the toast's AAR button opens the recording without arming AAR (was AAR)
    }

    /// <summary>
    /// ⭐ AQ108 D8 — Save in a run is a CHECKPOINT with the toast <i>Checkpoint taken</i>: in Live and in a DAR it publishes <c>TakeCheckpoint</c> and never <c>SaveCurrent</c>; in an AAR (no recorder to
    /// take it with) and in an unrecorded run nothing is published and the toast says why. In Edit the save goes through. 🔴 Red-proof: <c>TryCheckpointInsteadOfSave</c> returning false.
    /// </summary>
    [Fact]
    public void CE4097_SaveInARun_IsACheckpoint_NeverAScenarioWrite()
    {
        foreach (var state in new[] { ClusterState.OperatingLive, ClusterState.OperatingReview })
        {
            var run = With(state, RunArmed.Live);
            Assert.True(SaveRoute(run.Choice, run.C));
            Assert.Equal(new[] { "TakeCheckpoint" }, run.C.Calls);
            Assert.Equal("Checkpoint taken", run.Choice.Toast!.Title);
        }

        var aar = With(ClusterState.OperatingReplay, RunArmed.Live);
        Assert.True(SaveRoute(aar.Choice, aar.C));
        Assert.Empty(aar.C.Calls);                                          // nothing published, nothing written
        Assert.Contains(RunModeChoice.AarCheckpointReason, aar.Choice.Toast!.Title);   // ⭐ Z-1 (R-4168)

        var unrecorded = With(ClusterState.OperatingLive, RunArmed.Live, runNotRecorded: true);
        Assert.True(SaveRoute(unrecorded.Choice, unrecorded.C));
        Assert.Empty(unrecorded.C.Calls);
        Assert.Contains("this run was not recorded", unrecorded.Choice.Toast!.Title);

        var edit = With(ClusterState.OperatingEdit, RunArmed.Live);
        Assert.False(SaveRoute(edit.Choice, edit.C));                       // editing: the ordinary save
    }

    /// <summary>
    /// ⭐ CE-1441 (audit #19) — the run-mode notes ride the repo's ONE toast mechanism: a checkpoint (and the note after ■) is an
    /// <c>EditorNotification</c> on the shared <c>ToastQueue</c> (<c>Choice.Toasts</c>), and the toolbar's <c>Toast</c> is that queue's drainer — no second toast
    /// type. 🔴 Red-proof: have <c>RunModeChoice.Notify</c> set <c>_current</c> directly instead of <c>Toasts.Enqueue</c> ⇒ the queue assertion fails.
    /// </summary>
    [Fact]
    public void CE1441_TheCheckpointNote_IsOnTheSharedToastQueue_AndTheToolbarDrainsIt()
    {
        var run = With(ClusterState.OperatingLive, RunArmed.Live);
        Assert.Empty(run.Choice.Toasts.Pending);
        Assert.True(SaveRoute(run.Choice, run.C));

        var queued = Assert.Single(run.Choice.Toasts.Pending);              // on the shared queue, before anyone drains it
        Assert.Equal("Checkpoint taken", queued.Title);
        Assert.Equal(NodeEditor.Core.Action.NotificationSeverity.Info, queued.Severity);
        Assert.Null(queued.Actions);                                         // a plain note: no AAR button

        Assert.Equal("Checkpoint taken", run.Choice.Toast!.Title);           // the toolbar's read drains it ...
        Assert.Empty(run.Choice.Toasts.Pending);
        Assert.Equal("Checkpoint taken", run.Choice.Toast!.Title);           // ... and it stays up for its lifetime
    }

    /// <summary>
    /// ⭐ CE-4250 (ui half) — a Save (File ▸ Save / Save As, Ctrl+S, the toolbar: all end at the session's intercept) while the scenario runs in PREVIEW is not written and says <i>stop the preview to save</i>; editing saves as before; no checkpoint is taken.
    /// ✅ Red-proof: the Preview line removed from <c>TryCheckpointInsteadOfSave</c> ⇒ the route returns false (the save would run) ⇒ red.
    /// </summary>
    [Fact]
    public void CE4250_ASaveInPreview_IsRefusedWithAReason_AndNothingIsWritten()
    {
        var preview = With(ClusterState.OperatingPreview, RunArmed.Preview);
        Assert.True(SaveRoute(preview.Choice, preview.C));                  // handled = the scenario is NOT written
        Assert.Equal("Not saved: Preview — changes are thrown away on Stop", Assert.Single(preview.Choice.Toasts.Pending).Title);   // ⭐ L-1: the status bar's reason
        Assert.Empty(Sent<TakeCheckpointIntent>(preview));                  // a refusal, not a checkpoint
        var edit = With(ClusterState.OperatingEdit, RunArmed.Preview);
        Assert.False(SaveRoute(edit.Choice, edit.C));                       // editing: the ordinary save
    }

    /// <summary>The route a session's <c>SaveCurrent</c> takes: the intercept the choice installed on <paramref name="control"/> (true = handled).</summary>
    private static bool SaveRoute(RunModeChoice choice, FakeControl control)
        => control.SaveIntercept?.Invoke() == true;

    /// <summary>⭐ D20 — the choice's constructor installs the save intercept on a session that accepts one (<see cref="ISaveInterception"/>), and only then.</summary>
    [Fact]
    public void CE4097_TheChoiceInstallsTheSaveInterceptOnAnInterceptableSession()
    {
        var rig = With(ClusterState.OperatingLive, RunArmed.Live);
        Assert.NotNull(rig.C.SaveIntercept);
        Assert.True(rig.C.SaveIntercept!());
    }

    /// <summary>
    /// ⭐ D21 — "Go live from here": the seek goes out FIRST and the branch intent TWO frames later (the master reads the seek and, leaving a replay, drains the seeks in flight before it
    /// branches — <c>ClusterMaster</c> F8), so the new run starts at the clicked moment; Live becomes armed; ⛔ outside an AAR it does nothing. 🔴 Red-proof: the branch published at once
    /// (<c>_branchInFrames = 0</c> path) ⇒ the first assertion sees it before the frames pass.
    /// </summary>
    [Fact]
    public void CE4097_GoLiveFromHere_SeeksFirst_ThenBranchesTwoFramesLater()
    {
        var rig = With(ClusterState.OperatingReplay, RunArmed.Live);
        var order = new List<string>();
        rig.Choice.GoLiveFromHere(() => order.Add("seek"));
        Assert.Equal(new[] { "seek" }, order);
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);
        Assert.Empty(Sent<TransitionStateIntent>(rig));                     // not yet: the seek is still in flight
        Hear(rig, ClusterState.OperatingReplay);
        Assert.Empty(Sent<TransitionStateIntent>(rig));
        Hear(rig, ClusterState.OperatingReplay);
        var branch = rig.Bus.ReadManaged<TransitionStateIntent>().Single();   // published DURING the last Hear frame (its closing swap exposed it)
        Assert.Equal(ClusterState.OperatingLive, branch.TargetState);       // the built branch (ReplaySessionIntents.BranchLive)

        var edit = With(ClusterState.OperatingEdit, RunArmed.Preview);
        edit.Choice.GoLiveFromHere(() => order.Add("never"));
        Assert.DoesNotContain("never", order);
        Assert.Equal("Only an AAR can go live from a moment", edit.Choice.GoLiveFromHereDisabledReason);
    }

    /// <summary>
    /// ⭐ AQ108 D5 / R2, branch case (backend's <c>ExerciseInventoryItem.ParentExerciseId</c> + <c>BranchWallTicks</c>) — ■ on a run that branched from a recording returns to the PARENT's AAR (not
    /// the scenario's start), Live stays armed, nothing is sent to Edit/Idle; and once the parent's session (its wall zero) is known the choice seeks to the branch point
    /// (wall ticks → the session's axis: seconds after the zero). A run that began at a load still returns to its scenario.
    /// 🔴 Red-proof: StopLive ignoring <c>ActiveExerciseBranch</c> ⇒ <c>OpenForEdit</c>; the seek line dropped ⇒ no <c>SeekReplayIntent</c>.
    /// </summary>
    [Fact]
    public void CE4097_D5_StopOnABranchedRun_ReturnsToTheParentsAarAtTheBranchPoint()
    {
        var parent = Guid.Parse("00000000-0000-0000-0000-0000000000b9");
        const long zero = 5_000_000_000, branch = zero + 70_000_000;     // 7 s into the parent
        var rig = With(ClusterState.OperatingLive, RunArmed.Live, inventoryScenario: null);
        rig.Bus.PublishManaged(new AssetInventoryUpdateEvent { LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(RunId), DateTime.UtcNow, TimeSpan.Zero, "hill-attack", (Fdp.Core.ExerciseId)(parent), branch) } });
        Hear(rig, ClusterState.OperatingLive);

        rig.F.Stop();
        Assert.Equal(new[] { $"OpenRecording:{parent}" }, rig.C.Calls);   // the parent, at its start …
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);                      // … Live stays armed (R2)
        Assert.Empty(Sent<TransitionStateIntent>(rig));
        Assert.Equal(RunId, rig.Choice.LastExercise);

        Hear(rig, ClusterState.OperatingReplay);                            // the replay is up but its session is not known yet: no seek
        Assert.Empty(rig.Bus.ReadManaged<SeekReplayIntent>());
        rig.Bus.PublishManaged(new ReplaySessionUpdateEvent { Session = new ReplaySession { Active = true, ZeroWallTicks = zero, LengthSeconds = 30 } });
        Hear(rig, ClusterState.OperatingReplay);
        var seek = rig.Bus.ReadManaged<SeekReplayIntent>().Single();
        Assert.Equal(7.0, seek.TargetSimSeconds);                           // (branch - zero) = 7 s after the zero (a map-less session: the cursor's own conversion, carried on the Sim axis)

        var plain = With(ClusterState.OperatingLive, RunArmed.Live);
        plain.F.Stop();
        Assert.Equal(new[] { "OpenForEdit:hill-attack" }, plain.C.Calls);   // no branch: the scenario's start
    }

    /// <summary>
    /// ⭐ CE-4091 / AQ108 §3 — AAR → Preview from the indicator: when the host says the saved scenario differs from the one the recording ran, the confirmation offers
    /// <i>Open the recorded version (as a copy)</i> (→ <c>OpenForEdit(opened/recorded/&lt;exercise&gt;)</c>) and <i>Open the current scenario</i>; when it does not (or cannot tell) it is the plain one.
    /// 🔴 Red-proof: the recorded button opening the current scenario's name ⇒ the name assertion; <c>RecordedVersionDiffers</c> ignored ⇒ the plain row grows two buttons.
    /// </summary>
    [Fact]
    public void CE4091_AarToPreview_WhenTheSavedHashDiffers_OffersTheRecordedCopyAndTheCurrentScenario()
    {
        var differs = With(ClusterState.OperatingReplay, RunArmed.Live);
        differs.Choice.RecordedVersionDiffers = (id, name) => id == RunId && name == "hill-attack";
        differs.Choice.Choose(RunArmed.Preview);
        var ask = differs.Choice.Pending!;
        Assert.Equal(new[] { "Open the recorded version (as a copy)", "Open the current scenario", "Cancel" }, ask.Buttons.Select(b => b.Label));
        ask.Resolve(ask.Buttons[0]);
        Assert.Equal(new[] { $"OpenForEdit:{RecordedScenarioNames.ForExercise(RunId)}" }, differs.C.Calls);
        Assert.Equal(RunArmed.Preview, differs.Choice.Armed);

        var current = With(ClusterState.OperatingReplay, RunArmed.Live);
        current.Choice.RecordedVersionDiffers = (_, _) => true;
        current.Choice.Choose(RunArmed.Preview);
        current.Choice.Pending!.Resolve(current.Choice.Pending.Buttons[1]);
        Assert.Equal(new[] { "OpenForEdit:hill-attack" }, current.C.Calls);

        foreach (var seam in new Func<Guid, string, bool>?[] { null, (_, _) => false })
        {
            var same = With(ClusterState.OperatingReplay, RunArmed.Live);
            same.Choice.RecordedVersionDiffers = seam;
            same.Choice.Choose(RunArmed.Preview);
            Assert.Equal(new[] { "End AAR, edit scenario", "Cancel" }, same.Choice.Pending!.Buttons.Select(b => b.Label));
        }
    }

    /// <summary>⭐ D21 — "AAR from here" (Live): ends the live run into its recording AT the moment (sim seconds), arms AAR, no confirmation; refused (with the reason) outside a recorded live run.</summary>
    [Fact]
    public void CE4097_AarFromHere_OpensTheRunsRecordingAtTheMoment()
    {
        var rig = With(ClusterState.OperatingLive, RunArmed.Live);
        Assert.Null(rig.Choice.AarFromHereDisabledReason);
        rig.Choice.AarFromHere(42.5);
        Assert.Equal(new[] { $"OpenRecording:{RunId}@42.5" }, rig.C.Calls);
        Assert.Equal(RunArmed.AAR, rig.Choice.Armed);
        Assert.Null(rig.Choice.Pending);

        Assert.Equal("this run was not recorded", With(ClusterState.OperatingLive, runNotRecorded: true).Choice.AarFromHereDisabledReason);
        Assert.NotNull(With(ClusterState.OperatingReplay).Choice.AarFromHereDisabledReason);
        var edit = With(ClusterState.OperatingEdit);
        edit.Choice.AarFromHere(1);
        Assert.Empty(edit.C.Calls);
    }

    // ── CE-1436 (R-3066, docs/DESIGN_Cluster_View.md §5; AQ108 §2.8a) — the adapter READS the node's ONE ClusterView; it folds no cluster fact itself ──────────────

    /// <summary>
    /// ⭐ CE-1436 — the adapter's mode, recording flags, axis, active exercise (its scenario and D5 parent / branch point, found in ANY of the view's three exercise lists) and session are
    /// the VIEW's: the master's broadcasts are published on the node bus, folded by the view's real <c>Update</c>, and the adapter reports them.
    /// 🔴 Red-proof: <c>ActiveExerciseItem</c> scanning only <c>AvailableExercises</c> (the archived run is then not found) ⇒ the scenario / branch rows go null.
    /// </summary>
    [Fact]
    public void CE1436_TheAdapterReportsWhatTheNodesViewFolded()
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var facade = new ClusterTimeTransportAdapter(bus, () => view, () => 0);
        var parent = Guid.Parse("00000000-0000-0000-0000-0000000000b9");
        var session = new ReplaySession { Active = true, ZeroWallTicks = 5_000_000_000 };
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive, ExerciseId = (Fdp.Core.ExerciseId)(RunId), ReplayAxis = ReplayAxis.Wall, RunNotRecorded = true });
        bus.PublishManaged(new AssetInventoryUpdateEvent
        {
            LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(Guid.NewGuid()), DateTime.UtcNow, TimeSpan.Zero, "other") },
            ArchivedExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(RunId), DateTime.UtcNow, TimeSpan.Zero, "hill-attack", (Fdp.Core.ExerciseId)(parent), 5_070_000_000) },   // the run is listed in the ARCHIVED scope
        });
        bus.PublishManaged(new ReplaySessionUpdateEvent { Session = session });
        bus.SwapBuffers(); view.Update(); facade.Update(); bus.SwapBuffers();

        Assert.Equal(TransportMode.Live, facade.Mode);
        Assert.Equal(ReplayAxis.Wall, facade.Axis);
        Assert.False(facade.RecordsLiveRuns);                                  // RunNotRecorded, in a live run
        Assert.Equal(RunId, facade.ActiveExercise);
        Assert.Equal("hill-attack", facade.ActiveExerciseScenario);
        Assert.Equal((parent, 5_070_000_000L), facade.ActiveExerciseBranch);
        Assert.Same(session, facade.Session);
        Assert.Equal(5_000_000_000L, facade.ReplayZeroWallTicks);
    }

    /// <summary>
    /// ⭐ CE-1436 — the adapter no longer drains the cluster-fact events itself: its own bus carries a broadcast saying Edit while the view (the node's, fed elsewhere) says OperatingLive ⇒ the adapter is
    /// Live; and with no view at all (no node yet) it reads the empty view (Idle).
    /// 🔴 Red-proof: re-adding <c>foreach (var ev in _bus.ReadManaged&lt;ClusterStateUpdateEvent&gt;()) …</c> to <c>Update</c> with its own state field ⇒ the adapter follows its own bus (Edit) and the Mode row fails.
    /// </summary>
    [Fact]
    public void CE1436_TheAdapterDoesNotDrainTheClusterEventsItself()
    {
        var nodeBus = new FdpEventBus();
        var view = new ClusterView(nodeBus);
        nodeBus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive, ExerciseId = (Fdp.Core.ExerciseId)(RunId), RecordLiveRunsOff = true });
        nodeBus.SwapBuffers(); view.Update();

        var ownBus = new FdpEventBus();                                        // what the adapter's own bus carries is NOT the view's input
        var facade = new ClusterTimeTransportAdapter(ownBus, () => view, () => 0);
        ownBus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit, ExerciseId = (Fdp.Core.ExerciseId)(Guid.NewGuid()) });
        ownBus.SwapBuffers(); facade.Update(); ownBus.SwapBuffers();

        Assert.Equal(TransportMode.Live, facade.Mode);                         // the view's state, not the bus's
        Assert.True(facade.IsStopEnabled);                                     // operating, and not Edit
        Assert.Equal(RunId, facade.ActiveExercise);

        var none = new ClusterTimeTransportAdapter(new FdpEventBus(), () => null, () => 0);
        Assert.True(none.IsPlayPauseEnabled);                                  // Idle: the empty view
        Assert.False(none.IsStopEnabled);
        Assert.Equal(Guid.Empty, none.ActiveExercise);
        Assert.Null(none.Session);
    }
    /// <summary>
    /// ⭐⭐ CE-1440 (R-3066 audit #13) — the ONE asker: <c>Start</c> publishes ONE <see cref="CheckUnsavedIntent"/> and <c>Read</c> asks the reads under THAT request id; the UI query
    /// (<see cref="ClusterUnsavedChangesQuery"/>) is built over the same object, so its publish and its per-frame read are the asker's. 🔴 Mutation: <c>Start</c> publishing a fresh id
    /// apart from the one it returns ⇒ the read ids differ from the published id ⇒ red.
    /// </summary>
    [Fact]
    public void CE1440_TheAsker_PublishesOneIntent_AndTheQueryReadsTheAnswerUnderThatId()
    {
        var bus = new FdpEventBus();
        var readIds = new List<Guid>();
        UnsavedCheckOutcome? answer = null;
        var asker = new UnsavedCheckAsker(() => new Hrot.Presentation.DebugApi.OrchestrationBusMasterControl(() => bus),
                                          new UnsavedCheckReads(() => true, id => { readIds.Add(id); return answer; }));
        var query = new ClusterUnsavedChangesQuery(() => "hill-attack", asker);

        UnsavedAnswer? reply = null;
        query.Ask(a => reply = a);
        bus.SwapBuffers();
        var published = Assert.Single(bus.ReadManaged<CheckUnsavedIntent>());
        query.Poll();                                                       // no answer yet: asked under the published id, no reply
        Assert.Null(reply);
        answer = new UnsavedCheckOutcome(new UnsavedCheckResult(true, new[] { 1 }), null);
        query.Poll();
        Assert.Equal(UnsavedAnswer.Changed, reply);
        Assert.NotEmpty(readIds);
        Assert.All(readIds, id => Assert.Equal(published.RequestId, id));   // the request id flows from the publish to every read

        // …and HTTP's call is the same object's: a second Start is one more intent, readable under its own id
        var second = asker.Start();
        bus.SwapBuffers();
        Assert.Equal(second, Assert.Single(bus.ReadManaged<CheckUnsavedIntent>()).RequestId);
        Assert.Same(answer, asker.Read(second!.Value));
        Assert.Equal(second, readIds[^1]);
        Assert.Null(new UnsavedCheckAsker(() => null, new UnsavedCheckReads(() => true, _ => null)).Start());   // no master reachable ⇒ no id
    }

    // ── ⭐⭐⭐ CE-4101 (AQ108 §2.11a) — the ONE guarded door in and out of the open scenario ─────────────────────────────────────────────────────────

    private static ScenarioDoor DoorOf(Rig rig) => ((FakeDoorControl)rig.C).Door;

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> — a caller that holds the session's DOOR (menu, picker, recipe, panel, HTTP) reaches the raw verb only through the decision: over a LIVE run every IN verb asks <i>Stop &amp; Load</i> in the toolbar's own
    /// pending slot and the raw verb is NOT reached until the button is pressed; the OUT verb (leave to Idle) stops a run without asking (■ never asks).
    /// 🔴 Red-proof: <c>Admit</c> without its run-guard branch ⇒ the first <c>Pending</c> is null and the raw verb is already in the call list.
    /// </summary>
    [Fact]
    public void CE4101_EveryInVerbOfTheDoor_OverALiveRun_AsksStopAndLoad_AndTheRawVerbWaitsForTheButton()
    {
        var rig = With(ClusterState.OperatingLive, withDoor: true);
        var door = DoorOf(rig);
        var verbs = new (string Name, Action Call, string Raw)[]
        {
            ("Open",          () => door.Open("x"),             "OpenForEdit:x"),
            ("LoadLive",      () => door.LoadLive("x"),         "LoadForLive:x"),
            ("OpenRecording", () => door.OpenRecording(RunId),  $"OpenRecording:{RunId}"),
        };
        foreach (var v in verbs)
        {
            v.Call();
            var ask = Assert.IsType<RunModeConfirmation>(rig.Choice.Pending);          // the toolbar's own slot — the one thing ConfirmationModal draws
            Assert.Equal(new[] { RunModeRunGuard.StopAndLoad, "Cancel" }, ask.Buttons.Select(b => b.Label));
            Assert.Empty(rig.C.Calls);                                                   // asked, not opened
            ask.Resolve(ask.Buttons[0]);
            Assert.Equal(new[] { v.Raw }, rig.C.Calls);
            rig.C.Calls.Clear();
        }

        door.Leave(LeaveReason.Close);                                                  // the OUT door: a run is stopped, nothing asked
        Assert.Null(rig.Choice.Pending);
        Assert.Equal(new[] { "Leave:Close" }, rig.C.Calls);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> — over UNSAVED edits every verb of the door — the OUT one included (Close) — asks <i>Save / Discard / Cancel</i>; Save = <c>SaveCurrent</c> THEN the move, Discard = the move, Cancel =
    /// nothing; a never-saved scenario offers <i>Discard / Cancel</i>; unchanged goes at once. ONE round per move (the door and the choice share the one seam).
    /// 🔴 Red-proof: <c>Leave</c> without the check (a <c>proceed()</c> straight away) ⇒ the Leave row has no <c>Pending</c>; the Save arm dropping <c>SaveCurrent</c> ⇒ the call list lacks it.
    /// </summary>
    [Fact]
    public void CE4101_EveryVerbOfTheDoor_OverUnsavedEdits_AsksSaveDiscardCancel_TheOutDoorToo()
    {
        var moves = new (string Name, Func<ScenarioDoor, Action> Call, string Raw)[]
        {
            ("Open",          d => () => d.Open("x"),               "OpenForEdit:x"),
            ("LoadLive",      d => () => d.LoadLive("x"),           "LoadForLive:x"),
            ("OpenRecording", d => () => d.OpenRecording(RunId),    $"OpenRecording:{RunId}"),
            ("Close",         d => () => d.Leave(LeaveReason.Close),       "Leave:Close"),   // ⭐ CE-3345 / CE-1443 — File › Close is the OUT door (it replaced New Exercise)
        };
        foreach (var m in moves)
        {
            var rig = With(ClusterState.OperatingEdit, answer: UnsavedAnswer.Changed, withDoor: true);
            m.Call(DoorOf(rig))();
            var ask = Assert.IsType<RunModeConfirmation>(rig.Choice.Pending);
            Assert.Equal(new[] { "Save", "Discard", "Cancel" }, ask.Buttons.Select(b => b.Label));
            Assert.Contains("unsaved changes", ask.Text);
            Assert.Equal(1, rig.Q.Asked);
            Assert.Empty(rig.C.Calls);                                                   // asked, not moved
            ask.Resolve(ask.Buttons[0]);                                                 // Save
            Assert.Equal(new[] { "SaveCurrent", m.Raw }, rig.C.Calls);

            var discard = With(ClusterState.OperatingEdit, answer: UnsavedAnswer.Changed, withDoor: true);
            m.Call(DoorOf(discard))();
            discard.Choice.Pending!.Resolve(discard.Choice.Pending.Buttons[1]);
            Assert.Equal(new[] { m.Raw }, discard.C.Calls);

            var cancel = With(ClusterState.OperatingEdit, answer: UnsavedAnswer.Changed, withDoor: true);
            m.Call(DoorOf(cancel))();
            cancel.Choice.Pending!.Cancel();
            Assert.Empty(cancel.C.Calls);

            var never = With(ClusterState.OperatingEdit, answer: UnsavedAnswer.NeverSaved, withDoor: true);
            m.Call(DoorOf(never))();
            Assert.Equal(new[] { "Discard", "Cancel" }, never.Choice.Pending!.Buttons.Select(b => b.Label));

            var clean = With(ClusterState.OperatingEdit, answer: UnsavedAnswer.Unchanged, withDoor: true);
            m.Call(DoorOf(clean))();
            Assert.Null(clean.Choice.Pending);
            Assert.Equal(new[] { m.Raw }, clean.C.Calls);
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> (D22) — HTTP's asker over the SAME door: nothing is prompted; a run is stopped and named (<c>StoppedRun</c>, HTTP's <c>stoppedRun</c>); a LOSS is refused with HTTP's own words; <c>discardUnsaved</c>
    /// asks the cluster nothing at all; and a caller's own execution (<c>Admit</c>, HTTP's live load / stop) replaces the raw verb — never both.
    /// 🔴 Red-proof: <c>RefusingAsker</c> proceeding on <c>Unsaved</c> ⇒ the refusal is null and the raw verb ran.
    /// </summary>
    [Fact]
    public void CE4101_TheRefusingAsker_StopsARun_RefusesALoss_AndAdmitRunsTheCallersOwnMove()
    {
        var edit = With(ClusterState.OperatingEdit, withDoor: true);
        var refusing = new RefusingAsker(q => $"refused:{q.Kind}");
        DoorOf(edit).Open("x", refusing, answered: UnsavedAnswer.Changed);
        Assert.Equal("refused:Unsaved", refusing.Refusal);
        Assert.Empty(edit.C.Calls);                                                      // nothing went
        Assert.Null(edit.Choice.Pending);                                                // and nothing was prompted

        var discarding = new RefusingAsker(discardUnsaved: true);
        DoorOf(edit).Open("x", discarding);                                              // no round is asked: the caller accepts the loss
        Assert.Equal(0, edit.Q.Asked);
        Assert.Null(discarding.Refusal);
        Assert.Equal(new[] { "OpenForEdit:x" }, edit.C.Calls);

        var live = With(ClusterState.OperatingLive, withDoor: true);
        var stopper = new RefusingAsker();
        DoorOf(live).Open("x", stopper);
        Assert.Equal(RunModeRunGuard.LiveRun, stopper.StoppedRun);                       // the run it stopped, as HTTP names it
        Assert.Null(stopper.Refusal);
        Assert.Equal(new[] { "OpenForEdit:x" }, live.C.Calls);
        Assert.Null(live.Choice.Pending);

        var own = With(ClusterState.OperatingLive, withDoor: true);
        var mine = new List<string>();
        DoorOf(own).Admit(DoorMove.LoadingLive("x"), new RefusingAsker(), UnsavedAnswer.Unchanged, () => mine.Add("my publish"));
        Assert.Equal(new[] { "my publish" }, mine);
        Assert.Empty(own.C.Calls);                                                       // the caller's move replaced the raw verb
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> — the choice's OWN mode moves (■ in Live, → Preview) ask their own R3 confirmation and then open through the RAW verb: no second <i>Stop &amp; Load</i> from the door on top of them.
    /// 🔴 Red-proof: <c>StopLive</c> calling the door instead of the raw control ⇒ the Live row has a <c>Pending</c> and no <c>OpenForEdit</c>.
    /// </summary>
    [Fact]
    public void CE4101_TheRunChoicesOwnMoves_ReachTheRawVerb_WithoutTheDoorAskingAgain()
    {
        var live = With(ClusterState.OperatingLive, withDoor: true);
        live.F.Stop();                                                                   // R2: ■ in Live returns to the scenario's editing
        Assert.Null(live.Choice.Pending);
        Assert.Equal(new[] { "OpenForEdit:hill-attack" }, live.C.Calls);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> (the ONE Idle intent) — the transport's raw ■ (a host with no session), and <c>ScenarioLoadSequence.UnloadIntent</c> publish the SAME intent apart from the TransactionId.
    /// 🔴 Red-proof: <c>StopRaw</c> building its own intent with a <c>TimeMode</c> ⇒ the equality fails.
    /// </summary>
    [Fact]
    public void CE4101_TheRawStop_PublishesTheOneIdleIntent()
    {
        var (facade, bus) = In(ClusterState.OperatingLive);
        facade.Stop();
        bus.SwapBuffers();
        var sent = Assert.Single(bus.ReadManaged<TransitionStateIntent>());
        var one = ScenarioLoadSequence.UnloadIntent();
        one.TransactionId = sent.TransactionId;
        Assert.Equal(one, sent);
        Assert.Equal(ClusterState.Idle, sent.TargetState);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1440</c> / R-4001 — <c>WaitAsync</c> (HTTP's wait) has NO deadline: a round that takes 150 ms is still answered (polled every 5 ms through the caller's queue), and it
    /// returns null only when the caller's token cancels. 🔴 Mutation: a 40 ms give-up inside <c>WaitAsync</c> ⇒ the slow round reads null ⇒ red.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE1440_TheAskersWait_HasNoDeadline_OnlyTheCallersToken()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var outcome = new UnsavedCheckOutcome(UnsavedCheckResult.Unchanged, null);
        var asker = new UnsavedCheckAsker(() => null, new UnsavedCheckReads(() => true, _ => clock.ElapsedMilliseconds >= 150 ? outcome : null));
        Assert.Same(outcome, await asker.WaitAsync(Guid.NewGuid(), job => System.Threading.Tasks.Task.FromResult(job()), default, pollMs: 5));

        using var cts = new System.Threading.CancellationTokenSource();
        var never = new UnsavedCheckAsker(() => null, new UnsavedCheckReads(() => true, _ => null));
        var waiting = never.WaitAsync(Guid.NewGuid(), job => System.Threading.Tasks.Task.FromResult(job()), cts.Token, pollMs: 5);
        await System.Threading.Tasks.Task.Delay(60);
        Assert.False(waiting.IsCompleted);
        cts.Cancel();
        Assert.Null(await waiting);
    }

    // ══ ⭐⭐⭐ CE-1442 (U1, DESIGN_Cluster_Load_Phase §11.7) — the ONE run gate ═══════════════════════════════════════════════════════════

    /// <summary>
    /// ⭐ S1 — the adapter builds the gate from the node's view and the policy it was attached with: error ⇒ closed with the error text; "waiting for" ⇒ that text; the cluster loading ⇒ Loading + Progress; all good ⇒ open;
    /// no view ⇒ open (a bare rig). The Player reads only its OWN play-ready; the Operator also closes on its own local load.
    /// 🔴 Mutations (each compiles): <c>RunGate.From</c> without the <c>inError</c> arm ⇒ the error cell reds; <c>reason</c> ignoring <c>NotOperableReason</c> ⇒ the waiting cell reds; <c>loading</c> ignoring <c>IsClusterLoading</c> ⇒ the loading cell reds;
    /// <c>gatePolicy</c> not stored by <c>AttachRunChoice</c> (always Operator) ⇒ the Player cell reds; the view-less branch returning closed ⇒ the bare-rig cell reds.
    /// </summary>
    [Fact]
    public void CE1442_TheGate_IsBuiltFromTheViewAndThePolicy()
    {
        var op = With(ClusterState.OperatingEdit);
        Assert.True(op.Choice.Gate.Open);
        Assert.Null(op.Choice.ClosedReason);

        HearGate(op, ClusterState.Idle, waitingFor: "Brain (CGF)");
        Assert.False(op.Choice.Gate.Open);
        Assert.Contains("waiting for: Brain (CGF)", op.Choice.Gate.Reason);
        Assert.False(op.Choice.Gate.Loading);

        HearGate(op, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.False(op.Choice.Gate.Open);
        Assert.True(op.Choice.Gate.Loading);
        Assert.Equal("CGF (node 2): Terrain", op.Choice.Gate.Progress);
        Assert.Equal("loading: CGF (node 2): Terrain", op.Choice.Gate.Reason);

        HearGate(op, ClusterState.Degraded, errorReason: "Brain (CGF) lost at sim 00:12:31", loadProgress: "x");
        Assert.True(op.Choice.Gate.InError);
        Assert.False(op.Choice.Gate.Open);
        Assert.False(op.Choice.Gate.Loading);                                         // an error is not a load: no loading screen over the error
        Assert.Contains("Brain (CGF) lost at sim 00:12:31", op.Choice.Gate.Reason);
        Assert.Equal("Brain (CGF) lost at sim 00:12:31", op.Choice.Gate.ErrorReason);

        HearGate(op, ClusterState.OperatingLive, clusterPlayReady: true);
        Assert.True(op.Choice.Gate.Open);

        // the operator also closes on its OWN load (the editor is an observer: the cluster level does not include it); a player opens on its own play-ready alone
        op.View.NoteLocalPhase(NodePhase.Loading, "Terrain", null);
        Assert.False(op.Choice.Gate.Open);
        Assert.Equal("loading: Terrain", op.Choice.Gate.Reason);
        var player = With(ClusterState.OperatingLive, gatePolicy: HostGatePolicy.Player);
        player.View.NoteLocalPhase(NodePhase.PlayReady, null, null);
        HearGate(player, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(player.Choice.Gate.Open);                                         // what the others load is irrelevant to a player

        // no view at all (a bare rig) ⇒ nothing waits
        var bare = new ClusterTimeTransportAdapter(new FdpEventBus(), () => null, () => 0);
        Assert.True(bare.AttachRunChoice(null).Gate.Open);
    }

    /// <summary>
    /// ⭐ S2 — a closed gate disables ▶ with the gate's reason FIRST, ▶ does nothing, the user-transport helpers say disabled in ANY mode, and every mode move is disabled with the reason.
    /// 🔴 Mutations: <c>PlayDisabledReason</c> without the <c>ClosedReason</c> line ⇒ the reason cell reds; <c>Moves()</c> without the closed arm ⇒ the moves cell reds; <c>IsUserPlayEnabled</c> without the gate ⇒ the running-mode cell reds.
    /// </summary>
    [Fact]
    public void CE1442_AClosedGate_DisablesPlayAndEveryMove_WithTheReason()
    {
        var rig = With(ClusterState.OperatingEdit, initialArmed: RunArmed.Live);
        Assert.Null(rig.Choice.PlayDisabledReason);
        HearGate(rig, ClusterState.OperatingEdit, waitingFor: "Brain (CGF)");
        Assert.Contains("waiting for: Brain (CGF)", rig.Choice.PlayDisabledReason);
        Assert.False(rig.F.IsUserPlayEnabled());
        Sent<TransitionStateIntent>(rig);                                            // drain
        rig.Choice.Play();
        Assert.Empty(rig.C.Calls);                                                   // ▶ did nothing
        Assert.Empty(Sent<TransitionStateIntent>(rig));
        Assert.All(rig.Choice.Moves(), m => { Assert.False(m.Enabled); Assert.Contains("waiting for: Brain (CGF)", m.DisabledReason); });
        rig.Choice.Choose(RunArmed.Preview);
        Assert.Equal(RunArmed.Live, rig.Choice.Armed);                               // Choose refused

        var running = With(ClusterState.OperatingLive, running: true);
        Assert.True(running.F.IsUserPlayEnabled());
        HearGate(running, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.False(running.F.IsUserPlayEnabled());                                 // not only from Edit
        Assert.False(running.F.IsUserStepEnabled());
    }

    /// <summary>
    /// ⭐ S3 — the door (the backstop for every caller): while the gate is closed an operator Open / LoadLive / OpenRecording publishes NOTHING and the UI asker shows the reason (an info confirmation); an HTTP caller (the refusing asker)
    /// is refused WITH the reason; a LEAVE (Close, Exit, New Exercise) is never gated — not while closed, not while in error. 🔴 Mutations: <c>Admit</c> without the closed check ⇒ the open rows go out; the check applied to leaves too ⇒ the Close rows stay silent;
    /// <c>DoorMove.Leaving</c> without <c>IsLeave</c> ⇒ the same; <c>RefusingAsker</c> mis-handling the Refused kind ⇒ the HTTP cell reds.
    /// </summary>
    [Fact]
    public void CE1442_TheDoor_RefusesEveryOpenWhileClosed_ButNeverALeave()
    {
        foreach (var errorState in new[] { false, true })
        {
            var rig = With(ClusterState.OperatingEdit, withDoor: true);
            var door = rig.Choice.Door!;
            if (errorState) HearGate(rig, ClusterState.Degraded, errorReason: "Brain (CGF) lost"); else HearGate(rig, ClusterState.OperatingEdit, waitingFor: "Brain (CGF)");
            var why = rig.Choice.ClosedReason!;
            Assert.NotNull(why);

            var opens = new (string Name, Action Go)[]
            {
                ("Open", () => door.Open("hill-attack")),
                ("LoadLive", () => door.LoadLive("hill-attack")),
                ("OpenRecording", () => door.OpenRecording(RunId)),
            };
            foreach (var (name, go) in opens)
            {
                rig.C.Calls.Clear();
                go();
                Assert.True(rig.C.Calls.Count == 0, $"{name} must not go out while closed");
                var told = rig.Choice.Pending;
                Assert.NotNull(told);                                                // the asker is told
                Assert.Equal(why, told!.Text);
                told.Cancel();
            }

            var http = new RefusingAsker();
            door.Open("hill-attack", asker: http);
            Assert.Equal(why, http.Refusal);                                         // HTTP is refused with the reason
            Assert.Empty(rig.C.Calls);

            foreach (var reason in new[] { LeaveReason.Close, LeaveReason.Exit })
            {
                rig.C.Calls.Clear();
                door.Leave(reason);
                Assert.Contains($"Leave:{reason}", rig.C.Calls);                     // the way out stays open
            }
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-6545</c> — a move that meets a BUSY door is not swallowed in silence: the ONE toast says why — a question waiting for a button, or the running unsaved check (and the check is not started twice).
    /// ⛔ Before this <c>Admit</c> just returned: a Start-screen click did nothing, with no word, while a check or a question stood where no toolbar draws it.
    /// 🔴 Mutation: <c>Admit</c>'s busy return without the <c>Notify</c> ⇒ both toast cells are null ⇒ red.
    /// </summary>
    [Fact]
    public void CE6545_ABusyDoor_SaysWhyOnTheOneToast_WhateverMadeItBusy()
    {
        var q = With(ClusterState.Idle, withDoor: true);
        q.Choice.Confirm("Question", "an answer is wanted", "Cancel", new RunModeConfirmation.Button("Go", null));
        q.Choice.Door!.LoadLive("hill-attack");
        Assert.Empty(q.C.Calls);                                                    // nothing went out …
        Assert.Equal(ScenarioDoor.BusyQuestionText, q.Choice.Toast?.Title);         // … and the click said why

        var chk = WithCheckRound(ClusterState.OperatingEdit);
        chk.Choice.Door!.Open("a-scenario");
        Assert.True(chk.Choice.IsCheckingUnsaved);
        Assert.Null(chk.Choice.Toast);                                              // the first move is not refused
        chk.Choice.Door.Open("b-scenario");
        Assert.Equal(ScenarioDoor.BusyCheckingText, chk.Choice.Toast?.Title);
        Assert.Single(Sent<CheckUnsavedIntent>(chk));                               // no second round over the first
    }

    /// <summary>
    /// ⭐ S4 — Cancel on the loading screen asks the host's slave (the <c>cancelLoad</c> the host gave the adapter) to cancel, with a reason; a host that gave none does nothing; the screen is up only while the gate says Loading; the error section shows the reason only in error.
    /// 🔴 Mutations: <c>IRunTransport.CancelLoad</c> not forwarding ⇒ the call list is empty; <c>LoadingScreen.Cancel</c> passing a null reason ⇒ the reason cell reds; <c>Visible</c> = <c>!Gate.Open</c> ⇒ the error / waiting cells red; <c>TextNow</c> always non-null ⇒ the last cell reds.
    /// </summary>
    [Fact]
    public void CE1442_CancelOnTheLoadingScreen_CallsTheHostsCancelLoad_WithAReason()
    {
        var calls = new List<string?>();
        var rig = With(ClusterState.OperatingLive, cancelLoad: r => calls.Add(r));
        var screen = new Hrot.UI.Common.Panels.LoadingScreen(rig.Choice);
        Assert.False(screen.Visible);
        HearGate(rig, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(screen.Visible);
        Assert.Contains("CGF (node 2): Terrain", screen.Text);
        screen.Cancel();
        Assert.Equal(new[] { "cancelled by the user" }, calls);

        HearGate(rig, ClusterState.Degraded, errorReason: "Brain (CGF) lost");
        Assert.False(screen.Visible);                                                // an error shows the error section, not a loading screen
        Assert.Equal("Cluster error — Brain (CGF) lost", new Hrot.UI.Common.Panels.ClusterErrorStatusBarSection(rig.Choice).TextNow());
        HearGate(rig, ClusterState.Idle, waitingFor: "Brain (CGF)");
        Assert.False(screen.Visible);
        Assert.Null(new Hrot.UI.Common.Panels.ClusterErrorStatusBarSection(rig.Choice).TextNow());

        var none = With(ClusterState.OperatingLive);
        new Hrot.UI.Common.Panels.LoadingScreen(none.Choice).Cancel();               // a host with no slave: nothing happens, nothing throws
    }

    /// <summary>⭐ CE-6636 — a failed load returns to Idle, which clears the error; the reason stays on the broadcast and the status section says it in one line
    /// (the first problem). 🔴 Red-proof (compiles): <c>TextNow</c> without the <c>LastLoadFailureLine</c> arm ⇒ red.</summary>
    [Fact]
    public void CE6636_AFailedLoadIsSaid_AfterTheClusterIsBackInIdle()
    {
        var rig = With(ClusterState.OperatingLive);
        var section = new Hrot.UI.Common.Panels.ClusterErrorStatusBarSection(rig.Choice);
        HearGate(rig, ClusterState.Idle, lastLoadError: "[LoadPhase/Scenario] 'x' has 2 behaviour problem(s) — the load is refused:\n - Entities/7 Behavior 'Trigger': when is required\n - more");
        Assert.Equal("Load failed: 'x' has 2 behaviour problem(s) — the load is refused: Behavior 'Trigger': when is required", section.TextNow());
        HearGate(rig, ClusterState.Idle);
        Assert.Null(section.TextNow());
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1445</c> (R-1044, DESIGN_Cluster_Load_Phase §11.8 ③) S3 — <b>the player's waiting screen</b>: with the Player policy it is up whenever the gate is closed (the lobby: closed and NOT loading, with the gate's reason in its text;
    /// loading: <i>Loading — progress</i>), hidden once the node is play-ready, and it offers NO Cancel (a player does not own the load — <see cref="Hrot.UI.Common.Panels.LoadingScreen.CanCancel"/>, and <c>Cancel()</c> reaches no slave).
    /// An operator's screen is unchanged: up only while loading, with Cancel.
    /// 🔴 Mutation: <c>LoadingScreen.Visible</c> ignoring the policy (always <c>Gate.Loading</c>) ⇒ the lobby cell reds; <c>CanCancel</c> always true ⇒ the Cancel cells red.
    /// </summary>
    [Fact]
    public void CE1445_ThePlayersWaitingScreen_ShowsWhileTheGateIsClosed_WithTheReason_AndOffersNoCancel()
    {
        var calls = new List<string?>();
        var player = With(ClusterState.Idle, gatePolicy: HostGatePolicy.Player, cancelLoad: r => calls.Add(r));
        var screen = new Hrot.UI.Common.Panels.LoadingScreen(player.Choice, HostGatePolicy.Player);

        HearGate(player, ClusterState.Idle, waitingFor: "Brain (CGF)");               // the lobby: closed, not loading
        Assert.False(player.Choice.Gate.Open);
        Assert.False(player.Choice.Gate.Loading);
        Assert.True(screen.Visible);
        Assert.StartsWith("Waiting for the scenario…", screen.Text);
        Assert.Contains(player.Choice.Gate.Reason!, screen.Text.Split('\n')[1]);      // the reason on the second line

        player.View.NoteLocalPhase(NodePhase.Loading, "Terrain", null);               // loading: the progress, the same screen
        HearGate(player, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(screen.Visible);
        Assert.Equal("Loading — CGF (node 2): Terrain", screen.Text);

        Assert.False(screen.CanCancel);                                               // no Cancel on a player's screen …
        screen.Cancel();
        Assert.Empty(calls);                                                          // … and nothing reaches the slave

        player.View.NoteLocalPhase(NodePhase.PlayReady, null, null);                  // play-ready: hidden
        HearGate(player, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(player.Choice.Gate.Open);
        Assert.False(screen.Visible);

        // an operator's screen is what it was: the lobby shows nothing, a load shows Cancel
        var op = With(ClusterState.Idle, cancelLoad: r => calls.Add(r));
        var opScreen = new Hrot.UI.Common.Panels.LoadingScreen(op.Choice);
        HearGate(op, ClusterState.Idle, waitingFor: "Brain (CGF)");
        Assert.False(opScreen.Visible);
        Assert.True(opScreen.CanCancel);
        HearGate(op, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(opScreen.Visible);
        opScreen.Cancel();
        Assert.Equal(new[] { "cancelled by the user" }, calls);
    }

    // ── CE-4115: the splash ───────────────────────────────────────────────────────────────────────

    private static (Color Corner, Color Centre) Sample(UiFrameSession frame, int w, int h)
    {
        var img = Raylib.LoadImageFromScreen();
        try { return (Raylib.GetImageColor(img, 3, 3), Raylib.GetImageColor(img, w / 2 + 150, h / 2)); }
        finally { Raylib.UnloadImage(img); }
    }

    private static string ShotsDir() => Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-splash");

    /// <summary>
    /// ⭐⭐ <c>CE-4115</c> (DESIGN_Cluster_Load_Phase §11.7 ④) — the loading screen is a FULL-WINDOW splash: a dark veil (<c>VeilAlpha</c>) over the whole display (corners and centre darkened against the same scene without it), the text
    /// block centred on the golden line (0.382·height), sized by the film subtitles' rule (<c>SubtitleBand.TextSizeFor</c>), and a window drawn UNDER it is not hovered (a modal swallows the click).
    /// 🔴 Mutations: <c>VeilAlpha</c> 0 ⇒ the darkening cells red; <c>GoldenLine</c> 0.5 ⇒ the centre cell reds; the text size <c>s * 1.5f</c> ⇒ the size cell reds; the veil drawn without the modal (a plain window) ⇒ the hover cell reds.
    /// </summary>
    [SkippableFact]
    public void CE4115_TheLoadingScreen_IsAFullWindowVeil_TextAtTheGoldenLine_AndSwallowsTheMouse()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        const int W = UiFrameHarness.DefaultWidth, H = UiFrameHarness.DefaultHeight;
        var rig = With(ClusterState.OperatingLive, cancelLoad: _ => { });
        var screen = new Hrot.UI.Common.Panels.LoadingScreen(rig.Choice);
        using var frame = UiFrameHarness.Begin();
        bool underHovered = false;
        void Scene()
        {
            // ⭐ CE-4242 — the pointer is PUT at the display centre each frame (ImGui's event AND the window's real pointer, the frame rails' Pos precedent):
            //   the rail used to assume the X pointer already sat there under Xvfb, and the control step went red wherever it did not
            ImGui.GetIO().AddMousePosEvent(W / 2f, H / 2f);
            Raylib.SetMousePosition(W / 2, H / 2);
            // something bright under the splash: a full-display window with a button at the display centre (where the pointer is)
            ImGui.SetNextWindowPos(System.Numerics.Vector2.Zero);
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(W, H));
            ImGui.PushStyleColor(ImGuiCol.WindowBg, 0xFFE0E0E0u);
            ImGui.Begin("scene##ce4115", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings);
            ImGui.PopStyleColor();
            ImGui.SetCursorPos(new System.Numerics.Vector2(W / 2f - 60, H / 2f - 20));
            ImGui.Button("under##ce4115", new System.Numerics.Vector2(120, 40));
            underHovered = ImGui.IsItemHovered();
            ImGui.End();
            screen.Render();
        }

        // the button under the splash is AT the centre, where Scene puts the pointer; the control cell proves the pointer is there
        frame.StepN(4, Scene);
        var without = Sample(frame, W, H);
        Assert.True(underHovered, "control: with no splash the button under the mouse IS hovered");
        Assert.True(without.Corner.R > 200 && without.Centre.R > 200, "control: the scene is light");

        HearGate(rig, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        Assert.True(screen.Visible);
        frame.StepN(4, Scene);
        var with = Sample(frame, W, H);
        Assert.InRange(with.Corner.R, 1, 120);                      // darkened across the whole window …
        Assert.InRange(with.Centre.R, 1, 120);                      // … yet the world is barely visible (not black)
        Assert.False(underHovered, "a click at the button under the splash must not reach it");

        var layout = screen.LastLayout!.Value;
        Assert.Equal(Hrot.UI.Common.Map3D.Director.SubtitleBand.TextSizeFor(H), layout.TextSize);   // ONE size rule (the film subtitles')
        Assert.InRange(layout.BlockCenterY, H * Hrot.UI.Common.Panels.LoadingScreen.GoldenLine - 2f, H * Hrot.UI.Common.Panels.LoadingScreen.GoldenLine + 2f);

        // the drawn text really sits there: the bright pixels' vertical band is centred on the golden line (a few px)
        var img = Raylib.LoadImageFromScreen();
        int top = int.MaxValue, bottom = -1;
        try
        {
            for (int y = 0; y < H / 2 + 100; y++)
                for (int x = W / 4; x < 3 * W / 4; x += 1)
                    if (Raylib.GetImageColor(img, x, y).R > 200) { top = Math.Min(top, y); bottom = Math.Max(bottom, y); }
        }
        finally { Raylib.UnloadImage(img); }
        Assert.True(bottom > top, "the text is drawn");
        Assert.InRange((top + bottom) / 2f, H * 0.382f - 0.05f * H, H * 0.382f + 0.05f * H);

        Directory.CreateDirectory(ShotsDir());
        frame.Screenshot(System.IO.Path.Combine(ShotsDir(), "ce4115-splash.png"));
    }

    /// <summary>⭐ <c>CE-4400</c> (docs/UX/loading-message-box-visual.svg; 🔒 user, 2026-11-10: <i>"some dark gray rectangle, solid one, under the text and under the close button, so they together feel like a message box"</i>) —
    /// the text AND the Cancel sit in ONE opaque panel, darker than the veiled screen, with the whole block and the button inside it; read off a real frame. 🔴 Red-proof (compiles): the panel's
    /// <c>AddRectFilled</c> removed ⇒ the pixel inside the panel is the veil's (light scene ⇒ R≈78) ⇒ red.</summary>
    [SkippableFact]
    public void CE4400_TheLoadingText_AndCancel_SitInOneSolidDarkPanel()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        const int W = UiFrameHarness.DefaultWidth, H = UiFrameHarness.DefaultHeight;
        var rig = With(ClusterState.OperatingLive, cancelLoad: _ => { });
        var screen = new Hrot.UI.Common.Panels.LoadingScreen(rig.Choice);
        HearGate(rig, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        using var frame = UiFrameHarness.Begin();
        void Scene()
        {
            ImGui.SetNextWindowPos(System.Numerics.Vector2.Zero);
            ImGui.SetNextWindowSize(new System.Numerics.Vector2(W, H));
            ImGui.PushStyleColor(ImGuiCol.WindowBg, 0xFFE0E0E0u);
            ImGui.Begin("scene##ce4400", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings);
            ImGui.PopStyleColor();
            ImGui.End();
            screen.Render();
        }
        frame.StepN(4, Scene);
        var panel = screen.LastPanel!.Value; var layout = screen.LastLayout!.Value;
        Assert.True(panel.Min.X < W / 2f && panel.Max.X > W / 2f && panel.Min.Y < layout.BlockCenterY && panel.Max.Y > layout.CancelTop!.Value, "the panel holds the text block and the Cancel");
        Assert.True(layout.CancelTop!.Value + ImGui.GetFontSize() < panel.Max.Y, "the Cancel button is inside the panel, not below it");

        var img = Raylib.LoadImageFromScreen();
        try
        {
            var inside = Raylib.GetImageColor(img, (int)panel.Min.X + 6, (int)(panel.Min.Y + panel.Max.Y) / 2);
            var outside = Raylib.GetImageColor(img, (int)panel.Min.X - 12, (int)(panel.Min.Y + panel.Max.Y) / 2);
            Assert.InRange(inside.R, 10, 40);                 // the solid panel (#14161B)
            Assert.True(outside.R > inside.R + 25, $"the panel is darker than the veiled screen round it ({inside.R} vs {outside.R})");
        }
        finally { Raylib.UnloadImage(img); }
        Directory.CreateDirectory(ShotsDir());
        frame.Screenshot(System.IO.Path.Combine(ShotsDir(), "ce4400-loading-box.png"));
    }

    /// <summary>⭐ <c>CE-4406</c> — opening a recording shows the SAME loading box from the committed open (past the door's questions) until the replay is up (🔒 user: <i>"nothing appears … until, a while later,
    /// the Replay Browser opens"</i>); Cancel ends it. 🔴 Red-proof (compiles): <c>RecordingOpening</c> not starting the pending state ⇒ the box is never visible ⇒ red.</summary>
    [Fact]
    public void CE4406_OpeningARecording_ShowsTheLoadingBox_UntilTheReplayIsUp_AndCancelEndsIt()
    {
        var rig = With(ClusterState.Idle, cancelLoad: _ => { });
        var screen = new Hrot.UI.Common.Panels.LoadingScreen(rig.Choice);
        Assert.False(screen.Visible);
        rig.Choice.OpenRecording(RunId);
        Assert.Equal(new[] { $"OpenRecording:{RunId}" }, rig.C.Calls);
        Assert.True(screen.Visible, "from the open until the replay is up the box shows");
        Assert.Equal("Opening recording…", screen.Text);

        HearGate(rig, ClusterState.OperatingReplay);                 // the replay is up
        Assert.False(screen.Visible, "…and goes when the replay is up");

        var again = With(ClusterState.Idle, cancelLoad: _ => { });
        var screen2 = new Hrot.UI.Common.Panels.LoadingScreen(again.Choice);
        again.Choice.OpenRecording(RunId);
        Assert.True(screen2.Visible);
        screen2.Cancel();
        Assert.False(screen2.Visible, "Cancel ends the pending box");
    }

    /// <summary>⭐ <c>CE-4115</c> — a multi-line text keeps one line per '\n', centred as a block on the golden line; the Cancel is under the block for an operator and ABSENT for a player (CE-1445).
    /// 🔴 Mutation: <c>CanCancel</c> always true ⇒ the player cell reds; the Cancel drawn above the text ⇒ the order cell reds.</summary>
    [SkippableFact]
    public void CE4115_Cancel_SitsUnderTheText_ForTheOperator_AndIsAbsentForThePlayer()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var op = With(ClusterState.OperatingLive, cancelLoad: _ => { });
        var opScreen = new Hrot.UI.Common.Panels.LoadingScreen(op.Choice);
        HearGate(op, ClusterState.OperatingLive, loadProgress: "CGF (node 2): Terrain");
        var player = With(ClusterState.Idle, gatePolicy: HostGatePolicy.Player);
        var playerScreen = new Hrot.UI.Common.Panels.LoadingScreen(player.Choice, HostGatePolicy.Player);
        HearGate(player, ClusterState.Idle, waitingFor: "Brain (CGF)");
        Assert.Contains('\n', playerScreen.Text);   // a multi-line text

        using var frame = UiFrameHarness.Begin();
        frame.StepN(3, () => opScreen.Render());
        var o = opScreen.LastLayout!.Value;
        Assert.NotNull(o.CancelTop);
        Assert.True(o.CancelTop > o.BlockCenterY, "Cancel is under the text block");

        frame.StepN(3, () => playerScreen.Render());
        var p = playerScreen.LastLayout!.Value;
        Assert.Null(p.CancelTop);
        Assert.Equal(Hrot.UI.Common.Map3D.Director.SubtitleBand.TextSizeFor(UiFrameHarness.DefaultHeight), p.TextSize);   // the player's splash looks the same
    }

    /// <summary>⭐ <c>CE-1449</c> (R-1044) — every ECS host's run controls come from the ONE factory: no production file builds a <see cref="ClusterTimeTransportAdapter"/> by hand except
    /// <c>NodeRunControls</c> itself and the Orchestrator (not an ECS host — its own panel wiring, CE-1445's row). ⭐ Scans <c>Stride/</c> too: the Stride node was the fifth copy, found by
    /// CE-1445's grep and outside every solution-wide rail. 🔴 Mutation: Stride's <c>NodeRunControls.For(ctx, …)</c> back to <c>new ClusterTimeTransportAdapter(…)</c> ⇒ red, naming the file.</summary>
    [Fact]
    public void CE1449_NoEcsHostBuildsItsRunControlsByHand_StrideIncluded()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "HROT.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var allowed = new[] { "NodeRunControls.cs", "OrchestratorSubsystem.cs", "ClusterPanelRunControls.cs" };
        var offenders = new List<string>();
        foreach (var top in new[] { "Hrot", "FDP" })
            foreach (var f in Directory.EnumerateFiles(Path.Combine(dir!.FullName, top), "*.cs", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(dir.FullName, f).Replace('\\', '/');
                if (rel.Contains("/obj/") || rel.Contains("/bin/") || rel.Contains("Tests") || Array.IndexOf(allowed, Path.GetFileName(f)) >= 0) continue;
                string text = File.ReadAllText(f);
                if (text.Contains("new ClusterTimeTransportAdapter(") || text.Contains("new Hrot.UI.Common.Adapters.ClusterTimeTransportAdapter(")) offenders.Add(rel);
            }
        Assert.True(offenders.Count == 0, "built by hand instead of NodeRunControls.For: " + string.Join(", ", offenders));
    }
}

using System;
using Fdp.Core;
using Hrot.Common.Infrastructure;
using Hrot.Editor.AiShared.Rules;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Rules;

/// <summary>
/// ⭐ CE-4292 (docs/UX/DESIGN_Rules_Bundle.md §3, §4 R2 / R3) — who may edit rules is the SEAT, never the host: Author and Instructor get the rule editor
/// services with no seat refusal, every other seat gets the refusal (greyed with its reason, R-4119); a recording gets no services at all and no
/// Game master. 🔴 Red-proof (compiles): <c>MayEdit</c> returning true for every seat ⇒ the Reviewer row ⇒ red.
/// </summary>
[Collection(Hrot.Editor.AiShared.Tests.PanelSnapshotTestCollection.Name)]
public sealed class TheRulesBundleTests
{
    private static RulesHostServices Host(Seat seat, bool recording = false, bool canCreate = false, Hrot.Common.Interactions.HostActions? actions = null, EntityRepository? w = null, bool trainee = false)
    {
        var world = w ?? new EntityRepository();
        return new RulesHostServices(
            World: () => world, TimelineSource: () => null, Cursor: () => null,
            IdPrefix: "t_", Perspective: "Scenario", Colour: System.Numerics.Vector4.One,
            SelectEntity: _ => { }, ShowOnMap: _ => { }, Seat: () => seat,
            Blocked: recording ? () => "a recording is read-only" : null,
            EntityCreation: canCreate ? () => null : null,
            Recording: recording,
            Actions: actions == null ? null : () => actions,
            TraineeOnly: trainee);
    }

    /// <summary>⭐ U-5 (CE-4335) — the bundle wires BOTH End controls (Rules toolbar, Mission summary) to the host's transport with ONE rule: a host whose transport is idle (no view yet) greys End with "no exercise is loaded" in both; a host with no transport adds no refusal.
    /// 🔴 Red-proof (compiles): the bundle not setting <c>RunRefusal</c> ⇒ both controls stay enabled ⇒ red.</summary>
    [Fact]
    public void U5_BothEndControls_AreWiredToTheHostsTransport_OneRule()
    {
        var bus = new Fdp.Core.FdpEventBus();
        var adapter = new Hrot.UI.Common.Adapters.ClusterTimeTransportAdapter(bus, () => null);   // no cluster view ⇒ Idle
        var world = new EntityRepository();
        var host = new RulesHostServices(World: () => world, TimelineSource: () => null, Cursor: () => null, IdPrefix: "t_", Perspective: "Scenario", Colour: System.Numerics.Vector4.One,
            SelectEntity: _ => { }, ShowOnMap: _ => { }, Seat: () => Seat.Instructor, EntityCreation: () => null, TimeTransport: () => adapter);
        var bundle = new RulesBundle(host);
        Assert.Equal(Hrot.UI.Common.Rules.InstructorEnd.NoExercise, bundle.Rules.End.Offer.DisabledReason);
        Assert.Equal(Hrot.UI.Common.Rules.InstructorEnd.NoExercise, bundle.MissionSummary.End.Offer.DisabledReason);
        Assert.False(bundle.MissionSummary.End.CanEnd);

        var noTransport = new RulesBundle(host with { TimeTransport = null });
        Assert.NotEqual(Hrot.UI.Common.Rules.InstructorEnd.NoExercise, noTransport.MissionSummary.End.Offer.DisabledReason);   // no transport: no refusal of its own
    }

    [Theory]
    [InlineData(Seat.Author, true)]
    [InlineData(Seat.Instructor, true)]
    [InlineData(Seat.SideController, false)]
    [InlineData(Seat.Player, false)]
    [InlineData(Seat.Observer, false)]
    [InlineData(Seat.Reviewer, false)]
    public void CE4292_R2_TheSeatDecidesWhoMayEditRules(Seat seat, bool mayEdit)
    {
        var svc = RuleEditorServicesFactory.Build(Host(seat));
        Assert.NotNull(svc);                                       // a live host always gets the services …
        Assert.Equal(mayEdit, svc!.SeatRefusal!() is null);       // … the SEAT decides, read every frame
        if (!mayEdit) Assert.Contains(seat.ToString(), svc.SeatRefusal!());
        Assert.NotNull(svc.Live); Assert.NotNull(svc.MacroPreview);   // the one factory: every host gets the live + macro services
    }

    [Fact]
    public void CE4292_R3_ARecordingGetsNoEditorAndNoGameMaster_ALiveHostThatCreatesGetsTheGameMaster()
    {
        var onRecording = new RulesBundle(Host(Seat.Reviewer, recording: true));
        Assert.Null(onRecording.Editor);
        Assert.Null(onRecording.GameMaster);
        Assert.Equal("t_rules", onRecording.Rules.Id);
        Assert.Equal("t_mission_summary", onRecording.MissionSummary.Id);
        Assert.Equal("t_trainee_debrief", onRecording.TraineeDebrief.Id);
        Assert.Equal("t_game_summary", onRecording.GameSummary.Id);

        var live = new RulesBundle(Host(Seat.Instructor, canCreate: true));
        Assert.NotNull(live.Editor);
        Assert.NotNull(live.GameMaster);
        Assert.Equal("t_game_master", live.GameMaster!.Id);

        var cannotCreate = new RulesBundle(Host(Seat.Author));
        Assert.Null(cannotCreate.GameMaster);   // a capability the host lacks: no hand-run actions
    }

    /// <summary>
    /// ⭐ L-2 / CE-4320 (LC-15) — the BUNDLE opens Mission summary when the exercise ends (was the editor's alone, CE-4240): ONCE per end, never on a recording host, 0 B per
    /// steady frame. ⭐ CE-6526 (user, 2026-12-12: "must show only once when exercise ends") — Live STARTING (a scenario loaded live) opens NOTHING; LC-15's Live-start open is withdrawn.
    /// 🔴 Red-proof (compiles): the Live-start open put back ⇒ the Edit → Live row opens it ⇒ red.
    /// </summary>
    [Fact]
    public void L2_MissionSummaryOpensOnlyWhenTheExerciseEnds_NotWhenLiveStarts_OnEveryComposingHost()
    {
        var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.ExerciseResult>();
        var mode = Hrot.Common.Editing.EditingMode.Live;
        Hrot.Common.Editing.StationMode.Install(world, () => mode);
        var bundle = new RulesBundle(Host(Seat.Instructor, w: world));
        var windows = new Fdp.Presentation.WindowManager.WindowManager(new Fdp.Presentation.Icons.IconAtlas(nint.Zero, 1, 1, 16f));
        bundle.RegisterInto(new Fdp.Toolkit.Runner.UiBundleContext(windows));
        Assert.Contains((Action)bundle.WatchTheRun, windows.FrameOverlays);    // watched every frame, by composing the bundle

        bundle.WatchTheRun();
        Assert.Equal(0, bundle.SummaryOpenings);                               // first sight of a running exercise: not "starting" it
        mode = Hrot.Common.Editing.EditingMode.Edit; bundle.WatchTheRun();
        mode = Hrot.Common.Editing.EditingMode.Live; bundle.WatchTheRun();
        Assert.Equal(0, bundle.SummaryOpenings);                               // Edit → Live (a scenario loaded live): nothing opens
        Assert.False(bundle.MissionSummary.IsOpen);

        var result = world.CreateEntity();
        world.AddComponent(result, new Fdp.Toolkit.ScenarioRules.ExerciseResult { Phase = Fdp.Toolkit.ScenarioRules.ExercisePhase.Running });
        bundle.WatchTheRun();
        Assert.Equal(0, bundle.SummaryOpenings);
        world.GetComponentRW<Fdp.Toolkit.ScenarioRules.ExerciseResult>(result).Phase = Fdp.Toolkit.ScenarioRules.ExercisePhase.Ended;
        bundle.WatchTheRun(); bundle.WatchTheRun();
        Assert.Equal(1, bundle.SummaryOpenings);                               // Running → Ended: once
        Assert.True(bundle.MissionSummary.IsOpen);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 50; i++) bundle.WatchTheRun();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);      // a steady frame

        var onRecording = new RulesBundle(Host(Seat.Reviewer, recording: true));
        var w2 = new Fdp.Presentation.WindowManager.WindowManager(new Fdp.Presentation.Icons.IconAtlas(nint.Zero, 1, 1, 16f));
        onRecording.RegisterInto(new Fdp.Toolkit.Runner.UiBundleContext(w2));
        Assert.DoesNotContain((Action)onRecording.WatchTheRun, w2.FrameOverlays);   // a recording opens nothing
    }

    /// <summary>⭐ L-2 / CE-4320 (LC-18, PH-6) — the Player's set: his OWN summaries (the Trainee debrief + the game summary; no rules, no instructor's summary, no editing), opened when the exercise
    /// ENDS — never when Live starts. 🔴 Red-proof: the trainee branch of the watcher dropped ⇒ it opens Mission summary (not registered) ⇒ red.</summary>
    [Fact]
    public void L2_ThePlayersSet_IsTheTraineeDebriefAlone_OpenedWhenTheExerciseEnds()
    {
        var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.ScenarioRules.ExerciseResult>();
        var mode = Hrot.Common.Editing.EditingMode.Edit;
        Hrot.Common.Editing.StationMode.Install(world, () => mode);
        var bundle = new RulesBundle(Host(Seat.Player, canCreate: true, w: world, trainee: true));
        var windows = new Fdp.Presentation.WindowManager.WindowManager(new Fdp.Presentation.Icons.IconAtlas(nint.Zero, 1, 1, 16f));
        bundle.RegisterInto(new Fdp.Toolkit.Runner.UiBundleContext(windows));
        Assert.True(windows.TryGetWindow("t_trainee_debrief", out _));
        Assert.True(windows.TryGetWindow("t_game_summary", out _));   // ⭐ R-6 — his own summary under the game profile
        foreach (var id in new[] { "t_rules", "t_mission_summary", "t_game_master" })
            Assert.False(windows.TryGetWindow(id, out _), id + " is not a trainee's");
        Assert.Null(bundle.Editor);

        bundle.WatchTheRun();
        mode = Hrot.Common.Editing.EditingMode.Live; bundle.WatchTheRun();
        Assert.False(bundle.TraineeDebrief.IsOpen);                            // Live starting opens nothing for a trainee
        var result = world.CreateEntity();
        world.AddComponent(result, new Fdp.Toolkit.ScenarioRules.ExerciseResult { Phase = Fdp.Toolkit.ScenarioRules.ExercisePhase.Ended });
        bundle.WatchTheRun();
        Assert.True(bundle.TraineeDebrief.IsOpen);                             // the end: his debrief
        Assert.Equal(1, bundle.SummaryOpenings);
    }

    /// <summary>⭐ CE-4308 (RX6, DESIGN_Rule_Editor_UX §2.5) — the bundle binds the map menu's rule entries on its HOST's actions (every host that composes it), and each
    /// opens the Rules window on the gallery with the unit as the subject / the area filled in. A host passing no actions binds nothing (its map greys the row).
    /// ✅ Red-proof: <c>BindMenuActions</c> not called ⇒ <c>Has(545)</c> false ⇒ red.</summary>
    [Fact]
    public void CE4308_TheMapMenusRuleEntries_AreBoundByTheBundle_AndOpenTheGalleryPreFilled()
    {
        var actions = new Hrot.Common.Interactions.HostActions();
        var host = Host(Seat.Author, actions: actions);
        var bundle = new RulesBundle(host);
        Assert.True(actions.Actions.Has(Hrot.Common.Constants.GlobalActionIds.AddRuleAboutUnit));
        Assert.True(actions.Actions.Has(Hrot.Common.Constants.GlobalActionIds.AddRuleForArea));
        var world = host.World()!;
        var unit = world.CreateEntity();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
        Assert.True(actions.Actions.TryGetHandler(Hrot.Common.Constants.GlobalActionIds.AddRuleAboutUnit, out var about));
        about(world, unit);
        Assert.True(bundle.Rules.IsOpen);
        Assert.Equal(4242, bundle.Rules.GalleryContext.Subject.Ref.NetworkId);
        Assert.True(actions.Actions.TryGetHandler(Hrot.Common.Constants.GlobalActionIds.AddRuleForArea, out var forArea));
        forArea(world, unit);
        Assert.Equal(4242, bundle.Rules.GalleryContext.Area.Ref.NetworkId);
        Assert.False(bundle.Rules.GalleryContext.HasSubject);

        var bare = new Hrot.Common.Interactions.HostActions();
        _ = new RulesBundle(Host(Seat.Author));
        Assert.False(bare.Actions.Has(Hrot.Common.Constants.GlobalActionIds.AddRuleAboutUnit));
    }

    /// <summary>⭐ CE-4322 (L-3) — the bundle gives BOTH End controls the host's one-shot path and the seat's verdict, by construction on every host that can create
    /// entities: an Instructor may end a scenario with no instructor-end rule, a Player may not (with the seat's reason); a recording gets neither.
    /// ✅ Red-proof: <c>WireInstructorEnd</c> not called ⇒ the Instructor's End stays "no instructor-end trigger" ⇒ red.</summary>
    [Fact]
    public void CE4322_BothEndControls_GetTheOneShotPathAndTheSeat()
    {
        var instructor = new RulesBundle(Host(Seat.Instructor, canCreate: true));
        Assert.NotNull(instructor.Rules.End.CreateOneShot);
        Assert.NotNull(instructor.MissionSummary.End.CreateOneShot);
        Assert.Null(instructor.Rules.End.SeatRefusal!());
        Assert.NotEqual(Hrot.UI.Common.Rules.InstructorEnd.NoTrigger, instructor.Rules.End.Offer.DisabledReason);

        var player = new RulesBundle(Host(Seat.Player, canCreate: true));
        Assert.Contains("cannot edit rules", player.Rules.End.Offer.DisabledReason);

        var onRecording = new RulesBundle(Host(Seat.Reviewer, recording: true, canCreate: true));
        Assert.Null(onRecording.Rules.End.CreateOneShot);
    }
}

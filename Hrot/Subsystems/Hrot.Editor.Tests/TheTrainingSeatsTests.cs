using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Runner;
using Hrot.Common;
using Hrot.Editor.DebugApi;
using Hrot.Editor.Director;
using Hrot.Gameplay;
using Hrot.Training.Contracts;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-4726a (docs/designs/training/DESIGN_Training_Data_And_Rules.md §32 SE-1…SE-4) — a TRAINING SEAT in the editor: <c>LocalSeat</c> is the one seat recipe (the seats test builds on it), <c>TrainingSeats</c> owns one per
/// training station (<c>StationId.Of(node, n − 1)</c>) bound to its <c>stations.json</c> id on the editor's <c>TrainingGate</c>, and a trainee is spawned through it with <c>TraineeOf</c> and possessed BY the seat
/// (the scripted station of the same id then drives him, without a second possess). Real headless editor with the seeded NAS (the training-routes fixture's start), one at a time.
/// 🔴 Red-proofs (compile): <c>TrainingSeat_SpawnsATraineeWithTraineeOf</c> — the Bind skipped ⇒ the deploy server cannot map the seat to a station (<c>NoCheckIn</c>); <c>TrainingSeats_StartFreshPerRun</c> — <c>Reset</c> not disposing.
/// </summary>
[Collection(TheEditorServesSeatsCollection.Name)]
public sealed class TheTrainingSeatsTests
{
    private const string DeskStation = "desk-01";   // training/stations.json (the seeded dev catalogue)

    private static EditorSubsystem NewEditor(string? debugPort = null)
    {
        var editor = new EditorSubsystem();
        string? before = Environment.GetEnvironmentVariable("HROT_DEBUG_API_PORT");
        if (debugPort is not null) Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", debugPort);
        try { new SubsystemOrchestrator(new ISubsystem[] { editor }, new RunnerOptions { Headless = true }).Initialize(); }
        finally { if (debugPort is not null) Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", before); }
        return editor;
    }

    private static void Frames(EditorSubsystem editor, Func<bool> done, string what, Func<string>? state = null, int timeoutMs = 60_000)
    {
        long until = Environment.TickCount64 + timeoutMs;
        while (!done())
        {
            Assert.True(Environment.TickCount64 < until, "timed out: " + what + " " + state?.Invoke());
            editor.Update(0.016f);   // ticks the training seats, as in the product
            System.Threading.Thread.Sleep(5);
        }
    }

    private static CheckInInfo CheckIn(EditorSubsystem editor, string requestId)
    {
        var r = editor.TrainingHost!.Service.CheckInAsync(new CheckInRequest(requestId, DeskStation, "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).GetAwaiter().GetResult();
        Assert.True(r.Ok, r.Refusal?.Message);
        return r.Value!;
    }

    /// <summary>SE-1 — the seats test's recipe IS <c>LocalSeat</c>: a seat is found by its station, is never the world's own flow, and Dispose forgets it and closes its end.</summary>
    [Fact(Timeout = 120_000)]
    public void LocalSeat_IsTheTestsRecipe()
    {
        var editor = NewEditor();
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            var seat = LocalSeat.Create(world, node.EntityMap, node.GeoTransform, StationId.Of(node.NodeId, 3));
            Assert.Same(seat.Flow, DeployFlowSystem.Of(world, seat.Station.Value));
            Assert.Null(DeployFlowSystem.Of(world));
            Assert.Equal(seat.Station.Value, seat.Orders.Station);
            Assert.True(seat.End.IsOpen);
            seat.Dispose();
            Assert.Null(DeployFlowSystem.Of(world, seat.Station.Value));
            Assert.False(seat.End.IsOpen);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>SE-2 / TST-7 / TST-8 — a trainee through seat 1: the editor's training service holds his check-in at the bound station, <c>RequestTraining</c> spawns a man carrying <c>TraineeOf {key, check-in}</c> and the SEAT possesses him.</summary>
    [Fact(Timeout = 180_000)]
    public void TrainingSeat_SpawnsATraineeWithTraineeOf()
    {
        var editor = NewEditor();
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            editor.TimeControllerForTest!.SwitchToContinuous();
            TheEditorServesSeatsTests.AuthorRole(editor);
            var seats = editor.TrainingSeats;
            seats.Bind(1, DeskStation);                                        // 🔴 skipped ⇒ the server cannot map the seat's station to a stations.json id
            var seat = seats.SeatOf(1);
            var checkIn = CheckIn(editor, "req-seat-1");
            Frames(editor, () => seat.Flow.State == DeployFlowState.Choosing, "the seat is Choosing", () => $"(state {seat.Flow.State}, '{seat.Flow.Reason}')");
            Assert.True(seat.Flow.RequestTraining(ForceId.Friend, TheEditorServesSeatsTests.RoleNetId, TheEditorServesSeatsTests.AreaNetId, "dev-trainee-1", checkIn.CheckIn));
            Frames(editor, () => seat.Flow.State == DeployFlowState.Playing || (seat.Flow.State == DeployFlowState.Choosing && seat.Flow.LastRefusal.Length > 0), "the trainee plays",
                   () => $"(state {seat.Flow.State}, refusal '{seat.Flow.LastRefusal}')");
            Assert.Equal(DeployFlowState.Playing, seat.Flow.State);
            Assert.True(node.EntityMap.TryGetEntity(seat.Flow.UnitNetId, out var man) && world.IsAlive(man));
            var of = world.GetComponentRO<TraineeOf>(man);
            Assert.Equal("dev-trainee-1", of.TraineeKey.ToString());
            Assert.Equal(checkIn.CheckIn, of.CheckIn.ToString());
            Assert.Equal(seat.Station.Value, PossessionSystem.HolderOf(world, man));   // possessed by the seat of station 1
            Assert.Equal(seats.StationOf(1), seat.Station);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>SE-2 — <c>Bind(n, id)</c> maps seat n's station to its <c>stations.json</c> id on the editor's gate (the deploy server asks the gate); another seat stays unmapped; <c>Reset</c> forgets the binding.</summary>
    [Fact(Timeout = 120_000)]
    public void TrainingSeat_BindsItsStation()
    {
        var editor = NewEditor();
        try
        {
            var seats = editor.TrainingSeats; var gate = editor.TrainingGate!;
            int s1 = seats.StationOf(1).Value, s2 = seats.StationOf(2).Value;
            Assert.NotEqual(s1, s2);
            seats.Bind(1, DeskStation);
            Assert.Equal(DeskStation, gate.StationIdOf(s1));
            Assert.NotEqual(DeskStation, gate.StationIdOf(s2));
            seats.Reset();
            Assert.NotEqual(DeskStation, gate.StationIdOf(s1));
            Assert.Throws<ArgumentException>(() => seats.Bind(0, DeskStation));
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-4814 ST-6 (§19a.5) — <c>Close(1)</c> is the one-seat half of <c>Reset</c>: seat 1's seat is gone (its end closed) and its gate binding dropped, while seat 2 is untouched; closing a seat that does not exist is a no-op; the next use makes a fresh seat.
    /// 🔴 Red-proof (compile): <c>Close</c> not unbinding the gate ⇒ the <c>StationIdOf</c> assertion fails.</summary>
    [Fact(Timeout = 120_000)]
    public void Close_RemovesThatSeatAndItsGateBinding_AndLeavesTheOthers()
    {
        var editor = NewEditor();
        try
        {
            var seats = editor.TrainingSeats; var gate = editor.TrainingGate!;
            int s1 = seats.StationOf(1).Value, s2 = seats.StationOf(2).Value;
            seats.Bind(1, DeskStation); seats.Bind(2, "desk-02");
            var one = seats.SeatOf(1); var two = seats.SeatOf(2);
            Assert.Equal(2, seats.Count);
            seats.Close(1);
            Assert.Null(seats.Existing(1));
            Assert.False(one.End.IsOpen);
            Assert.Equal(1, seats.Count);
            Assert.NotEqual(DeskStation, gate.StationIdOf(s1));                 // the binding is dropped
            Assert.Equal("desk-02", gate.StationIdOf(s2));                      // seat 2 is untouched
            Assert.True(two.End.IsOpen);
            seats.Close(1); seats.Close(7);                                     // not there: a no-op
            Assert.Equal(1, seats.Count);
            seats.Bind(1, DeskStation);
            Assert.NotSame(one, seats.SeatOf(1));                               // the next use is a fresh seat
        }
        finally { editor.Shutdown(); }
    }

    private sealed class NoUnits : Hrot.UI.Common.Map3D.Director.IShotWorld
    {
        public int? Resolve(string who) => null;
        public Vector3? PositionOf(int networkId) => null;
        public System.Collections.Generic.IReadOnlyCollection<string> Names => Array.Empty<string>();
    }

    /// <summary>SE-4 — a run starts with no seat: <c>Reset</c> (what <c>EditorVerifyWorld.BeginTrainingRun / EndTrainingRun</c> call) disposes each seat (its end closes, its flow is forgotten) and the next <c>SeatOf</c> is a new one.
    /// 🔴 Red-proof: <c>Reset</c> not disposing ⇒ the old end stays open.</summary>
    [Fact(Timeout = 120_000)]
    public void TrainingSeats_StartFreshPerRun()
    {
        var editor = NewEditor();
        try
        {
            var world = editor.NodeForTest!.World;
            var first = editor.TrainingSeats.SeatOf(1);
            int resets = 0;
            var vw = new EditorVerifyWorld(() => world, new NoUnits(), _ => null, () => null, null, () => { resets++; editor.TrainingSeats.Reset(); });
            vw.BeginTrainingRun();                                              // a run begins …
            Assert.Equal(1, resets);
            Assert.False(first.End.IsOpen);                                     // … the old seat is gone
            Assert.Null(DeployFlowSystem.Of(world, first.Station.Value));
            Assert.Equal(0, editor.TrainingSeats.Count);
            var second = editor.TrainingSeats.SeatOf(1);
            Assert.NotSame(first, second);
            Assert.True(second.End.IsOpen);
            vw.EndTrainingRun();                                                // … and ends
            Assert.Equal(2, resets);
            Assert.False(second.End.IsOpen);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>SE-3 — the scripted station of the SAME id drives the man the seat possessed: it ADOPTS him (no second possess — the possess journal does not grow) and its <c>body</c> walk moves him.</summary>
    [Fact(Timeout = 180_000)]
    public void TrainingSeat_ScriptedStationDrivesTheSeatsMan_WithoutASecondPossess()
    {
        var editor = NewEditor(DebugApiTestHost.FreePort().ToString());
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            editor.TimeControllerForTest!.SwitchToContinuous();
            TheEditorServesSeatsTests.AuthorRole(editor);
            var seats = editor.TrainingSeats;
            seats.Bind(1, DeskStation);
            var seat = seats.SeatOf(1);
            var checkIn = CheckIn(editor, "req-seat-drive");
            Frames(editor, () => seat.Flow.State == DeployFlowState.Choosing, "Choosing");
            Assert.True(seat.Flow.RequestTraining(ForceId.Friend, TheEditorServesSeatsTests.RoleNetId, TheEditorServesSeatsTests.AreaNetId, "dev-trainee-1", checkIn.CheckIn));
            Frames(editor, () => seat.Flow.State == DeployFlowState.Playing, "Playing", () => $"(state {seat.Flow.State}, refusal '{seat.Flow.LastRefusal}')");
            Assert.True(node.EntityMap.TryGetEntity(seat.Flow.UnitNetId, out var man));
            int possesses = Fdp.Toolkit.Replication.Edits.EditJournal.Of(world) is var j ? Enumerable.Range(0, j.Count).Count(i => j[i].Label == "Take control") : 0;

            var scripted = editor.DebugApiServiceForTest!.ScriptedStationAt(1)!;
            scripted.Adopt(seat.Flow.UnitNetId);                                   // no Possess: the seat already holds him
            var from = world.GetComponentRO<SimTransform>(man).Position;
            Assert.Null(scripted.Body(new StationAction { Kind = "body", Station = 1, WalkPoint = new Vector3((float)from.X + 12f, (float)from.Y, 0f) }, 0));
            Frames(editor, () => { scripted.Frame(0); return world.GetComponentRO<SimTransform>(man).Position.X > from.X + 2.0; }, "the man walked",
                   () => $"(at {world.GetComponentRO<SimTransform>(man).Position.X} from {from.X})");

            int after = Fdp.Toolkit.Replication.Edits.EditJournal.Of(world) is var j2 ? Enumerable.Range(0, j2.Count).Count(i => j2[i].Label == "Take control") : 0;
            Assert.Equal(possesses, after);                                        // no second possess
            Assert.Equal(seat.Station.Value, PossessionSystem.HolderOf(world, man));   // still the seat's man
        }
        finally { editor.Shutdown(); }
    }
}

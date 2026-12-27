using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Presentation.Fonts;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Hrot.Editor.AiShared.Selection;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using Hrot.Editor.UiFrameRail;
using ImGuiNET;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐ CE-2507 (docs/designs/malfunctions/DESIGN_Malfunctions.md §8 MF-5; mockup <c>malfunctions-instructor.svg</c> M1–M4) — the instructor's <b>Malfunctions</b> tab: offered for one
/// entity carrying <see cref="Malfunctions"/>, in every mode; registered by the editor; ONLY the type's kinds; Start / End are <see cref="MalfunctionCommands"/> requests (Source
/// Instructor) whose verdicts show in the Requests strip (a refusal red); read-only in replay; a note while editing; a steady frame under the ImGui floor.
/// </summary>
[Collection("MalfunctionKindsStatic")]
public sealed class MalfunctionsDetailsViewTests
{
    private const long Type = 640;

    private static DetailsContext Context(Entity e, VariableRunState mode) => new(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { e }, null, "Scenario", mode);

    private static (EntityRepository W, Entity E) World(bool withActive)
    {
        var w = new EntityRepository();
        w.RegisterComponent<TkbIdentity>();
        w.RegisterComponent<Malfunctions>();
        w.RegisterComponent<MalfunctionControl>();
        w.SetSingleton(new GlobalTime { TotalTime = 125d });
        var e = w.CreateEntity();
        w.AddComponent(e, new TkbIdentity { TkbType = new TkbTypeId(Type) });
        w.AddComponent(e, new Malfunctions { NextRowId = 1 });
        w.AddComponent(e, default(MalfunctionControl));
        w.SetAuthority<Malfunctions>(e, true);
        w.SetAuthority<MalfunctionControl>(e, true);
        MalfunctionCatalog.Of(w).Set(Type, new[]
        {
            new MalfunctionSupport(MalfunctionKinds.HashOf("device.power-loss"), 1f, 1f, 0f, 0f, MalfunctionExit.Cleared, 30f),
            new MalfunctionSupport(MalfunctionKinds.HashOf("device.video-loss"), 1f, 1f, 1f, 600f, MalfunctionExit.None, 0f),
        });
        if (withActive)
        {
            ref var m = ref w.GetComponentRW<Malfunctions>(e);
            m.Rows[0] = new MalfunctionRow { Kind = MalfunctionKinds.HashOf("device.video-loss"), RowId = m.NextRowId++, State = MalfunctionState.Active, Source = MalfunctionSource.Trigger, StartedAt = 120d, EndsAt = 160d };
            m.Rows[1] = new MalfunctionRow { Kind = MalfunctionKinds.HashOf("device.power-loss"), RowId = m.NextRowId++, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Cleared, Source = MalfunctionSource.Instructor, Expected = MalfunctionExit.Cleared, WithinSeconds = 30f, StartedAt = 60d, EndedAt = 75d };
            m.Count = 2;
        }
        return (w, e);
    }

    [Fact]
    public void TheTab_IsOfferedForOneMalfunctioningEntity_InEveryMode_TitledMalfunctions_AndTheEditorRegistersIt()
    {
        var (w, e) = World(false);
        var d = MalfunctionsDetailsViewDescriptor.For(() => w);
        Assert.Equal("Malfunctions", d.Title);
        Assert.Contains(typeof(Malfunctions), d.Requires);
        Assert.Equal(Hrot.Common.Actions.ActionAvailability.Always, d.Availability);
        Assert.True(d.AppliesTo(Context(e, VariableRunState.Running)));
        Assert.True(NodeEditor.Core.Widgets.Icons.TryGet("tab/malfunctions", out _));
        string src = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Subsystems", "Hrot.Editor", "EditorSubsystem.cs"));
        Assert.Contains("MalfunctionsDetailsViewDescriptor.For(() => _world, () => _tkbDatabase)", src);   // ⭐ CE-6659 — the host HAS the TKB, so it passes it
    }

    private static void Pos(float x, float y) { ImGui.GetIO().AddMousePosEvent(x, y); Raylib_cs.Raylib.SetMousePosition((int)Math.Round(x), (int)Math.Round(y)); }

    private static void Click(UiFrameSession frame, Action draw, Vector2 at)
    {
        frame.Step(() => { Pos(at.X, at.Y); draw(); });
        frame.Step(() => { Pos(at.X, at.Y); ImGui.GetIO().AddMouseButtonEvent(0, true); draw(); });
        frame.Step(() => { Pos(at.X, at.Y); ImGui.GetIO().AddMouseButtonEvent(0, false); draw(); });
        frame.Step(() => { Pos(5, 5); draw(); });
        frame.Step(draw);
    }

    /// <summary>
    /// ⭐ R-4138 / R-4146 — M1 measured: the Start row's controls in ONE value column (Kind · Severity · For · Expected), Start right of Expected; the Active table above the
    /// Ended one, one End per ACTIVE row only; an End click is a request (Source Instructor) that the entity applies (Repaired) and whose verdict shows in the Requests strip;
    /// a steady frame under the ImGui floor. SKIPS without a display (<c>xvfb-run -a dotnet test … --filter MalfunctionsDetailsViewTests</c>; <c>HROT_RAIL_SHOTS=dir</c> saves the frame).
    /// 🔴 Red-proof: an End that does not send ⇒ the row stays Active and no verdict line appears.
    /// </summary>
    [SkippableFact]
    public void Live_TheStartRowIsOneColumn_EndIsARequest_TheVerdictShows()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (w, e) = World(true);
        var view = new MalfunctionsDetailsView(() => w);
        using var frame = UiFrameHarness.Begin(900, 700);
        new EditorFontService().Initialize(1f, 1f);
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(870, 660));
            ImGui.Begin("Details — Rangefinder##mf");
            view.Draw(Context(e, VariableRunState.Running), "rail");
            ImGui.End();
        }
        frame.StepN(6, Draw);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) { Directory.CreateDirectory(dir); frame.Screenshot(Path.Combine(dir, "malfunctions-live.png")); }
        var r = new Dictionary<string, (Vector2 Min, Vector2 Max)>(view.Rects);
        foreach (var k in new[] { "kind", "severity", "for", "expected", "start", "active.0", "end.0", "ended.0" }) Assert.True(r.ContainsKey(k), $"the tab drew '{k}'");
        foreach (var k in new[] { "severity", "for", "expected" }) Assert.True(Math.Abs(r[k].Min.X - r["severity"].Min.X) < 4f, $"'{k}' starts the value column");
        Assert.True(r["kind"].Min.X >= r["severity"].Min.X, "the kind's combo sits in the value column (after its icon)");
        Assert.True(r["start"].Min.X > r["expected"].Max.X, "Start is right of Expected");
        Assert.True(r["active.0"].Max.Y < r["ended.0"].Min.Y, "Active above Ended");
        Assert.False(r.ContainsKey("end.1"), "only the active row has End");

        frame.StepN(3, Draw);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 20; i++) frame.Step(Draw);
        long perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 20;
        Assert.True(perFrame < 256, $"a steady frame of the tab allocates {perFrame} B (the ImGui driver's own floor, not the tab's)");

        Click(frame, Draw, (r["end.0"].Min + r["end.0"].Max) * 0.5f);
        Assert.Equal(1, w.GetComponentRO<MalfunctionControl>(e).Pending);            // the request is committed on the owner — never a direct write
        MalfunctionStep.Before(w, e, 126d);                                           // the entity's own step decides
        frame.StepN(2, Draw);
        var row = w.GetComponentRO<Malfunctions>(e).Rows[0];
        Assert.Equal(MalfunctionState.Ended, row.State);
        Assert.Equal(MalfunctionExit.Repaired, row.EndedBy);
        Assert.True(view.Rects.ContainsKey("request.0"), "the verdict line shows");
    }

    /// <summary>⭐ CE-6659 (found walking tutorial T41) — the UI reads a PRESENTATION copy whose catalog nobody filled: the kinds come from the type's TKB record.
    /// 🔴 Red-proof (compiles): <c>LoadKinds</c> not falling back to <c>KindsOfType</c> ⇒ no Start row ⇒ red.</summary>
    [SkippableFact]
    public void CE6659_AWorldWithAnEmptyCatalog_OffersTheTypesKinds_FromTheTkb()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var w = new EntityRepository();
        w.RegisterComponent<TkbIdentity>(); w.RegisterComponent<Malfunctions>(); w.RegisterComponent<MalfunctionControl>();
        var e = w.CreateEntity();
        w.AddComponent(e, new TkbIdentity { TkbType = new TkbTypeId(Type) });
        w.AddComponent(e, new Malfunctions { NextRowId = 1 });
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var t = new Fdp.Interfaces.TkbTemplate("Rangefinder", new TkbTypeId(Type));
        t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DeviceDefDto());
        t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MalfunctionsDto { Kinds = { new Fdp.Toolkit.Tkb.Domain.MalfunctionSupportDto { Kind = "device.video-loss", SeverityMin = 1, SeverityMax = 1, DurationMin = 1, DurationMax = 60 } } });
        db.Register(t);
        var view = new MalfunctionsDetailsView(() => w, () => db);
        using var frame = UiFrameHarness.Begin(900, 700);
        new EditorFontService().Initialize(1f, 1f);
        frame.StepN(4, () =>
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(870, 660));
            ImGui.Begin("Details##mf6659");
            view.Draw(Context(e, VariableRunState.Running), "rail");
            ImGui.End();
        });
        Assert.True(view.Rects.ContainsKey("kind"), "the Start row offers the type's kinds");
        Assert.True(view.Rects.ContainsKey("start"));
    }

    /// <summary>⭐ M3 — REPLAY: the same tables, read-only — no Start row, no End, no Requests strip. M4 — EDITING: no controls, the note.</summary>
    [SkippableFact]
    public void Replay_IsReadOnly_AndEditing_SaysARunIsNeeded()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (w, e) = World(true);
        var view = new MalfunctionsDetailsView(() => w);
        using var frame = UiFrameHarness.Begin(900, 700);
        new EditorFontService().Initialize(1f, 1f);
        var mode = VariableRunState.Replay;
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(870, 660));
            ImGui.Begin("Details — Rangefinder##mf");
            view.Draw(Context(e, mode), "rail");
            ImGui.End();
        }
        frame.StepN(4, Draw);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) { Directory.CreateDirectory(dir); frame.Screenshot(Path.Combine(dir, "malfunctions-replay.png")); }
        Assert.True(view.Rects.ContainsKey("active.0") && view.Rects.ContainsKey("ended.0"), "replay shows the recorded rows");
        foreach (var k in new[] { "kind", "start", "end.0", "request.0" }) Assert.False(view.Rects.ContainsKey(k), $"replay draws no '{k}'");
        mode = VariableRunState.Planning;
        frame.StepN(2, Draw);
        Assert.Empty(view.Rects);
    }

    /// <summary>⭐ A refused request shows: an End of a row id that does not exist is refused by the entity, and the strip carries the reason.</summary>
    [Fact]
    public void ARefusedEnd_IsAnsweredWithTheReason_InTheOutcomeLog()
    {
        var (w, e) = World(false);
        var t = MalfunctionCommands.End(w, e, 99, null, MalfunctionSource.Instructor);
        MalfunctionStep.Before(w, e, 126d);
        Assert.True(EditOutcomeLog.Of(w).TryGet(t.RequestId, out var o));
        Assert.Equal(EditStatus.Refused, o.Status);
        Assert.Contains("no such active malfunction", o.Reason);
    }
}

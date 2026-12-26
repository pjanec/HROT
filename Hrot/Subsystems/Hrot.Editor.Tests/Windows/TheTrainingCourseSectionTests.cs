using System;
using System.IO;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Tkb;
using Hrot.Common;
using Hrot.Editor.Scenario;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Edits;
using Xunit;
using ImGui = ImGuiNET.ImGui;

namespace Hrot.Editor.Tests.Windows;

/// <summary>
/// ⭐ CE-6647 (DESIGN_Training_Data_And_Rules §51; mockup training-course-editor.svg) — a training course set up in the editor. The model: the block is written to the resident header with the
/// §27 names, a picked start / evaluation gets a <c>RefKey</c>, each edit is one undo step. The frame rail: the controls sit in ONE column (the mockup), closed = not drawn.
/// 🔴 Red-proofs (compile): <c>PickKeyed</c> not adding the RefKey ⇒ the pick rail red; <c>Stamp</c> not copying Training into the header ⇒ every model rail red.
/// </summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class TheTrainingCourseSectionTests
{
    private sealed record Fx(EntityRepository Repo, TrainingCourseAuthoring Model, EditHistory History, Entity Role, Entity Area, Entity Eval) : IDisposable
    {
        public void Dispose() => Repo.Dispose();
        public JsonObject? Block => ScenarioDescription.HeaderOf(Repo)?.Training;
    }

    private static Fx Fixture()
    {
        var repo = new EntityRepository();
        repo.RegisterManagedComponent<UnitIntent>();
        repo.RegisterManagedComponent<BehaviorStartRecord>();
        repo.RegisterManagedComponent<ScenarioDescriptionResident>();
        repo.RegisterComponent<DeployRole>();
        repo.RegisterComponent<SpawnArea>();
        repo.RegisterComponent<EntityInfo>();
        ScenarioDescription.Stamp(repo, "desc", "scenario", "h", null, "");
        var history = new EditHistory();
        var role = repo.CreateEntity();
        repo.AddComponent(role, new DeployRole { Side = ForceId.Friend, Name = new FixedString32("Trainee") });
        var area = repo.CreateEntity();
        repo.AddComponent(area, new EntityInfo { Name = new FixedString64("Firing point") });
        repo.AddComponent(area, new SpawnArea { Side = ForceId.Friend });
        var eval = repo.CreateEntity();
        repo.AddComponent(eval, new EntityInfo { Name = new FixedString64("Trainee evaluation") });
        repo.SetManagedComponent(eval, new BehaviorStartRecord { BehaviorName = "MemberEvaluation", InstanceId = 1,
            JsonParams = """{"common":{"title":"Trainee evaluation"},"library":"macros/evaluation/marksmanship"}""" });
        var model = new TrainingCourseAuthoring(() => repo, history, () => null, (_, edit) => edit(repo));
        return new Fx(repo, model, history, role, area, eval);
    }

    [Fact]
    public void TickingTheCourse_WritesTheBlock_AndTakesTheOnlyRoleStartAndEvaluation()
    {
        using var f = Fixture();
        Assert.False(f.Model.Read().IsCourse);

        f.Model.SetCourse(true);

        var b = f.Block!;
        Assert.Equal("marksmanship", (string?)b["area"]);
        Assert.Equal("Trainee", (string?)b["role"]);
        Assert.Equal("@FiringPoint", (string?)b["start"]);
        Assert.Equal("@TraineeEvaluation", (string?)b["evaluation"]);
        Assert.Equal("FiringPoint", f.Repo.GetComponentRO<RefKey>(f.Area).Value.ToString());
        Assert.Equal("TraineeEvaluation", f.Repo.GetComponentRO<RefKey>(f.Eval).Value.ToString());
        Assert.Equal("The role has no person", f.Model.Read().Problem);

        f.Model.SetPerson(f.Role, 2017);
        Assert.Null(f.Model.Read().Problem);
    }

    [Fact]
    public void AnAuthoredKeyIsKept_AndATakenNameIsSuffixed()
    {
        using var f = Fixture();
        f.Repo.RegisterComponent<RefKey>();
        f.Repo.AddComponent(f.Eval, new RefKey("FiringPoint"));   // the name the area would take
        f.Model.SetCourse(true);
        Assert.Equal("@FiringPoint2", (string?)f.Block!["start"]);
        Assert.Equal("@FiringPoint", (string?)f.Block!["evaluation"]);   // the authored key, never renamed
    }

    [Fact]
    public void EveryEditIsOneUndoStep_AndUndoTakesTheKeyAway()
    {
        using var f = Fixture();
        f.Model.SetCourse(true);
        int steps = f.History.Count;
        f.Model.SetField("level", 2, "Set the course's level");
        Assert.Equal(steps + 1, f.History.Count);
        Assert.True(f.History.Undo());
        Assert.Equal(1, (int?)f.Block!["level"]);

        while (f.History.CanUndo) Assert.True(f.History.Undo());
        Assert.Null(f.Block);
        Assert.False(f.Repo.HasComponent<RefKey>(f.Area));
        Assert.False(f.Repo.HasComponent<RefKey>(f.Eval));
    }

    [Fact]
    public void RenamingTheRole_RenamesTheBlockWithIt()
    {
        using var f = Fixture();
        f.Model.SetCourse(true);
        f.Model.SetRoleName(f.Role, "Shooter");
        Assert.Equal("Shooter", f.Repo.GetComponentRO<DeployRole>(f.Role).Name.ToString());
        Assert.Equal("Shooter", (string?)f.Block!["role"]);
        Assert.Equal(0, f.Model.Read().RoleIndex);
    }

    /// <summary>⭐ CE-6649 — every edit goes through the host's writer (the threaded editor's sim-side job), never straight into the read world.
    /// 🔴 Red-proof: an edit stamping the read world itself ⇒ the block appears ⇒ red.</summary>
    [Fact]
    public void EveryEditGoesThroughTheHostsWriter()
    {
        using var f = Fixture();
        var posted = new System.Collections.Generic.List<Action<EntityRepository>>();
        var model = new TrainingCourseAuthoring(() => f.Repo, f.History, () => null, (_, edit) => posted.Add(edit));
        model.SetCourse(true);
        model.SetPerson(f.Role, 2017);
        Assert.Null(f.Block);
        Assert.Equal(0L, f.Repo.GetComponentRO<DeployRole>(f.Role).PersonTkbType.Value);

        foreach (var edit in posted) edit(f.Repo);
        Assert.Equal("@FiringPoint", (string?)f.Block!["start"]);
        Assert.Equal(2017L, f.Repo.GetComponentRO<DeployRole>(f.Role).PersonTkbType.Value);
    }

    /// <summary>⭐ CE-13216 — a role's extra kits are set, named and removed as one undo step each (the station's kit picker reads them).
    /// 🔴 Red-proof: <c>SetKit</c> writing Kit1 for every index ⇒ the second kit replaces the first ⇒ red.</summary>
    [Fact]
    public void CE13216_TheRolesKits_AreSetNamedAndRemoved_OneStepEach()
    {
        using var f = Fixture();
        f.Model.SetCourse(true);
        f.Model.SetPerson(f.Role, 2017);
        int steps = f.History.Count;
        f.Model.SetKit(f.Role, 1, 2004, "Grenadier");
        f.Model.SetKit(f.Role, 2, 2003, "");
        Assert.Equal(steps + 2, f.History.Count);
        var r = f.Repo.GetComponentRO<DeployRole>(f.Role);
        Assert.Equal((2004L, "Grenadier", 2003L), (r.Kit1Tkb.Value, r.Kit1Name.ToString(), r.Kit2Tkb.Value));
        Assert.Equal(new[] { ("Grenadier", 2004L), ("", 2003L) }, f.Model.Read().Kits);
        f.Model.SetKit(f.Role, 2, 0, "x");
        Assert.Single(f.Model.Read().Kits);
        Assert.True(f.History.Undo());
        Assert.Equal(2003L, f.Repo.GetComponentRO<DeployRole>(f.Role).Kit2Tkb.Value);
    }

    [Fact]
    public void TheSection_DrawsItsControlsInOneColumn_AndAPlainScenarioShowsOnlyTheTick()
    {
        using var f = Fixture();
        using var frame = UiFrameHarness.Begin(700, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        var section = new TrainingCourseSection(f.Model);
        Action<ImGuiNET.ImGuiIOPtr>? inject = null;
        void Step(int times)
        {
            for (int i = 0; i < times; i++)
                frame.Step(() =>
                {
                    inject?.Invoke(ImGui.GetIO());
                    ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                    ImGui.SetNextWindowSize(new Vector2(560, 600), ImGuiNET.ImGuiCond.Always);
                    ImGui.Begin("Details");
                    section.DrawHeader();
                    ImGui.End();
                });
        }
        void Pos(ImGuiNET.ImGuiIOPtr io, Vector2 p) { io.AddMousePosEvent(p.X, p.Y); Raylib_cs.Raylib.SetMousePosition((int)Math.Round(p.X), (int)Math.Round(p.Y)); }
        void Click(Vector2 p)
        {
            inject = io => Pos(io, p); Step(2);
            inject = io => { Pos(io, p); io.AddMouseButtonEvent(0, true); }; Step(1);
            inject = io => { Pos(io, p); io.AddMouseButtonEvent(0, false); }; Step(1);
            inject = null; Step(3);
        }

        Step(3);
        Assert.False(section.Open);   // closed until asked, like Parameters
        Click((section.HeaderRect.Min + section.HeaderRect.Max) / 2);
        Step(3);
        Assert.True(section.Open);
        Assert.Equal(default, section.AreaRect.Min);   // a plain scenario draws no course rows
        Assert.Null(section.Status);

        f.Model.SetCourse(true);
        System.Threading.Thread.Sleep(300);   // the snapshot is re-read four times a second
        Step(3);
        float x = section.ToggleRect.Min.X;
        foreach (var r in new[] { section.AreaRect, section.LevelRect, section.KindRect, section.LimitRect, section.RoleRect, section.PersonRect, section.StartRect, section.EvaluationRect })
            Assert.Equal(x, r.Min.X, 0.5f);
        Assert.Equal(section.AreaRect.Max.Y - section.AreaRect.Min.Y, section.StartRect.Max.Y - section.StartRect.Min.Y, 0.5f);
        Assert.Equal("The role has no person", section.Status);
        f.Model.SetPerson(f.Role, 2017);
        f.Model.SetKit(f.Role, 1, 2004, "Grenadier");
        System.Threading.Thread.Sleep(300);
        Step(3);
        Assert.Equal(x, section.KitNameRect.Min.X, 0.5f);   // CE-13216 — the kit row starts in the same column, its person beside it
        Assert.True(section.KitPersonRect.Min.X > section.KitNameRect.Max.X);
        Assert.Equal(x, section.AddKitRect.Min.X, 0.5f);

        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir)
        {
            f.Model.SetPerson(f.Role, 2017);
            System.Threading.Thread.Sleep(300);
            Step(3);
            frame.Screenshot(Path.Combine(dir, "training-course-section.png"));
        }
    }
}

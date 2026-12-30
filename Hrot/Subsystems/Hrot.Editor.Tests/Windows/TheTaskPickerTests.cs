using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Hrot.CGF.Configuration;
using Hrot.Common.Events;
using Hrot.Core.Mission;
using Hrot.Editor.AiShared.Selection;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.Map.Common.Events;
using Hrot.Map.Definitions.Behavior;
using Hrot.Presentation.Orders;
using Hrot.UI.Common.Adapters;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Editor.Tests.Windows;

/// <summary>
/// ⭐⭐ CE-4359 (docs/UX/DESIGN_Mission_Plan_Editor.md §5.13, R-4184; mockup <c>task-picker-visual.svg</c>) — <b>+ Add task</b> opens the ONE <c>PickerWindow</c> (Tree layout, side pane) over the production behaviour
/// registry: a Rifleman is offered <b>44</b> tasks in the fixed folders (Orders 4 · Movement 8 · Combat 14 · Weapons and vehicles 7 · Casualties and engineering 6 · Crowd and surrender 2 · Reactions 3) — the
/// tests / demos / samples (44) behind the off <i>Show tests and demos</i> tick, the operator and the SOPs never; names are words; the last pick is first. Frame rails run under
/// <c>xvfb-run -a -s "-screen 0 1600x1200x24"</c> and skip without a display — ⛔ a skip is not a gate row.
/// 🔴 Red-proof: <c>TaskPicker.IsHiddenGroup</c> returning false ⇒ the Rifleman lists 89, the tick hides nothing.
/// </summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class TheTaskPickerTests : IDisposable
{
    private readonly EntityRepository _repo = new();
    private readonly BehaviorRegistry _registry = new();
    private readonly TkbDatabase _tkb = HrotEnvironment.CreateTkb();

    public TheTaskPickerTests()
    {
        _repo.RegisterComponent<TkbIdentity>();
        _repo.RegisterComponent<NetworkIdentity>();
        _repo.RegisterManagedComponent<ActiveMissionPlan>();
        _repo.RegisterEvent<MissionControlAckEvent>();
        CgfBehaviorSetup.LoadFromAiAssembly(_registry);
    }

    public void Dispose() => _repo.Dispose();

    /// <summary>What a rifleman's picker lists with the tests hidden: its tasks + Wait (2026-12-25: 50 + 1; the behaviors lane adds tasks — recount when one lands).</summary>
    private const int Offered = 52;

    private (Entity Entity, int Net, DISEntityType Dis, ScenarioMissionService Svc) Unit(long tkbType)
    {
        Assert.True(_tkb.TryGetByType((TkbTypeId)tkbType, out var t));
        var e = _repo.CreateEntity();
        int net = 4000 + e.Index;
        _repo.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)tkbType });
        _repo.AddComponent(e, new NetworkIdentity { Value = net });
        _repo.SetDisType(e, t.DisType);
        return (e, net, t.DisType, new ScenarioMissionService(_repo.Bus, _repo, _registry));
    }

    private List<PickerEntry> EntriesOf(long tkbType)
    {
        var u = Unit(tkbType);
        return TaskPicker.Entries(u.Dis, u.Svc.GetAvailableBehaviorChoices(u.Net), ParamsDtoRegistry.Default, developer: true);   // ⭐ CE-6558 — these rails count the tests behind the tick
    }

    /// <summary>⭐ CE-15013 (found walking tutorial T65) — a unit's list holds ITS way of an order only: a helicopter is offered <i>Move</i> and <i>Attack</i>, never the ground vehicle's
    /// <i>Platform move</i> / <i>Platform attack</i> beside them (picked, the helicopter stayed where it was); the vehicle's own list is unchanged by it. 🔴 Red-proof (compiles):
    /// <c>IsAnotherClassesOrder</c> returning false ⇒ red.</summary>
    [Fact]
    public void CE15013_AHelicopterIsNotOfferedTheGroundVehiclesWayOfItsOwnOrders()
    {
        var names = EntriesOf(TkbEntityTypes.Heli_AH64).Select(e => e.Name).ToList();
        Assert.Contains("Move", names);
        Assert.Contains("Attack", names);
        Assert.DoesNotContain("Platform move", names);
        Assert.DoesNotContain("Platform attack", names);
        Assert.Contains("Move", EntriesOf(TkbEntityTypes.Boat_Swift).Select(e => e.Name));
    }

    /// <summary>⭐ CE-15014 (found walking tutorial T68) — an aircraft and a boat are offered <i>Follow route</i>: every flight and every passage in the scenarios is one, and the author could not
    /// give it. 🔴 Red-proof (compiles): <c>FollowRoute</c>'s classes without <c>AirPlatform</c> ⇒ red.</summary>
    [Theory]
    [InlineData(TkbEntityTypes.Jet_AttackA10)]
    [InlineData(TkbEntityTypes.Heli_AH64)]
    [InlineData(TkbEntityTypes.Boat_Swift)]
    public void CE15014_AnAircraftAndABoatAreOfferedFollowRoute(long type)
        => Assert.Contains("Follow route", EntriesOf(type).Select(e => e.Name));


    /// <summary>⭐ CE-6592 — a stochastic unit runs a generic play, so the order's grey line names the order the author chose, not the split unit's physical
    /// behaviour (<c>PlatoonDefend</c>). ✅ Red-proof: the <c>stochastic</c> arm in <c>Entries</c> removed ⇒ the line reads the behaviour again.</summary>
    [Fact]
    public void CE6592_AStochasticUnitsOrder_IsNamedByTheOrder_NotThePhysicalBehaviour()
    {
        var u = Unit(TkbEntityTypes.Unit_InfantryPlatoon);
        var choices = u.Svc.GetAvailableBehaviorChoices(u.Net);
        string Line(bool stochastic) => ((TaskInfo)TaskPicker.Entries(u.Dis, choices, ParamsDtoRegistry.Default, developer: false, stochastic: stochastic)
            .Single(e => e.Id == "order:Hold").Tag!).Subtitle;

        Assert.Contains("PlatoonHold", Line(false));
        Assert.Equal(TaskPicker.OrdersFolder + " · Hold", Line(true));
    }

    private static Dictionary<string, List<string>> Folders(IEnumerable<PickerEntry> entries, bool hidden)
    {
        var d = new Dictionary<string, List<string>>();
        foreach (var e in entries)
        {
            var info = (TaskInfo)e.Tag!;
            if (info.Hidden != hidden || string.IsNullOrEmpty(e.Category)) continue;
            string root = e.Category!.Split('/')[0];
            (d.TryGetValue(root, out var l) ? l : d[root] = new List<string>()).Add(e.Name);
        }
        return d;
    }

    // ── the model ───────────────────────────────────────────────────────────────────────────

    [Fact]
    public void H5_ARifleman_IsOffered44Tasks_InTheFixedFolders_TheOrdersInTheFixedOrder_44AreBehindTheTick()
    {
        var entries = EntriesOf(TkbEntityTypes.Infantry_Rifleman);
        var shown = Folders(entries, hidden: false);
        Assert.Equal(new[] { TaskPicker.OrdersFolder, "Movement", "Combat", "Weapons and vehicles", "Casualties and engineering", "Crowd and surrender", "Reactions" },
            TaskPicker.FolderOrder.Where(shown.ContainsKey).ToArray());                                        // the fixed order, "My behaviours" absent (no authored asset)
        Assert.Equal("4,7,17,9,7,1,6", string.Join(",", TaskPicker.FolderOrder.Where(shown.ContainsKey).Select(f => shown[f].Count)));   // ⭐ CE-6555 (2026-12-16): +air defence / drone / seat fire / track target (Combat), +Parked bomb, Recon minefield, +Comply at checkpoint, +Back out, Mine strike — the library grew since the 44 · ⭐ CE-6558 (2026-12-17): −Push through (vehicles), −Radar SAM, −2 more Combat, −Parked bomb, −Baton charge / Hold the line (security forces), −Comply at checkpoint (civilians)
        Assert.Equal(51, shown.Values.Sum(l => l.Count));   /* CE-3759 / CE-3761: + stand up, sit down, passenger under fire */                                                   // ⭐ CE-6558: 47 real tasks (was 53) (+ the Wait leaf)
        Assert.All(shown.Keys, f => Assert.Contains(f, TaskPicker.FolderOrder));                              // ⭐ CE-6555 ② — every curated group is one of the fixed folders (R-4184 Q-P4): no Civilian / Insurgent / Engineers root
        Assert.DoesNotContain(entries, e => e.Id is "beh:RamTarget" or "beh:StopAtSignal");                 // ⭐ CE-6555 ① — the vehicle drills fit vehicles, never a man on foot
        Assert.Equal(new[] { "Move", "Hold", "Attack", "Observe and fire" }, shown[TaskPicker.OrdersFolder]); // the class's generic orders, fixed order, named without the class
        Assert.Contains("Fight from cover", shown["Combat"]);
        Assert.Contains("Move to location", shown["Movement"]);
        Assert.DoesNotContain(entries, e => e.Id is "beh:OperatorControl" or "beh:InertSop");                  // never offered: not tasks
        Assert.DoesNotContain(entries, e => e.Id is "beh:PersonMove");                                         // the order is in the Orders folder once, not twice
        int hidden = entries.Count(e => ((TaskInfo)e.Tag!).Hidden);
        Assert.Equal(44, hidden);                                                                              // Tests/* 27 · Samples* 10 · Demos/* 7
        Assert.Equal(51 + 1 + 44, entries.Count);                                                              // + Wait
    }

    /// <summary>
    /// ⭐ <c>CE-6548</c> — NO unit of the catalogue gets an extra root folder: every offered task's folder is one of <see cref="TaskPicker.FolderOrder"/> (R-4184 Q-P4). The groups that
    /// once rooted their own (Civilian, Engineers, Insurgent) were re-filed by CE-6555; this walks EVERY built-in type, not only the rifleman. ⚠ <c>Animals</c> / <c>Devices</c> /
    /// <c>Objectives</c> stay by design (DESIGN_Mission_Plan_Editor §5.13, CE-6555): an animal or an objective marker is offered only its own brain.
    /// 🔴 Red-proof: any curated behaviour's <c>Group</c> set to <c>Library/Civilian</c> ⇒ red.
    /// </summary>
    [Fact]
    public void CE6548_NoUnitOfTheCatalogue_GetsAnExtraRootFolder()
    {
        var strays = new SortedSet<string>(StringComparer.Ordinal);
        int units = 0;
        foreach (var t in _tkb.GetAll().ToList())
        {
            foreach (var e in EntriesOf((long)t.TkbType))
            {
                var info = (TaskInfo)e.Tag!;
                if (info.Hidden || string.IsNullOrEmpty(e.Category)) continue;
                string root = e.Category!.Split('/')[0];
                if (!TaskPicker.FolderOrder.Contains(root) && root is not ("Animals" or "Devices" or "Objectives")) strays.Add($"{root} ({e.Id})");
            }
            units++;
        }
        Assert.True(units > 50, $"walked {units} types");
        Assert.True(strays.Count == 0, string.Join(" | ", strays));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-6558</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D5) — developer mode OFF: the tests, samples and demos are not listed at all and the
    /// picker has no <i>Show tests and demos</i> tick; ON: the same tasks plus the tests behind the tick. 🔒 User, 2026-12-17: <i>"hide demos behind a
    /// developer-mode switch"</i>. 🔴 Red-proof: drop the <c>!dev</c> skip in <c>TaskPicker.Entries</c> ⇒ hidden entries listed with the mode off.
    /// </summary>
    [Fact]
    public void CE6558_DeveloperModeOff_ListsNoTestOrDemo_AndHasNoTick_OnAddsThemBehindTheTick()
    {
        var u = Unit(TkbEntityTypes.Infantry_Rifleman);
        var choices = u.Svc.GetAvailableBehaviorChoices(u.Net);
        var off = TaskPicker.Entries(u.Dis, choices, ParamsDtoRegistry.Default, developer: false);
        var on = TaskPicker.Entries(u.Dis, choices, ParamsDtoRegistry.Default, developer: true);
        Assert.DoesNotContain(off, e => ((TaskInfo)e.Tag!).Hidden);
        Assert.Contains(on, e => ((TaskInfo)e.Tag!).Hidden);
        Assert.Equal(on.Count(e => !((TaskInfo)e.Tag!).Hidden), off.Count);                                       // the real tasks are the same either way
        Assert.Null(TaskPicker.Request("Rifleman", u.Dis, choices, ParamsDtoRegistry.Default, developer: false).HideToggle);
        Assert.NotNull(TaskPicker.Request("Rifleman", u.Dis, choices, ParamsDtoRegistry.Default, developer: true).HideToggle);
    }

    [Fact]
    public void H5_ATank_GetsItsOwnOrdersAndVehicleTasks_NotTheInfantryDrills()
    {
        var shown = Folders(EntriesOf(TkbEntityTypes.Tank_M1Abrams), hidden: false);
        Assert.Equal(new[] { "Move", "Hold", "Attack" }, shown[TaskPicker.OrdersFolder].Take(3).ToArray());
        var all = shown.Values.SelectMany(l => l).ToList();
        Assert.Contains("Vehicle fight from cover", all);
        Assert.DoesNotContain("Squad march", all);
    }

    /// <summary>⭐ CE-4972 (LC-46) — a squad's own orders hold <i>Defend</i> (OrderMenu resolves through the routing table, R-8300), and the picker
    /// offers a squad no platoon / company play (BehaviorFit ②a). 🔴 Red-proof (compile): <c>PhysicalOwnersOf</c> returning empty ⇒ Company defend offered ⇒ red.</summary>
    [Fact]
    public void CE4972_ASquadsOwnOrders_HoldDefend_AndNoOtherEchelonsPlayIsOffered()
    {
        var entries = EntriesOf(TkbEntityTypes.Unit_InfantrySquad);
        var shown = Folders(entries, hidden: false);
        Assert.Contains("Defend", shown[TaskPicker.OrdersFolder]);
        var all = shown.Values.SelectMany(l => l).ToList();
        Assert.DoesNotContain("Company defend", all);
        Assert.DoesNotContain("Platoon defend", all);
        Assert.DoesNotContain(entries, e => e.Id is "beh:CompanyDefend" or "beh:PlatoonDefend" or "beh:CompanyAttack" or "beh:PlatoonAttack");
    }

    [Fact]
    public void H5_NamesAreWords_TheCodeNameIsInThePreview()
    {
        Assert.Equal("Move to location", TaskNames.Words("MoveToLocation"));
        Assert.Equal("Fight from cover", TaskNames.Words("FightFromCover"));
        Assert.Equal("Observe and fire", TaskNames.OrderWords("ObserveFire"));
        Assert.Equal("Move", TaskNames.OrderWords("Move"));
        var move = EntriesOf(TkbEntityTypes.Infantry_Rifleman).Single(e => e.Id == "order:Move");
        var info = (TaskInfo)move.Tag!;
        Assert.Equal("Move", info.Title);
        Assert.Contains("PersonMove", info.Subtitle);                                                          // the code name, in the preview's grey line
        Assert.True(info.Description.Length > 0);
        var fight = (TaskInfo)EntriesOf(TkbEntityTypes.Infantry_Rifleman).Single(e => e.Id == "beh:FightFromCover").Tag!;
        Assert.Contains("Combat", fight.Subtitle); Assert.Contains("FightFromCover", fight.Subtitle);
        Assert.Contains("cover", fight.Description);
    }

    // ── the picker on a real frame ──────────────────────────────────────────────────────────

    private sealed class NoIcons : IIconProvider { public bool TryGet(string key, out IconHandle handle) { handle = default; return false; } }

    [SkippableFact]
    public void H5_TheOpenPicker_ShowsTheFoldersInOrder_TheTickRevealsTheTests_RecentIsFirst_AndAnIdleFrameAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var u = Unit(TkbEntityTypes.Infantry_Rifleman);
        var registry = new PickerRegistry();
        registry.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme());
        var request = TaskPicker.Request("Rifleman 1 (Infantry)", u.Dis, u.Svc.GetAvailableBehaviorChoices(u.Net), ParamsDtoRegistry.Default, developer: true);
        TaskPick? picked = null;
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        registry.OpenPicker(request, r => picked = TaskPicker.PickOf(r));
        for (int i = 0; i < 6; i++) frame.Step(registry.DrawFrame);

        var rows = registry.TreeRows();
        var roots = rows.Where(r => r.IsFolder && r.Depth == 0).Select(r => r.Label).ToArray();
        Assert.Equal(new[] { TaskPicker.OrdersFolder, "Movement", "Combat", "Weapons and vehicles", "Casualties and engineering", "Crowd and surrender", "Reactions" }, roots);
        Assert.Equal("Wait", rows[^1].Label);                                                                  // the plan's pause: a root leaf after the folders
        Assert.Equal(Offered, registry.ListedCount);                                                           // 50 tasks + Wait (2026-12-25; 48 on 2026-12-17, CE-6558; was 53); the tests are hidden

        for (int i = 0; i < 3; i++) frame.Step(registry.DrawFrame);
        Assert.Contains("Move to location", registry.TreeRows().Select(r => r.Label));                           // Orders and Movement start open, the rest closed
        Assert.DoesNotContain("Fight from cover", registry.TreeRows().Select(r => r.Label));
        registry.ExpandFolder("Combat");
        for (int i = 0; i < 3; i++) frame.Step(registry.DrawFrame);
        var labels = registry.TreeRows().Select(r => r.Label).ToList();
        int o = labels.IndexOf(TaskPicker.OrdersFolder);
        Assert.Equal(new[] { "Move", "Hold", "Attack", "Observe and fire" }, labels.Skip(o + 1).Take(4).ToArray());

        registry.ShowHidden = true;                                                                            // the tick
        Assert.Equal(Offered + 44, registry.ListedCount);
        registry.ShowHidden = false;
        Assert.Equal(Offered, registry.ListedCount);

        // 0 B: a drawn idle frame (the tree is built once per list, so the frames after a refilter are the warm-up)
        Action drawPicker = registry.DrawFrame;   // one delegate: a method group converted per call allocates
        for (int i = 0; i < 3; i++) frame.Step(drawPicker);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 5; i++) frame.Step(drawPicker);
        long drawn = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(0, drawn);

        Assert.True(registry.SelectEntry("beh:FightFromCover"));                                               // the preview pane of the chosen task (mockup)
        for (int i = 0; i < 3; i++) frame.Step(drawPicker);
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : "";
        if (dir != "") { System.IO.Directory.CreateDirectory(dir); frame.Screenshot(System.IO.Path.Combine(dir, "task-picker.png")); }

        // recent first: a pick is remembered, and listed before any folder when the picker opens again
        Assert.True(registry.ConfirmEntry("beh:FightFromCover", "add"));
        Assert.Equal(new TaskPick(TaskPickKind.Behaviour, "FightFromCover"), picked);
        registry.OpenPicker(request, _ => { });
        for (int i = 0; i < 3; i++) frame.Step(registry.DrawFrame);
        Assert.Equal("beh:FightFromCover", registry.RecentSection()[0].Id);
    }

    // ── + Add task on the Orders tab ───────────────────────────────────────────────────────

    [SkippableFact]
    public void H5_AddTaskOnTheOrdersTab_OpensThePicker_AndThePickJoinsThePlan()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var u = Unit(TkbEntityTypes.Infantry_Rifleman);
        var registry = new PickerRegistry();
        registry.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme());
        var tab = new OrdersTab(() => u.Svc, () => _repo, pickers: () => registry);
        var ctx = new DetailsContext(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { u.Entity }, null, "Scenario", VariableRunState.Planning);
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        int probe = 0; bool lastOpen = false;
        void Draw() => frame.Step(() =>
        {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.SetNextWindowSize(new Vector2(620, 480), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.Begin("Orders");
            tab.Draw(ctx, "t");
            lastOpen = NodeEditor.Core.Widgets.ListBlock.IsOpen("tasks", probe);
            ImGuiNET.ImGui.End();
            registry.DrawFrame();
        });
        Draw(); Draw();
        var draft = tab.Draft!;
        int before = draft.Tasks.Count;
        probe = before;
        tab.ApplyTaskOp(draft, new NodeEditor.Core.Widgets.ListOp(NodeEditor.Core.Widgets.ListOpKind.Add));       // the list's [+ Add task]
        Draw();
        Assert.NotEmpty(registry.TreeRows());                                                                       // the picker is open, the plain popup is not used
        Assert.True(registry.ConfirmEntry("order:Attack", "add"));
        Draw(); Draw();
        Assert.Equal(before + 1, tab.Draft!.Tasks.Count);
        Assert.Equal("Order.Attack", tab.Draft.Tasks[^1].BehaviorId);
        Assert.True(tab.Dirty);
        Assert.True(lastOpen, "the task just added is open (CE-6592)");
    }

    // ── the Brain tab's Assign = the Orders tab's list (CE-4954, LC-26) ────────────────────

    /// <summary>⭐ CE-4954 (LC-26) — a rifleman's Brain-tab <i>What he does ▸ Choose…</i> and the Orders tab's <i>+ Add task</i> open the SAME picker model: row for row the same folders and tasks
    /// (one <c>TaskPicker.OpenFor</c>). 🔴 Red-proof (compiles): the Brain tab's <c>ChooseTask</c> returning false ⇒ no picker ⇒ red.</summary>
    [SkippableFact]
    public void CE4954_TheBrainTabsTaskPicker_ListsWhatTheOrdersTabLists()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var u = Unit(TkbEntityTypes.Infantry_Rifleman);
        PickerRegistry NewRegistry() { var r = new PickerRegistry(); r.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme()); return r; }
        var ordersReg = NewRegistry(); var brainReg = NewRegistry();
        var tab = new OrdersTab(() => u.Svc, () => _repo, pickers: () => ordersReg);
        var ctx = new DetailsContext(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { u.Entity }, null, "Scenario", VariableRunState.Planning);
        var brain = Assert.IsType<Hrot.Editor.Scenario.EntityAiDetailsView>(Hrot.Editor.Scenario.EntityAiDetailsViewDescriptor.For(
            () => _repo, () => _registry, () => null, missions: () => u.Svc, pickers: () => brainReg).Create());
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Draw() => frame.Step(() =>
        {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.SetNextWindowSize(new Vector2(620, 480), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.Begin("Orders");
            tab.Draw(ctx, "t");
            ImGuiNET.ImGui.End();
            ordersReg.DrawFrame(); brainReg.DrawFrame();
        });
        Draw(); Draw();
        tab.ApplyTaskOp(tab.Draft!, new NodeEditor.Core.Widgets.ListOp(NodeEditor.Core.Widgets.ListOpKind.Add));
        Assert.True(brain.ChooseTask(u.Entity));
        Draw(); Draw();
        var fromOrders = ordersReg.TreeRows(); var fromBrain = brainReg.TreeRows();
        Assert.NotEmpty(fromOrders);
        Assert.Equal(fromOrders.Count, fromBrain.Count);
        // ⭐ the same rows — folder, label, depth; ⛔ not the screen rectangle (each picker's window sits where it opened)
        for (int i = 0; i < fromOrders.Count; i++)
            Assert.Equal((fromOrders[i].IsFolder, fromOrders[i].Label, fromOrders[i].Depth), (fromBrain[i].IsFolder, fromBrain[i].Label, fromBrain[i].Depth));
    }

    /// <summary>⭐ CE-6645 — a task picked in the Brain tab's <i>What he does ▸ Choose…</i> lands on the unit it was opened FOR: confirmed after the author selected another
    /// unit, it is dropped (the T33 walk found the A-10's row holding a task picked for a truck). The same unit still gets its pick (positive control).
    /// 🔴 Red-proof (compiles): the drop line removed ⇒ the second unit's draft holds the first unit's task ⇒ red.</summary>
    [SkippableFact]
    public void CE6645_ATaskPickedForOneUnit_NeverLandsOnTheNextUnitsDraft()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var a = Unit(TkbEntityTypes.Infantry_Rifleman); var b = Unit(TkbEntityTypes.Infantry_Rifleman);
        _repo.RegisterComponent<BehaviorState>();
        _repo.AddComponent(a.Entity, new BehaviorState()); _repo.AddComponent(b.Entity, new BehaviorState());   // a brain (the view draws Assign only for one)
        var reg = new PickerRegistry(); reg.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme());
        var brain = Assert.IsType<Hrot.Editor.Scenario.EntityAiDetailsView>(Hrot.Editor.Scenario.EntityAiDetailsViewDescriptor.For(
            () => _repo, () => _registry, () => null, missions: () => a.Svc, pickers: () => reg).Create());
        DetailsContext Ctx(Entity e) => new(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { e }, null, "Scenario", VariableRunState.Planning);
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        var shown = a.Entity;
        void Draw() => frame.Step(() =>
        {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.SetNextWindowSize(new Vector2(620, 480), ImGuiNET.ImGuiCond.Always);
            ImGuiNET.ImGui.Begin("Brain");
            brain.Draw(Ctx(shown), "b");
            ImGuiNET.ImGui.End();
            reg.DrawFrame();
        });
        string PickFirst()
        {
            Draw(); Draw();
            Assert.True(reg.ConfirmEntry("beh:MoveToLocation", "add"));   // a standing task (an order resolves per type; Wait is a plan step)
            return "MoveToLocation";
        }

        // positive control: picked for A while A is shown ⇒ A's draft holds it
        Draw();
        Assert.True(brain.ChooseTask(a.Entity));
        PickFirst();
        Draw(); Draw();
        Assert.Equal("MoveToLocation", brain.TaskDraft);

        // the defect: opened for A, the author selects B, then confirms ⇒ B's draft stays empty
        shown = b.Entity; Draw();
        Assert.Equal("", brain.TaskDraft);
        Assert.True(brain.ChooseTask(a.Entity));
        PickFirst();
        Draw(); Draw();
        Assert.Equal("", brain.TaskDraft);
    }

    /// <summary>⭐ CE-18043 (tutorial T37) — the Brain tab publishes its three rules-of-engagement drop-downs by the label a person reads, each with a real rectangle, one below the other; a selection of no unit
    /// publishes none (nothing stale). 🔴 Red-proof (compiles): <c>RecordRoe</c> returning at once ⇒ no rectangles ⇒ red.</summary>
    [SkippableFact]
    public void CE18043_TheBrainTab_PublishesWhereItsRulesOfEngagementAre()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var u = Unit(TkbEntityTypes.Infantry_Rifleman);
        _repo.RegisterComponent<BehaviorState>(); _repo.AddComponent(u.Entity, new BehaviorState());   // a unit with a brain
        var embeds = new DetailsViewRegistry();
        embeds.Add(Hrot.Editor.Scenario.EntityAiDetailsViewDescriptor.For(() => _repo, () => _registry, () => null));
        var brain = new EntityBrainView(() => _repo, _ => null, embeds: () => embeds);
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        Vector2 mouse = new(-1, -1); bool? button = null;
        List<Hrot.Editor.AiShared.Windows.DetailsFieldRect> Shown(params Entity[] sel)
        {
            var ctx = new DetailsContext(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), sel, null, "Scenario", VariableRunState.Planning);
            for (int i = 0; i < 2; i++)
                frame.Step(() =>
                {
                    ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                    ImGuiNET.ImGui.SetNextWindowSize(new Vector2(620, 600), ImGuiNET.ImGuiCond.Always);
                    var io = ImGuiNET.ImGui.GetIO(); io.AddMousePosEvent(mouse.X, mouse.Y); if (button is { } on) { io.AddMouseButtonEvent(0, on); button = null; }
                    ImGuiNET.ImGui.Begin("Brain"); brain.Draw(ctx, "t"); ImGuiNET.ImGui.End();
                });
            var into = new List<Hrot.Editor.AiShared.Windows.DetailsFieldRect>(); brain.AddFieldRects(into); return into;
        }
        var heading = Assert.Single(Shown(u.Entity));                                                    // folded, as an author finds it: its heading only
        Assert.StartsWith("section: ", heading.Label);
        mouse = new((heading.X + heading.X2) / 2, (heading.Y + heading.Y2) / 2); Shown(u.Entity);
        button = true; Shown(u.Entity); button = false; Shown(u.Entity);
        var r = Shown(u.Entity).Where(x => x.Label != heading.Label).ToList();
        Assert.Equal(new[] { "Fire", "Reactions", "Force", "Incendiary" }, r.Select(x => x.Label));   // ⭐ the flame weapons' permission row
        Assert.All(r, x => Assert.True(x.X2 > x.X && x.Y2 > x.Y));
        Assert.True(r[0].Y2 <= r[1].Y && r[1].Y2 <= r[2].Y && r[2].Y2 <= r[3].Y);
        Assert.Empty(Shown());
    }

    /// <summary>⭐ CE-18033 (tutorial) — a picker in a LIST layout publishes where each drawn row is, as the grid does for its tiles: the entity chooser listed 519 units and none could be reached.
    /// 🔴 Red-proof (compiles): <c>PickerItemListHelper.DrawRow</c> not adding to <c>TileRects</c> ⇒ empty rectangles ⇒ red.</summary>
    [SkippableFact]
    public void CE18033_AListPicker_PublishesWhereEachRowIs()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var reg = new PickerRegistry(); reg.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme());
        reg.OpenPicker(new PickerRequest { ContextKey = "ce18033", Title = "Choose an entity", Layout = PickerLayout.Standard,
            ItemsProvider = () => new[] { "Alpha", "Bravo", "Charlie" }.Select(n => new PickerEntry(n, n, null, null, null, null, n)).ToArray() }, _ => { });
        using var frame = UiFrameHarness.Begin(1240, 640);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        for (int i = 0; i < 3; i++) frame.Step(() => reg.DrawFrame());
        var rows = reg.ListedEntries();
        Assert.Equal(new[] { "Alpha", "Bravo", "Charlie" }, rows.Select(r => r.Name));
        Assert.All(rows, r => Assert.True(r.Rect.Z > r.Rect.X && r.Rect.W > r.Rect.Y, $"{r}"));
        Assert.True(rows[0].Rect.W <= rows[1].Rect.Y + 1f && rows[1].Rect.W <= rows[2].Rect.Y + 1f, "one row under the other");
    }
}

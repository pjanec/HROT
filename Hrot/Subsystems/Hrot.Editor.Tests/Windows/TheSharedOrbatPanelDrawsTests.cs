using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Adapters;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.Models;
using Hrot.UI.Common.Panels;
using Moq;
using Raylib_cs;
using Xunit;
using ImGui = ImGuiNET.ImGui;

namespace Hrot.Editor.Tests.Windows;

/// <summary>
/// ⭐ CE-4213 (docs/DESIGN_Entity_Hierarchy_Views.md §4, §5) — the REAL <see cref="SharedOrbatPanel"/> drawn in a REAL ImGui frame (the <c>UiFrameRail</c> harness, under <c>xvfb-run -a</c>; skipped without a display — ⛔ a skip is not a gate row)
/// over a small world holding all three relations: <b>Command</b> (two units under a commander), <b>Structure</b> (a vehicle with a sensor part and an embarked passenger) and <b>Scenario</b> (a macro instance with two members, plus the
/// Saved / Transient groups). It asserts on what the panel EMITTED while drawing (<see cref="SharedOrbatPanel.DrawnRows"/>: each row as the draw loop wrote it, with its depth, group-ness and arrow), on pixels (the frame is not empty, and the
/// views differ), and on a CLICK: a mouse press on the Structure radio button changes the view. Screenshots: <c>HROT_FRAME_SCREENSHOTS</c> (else the temp folder) — look at them; ⛔ never committed.
/// 🔴 Red-proof (compiles): <c>DrawContent</c> handing the provider <c>EntityTreeRelation.Command</c> instead of <c>Relation</c> ⇒ the click rail (and the Structure / Scenario row rails) go red.
/// </summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class TheSharedOrbatPanelDrawsTests : IDisposable
{
    private readonly EntityRepository _world = new();
    private readonly Mock<ISpawnController> _spawn = new();
    private readonly Entity _leader, _tank, _sensor, _passenger, _instance;

    public TheSharedOrbatPanelDrawsTests()
    {
        _world.RegisterComponent<EntityInfo>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        _world.RegisterComponent<PartMetadata>();
        _world.RegisterComponent<IsEmbarkedTag>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
        _world.RegisterComponent<Fdp.Toolkit.Combat.Components.TurretPose>();
        _world.RegisterComponent<Fdp.Toolkit.Perception.Components.SensorTag>();
        _world.RegisterComponent<NetworkIdentity>();
        _world.RegisterComponent<Fdp.Toolkit.Scenario.MacroOrigin>();
        _world.RegisterComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>();
        _world.RegisterComponent<Fdp.Toolkit.Scenario.ScenarioIgnoreTag>();
        _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        _world.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroInstance>();
        _world.CreateEntity();   // index 0 is no entity

        // Command: a commander and two units under him
        _leader = Named("Platoon leader");
        _world.AddComponent(_leader, new Fdp.Core.CommandHierarchy.UnitRoster());   // ⭐ U-4 — a unit that takes subordinates (its row's icon is the unit's)
        foreach (var n in new[] { "Rifleman A", "Rifleman B" })
        {
            var u = Named(n);
            _world.AddComponent(u, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = _leader });
        }
        // Structure: a tank with a sensor part and an embarked passenger
        _tank = Named("Tank");
        _sensor = _world.CreateEntity();
        _world.AddComponent(_sensor, new PartMetadata { ParentEntity = _tank, InstanceId = 3 });
        _world.AddComponent(_sensor, new Fdp.Toolkit.Perception.Components.SensorTag { Kind = Fdp.Toolkit.Perception.Components.SensorModality.Radar });
        _passenger = Named("Passenger");
        _world.AddComponent(_passenger, new IsEmbarkedTag { VehicleEntity = _tank });
        // Scenario: a macro instance with two members; a hand-placed (saved) unit; a live (transient) one
        _instance = Named("Fire team A");
        _world.AddComponent(_instance, new NetworkIdentity(50));
        _world.AddComponent(_instance, new Fdp.Toolkit.Scenario.MacroExpansionStatus { State = Fdp.Toolkit.Scenario.MacroExpansionState.Done });
        _world.SetManagedComponent(_instance, new Fdp.Toolkit.Scenario.MacroInstance { Macro = "test/fire-team" });
        foreach (var n in new[] { "Blue 1", "Blue 2" })
        {
            var m = Named(n);
            _world.AddComponent(m, new Fdp.Toolkit.Scenario.MacroOrigin { Instance = new Fdp.Toolkit.Replication.EntityRef(50), Local = Guid.NewGuid() });
            _world.AddComponent(m, new Fdp.Toolkit.Scenario.ScenarioIgnoreTag());
        }
        var live = Named("Live addition");
        _world.AddComponent(live, new Fdp.Toolkit.Scenario.ScenarioIgnoreTag());
    }

    public void Dispose() => _world.Dispose();

    private Entity Named(string name)
    {
        var e = _world.CreateEntity();
        _world.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        return e;
    }

    private static string Shot(string name)
    {
        var dir = Environment.GetEnvironmentVariable("HROT_FRAME_SCREENSHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");
        return Path.Combine(dir, name);
    }

    /// <summary>The pixels of a screenshot that are not the dark-grey clear colour (what the panel drew).</summary>
    private static int Drawn(string path)
    {
        var image = Raylib.LoadImage(path);
        try
        {
            int n = 0;
            for (int y = 0; y < image.Height; y += 1)
                for (int x = 0; x < image.Width; x += 1)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    if (Math.Abs(c.R - 80) > 12 || Math.Abs(c.G - 80) > 12 || Math.Abs(c.B - 80) > 12) n++;
                }
            return n;
        }
        finally { Raylib.UnloadImage(image); }
    }

    private static int Differing(string a, string b)
    {
        var ia = Raylib.LoadImage(a); var ib = Raylib.LoadImage(b);
        try
        {
            int n = 0;
            for (int y = 0; y < Math.Min(ia.Height, ib.Height); y++)
                for (int x = 0; x < Math.Min(ia.Width, ib.Width); x++)
                {
                    var p = Raylib.GetImageColor(ia, x, y); var q = Raylib.GetImageColor(ib, x, y);
                    if (p.R != q.R || p.G != q.G || p.B != q.B) n++;
                }
            return n;
        }
        finally { Raylib.UnloadImage(ia); Raylib.UnloadImage(ib); }
    }

    private static void Pos(ImGuiNET.ImGuiIOPtr io, float x, float y) { io.AddMousePosEvent(x, y); Raylib.SetMousePosition((int)Math.Round(x), (int)Math.Round(y)); }

    [SkippableFact]
    public void TheThreeRelations_AreDrawnByTheRealPanel_AndTheSwitchChangesTheView()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var adapter = new ScenarioOrbatAdapter(_world, _world.Bus, _spawn.Object);
        var panel = new SharedOrbatPanel();
        var picked = new List<Entity>();
        adapter.PickOffer = e => { picked.Add(e); return true; };   // a click on a row is "select this entity" — the ONE route the map and the inspector share (CE-1346's pick offer takes it first)
        foreach (var id in new[] { _leader.Index, _tank.Index, _instance.Index, ScenarioOrbatAdapter.GroupSavedId, ScenarioOrbatAdapter.GroupTransientId }) panel.Expand(id);

        using var frame = UiFrameHarness.Begin(640, 420);
        void Step(Action<ImGuiNET.ImGuiIOPtr>? inject, int times = 1)
        {
            for (int i = 0; i < times; i++)
                frame.Step(() =>
                {
                    inject?.Invoke(ImGui.GetIO());
                    ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                    ImGui.SetNextWindowSize(new Vector2(420, 380), ImGuiNET.ImGuiCond.Always);
                    ImGui.Begin("ORBAT");
                    panel.DrawContent(adapter, adapter);
                    ImGui.End();
                });
        }
        void ClickRow(string text)
        {
            var r = panel.DrawnRows.Single(x => x.Text == text);
            var c = (r.Min + r.Max) / 2f + new Vector2(20f, 0f);   // clear of the arrow button, on the row's text
            Step(io => Pos(io, c.X, c.Y), 2);
            Step(io => { Pos(io, c.X, c.Y); io.AddMouseButtonEvent(0, true); });
            Step(io => Pos(io, c.X, c.Y));
            Step(io => { Pos(io, c.X, c.Y); io.AddMouseButtonEvent(0, false); });
            Step(null, 2);
        }

        // ── Command: two units under a commander; the tank's parts and passenger are NOT in the chain of command
        Step(null, 4);
        var command = panel.DrawnRows.ToList();
        Assert.Equal(EntityTreeRelation.Command, panel.Relation);
        Assert.Equal(new[] { "Platoon leader", "Rifleman A", "Rifleman B" }, command.Where(r => r.Text.StartsWith("Platoon") || r.Text.StartsWith("Rifleman")).Select(r => r.Text));
        Assert.Equal(new[] { 0, 1, 1 }, command.Where(r => r.Text.StartsWith("Platoon") || r.Text.StartsWith("Rifleman")).Select(r => r.Depth));
        Assert.Equal(true, command.Single(r => r.Text == "Platoon leader").ArrowExpanded);            // the commander carries an open arrow
        Assert.DoesNotContain(command, r => r.Text.Contains("sensor"));
        Assert.All(command, r => Assert.False(r.IsGroup));
        Assert.Equal(new[] { "Command", "Structure", "Scenario" }, panel.RelationSwitch.Select(s => s.Label));
        // ⭐ CE-4256 — ONE line: three icon buttons (not radios, no "Filter" label), then the filter field filling the rest
        var icons = panel.RelationSwitch;
        Assert.All(icons, i => Assert.True(Math.Abs(i.Min.Y - icons[0].Min.Y) < 1f, "the icons share one line"));
        Assert.True(icons[0].Max.X < icons[1].Min.X && icons[1].Max.X < icons[2].Min.X, "side by side");
        var filter = panel.DrawnFilter;
        Assert.True(Math.Abs(filter.Min.Y - icons[0].Min.Y) < 4f, "the filter field is on the icons' line");
        Assert.True(filter.Min.X >= icons[2].Max.X, "after the third icon");
        Assert.True(filter.Max.X - filter.Min.X > 200f, $"and fills the rest of the line ({filter.Max.X - filter.Min.X:0} px)");
        ClickRow("Rifleman A");
        Assert.Equal("Rifleman A", _world.GetComponentRO<EntityInfo>(Assert.Single(picked)).Name.ToString());   // a click selects that unit
        frame.Screenshot(Shot("orbat-command.png"));
        string commandShot = Shot("orbat-command.png");
        Assert.True(Drawn(commandShot) > 3000, "the panel drew into the frame");

        // ── click the Structure radio button: the panel switches, and the rows change
        var structure = panel.RelationSwitch.Single(s => s.Label == "Structure");
        var at = (structure.Min + structure.Max) / 2f;
        Step(io => Pos(io, at.X, at.Y), 2);
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, true); });
        Step(io => Pos(io, at.X, at.Y));
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, false); });
        Step(null, 3);
        Assert.Equal(EntityTreeRelation.Structure, panel.Relation);                                    // the click did it
        var rows = panel.DrawnRows.ToList();
        Assert.Contains(rows, r => r.Text == "Tank" && r.Depth == 0 && r.ArrowExpanded == true);       // the vehicle, expanded
        Assert.Contains(rows, r => r.Text == "Tank · sensor Radar" && r.Depth == 1);                   // its sensor part
        Assert.Contains(rows, r => r.Text == "Passenger" && r.Depth == 1);                             // the embarked passenger rides under it
        Assert.DoesNotContain(rows, r => r.Text == "Rifleman A" && r.Depth == 1);                      // the command chain is not this relation
        picked.Clear();
        ClickRow("Tank · sensor Radar");
        Assert.Equal(_sensor, Assert.Single(picked));                                                  // the part row selects the PART entity, in this relation too
        frame.Screenshot(Shot("orbat-structure.png"));
        Assert.True(Differing(commandShot, Shot("orbat-structure.png")) > 200, "the two views are different pictures");

        // ── Scenario: the macro instance with its members, and the Saved / Transient groups
        var scenario = panel.RelationSwitch.Single(s => s.Label == "Scenario");
        at = (scenario.Min + scenario.Max) / 2f;
        Step(io => Pos(io, at.X, at.Y), 2);
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, true); });
        Step(io => Pos(io, at.X, at.Y));
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, false); });
        Step(null, 3);
        Assert.Equal(EntityTreeRelation.Scenario, panel.Relation);
        rows = panel.DrawnRows.ToList();
        Assert.Contains(rows, r => r.IsGroup && r.Text.StartsWith("Saved ("));                          // group labels, not entities
        Assert.Contains(rows, r => r.IsGroup && r.Text.StartsWith("Transient ("));
        Assert.Contains(rows, r => !r.IsGroup && r.Text == "Fire team A" && r.Depth == 1 && r.ArrowExpanded == true);
        Assert.Contains(rows, r => r.Text == "Blue 1" && r.Depth == 2);                                // the members hang under the instance
        Assert.Contains(rows, r => r.Text == "Blue 2" && r.Depth == 2);
        Assert.Contains(rows, r => r.Text == "Live addition" && r.Depth == 1);                         // a transient root
        Assert.DoesNotContain(rows, r => r.Text == "Tank · sensor Radar");
        picked.Clear();
        ClickRow("Blue 2");
        Assert.Equal("Blue 2", _world.GetComponentRO<EntityInfo>(Assert.Single(picked)).Name.ToString());   // a macro member selects the member
        picked.Clear();
        var group = panel.DrawnRows.Single(r => r.IsGroup && r.Text.StartsWith("Saved ("));
        var gc = (group.Min + group.Max) / 2f + new Vector2(20f, 0f);
        Step(io => Pos(io, gc.X, gc.Y), 2); Step(io => { Pos(io, gc.X, gc.Y); io.AddMouseButtonEvent(0, true); }); Step(io => Pos(io, gc.X, gc.Y)); Step(io => { Pos(io, gc.X, gc.Y); io.AddMouseButtonEvent(0, false); }); Step(null, 2);
        Assert.Empty(picked);                                                                          // a group label selects nothing: it is no entity
        frame.Screenshot(Shot("orbat-scenario.png"));
        Assert.True(Differing(Shot("orbat-structure.png"), Shot("orbat-scenario.png")) > 200);

        // ── CE-4256 — and back: the Command icon switches the view as the radio did
        var cmd = panel.RelationSwitch.Single(s => s.Label == "Command");
        at = (cmd.Min + cmd.Max) / 2f;
        Step(io => Pos(io, at.X, at.Y), 2);
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, true); });
        Step(io => Pos(io, at.X, at.Y));
        Step(io => { Pos(io, at.X, at.Y); io.AddMouseButtonEvent(0, false); });
        Step(null, 3);
        Assert.Equal(EntityTreeRelation.Command, panel.Relation);
        Assert.Contains(panel.DrawnRows, r => r.Text == "Rifleman A" && r.Depth == 1);
    }

    /// <summary>⭐ U-3 (docs/UX/DESIGN_Colour_Icons.md §3, I3) — the relation switch is three coloured glyph toggles through the ONE icon map: Command teal, Structure orange, Scenario violet; the ACTIVE one framed and at full
    /// strength on the neutral #34343E, the others on #1C1C22 at ~60 % in THEIR OWN colours (never the active one coloured and the rest grey). 🔴 Red-proof (compiles): the panel drawing its options through <c>ImGui.Button</c> again ⇒ no neutral background ⇒ red.
    /// Render (never in git): <c>HROT_FRAME_SCREENSHOTS</c> ⇒ <c>colour-icons-orbat.png</c>.</summary>
    [SkippableFact]
    public void U3_TheRelationSwitch_IsThreeColouredGlyphToggles_TheActiveOneFramedAtFullStrength()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var adapter = new ScenarioOrbatAdapter(_world, _world.Bus, _spawn.Object);
        var panel = new SharedOrbatPanel();
        using var frame = UiFrameHarness.Begin(640, 200);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        for (int i = 0; i < 5; i++)
            frame.Step(() =>
            {
                ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                ImGui.SetNextWindowSize(new Vector2(420, 180), ImGuiNET.ImGuiCond.Always);
                ImGui.Begin("ORBAT##u3");
                panel.DrawContent(adapter, adapter);
                ImGui.End();
            });
        string path = Shot("colour-icons-orbat.png");
        frame.Screenshot(path);
        var icons = panel.RelationSwitch;
        Assert.Equal(3, icons.Count);
        var image = Raylib.LoadImage(path);
        try
        {
            static bool Near(Color c, Vector4 v, int tol) => Math.Abs(c.R - v.X * 255f) <= tol && Math.Abs(c.G - v.Y * 255f) <= tol && Math.Abs(c.B - v.Z * 255f) <= tol;
            int Count(int i, Func<Color, bool> what)
            {
                int n = 0;
                for (int x = (int)icons[i].Min.X; x < (int)icons[i].Max.X; x++) for (int y = (int)icons[i].Min.Y; y < (int)icons[i].Max.Y; y++) if (what(Raylib.GetImageColor(image, x, y))) n++;
                return n;
            }
            // ⭐ CE-4333 — ONE icon-button chrome: the selected option is filled with the accent, the others are transparent (they show the window's own colour, read at their corner)
            var corner = Raylib.GetImageColor(image, (int)icons[1].Min.X + 2, (int)icons[1].Min.Y + 2);
            var neutral = new Vector4(corner.R / 255f, corner.G / 255f, corner.B / 255f, 1f);
            var teal = NodeEditor.Core.Widgets.Icons.Get("orbat/command").Color; var orange = NodeEditor.Core.Widgets.Icons.Get("orbat/structure").Color; var violet = NodeEditor.Core.Widgets.Icons.Get("orbat/scenario").Color;
            Assert.True(Count(0, c => c.B > c.R + 40 && Math.Abs(c.B - corner.B) > 20) > 80, "the active option (Command) sits on the accent fill");
            Assert.True(Count(1, c => Near(c, neutral, 5)) > 80 && Count(2, c => Near(c, neutral, 5)) > 80, "the others are transparent (the window's own colour)");
            Assert.True(Count(0, c => Near(c, teal, 24)) >= 8, "Command's glyph is teal at full strength");
            Assert.True(Count(1, c => Near(c, orange, 24)) == 0 && Count(2, c => Near(c, violet, 24)) == 0, "the unselected options are not at full strength...");
            Assert.True(Count(1, c => Near(c, Vector4.Lerp(neutral, orange, 0.6f), 24)) >= 8, "...Structure keeps its own orange at ~60 %");
            Assert.True(Count(2, c => Near(c, Vector4.Lerp(neutral, violet, 0.6f), 24)) >= 8, "...and Scenario its own violet");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>⭐ U-4 (docs/UX/DESIGN_UI_Conventions.md §2 + §6 C2, mockup §①) — the ORBAT rows are the shared <c>TreeRow</c>: ImGui's own arrow (the framed <c>ArrowButton</c> is gone), then the label; a LEAF keeps the arrow's slot so a
    /// unit and its commander's subordinates share one label x per depth, and the depth is the indent. Read off a real frame (real fonts). 🔴 Red-proof (compiles): the panel passing <c>hasChildren: false</c> for a node that has them ⇒ no arrow ⇒ red.
    /// Render (never in git): <c>HROT_FRAME_SCREENSHOTS</c> ⇒ <c>tree-rows-orbat.png</c>.</summary>
    [SkippableFact]
    public void U4_TheOrbatRows_AreTreeRows_ChevronThenLabel_ALeafKeepsTheSlot_DepthIsTheIndent()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var adapter = new ScenarioOrbatAdapter(_world, _world.Bus, _spawn.Object);
        var panel = new SharedOrbatPanel();
        panel.Expand(_leader.Index);
        using var frame = UiFrameHarness.Begin(640, 300);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        long bytes = -1;
        for (int i = 0; i < 8; i++)
            frame.Step(() =>
            {
                ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                ImGui.SetNextWindowSize(new Vector2(420, 260), ImGuiNET.ImGuiCond.Always);
                ImGui.Begin("ORBAT##u4");
                long before = GC.GetAllocatedBytesForCurrentThread();
                panel.DrawContent(adapter, adapter);
                bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                ImGui.End();
            });
        string path = Shot("tree-rows-orbat.png");
        frame.Screenshot(path);
        Console.WriteLine($"U4 orbat steady-frame bytes: {bytes}");
        var image = Raylib.LoadImage(path);
        try
        {
            var leader = panel.DrawnRows.Single(r => r.Text == "Platoon leader");
            var riflemanA = panel.DrawnRows.Single(r => r.Text == "Rifleman A");
            var riflemanB = panel.DrawnRows.Single(r => r.Text == "Rifleman B");
            float slot = ImGui.GetTreeNodeToLabelSpacing(), indent = ImGui.GetStyle().IndentSpacing;

            (int ChevronMax, int LabelMin) Read(SharedOrbatPanel.DrawnRow r)
            {
                var bg = Raylib.GetImageColor(image, (int)r.Max.X - 6, (int)((r.Min.Y + r.Max.Y) / 2));
                int chevron = -1, label = -1;
                for (int x = (int)r.Min.X; x < (int)r.Min.X + 260; x++)
                {
                    bool ink = false;
                    for (int y = (int)r.Min.Y; y < (int)r.Max.Y && !ink; y++)
                    {
                        var c = Raylib.GetImageColor(image, x, y);
                        ink = Math.Abs(c.R - bg.R) + Math.Abs(c.G - bg.G) + Math.Abs(c.B - bg.B) > 120;
                    }
                    if (!ink) continue;
                    if (x < r.Min.X + slot - 1) chevron = x; else if (label < 0) label = x;
                }
                return (chevron, label);
            }
            var l = Read(leader); var a = Read(riflemanA); var b = Read(riflemanB);
            Assert.True(l.ChevronMax >= 0 && l.ChevronMax < l.LabelMin, $"a commander has ImGui's own arrow ({l.ChevronMax}) left of its label ({l.LabelMin})");
            Assert.True(a.ChevronMax < 0 && b.ChevronMax < 0, "a unit with no subordinates draws no arrow...");
            Assert.True(Math.Abs(a.LabelMin - b.LabelMin) <= 1, "...its siblings share one label x");
            Assert.True(Math.Abs((a.LabelMin - l.LabelMin) - indent) <= 1.5f, $"...and depth is the indent: {a.LabelMin - l.LabelMin} == IndentSpacing {indent}");
            Assert.True(Math.Abs(l.LabelMin - (leader.Min.X + slot)) <= 4, "the label starts after the chevron's slot");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>⭐ CE-8611 (UI-13, agg-ui-visuals.svg ⑨) — a STOCHASTIC unit has no child entities, so its SLOTS are its rows: expanded, one read-only row per
    /// slot (<c>slot 2 · MG</c>) with the role's icon, a down man named so with the skull and the row dimmed; collapsed, none; the rows carry negative ids
    /// (no entity — selecting one selects nothing). A PHYSICAL unit lists no slot rows. 🔴 Red-proof (compiles): <c>SlotCountOf</c> answering 0 ⇒ no slot rows ⇒ red.</summary>
    [Fact]
    public void CE8611_AStochasticUnitsSlots_AreItsReadOnlyRows()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<EntityInfo>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
        w.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>(); w.RegisterComponent<Fdp.Toolkit.Aggregate.UnitSlotTable>(); w.RegisterComponent<NetworkIdentity>();
        w.CreateEntity();
        var unit = w.CreateEntity();
        w.AddComponent(unit, new EntityInfo { Name = new FixedString64("2 Plt") });
        w.AddComponent(unit, new Fdp.Core.CommandHierarchy.UnitRoster());
        w.AddComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1 });
        var t = new Fdp.Toolkit.Aggregate.UnitSlotTable { Count = 4 };
        var roles = new[] { Fdp.Toolkit.Aggregate.SlotRole.Leader, Fdp.Toolkit.Aggregate.SlotRole.MachineGunner, Fdp.Toolkit.Aggregate.SlotRole.Rifleman, Fdp.Toolkit.Aggregate.SlotRole.Medic };
        for (int i = 0; i < 4; i++) t.Slots[i] = new Fdp.Toolkit.Aggregate.UnitSlot { Role = roles[i], Health = (Half)(i == 2 ? 0f : 25f) };
        w.AddComponent(unit, t);
        var adapter = new ScenarioOrbatAdapter(w, w.Bus, _spawn.Object);

        var collapsed = adapter.GetVisibleNodes("", new HashSet<int>());
        var unitRow = Assert.Single(collapsed);
        Assert.True(unitRow.HasChildren, "a stochastic unit can be opened: it has slots");

        var rows = adapter.GetVisibleNodes("", new HashSet<int> { unit.Index });
        Assert.Equal(new[] { "2 Plt", "slot 1 · Leader", "slot 2 · MG", "slot 3 · Rifleman (down)", "slot 4 · Medic" }, rows.Select(r => r.Name).ToArray());
        Assert.Equal(new[] { "orbat/leader", "orbat/soldier", "orbat/down", "orbat/medic" }, rows.Skip(1).Select(r => r.IconKey).ToArray());
        Assert.All(rows.Skip(1), r => { Assert.True(r.IsGroup, "read-only: no entity behind it"); Assert.True(r.EntityId < -2); Assert.Equal(1, r.Depth); });
        Assert.True(rows[3].IsDestroyed, "the down slot is dimmed");
        adapter.SelectEntity(rows[2].EntityId);   // nothing to select, nothing thrown

        w.SetComponent(unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Physical, Echelon = 1 });
        Assert.Single(adapter.GetVisibleNodes("", new HashSet<int> { unit.Index }));   // a physical unit: its men are entities, no slot rows
    }

    /// <summary>⭐ CE-4950 (LC-22) — the ORBAT offers an EMPTY squad (a TKB composite: <c>UnitEntity</c>, no <c>UnitRoster</c> — what Add Entity places) as a DROP TARGET in the Command
    /// view, and still not a rifleman, and not in the Structure view. The same predicate as the Unit form's <i>Commander…</i> row (<c>UnitFacts.TakesMembers</c>).
    /// 🔴 Red-proof (compiles): the adapter testing <c>HasComponent&lt;UnitRoster&gt;</c> again ⇒ the squad row is no target ⇒ red.</summary>
    [Fact]
    public void CE4950_AnEmptySquadIsADropTarget_AManIsNot()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<EntityInfo>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>(); w.RegisterComponent<NetworkIdentity>();
        w.CreateEntity();   // index 0 is no entity
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, out var squadTemplate));
        var squad = w.CreateEntity(); w.AddComponent(squad, new EntityInfo { Name = new FixedString64("Alpha squad"), ForceId = ForceId.Friend });
        new Hrot.Map.Definitions.Tkb.CompositeUnitTkbTranslator().Inject(w, squad, squadTemplate!);
        var man = w.CreateEntity(); w.AddComponent(man, new EntityInfo { Name = new FixedString64("Rifleman 1"), ForceId = ForceId.Friend });
        Assert.False(w.HasComponent<Fdp.Core.CommandHierarchy.UnitRoster>(squad));

        var adapter = new ScenarioOrbatAdapter(w, w.Bus, _spawn.Object) { Relation = EntityTreeRelation.Command };
        var nodes = adapter.GetVisibleNodes("", new HashSet<int>());
        Assert.True(nodes.Single(n => n.Name == "Alpha squad").CanAcceptSubordinates);
        Assert.False(nodes.Single(n => n.Name == "Rifleman 1").CanAcceptSubordinates);
        adapter.Relation = EntityTreeRelation.Structure;
        Assert.False(adapter.GetVisibleNodes("", new HashSet<int>()).Single(n => n.Name == "Alpha squad").CanAcceptSubordinates);
    }

    /// <summary>⭐ CE-8611 (DESIGN_Stochastic_Unit_UI UI-13, agg-ui-visuals.svg ⑨) — the ORBAT row's icon by WHAT the entity is: a UNIT its derived NATO symbol
    /// (<c>symbol/SFGPUCI----D---</c> for a friend infantry platoon), a MAN his role (leader crown, rifleman), a VEHICLE its class (a tank, a truck); and the
    /// real panel paints the unit's symbol as an IMAGE wider than a glyph, in the 2525 friend fill. 🔴 Red-proof (compiles): the adapter's unit branch
    /// answering <c>orbat/unit</c> ⇒ no symbol key ⇒ red. Render (never in git): <c>HROT_FRAME_SCREENSHOTS</c> ⇒ <c>orbat-symbols.png</c>.</summary>
    [SkippableFact]
    public void CE8611_TheOrbatShowsAUnitsNatoSymbol_AManByHisRole_AVehicleByItsClass()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var w = new EntityRepository();
        w.RegisterComponent<EntityInfo>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(); w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
        w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>(); w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(); w.RegisterComponent<NetworkIdentity>();
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        w.CreateEntity();   // index 0 is no entity
        Entity Make(string name, ForceId side = ForceId.Friend) { var e = w.CreateEntity(); w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = side }); return e; }
        var plt = Make("2 Plt");
        w.AddComponent(plt, new Fdp.Core.CommandHierarchy.UnitRoster()); w.AddComponent(plt, new Fdp.Core.CommandHierarchy.UnitEntity());
        w.AddComponent(plt, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Unit_InfantryPlatoon });
        Entity Member(string name, DISEntityType dis, Fdp.Core.CommandHierarchy.TacticalDesignation role)
        {
            var e = Make(name);
            w.SetDisType(e, dis);
            w.AddComponent(e, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = plt, Designation = role });
            return e;
        }
        Member("Sgt Dvorak", new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army }, Fdp.Core.CommandHierarchy.TacticalDesignation.SquadLeader);
        Member("Pvt Svoboda", new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army }, Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman);
        var enemy = Member("Pvt Hostile", new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army }, Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman);
        w.SetComponent(enemy, new EntityInfo { Name = new FixedString64("Pvt Hostile"), ForceId = ForceId.Hostile });   // ⭐ CE-4973 (LC-47) — a Hostile man's glyph is red, never the Friend blue
        Member("M1 #1", new DISEntityType { Kind = 1, Domain = 1, Category = 1 }, Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman);
        Member("HMMWV", new DISEntityType { Kind = 1, Domain = 1, Category = 6 }, Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman);

        var adapter = new ScenarioOrbatAdapter(w, w.Bus, _spawn.Object);
        var panel = new SharedOrbatPanel();
        panel.Expand(plt.Index);
        using var frame = UiFrameHarness.Begin(480, 240);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        panel.Relation = EntityTreeRelation.Command;
        for (int i = 0; i < 6; i++)
            frame.Step(() =>
            {
                ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                ImGui.SetNextWindowSize(new Vector2(420, 200), ImGuiNET.ImGuiCond.Always);
                ImGui.Begin("ORBAT##ce8611");
                panel.DrawContent(adapter, adapter);
                ImGui.End();
            });
        var expect = new Dictionary<string, string>
        {
            ["2 Plt"] = "symbol/SFGPUCI----D---", ["Sgt Dvorak"] = "orbat/leader", ["Pvt Svoboda"] = "orbat/soldier", ["Pvt Hostile"] = "orbat/soldier-hostile", ["M1 #1"] = "orbat/vehicle", ["HMMWV"] = "orbat/truck",
        };
        Assert.Equal(expect.Count, panel.DrawnRows.Count);
        foreach (var row in panel.DrawnRows) Assert.Equal(expect[row.Text], row.IconKey);

        string path = Shot("orbat-symbols.png");
        frame.Screenshot(path);
        var image = Raylib.LoadImage(path);
        try
        {
            var unitRow = panel.DrawnRows.First(r => r.Text == "2 Plt");
            float slot = ImGui.GetTreeNodeToLabelSpacing(), size = ImGui.GetFontSize();
            int friend = 0, maxX = 0;
            for (int x = (int)(unitRow.Min.X + slot - 1); x < (int)(unitRow.Min.X + slot + 3f * size); x++)
                for (int y = (int)unitRow.Min.Y; y < (int)unitRow.Max.Y; y++)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    if (Math.Abs(c.R - 128) < 30 && Math.Abs(c.G - 224) < 30 && Math.Abs(c.B - 255) < 30) { friend++; maxX = Math.Max(maxX, x); }
                }
            Assert.True(friend >= 20, $"the platoon's row shows its symbol in the friend fill ({friend} px)");
            Assert.True(maxX > unitRow.Min.X + slot + size, $"the symbol is wider than a glyph's square (fill to x {maxX}, the square ends at {unitRow.Min.X + slot + size})");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>⭐ U-4 (CE-4334, docs/UX/DESIGN_UI_Conventions.md §2 — CHEVRON · ICON · LABEL; the user's report: "the ORBAT tree draws no icons") — the REAL panel over the REAL adapter in all three relations: EVERY row it drew carries an icon, the
    /// glyph the adapter named (a unit that takes subordinates, a vehicle's part, a macro instance, a Scenario-view group, any other entity), painted in that glyph's own colour between the chevron's slot and the label. Read off a real frame (real fonts).
    /// 🔴 Red-proof (compiles): the adapter returning <c>""</c> from <c>IconKeyOf</c> ⇒ no row has an icon ⇒ red. Render (never in git): <c>HROT_FRAME_SCREENSHOTS</c> ⇒ <c>orbat-icons-{command,structure,scenario}.png</c>.</summary>
    [SkippableFact]
    public void U4_EveryOrbatRowHasItsIcon_InEveryRelation_ThroughTheOneIconMap()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var adapter = new ScenarioOrbatAdapter(_world, _world.Bus, _spawn.Object);
        var panel = new SharedOrbatPanel();
        foreach (var id in new[] { _leader.Index, _tank.Index, _instance.Index, ScenarioOrbatAdapter.GroupSavedId, ScenarioOrbatAdapter.GroupTransientId }) panel.Expand(id);
        using var frame = UiFrameHarness.Begin(640, 340);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        var expect = new Dictionary<string, string>
        {
            ["Platoon leader"] = "orbat/unit", ["Rifleman A"] = "thing/entity", ["Rifleman B"] = "thing/entity",
            ["Tank"] = "thing/entity", ["Tank · sensor Radar"] = "orbat/part", ["Passenger"] = "thing/entity",
            ["Fire team A"] = "orbat/scenario", ["Blue 1"] = "thing/entity", ["Blue 2"] = "thing/entity", ["Live addition"] = "thing/entity",
        };
        int rowsChecked = 0;
        foreach (var relation in new[] { EntityTreeRelation.Command, EntityTreeRelation.Structure, EntityTreeRelation.Scenario })
        {
            panel.Relation = relation;
            for (int i = 0; i < 6; i++)
                frame.Step(() =>
                {
                    ImGui.SetNextWindowPos(new Vector2(10, 10), ImGuiNET.ImGuiCond.Always);
                    ImGui.SetNextWindowSize(new Vector2(420, 300), ImGuiNET.ImGuiCond.Always);
                    ImGui.Begin("ORBAT##u4icons");
                    panel.DrawContent(adapter, adapter);
                    ImGui.End();
                });
            string path = Shot($"orbat-icons-{relation.ToString().ToLowerInvariant()}.png");
            frame.Screenshot(path);
            var image = Raylib.LoadImage(path);
            try
            {
                float slot = ImGui.GetTreeNodeToLabelSpacing(), size = ImGui.GetFontSize();
                Assert.NotEmpty(panel.DrawnRows);
                foreach (var row in panel.DrawnRows)
                {
                    string want = row.IsGroup ? "orbat/group" : expect.TryGetValue(row.Text, out var k) ? k : throw new Xunit.Sdk.XunitException($"unexpected row '{row.Text}'");
                    Assert.Equal(want, row.IconKey);
                    var glyph = NodeEditor.Core.Widgets.Icons.Get(want);
                    var bg = Raylib.GetImageColor(image, (int)row.Max.X - 6, (int)((row.Min.Y + row.Max.Y) / 2));
                    int inCell = 0, own = 0;
                    for (int x = (int)(row.Min.X + slot - 1); x < (int)(row.Min.X + slot + size + 2); x++)
                        for (int y = (int)row.Min.Y; y < (int)row.Max.Y; y++)
                        {
                            var c = Raylib.GetImageColor(image, x, y);
                            if (Math.Abs(c.R - bg.R) + Math.Abs(c.G - bg.G) + Math.Abs(c.B - bg.B) > 90) inCell++;
                            if (Math.Abs(c.R - glyph.Color.X * 255f) <= 40 && Math.Abs(c.G - glyph.Color.Y * 255f) <= 40 && Math.Abs(c.B - glyph.Color.Z * 255f) <= 40) own++;
                        }
                    Assert.True(inCell >= 12, $"{relation} / '{row.Text}': the icon cell holds ink ({inCell} px)");
                    Assert.True(own >= 6, $"{relation} / '{row.Text}': the icon is in its own colour ({own} px of {want})");
                    rowsChecked++;
                }
            }
            finally { Raylib.UnloadImage(image); }
        }
        Assert.True(rowsChecked >= 20, $"every row of all three views was checked ({rowsChecked})");
    }
}

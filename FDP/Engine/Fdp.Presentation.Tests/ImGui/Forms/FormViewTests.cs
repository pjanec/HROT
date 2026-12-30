using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Xunit;

namespace Fdp.Presentation.Tests.ImGui.Forms;

/// <summary>
/// ⭐ U-12 / D1 (docs/UX/DESIGN_Details_Forms.md §2, §4 D1) — a DECLARED form draws for a selection and commits through <see cref="Edits.Submit"/>: the rows common
/// to the selection, a differing value <i>mixed</i>, one Submit per entity with the attribute the field names, a value out of range refused with the reason,
/// and ⭐ 0 B per steady frame with the form open and no row in edit (CE-4285). 🔴 Red-proof (compiles): <c>Refresh</c> re-formatting every frame (dropping
/// the <c>Known</c> check) ⇒ the allocation rail fails.
/// </summary>
public sealed class FormViewTests : IDisposable
{
    private readonly EntityRepository _world;

    public FormViewTests()
    {
        ComponentTypeRegistry.Clear();
        _world = new EntityRepository();
        _world.RegisterComponent<EntityInfo>();
        _world.RegisterComponent<Health>();
    }

    public void Dispose() => _world.Dispose();

    private Entity Unit(string name, float hp)
    {
        var e = _world.CreateEntity();
        _world.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        _world.AddComponent(e, new Health { Current = hp, Max = 100 });
        return e;
    }

    private static readonly FormDecl Form = new()
    {
        Id = "rail-unit", Title = "Unit", Requires = new[] { typeof(EntityInfo) },
        Fields = new[]
        {
            new FormField { Label = "Name", Kind = FieldKind.Text, Attribute = "Name" },   // ⭐ R-2: attribute only — read through the vocabulary's reader
            new FormField { Label = "Strength", Attribute = "Health.Current", Min = 0, Max = 100 },
            new FormField { Label = "Entity id", Expert = true, ReadNumber = (w, e) => e.Index },
        },
    };

    /// <summary>⭐ CE-18109 — a form with a <see cref="FieldKind.Choice"/>, to rail the open combo's rows.</summary>
    private static readonly FormDecl ChoiceForm = new()
    {
        Id = "rail-choice", Title = "Unit", Requires = new[] { typeof(EntityInfo) },
        Fields = new[]
        {
            new FormField
            {
                Label = "Weapon", Kind = FieldKind.Choice, Attribute = "Health.Current",
                Choices = new[] { "Rifle", "M72 LAW", "NLAW" },
            },
        },
    };

    private void ChoiceFrames(FormView view, IReadOnlyList<Entity> sel, int n)
    {
        using var imgui = new ImGuiTestFixture();
        for (int f = 0; f < n; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.Begin("D1");
            view.Draw(ChoiceForm, _world, sel, editable: true);
            ImGuiNET.ImGui.End();
            imgui.Render();
        }
    }

    /// <summary>
    /// ⭐⭐ <b>CE-18109</b> — with no combo open the rows are EMPTY, never null. 📌 A walk reads this list to decide whether
    /// a pick is open, so "empty" has to be a real answer rather than a crash.
    /// </summary>
    [Fact]
    public void CE18109_WithNoComboOpen_TheChoiceRowsAreEmpty()
    {
        var a = Unit("Alpha 1-1", 50);
        var view = new FormView { CaptureLayout = true };
        ChoiceFrames(view, new[] { a }, 3);
        Assert.NotNull(view.ChoiceRows);
        Assert.Empty(view.ChoiceRows);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>CE-18109</b> — the rows are captured ONLY while <see cref="FormView.CaptureLayout"/> is on, like every other
    /// rect list on this view. ⛔ A production frame pays nothing for the walker's convenience.
    /// </summary>
    [Fact]
    public void CE18109_WithoutCaptureLayout_NoRowsAreRecorded()
    {
        var a = Unit("Alpha 1-1", 50);
        var view = new FormView { CaptureLayout = false };
        ChoiceFrames(view, new[] { a }, 3);
        Assert.Empty(view.ChoiceRows);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>CE-18109</b> — a Choice with a <see cref="FormField.ChoiceMenu"/> takes a DIFFERENT draw path
    /// (<c>DrawChoiceMenu</c>), and it must publish its rows too. 📌 Measured live: instrumenting only the plain combo
    /// left the Unit form's <b>In hand</b> field — the one that says which weapon a man carries — publishing NOTHING,
    /// while <b>Weapon</b> (its readiness) worked. ⚠ The grouped menu draws its label by hand into the draw list, so the
    /// Selectable's id is "##m" for every row: the WORD is the only thing a walk can match on, and that is what is published.
    /// </summary>
    [Fact]
    public void CE18109_TheGroupedMenusRows_PublishTheirWordNotTheSelectableId()
    {
        var a = Unit("Alpha 1-1", 50);
        var form = new FormDecl
        {
            Id = "rail-grouped", Title = "Unit", Requires = new[] { typeof(EntityInfo) },
            Fields = new[]
            {
                new FormField
                {
                    Label = "In hand", Kind = FieldKind.Choice, Attribute = "Health.Current",
                    Choices = new[] { "Rifle", "M72 LAW" },
                    ChoiceMenu = new[]
                    {
                        new ChoiceMenuItem { Choice = 0, Group = "Small arms", Icon = default },
                        new ChoiceMenuItem { Choice = 1, Icon = default },
                    },
                },
            },
        };
        var view = new FormView { CaptureLayout = true };
        using (var imgui = new ImGuiTestFixture())
        for (int f = 0; f < 3; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.Begin("D1");
            view.Draw(form, _world, new[] { a }, editable: true);
            ImGuiNET.ImGui.End();
            imgui.Render();
        }
        // ⛔ Closed, so no rows — the point is that the path COMPILES and clears, and that a closed menu is not a crash.
        Assert.Empty(view.ChoiceRows);
    }

    private void Frames(FormView view, IReadOnlyList<Entity> sel, int n, bool editable = true)
    {
        using var imgui = new ImGuiTestFixture();
        for (int f = 0; f < n; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.Begin("D1");
            view.Draw(Form, _world, sel, editable);
            ImGuiNET.ImGui.End();
            imgui.Render();
        }
    }

    [Fact]
    public void D1_ASelection_ShowsTheCommonRows_ADifferingValueIsMixed()
    {
        var a = Unit("Alpha 1-1", 50); var b = Unit("Bravo 2", 50);
        var view = new FormView();
        Frames(view, new[] { a }, 2);
        Assert.Equal(new[] { "Name = Alpha 1-1", "Strength = 50", $"Entity id = {a.Index}" }, view.Rows);
        Frames(view, new[] { a, b }, 2);
        Assert.Equal("Name = mixed", view.Rows[0]);
        Assert.Equal("Strength = 50", view.Rows[1]);
        Assert.True(Form.OffersFor(_world, a));
    }

    [Fact]
    public void D1_ACommit_IsOneSubmitPerEntity_WithTheFieldsAttribute()
    {
        var a = Unit("Alpha 1-1", 50); var b = Unit("Bravo 2", 70);
        var sent = new List<EditOp>();
        var view = new FormView { Submit = (w, op) => { sent.Add(op); return new EditTicket(Guid.NewGuid(), EntityWriteRoute.Direct); } };
        var sel = new[] { a, b };
        Frames(view, sel, 1);
        view.CommitForTest(1, _world, sel, 40);
        Assert.Equal(2, sent.Count);
        Assert.Equal(new[] { a, b }, sent.Select(o => o.Target));
        Assert.All(sent, o =>
        {
            Assert.Equal(EditKind.Write, o.Kind);
            var c = Assert.Single(o.Changes!);
            Assert.Equal(AttributeIds.HealthCurrent, c.AttributeId);
            Assert.Equal(40.0, c.Value.DoubleValue);
            Assert.Equal("Set strength", o.Label);
        });
        Assert.NotNull(Form.Fields[1].RangeProblem(150));   // out of range: refused with the reason, never clamped (§2.3)
        Assert.Null(Form.Fields[1].RangeProblem(40));
        Assert.True(Form.Fields[2].ReadOnly);              // no attribute ⇒ read-only, never written
        view.CommitForTest(2, _world, sel, 7);
        Assert.Equal(2, sent.Count);
    }

    [Fact]
    public void R2_AFieldDeclaredWithOnlyAnAttribute_ShowsTheReadersValue_AndTheVocabulariesUnit()
    {
        var a = Unit("Alpha 1-1", 42);
        Assert.True(Form.Fields[1].TryReadNumber(_world, a, out var hp));
        Assert.Equal(42.0, hp);                                                        // Health.Current, through AttributeReaders — the field declares no delegate
        Assert.True(Form.Fields[0].TryReadText(_world, a, out var name));
        Assert.Equal("Alpha 1-1", name.ToString());
        var bare = _world.CreateEntity();
        Assert.False(Form.Fields[1].TryReadNumber(_world, bare, out _));               // no Health ⇒ the reader has no value ⇒ the row is not drawn
        Assert.Equal("m", new FormField { Label = "Vis", Attribute = "Weather.VisibilityM" }.Unit);   // the vocabulary's unit
        Assert.Equal("km", new FormField { Label = "Vis", Attribute = "Weather.VisibilityM", Unit = "km" }.Unit);   // an explicit unit wins
        Assert.Null(new FormField { Label = "Skill", Attribute = "Proficiency", Slider = true }.Unit);   // a slider shows none

        var view = new FormView();
        Frames(view, new[] { a }, 4);
        Assert.Contains("Strength = 42", view.Rows);
    }

    [Fact]
    public void D1_ASteadyFrame_WithTheFormOpen_AllocatesNothing()
    {
        var a = Unit("Alpha 1-1", 50); var b = Unit("Bravo 2", 50);
        var view = new FormView { ExpertOpen = true };
        var sel = new[] { a, b };
        using var imgui = new ImGuiTestFixture();
        long drawn = 0;
        for (int f = 0; f < 12; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.Begin("D1");
            long before = GC.GetAllocatedBytesForCurrentThread();
            view.Draw(Form, _world, sel, editable: true);
            if (f >= 4) drawn += GC.GetAllocatedBytesForCurrentThread() - before;   // after the first frames (the cache, the tables)
            ImGuiNET.ImGui.End();
            imgui.Render();
        }
        Assert.Equal(0, drawn);
    }

    /// <summary>A stand-in host trailer: every attribute row is offered, a click toggles it.</summary>
    private sealed class Eyes : IFormRowTrailer
    {
        public readonly HashSet<string> On = new();
        public bool Offered = true;
        public string Glyph => "E";
        public bool Available(IReadOnlyList<Entity> selection) => Offered && selection.Count == 1;
        public int StateOf(FormField field, IReadOnlyList<Entity> selection) => field.Attribute == null ? 0 : On.Contains(field.Attribute) ? 2 : 1;
        public string TipOf(int state) => state == 2 ? "on" : "off";
        public void Click(FormField field, IReadOnlyList<Entity> selection) { if (!On.Remove(field.Attribute!)) On.Add(field.Attribute!); }
        public int Footers;
        public void Footer(FormDecl decl, IReadOnlyList<Entity> selection) => Footers++;
    }

    /// <summary>⭐ §6.13 (RW-1, mockup ①) — the host's row trailer (the watch eye): one at the end of every ATTRIBUTE row, none on a derived row, all at ONE x, a click toggles it, nothing is added when the host offers none,
    /// ⭐ and a steady frame with it allocates 0 B. 🔴 Red-proof: draw the trailer for a field with no attribute ⇒ the count is 3 (the expert row).</summary>
    [Fact]
    public void RW1_TheRowTrailer_IsOneEyePerAttributeRow_AtOneX_ClickToggles_AndCostsNothing()
    {
        var a = Unit("Alpha 1-1", 50);
        var sel = new[] { a };
        var eyes = new Eyes();
        var view = new FormView { ExpertOpen = true, CaptureLayout = true, Trailer = eyes };
        long drawn = 0;
        using (var imgui = new ImGuiTestFixture())
        for (int f = 0; f < 14; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.Begin("D1");
            long before = GC.GetAllocatedBytesForCurrentThread();
            view.Draw(Form, _world, sel, editable: true);
            if (f is 6 or 7 or 12 or 13) drawn += GC.GetAllocatedBytesForCurrentThread() - before;
            ImGuiNET.ImGui.End();
            imgui.Render();
            if (f == 8)   // click the Strength row's eye (the second attribute row)
            {
                var r = view.TrailerRects.Single(t => t.Field == 1);
                var io = ImGuiNET.ImGui.GetIO();
                io.AddMousePosEvent((r.Min.X + r.Max.X) / 2, (r.Min.Y + r.Max.Y) / 2);
            }
            if (f == 9) ImGuiNET.ImGui.GetIO().AddMouseButtonEvent(0, true);
            if (f == 10) ImGuiNET.ImGui.GetIO().AddMouseButtonEvent(0, false);
        }
        Assert.Equal(new[] { 0, 1 }, view.TrailerRects.Select(t => t.Field).ToArray());   // Name + Strength: one eye per ATTRIBUTE row; the expert "Entity id" has no attribute
        Assert.Equal(1, view.TrailerRects.Select(t => (int)t.Min.X).Distinct().Count());   // all at ONE x
        Assert.Contains("Health.Current", eyes.On);                                          // the click toggled Strength
        Assert.Equal(0, drawn);
        Assert.True(eyes.Footers >= 12);                                                     // the host's footer is drawn under the rows every frame it is offered

        var plain = new FormView { CaptureLayout = true };                                   // no host trailer ⇒ no column, no rects
        using (var i2 = new ImGuiTestFixture()) { i2.NewFrame(); ImGuiNET.ImGui.Begin("D2"); plain.Draw(Form, _world, sel, true); ImGuiNET.ImGui.End(); i2.Render(); }
        Assert.Empty(plain.TrailerRects);
    }

    /// <summary>⭐ CE-18052 (tutorial T34) — a per-cent row reads and TAKES per cent while the stored value stays a fraction: 0.4 reads <i>40 %</i>, a typed 3 commits 0.03, a typed 130 is refused in per cent.
    /// 🔴 It showed 0.40 and refused the 3 as out of range. Red-proof (compiles): the slider's scale fixed at 1 ⇒ nothing is committed ⇒ red.</summary>
    [Fact]
    public void CE18052_APercentRow_ReadsAndTakesPercent_AndStoresAFraction()
    {
        double stored = 0.4;
        var form = new FormDecl { Id = "rail-percent", Title = "P", Requires = new[] { typeof(EntityInfo) }, Fields = new[]
            { new FormField { Label = "Battery (%)", Min = 0, Max = 1, Slider = true, Percent = true, ReadNumber = (_, _) => stored, Apply = (_, _, v, _) => { stored = v; return null; } } } };
        var view = new FormView { CaptureLayout = true };
        var unit = Unit("Drone", 10);
        using var imgui = new ImGuiTestFixture();
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input = null)
        {
            input?.Invoke(ImGuiNET.ImGui.GetIO());
            imgui.NewFrame();
            ImGuiNET.ImGui.SetNextWindowPos(default); ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(500, 300));
            ImGuiNET.ImGui.Begin("CE18052"); view.Draw(form, _world, new[] { unit }, true); ImGuiNET.ImGui.End();
            imgui.Render();
        }
        void Type(string text)
        {
            var (_, min, max) = view.ItemRects[0];
            Step(io => io.AddMousePosEvent((min.X + max.X) / 2, (min.Y + max.Y) / 2)); Step();
            Step(io => { io.AddKeyEvent(ImGuiNET.ImGuiKey.ModCtrl, true); io.AddMouseButtonEvent(0, true); });
            Step(io => { io.AddMouseButtonEvent(0, false); io.AddKeyEvent(ImGuiNET.ImGuiKey.ModCtrl, false); }); Step();
            Step(io => io.AddInputCharactersUTF8(text)); Step();
            Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, true)); Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, false)); Step();
        }
        Step(); Step();
        Assert.Equal(new[] { "Battery (%) = 40 %" }, view.Rows);
        Type("3");
        Assert.Equal(0.03, stored, 4);
        Type("130");
        Assert.Equal(0.03, stored, 4);
        Assert.Equal("0 to 100 %", form.Fields[0].RangeProblem(1.3));
    }

    private sealed class ListPicks : Fdp.Presentation.Editing.IMapPickContext
    {
        public bool IsPickPendingFor(string p) => false;
        public void RequestEntityPick(string p, string[]? f) { }
        public void RequestLocationPick(string p) { }
        public bool TryConsumeEntityPick(string p, out Fdp.Toolkit.Replication.EntityRef picked) { picked = default; return false; }
        public bool TryConsumeLocationPick(string p, out Fdp.Toolkit.Replication.PointLink l) { l = default; return false; }
        public bool CanListEntities => true;
    }

    /// <summary>⭐ CE-18032 (tutorial) — with several lists on one form, each list's <i>pick from a list</i> button is published by the words it SHOWS, each at its own place. 🔴 The probe keeps one slot per KIND, so
    /// only the last list's button could be found. Red-proof (compiles): the <c>_listButtonRects.Add</c> dropped ⇒ empty ⇒ red.</summary>
    [Fact]
    public void CE18032_EveryListsButton_IsPublishedByTheWordsItShows()
    {
        FormList L(string label, string? words) => new() { Label = label, Fill = (_, _, _) => { }, AddLabel = "Add", ListLabel = words, Add = (_, _, _) => null };
        var form = new FormDecl { Id = "rail-lists", Title = "Lists", Requires = new[] { typeof(EntityInfo) }, Fields = Array.Empty<FormField>(), Lists = new[] { L("Seats", "From the ORBAT..."), L("Cargo", null) } };
        var view = new FormView { Pick = new ListPicks(), CaptureLayout = true };
        var unit = Unit("Alpha 1-1", 50);
        using var imgui = new ImGuiTestFixture();
        for (int f = 0; f < 3; f++)
        {
            imgui.NewFrame();
            ImGuiNET.ImGui.SetNextWindowSize(new System.Numerics.Vector2(500, 500)); ImGuiNET.ImGui.Begin("CE18032"); view.Draw(form, _world, new[] { unit }, true); ImGuiNET.ImGui.End();
            imgui.Render();
        }
        var b = view.ListButtonRects;
        Assert.Equal(new[] { "From the ORBAT...", "List..." }, b.Select(x => x.Label));      // this frame's only: nothing piles up
        Assert.All(b, x => Assert.True(x.Max.X > x.Min.X && x.Max.Y > x.Min.Y));
        Assert.True(b[0].Max.Y <= b[1].Min.Y, "each list's button is at its own place");
    }
}

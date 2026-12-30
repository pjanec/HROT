using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Presentation.Fonts;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Terrain;
using Hrot.Editor.AiShared.Selection;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using Hrot.Editor.AiShared.Windows;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.AddEntity;
using ImGuiNET;
using NodeEditor.Core.Widgets;
using Raylib_cs;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐⭐ <c>CE-4592</c> / <c>CE-4593</c> (P-5 part 2b, P-6; mockup <c>ground-shaping-and-ditches.svg</c> C, D) — the <b>Ground</b> tab of a placed ground shape: offered for one ground shape only,
/// its icon the orange mound; the Mode row (Level to Z · Raise by dZ · Lower by dZ · Crater greyed) in one row; the value; the derived Skirt; the Effect rows measured on the merge (the area and
/// change, what is kept out, the draw order — "drawn over" an older shape); a ditch's Preset row and its cover / vehicle rows. ONE undo step per write; the draw order is never touched.
/// 🔴 Red-proofs: the Mode button not calling <c>SetMode</c> ⇒ the click rail red; <c>Overlaps</c> counting newer as older ⇒ the "drawn over" assertion red.
/// </summary>
[Collection(Hrot.Editor.AiShared.Tests.PanelSnapshotTestCollection.Name)]
public sealed class GroundFeatureDetailsViewTests
{
    private sealed class Recorder : IEditStepRecorder
    {
        public readonly List<string> Log = new();
        public void Begin(EntityRepository repo, string label) => Log.Add("begin " + label);
        public void End(EntityRepository repo) => Log.Add("end");
        public void Cancel(EntityRepository repo) => Log.Add("cancel");
    }

    private static Vector2[] Square(float h) => new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };

    private static Entity Shape(EntityRepository w, string mode, float pad, uint order, Vector2 at, string name, params Vector2[] relative)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.Identity });
        w.AddComponent(e, new TerrainFeature { Kind = TerrainFeature.Ground, Template = new FixedString32(mode), Pad = pad, Seed = order });
        w.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        w.SetManagedComponent(e, new EditablePolyline { Points = relative, Version = 1 });
        return e;
    }

    private static EntityRepository World()
    {
        var w = new EntityRepository();
        Fdp.Toolkit.Terrain.TerrainLock.SetOpen(w, true);   // ⭐ CE-5006 (TE-17 / TE-18) — authoring with the Terrain toolbar OPEN
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TerrainFeature>(); w.RegisterComponent<EntityInfo>();
        w.RegisterManagedComponent<EditablePolyline>();
        return w;
    }

    private static TerrainGhostContext Flat()
    {
        int n = 201;
        var flat = new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
        return new TerrainGhostContext(flat, Path.Combine(Path.GetTempPath(), "no-terrain-" + Guid.NewGuid().ToString("N")));
    }

    private static DetailsContext Context(Entity e) => new(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { e }, null, "Scenario", VariableRunState.Planning);

    /// <summary>The tab: offered for exactly one ground shape (not a wall), titled <i>Ground</i>, its icon the mound in orange; mode and value are one edit step each and leave the draw order.</summary>
    [Fact]
    public void TheGroundTab_IsOfferedForAGroundShapeOnly_AndItsWritesAreOneStepEach()
    {
        var w = World();
        var raise = Shape(w, "raise", 2f, 100, Vector2.Zero, "Raised ground", Square(10f));
        var wall = w.CreateEntity(); w.AddComponent(wall, new TerrainFeature { Kind = TerrainFeature.Wall });
        var d = GroundFeatureDetailsViewDescriptor.For(() => w, () => null);
        Assert.Equal("Ground", d.Title);
        Assert.True(d.AppliesTo(Context(raise)));
        Assert.False(d.AppliesTo(Context(wall)));
        Assert.Equal(Icons.Get("earth/mound"), DetailsWindow.TabIconOf("Ground"));
        Assert.Equal(IconPalette.Orange, DetailsWindow.TabIconOf("Ground")!.Value.Color);

        var rec = new Recorder(); EditSteps.Install(w, rec);
        Assert.True(GroundFeatureOps.SetMode(w, raise, "lower", 1f));
        Assert.Equal("lower", w.GetComponentRO<TerrainFeature>(raise).Template.ToString());
        Assert.True(GroundFeatureOps.SetValue(w, raise, 3.5f));
        Assert.Equal(3.5f, w.GetComponentRO<TerrainFeature>(raise).Pad);
        Assert.False(GroundFeatureOps.SetValue(w, raise, 0f));                 // a lower of 0 m is refused
        Assert.False(GroundFeatureOps.SetValue(w, raise, 3.5f));               // unchanged: no step
        Assert.Throws<ArgumentException>(() => GroundFeatureOps.SetMode(w, raise, "dig", 1f));
        Assert.Equal(4, rec.Log.Count);
        Assert.Equal(100u, w.GetComponentRO<TerrainFeature>(raise).Seed);       // the draw order never moves
    }

    /// <summary>
    /// ⭐ <c>CE-6591</c> (docs/DESIGN_Terrain_Editor_UX.md §5a TE-20 ③ ④) — a placed POINT earthwork turns through ONE op, in ONE undo step, writing BOTH homes of its heading (the feature the bake reads,
    /// the transform the map reads); a line earthwork is refused (lines turn by their points, TE-15); the form's bearing (0 = north, clockwise) and the feature's heading (counter-clockwise) convert both ways.
    /// 🔴 Red-proof (compiles): <c>SetHeading</c> not writing the transform ⇒ the HeadingOf row goes red.
    /// </summary>
    [Fact]
    public void CE6591_APointEarthwork_TurnsInOneStep_BothHomesOfItsHeading()
    {
        var w = World();
        var bunker = Shape(w, "bunker", 0f, 7, new Vector2(5f, 5f), "Bunker", Vector2.Zero);
        w.SetComponent(bunker, new SimTransform { Position = new Vector3(5f, 5f, 2f), Rotation = Fdp.Core.SimMath.FromYaw(MathF.PI / 2f) });   // heading 0: as placed facing north
        var ditch = Shape(w, "ditch", 0f, 8, Vector2.Zero, "Ditch", new Vector2(-10f, 0f), new Vector2(10f, 0f));
        Assert.True(PointEarthwork.Is(w, bunker));
        Assert.False(PointEarthwork.Is(w, ditch));

        var rec = new Recorder(); EditSteps.Install(w, rec);
        Assert.True(GroundFeatureOps.SetHeading(w, bunker, 180f));
        Assert.Equal(180f, w.GetComponentRO<TerrainFeature>(bunker).HeadingDeg);
        Assert.Equal(180f, TerrainBirth.HeadingOf(w.GetComponentRO<SimTransform>(bunker).Rotation), 2);
        Assert.False(GroundFeatureOps.SetHeading(w, bunker, 540f));    // the same heading: no step
        Assert.False(GroundFeatureOps.SetHeading(w, ditch, 90f));      // a line turns by its points
        Assert.False(GroundFeatureOps.SetHeading(w, bunker, float.NaN));
        Assert.Equal(new[] { "begin Turn earthwork", "end" }, rec.Log);

        Assert.Equal(270f, GroundFeatureDetailsView.BearingOf(90f));   // a door turned a quarter counter-clockwise faces west
        Assert.Equal(90f, GroundFeatureDetailsView.HeadingOfBearing(270f));
        Assert.Equal(0f, GroundFeatureDetailsView.BearingOf(0f));
        Assert.Equal(180f, GroundFeatureDetailsView.BearingOf(180f));

        // ⭐ CE-6592 — the bunker's Earth row names its own roof (it read "under ≥ 1 m of earth", against its 0.7 m roof); the buried kinds keep their cover
        Assert.DoesNotContain("1 m of earth", GroundFeatureDetailsView.EarthOf("bunker"));
        Assert.Contains("roof", GroundFeatureDetailsView.EarthOf("bunker"));
        Assert.Equal("under ≥ 1 m of earth", GroundFeatureDetailsView.EarthOf("side-dugout"));
    }

    /// <summary>
    /// ⭐ <c>CE-6594</c> (DESIGN_Terrain_Editor_UX §5a TE-20 ④; found walking tutorial M1) — a bunker's heading TYPED in the real Ground tab, as a person does it: a click on the
    /// Heading field, Ctrl+A, <c>90</c>, Enter ⇒ the door faces east (feature heading 270, counter-clockwise). 📐 Measured live: the field snapped back to its old value (three
    /// tries); with the reload keyed on the stored value it commits (live: 180 → 270). ⚠ NOT a discriminating rail: the old reload (<c>|| !ImGui.IsAnyItemActive()</c>) also passes
    /// here — this harness reports the commit on the Enter frame, the live editor did not. It pins the gesture; the live walk is the evidence for the fix.
    /// </summary>
    [SkippableFact]
    public void CE6594_ABunkersHeading_TypedInTheGroundTab_TurnsIt()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var w = World();
        var bunker = Shape(w, "bunker", 0f, 7, new Vector2(5f, 5f), "Bunker", Vector2.Zero);
        w.SetComponent(bunker, new SimTransform { Position = new Vector3(5f, 5f, 2f), Rotation = Fdp.Core.SimMath.FromYaw(MathF.PI / 2f) });   // heading 0: north
        var ctx = Flat();
        var view = new GroundFeatureDetailsView(() => w, () => ctx);
        using var frame = UiFrameHarness.Begin(460, 520);
        new EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGui.GetIO());
                ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(440, 480));
                ImGui.Begin("Details — Ground##ce6594");
                view.Draw(Context(bunker), "rail");
                ImGui.End();
            });
        }
        static void Pos(ImGuiIOPtr io, float x, float y) { io.AddMousePosEvent(x, y); Raylib_cs.Raylib.SetMousePosition((int)Math.Round(x), (int)Math.Round(y)); }
        void Key(ImGuiKey k) { Step(io => io.AddKeyEvent(k, true)); Step(io => io.AddKeyEvent(k, false), 2); }
        Step(null, 6);
        Assert.True(view.Rects.TryGetValue("heading", out var r), "the Heading field");
        float x = (r.Min.X + r.Max.X) * 0.5f, y = (r.Min.Y + r.Max.Y) * 0.5f;
        Step(io => Pos(io, x, y), 2);
        Step(io => { Pos(io, x, y); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io, x, y); io.AddMouseButtonEvent(0, false); }, 2);
        Step(io => { io.AddKeyEvent(ImGuiKey.ModCtrl, true); io.AddKeyEvent(ImGuiKey.A, true); });
        Step(io => { io.AddKeyEvent(ImGuiKey.A, false); io.AddKeyEvent(ImGuiKey.ModCtrl, false); }, 2);
        Step(io => { io.AddInputCharacter('9'); io.AddInputCharacter('0'); }, 1); Step(null, 2);
        Key(ImGuiKey.Enter);
        Step(null, 3);
        Assert.Equal(270f, w.GetComponentRO<TerrainFeature>(bunker).HeadingDeg);   // bearing 90 (east) = heading 270
        Assert.Equal(270f, TerrainBirth.HeadingOf(w.GetComponentRO<SimTransform>(bunker).Rotation), 1);
    }

    /// <summary>
    /// ⭐ <c>CE-3715</c> / <c>CE-13020</c> (NOTE_Backend_To_Ui_Underground_Details_And_Buried_Pick, …_Dugout_Details_Presets) — the form of every template: a ground patch its Modes; a ditch, an anti-tank ditch, a foxhole and a DUGOUT the
    /// Preset row (the foxhole's and the dugout's a click, not a line); a side dugout, a tunnel, an underground post and a buried room the READ-ONLY form — never a Mode or Preset button.
    /// 🔴 Red-proof: one buried kind mapped back to <c>Modes</c> ⇒ this fails.
    /// </summary>
    [Theory]
    [InlineData("level", GroundFeatureDetailsView.FormShape.Modes, false)]
    [InlineData("raise", GroundFeatureDetailsView.FormShape.Modes, false)]
    [InlineData("ditch", GroundFeatureDetailsView.FormShape.Presets, false)]
    [InlineData("at-ditch", GroundFeatureDetailsView.FormShape.Presets, false)]
    [InlineData("foxhole", GroundFeatureDetailsView.FormShape.Presets, true)]
    [InlineData("dugout", GroundFeatureDetailsView.FormShape.Presets, true)]
    [InlineData("side-dugout", GroundFeatureDetailsView.FormShape.Underground, true)]
    [InlineData("tunnel-infantry", GroundFeatureDetailsView.FormShape.Underground, false)]
    [InlineData("tunnel-vehicle", GroundFeatureDetailsView.FormShape.Underground, false)]
    [InlineData("underground-post", GroundFeatureDetailsView.FormShape.Underground, true)]
    [InlineData("underground-post-zigzag", GroundFeatureDetailsView.FormShape.Underground, true)]
    [InlineData("buried-room", GroundFeatureDetailsView.FormShape.Underground, true)]
    [InlineData("underground-garage", GroundFeatureDetailsView.FormShape.Underground, true)]   // ⭐ CE-13303
    [InlineData("bunker", GroundFeatureDetailsView.FormShape.Underground, true)]   // ⭐ CE-6588 — it got the shaping form (the M1 walk)
    public void CE3715_EveryTemplate_GetsItsForm_NoBuriedKindANormalGroundPatch(string template, GroundFeatureDetailsView.FormShape shape, bool point)
    {
        Assert.Equal(shape, GroundFeatureDetailsView.ShapeOf(template));
        Assert.Equal(point, GroundFeatureDetailsView.IsPointKind(template));
        if (shape == GroundFeatureDetailsView.FormShape.Underground) Assert.NotEmpty(GroundFeatureDetailsView.UndergroundFacts(template).What);
    }

    /// <summary>⭐ CE-13303 — the garage's facts are its shipped template's: a 20 × 30 m deck, one 3 m storey under 1 m of earth. Also its placed name and its palette row.
    /// 🔴 Red-proof: the arm removed from <c>UndergroundFacts</c> ⇒ "Infantry tunnel" ⇒ red.</summary>
    [Fact]
    public void CE13303_TheUndergroundGarage_IsNamed_Offered_AndSaysItsTemplatesDeck()
    {
        var (what, size, wayIn) = GroundFeatureDetailsView.UndergroundFacts("underground-garage");
        Assert.Equal(("Underground garage", "20 × 30 m deck, floor 4 m down", "a 5 m vehicle ramp at 10° toward the heading"), (what, size, wayIn));

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "assets", "buildings", "underground-garage.building.json"))) dir = dir.Parent;
        Assert.NotNull(dir);
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "assets", "buildings", "underground-garage.building.json")));
        var corners = doc.RootElement.GetProperty("footprint").EnumerateArray().Select(p => (X: p[0].GetSingle(), Y: p[1].GetSingle())).ToList();
        Assert.Equal((20f, 30f), (corners.Max(c => c.X), corners.Max(c => c.Y)));
        Assert.Equal(GroundFeatureDetailsView.GarageDeckHeight, doc.RootElement.GetProperty("storeys")[0].GetProperty("height").GetSingle());

        Assert.Equal("Underground garage", Hrot.UI.Common.AddEntity.TerrainBirth.FeatureName((TerrainFeature.Ground, "underground-garage", Hrot.UI.Common.AddEntity.TerrainShape.Point)));
    }

    /// <summary>The frame: a dugout shows the Preset row with Dugout selected (Foxhole and Dugout enabled, the lines greyed) and the thin-roof effect row; a buried room shows NO Mode and NO Preset button and its Floor depth.</summary>
    [SkippableFact]
    public void CE3715_ADugoutShowsThePresetRowAndTheThinRoof_ABuriedRoomOnlyItsFacts()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var w = World();
        var dugout = Shape(w, "dugout", 0f, 100, Vector2.Zero, "Dugout", Square(1f));
        var room = Shape(w, "buried-room", 0f, 101, new Vector2(20f, 0f), "Buried room", Square(1f));
        var ctx = Flat();
        var view = new GroundFeatureDetailsView(() => w, () => ctx);
        using var frame = UiFrameHarness.Begin(460, 520);
        new EditorFontService().Initialize(1f, 1f);
        Entity shown = dugout;
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(440, 480));
            ImGui.Begin("Details — Ground 1##p5");
            view.Draw(Context(shown), "rail");
            ImGui.End();
        }
        frame.StepN(6, Draw);
        string? shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS");
        if (shots is { Length: > 0 }) { Directory.CreateDirectory(shots); frame.Screenshot(Path.Combine(shots, "ground-dugout-details.png")); }
        Assert.True(view.Rects.ContainsKey("mode:Dugout") && view.Rects.ContainsKey("mode:Foxhole") && view.Rects.ContainsKey("mode:Ditch"), "the Preset row, the dugout in it");
        Assert.False(view.Rects.ContainsKey("mode:Level to Z"));
        Assert.Contains(view.Effect, x => x.Text.StartsWith("thin roof — hides, stops nothing"));
        Assert.DoesNotContain(view.Effect, x => x.Text.Contains("overhead cover", StringComparison.OrdinalIgnoreCase));

        shown = room;
        frame.StepN(6, Draw);
        if (shots is { Length: > 0 }) frame.Screenshot(Path.Combine(shots, "ground-buried-room-details.png"));
        foreach (var k in new[] { "mode:Level to Z", "mode:Raise by dZ", "mode:Lower by dZ", "mode:Ditch", "mode:Anti-tank ditch", "mode:Foxhole", "mode:Dugout", "mode:Crater" })
            Assert.False(view.Rects.ContainsKey(k), k + " on a buried room");
        Assert.True(view.Rects.ContainsKey("value"), "a buried room's floor depth is editable");
    }

    /// <summary>
    /// ⭐ <c>CE-6568</c> step 1 — a buried room with too little earth over it is SHOWN in the Details view as a red line naming the shortfall (the expander's own rule), and a deep one is not.
    /// 🔴 Red-proof: <c>BuriedRefusal.Of</c> returning null ⇒ no line.
    /// </summary>
    [SkippableFact]
    public void CE6568_ABuriedRoomTooShallow_ShowsTheShortfallInRed()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var w = World();
        var shallow = Shape(w, "buried-room", 2.6f, 100, Vector2.Zero, "Shallow room", Square(1f));   // the room is 2.5 m tall: 0.1 m of earth
        var deep = Shape(w, "buried-room", 4.5f, 101, new Vector2(20f, 0f), "Deep room", Square(1f));
        var ctx = Flat();
        var view = new GroundFeatureDetailsView(() => w, () => ctx);
        using var frame = UiFrameHarness.Begin(460, 520);
        new EditorFontService().Initialize(1f, 1f);
        Entity shown = shallow;
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(440, 480));
            ImGui.Begin("Details — Ground 1##p6");
            view.Draw(Context(shown), "rail");
            ImGui.End();
        }
        frame.StepN(6, Draw);
        string? shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS");
        if (shots is { Length: > 0 }) { Directory.CreateDirectory(shots); frame.Screenshot(Path.Combine(shots, "ground-buried-room-refused.png")); }
        Assert.NotNull(view.Refusal);
        Assert.Contains("m of earth over its ceiling", view.Refusal);
        Assert.True(view.Rects.ContainsKey("refusal"), "the red line is drawn");

        shown = deep;
        frame.StepN(6, Draw);
        Assert.Null(view.Refusal);
        Assert.False(view.Rects.ContainsKey("refusal"));
    }

    /// <summary>
    /// The form in a REAL frame (Xvfb; a skip is not a pass): the Mode row in ONE row, the value under it, the Skirt read-out; the Effect rows say the area and the raise, what is kept out, that
    /// the shape is drawn over the older one, and the SUMO line — the mound in orange; a click on <i>Lower by dZ</i> lowers by the default 1 m in one step. A ditch shows its Preset row and cover
    /// rows. Shots under <c>HROT_RAIL_SHOTS</c> (never committed).
    /// </summary>
    [SkippableFact]
    public void TheForm_HasTheMockupsRowsAndEffect_AClickSwitchesTheMode_ADitchItsPresetAndCover()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var w = World();
        Shape(w, "raise", 1f, 50, new Vector2(5f, 0f), "Raise 1", Square(6f));            // an OLDER shape under this one
        var e = Shape(w, "raise", 5f, 100, Vector2.Zero, "Raised ground", Square(10f));
        var rec = new Recorder(); EditSteps.Install(w, rec);
        var ctx = Flat();
        var view = new GroundFeatureDetailsView(() => w, () => ctx);
        using var frame = UiFrameHarness.Begin(460, 520);
        new EditorFontService().Initialize(1f, 1f);
        Entity shown = e;
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(440, 480));
            ImGui.Begin("Details — Ground 1##p5");
            view.Draw(Context(shown), "rail");
            ImGui.End();
        }
        frame.StepN(6, Draw);
        string? shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS");
        if (shots is { Length: > 0 }) { Directory.CreateDirectory(shots); frame.Screenshot(Path.Combine(shots, "p5-ground-details.png")); }

        var r = new Dictionary<string, (Vector2 Min, Vector2 Max)>(view.Rects);
        Assert.Single(new[] { "mode:Level to Z", "mode:Raise by dZ", "mode:Lower by dZ", "mode:Crater" }.Select(k => (int)r[k].Min.Y).Distinct());
        Assert.True(r["mode:Level to Z"].Max.X <= r["mode:Raise by dZ"].Min.X && r["mode:Lower by dZ"].Max.X <= r["mode:Crater"].Min.X, "the four modes in the mockup's order");
        Assert.True(r["value"].Min.Y > r["mode:Raise by dZ"].Max.Y);
        Assert.Equal(r["value"].Min.X, r["mode:Level to Z"].Min.X, 2f);           // one value column
        var texts = view.Effect.Select(x => x.Text).ToList();
        Assert.Equal(new[]
        {
            "no road reached", "area 400 m² · raised 5.0 m", "kept out: 0 houses + skirt · 0 road corridors",
            "drawn over Raise 1 — the newest wins (V-28)", "SUMO net re-elevated at save (our roads follow now)",
        }, texts);
        var shot = Raylib.LoadImageFromScreen();
        try
        {
            var m = r["effect:1"];
            Assert.True(Count(shot, new Vector2(10, m.Min.Y - 2), new Vector2(m.Min.X, m.Max.Y + 2), IconPalette.Orange) >= 6, "the area row carries the mound in orange");
        }
        finally { Raylib.UnloadImage(shot); }

        var lower = r["mode:Lower by dZ"];
        Click(frame, Draw, (lower.Min + lower.Max) * 0.5f);
        Assert.Equal("lower", w.GetComponentRO<TerrainFeature>(e).Template.ToString());
        Assert.Equal(TerrainBirth.DefaultLower, w.GetComponentRO<TerrainFeature>(e).Pad);
        Assert.Equal(2, rec.Log.Count);
        frame.StepN(3, Draw);
        Assert.Equal("area 400 m² · lowered 1.0 m", view.Effect[1].Text);

        // a ditch: the Preset row (the Foxhole greyed for a line), the cover and vehicle rows
        shown = Shape(w, "ditch", 0f, 200, new Vector2(0f, 60f), "Ditch", new Vector2(-30f, 0f), new Vector2(34f, 0f));
        frame.StepN(6, Draw);
        if (shots is { Length: > 0 }) frame.Screenshot(Path.Combine(shots, "p6-ditch-details.png"));
        r = new Dictionary<string, (Vector2 Min, Vector2 Max)>(view.Rects);
        Assert.Single(new[] { "mode:Ditch", "mode:Anti-tank ditch", "mode:Foxhole" }.Select(k => (int)r[k].Min.Y).Distinct());
        Assert.Equal(new[]
        {
            "cover: crouch along both banks", "vehicles: wheeled closed · tracked closed", "infantry passes (a small cost)", "crosses no road", "64 m · 2 vertices · newest on top",
        }, view.Effect.Select(x => x.Text).ToArray());
    }

    private static void Pos(float x, float y) { ImGui.GetIO().AddMousePosEvent(x, y); Raylib.SetMousePosition((int)Math.Round(x), (int)Math.Round(y)); }

    private static void Click(UiFrameSession frame, Action draw, Vector2 at)
    {
        frame.Step(() => { Pos(at.X, at.Y); draw(); });
        frame.Step(() => { Pos(at.X, at.Y); ImGui.GetIO().AddMouseButtonEvent(0, true); draw(); });
        frame.Step(() => { Pos(at.X, at.Y); ImGui.GetIO().AddMouseButtonEvent(0, false); draw(); });
        frame.Step(() => { Pos(5, 5); draw(); });
        frame.Step(draw);
    }

    private static int Count(Image image, Vector2 min, Vector2 max, Vector4 c, int tol = 10)
    {
        int n = 0, r = (int)Math.Round(c.X * 255), g = (int)Math.Round(c.Y * 255), b = (int)Math.Round(c.Z * 255);
        for (int y = Math.Max(0, (int)min.Y); y < (int)max.Y && y < image.Height; y++)
            for (int x = Math.Max(0, (int)min.X); x < (int)max.X && x < image.Width; x++)
            {
                var p = Raylib.GetImageColor(image, x, y);
                if (Math.Abs(p.R - r) <= tol && Math.Abs(p.G - g) <= tol && Math.Abs(p.B - b) <= tol) n++;
            }
        return n;
    }
}

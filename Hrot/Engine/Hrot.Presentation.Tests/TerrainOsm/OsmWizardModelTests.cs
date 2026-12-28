using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Hrot.Terrain.Osm;
using Hrot.UI.Common.TerrainOsm;
using Xunit;

namespace Hrot.Presentation.Tests.TerrainOsm;

/// <summary>
/// ⭐ CE-4375 W-4 ① — the wizard's STATE MACHINE (OSM §6b stateDiagram), headless, over the W-2 fakes. Each test walks one edge of the diagram and asserts what the footer would
/// offer (<see cref="OsmWizardModel.PrimaryRefusal"/>), so a mis-wired transition fails here before any frame is drawn.
/// </summary>
public sealed class OsmWizardModelTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "osm-wizard-" + Guid.NewGuid().ToString("N"));
    private readonly FakeOsmPipeline _pipeline = new();
    private readonly FakeTerrainImporter _importer = new();

    public OsmWizardModelTests() { Directory.CreateDirectory(_root); _importer.Root = Path.Combine(_root, "terrain"); }
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { } }

    private OsmWizardModel Model(bool importer = true, bool pipeline = true) => new(new OsmWizardServices(
        pipeline ? _pipeline : null, new FakeTileSource(), new FakePlaceSearch(), importer ? _importer : null,
        Path.Combine(_root, "terrain"), Path.Combine(_root, "input")));

    private static void PumpUntil(OsmWizardModel m, Func<bool> done, int ms = 5000)
    {
        var sw = Stopwatch.StartNew();
        while (!done())
        {
            if (sw.ElapsedMilliseconds > ms) throw new TimeoutException("the wizard did not reach the state");
            m.Pump(); Thread.Sleep(5);
        }
    }

    /// <summary>The Area step: no box ⇒ Next refused with words; a box over 6 km ⇒ ALLOWED with one amber recommendation (R-5082); a box no 1 m grid holds ⇒ refused;
    /// the fake place's box ⇒ Next goes to Options. 🔴 Red-proof: <c>BoxRefusal</c> takes any finding, not only a hard one ⇒ the 7 km box is refused.</summary>
    [Fact]
    public void Area_NeedsABox_Over6KmIsOnlyARecommendation_ThenNextGoesToOptions()
    {
        var m = Model();
        Assert.Equal(OsmWizardStep.Area, m.Step);
        Assert.NotNull(m.PrimaryRefusal);
        Assert.False(m.Primary());

        m.SetBox(WebMercator.BoxAround(OsmFakeWorld.Lat, OsmFakeWorld.Lon, 7000, 3000));
        var f = Assert.Single(m.Findings);
        Assert.Equal(AreaSeverity.Recommendation, f.Severity);
        Assert.Contains("over 6 × 6 km at 1 m", f.Text);
        Assert.Null(m.PrimaryRefusal);

        m.SetBox(WebMercator.BoxAround(OsmFakeWorld.Lat, OsmFakeWorld.Lon, 9000, 9000));
        Assert.NotNull(m.PrimaryRefusal);
        Assert.False(m.Primary());

        m.SetBox(OsmFakeWorld.Box);
        Assert.Equal(4800, m.BoxWidthM, 0);
        Assert.Equal(3500, m.BoxHeightM, 0);
        Assert.Empty(m.Findings);
        Assert.Null(m.PrimaryRefusal);
        Assert.True(m.Primary());
        Assert.Equal(OsmWizardStep.Options, m.Step);
    }

    /// <summary>One box alone is a dense 1 m terrain: Preview and Import get a dense <see cref="OsmArea"/> of that box — today's result.
    /// 🔴 Red-proof: the preview calls the <c>GeoBox</c> overload ⇒ the pipeline never sees an area.</summary>
    [Fact]
    public void OneBoxAlone_IsDense_AndPreviewAndImportGetTheArea()
    {
        var m = Model();
        m.SetBox(OsmFakeWorld.Box);
        Assert.True(m.Area!.IsDense);
        Assert.Empty(m.Findings);
        m.Primary(); m.Name = "kolin"; m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        Assert.True(_pipeline.LastArea!.IsDense);
        Assert.Equal(OsmFakeWorld.Box, _pipeline.LastArea.Outer);

        _pipeline.LastArea = null;
        m.Primary();
        PumpUntil(m, () => m.ImportState == OsmRunState.Done);
        Assert.True(_pipeline.LastArea!.IsDense);
        Assert.Equal(OsmFakeWorld.Box, _pipeline.LastArea.Outer);
    }

    // PLAN_Build_OSM_Coarse_Insets §4 — Štěchovice + Hradištko
    private static readonly GeoBox CoarseArea = new(49.846, 14.400, 49.874, 14.416);
    private static readonly GeoBox Stechovice = new(49.8497, 14.4034, 49.8523, 14.4076);
    private static readonly GeoBox Hradistko = new(49.8676, 14.4070, 49.8702, 14.4112);

    /// <summary>A coarse area with two insets: no findings, ≈ 0.5 km² of 1 m ground, and Preview and Import get both insets; the preview's building count enters the estimate.
    /// 🔴 Red-proofs: <c>Recompute</c> building the area without its insets; no <c>Recompute</c> when the preview lands.</summary>
    [Fact]
    public void AnAreaWithInsets_IsEstimated_AndPreviewAndImportGetThem()
    {
        var m = Model();
        m.SetBox(CoarseArea);
        m.AddInset(Stechovice, "stechovice");
        m.AddInset(Hradistko, "hradistko");
        Assert.Empty(m.Findings);
        Assert.False(m.Area!.IsDense);
        Assert.InRange(m.Estimate.FineKm2, 0.45, 0.55);
        double before = m.Estimate.LoadGb;

        Assert.True(m.Primary()); m.Name = "stechovice"; Assert.True(m.Primary());
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        Assert.Equal(new[] { "stechovice", "hradistko" }, _pipeline.LastArea!.Insets.Select(i => i.Name));
        Assert.Equal(CoarseArea, _pipeline.LastArea.Outer);
        Assert.True(m.Preview!.Counts.Buildings > 0);
        Assert.True(m.Estimate.LoadGb > before, "the previewed buildings are in the estimate");

        _pipeline.LastArea = null;
        m.Primary();
        PumpUntil(m, () => m.ImportState == OsmRunState.Done);
        Assert.Equal(2, _pipeline.LastArea!.Insets.Count);
    }

    /// <summary>Two insets 150 m apart ⇒ a hard finding naming the second, Next greyed with it; Merge ⇒ one inset (the first's name), the finding gone.
    /// 🔴 Red-proofs: <c>MergeInsets</c> keeping the first box instead of the union; <c>FirstHard</c> dropping the name.</summary>
    [Fact]
    public void InsetsTooClose_GreyNext_AndMergeFixesIt()
    {
        var m = Model();
        m.SetBox(CoarseArea);
        m.AddInset(Stechovice, "stechovice");
        var near = new GeoBox(Stechovice.North + 150 / 111320.0, Stechovice.West, Stechovice.North + 450 / 111320.0, Stechovice.East);
        m.AddInset(near, "near");

        var f = Assert.Single(m.Findings);
        Assert.Equal((AreaSeverity.Hard, "near"), (f.Severity, f.Who));
        Assert.Equal("near: " + f.Text, m.PrimaryRefusal);
        Assert.Contains("needs 200 m", m.PrimaryRefusal);
        Assert.False(m.Primary());

        m.MergeInsets(0, 1);
        var merged = Assert.Single(m.Insets);
        Assert.Equal("stechovice", merged.Name);
        Assert.Equal(new GeoBox(Stechovice.South, Stechovice.West, near.North, Stechovice.East), merged.Box);
        Assert.Equal(0, m.SelectedInset);
        Assert.Empty(m.Findings);
        Assert.Null(m.PrimaryRefusal);
        Assert.True(m.Primary());
    }

    /// <summary>An inset outside the area is hard; an inset over 6 km in a large coarse area (too large to be a dense terrain) is only amber, and Next stays.
    /// 🔴 Red-proof: the pipeline's one-box refusal applied to a coarse area too ⇒ the 20 km area is refused.</summary>
    [Fact]
    public void AnInsetOutsideIsHard_AnInsetOver6KmIsOnlyARecommendation()
    {
        var m = Model();
        m.SetBox(CoarseArea);
        m.AddInset(new GeoBox(49.850, 14.420, 49.853, 14.424), "far");
        Assert.Contains(m.Findings, f => f.Who == "far" && f.Severity == AreaSeverity.Hard && f.Text == "outside the area");
        Assert.Equal("far: outside the area", m.PrimaryRefusal);

        m.RemoveInset(0);
        m.SetBox(WebMercator.BoxAround(50.0, 15.15, 20000, 20000));
        m.AddInset(WebMercator.BoxAround(50.0, 15.15, 7000, 7000), "town");
        var only = Assert.Single(m.Findings);
        Assert.Equal((AreaSeverity.Recommendation, "town"), (only.Severity, only.Who));
        Assert.Null(m.PrimaryRefusal);
        Assert.True(m.Primary());
    }

    /// <summary>The inset edits: automatic names stay unique, a duplicate name is a finding, a moved box and the coarse cell are re-estimated, and the selection follows.
    /// 🔴 Red-proofs: the automatic name from the inset count ⇒ a repeated name; <c>RemoveInset</c> leaving the selection index.</summary>
    [Fact]
    public void InsetEdits_KeepNamesUnique_AndRecompute()
    {
        var m = Model();
        m.SetBox(CoarseArea);
        m.AddInset(Stechovice);
        m.AddInset(Hradistko);
        m.RemoveInset(0);
        Assert.Equal(0, m.SelectedInset);
        m.AddInset(Stechovice);
        Assert.Equal(new[] { "inset-2", "inset-1" }, m.Insets.Select(i => i.Name));
        Assert.Equal(1, m.SelectedInset);

        m.RenameInset(1, "inset-2");
        Assert.Equal("inset-2: two insets have this name", m.PrimaryRefusal);
        m.RenameInset(1, "stechovice");
        Assert.Null(m.PrimaryRefusal);

        double fine = m.Estimate.FineKm2;
        m.SetInsetBox(1, new GeoBox(Stechovice.South, Stechovice.West, Stechovice.North + 0.002, Stechovice.East));
        Assert.True(m.Estimate.FineKm2 > fine);

        double disk = m.Estimate.DiskMb;
        m.SetOuterCell(50);
        Assert.Equal(50, m.Area!.OuterCellM);
        Assert.True(m.Estimate.DiskMb < disk);
        Assert.Throws<ArgumentOutOfRangeException>(() => m.SetOuterCell(15));
    }

    /// <summary>A picked search result is a new inset with the Inset tool, the area's box otherwise. 🔴 Red-proof: <c>PickResult</c> ignoring the tool.</summary>
    [Fact]
    public void PickResult_WithTheInsetTool_AddsAnInset()
    {
        var m = Model();
        m.SetBox(WebMercator.BoxAround(OsmFakeWorld.Lat, OsmFakeWorld.Lon, 12000, 12000));
        m.Tool = AreaTool.Inset;
        var area = m.Box;
        m.SearchText = "Kolín"; m.RunSearch(); PumpUntil(m, () => m.SearchResults.Count > 0);
        var box = m.PickResult(0);
        Assert.Equal(area, m.Box);
        Assert.Equal(box, Assert.Single(m.Insets).Box);
        Assert.Null(m.PrimaryRefusal);
    }

    /// <summary>Findings and the estimate are recomputed on a change, never by the frame's pump. 🔴 Red-proof: <c>Pump</c> calling <c>Recompute</c>.</summary>
    [Fact]
    public void Findings_AreNotRecomputedPerPump()
    {
        var m = Model();
        m.SetBox(CoarseArea);
        m.AddInset(Stechovice);
        var findings = m.Findings; var area = m.Area;
        for (int i = 0; i < 3; i++) m.Pump();
        Assert.Same(findings, m.Findings);
        Assert.Same(area, m.Area);
    }

    /// <summary>The search (C-6): results land on a Pump (never the frame waiting); picking one sets the place's box, and a place with no box gets a 2 km box round it.</summary>
    [Fact]
    public void Search_LandsOnAPump_AndPickingAResultSetsItsBox()
    {
        var m = Model();
        m.SearchText = "Kolín";
        m.RunSearch();
        PumpUntil(m, () => m.SearchResults.Count > 0);
        Assert.Equal(3, m.SearchResults.Count);
        Assert.Equal(("Kolín", "town, Central Bohemia, Czechia"), OsmTerrainWizardWindow.SplitPlace(m.SearchResults[0].Name));

        var box = m.PickResult(0);
        Assert.Equal(OsmFakeWorld.Box, box);
        Assert.Empty(m.SearchResults);

        m.SearchText = "Kolín"; m.RunSearch(); PumpUntil(m, () => m.SearchResults.Count > 0);
        m.PickResult(1);   // a 30 × 25 km district ⇒ taken whole (R-5082): too large for 1 m alone, fine as a coarse area with an inset
        Assert.InRange(m.BoxWidthM, 29900, 30100);
        Assert.NotNull(m.BoxRefusal);
        m.AddInset(WebMercator.BoxAround(50.0, 15.15, 1000, 1000));
        Assert.Null(m.BoxRefusal);
        m.RemoveInset(0);

        m.SearchText = "Kolín"; m.RunSearch(); PumpUntil(m, () => m.SearchResults.Count > 0);
        m.PickResult(2);   // no box ⇒ 2 km round it
        Assert.InRange(m.BoxWidthM, 1990, 2010);
    }

    /// <summary>⭐ CE-4383 (measured live on Windows, 2026-11-10: "no result for Kolín" while Nominatim answered) — <see cref="OsmWizardModel.Searching"/> stays true until a Pump
    /// LANDS the answer, so a caller that pumps while it is searching always sees the results. 🔴 Red-proof (compiles): <c>Searching</c> back to
    /// <c>_searchTask is { IsCompleted: false }</c> ⇒ false before the Pump, with no results.</summary>
    [Fact]
    public void Search_IsStillSearching_UntilAPumpLandsTheAnswer()
    {
        var m = Model();
        m.SearchText = "Kolín";
        m.RunSearch();
        for (int i = 0; i < 200; i++) Thread.Sleep(5);   // the worker has long finished; no Pump yet
        Assert.True(m.Searching, "the answer has not landed yet, so the model is still searching");
        Assert.Empty(m.SearchResults);
        m.Pump();
        Assert.False(m.Searching);
        Assert.Equal(3, m.SearchResults.Count);
    }

    /// <summary>Options (C-9): the name is a folder name; an existing terrain needs Replace, and the scenarios that use it are listed.
    /// 🔴 Red-proof: drop the <c>NameExists &amp;&amp; !Replace</c> clause ⇒ Preview is offered over an existing terrain.</summary>
    [Fact]
    public void Options_TheNameIsAFolderName_AndAnExistingTerrainNeedsReplace()
    {
        var m = Model();
        m.SetBox(OsmFakeWorld.Box); m.Primary();
        Assert.Equal("a terrain needs a name", m.PrimaryRefusal);
        m.Name = "kolin/east";
        Assert.Contains("folder name", m.PrimaryRefusal);
        m.Name = "kolin";
        Assert.Null(m.PrimaryRefusal);
        Assert.Equal("assets/terrain/kolin/", m.SavedAs);

        Directory.CreateDirectory(Path.Combine(_root, "terrain", "kolin"));
        _importer.Users["kolin"] = new[] { "patrol-1", "convoy" };
        Assert.True(m.NameExists);
        Assert.Equal(new[] { "patrol-1", "convoy" }, m.ScenariosUsingName);
        Assert.Contains("Replace", m.PrimaryRefusal);
        m.Replace = true;
        Assert.Null(m.PrimaryRefusal);

        m.IncludeTrees = false; m.StoreyHeight = 3.5; m.DefaultStoreys = 3;
        var o = m.Options;
        Assert.False(o.Trees); Assert.True(o.Buildings); Assert.Equal(3.5, o.StoreyHeight); Assert.Equal(3, o.DefaultStoreys); Assert.Equal("kolin", o.Name);
    }

    /// <summary>Preview (C-10 … C-13): running ⇒ Import refused with words and the held progress shown; done ⇒ the fake place; Refused ⇒ Import greyed; a failure names the stage and Retry runs again.
    /// Back from a running preview CANCELS it (the token).</summary>
    [Fact]
    public void Preview_RunsOnAWorker_TheVerdictGatesImport_AndAFailureCanBeRetried()
    {
        var m = Model();
        m.SetBox(OsmFakeWorld.Box); m.Primary(); m.Name = "kolin";
        _pipeline.Hold = true;
        Assert.True(m.Primary());
        Assert.Equal(OsmWizardStep.Preview, m.Step);
        PumpUntil(m, () => m.PreviewProgress.Stage == OsmStage.Buildings);
        Assert.Equal(OsmRunState.Running, m.PreviewState);
        Assert.Equal("the preview is still being made", m.PrimaryRefusal);

        m.Back();   // ⇒ cancelled
        Assert.Equal(OsmWizardStep.Options, m.Step);
        Assert.True(_pipeline.LastToken.IsCancellationRequested);

        _pipeline.Hold = false;
        _pipeline.Verdict = BudgetVerdict.Refused; _pipeline.VerdictReason = "3.4× the tuned buildings";
        m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        Assert.Equal(OsmFakeWorld.Buildings.Count, m.Preview!.Buildings.Count);
        Assert.Equal("too heavy for HROT — pick a smaller box", m.PrimaryRefusal);
        Assert.False(m.Primary());

        _pipeline.Verdict = BudgetVerdict.Ok; _pipeline.FailPreviewWith = "Overpass answered 429";
        m.Back(); m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Failed);
        Assert.Contains("Overpass answered 429", m.Failure);
        Assert.Equal("the preview failed — Retry", m.PrimaryRefusal);

        _pipeline.FailPreviewWith = null;
        m.Retry();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        Assert.Null(m.PrimaryRefusal);
        Assert.Equal(3, _pipeline.PreviewCalls - 1);   // held+cancelled, refused, failed, retried = 4 calls
    }

    /// <summary>The budget bar's scale (C-13): 1× at ⅓, 2× at ⅔ (green ends), 3× at ⅚ (amber ends), full past 4×.</summary>
    [Fact]
    public void TheBudgetBar_PutsTheMarksWhereTheMockupDrawsThem()
    {
        Assert.Equal(1 / 3.0, OsmWizardModel.BarPosition(1), 6);
        Assert.Equal(2 / 3.0, OsmWizardModel.BarPosition(2), 6);
        Assert.Equal(5 / 6.0, OsmWizardModel.BarPosition(3), 6);
        Assert.Equal(1.0, OsmWizardModel.BarPosition(9), 6);
        Assert.Equal(0.0, OsmWizardModel.BarPosition(0), 6);
    }

    /// <summary>Import (C-14): the stages advance from the pipeline's progress, the importer runs after the input set, the folder is offered.
    /// Cancel mid-run stops it (the token), resets the stages and goes back to Preview — and its late answer is ignored.</summary>
    [Fact]
    public void Import_RunsTheStages_ThenTheImporter_AndCancelGoesBackToPreview()
    {
        var m = Model();
        m.SetBox(OsmFakeWorld.Box); m.Primary(); m.Name = "kolin"; m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);

        _pipeline.Hold = true;
        Assert.True(m.Primary());
        Assert.Equal(OsmWizardStep.Import, m.Step);
        PumpUntil(m, () => m.Stages[4].State == OsmRunState.Running);
        Assert.All(m.Stages.Take(4), s => Assert.Equal(OsmRunState.Done, s.State));
        Assert.Equal(0.62, m.Stages[4].Fraction, 2);
        Assert.Equal("Buildings — 880 of 1 412", m.Stages[4].Produced);
        Assert.Equal(OsmRunState.Idle, m.Stages[5].State);

        Assert.False(m.Cancel());   // Import ⇒ back to Preview, the window stays open
        Assert.Equal(OsmWizardStep.Preview, m.Step);
        Assert.True(_pipeline.LastToken.IsCancellationRequested);
        Assert.All(m.Stages, s => Assert.Equal(OsmRunState.Idle, s.State));

        _pipeline.Hold = false;
        m.Primary();
        PumpUntil(m, () => m.ImportState == OsmRunState.Done);
        Assert.All(m.Stages, s => Assert.Equal(OsmRunState.Done, s.State));
        Assert.Equal(1, _importer.Calls);
        Assert.Equal(Path.Combine(_root, "terrain", "kolin"), m.TerrainFolder);
        Assert.Equal(Path.Combine(_root, "input", "kolin"), m.InputSetFolder);
        Assert.True(m.Cancel());   // done ⇒ Close closes
    }

    /// <summary>No importer composed (the importer is the backend's): the run ends at the input set — "Import into HROT" stays not done, and the folder offered is the input set's.</summary>
    [Fact]
    public void Import_WithoutAnImporter_EndsAtTheInputSet()
    {
        var m = Model(importer: false);
        m.SetBox(OsmFakeWorld.Box); m.Primary(); m.Name = "kolin"; m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        m.Primary();
        PumpUntil(m, () => m.ImportState == OsmRunState.Done);
        Assert.Null(m.TerrainFolder);
        Assert.Equal(Path.Combine(_root, "input", "kolin"), m.InputSetFolder);
        Assert.NotEqual(OsmRunState.Done, m.Stages[^1].State);
        Assert.True(File.Exists(Path.Combine(m.InputSetFolder!, "manifest.json")));
    }

    /// <summary>⭐ <c>CE-4409</c> — a stage that went on without its part (no roads) reports a WARNING: the import still ends Done, the terrain is made, and the model holds the warning to show with it
    /// (🔒 user: <i>"if sumo roadnet fails, it shouldn't fail the whole import"</i>); a new import starts without the old warning. 🔴 Red-proof (compiles): <c>OnStage</c> ignoring <c>Warning</c> ⇒ red.</summary>
    [Fact]
    public void Import_WithARoadWarning_StillDone_AndKeepsTheWarning()
    {
        _pipeline.WarnWith = "No roads were imported — netconvert failed (exit 1): SUMO_HOME is not set properly";
        var m = Model();
        m.SetBox(OsmFakeWorld.Box); m.Primary(); m.Name = "kolin"; m.Primary();
        PumpUntil(m, () => m.PreviewState == OsmRunState.Done);
        m.Primary();
        PumpUntil(m, () => m.ImportState == OsmRunState.Done);
        Assert.Equal(Path.Combine(_root, "terrain", "kolin"), m.TerrainFolder);
        Assert.Equal(new[] { _pipeline.WarnWith }, m.Warnings);
    }

    /// <summary>W-3: the menu is greyed with what is missing — no pipeline, or no way to pick a place (neither tiles nor search).</summary>
    [Fact]
    public void WithoutAPipeline_TheMenuIsGreyedWithItsReason()
    {
        var window = new OsmTerrainWizardWindow(() => new OsmWizardServices(null, null, null, null, _root, _root));
        Assert.Equal("the pipeline is not built yet", window.DisabledReason);
        var blind = new OsmTerrainWizardWindow(() => new OsmWizardServices(_pipeline, null, null, null, _root, _root));
        Assert.Equal("the map tiles and the place search are not built yet", blind.DisabledReason);   // a pipeline, but no way to pick a place
        var withMap = new OsmTerrainWizardWindow(() => new OsmWizardServices(_pipeline, new FakeTileSource(), null, null, _root, _root));
        Assert.Null(withMap.DisabledReason);
    }

    /// <summary>The note severity (⚠ the contract's warnings carry none): dropped / refused / failed / skipped are warnings, the rest information.</summary>
    [Fact]
    public void NoteSeverity_ComesFromItsWords()
    {
        Assert.True(OsmTerrainWizardWindow.IsWarning("9 shapes dropped (< 12 m² or too thin)"));
        Assert.False(OsmTerrainWizardWindow.IsWarning("512 buildings: storeys from their type"));
        Assert.Equal("1 412", OsmTerrainWizardWindow.Num(1412));
        Assert.Equal("31 400", OsmTerrainWizardWindow.Num(31400));
    }

    /// <summary>W-2's fake tiles are real PNGs of the fake place (the raylib upload path is exercised by the frame rails).</summary>
    [Fact]
    public void TheFakeTiles_ArePngs()
    {
        var (x, y) = WebMercator.ToPixel(OsmFakeWorld.Lat, OsmFakeWorld.Lon, 14);
        var png = new FakeTileSource().GetTileAsync(14, (int)(x / 256), (int)(y / 256), CancellationToken.None).GetAwaiter().GetResult();
        Assert.NotNull(png);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png!.Take(4).ToArray());
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Presentation.Fonts;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Tkb;
using Hrot.Editor.AiShared.Selection;
using Hrot.Editor.AiShared.Shell;
using Hrot.Editor.AiShared.Variables;
using Hrot.Editor.AiShared.Windows;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using ImGuiNET;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐ <c>CE-13305</c> (docs/DESIGN_Add_Entity_Picker.md §2l LP-5) — the Station Details view: offered for a station post; its service, one stock row per type (the count editable, one undo step) and a hospital's beds.
/// The frame test SKIPS without a display (<c>xvfb-run -a</c>).
/// </summary>
public sealed class StationDetailsViewTests
{
    private sealed class Recorder : IEditStepRecorder
    {
        public readonly List<string> Log = new();
        public void Begin(EntityRepository repo, string label) => Log.Add("begin " + label);
        public void End(EntityRepository repo) => Log.Add("end");
        public void Cancel(EntityRepository repo) => Log.Add("cancel");
    }

    private static (EntityRepository World, Entity Post) World()
    {
        var tkb = new TkbDatabase();
        NedTkbCatalog.RegisterAll(tkb);
        var w = new EntityRepository();
        w.RegisterComponent<TkbIdentity>();
        w.RegisterComponent<DroneStock>();
        w.SetSingletonManaged<ITkbDatabase>(tkb);
        var e = w.CreateEntity();
        w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Station_Hospital });
        var stock = default(DroneStock);
        stock.Set(0, TkbEntityTypes.Truck_Ambulance, 4);
        stock.Set(1, TkbEntityTypes.Heli_AirAmbulance, 1);
        w.AddComponent(e, stock);
        return (w, e);
    }

    private static DetailsContext Context(Entity e) => new(SelectionOrigin.Unknown, Array.Empty<IAssetSubSelection>(), new[] { e }, null, "Scenario", VariableRunState.Planning);

    [Fact]
    public void TheTab_IsOfferedForAStationOnly_AndAStockWriteIsOneStep()
    {
        var (w, e) = World();
        var other = w.CreateEntity();
        var d = StationDetailsViewDescriptor.For(() => w);
        Assert.Equal("Station", d.Title);
        Assert.True(d.AppliesTo(Context(e)));
        Assert.False(d.AppliesTo(Context(other)));

        var rec = new Recorder(); EditSteps.Install(w, rec);
        StationDetailsView.SetStock(w, e, 0, 6);
        Assert.Equal((TkbEntityTypes.Truck_Ambulance, (ushort)6), (w.GetComponentRO<DroneStock>(e).Type0, w.GetComponentRO<DroneStock>(e).Count0));
        Assert.Equal(new[] { "begin Set station stock", "end" }, rec.Log);
    }

    [SkippableFact]
    public void TheForm_DrawsServiceStockAndBeds_InOneColumn()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (w, e) = World();
        var view = new StationDetailsView(() => w);
        using var frame = UiFrameHarness.Begin(460, 320);
        new EditorFontService().Initialize(1f, 1f);
        void Draw()
        {
            ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGui.SetNextWindowSize(new Vector2(440, 280));
            ImGui.Begin("Details — hospital-1##st");
            view.Draw(Context(e), "rail");
            ImGui.End();
        }
        frame.StepN(6, Draw);
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) { Directory.CreateDirectory(dir); frame.Screenshot(Path.Combine(dir, "station-details.png")); }
        var r = new Dictionary<string, (Vector2 Min, Vector2 Max)>(view.Rects);
        foreach (var k in new[] { "service", "stock0", "stock1", "beds0", "beds1", "beds2" }) Assert.True(r.ContainsKey(k), $"the form drew '{k}'");
        Assert.True(Math.Abs(r["service"].Min.X - r["stock0"].Min.X) < 4f && Math.Abs(r["stock0"].Min.X - r["beds2"].Min.X) < 4f, "one value column");
        Assert.True(r["service"].Min.Y < r["stock0"].Min.Y && r["stock1"].Min.Y < r["beds0"].Min.Y, "service, stock, beds");
    }
}

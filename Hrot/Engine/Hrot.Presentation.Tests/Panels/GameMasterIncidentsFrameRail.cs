using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.Presentation.Windows;
using Hrot.UI.Common.Rules;
using ImGuiNET;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-13428 (docs/DESIGN_Scenario_Macros.md §1.1, mockup docs/UX/instructor-injects-visual.svg) — <b>Window ▸ Game master ▸ Insert an incident
/// in a REAL ImGui frame</b>: the six incident buttons in rows of three, one height, one width, the columns aligned (the mockup's grid); a click on
/// <i>Car bomb</i> fills the form with InsertMacro; outside a running exercise the row is greyed with the reason. Screenshots are evidence
/// (<c>HROT_RAIL_SHOTS</c>), never compared. 🔴 Red-proof (compiles): the buttons drawn without a width ⇒ the widths differ ⇒ red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class GameMasterIncidentsFrameRail : IDisposable
{
    private readonly EntityRepository _world = new();
    public GameMasterIncidentsFrameRail() => _world.RegisterComponent<ObjectiveStatus>();
    public void Dispose() => _world.Dispose();

    private static string ShotPath(string name)
    {
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-gm-rail");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, name);
    }

    private static readonly (string, string, string)[] Six =
    {
        ("inject/street-fight", "Street fight", ""), ("inject/traffic-accident", "Traffic accident", ""), ("inject/incident-bomb", "Bomb", ""),
        ("inject/incident-car-bomb", "Car bomb", "a parked car with a charge"), ("inject/incident-ram-then-blast", "Ram then blast", ""), ("inject/civilian-car", "Civilian car", ""),
    };

    [SkippableFact]
    public void CE13428_TheIncidentsRow_IsAGridOfSix_AClickFillsTheForm_AndOutsideARunItIsGreyedWithTheReason()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string? run = null;
        var window = new GameMasterWindow(() => _world, "rail_gm", "Scenario", Vector4.One,
            new RuleEditorServices(() => null, () => null, (_, _, _) => true, new Hrot.Presentation.Edits.EditHistory(), _ => Array.Empty<RuleJournalEntry>()),
            createOneShot: _ => true)
        { RunRefusal = () => run, Incidents = () => Six };
        using var frame = UiFrameHarness.Begin(600, 480);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() =>
                {
                    input?.Invoke(ImGui.GetIO());
                    ImGui.SetNextWindowPos(new Vector2(0, 0)); ImGui.SetNextWindowSize(new Vector2(600, 480));
                    ImGui.Begin("Game master", ImGuiWindowFlags.NoCollapse);
                    window.DrawContent();
                    ImGui.End();
                });
        }
        Step(null, 5);
        var b = window.DrawnIncidents;
        Assert.Equal(Six.Select(x => x.Item2), b.Select(x => x.Label));
        Assert.All(b, x => Assert.Equal(b[0].Max.Y - b[0].Min.Y, x.Max.Y - x.Min.Y, 1));     // one height
        Assert.All(b, x => Assert.Equal(b[0].Max.X - b[0].Min.X, x.Max.X - x.Min.X, 1));     // one width
        for (int i = 3; i < 6; i++) Assert.Equal(b[i - 3].Min.X, b[i].Min.X, 1);               // the columns line up
        Assert.Equal(b[0].Min.Y, b[2].Min.Y, 1); Assert.True(b[3].Min.Y > b[0].Max.Y - 0.5f);  // rows of three
        frame.Screenshot(ShotPath("gm-incidents-a-running.png"));

        var car = b[3]; var at = (car.Min + car.Max) / 2f;
        void Pos(ImGuiIOPtr io) { io.AddMousePosEvent(at.X, at.Y); Raylib.SetMousePosition((int)Math.Round(at.X), (int)Math.Round(at.Y)); }
        Step(Pos, 2);
        Step(io => { Pos(io); io.AddMouseButtonEvent(0, true); });
        Step(Pos);
        Step(io => { Pos(io); io.AddMouseButtonEvent(0, false); });
        Step(null, 2);
        Assert.Equal("InsertMacro", window.Step?.Act);
        Assert.Equal("inject/incident-car-bomb", (string?)window.Step!.Args!["Macro"]);
        Step(null, 3);
        frame.Screenshot(ShotPath("gm-incidents-a-filled.png"));

        run = "no exercise is running - the game master acts on a Live run";
        Step(null, 3);
        Assert.Equal(run, window.Refusal());
        frame.Screenshot(ShotPath("gm-incidents-b-refused.png"));
    }
}

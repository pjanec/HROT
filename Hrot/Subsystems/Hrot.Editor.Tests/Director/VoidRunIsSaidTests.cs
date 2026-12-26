using System.IO;
using System.Text.Json.Nodes;
using Hrot.Editor.Director;
using Xunit;

namespace Hrot.Editor.Tests.Director;

/// <summary>
/// ⭐⭐ <c>CE-15004</c> (asked for by aero, `2026-12-25`, in <c>NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness</c> §3 ②) — a run that produced
/// NOTHING says <b>VOID</b>, not <c>failed</c>. ⛔ The old line read <c>'x: failed — 0 steps, sim 0 s'</c>, and that has been misread as a scenario
/// defect by three lanes (aero's note: tutorial called `ab-c130-heavy-drop-raid` RED when it was void; `tut-15-the-sortie` the same) — drone discarded
/// three of its own naval runs with the same shape. ⚠ The exit code is UNCHANGED: a void run is still not a pass.
/// 🔴 Red-proof: drop the `void` arm of <c>PrintItem</c> ⇒ ① fails (the line says `failed`, never VOID).
/// </summary>
public sealed class VoidRunIsSaidTests
{
    private static JsonObject Item(long steps, string? problem) => new()
    {
        ["scenario"] = "demos/naval/nv-wade-ashore",
        ["status"] = "failed",
        ["steps"] = steps,
        ["simEnd"] = 0,
        ["wallSeconds"] = 243.5,
        ["void"] = CommandLineVerify.IsVoid(steps, problem is null ? 0 : 1) ? (JsonNode?)true : null,
        ["runProblems"] = problem is null ? null : new JsonArray(problem),
    };

    [Fact]
    public void CE15004_ARunThatProducedNothing_SaysVOID_AndNamesItAsNotAScenarioFailure()
    {
        var w = new StringWriter();
        CommandLineVerify.PrintItem(Item(0, "the preview did not start"), w, "  ");
        string line = w.ToString();

        Assert.Contains("VOID", line);
        Assert.Contains("NOT a scenario failure", line);
        Assert.DoesNotContain(": failed", line);
    }

    [Fact]
    public void CE15004_ARealRunThatFAILED_StillSaysFailed_TheLabelIsNotHandedOutForNothing()
    {
        var w = new StringWriter();
        CommandLineVerify.PrintItem(Item(25201, "a problem that did not stop the run"), w, "  ");
        string line = w.ToString();

        Assert.Contains("failed", line);          // 25 201 steps: a real run with a real red
        Assert.DoesNotContain("VOID", line);
    }

    [Theory]
    [InlineData(0, 1, true)]       // nothing ran AND the harness said why
    [InlineData(0, 0, false)]      // nothing ran and nothing explains it — not claimed as void
    [InlineData(7201, 1, false)]   // it ran; a problem alongside does not make it void
    public void CE15004_IsVoid_IsStepsZERO_ANDAProblem(long steps, int problems, bool expected)
        => Assert.Equal(expected, CommandLineVerify.IsVoid(steps, problems));
}

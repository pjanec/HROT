using Fdp.Testing;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4148 (Node Features S2) — the silent-default rule for the HUD gate: a production caller that HAS a node (so a feature gate) must PASS it
/// to the map pack — <c>AttachMapLayers(… featureGate:)</c> for the station and <c>MapInteractionContext.FeatureGate</c> for the effect system's hit
/// memory — and each map host declares the <c>hud.*</c> features with the right default (ON for the Player/IG only).
/// ⭐ No exemption: the Replay Browser builds its own gate (<c>HudFeatures.BootGate</c>) and passes it like the other hosts.
/// </summary>
public sealed class HudFeaturesAreWiredOnEveryHostTests
{
    private static IEnumerable<(string Rel, string Text)> HostFiles()
    {
        var root = TestRepo.Root;
        foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "Hrot", "Subsystems"), "*.cs", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(root, f).Replace('\\', '/');
            if (rel.Contains("/obj/") || rel.Contains("/bin/") || rel.Contains(".Tests")) continue;
            yield return (rel, string.Join('\n', File.ReadLines(f).Where(l => !l.TrimStart().StartsWith("//"))));
        }
    }

    private static string HostOf(string rel) => string.Join('/', rel.Split('/').Take(3));

    [Fact]
    public void EveryHostWithANode_PassesTheGateToTheStationAndTheEffectSystem()
    {
        var files = HostFiles().ToList();
        var attach = files.Where(f => f.Text.Contains("MapInteractionPack.AttachMapLayers(")).ToList();
        Assert.True(attach.Count >= 5, "Player, CGF, Editor, SimHost and the Replay Browser attach the layers");
        foreach (var f in attach) Assert.True(f.Text.Contains("featureGate:"), $"{f.Rel} attaches the map layers without the node's feature gate");

        var build = files.Where(f => f.Text.Contains("MapInteractionPack.Build(")).ToList();
        Assert.True(build.Count >= 5);
        foreach (var f in build) Assert.True(f.Text.Contains("FeatureGate = "), $"{f.Rel} builds the map interaction without the node's feature gate");
    }

    [Theory]
    [InlineData("Hrot.Player/PlayerNodeBootstrapper.cs", "true")]
    [InlineData("Hrot.CGF/CgfNodeBootstrapper.cs", "false")]
    [InlineData("Hrot.Editor/EditorNodeBootstrapper.cs", "false")]
    [InlineData("Hrot.SimHost/SimHostNodeBootstrapper.cs", "false")]
    public void EveryMapHost_DeclaresTheHudFeatures_OnByDefaultForThePlayerOnly(string file, string playerDefault)
    {
        var text = HostFiles().Single(f => f.Rel.EndsWith("/" + file)).Text;
        Assert.Contains($"HudFeatures.Declarations(playerDefault: {playerDefault})", text);
    }

    /// <summary>⭐ CE-1461 W-M7 — <c>hud.messages</c> is READ by both seats of it (the effect system records, the station draws), through the same gate the pack forwards.</summary>
    [Fact]
    public void TheMessagesFeature_IsReadByTheRecorderAndTheStation()
    {
        var root = TestRepo.Root;
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Hrot", "Engine", "Hrot.Presentation", rel));
        Assert.Contains("HudFeatures.Messages", Src("Effects/EffectSystems.cs"));
        Assert.Contains("HudFeatures.Messages", Src("Map3D/PossessionStation.cs"));
        Assert.Contains(Hrot.Common.Infrastructure.HudFeatures.Messages, Hrot.Common.Infrastructure.HudFeatures.All);
    }
    /// <summary>⭐ H1 / H2 (CE-4226..4228) — the player HUD: the kill feed is recorded by the effect system and every element is drawn by the layer through the station's own gate (<c>HudOn</c>) — the one the pack forwards.</summary>
    [Fact]
    public void ThePlayerHud_IsReadByTheRecorderTheLayerAndTheStation_ThroughTheOneGate()
    {
        var root = TestRepo.Root;
        string Src(string rel) => File.ReadAllText(Path.Combine(root, "Hrot", "Engine", "Hrot.Presentation", rel));
        Assert.Contains("HudFeatures.KillFeed", Src("Effects/EffectSystems.cs"));
        Assert.Contains("PlayerHudLayer.Draw(w, _driver.Unit, camera, size, font, HudOn, ScoreboardHeld, IndicatorBarsAt(w, BoundDevice, size))", Src("Map3D/PossessionStation.cs"));
        var layer = Src("Map3D/PlayerHudLayer.cs");
        foreach (var id in new[] { "Objectives", "OwnEvaluation", "Tickets", "CapturePoints", "RoundTimer", "KillFeed", "ScorePopups", "BountyMarker", "Scoreboard" })
            Assert.Contains("HudFeatures." + id, layer);
    }
}

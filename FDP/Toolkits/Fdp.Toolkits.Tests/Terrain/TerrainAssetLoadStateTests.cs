using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests;

/// <summary>
/// B2 / B3 — the terrain load MARKER and the footprint HASH.
///
/// <para>⭐⭐ <b>These rails prove ABSENCE, which is the whole point of the marker's policy.</b>
/// "It has the attribute" is NOT the rail: an attribute that nothing consults is exactly the
/// silently-no-op capability that is worse than an absent one. So each half is asserted at the gate the
/// engine actually applies — <c>GetSaveableMask</c> for scenario save and <c>GetRecordableMask</c> for
/// the .fdp recording — and the scenario half is additionally proven end-to-end through the real
/// serializer.</para>
///
/// <para>⚠ The two flags are INDEPENDENT (a component may be dropped from one and kept in the other),
/// so both are asserted separately rather than inferred from one another.</para>
///
/// 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §2, §9.1, §9.7 ③c.
/// </summary>
public sealed class TerrainAssetLoadStateTests
{
    /// <summary>Control component: no policy ⇒ saveable AND recordable. Without it, an assertion that
    /// the marker is absent could be satisfied by everything being absent.</summary>
    // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture. ⚠ The JSON assertion below names the
    //   type as a STRING LITERAL, so it moves with the type: "SimTransform" -> "SimTransform".

    // ── B2: the marker is in NEITHER output ──────────────────────────────────────────────

    [Fact]
    public void TerrainAssetLoadState_IsExcludedFromBothScenarioSaveAndRecording()
    {
        ComponentTypeRegistry.Clear();
        using var repo = new EntityRepository();
        repo.RegisterComponent<TerrainAssetLoadState>();   // [DataPolicy(NoScenario | NoReplay)]
        repo.RegisterComponent<SimTransform>();      // no policy → both

        int markerId = ComponentTypeRegistry.GetId(typeof(TerrainAssetLoadState));
        int plainId  = ComponentTypeRegistry.GetId(typeof(SimTransform));

        var saveable   = repo.GetSaveableMask();     // scenario JSON   (NoScenario excluded)
        var recordable = repo.GetRecordableMask();   // .fdp recording  (NoReplay  excluded)

        Assert.False(saveable.IsSet(markerId),
            "TerrainAssetLoadState is [DataPolicy(NoScenario)] ⇒ must never reach a saved scenario: it is "
          + "node state keyed by entity, and nodes legitimately disagree about it.");
        Assert.False(recordable.IsSet(markerId),
            "TerrainAssetLoadState is [DataPolicy(NoReplay)] ⇒ must never reach a recording: it is "
          + "re-derivable by re-running the load, so recording it would replay one node's cache state.");

        // ⭐ Anti-vacuity: the exclusions above are the FLAGS, not a blanket drop of everything.
        Assert.True(saveable.IsSet(plainId));
        Assert.True(recordable.IsSet(plainId));
    }

    [Fact]
    public void ScenarioSave_RoundTrip_OmitsTerrainAssetLoadState()
    {
        ComponentTypeRegistry.Clear();
        using var repo = new EntityRepository();
        repo.RegisterComponent<TerrainAssetLoadState>();
        repo.RegisterComponent<SimTransform>();

        var e = repo.CreateEntity();
        repo.SetComponent(e, new SimTransform { Position = new WorldPoint(1f, 0f, 0f) });
        repo.AddComponent(e, new TerrainAssetLoadState
        {
            Phase      = LoadPhase.Loaded,
            SourceHash = 0xDEADBEEFUL,
        });

        var json = new ScenarioSerializerBuilder("Hrot.Scenario").Build()
                       .Serialize(repo, new ScenarioHeader("Hrot.Scenario"))
                       .ToJsonString();

        Assert.Contains("SimTransform", json);
        Assert.DoesNotContain("TerrainAssetLoadState", json);
    }

    // ── B3: the footprint hash sees a MOVE and a RESHAPE, and needs no writer's help ──────

    private static List<Vector2> Triangle() => new()
    {
        new Vector2(-53f, -88.5f),
        new Vector2(47f, -88.5f),
        new Vector2(47f, 11.5f),
    };

    [Fact]
    public void Footprint_IsStable_ForTheSameOriginAndPoints()
    {
        var a = ZoneFootprint.Compute(new Vector3(670f, 473.5f, 0f), Triangle());
        var b = ZoneFootprint.Compute(new Vector3(670f, 473.5f, 0f), Triangle());

        Assert.Equal(a, b);
    }

    [Fact]
    public void Footprint_ChangesWhenTheZoneMOVES_EvenThoughPointsAreIdentical()
    {
        // ⭐⭐ THE CASE A COUNTER CANNOT SEE. Points are RELATIVE, so moving a zone leaves them
        //    byte-identical — only the transform moves. A points-only key is blind to this.
        var points = Triangle();

        var before = ZoneFootprint.Compute(new Vector3(670f, 473.5f, 0f), points);
        var after  = ZoneFootprint.Compute(new Vector3(770f, 473.5f, 0f), points);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public void Footprint_ChangesWhenTheZoneIsRESHAPED()
    {
        var origin = new Vector3(670f, 473.5f, 0f);

        var before = ZoneFootprint.Compute(origin, Triangle());

        var reshaped = Triangle();
        reshaped[2] = new Vector2(47f, 40f);          // drag one vertex
        var after = ZoneFootprint.Compute(origin, reshaped);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public void Footprint_ChangesWhenAVertexIsADDED()
    {
        var origin = new Vector3(670f, 473.5f, 0f);

        var before = ZoneFootprint.Compute(origin, Triangle());

        var grown = Triangle();
        grown.Add(new Vector2(-53f, 11.5f));
        var after = ZoneFootprint.Compute(origin, grown);

        Assert.NotEqual(before, after);
    }

    [Fact]
    public void Footprint_TreatsNegativeZeroAsZero()
    {
        // -0f == 0f and denotes the same point, but has a different bit pattern. Hashing raw bits would
        // report a move that never happened.
        var a = ZoneFootprint.Compute(new Vector3(0f, 0f, 0f), Triangle());
        var b = ZoneFootprint.Compute(new Vector3(-0f, -0f, -0f), Triangle());

        Assert.Equal(a, b);
    }

    [Fact]
    public void Footprint_OfAShapelessZone_StillDependsOnItsOrigin()
    {
        // A zone that has lost its points must not collapse onto every other shapeless zone.
        var a = ZoneFootprint.Compute(new Vector3(10f, 0f, 0f), null);
        var b = ZoneFootprint.Compute(new Vector3(20f, 0f, 0f), null);
        var c = ZoneFootprint.Compute(new Vector3(10f, 0f, 0f), new List<Vector2>());

        Assert.NotEqual(a, b);
        Assert.Equal(a, c);   // null and empty are the same footprint: no shape either way
    
    }

    /// <summary>
    /// ⭐⭐ <c>CE-14022</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §40) — IN A CHECKOUT THE EDITED TEMPLATE BEATS A STALE STAGED COPY.
    /// 📐 A scenario run stages the shared assets into the NAS root, and <c>DefaultSharedBuildingsRoot</c> resolves THAT: an edited
    /// <c>assets/buildings/*.building.json</c> was shadowed by a stale untracked copy and a correct rail failed for no visible reason.
    /// <para>⚠ The terrain folder here is OUTSIDE the checkout ON PURPOSE. For a folder inside it, <c>RecipesSibling</c> already finds the source
    /// copy, so a rail using one passes whatever this fix does — measured: a first version of this rail did exactly that and proved nothing. The
    /// measured failure came through the NAS <c>shared</c> entry, and that is the one this pins.</para>
    /// ⭐ <c>TryFindSourceTree()</c> is null in PRODUCTION, so nothing changes there.
    /// 🔴 Red-proof: the source-tree entry dropped from the search ⇒ the STALE text comes back ⇒ red.
    /// </summary>
    [Fact]
    public void CE14022_AnEditedSourceTemplate_BeatsAStaleStagedCopy()
    {
        string? tree = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree();
        Assert.NotNull(tree);   // the fixture itself: these tests run inside the checkout

        string sourceDir = Fdp.Toolkit.Orchestration.ContentLayout.BuildingAssets(tree!);
        string stagedDir = Fdp.Toolkit.Orchestration.ContentLayout.BuildingAssets(Fdp.Toolkit.Orchestration.ContentLayout.NasRoot);
        string name = "ce14022-probe";
        string sourceFile = Path.Combine(sourceDir, name + ".building.json");
        string stagedFile = Path.Combine(stagedDir, name + ".building.json");
        string away = Path.Combine(Path.GetTempPath(), "ce14022-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceDir); Directory.CreateDirectory(stagedDir); Directory.CreateDirectory(away);
        try
        {
            File.WriteAllText(sourceFile, "{\"name\":\"EDITED\"}");    // what the author just changed
            File.WriteAllText(stagedFile, "{\"name\":\"STALE\"}");     // what a scenario run left behind

            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(away);   // no buildings of its own, no source sibling
            Assert.Contains("EDITED", assets.Templates!(name));               // ⭐ the edit beats the staged copy

            // ⛔ and a caller that NAMED a root still gets that root, stale or not: it meant it
            var pinned = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(away, stagedDir);
            Assert.Contains("STALE", pinned.Templates!(name));
        }
        finally
        {
            if (File.Exists(sourceFile)) File.Delete(sourceFile);
            if (File.Exists(stagedFile)) File.Delete(stagedFile);
            if (Directory.Exists(away)) Directory.Delete(away, true);
        }
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Terrain.Tests;
using Xunit;

namespace Fdp.Toolkit.Navigation.Recast.Tests;

/// <summary>
/// ⭐⭐ <c>CE-4391</c> S-3 (docs/DESIGN_Terrain_Import_UTM.md §8.1 P3-a / P3-b, §8.2 B-10) — the navmesh follows the damage: a passage baked through the overlay is walkable and a path
/// uses it; each TILE carries a version that moves only when its content changed; a path stamped with the change sequence it was planned at is replanned when a tile it crosses moved —
/// and not otherwise — by the ONE replan (<c>NavigationExecutionSystem.RequestReplan</c>), with a zero-allocation check.
/// </summary>
public sealed class BuildingNavTests
{
    // a 60 x 60 world, a brick house 10 x 8 at (20, 20), no door: closed, so its inside is an island until a wall is breached
    private const string BoundedHouse = """
        { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 60, 60], "groundZ": 0 }, "features": [ { "type": "Feature",
            "properties": { "kind": "building", "label": "H",
              "building": { "footprint": [[0,0],[10,0],[10,8],[0,8]],
                "storeys": [ { "height": 3, "walls": [
                  { "from": [0,0], "to": [10,0], "thickness": 0.3, "material": "brick" }, { "from": [10,0], "to": [10,8], "thickness": 0.3, "material": "brick" },
                  { "from": [10,8], "to": [0,8], "thickness": 0.3, "material": "brick" }, { "from": [0,8], "to": [0,0], "thickness": 0.3, "material": "brick" } ] } ] } },
            "geometry": { "type": "Point", "coordinates": [20, 20] } } ] }
        """;

    private static readonly Vector3 Outside = new(25f, 10f, 0f), Inside = new(25f, 24f, 0f);

    private static (TerrainWorld World, int South, BuildingDamageTable Passage) Scene()
    {
        var w = TerrainWorldParser.Parse(BoundedHouse, "range");
        int south = BreachFixtures.SouthWall(w);
        var repo = BreachFixtures.World(w);
        BreachFixtures.Damage(repo, w, 0, new WallBreach(south, 4f, 6.2f, 0f, 2.2f, BreachKind.Passage));
        return (w, south, DoorStates.Of(repo, w).Damage!);
    }

    private static RecastNavmeshFactory Factory() => new() { Layers = NavLayerMask.Infantry, TileCache = new NavTileCache() };   // memory only, one per test

    /// <summary>
    /// ⭐ A passage becomes WALKABLE after the bake — the inside was an island, the baked derived world lets a path in, and the path goes THROUGH the gap. 🔴 Red-proof: have
    /// <c>TerrainObstacles.With</c> ignore the damage (return <c>terrain</c>) ⇒ the second bake still has no way in.
    /// </summary>
    /// <summary>
    /// ⭐ <c>CE-3709</c> (RESUME_Terrain_Underground_Followups.md §2) — a STAIR that crosses a 24 m navmesh tile seam is climbable at EVERY alignment: the shipped
    /// <c>house-2f</c> (its stair local x 8, y 1 → 6, the first floor 3 m up) is placed so the seam y = 72 crosses the stair, at 41 offsets 0.05 m apart (origin y 66.0 … 68.0 —
    /// the seam from 5 m up the stair to its foot); from the ground floor a route reaches the first floor every time. 📐 Measured by backend: no route at origin y 67.0.
    /// </summary>
    [Fact]
    public void CE3709_AStairAcrossATileSeam_IsClimbable_AtEveryAlignment()
    {
        var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
        var failed = new List<string>();
        Span<NavWaypoint> wps = stackalloc NavWaypoint[128];
        foreach (float ox in new[] { 30f, 37.3f, 40f })
        for (int i = 0; i <= 40; i++)
        {
            float oy = 66.0f + 0.05f * i;
            string json = string.Format(System.Globalization.CultureInfo.InvariantCulture, """
                {{"type":"FeatureCollection","hrot":{{"schemaVersion":1,"bounds":[0,0,120,120],"groundZ":0}},"features":[
                 {{"type":"Feature","properties":{{"kind":"building","template":"house-2f","label":"H","rotation":0}},"geometry":{{"type":"Point","coordinates":[{0},{1}]}}}}]}}
                """, ox, oy);
            var w = TerrainWorldParser.Parse(json, "seam", TerrainAssets.ForFolder(folder));
            var nav = Factory().Build(w)!;
            var ground = new Vector3(ox + 3f, oy + 4f, 0f);              // the ground floor, beside the stair
            var upstairs = new Vector3(ox + 3f, oy + 4f, 3f);            // the first floor above it
            int n = nav.PlanPath(ground, upstairs, wps, (uint)NavLayerMask.Infantry);
            bool reached = n >= 2 && Vector3.Distance(wps[n - 1].Position, upstairs) < 0.6f;
            if (!reached) failed.Add(FormattableString.Invariant($"origin ({ox:0.0}, {oy:0.00}) (the seam {72f - oy - 1f:0.00} m up the stair): {n} waypoint(s), last {(n > 0 ? wps[n - 1].Position.ToString() : "-")}"));
        }
        Assert.True(failed.Count == 0, "no route ground → first floor at: " + string.Join("; ", failed));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13469</c> — a shop window with glass in it is no way in, however low its sill (0.4 m, a man's step): the shipped <c>shop-2f</c> with its door locked away is closed, and with the door the path goes through the
    /// DOOR. The same opening with no glass is a way in. 🔴 Red-proof: <c>GlazedWindows</c> empty ⇒ the path goes through the pane.
    /// </summary>
    [Theory]
    [InlineData(true, false, false)]    // glass, no door: no way in
    [InlineData(false, false, true)]    // no glass: stepped over, as before
    [InlineData(true, true, true)]      // glass beside a door: by the door
    public void CE13469_AGlazedWindow_IsNoWayIn(bool glazed, bool door, bool reached)
    {
        string json = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,50,50],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"building","label":"Shop","building":
              {"storeys":[{"height":3.5,"walls":[
                {"from":[0,0],"to":[12,0],"thickness":0.3,"material":"brick","openings":[{"kind":"window","at":0.8,"width":3.6,"sillZ":0.4,"headZ":2.6,"glazed":GLAZED}DOOR]},
                {"from":[12,0],"to":[12,8],"thickness":0.3,"material":"brick"},{"from":[12,8],"to":[0,8],"thickness":0.3,"material":"brick"},{"from":[0,8],"to":[0,0],"thickness":0.3,"material":"brick"}]}]}},
              "geometry":{"type":"Point","coordinates":[20,20]}}]}
            """
            .Replace("GLAZED", glazed ? "true" : "false").Replace("DOOR", door ? ",{\"kind\":\"door\",\"at\":8,\"width\":1.2,\"doorId\":\"front\",\"initial\":\"open\"}" : "");
        var nav = Factory().Build(TerrainWorldParser.Parse(json, "shop"))!;
        Vector3 street = new(22.6f, 16f, 0f), shop = new(22.6f, 24f, 0f);
        Span<NavWaypoint> wps = stackalloc NavWaypoint[64];
        int n = nav.PlanPath(street, shop, wps, (uint)NavLayerMask.Infantry);
        Assert.Equal(reached, n >= 2 && Vector3.Distance(wps[n - 1].Position, shop) < 0.6f);     // ★
        if (!door) return;
        bool byDoor = false;
        for (int i = 1; i < n; i++)
            if ((wps[i - 1].Position.Y - 20f) * (wps[i].Position.Y - 20f) <= 0f)
            {
                float x = wps[i - 1].Position.X + (20f - wps[i - 1].Position.Y) / (wps[i].Position.Y - wps[i - 1].Position.Y + 1e-6f) * (wps[i].Position.X - wps[i - 1].Position.X);
                byDoor |= x is > 27.9f and < 29.3f;
            }
        Assert.True(byDoor, "the path enters by the door (x 28 .. 29.2 at y = 20)");             // ★
    }

    [Fact]
    public void APassage_IsWalkableAfterTheBake_AndAPathUsesIt()
    {
        var (w, _, passage) = Scene();
        var factory = Factory();
        var before = factory.Build(w)!;
        Assert.True(before.IsWalkable(Inside));                                                    // the interior is ground, but an island
        Assert.False(before.PathExists(Outside, Inside, (uint)NavLayerMask.Infantry));

        var after = factory.Build(TerrainObstacles.With(w, Array.Empty<TerrainPrism>(), passage))!;
        Assert.True(after.PathExists(Outside, Inside, (uint)NavLayerMask.Infantry));
        Span<NavWaypoint> wps = stackalloc NavWaypoint[64];
        int n = after.PlanPath(Outside, Inside, wps, (uint)NavLayerMask.Infantry);
        Assert.True(n >= 2);
        bool throughGap = false;
        for (int i = 0; i < n; i++) throughGap |= wps[i].Position.Y is > 19f and < 21f && wps[i].Position.X is > 24f and < 26.2f;
        for (int i = 1; i < n; i++)   // …or a segment that crosses the wall line inside the gap
            if ((wps[i - 1].Position.Y - 20f) * (wps[i].Position.Y - 20f) <= 0f)
            {
                float t = (20f - wps[i - 1].Position.Y) / (wps[i].Position.Y - wps[i - 1].Position.Y + 1e-6f);
                float x = wps[i - 1].Position.X + t * (wps[i].Position.X - wps[i - 1].Position.X);
                throughGap |= x is > 24f and < 26.2f;
            }
        Assert.True(throughGap, "the path enters through the passage (x 24 .. 26.2 at y = 20)");
    }

    /// <summary>
    /// ⭐ P3-a — a tile's version moves ONLY when its content key changed: the first publish stamps every tile; the rebake with the passage changes the house's tiles and leaves a far tile with the
    /// first version. 🔴 Red-proof: bump every tile on a publish ⇒ the far tile's version is the second one.
    /// </summary>
    [Fact]
    public void TileVersions_MoveOnlyForTheTilesWhoseContentChanged()
    {
        var (w, _, passage) = Scene();
        var factory = Factory();
        var node = new SwitchableNavmeshProvider();
        Assert.Equal(0u, node.ChangeSequence);

        node.Publish(factory.Build(w));
        uint first = node.ChangeSequence;
        Assert.True(first >= 1);
        float m = node.TileMetres;
        Assert.True(m > 0f);
        int Tile(float v) => (int)MathF.Floor(v / m);
        Assert.Equal(first, node.TileVersion(Tile(25f), Tile(20f)));
        Assert.Equal(first, node.TileVersion(Tile(55f), Tile(55f)));

        node.Publish(factory.Build(w));                                                           // the same world again: nothing changed
        Assert.Equal(first, node.ChangeSequence);

        node.Publish(factory.Build(TerrainObstacles.With(w, Array.Empty<TerrainPrism>(), passage)));
        uint second = node.ChangeSequence;
        Assert.True(second > first);
        Assert.Equal(second, node.TileVersion(Tile(25f), Tile(20f)));                              // the tile holding the breached wall
        Assert.Equal(first, node.TileVersion(Tile(55f), Tile(55f)));                               // a tile nothing touched
        Assert.Equal(first, node.TileVersion(Tile(5f), Tile(55f)));
    }

    private static (SwitchableNavmeshProvider Node, uint First, uint Second) TwoPublishes()
    {
        var (w, _, passage) = Scene();
        var factory = Factory();
        var node = new SwitchableNavmeshProvider();
        node.Publish(factory.Build(w)); uint first = node.ChangeSequence;
        node.Publish(factory.Build(TerrainObstacles.With(w, Array.Empty<TerrainPrism>(), passage)));
        return (node, first, node.ChangeSequence);
    }

    private static int Register(TrajectoryPoolManager pool, params Vector3[] p) => pool.RegisterTrajectory(p);

    /// <summary>
    /// ⭐ P3-b — a path through the changed tiles is stale, one that is not through them is not, one already past them is not, and one planned at the newest sequence is not. 🔴 Red-proof: make
    /// <c>CrossesChangedTile</c> return true / false unconditionally ⇒ the opposite assertion fails.
    /// </summary>
    [Fact]
    public void ARoute_IsStaleExactlyWhenATileItCrossesChanged()
    {
        var (node, first, second) = TwoPublishes();
        var pool = new TrajectoryPoolManager();
        var through = pool.TryGetTrajectory(Register(pool, new Vector3(25f, 2f, 0f), new Vector3(25f, 40f, 0f)), out var t1) ? t1 : default;
        var far = pool.TryGetTrajectory(Register(pool, new Vector3(50f, 50f, 0f), new Vector3(58f, 58f, 0f)), out var t2) ? t2 : default;
        var behind = pool.TryGetTrajectory(Register(pool, new Vector3(25f, 2f, 0f), new Vector3(25f, 40f, 0f), new Vector3(58f, 58f, 0f)), out var t3) ? t3 : default;

        Assert.True(NavigationExecutionSystem.CrossesChangedTile(in through, 0f, node, first));
        Assert.False(NavigationExecutionSystem.CrossesChangedTile(in far, 0f, node, first));
        Assert.False(NavigationExecutionSystem.CrossesChangedTile(in through, 0f, node, second));          // planned on the newest mesh
        Assert.False(NavigationExecutionSystem.CrossesChangedTile(in behind, 45f, node, first));           // already past the house (progress 45 m of a 38 + 41 m path)
        Assert.True(NavigationExecutionSystem.CrossesChangedTile(in behind, 0f, node, first));
    }

    /// <summary>
    /// ⭐⭐ P3-b through the real system: two movers on paths planned at the first mesh — one through the breached house's tiles, one far from them — the mesh is rebaked, and ONLY the first is
    /// asked to replan (the one <c>RequestReplan</c>: a <c>PathReplannedEvent</c> and a new request); it is judged once per sequence. 🔴 Red-proof: drop the sequence compare (always walk) is invisible;
    /// make <c>CrossesChangedTile</c> true ⇒ the far mover replans too; drop the <c>RequestReplan</c> call ⇒ nobody does.
    /// </summary>
    [Fact]
    public void OnlyThePathThroughTheTouchedTiles_IsReplanned_AndOnceperSequence()
    {
        var (node, first, second) = TwoPublishes();
        var pool = new TrajectoryPoolManager();
        using var repo = Fdp.Toolkit.Navigation.Tests.NavigationTestWorldFactory.Create();
        repo.SetSingletonManaged<INavmeshProvider>(node);

        Entity Mover(int trajectory, Vector3 at, uint plannedAt)
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = at });
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(0f, 5f, 0f) });
            repo.AddComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1, FinalDestination = new Vector3(at.X, 40f, 0f), ArrivalRadius = 1f });
            repo.AddComponent(e, new NavigationStatus { IntentId = 1, Result = NavigationResult.InProgress });
            repo.AddComponent(e, new FrustrationTicks());
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = trajectory, TargetSpeed = 5f });
            repo.AddComponent(e, new NavigationCorridorMuscle { RouteHandle = trajectory, TileSequence = plannedAt });
            return e;
        }

        var near = Mover(Register(pool, new Vector3(25f, 2f, 0f), new Vector3(25f, 40f, 0f)), new Vector3(25f, 2f, 0f), first);
        var farOne = Mover(Register(pool, new Vector3(50f, 50f, 0f), new Vector3(58f, 58f, 0f)), new Vector3(50f, 50f, 0f), first);
        var sys = new NavigationExecutionSystem(pool);

        sys.Execute(repo, 0.016f);
        repo.Bus.SwapBuffers();
        var replanned = repo.Bus.Read<PathReplannedEvent>().ToArray();
        Assert.Equal(new[] { near }, replanned.Select(e => e.Target).ToArray());
        Assert.Equal(1, sys.TileReplans);
        Assert.Equal(second, repo.GetComponentRO<NavigationCorridorMuscle>(near).TileSequence);            // judged for this sequence
        Assert.Equal(second, repo.GetComponentRO<NavigationCorridorMuscle>(farOne).TileSequence);          // …and so was the far one: walked, found clean, never walked again

        sys.Execute(repo, 0.016f);
        repo.Bus.SwapBuffers();
        Assert.Empty(repo.Bus.Read<PathReplannedEvent>().ToArray());                                        // once per sequence
        Assert.Equal(1, sys.TileReplans);
    }

    /// <summary>
    /// ⭐⭐ CE-4674 (HANDOFF_Coordinator_To_Backend_Path_Retry) — a move that FAILED because its target was unreachable re-plans ONCE when the navmesh changes after
    /// it failed: a mover that failed on the first mesh (target inside the closed house) is asked to re-plan after the rebake that opens the passage (the one
    /// <c>RequestReplan</c>: a <c>PathReplannedEvent</c>, InProgress again); failing again on the new mesh it is NOT re-planned again (no storm); one that failed
    /// on the newest mesh never is; a FailedBlocked move is not this rule's. 🔴 Red-proof: drop the sequence compare ⇒ the mover that failed on the new mesh
    /// re-plans too; drop the <c>RequestReplan</c> ⇒ nobody does.
    /// </summary>
    [Fact]
    public void CE4674_AMoveThatFailedUnreachable_ReplansOnce_WhenTheNavmeshChanges()
    {
        var (node, first, second) = TwoPublishes();
        var pool = new TrajectoryPoolManager();
        using var repo = Fdp.Toolkit.Navigation.Tests.NavigationTestWorldFactory.Create();
        repo.SetSingletonManaged<INavmeshProvider>(node);

        Entity Failed(NavigationResult result, uint failedAt, Vector3 at)
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = at });
            repo.AddComponent(e, new SimVelocity());
            repo.AddComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1, FinalDestination = new Vector3(25f, 25f, 0f), ArrivalRadius = 1f });
            repo.AddComponent(e, new NavigationStatus { IntentId = 1, Result = result, NavmeshVersionObserved = failedAt });
            repo.AddComponent(e, new FrustrationTicks());
            return e;
        }

        var stale = Failed(NavigationResult.FailedUnreachable, first, new Vector3(25f, 2f, 0f));    // failed before the passage was cut
        var fresh = Failed(NavigationResult.FailedUnreachable, second, new Vector3(5f, 2f, 0f));    // failed on the newest mesh
        var blocked = Failed(NavigationResult.FailedBlocked, first, new Vector3(45f, 2f, 0f));      // stuck, not unreachable
        var sys = new NavigationExecutionSystem(pool);

        sys.Execute(repo, 0.016f);
        repo.Bus.SwapBuffers();
        Assert.Equal(new[] { stale }, repo.Bus.Read<PathReplannedEvent>().ToArray().Select(e => e.Target).ToArray());
        Assert.Equal(1L, sys.MeshReplans);
        Assert.Equal(NavigationResult.InProgress, repo.GetComponentRO<NavigationStatus>(stale).Result);
        Assert.Equal(second, repo.GetComponentRO<NavigationStatus>(stale).NavmeshVersionObserved);
        Assert.Contains(repo.Bus.Read<PathfindingRequestEvent>().ToArray(), r => (int)((ulong)r.RequestId >> 32) == stale.Index);
        Assert.Equal(NavigationResult.FailedBlocked, repo.GetComponentRO<NavigationStatus>(blocked).Result);

        // ⭐ still unreachable on the new mesh: it fails again AT the new sequence, and is not re-planned again until the mesh moves on
        var st = repo.GetComponentRO<NavigationStatus>(stale);
        st.Result = NavigationResult.FailedUnreachable;
        repo.SetComponent(stale, st);
        sys.Execute(repo, 0.016f);
        repo.Bus.SwapBuffers();
        Assert.Empty(repo.Bus.Read<PathReplannedEvent>().ToArray());
        Assert.Equal(1L, sys.MeshReplans);
        Assert.Equal(NavigationResult.FailedUnreachable, repo.GetComponentRO<NavigationStatus>(fresh).Result);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11076</c> — on a mesh that keeps changing (a live overlay bake), a move that keeps failing unreachable re-plans at most once per
    /// <see cref="NavigationExecutionSystem.UnreachableReplanIntervalSeconds"/> of sim time, not on every frame: each answer comes back stamped with a sequence the
    /// mesh has already moved past. 📐 stechovice-battle live: 42 of 97 unreachable requests were these re-plans, an A* to its cap each, several a second for
    /// one move. 🔴 Red-proof: drop the cooldown test ⇒ it re-plans on every frame ⇒ red.
    /// </summary>
    [Fact]
    public void CE11076_AFailedUnreachableMove_OnAMeshThatKeepsChanging_ReplansAtMostOncePerInterval()
    {
        var (node, first, second) = TwoPublishes();
        var pool = new TrajectoryPoolManager();
        using var repo = Fdp.Toolkit.Navigation.Tests.NavigationTestWorldFactory.Create();
        repo.SetSingletonManaged<INavmeshProvider>(node);
        var e = repo.CreateEntity();
        repo.AddComponent(e, new SimTransform { Position = new Vector3(25f, 2f, 0f) });
        repo.AddComponent(e, new SimVelocity());
        repo.AddComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1, FinalDestination = new Vector3(25f, 25f, 0f), ArrivalRadius = 1f });
        repo.AddComponent(e, new NavigationStatus { IntentId = 1, Result = NavigationResult.FailedUnreachable, NavmeshVersionObserved = first });
        repo.AddComponent(e, new FrustrationTicks());
        var sys = new NavigationExecutionSystem(pool);
        void FailsAgainOnAnOlderMesh()
        {
            var st = repo.GetComponentRO<NavigationStatus>(e);
            st.Result = NavigationResult.FailedUnreachable;
            st.NavmeshVersionObserved = first;   // planned while the mesh moved on
            repo.SetComponent(e, st);
        }

        sys.Execute(repo, 0.1f);
        Assert.Equal(1L, sys.MeshReplans);                 // the first change re-plans at once (CE-4674, unchanged)
        for (int i = 0; i < 45; i++) { FailsAgainOnAnOlderMesh(); sys.Execute(repo, 0.1f); }   // 4.5 s of a mesh that is always newer
        Assert.Equal(1L, sys.MeshReplans);
        for (int i = 0; i < 10; i++) { FailsAgainOnAnOlderMesh(); sys.Execute(repo, 0.1f); }   // past 5 s: once more
        Assert.Equal(2L, sys.MeshReplans);
    }

    /// <summary>⭐ CE-4674 — the failure records the mesh it was planned on: an unreachable path result stamps the status with the result's tile sequence (the
    /// sequence the re-plan rule compares). 🔴 Red-proof: drop the stamp ⇒ 0.</summary>
    [Fact]
    public void CE4674_AnUnreachableResult_RecordsTheMeshItFailedOn()
    {
        using var repo = Fdp.Toolkit.Navigation.Tests.NavigationTestWorldFactory.Create();
        if (!repo.Bus.IsRegistered<PathfindingResultEvent>()) repo.RegisterEvent<PathfindingResultEvent>();
        var results = new Fdp.Core.Collections.NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Fdp.Core.Collections.Allocator.Persistent);
        repo.SetSingleton(new PathfindingBatchData { Results = results });
        var e = repo.CreateEntity();
        repo.AddComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 3 });
        repo.AddComponent(e, new NavigationStatus { IntentId = 3, Result = NavigationResult.InProgress });
        repo.Bus.Publish(new PathfindingResultEvent { RequestId = (long)e.Index << 32, IsReachable = false, TileSequenceAtPlan = 42u });
        repo.Bus.SwapBuffers();
        new Fdp.Toolkit.Navigation.Systems.PathfindingResultMaterializationSystem().Execute(repo, 0.016f);
        Assert.Equal(NavigationResult.FailedUnreachable, repo.GetComponentRO<NavigationStatus>(e).Result);
        Assert.Equal(42u, repo.GetComponentRO<NavigationStatus>(e).NavmeshVersionObserved);
        results.Dispose();
    }

    /// <summary>
    /// ⭐ The warm stamp check allocates 0 B: the compare that ends it (nothing changed) and the walk of a long path through changed tiles. 🔴 Red-proof: allocate in <c>CrossesChangedTile</c> (a list of
    /// tiles) ⇒ the byte count is not 0.
    /// </summary>
    [Fact]
    public void TheStampCheck_AllocatesNothing()
    {
        var (node, first, second) = TwoPublishes();
        var pool = new TrajectoryPoolManager();
        pool.TryGetTrajectory(Register(pool, new Vector3(2f, 2f, 0f), new Vector3(25f, 40f, 0f), new Vector3(58f, 58f, 0f)), out var path);
        bool a = false, b = false;
        for (int i = 0; i < 3; i++) { a |= NavigationExecutionSystem.CrossesChangedTile(in path, 0f, node, first); b |= NavigationExecutionSystem.CrossesChangedTile(in path, 0f, node, second); }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) { a |= NavigationExecutionSystem.CrossesChangedTile(in path, 0f, node, first); b |= NavigationExecutionSystem.CrossesChangedTile(in path, 0f, node, second); }
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(a); Assert.False(b);
    }

    // ── CE-5096 — a provider with a SECOND, coarse tile grid (a sparse terrain's outer mesh) ──────────

    private sealed class TwoGrids : INavmeshProvider, INavmeshTileKeys
    {
        private sealed class Grid : INavmeshTileKeys
        {
            public float TileMetres { get; init; }
            public System.Collections.Generic.IReadOnlyDictionary<long, ulong> TileKeys { get; init; } = new System.Collections.Generic.Dictionary<long, ulong>();
        }

        public TwoGrids(ulong fine, ulong coarse)
        {
            TileKeys = new System.Collections.Generic.Dictionary<long, ulong> { [0L] = fine };
            Coarse = new Grid { TileMetres = 1200f, TileKeys = new System.Collections.Generic.Dictionary<long, ulong> { [1L << 32] = coarse } };
        }

        public float TileMetres => 24f;
        public System.Collections.Generic.IReadOnlyDictionary<long, ulong> TileKeys { get; }
        public INavmeshTileKeys Coarse { get; }
        public bool IsWalkable(Vector3 position, uint layerMask = 0xFFFFFFFF) => true;
        public bool ProjectToNavmesh(Vector3 position, out Vector3 snapped, uint layerMask = 0xFFFFFFFF) { snapped = position; return true; }
        public int SampleNavmeshPoints(Vector3 center, float radius, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
        public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
        public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.MaxValue;
        public uint QueryVersion() => 1;
        public int PlanPath(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
    }

    /// <summary>
    /// ⭐ <c>CE-5096</c> (sparse terrain B5 ②, §11.2) — the node's navmesh keeps a second tile table for a coarse grid: a changed COARSE tile makes the path over it
    /// stale (1 200 m tiles), an unchanged publish does not, and the straight-line fallback has no mesh anywhere.
    /// 🔴 Red-proof: <c>CrossesChangedTile</c> walking the fine grid only.
    /// </summary>
    [Fact]
    public void CE5096_AChangedCoarseTile_MakesThePathOverItStale()
    {
        var node = new SwitchableNavmeshProvider();
        Assert.False(node.HasMeshAt(Vector3.Zero));
        node.Publish(new TwoGrids(7, 100));
        uint first = node.ChangeSequence;
        Assert.True(node.HasMeshAt(Vector3.Zero));
        Assert.Equal((24f, 1200f), (node.TileMetres, node.CoarseTileMetres));
        node.Publish(new TwoGrids(7, 100));
        Assert.Equal(first, node.ChangeSequence);
        node.Publish(new TwoGrids(7, 101));                       // the coarse tile (1, 0): x 1200 … 2400
        Assert.True(node.ChangeSequence > first);

        var pool = new TrajectoryPoolManager();
        var over = pool.TryGetTrajectory(Register(pool, new Vector3(1000f, 10f, 0f), new Vector3(1500f, 10f, 0f)), out var t1) ? t1 : default;
        var clear = pool.TryGetTrajectory(Register(pool, new Vector3(10f, 10f, 0f), new Vector3(900f, 10f, 0f)), out var t2) ? t2 : default;
        Assert.True(NavigationExecutionSystem.CrossesChangedTile(in over, 0f, node, first));
        Assert.False(NavigationExecutionSystem.CrossesChangedTile(in clear, 0f, node, first));
    }
}

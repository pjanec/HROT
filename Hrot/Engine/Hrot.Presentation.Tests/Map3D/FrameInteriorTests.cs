using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-6571</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3e) — the inside of a vehicle with a deck in the 3-D map: only the pieces its
/// model does not draw, inside its box, one mesh per type, a damaged vehicle its own, nothing allocated in a steady frame. No window: the upload and the
/// two draws are recorded (<see cref="FrameInteriorFrameRail"/> looks at the picture).
/// </summary>
public sealed class FrameInteriorTests
{
    private static (List<Vector3> V, List<int> T, List<TerrainTriangleTag> G) Interior(string template)
    {
        var pieces = FramePieces.Of(Map3DTests.BtRange().FrameAssets, template);
        var v = new List<Vector3>(); var t = new List<int>(); var g = new List<TerrainTriangleTag>();
        TerrainWorldMesh.BuildInterior(pieces.Local, null, v, t, g);
        return (v, t, g);
    }

    /// <summary>The triangles of the soup as their three corners.</summary>
    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Triangles(List<Vector3> v, List<int> t)
    {
        for (int i = 0; i < t.Count; i += 3) yield return (v[t[i]], v[t[i + 1]], v[t[i + 2]]);
    }

    /// <summary>
    /// ① The landing craft's well is all hull — NOTHING is drawn (and no scratch ground); the C-130's hold draws its cargo floor (1.6 m under the origin), the
    /// flight deck and the stair between them, and none of its merged hull walls (no wall triangle at all) or its merged roof (nothing above the flight deck).
    /// 🔴 Red-proof: the merged-panel filter dropped from <c>BuildInterior</c> ⇒ the walls come back.
    /// </summary>
    [Fact]
    public void CE6571_TheInterior_IsWhatTheHullDoesNotDraw()
    {
        var lcm = Interior("lcm-well");
        Assert.Empty(lcm.T);

        var (v, t, g) = Interior("c130-hold");
        Assert.NotEmpty(t);
        Assert.DoesNotContain(g, x => x.Kind == TerrainTriangleKind.Wall);
        var tris = Triangles(v, t).ToList();
        Assert.Contains(tris, x => Flat(x, -1.65f));                                          // the cargo floor
        Assert.Contains(tris, x => Flat(x, -0.55f));                                          // the flight-deck platform
        Assert.Contains(tris, x => MathF.Abs(x.A.Z - x.B.Z) > 0.5f || MathF.Abs(x.A.Z - x.C.Z) > 0.5f);   // the stair's ramp
        Assert.DoesNotContain(tris, x => x.A.Z > -0.4f || x.B.Z > -0.4f || x.C.Z > -0.4f);    // no roof (1.55 m)

        static bool Flat((Vector3 A, Vector3 B, Vector3 C) x, float z)
            => MathF.Abs(x.A.Z - z) < 0.01f && MathF.Abs(x.B.Z - z) < 0.01f && MathF.Abs(x.C.Z - z) < 0.01f;
    }

    /// <summary>② The C-130's interior lies inside the type's own box (the hull hides it).</summary>
    [Fact]
    public void CE6571_TheC130Interior_LiesInsideItsBox()
    {
        var geometry = Map3DTests.BuiltIn().GetByType(TkbEntityTypes.Cargo_C130)!.GetDescriptor<BodyGeometryDto>()!;
        var centre = new Vector3(geometry.BodyCentreX, geometry.BodyCentreY, geometry.BodyCentreZ);
        var half = new Vector3(geometry.Length, geometry.Width, geometry.Height) / 2f;
        var (v, _, _) = Interior("c130-hold");
        Assert.All(v, p =>
        {
            var d = Vector3.Abs(p - centre);
            Assert.True(d.X <= half.X && d.Y <= half.Y && d.Z <= half.Z, $"{p} outside the box round {centre} ± {half}");
        });
    }

    /// <summary>A breached INNER wall is re-cut as a building's (the merged hull beside it stays not drawn).</summary>
    [Fact]
    public void CE6571_AFrameBreach_RecutsAnInnerWall()
    {
        var assets = Map3DTests.BtRange().FrameAssets.WithInlineTemplates(new Dictionary<string, string>
        {
            ["ce6571-cabin"] = """
            {"name":"ce6571-cabin","material":"steel-plate","roof":"none","footprint":[[-4,-2],[4,-2],[4,2],[-4,2]],
             "storeys":[{"height":2.5,"floorMerged":true,"walls":[
               {"from":[-4,-2],"to":[4,-2],"thickness":0.15,"merged":true},
               {"from":[0,-2],"to":[0,2],"thickness":0.1,"material":"fence-metal-sheet"}]}]}
            """,
        });
        var local = FramePieces.Of(assets, "ce6571-cabin").Local;
        int inner = local.Panels.Count - 1;
        Assert.False(local.Panels[inner].Merged);
        var plain = FrameInteriorMeshes.BuildStreams(FramePieces.Of(assets, "ce6571-cabin"), null);
        Assert.NotEmpty(plain.Positions);   // the inner wall alone: the hull wall and the floor are merged

        using var repo = Repo();
        var record = new BuildingDamage { Building = 0, FrameId = 6571 };
        BuildingDamages.Add(ref record, new WallBreach(inner, 1.5f, 2.5f, 0.5f, 1.5f, BreachKind.Hole), null);
        Aircraft(repo, 6571, new Vector3(100f, 100f, 0f), "ce6571-cabin");
        repo.AddComponent(repo.CreateEntity(), record);
        var damage = Fdp.Toolkit.Terrain.FramePoses.Of(repo, assets)[0].Doors?.Damage;
        Assert.NotNull(damage);
        var cut = FrameInteriorMeshes.BuildStreams(FramePieces.Of(assets, "ce6571-cabin"), damage);
        Assert.True(cut.Positions.Length > plain.Positions.Length, $"re-cut: {plain.Positions.Length} -> {cut.Positions.Length} vertices");
    }

    // ── the layer ────────────────────────────────────────────────────────────────────────────────

    private static EntityRepository Repo()
    {
        var repo = Map3DTests.WorldWith(Map3DTests.BtRange());
        repo.RegisterComponent<SimTransform>();
        repo.RegisterComponent<FramedBuilding>();
        repo.RegisterComponent<NetworkIdentity>();
        repo.RegisterComponent<DoorState>();
        repo.RegisterManagedComponent<TerrainObjectKey>();
        repo.RegisterComponent<BuildingDamage>();
        repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 });
        return repo;
    }

    private static Entity Aircraft(EntityRepository repo, int id, Vector3 at, string template = "c130-hold")
    {
        var e = repo.CreateEntity();
        repo.AddComponent(e, new FramedBuilding { Template = new FixedString32(template) });
        repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        repo.AddComponent(e, new NetworkIdentity { Value = id });
        return e;
    }

    private sealed class Recorder
    {
        public int Interiors, Leaves;
        public Matrix4x4 LastInterior;
        public long LeafSum;   // the hash of every leaf pose drawn, summed (no allocation)
    }

    private static (FrameInteriorLayer3D Layer, Recorder Seen) Layer(EntityRepository repo)
    {
        var seen = new Recorder();
        var layer = new FrameInteriorLayer3D(() => repo);
        uint ids = 0;
        layer.Meshes.UploadMesh = _ => new Raylib_cs.Mesh { VaoId = ++ids };
        layer.Meshes.UnloadMesh = _ => { };
        layer.DrawInterior = (_, model) => { seen.Interiors++; seen.LastInterior = model; };
        layer.DrawLeaf = (_, model) => { seen.Leaves++; seen.LeafSum += model.GetHashCode(); };
        return (layer, seen);
    }

    private static void Settle(FrameInteriorLayer3D layer)
    {
        for (int k = 0; k < 500; k++)
        {
            layer.Draw3D(default!);
            if (layer.Meshes.Settled) { layer.Draw3D(default!); if (layer.Meshes.Settled) return; }
            Thread.Sleep(10);
        }
        Assert.Fail("the interior builds never settled");
    }

    /// <summary>
    /// ③ Two sheds on frames, two C-130s and a landing craft: one shared mesh per template, the craft draws nothing, each shed draws its interior and its
    /// door's leaf, each C-130 its interior and its two para doors (⭐ CE-13159; ⭐ CE-3785 — its ramp is the aircraft's <c>VehicleOpenings</c> slot, not a frame door); a steady
    /// frame — and a frame after a vehicle moved — allocates nothing; a door opened moves the leaf.
    /// </summary>
    [Fact]
    public void CE6571_TheLayer_SharesOneMeshPerType_PosesTheDoors_AndAllocatesNothingWhenSteady()
    {
        using var repo = Repo();
        var a = Aircraft(repo, 1, new Vector3(100f, 100f, 50f), "shed");   // a frame with a door of its own
        Aircraft(repo, 2, new Vector3(200f, 100f, 50f), "shed");
        Aircraft(repo, 3, new Vector3(300f, 100f, 0f), "lcm-well");
        Aircraft(repo, 4, new Vector3(400f, 100f, 50f));
        Aircraft(repo, 5, new Vector3(500f, 100f, 50f));
        var (layer, seen) = Layer(repo);
        Settle(layer);
        Assert.Equal(4, layer.InteriorsDrawn);
        Assert.Equal(6, layer.LeavesDrawn);                  // each shed's door, and the two para doors of each C-130 (⭐ CE-13159); the craft has none
        Assert.Equal(3, layer.Meshes.Uploads);               // shed once, c130-hold once, lcm-well once (empty)
        Assert.Equal(3, layer.Meshes.SharedMeshes);
        Assert.Equal(0, layer.Meshes.OwnMeshes);

        for (int k = 0; k < 5; k++) Move(repo, a, k);
        for (int k = 0; k < 3; k++) { Move(repo, a, k); layer.Draw3D(default!); }
        // ⭐ CE-6689 — the least of three windows: one runtime event is not a per-frame allocation (CE-6678)
        Assert.Equal(0, Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 200; k++) layer.Draw3D(default!);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }));
        Assert.Equal(0, Hrot.Editor.UiFrameRail.UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long moved = 0;
            for (int k = 0; k < 50; k++)
            {
                Move(repo, a, k);
                long b = GC.GetAllocatedBytesForCurrentThread();
                layer.Draw3D(default!);
                moved += GC.GetAllocatedBytesForCurrentThread() - b;
            }
            return moved;
        }));

        seen.LeafSum = 0; layer.Draw3D(default!);
        var shut = seen.LeafSum;
        var door = repo.CreateEntity();
        repo.AddComponent(door, new DoorState { State = TerrainDoorState.Open });
        repo.SetManagedComponent(door, new TerrainObjectKey { Key = FrameDoors.KeyOf(2, 0) });
        repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });   // a long gap: it stands open, no swing
        seen.LeafSum = 0; layer.Draw3D(default!);
        Assert.NotEqual(shut, seen.LeafSum);   // ⭐ CE-13159 — the C-130s' para doors are drawn last: the shed's leaf is judged among all of them

        static void Move(EntityRepository r, Entity e, int k)
        {
            r.Tick();
            r.GetComponentRW<SimTransform>(e).Position = new Vector3(100f + k, 100f, 50f);
        }
    }

    /// <summary>④ Damage on ONE vehicle gives only that vehicle its own mesh (built once per damage change); the other keeps the shared one; repaired, it
    /// shares again. 🔴 Red-proof would be: the damage ignored ⇒ no own mesh.</summary>
    [Fact]
    public void CE6571_FrameDamage_RebuildsOnlyThatVehiclesMesh()
    {
        using var repo = Repo();
        Aircraft(repo, 11, new Vector3(100f, 100f, 50f));
        Aircraft(repo, 12, new Vector3(200f, 100f, 50f));
        var (layer, _) = Layer(repo);
        Settle(layer);
        Assert.Equal(1, layer.Meshes.Uploads);

        var record = new BuildingDamage { Building = 0, FrameId = 12 };
        BuildingDamages.Add(ref record, new WallBreach(0, 2f, 3f, -1.2f, 0f, BreachKind.Hole), null);
        var e = repo.CreateEntity();
        repo.AddComponent(e, record);
        repo.Tick();
        Settle(layer);
        Assert.Equal(2, layer.Meshes.Uploads);
        Assert.Equal(1, layer.Meshes.OwnMeshes);
        Assert.Equal(2, layer.InteriorsDrawn);
        Settle(layer);
        Assert.Equal(2, layer.Meshes.Uploads);   // no rebuild while the table stays

        repo.DestroyEntity(e);
        repo.Tick();
        Settle(layer);
        Assert.Equal(0, layer.Meshes.OwnMeshes);
        Assert.Equal(2, layer.InteriorsDrawn);
    }
}

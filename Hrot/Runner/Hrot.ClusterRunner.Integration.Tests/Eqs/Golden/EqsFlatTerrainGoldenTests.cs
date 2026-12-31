using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using CarKinem.Spatial;
using Fdp.Toolkit.Scenario;
using Xunit;

namespace Hrot.ClusterRunner.Integration.Tests.Eqs.Golden;

/// <summary>
/// Flat-terrain golden baseline (P3D-001) and parity gate (P3D-403, Axis-1).
///
/// <para><b>Capture (P3D-001):</b> run with <c>EQS_GOLDEN_CAPTURE=1</c> on the pre-change tree to
/// (re)write the committed golden artifacts under <c>Eqs/Golden/*.flat.golden.json</c>. These
/// record the legacy 2D Top-K (EntityId / X / Y / Score / Flags) for every registered
/// <c>[EqsTemplate]</c> starter template on a constant-Z (flat) map.</para>
///
/// <para><b>Parity (P3D-403, the merge gate):</b> the default mode re-runs the identical
/// deterministic scenario on the post-change tree and asserts X/Y/Score/Flags are
/// bit-or-tolerance-identical to the golden. On flat ground the promotion only adds a constant Z,
/// so any X/Y/score drift means a change did more than carry altitude — fix before merge. The new
/// <c>PositionZ</c> is additionally asserted ≈0 for all flat-map candidates.</para>
///
/// <para>Determinism: the scenario uses a fixed set of cover points, a fixed threat position, a
/// deterministic <see cref="MockLosService"/>, and pumps the offline <see cref="EditorHarness"/>
/// to a fixed terminal state (buffer ready). EQS scoring is pure math over that state, so the
/// captured Top-K is reproducible run-to-run.</para>
/// </summary>
[Collection("EqsIntegrationTests")]
public sealed class EqsFlatTerrainGoldenTests
{
    // Deterministic LOS: candidate positions east of x=2 are exposed (rejected); west are covered.
    private sealed class MockLosService : ILosService
    {
        public bool HasLineOfSight(Vector3 eye, Vector3 aim) => aim.X > 2f;   // the candidate is the aim (CE-210 3-D seam)
    }

    private sealed class SimpleEqsTemplateRegistry : IEqsTemplateRegistry
    {
        private readonly Dictionary<uint, EqsQueryTemplate> _t = new();
        public void Register(EqsQueryTemplate t) => _t[t.BlueprintId] = t;
        public bool TryGetTemplate(uint id, out EqsQueryTemplate t) => _t.TryGetValue(id, out t);
    }

    /// <summary>
    /// Maps each known starter-template BlueprintId to (template name, deterministic flat-terrain
    /// capture). Discovery (below) asserts this map covers exactly the registered
    /// <c>[EqsTemplate]</c> set, so a newly-added template fails loudly until a scenario is added.
    /// </summary>
    private static readonly IReadOnlyDictionary<uint, (string Name, Func<EqsGoldenTemplate> Capture)> Scenarios =
        new Dictionary<uint, (string, Func<EqsGoldenTemplate>)>
        {
            [FindCoverFromTarget.BlueprintId] = (nameof(FindCoverFromTarget), CaptureFindCoverFromTarget),
            [Hrot.SimHost.Systems.EntitiesOfForceInArea.BlueprintId] =
                (nameof(Hrot.SimHost.Systems.EntitiesOfForceInArea), CaptureEntitiesOfForceInArea),
            // ⭐ EQS §19.6 — the terrain starter templates, on flat ground with one wall (CaptureOnFlatGround).
            [FindOpenFiringPosition.BlueprintId] = (nameof(FindOpenFiringPosition),
                () => CaptureOnFlatGround(nameof(FindOpenFiringPosition), FindOpenFiringPosition.BlueprintId, 30f)),
            [FindFlankingPosition.BlueprintId] = (nameof(FindFlankingPosition),
                () => CaptureOnFlatGround(nameof(FindFlankingPosition), FindFlankingPosition.BlueprintId, 20f)),
            [FindSafeRetreatPoint.BlueprintId] = (nameof(FindSafeRetreatPoint),
                () => CaptureOnFlatGround(nameof(FindSafeRetreatPoint), FindSafeRetreatPoint.BlueprintId, 25f)),
            // ⭐ Stage 7a (CE-3134) — window positions from a manual database: two see the target past the wall's ends, one
            //   is behind the wall (rejected), and a Cover point at the same range must never appear (one kind per query).
            [FindWindowFiringPosition.BlueprintId] = (nameof(FindWindowFiringPosition),
                () => CaptureOnFlatGround(nameof(FindWindowFiringPosition), FindWindowFiringPosition.BlueprintId, 30f, cover: Windows())),
            // ⭐ CE-2275 D-1 / D-2b (Defend §8c) — a squad's window POSTS and their set-back twins, on the same window database: the
            //   engagement area's point is slot 1 (the target). The defensive asks keep only posts that see it; the all-round asks keep
            //   every window; the set-back ones move each post 2 m back from the sill (the flat ground is floor everywhere).
            [FindDefensiveWindowPosts.BlueprintId] = (nameof(FindDefensiveWindowPosts),
                () => CaptureOnFlatGround(nameof(FindDefensiveWindowPosts), FindDefensiveWindowPosts.BlueprintId, 30f, cover: Windows())),
            [FindWindowPostsAllRound.BlueprintId] = (nameof(FindWindowPostsAllRound),
                () => CaptureOnFlatGround(nameof(FindWindowPostsAllRound), FindWindowPostsAllRound.BlueprintId, 30f, cover: Windows())),
            [FindDefensiveWindowSetBackPosts.BlueprintId] = (nameof(FindDefensiveWindowSetBackPosts),
                () => CaptureOnFlatGround(nameof(FindDefensiveWindowSetBackPosts), FindDefensiveWindowSetBackPosts.BlueprintId, 30f, cover: Windows())),
            [FindWindowSetBackPostsAllRound.BlueprintId] = (nameof(FindWindowSetBackPostsAllRound),
                () => CaptureOnFlatGround(nameof(FindWindowSetBackPostsAllRound), FindWindowSetBackPostsAllRound.BlueprintId, 30f, cover: Windows())),
            [FindWindowSetBackPosition.BlueprintId] = (nameof(FindWindowSetBackPosition),
                () => CaptureOnFlatGround(nameof(FindWindowSetBackPosition), FindWindowSetBackPosition.BlueprintId, 30f, cover: Windows())),
            // ⭐ CE-2275 D-2g — ROOF posts: one cqb-village house-3f (roof storey at 6 m behind a 1 m parapet) 12 m north of the self; the
            //   terrain's own cover database, so only its roof points may answer, and only those that see the target to the south.
            [FindRoofPosts.BlueprintId] = (nameof(FindRoofPosts),
                () => CaptureOnFlatGround(nameof(FindRoofPosts), FindRoofPosts.BlueprintId, 25f, terrainCover: true,
                    terrain: OneHouse("cqb-village", "house-3f", new Vector2(0, 12)))),
            // ⭐ CE-2342 (R-2066 A) — COVER posts facing the target: the terrain's own cover round the one wall; only the points with
            //   the wall between them and the target (its near face) may answer.
            [FindCoverPosts.BlueprintId] = (nameof(FindCoverPosts),
                () => CaptureOnFlatGround(nameof(FindCoverPosts), FindCoverPosts.BlueprintId, 25f, terrainCover: true)),
            // ⭐ WL-4 W-12f — where to throw from: a donut round the target's last-known point at the ~18 m radius the node sets.
            [FindThrowingPosition.BlueprintId] = (nameof(FindThrowingPosition),
                () => CaptureOnFlatGround(nameof(FindThrowingPosition), FindThrowingPosition.BlueprintId, 18f)),
            [FindThreatsInView.BlueprintId] = (nameof(FindThreatsInView),
                () => CaptureOnFlatGround(nameof(FindThreatsInView), FindThreatsInView.BlueprintId, 60f, ForceId.Hostile)),
            // ⭐ CE-2165 V3 — the vehicle templates, the self a 7 × 3.6 × 2.4 m TANK: hide behind the wall from the terrain's own cover
            //   (pushed out to its hull), firing points round it, and shelter under a 4 m deck east of it (open ground: no answer).
            [FindVehicleHide.BlueprintId] = (nameof(FindVehicleHide),
                () => CaptureOnFlatGround(nameof(FindVehicleHide), FindVehicleHide.BlueprintId, 25f, tankSelf: true, terrainCover: true)),
            [FindVehicleFiringPoint.BlueprintId] = (nameof(FindVehicleFiringPoint),
                () => CaptureOnFlatGround(nameof(FindVehicleFiringPoint), FindVehicleFiringPoint.BlueprintId, 25f, tankSelf: true)),
            [FindShelter.BlueprintId] = (nameof(FindShelter),
                // ⚠ the deck is a WALKABLE SLAB (how the terrain models a floor or a bridge deck: it blocks sight, the ground under it
                //   is standable) — ⛔ not a floating prism: TryStandAt rejects any point inside a prism's footprint at any height.
                () => CaptureOnFlatGround(nameof(FindShelter), FindShelter.BlueprintId, 25f, tankSelf: true, walkables: new[]
                {
                    new Fdp.Toolkit.Terrain.TerrainWalkable
                    {
                        Kind = Fdp.Toolkit.Terrain.TerrainWalkableKind.Slab,
                        Vertices = new[] { new Vector3(5, 0, 4.5f), new Vector3(15, 0, 4.5f), new Vector3(15, 10, 4.5f), new Vector3(5, 10, 4.5f) },
                        Triangles = new[] { 0, 1, 2, 0, 2, 3 },
                        Min = new Vector2(5, 0), Max = new Vector2(15, 10), MinZ = 4.5f, MaxZ = 4.5f,
                    },
                })),
            // ⭐ CE-2236 (civilians CV-7) — a way INTO a building: two houses on flat ground (bt-range's house-2f), the north one's doors
            //   as authored, the south one's front LOCKED (no way in through it); no navmesh, so reachability keeps every candidate.
            [FindEnterableShelter.BlueprintId] = (nameof(FindEnterableShelter),
                () => CaptureOnFlatGround(nameof(FindEnterableShelter), FindEnterableShelter.BlueprintId, 40f, terrain: TwoHouses())),
            // ⭐ CE-13134 (Airfields §16b) — two runways on flat ground: the ends as pairs, nearest runway first; the spots of the runway slot 1's place names.
            [FindRunways.BlueprintId] = (nameof(FindRunways),
                () => CaptureOnFlatGround(nameof(FindRunways), FindRunways.BlueprintId, 3000f, terrain: TwoRunways())),
            [FindParkingSpots.BlueprintId] = (nameof(FindParkingSpots),
                () => CaptureOnFlatGround(nameof(FindParkingSpots), FindParkingSpots.BlueprintId, 3000f, terrain: TwoRunways())),
            // ⭐ CE-3922 — the asker is a station with a roof pad 10 m to its left (clear of the wall): on flat ground its one point lies at Z = 0.
            [FindPadSurface.BlueprintId] = (nameof(FindPadSurface),
                () => CaptureOnFlatGround(nameof(FindPadSurface), FindPadSurface.BlueprintId, 25f, dressSelf: MakeSelfAPadStation)),
            // ⭐ CE-13323 — the templates that had none
            [FindCoverPostsOutdoors.BlueprintId] = (nameof(FindCoverPostsOutdoors),
                () => CaptureOnFlatGround(nameof(FindCoverPostsOutdoors), FindCoverPostsOutdoors.BlueprintId, 25f, terrainCover: true)),
            [FindFightingPosition.BlueprintId] = (nameof(FindFightingPosition),
                () => CaptureOnFlatGround(nameof(FindFightingPosition), FindFightingPosition.BlueprintId, 30f, cover: Holes())),
            [FindFightingPositionNearPoint.BlueprintId] = (nameof(FindFightingPositionNearPoint),
                () => CaptureOnFlatGround(nameof(FindFightingPositionNearPoint), FindFightingPositionNearPoint.BlueprintId, 40f, cover: Holes(), configure: PointAt(10f, -20f))),
            [FindFightingPositionAtPoint.BlueprintId] = (nameof(FindFightingPositionAtPoint),
                () => CaptureOnFlatGround(nameof(FindFightingPositionAtPoint), FindFightingPositionAtPoint.BlueprintId, 15f, cover: Holes(), configure: PointAt(10f, -20f))),
            // ⭐ CE-13043 — the trench templates over a bent trench with a tee through the asker's spot (0, 0): ahead up the north leg, both ways, the walk to a point west
            [TrenchAhead.BlueprintId] = (nameof(TrenchAhead),
                () => CaptureOnFlatGround(nameof(TrenchAhead), TrenchAhead.BlueprintId, 40f, terrain: BentTrench(), configure: PointAt(0f, 15f))),
            [TrenchCornersNear.BlueprintId] = (nameof(TrenchCornersNear),
                () => CaptureOnFlatGround(nameof(TrenchCornersNear), TrenchCornersNear.BlueprintId, 30f, terrain: BentTrench())),
            [TrenchDistance.BlueprintId] = (nameof(TrenchDistance),
                () => CaptureOnFlatGround(nameof(TrenchDistance), TrenchDistance.BlueprintId, 60f, terrain: BentTrench(), configure: PointAt(-15f, 0f))),
            // the asker's one spot, seen or hidden by the threat he remembers (beyond the wall)
            [MoverExposure.BlueprintId] = (nameof(MoverExposure),
                () => CaptureOnFlatGround(nameof(MoverExposure), MoverExposure.BlueprintId, 1f, dressSelf: RememberAHostileBeyondTheWall)),
            // ⭐ CE-13362 — who waits at the CCS to be loaded: the stabilised P1 IS offered (first), the wounded too; an unhurt man and one beyond the radius are not
            [FindWaitingCasualties.BlueprintId] = (nameof(FindWaitingCasualties),
                () => CaptureOnFlatGround(nameof(FindWaitingCasualties), FindWaitingCasualties.BlueprintId, 8f, configure: WaitingAtCcs)),
            // ⭐ CE-13362 — the treatment ask over the same men: the stabilised P1 is NOT offered (someone has treated him), the wounded man is
            [FindCasualties.BlueprintId] = (nameof(FindCasualties),
                () => CaptureOnFlatGround(nameof(FindCasualties), FindCasualties.BlueprintId, 8f, configure: WaitingAtCcs)),
            // ⭐ CE-18125 — the police's first aid over the same men: as the treatment ask (no fire here)
            [FindCasualtiesToFetch.BlueprintId] = (nameof(FindCasualtiesToFetch),
                () => CaptureOnFlatGround(nameof(FindCasualtiesToFetch), FindCasualtiesToFetch.BlueprintId, 8f, configure: WaitingAtCcs)),
            [FindCollectionPoint.BlueprintId] = (nameof(FindCollectionPoint),
                () => CaptureOnFlatGround(nameof(FindCollectionPoint), FindCollectionPoint.BlueprintId, 60f, configure: CollectionMarkers)),
            [FindRoadCrossings.BlueprintId] = (nameof(FindRoadCrossings),
                () => CaptureOnFlatGround(nameof(FindRoadCrossings), FindRoadCrossings.BlueprintId, 50f, configure: Roads())),
            // ⚠ a house with a Garage door, the asker a station linked to it; the answer is the door's entity
            [FindBayDoor.BlueprintId] = (nameof(FindBayDoor),
                () => CaptureOnFlatGround(nameof(FindBayDoor), FindBayDoor.BlueprintId, 25f, terrain: OneHouse("cqb-village", "fire-station", new Vector2(0, 30)), dressSelf: MakeSelfAStationOfThatHouse)),
            [FindHoseStand.BlueprintId] = (nameof(FindHoseStand),
                () => CaptureOnFlatGround(nameof(FindHoseStand), FindHoseStand.BlueprintId, 18f, terrain: OneHouse("cqb-village", "house-2f", new Vector2(0, -30)))),
            [FindLandingZone.BlueprintId] = (nameof(FindLandingZone),
                () => CaptureOnFlatGround(nameof(FindLandingZone), FindLandingZone.BlueprintId, 800f, terrain: WideFlat())),
            [FindGunboatStation.BlueprintId] = (nameof(FindGunboatStation),
                () => CaptureOnFlatGround(nameof(FindGunboatStation), FindGunboatStation.BlueprintId, 1000f, terrain: Sea())),
            [FindGunRunWater.BlueprintId] = (nameof(FindGunRunWater),
                () => CaptureOnFlatGround(nameof(FindGunRunWater), FindGunRunWater.BlueprintId, 300f, terrain: Sea())),
            // ⭐ CE-13322 — the scene plan's places (the scene = the target's spot, a cross of roads through it)
            [FindRendezvous.BlueprintId] = (nameof(FindRendezvous),
                () => CaptureOnFlatGround(nameof(FindRendezvous), FindRendezvous.BlueprintId, 20f, tankSelf: true, terrain: WideFlat(), configure: Roads(toward: new Vector2(200, -30), keepOut: 10f))),
            [FindCasualtyClearingStation.BlueprintId] = (nameof(FindCasualtyClearingStation),
                () => CaptureOnFlatGround(nameof(FindCasualtyClearingStation), FindCasualtyClearingStation.BlueprintId, 40f, configure: Roads(keepOut: 10f, casualtyAt: new Vector2(20, -20)))),
            [FindVehicleStand.BlueprintId] = (nameof(FindVehicleStand),
                () => CaptureOnFlatGround(nameof(FindVehicleStand), FindVehicleStand.BlueprintId, 60f, tankSelf: true,
                    configure: Roads(toward: new Vector2(40, -30), keepOut: 15f, casualtyAt: new Vector2(30, -30), lane: new[] { new Vector3(-60, -30, 0), new Vector3(0, -30, 0) }))),
            [FindEngineStand.BlueprintId] = (nameof(FindEngineStand),
                () => CaptureOnFlatGround(nameof(FindEngineStand), FindEngineStand.BlueprintId, 100f, tankSelf: true,
                    terrain: OneHouse("cqb-village", "house-2f", new Vector2(0, -30)), configure: RoomAim(Roads(roadY: -36f), new Vector3(2.1f, -28f, 1.5f)))),
        };

    /// <summary>⭐ CE-13043 — a 1 m trench (the <c>ditch</c> preset: a V and its boards) from (−20, 0) bending at (0, 0) north to (0, 20), and a branch teed off the north leg at (0, 10)
    /// running east to (12, 10).</summary>
    private static Fdp.Toolkit.Terrain.TerrainWorld BentTrench()
    {
        int n = 201;
        var flat = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f),
                                                          Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
        var none = new Fdp.Toolkit.Terrain.TerrainAssets();
        var parts = Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "t", "ditch", 0f, 0f, 1, new Vector2(-20f, 0f),
            new[] { new Vector2(-20f, 0f), Vector2.Zero, new Vector2(0f, 20f) }, flat, none, Array.Empty<string?>()).ToList();
        parts.AddRange(Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "b", "ditch", 0f, 0f, 2, new Vector2(0f, 10f),
            new[] { new Vector2(0f, 10f), new Vector2(12f, 10f) }, flat, none, Array.Empty<string?>()));
        var doc = new System.Text.Json.Nodes.JsonObject { ["type"] = "FeatureCollection",
            ["features"] = new System.Text.Json.Nodes.JsonArray(parts.Select(f => (System.Text.Json.Nodes.JsonNode)f.DeepClone()).ToArray()) };
        return Fdp.Toolkit.Terrain.TerrainWorldMerge.Merge(flat, Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
    }

    private static ManualCoverProvider Holes() => new(new[]
    {
        new CoverPoint { PositionX = 6f,  PositionY = -2f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.FightingPosition },
        new CoverPoint { PositionX = 12f, PositionY = -20f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.FightingPosition },
        new CoverPoint { PositionX = 18f, PositionY = -20f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.FightingPosition },
        new CoverPoint { PositionX = -25f, PositionY = 8f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.FightingPosition },
    });

    /// <summary>The fire is a point in the room, at the height a stream is aimed at (slot-1 point, over the other context).</summary>
    private static Action<EntityRepository, Entity> RoomAim(Action<EntityRepository, Entity> then, Vector3 at) => (repo, sensor) =>
    {
        then(repo, sensor);
        ref var s = ref repo.GetComponentRW<EqsSensor>(sensor);
        s.ContextSlot1 = Entity.Null;
        s.ContextPoint1 = at;
        s.ContextPointMask = EqsSensor.Point1Bit;
    };

    private static Action<EntityRepository, Entity> PointAt(float x, float y) => (repo, sensor) =>
    {
        ref var s = ref repo.GetComponentRW<EqsSensor>(sensor);
        s.ContextSlot1 = Entity.Null;
        s.ContextPoint1 = new Vector3(x, y, 0f);
        s.ContextPointMask = EqsSensor.Point1Bit;
    };

    private static void RememberAHostileBeyondTheWall(EntityRepository repo, Entity self)
    {
        var mem = new TargetMemory();
        TargetMemory.AddOrUpdateTarget(ref mem, entityId: 1L << 32, posX: 0f, posY: -30f, scoreBoost: 100f, tick: 1);
        repo.AddComponent(self, mem);
    }

    private static void CollectionMarkers(EntityRepository repo, Entity sensor)
    {
        foreach (var (x, y, name) in new[] { (10f, 5f, "CCS 1"), (-30f, 10f, "CCS 2"), (5f, -3f, "Rally") })
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)CollectionPointGenerator.PointMarkerType });
            repo.AddComponent(e, new EntityInfo { Name = name });
        }
    }

    private static void MakeSelfAStationOfThatHouse(EntityRepository repo, Entity self)
    {
        const long StationType = 9481;
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var station = new Fdp.Interfaces.TkbTemplate("golden bay station", StationType);
        station.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { BayForwardM = 30f });
        db.Register(station);
        repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        repo.AddComponent(self, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)StationType });
        repo.AddComponent(self, new RefKey { Value = "House" });
        var terrain = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!;
        for (int i = 0; i < terrain.Doors.Count; i++)
        {
            var door = repo.CreateEntity();
            repo.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = terrain.Doors[i].Key });
        }
    }

    /// <summary>A cross of roads through the scene (the target at (0, −30)): the scene context, its optional responders' place (slot 2), hazard, a man lying and the
    /// casualty lane.</summary>
    private static Action<EntityRepository, Entity> Roads(Vector2? toward = null, float keepOut = 0f, Vector2? casualtyAt = null, Vector3[]? lane = null, float roadY = -30f)
        => (repo, sensor) =>
        {
            var b = new CarKinem.Road.RoadNetworkBuilder();
            void Road(Vector2 from, Vector2 to, int first)
            {
                b.AddNode(from); b.AddNode(to);
                b.AddSegment(from, to - from, to, to - from, laneWidth: 3.5f, laneCount: 1, startNodeIdx: first, endNodeIdx: first + 1);
            }
            Road(new Vector2(-300, roadY), new Vector2(300, roadY), 0);
            Road(new Vector2(0, -300), new Vector2(0, 300), 2);
            repo.SetSingletonManaged(new CarKinem.Road.RoadNetworkHolder(b.Build(cellSize: 20f, gridWidth: 40, gridHeight: 40), takeOwnership: true));
            ref var s = ref repo.GetComponentRW<EqsSensor>(sensor);
            s.KeepOutRadius = keepOut;
            if (toward is { } t)
            {
                var place = repo.CreateEntity();
                repo.AddComponent(place, new SimTransform { Position = new Vector3(t, 0f), Rotation = Quaternion.Identity });
                s.ContextSlot2 = place;
            }
            if (casualtyAt is { } c)
            {
                var man = repo.CreateEntity();
                repo.AddComponent(man, new SimTransform { Position = new Vector3(c, 0f), Rotation = Quaternion.Identity });
                repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone });
                repo.GetSingletonUnmanaged<SpatialGridData>().Grid.Add(man, c);
            }
            if (lane != null)
            {
                var points = new EqsContextPoints { Count = lane.Length };
                for (int i = 0; i < lane.Length; i++) points.Set(i, lane[i]);
                repo.AddComponent(sensor, points);
            }
        };

    /// <summary>⭐ CE-13362 — men round a CCS at (10, 0): a stabilised P1, a wounded man, an unhurt man; a stabilised P1 beyond the 8 m.</summary>
    private static void WaitingAtCcs(EntityRepository repo, Entity sensor)
    {
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>()) repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EffectState>()) repo.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
        void Man(Vector2 at, float health, bool stabilised)
        {
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            if (stabilised) repo.AddComponent(man, new Fdp.Toolkit.Combat.EffectState { Stabilised = 1 });
        }
        Man(new Vector2(12f, 2f), 20f, stabilised: true);    // the police's P1, put down at the CCS — offered FIRST
        Man(new Vector2(8f, -3f), 50f, stabilised: false);   // a walking wounded who came — offered after
        Man(new Vector2(9f, 1f), 100f, stabilised: false);   // unhurt — never
        Man(new Vector2(40f, 0f), 20f, stabilised: true);    // beyond the radius — never
        ref var s = ref repo.GetComponentRW<EqsSensor>(sensor);
        s.ContextSlot1 = Entity.Null;   // ⭐ point-aimed, as the medic asks (AskTerrainAll): an entity in slot 1 would be the anchor instead
        s.ContextPoint1 = new Vector3(10f, 0f, 0f);
        s.ContextPointMask |= EqsSensor.Point1Bit;
    }

    /// <summary>Flat ground past every ring a wide template lays (beyond its bounds the terrain's outer hills start).</summary>
    private static Fdp.Toolkit.Terrain.TerrainWorld WideFlat() => new() { BoundsMin = new Vector2(-1500), BoundsMax = new Vector2(1500) };

    private static Fdp.Toolkit.Terrain.TerrainWorld Sea()
    {
        const string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-1500,-1500,1500,1500],\"groundZ\":-6},\"features\":["
            + "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"level\":0,\"depth\":6},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-1400,-1400],[1400,-1400],[1400,1400],[-1400,1400],[-1400,-1400]]]}}]}";
        return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(json, "sea", Fdp.Toolkit.Terrain.TerrainAssets.None);
    }

    private static void MakeSelfAPadStation(EntityRepository repo, Entity self)
    {
        const long StationType = 9480;
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var station = new Fdp.Interfaces.TkbTemplate("golden pad station", StationType);
        station.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Pad = new() { LeftM = 10f, HeightM = 10f } });
        db.Register(station);
        repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        repo.AddComponent(self, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)StationType });
    }

    private static Fdp.Toolkit.Terrain.TerrainWorld TwoRunways() => new()
    {
        Name = "runways", BoundsMin = new Vector2(-3000), BoundsMax = new Vector2(3000),
        Runways = new[] { new Fdp.Toolkit.Terrain.TerrainRunway("far", new(-1000, 900, 0), new(1000, 900, 0), 45f), new Fdp.Toolkit.Terrain.TerrainRunway("near", new(0, -30, 0), new(1200, -30, 0), 45f) },
    };

    /// <summary>Stage 7a's window database: two window points that see the target past the wall's ends, one behind the wall, and a
    /// Cover point at the same range that a window ask must never answer (one kind per query).</summary>
    private static ManualCoverProvider Windows() => new(new[]
    {
        new CoverPoint { PositionX = 0f,   PositionY = -5f, DirectionY = -1f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.WindowFiring },
        new CoverPoint { PositionX = 28f,  PositionY = -5f, DirectionY = -1f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.WindowFiring },
        new CoverPoint { PositionX = -27f, PositionY = -8f, DirectionY = -1f, Quality = 1f, StanceHeight = 1, Kind = CoverKind.WindowFiring },
        new CoverPoint { PositionX = 26f,  PositionY = -6f, DirectionY = -1f, Quality = 1f, StanceHeight = 2, Kind = CoverKind.Cover },
    });

    /// <summary>One building of a recipe terrain's templates, alone on flat ground at <paramref name="at"/>.</summary>
    private static Fdp.Toolkit.Terrain.TerrainWorld OneHouse(string recipe, string template, Vector2 at)
    {
        var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), recipe);
        string geojson = "{\"type\":\"FeatureCollection\",\"features\":["
            + $"{{\"type\":\"Feature\",\"properties\":{{\"kind\":\"building\",\"template\":\"{template}\",\"label\":\"House\",\"baseZ\":0,\"rotation\":0}},"
            + $"\"geometry\":{{\"type\":\"Point\",\"coordinates\":[{at.X},{at.Y}]}}}}"
            + "]}";
        return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(geojson, "one-house", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
    }

    /// <summary>Two bt-range <c>house-2f</c> buildings on flat ground, one 20 m north of the self, one 25 m south with its front locked.</summary>
    private static Fdp.Toolkit.Terrain.TerrainWorld TwoHouses()
    {
        var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
        const string geojson = "{\"type\":\"FeatureCollection\",\"features\":["
            + "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"template\":\"house-2f\",\"label\":\"North House\",\"baseZ\":0,\"rotation\":0},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,20]}},"
            + "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"template\":\"house-2f\",\"label\":\"South House\",\"baseZ\":0,\"rotation\":0,\"doors\":{\"front\":\"locked\"}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[0,-25]}}"
            + "]}";
        return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(geojson, "two-houses", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
    }

    [Fact]
    public void RegisteredTemplates_AllHaveAGoldenScenario()
    {
        var discovered = EqsGolden.DiscoverEqsTemplateTypes();
        Assert.NotEmpty(discovered); // success condition 1: at least the starter set exists.

        // Every discovered template must have a deterministic capture scenario, keyed by its
        // BlueprintId. We resolve BlueprintId from a public const on the template type.
        var missing = new List<string>();
        foreach (var t in discovered)
        {
            var idField = t.GetField("BlueprintId",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            Assert.True(idField != null,
                $"Template {t.FullName} must expose a public const uint BlueprintId.");
            uint id = (uint)idField!.GetValue(null)!;
            if (!Scenarios.ContainsKey(id))
                missing.Add($"{t.FullName} (BlueprintId=0x{id:X8})");
        }

        Assert.True(missing.Count == 0,
            "New [EqsTemplate] starter template(s) without a flat-terrain golden scenario: " +
            string.Join(", ", missing) + ". Add a deterministic scenario to EqsFlatTerrainGoldenTests.");
    }

    [Fact]
    public void FindCoverFromTarget_FlatTerrain_MatchesGolden()
    {
        RunGoldenForTemplate(nameof(FindCoverFromTarget));
    }

    [Theory]
    [InlineData(nameof(FindOpenFiringPosition))]
    [InlineData(nameof(FindFlankingPosition))]
    [InlineData(nameof(FindSafeRetreatPoint))]
    [InlineData(nameof(FindThreatsInView))]
    [InlineData(nameof(FindWindowFiringPosition))]
    [InlineData(nameof(FindThrowingPosition))]
    [InlineData(nameof(FindVehicleHide))]
    [InlineData(nameof(FindVehicleFiringPoint))]
    [InlineData(nameof(FindShelter))]
    [InlineData(nameof(FindEnterableShelter))]
    [InlineData(nameof(FindDefensiveWindowPosts))]
    [InlineData(nameof(FindWindowPostsAllRound))]
    [InlineData(nameof(FindDefensiveWindowSetBackPosts))]
    [InlineData(nameof(FindWindowSetBackPostsAllRound))]
    [InlineData(nameof(FindWindowSetBackPosition))]
    [InlineData(nameof(FindRoofPosts))]
    [InlineData(nameof(FindCoverPosts))]
    [InlineData(nameof(FindRunways))]
    [InlineData(nameof(FindParkingSpots))]
    [InlineData(nameof(FindPadSurface))]
    [InlineData(nameof(FindCoverPostsOutdoors))]
    [InlineData(nameof(FindFightingPosition))]
    [InlineData(nameof(FindFightingPositionNearPoint))]
    [InlineData(nameof(FindFightingPositionAtPoint))]
    [InlineData(nameof(TrenchAhead))]
    [InlineData(nameof(TrenchCornersNear))]
    [InlineData(nameof(TrenchDistance))]
    [InlineData(nameof(MoverExposure))]
    [InlineData(nameof(FindCollectionPoint))]
    [InlineData(nameof(FindRoadCrossings))]
    [InlineData(nameof(FindBayDoor))]
    [InlineData(nameof(FindHoseStand))]
    [InlineData(nameof(FindLandingZone))]
    [InlineData(nameof(FindGunboatStation))]
    [InlineData(nameof(FindGunRunWater))]
    [InlineData(nameof(FindRendezvous))]
    [InlineData(nameof(FindCasualtyClearingStation))]
    [InlineData(nameof(FindVehicleStand))]
    [InlineData(nameof(FindEngineStand))]
    [InlineData(nameof(FindWaitingCasualties))]   // ⭐ CE-13362
    [InlineData(nameof(FindCasualtiesToFetch))]   // ⭐ CE-18125
    [InlineData(nameof(FindCasualties))]          // ⭐ CE-13362 — its golden was missing (the coverage rule was red)
    public void TerrainStarterTemplate_FlatTerrain_MatchesGolden(string template) => RunGoldenForTemplate(template);

    [Fact]
    public void EntitiesOfForceInArea_FlatTerrain_MatchesGolden()
    {
        RunGoldenForTemplate(nameof(Hrot.SimHost.Systems.EntitiesOfForceInArea));
    }

    // ── core capture/compare driver ────────────────────────────────────────────

    private static void RunGoldenForTemplate(string templateName)
    {
        var scenario = Scenarios.Single(kv => kv.Value.Name == templateName).Value;
        EqsGoldenTemplate actual = scenario.Capture();

        if (EqsGolden.CaptureMode)
        {
            EqsGolden.Write(actual);
            return;
        }

        EqsGoldenTemplate golden = EqsGolden.Read(templateName);
        var diffs = EqsGolden.Compare(golden, actual);
        Assert.True(diffs.Count == 0,
            $"Flat-terrain parity gate (P3D-403) FAILED for {templateName}:\n  " +
            string.Join("\n  ", diffs));

#if EQS_HAS_POSITIONZ
        // P3D-403: the only new information on flat ground is a constant Z ≈ 0.
        // ⭐ CE-2275 D-2g — a ROOF post stands on the roof (6 m) by definition: the one template whose every answer is off the ground.
        // ⭐ CE-13043 — and the trench templates: a trench answer stands on the boards (1.5 m down) by definition
        if (templateName != nameof(FindRoofPosts) && templateName != nameof(FindBayDoor)
            && templateName != nameof(TrenchAhead) && templateName != nameof(TrenchCornersNear) && templateName != nameof(TrenchDistance))
            Assert.True(actual.MaxAbsPositionZ <= 1e-3f,
                $"Flat-terrain PositionZ expected ≈0 but max |Z| = {actual.MaxAbsPositionZ:R}");
#endif
    }

    // ── per-template deterministic flat scenarios ──────────────────────────────

    private static EqsGoldenTemplate CaptureFindCoverFromTarget()
    {
        using var harness = new EditorHarness();

        // Flat map: every cover point at Z = 0. Three points west of x=2 are covered (survive),
        // one east is exposed (rejected). Distinct Y => distinct distance => distinct, ordered score.
        var provider = new ManualCoverProvider(new[]
        {
            new CoverPoint { PositionX = 0f, PositionY = 5f,  Quality = 1f }, // covered
            new CoverPoint { PositionX = 0f, PositionY = 10f, Quality = 1f }, // covered
            new CoverPoint { PositionX = 0f, PositionY = 15f, Quality = 1f }, // covered
            new CoverPoint { PositionX = 9f, PositionY = 0f,  Quality = 1f }, // exposed (rejected)
        });
        harness.Repo.SetSingletonManaged<ICoverProvider>(provider);

        var registry = new SimpleEqsTemplateRegistry();
        registry.Register(FindCoverFromTarget.Build(new MockLosService()));
        harness.Repo.SetSingletonManaged<IEqsTemplateRegistry>(registry);

        var observer = harness.Repo.CreateEntity();
        harness.Repo.AddComponent(observer, new SimTransform
        {
            Position = Vector3.Zero,
            Rotation = Quaternion.Identity,
        });

        var mem = new TargetMemory();
        TargetMemory.AddOrUpdateTarget(ref mem, entityId: (long)harness.Repo.CreateEntity().PackedValue, posX: 20f, posY: 0f, scoreBoost: 100f, tick: 1);
        harness.Repo.AddComponent(observer, mem);

        var targetEntity = harness.Repo.CreateEntity();
        harness.Repo.AddComponent(targetEntity, new SimTransform
        {
            Position = new Vector3(20f, 0f, 0f),
            Rotation = Quaternion.Identity,
        });

        harness.Repo.AddComponent(observer, new EqsSensor
        {
            BlueprintId     = FindCoverFromTarget.BlueprintId,
            Epoch           = 1,
            SearchRadius    = 25f,
            ThreatThreshold = 50f,
            ContextSlot1    = targetEntity,
        });
        harness.Repo.AddComponent(observer, new NetworkIdentity { Value = 8101 });

        bool ready = harness.PumpUntil(
            () => harness.Repo.HasComponent<EqsCognitiveBuffer>(observer)
               && harness.Repo.GetComponentRO<EqsCognitiveBuffer>(observer).IsReady
               && harness.Repo.GetComponentRO<EqsCognitiveBuffer>(observer).Count > 0,
            timeoutMs: 5000);
        Assert.True(ready, "FindCoverFromTarget golden scenario produced no results within 5 s");

        ref readonly var buffer = ref harness.Repo.GetComponentRO<EqsCognitiveBuffer>(observer);
        var golden = new EqsGoldenTemplate
        {
            Name        = nameof(FindCoverFromTarget),
            BlueprintId = FindCoverFromTarget.BlueprintId,
            Count       = buffer.Count,
        };

        var span = buffer.GetSpanRO();
        for (int i = 0; i < buffer.Count; i++)
        {
            ref readonly var r = ref span[i];
            golden.Rows.Add(new EqsGoldenRow
            {
                EntityId        = r.EntityId,
                PositionX       = r.PositionX,
                PositionY       = r.PositionY,
                Score           = r.Score,
                Flags           = r.Flags,
                FlagsMeaningful = r.FlagsMeaningful,
            });
#if EQS_HAS_POSITIONZ
            golden.MaxAbsPositionZ = MathF.Max(golden.MaxAbsPositionZ, MathF.Abs(r.PositionZ));
#endif
        }

        // Cleanup the EqsResultPool native array allocated by the solver.
        if (harness.Repo.HasSingleton<EqsResultPool>())
        {
            var pool = harness.Repo.GetSingleton<EqsResultPool>();
            if (pool.Results.IsCreated)
                pool.Results.Dispose();
        }

        return golden;
    }

    /// <summary>
    /// The area query's EQS form on flat ground: a ±15 m square around (50, 50); two live hostiles
    /// inside, one hostile outside, one hostile wreck inside, one friendly inside. ⭐ Runs the real
    /// solver on a plain SimHost world with the PRODUCTION registry — not <see cref="EditorHarness"/>,
    /// whose EQS pumping is red on the base commit for reasons unrelated to templates.
    /// </summary>
    private static EqsGoldenTemplate CaptureEntitiesOfForceInArea()
    {
        using var repo = new EntityRepository();
        Hrot.SimHost.SimHostComponentRegistry.RegisterAll(repo);
        EqsTemplateRegistry.InstallDefault(repo);

        var area = repo.CreateEntity();
        repo.AddComponent(area, new SimTransform { Position = new Vector3(50f, 50f, 0f), Rotation = Quaternion.Identity });
        var ecb = (EntityCommandBuffer)((ISimulationView)repo).GetCommandBuffer();
        ecb.AddManagedComponent(area, new Hrot.Map.Common.Components.EditablePolyline
        {
            Points = new List<Vector2> { new(-15f, -15f), new(15f, -15f), new(15f, 15f), new(-15f, 15f) },
        });
        ecb.Playback(repo);

        Entity Unit(float x, float y, ForceId force, float? health = null)
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(e, new EntityInfo { ForceId = force });
            if (health is float h) repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = h, Max = 100f });
            return e;
        }
        Unit(50f, 50f, ForceId.Hostile);
        Unit(60f, 40f, ForceId.Hostile);
        Unit(80f, 80f, ForceId.Hostile);          // outside
        Unit(45f, 55f, ForceId.Hostile, 0f);      // wreck
        Unit(55f, 55f, ForceId.Friend);           // friendly

        var sensor = repo.CreateEntity();
        repo.AddComponent(sensor, Hrot.SimHost.Systems.EntitiesOfForceInArea.SensorFor(area, ForceId.Hostile));
        repo.AddComponent(sensor, new EqsCognitiveBuffer());

        var view = (ISimulationView)repo;
        new Hrot.SimHost.Systems.EqsSolverSystem().Execute(view, 0.1f);
        ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(repo);
        repo.Bus.SwapBuffers();
        new Hrot.SimHost.Systems.EqsResultUpdateSystem().Execute(view, 0.1f);

        ref readonly var buffer = ref repo.GetComponentRO<EqsCognitiveBuffer>(sensor);
        Assert.True(buffer.IsReady, "EntitiesOfForceInArea golden scenario produced no result");
        var golden = new EqsGoldenTemplate
        {
            Name        = nameof(Hrot.SimHost.Systems.EntitiesOfForceInArea),
            BlueprintId = Hrot.SimHost.Systems.EntitiesOfForceInArea.BlueprintId,
            Count       = buffer.Count,
        };
        // Order is not part of the contract (all scores are 0 — design §17.5) ⇒ record rows sorted.
        var span = buffer.GetSpanRO();
        var rows = new List<EqsResult>();
        for (int i = 0; i < buffer.Count; i++) rows.Add(span[i]);
        foreach (var r in rows.OrderBy(r => r.EntityId))
        {
            golden.Rows.Add(new EqsGoldenRow
            {
                EntityId        = r.EntityId,
                PositionX       = r.PositionX,
                PositionY       = r.PositionY,
                Score           = r.Score,
                Flags           = r.Flags,
                FlagsMeaningful = r.FlagsMeaningful,
            });
#if EQS_HAS_POSITIONZ
            golden.MaxAbsPositionZ = MathF.Max(golden.MaxAbsPositionZ, MathF.Abs(r.PositionZ));
#endif
        }

        if (repo.HasSingleton<EqsResultPool>())
        {
            var pool = repo.GetSingleton<EqsResultPool>();
            if (pool.Results.IsCreated) pool.Results.Dispose();
        }
        return golden;
    }

    /// <summary>
    /// ⭐ EQS §19.6 — one flat world for the terrain starter templates: ground Z = 0, one 3 m wall along x ∈ [−20, 20] at
    /// y = −10. Self at the origin, the target at (0, −30) beyond the wall, a hostile in the open at (10, 0) and one behind the
    /// wall at (0, −40), a friendly at (5, 5). Runs the real solver with the PRODUCTION registry (as
    /// <see cref="CaptureEntitiesOfForceInArea"/>), so the templates are the ones a blueprint gets.
    /// </summary>
    private static EqsGoldenTemplate CaptureOnFlatGround(string name, uint blueprintId, float radius, ForceId? threats = null,
        ICoverProvider? cover = null, bool tankSelf = false, bool terrainCover = false, Fdp.Toolkit.Terrain.TerrainWalkable[]? walkables = null,
        Fdp.Toolkit.Terrain.TerrainWorld? terrain = null, Action<EntityRepository, Entity>? dressSelf = null, Action<EntityRepository, Entity>? configure = null)
    {
        using var repo = new EntityRepository();
        Hrot.SimHost.SimHostComponentRegistry.RegisterAll(repo);
        EqsTemplateRegistry.InstallDefault(repo);
        repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
        var wall = new[] { new Vector2(-20, -10), new Vector2(20, -10), new Vector2(20, -9.5f), new Vector2(-20, -9.5f) };
        var prisms = new List<Fdp.Toolkit.Terrain.TerrainPrism>
        {
            new Fdp.Toolkit.Terrain.TerrainPrism
            {
                Kind = Fdp.Toolkit.Terrain.TerrainPrismKind.Wall, Footprint = wall, BaseZ = 0, TopZ = 3,
                Min = new Vector2(-20, -10), Max = new Vector2(20, -9.5f),
            },
        };
        var world = terrain ?? new Fdp.Toolkit.Terrain.TerrainWorld
        {
            BoundsMin = new Vector2(-100, -100), BoundsMax = new Vector2(100, 100), Prisms = prisms.ToArray(),
            Walkables = walkables ?? Array.Empty<Fdp.Toolkit.Terrain.TerrainWalkable>(),
        };
        repo.SetSingletonManaged(world);
        if (cover != null) repo.SetSingletonManaged(cover);
        else if (terrainCover) repo.SetSingletonManaged<ICoverProvider>(TerrainCoverProvider.Build(world));
        using var grid = new GridOwner(SpatialHashGrid.Create(100, 100, 5f, 64, Fdp.Core.Collections.Allocator.Persistent));
        grid.Grid.Clear();
        repo.SetSingleton(new SpatialGridData { Grid = grid.Grid });

        Entity Unit(float x, float y, ForceId force)
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(e, new EntityInfo { ForceId = force });
            grid.Grid.Add(e, new Vector2(x, y));
            return e;
        }
        var self   = Unit(0, 0, ForceId.Friend);
        dressSelf?.Invoke(repo, self);
        if (tankSelf)
        {
            repo.AddComponent(self, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Tank, Length = 7f, Width = 3.6f });
            repo.AddComponent(self, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3.5f, Height = 2.4f });
        }
        var target = Unit(0, -30, ForceId.Hostile);
        Unit(10, 0, ForceId.Hostile);
        Unit(0, -40, ForceId.Hostile);
        Unit(5, 5, ForceId.Friend);

        var sensor = repo.CreateEntity();
        repo.AddComponent(sensor, new EqsSensor
        {
            BlueprintId = blueprintId, Epoch = 1, SearchRadius = radius,
            FactionFilter = threats is ForceId f ? 1u << (int)f : 0u,
            ContextSlot0 = self, ContextSlot1 = target,
        });
        repo.AddComponent(sensor, new EqsCognitiveBuffer());
        configure?.Invoke(repo, sensor);

        var view = (ISimulationView)repo;
        new Hrot.SimHost.Systems.EqsSolverSystem().Execute(view, 0.1f);
        ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(repo);
        repo.Bus.SwapBuffers();
        new Hrot.SimHost.Systems.EqsResultUpdateSystem().Execute(view, 0.1f);

        ref readonly var buffer = ref repo.GetComponentRO<EqsCognitiveBuffer>(sensor);
        Assert.True(buffer.IsReady, $"{name} golden scenario produced no result");
        var golden = new EqsGoldenTemplate { Name = name, BlueprintId = blueprintId, Count = buffer.Count };
        var span = buffer.GetSpanRO();
        for (int i = 0; i < buffer.Count; i++)
        {
            ref readonly var r = ref span[i];
            golden.Rows.Add(new EqsGoldenRow
            {
                EntityId = r.EntityId, PositionX = r.PositionX, PositionY = r.PositionY,
                Score = r.Score, Flags = r.Flags, FlagsMeaningful = r.FlagsMeaningful,
            });
#if EQS_HAS_POSITIONZ
            golden.MaxAbsPositionZ = MathF.Max(golden.MaxAbsPositionZ, MathF.Abs(r.PositionZ));
#endif
        }
        if (repo.HasSingleton<EqsResultPool>())
        {
            var pool = repo.GetSingleton<EqsResultPool>();
            if (pool.Results.IsCreated) pool.Results.Dispose();
        }
        if (repo.HasSingletonManaged<CarKinem.Road.RoadNetworkHolder>()) repo.GetSingletonManaged<CarKinem.Road.RoadNetworkHolder>()!.Dispose();
        return golden;
    }

    private sealed class GridOwner : IDisposable
    {
        public SpatialHashGrid Grid;
        public GridOwner(SpatialHashGrid grid) => Grid = grid;
        public void Dispose() => Grid.Dispose();
    }
}

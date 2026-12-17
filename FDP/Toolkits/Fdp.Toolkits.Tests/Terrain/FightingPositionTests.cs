using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, D-4; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — the fighting position's own suite: the earthwork IS the position
    /// (<see cref="FightingPositions.Of"/>, FP-1/FP-2), the brain finds a FREE one through the cover database (FP-5), and the muscle tells a man he is in one (FP-3/FP-4).
    /// </summary>
    public class FightingPositionTests
    {
        private static TerrainWorld FlatBase()
        {
            int n = 201;
            return new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
        }

        private static System.Text.Json.Nodes.JsonObject Earthwork(string key, string mode, uint order, Vector2 at, float heading, params Vector2[] line)
            => FeatureExpander.OfKind(TerrainFeature.Ground, key, mode, heading, 0f, order, at, line, FlatBase(), new TerrainAssets(), Array.Empty<string?>())[0];

        /// <summary>A flat world with a foxhole at (0, −40) facing east, a 1 m ditch along y = 0 and an anti-tank ditch along y = 30.</summary>
        private static TerrainWorld Works()
        {
            var doc = new System.Text.Json.Nodes.JsonObject
            {
                ["type"] = "FeatureCollection",
                ["features"] = new System.Text.Json.Nodes.JsonArray(
                    Earthwork("d", "ditch", 1, Vector2.Zero, 0f, new Vector2(-10f, 0f), new Vector2(10f, 0f)),
                    Earthwork("a", "at-ditch", 2, Vector2.Zero, 0f, new Vector2(-20f, 30f), new Vector2(20f, 30f)),
                    Earthwork("f", "foxhole", 3, new Vector2(0f, -40f), 90f)),
            };
            return TerrainWorldMerge.Merge(FlatBase(), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>
        /// FP-1 / FP-2 — a foxhole is a pair of positions at its centre, facing each long side; a 1 m ditch is a trench with a bay every 2.5 m facing each bank; an anti-tank
        /// ditch (2 m) is no position (too deep to fire out of). 🔴 Red-proof: no depth ceiling ⇒ the anti-tank ditch gives positions.
        /// </summary>
        [Fact]
        public void TheEarthworkIsThePosition_AFoxholeAPair_ATrenchABayEvery25m_NotAnAntiTankDitch()
        {
            var list = new List<FightingPosition>();
            FightingPositions.Of(Works(), list);
            var fox = list.Where(p => p.Kind == FightingPositionKind.Foxhole).ToList();
            Assert.Equal(2, fox.Count);
            Assert.All(fox, p => Assert.True(Vector2.Distance(new Vector2(p.At.X, p.At.Y), new Vector2(0f, -40f)) < 0.2f));
            Assert.Equal(-1f, fox[0].At.Z, 2);                                                          // on its floor
            Assert.True(Vector2.Dot(fox[0].LipFacing, fox[1].LipFacing) < -0.99f);                     // facing opposite lips
            var trench = list.Where(p => p.Kind == FightingPositionKind.Trench).ToList();
            Assert.Equal(2 * 8, trench.Count);                                                          // 20 m (+ squared ends) / 2.5 m, a pair per bay
            Assert.All(trench, p => Assert.InRange(p.At.Y, -0.2f, 0.2f));                               // on the 1 m ditch's floor, never the anti-tank ditch's
            Assert.All(trench, p => Assert.Equal(1f, p.Depth, 2));
        }

        /// <summary>FP-5 — the cover database serves them as <see cref="CoverKind.FightingPosition"/> points (the brain's EQS source), beside the ditch's plain cover points,
        /// which stay. 🔴 Red-proof: no <c>AddFightingPositions</c> ⇒ none of that kind.</summary>
        [Fact]
        public void TheCoverDatabase_ServesThemAsFightingPositionPoints_PlainCoverStays()
        {
            var cover = TerrainCoverProvider.Build(Works());
            Span<CoverPoint> buf = stackalloc CoverPoint[256];
            int holes = cover.GetCoverPointsInRadius(new Vector2(0f, -40f), 3f, buf, CoverKind.FightingPosition);
            Assert.Equal(2, holes);
            Assert.Equal(1, buf[0].StanceHeight);                                                         // 1 m deep: a crouch's cover
            Assert.True(cover.GetCoverPointsInRadius(new Vector2(0f, 0f), 3f, buf, CoverKind.Cover) > 0);
        }

        private static (EntityRepository Repo, Entity Man) ManOn(TerrainWorld world, Vector2 at, float yaw)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<FightingPositionOccupant>();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(world);
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1f });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(at, world.GroundHeightAt(at.X, at.Y)), Rotation = SimMath.FromYaw(yaw) });
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            return (repo, man);
        }

        /// <summary>
        /// FP-3 / FP-4 — a man on the foxhole's floor is told he is in it (its point, the lip he faces — the one nearest his own facing — its depth, its kind); climbing out removes
        /// it; a man on the open ground next to it never gets it. 🔴 Red-proof: no depth test in <c>TryStandingIn</c> ⇒ the man on the rim is "in" it.
        /// </summary>
        [Fact]
        public void AManOnTheFloorIsInIt_FacingTheNearerLip_OutOfItWhenHeClimbsOut()
        {
            var world = Works();
            var sys = new FightingPositionOccupancySystem();
            var fox = new List<FightingPosition>(); FightingPositions.Of(world, fox);
            var lip = fox.First(p => p.Kind == FightingPositionKind.Foxhole).LipFacing;
            var (repo, man) = ManOn(world, new Vector2(0.2f, -40f), MathF.Atan2(lip.Y, lip.X) + 0.3f);
            sys.Execute(repo, 1f / 60f);
            Assert.True(repo.HasComponent<FightingPositionOccupant>(man));
            var o = repo.GetComponentRO<FightingPositionOccupant>(man);
            Assert.Equal(FightingPositionKind.Foxhole, o.Kind);
            Assert.Equal(1f, o.Depth, 2);
            Assert.True(Vector2.Dot(o.LipFacing, lip) > 0.99f, "the lip he faces, not the one behind him");
            // he climbs out onto the open ground beside it
            repo.SetComponent(man, new SimTransform { Position = new Vector3(0f, -36f, world.GroundHeightAt(0f, -36f)), Rotation = SimMath.FromYaw(0f) });
            sys.Execute(repo, 1f / 60f);
            Assert.False(repo.HasComponent<FightingPositionOccupant>(man));
            // standing on the rim over the point (ground level, not its floor) is not "in" it
            repo.SetComponent(man, new SimTransform { Position = new Vector3(0f, -40f, 0f), Rotation = SimMath.FromYaw(0f) });
            sys.Execute(repo, 1f / 60f);
            Assert.False(repo.HasComponent<FightingPositionOccupant>(man));
            repo.Dispose();
        }
    }
}

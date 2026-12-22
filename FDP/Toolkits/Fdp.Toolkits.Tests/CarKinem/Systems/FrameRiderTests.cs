using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐ <c>CE-3607</c> (underground stage C3; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.2, §7.4,
    /// PLAN_Buried_And_Moving_Buildings.md C3) — a man's OWN step marks him <see cref="Aboard"/> a moving building and traces every step near one
    /// against its walls. The frame is <c>assets/buildings/frame-platform</c> (a 10 × 6 m deck, a full-height south wall with a 2 m gap at local
    /// x 4…6, a 1 m railing on the north, both ends open), standing still here — C4 moves it.
    /// </summary>
    public class FrameRiderTests
    {
        private const int FrameNetworkId = 4242;

        private static TerrainWorld Flat()
            => TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-200,-200,200,200],"groundZ":0},"features":[]}""", "c3",
                TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));

        /// <summary>A walker following a path east along y = 0 at 1.5 m/s, starting at (<paramref name="startX"/>, 0), and the platform at <paramref name="frameAt"/>, turned <paramref name="frameYawDeg"/>.</summary>
        private static (EntityRepository Repo, Entity Man, Entity Frame, TrajectoryPoolManager Pool) World(float startX, Vector3 frameAt, float frameYawDeg)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<Aboard>();
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            repo.SetSingletonManaged(Flat());

            var frame = repo.CreateEntity();
            repo.AddComponent(frame, new FramedBuilding { Template = new FixedString32("frame-platform") });
            repo.AddComponent(frame, new SimTransform { Position = frameAt, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, frameYawDeg * MathF.PI / 180f) });
            repo.AddComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = FrameNetworkId });

            var pool = new TrajectoryPoolManager();
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(-10f, 0f, 0f), new Vector3(100f, 0f, 0f) }, 7);
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            repo.AddComponent(e, new SimTransform { Position = new Vector3(startX, 0f, 0f), Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity());
            repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(e, new NavState
            {
                Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 7, ProgressS = startX + 10f,
                TargetSpeed = 1.5f, ArrivalRadius = 1f, FinalDestination = new Vector3(100f, 0f, 0f),
            });
            return (repo, e, frame, pool);
        }

        private static FramePose PoseOf(EntityRepository repo, Entity frame)
        {
            var t = repo.GetComponent<SimTransform>(frame);
            Quaternion q = t.Rotation;
            return new FramePose { Position = t.Position, Rotation = q, Inverse = Quaternion.Conjugate(q) };
        }

        /// <summary>
        /// ⭐ C3 ① + ② — walking ACROSS the platform (in at its open west end, out at its east end): the step onto the deck adds <see cref="Aboard"/> WITH
        /// its value (the first tick it is there, it names the frame and his place in it), it follows him while he walks, and the step back onto the
        /// ground removes it. 🔴 Red-proofs: the value left default on the add (added, to be written later) ⇒ the first-tick check; the removal
        /// skipped ⇒ the end check.
        /// </summary>
        [Fact]
        public void CE3607_SteppingOntoAFramesFloor_AddsAboardWithItsValue_AndSteppingOffRemovesIt()
        {
            var (repo, man, frame, pool) = World(0f, new Vector3(5f, -3f, 0f), 0f);   // the deck spans x 5…15, y −3…3
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var pose = PoseOf(repo, frame);
            bool wasAboard = false; int ticksAboard = 0; float maxX = 0f;
            for (int i = 0; i < 16 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(man).Position;
                maxX = MathF.Max(maxX, p.X);
                bool aboard = repo.HasComponent<Aboard>(man);
                if (aboard)
                {
                    var a = repo.GetComponent<Aboard>(man);
                    Assert.Equal(FrameNetworkId, a.Frame.NetworkId);
                    var want = pose.ToLocal(p);
                    Assert.True(Vector3.Distance(want, a.Local) < 0.05f, $"tick {i}{(wasAboard ? "" : " (the add)")}: Local {a.Local}, he stands at {want} in the frame");
                    Assert.True(MathF.Abs(a.LocalYaw) < 0.2f, $"tick {i}: he walks along the frame's +X, LocalYaw {a.LocalYaw}");
                    ticksAboard++;
                }
                if (p.X > 6f && p.X < 14f) Assert.True(aboard, $"tick {i}: on the deck at x {p.X:0.00}, z {p.Z:0.00}, and not aboard");
                if (p.X < 4.5f || p.X > 15.5f) Assert.False(aboard, $"tick {i}: on the ground at x {p.X:0.00} and still aboard");
                wasAboard = aboard;
            }
            Assert.True(maxX > 17f, $"he never crossed the platform (x {maxX:0.0})");
            Assert.True(ticksAboard > 60 * 5, $"aboard for {ticksAboard} ticks only");
            Assert.False(repo.HasComponent<Aboard>(man));
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ C3 ③ (design §7.4) — a man walking at a frame's WALL never passes it: on the deck, his path runs east into the solid part of the south wall
        /// (the platform turned 90°: the wall stands at world x 8, its gap at y 2…4), and every step near a frame is traced against its walls — no
        /// navmesh holds him here (the test world has none), so nothing else would. 🔴 Red-proof: the near-a-frame trace off ⇒ he walks through.
        /// </summary>
        [Fact]
        public void CE3607_AManWalkingAtAFramesWall_NeverPassesIt()
        {
            var (repo, man, frame, pool) = World(4f, new Vector3(8f, -2f, 0f), 90f);   // the deck spans x 2…8, y −2…8; its south wall at x 8
            var p0 = repo.GetComponent<SimTransform>(man);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float maxX = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                maxX = MathF.Max(maxX, repo.GetComponent<SimTransform>(man).Position.X);
            }
            Assert.True(maxX > 7f, $"he never reached the wall (x {maxX:0.00}) — else this proves nothing");
            Assert.True(maxX < 7.9f, $"he passed the wall at x 8 (reached x {maxX:0.00})");
            pool.Dispose();
            repo.Dispose();
        }
        /// <summary>The frame <paramref name="frame"/> carried by a chain of <paramref name="carriers"/> vehicles: it stands Aboard the first, the first Aboard the next …</summary>
        private static void Nest(EntityRepository repo, Entity frame, int carriers)
        {
            var carried = frame;
            for (int k = 0; k < carriers; k++)
            {
                var next = repo.CreateEntity();
                repo.AddComponent(next, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 5000 + k });
                repo.AddComponent(carried, new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, next) });
                carried = next;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3623</c> ② (design §7.9) — THE BOARDING CAP ON FOOT: the platform carried by 4 vehicles (boarding it would be a 5th carrier) REFUSES the step —
        /// the man stops at its edge and is never aboard; carried by 3 he boards; and a man ALREADY aboard the too-deep one walks on (never thrown off).
        /// 🔴 Red-proof: <c>Riding.MayBoard</c> always true ⇒ he boards the refused one.
        /// </summary>
        [Theory]
        [InlineData(4, 0f, false)]
        [InlineData(3, 0f, true)]
        [InlineData(4, 8f, true)]
        public void CE3623_AStepOntoAFrameCarriedTooDeep_IsRefused(int carriers, float startX, bool aboardAfter)
        {
            var (repo, man, frame, pool) = World(startX, new Vector3(5f, -3f, 0f), 0f);   // the deck spans x 5…15
            Nest(repo, frame, carriers);
            if (startX > 5f) repo.AddComponent(man, new Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, frame), Local = PoseOf(repo, frame).ToLocal(new Vector3(startX, 0f, 0f)) });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float maxX = 0f; bool everAboard = false;
            for (int i = 0; i < 6 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                float x = repo.GetComponent<SimTransform>(man).Position.X;
                maxX = MathF.Max(maxX, x);
                if (x > 6f && x < 14f) { Assert.Equal(aboardAfter, repo.HasComponent<Aboard>(man)); everAboard = true; }
            }
            if (aboardAfter)
            {
                Assert.True(maxX > startX + 6f, $"he did not walk on (x {maxX:0.00})");
                Assert.True(everAboard);
            }
            else
            {
                Assert.True(maxX > 4f, $"he never reached the deck (x {maxX:0.00}) — else this proves nothing");
                Assert.True(maxX < 5.05f, $"he stepped onto a deck he may not board (x {maxX:0.00})");
                Assert.False(repo.HasComponent<Aboard>(man));
            }
            pool.Dispose();
            repo.Dispose();
        }

    }
}

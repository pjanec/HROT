using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3605</c> (underground stage C1; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.0–§7.1,
    /// PLAN_Buried_And_Moving_Buildings.md C1) — a building in an entity's own frame: the pieces expanded once, the poses per view.
    /// </summary>
    public class FramedBuildingTests
    {
        private const string Template = "house-2f";

        private static TerrainAssets Assets() => TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));

        /// <summary>The template placed in an ordinary world at (x, y), rotation <paramref name="rotation"/>, raised on an explicit base 0 over a ground 50 m down — the static building it stands for.</summary>
        private static TerrainWorld Placed(float x, float y, float rotation)
        {
            string json = string.Format(CultureInfo.InvariantCulture,
                """
                {{"type":"FeatureCollection","hrot":{{"schemaVersion":1,"bounds":[-1000,-1000,1000,1000],"groundZ":-50}},"features":[
                 {{"type":"Feature","properties":{{"kind":"building","template":"{0}","label":"T","rotation":{3},"baseZ":0}},
                  "geometry":{{"type":"Point","coordinates":[{1},{2}]}}}}]}}
                """, Template, x, y, rotation);
            return TerrainWorldParser.Parse(json, "placed", Assets());
        }

        /// <summary>
        /// ⭐ C1 ① — the template expanded IN A FRAME has the pieces of the same template placed in the world: posed by the frame at (x, y) and
        /// yaw r, every prism corner, wall panel, walkable vertex and door of the frame lands where the static placement at (x, y), rotation r,
        /// puts it. 🔴 Red-proof: the pose's rotation inverted (ToWorld with <see cref="FramePose.Inverse"/>) ⇒ red at every rotation but 0 / 180.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f, 0f)]
        [InlineData(120.5f, -40.25f, 0f)]
        [InlineData(120.5f, -40.25f, 37f)]
        [InlineData(-260f, 310f, 250f)]
        public void CE3605_AFramedTemplate_HasThePiecesOfTheSameTemplatePlacedInTheWorld(float x, float y, float rotation)
        {
            var pieces = FramePieces.Of(Assets(), Template);
            var world = Placed(x, y, rotation);
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, rotation * MathF.PI / 180f);   // the frame's identity = the template as authored; a building's rotation turns it counter-clockwise
            var pose = new FramePose { Position = new Vector3(x, y, 0f), Rotation = q, Inverse = Quaternion.Conjugate(q), Pieces = pieces };

            var l = pieces.Local;
            Assert.Single(l.Buildings);
            Assert.Equal(world.Prisms.Count, l.Prisms.Count);
            Assert.Equal(world.Panels.Count, l.Panels.Count);
            Assert.Equal(world.Walkables.Count, l.Walkables.Count);
            Assert.Equal(world.Doors.Count, l.Doors.Count);
            Assert.NotEmpty(l.Prisms); Assert.NotEmpty(l.Walkables); Assert.NotEmpty(l.Doors);

            for (int i = 0; i < l.Prisms.Count; i++)
            {
                var a = l.Prisms[i]; var b = world.Prisms[i];
                Assert.Equal(b.BaseZ, a.BaseZ, 3); Assert.Equal(b.TopZ, a.TopZ, 3);
                Assert.Equal(b.Footprint.Length, a.Footprint.Length);
                for (int k = 0; k < a.Footprint.Length; k++) Among(b.Footprint, pose.ToWorld(new Vector3(a.Footprint[k], 0f)), $"prism {i} corner {k}");
            }
            for (int i = 0; i < l.Walkables.Count; i++)
                for (int k = 0; k < l.Walkables[i].Vertices.Length; k++)
                    Near(world.Walkables[i].Vertices[k], pose.ToWorld(l.Walkables[i].Vertices[k]), $"walkable {i} vertex {k}");
            for (int i = 0; i < l.Panels.Count; i++)
            {
                Near(new Vector3(world.Panels[i].A, 0f), pose.ToWorld(new Vector3(l.Panels[i].A, 0f)), $"panel {i} A");
                Near(new Vector3(world.Panels[i].B, 0f), pose.ToWorld(new Vector3(l.Panels[i].B, 0f)), $"panel {i} B");
            }
            for (int i = 0; i < l.Doors.Count; i++) { Assert.Equal(world.Doors[i].Panel, l.Doors[i].Panel); Assert.Equal(world.Doors[i].Opening, l.Doors[i].Opening); }

            // the frame point the world asks about comes back where it was
            var p = new Vector3(x + 3.3f, y - 1.7f, 2.2f);
            Near(p, pose.ToWorld(pose.ToLocal(p)), "round trip");
            Assert.Same(pieces, FramePieces.Of(Assets(), Template));   // expanded ONCE per template
        }

        /// <summary>The posed corner is one of the placed prism's corners (a ring may start at another corner).</summary>
        private static void Among(Vector2[] ring, Vector3 got, string what)
        {
            foreach (var c in ring) if (Vector2.Distance(c, new Vector2(got.X, got.Y)) < 2e-3f) return;
            Assert.Fail($"{what}: {got} is no corner of the placed prism ({string.Join(" ", ring)})");
        }

        private static void Near(Vector3 want, Vector3 got, string what)
            => Assert.True(Vector3.Distance(want, got) < 2e-3f, $"{what}: want {want}, got {got}");

        private static EntityRepository FramedWorld(int count, out Entity[] frames)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            frames = new Entity[count];
            for (int i = 0; i < count; i++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new FramedBuilding { Template = new FixedString32(Template) });
                repo.AddComponent(e, new SimTransform { Position = new Vector3(40f * i, 0f, 0f), Rotation = WorldRotation.FromHeadingDeg(15f * i) });
                repo.AddComponent(e, new SimVelocity { Linear = new Vector3(3f, 1f, 0.5f) });
                frames[i] = e;
            }
            return repo;
        }

        /// <summary>
        /// ⭐ The C1 TEST MOVER — a framed entity moves on a straight line at its <see cref="SimVelocity"/> (writes only its own transform).
        /// ⛔ Test-only: the product's movers are the motion modules and D1's track (design §7.11).
        /// </summary>
        private static void MoveFrames(EntityRepository repo, Entity[] frames, float dt)
        {
            repo.Tick();
            foreach (var e in frames)
            {
                var t = repo.GetComponentRO<SimTransform>(e);
                t.Position = t.Position + repo.GetComponentRO<SimVelocity>(e).Linear * dt;
                repo.SetComponent(e, t);
            }
        }

        /// <summary>
        /// ⭐ C1 ② (R6, R-219) — a background module's SNAPSHOT reads the poses of ITS tick: the live frame moves on after the sync, the snapshot's
        /// table still has it where it was. 🔴 Red-proof: <see cref="FramePoses.Of"/> keyed on the thread alone (the view's stamp ignored) ⇒ the
        /// snapshot gets the live table back.
        /// </summary>
        [Fact]
        public void CE3605_ASnapshot_ReadsThePosesOfItsOwnTick_NotTheLiveOnes()
        {
            var assets = Assets();   // ONE assets instance, as a real caller holds (the table is keyed on it)
            using var live = FramedWorld(2, out var frames);
            MoveFrames(live, frames, 0f);
            using var snapshot = new EntityRepository();
            snapshot.RegisterComponent<FramedBuilding>();
            snapshot.RegisterComponent<SimTransform>();
            snapshot.RegisterComponent<SimVelocity>();
            snapshot.SyncFrom(live);

            MoveFrames(live, frames, 10f);   // the main thread moves the frames 30 m after the sync

            var onLive = FramePoses.Of(live, assets);
            Assert.Equal(2, onLive.Count);
            float liveX = onLive[onLive.IndexOf(frames[1])].Position.X;
            var onSnapshot = FramePoses.Of(snapshot, assets);
            Assert.Equal(2, onSnapshot.Count);
            float snapX = onSnapshot[0].Position.X + onSnapshot[1].Position.X;
            Assert.Equal(70f, liveX, 3);                                   // frame 1: 40 + 3 × 10
            Assert.Equal(40f, snapX, 3);                                   // frames 0 and 1 where the sync left them: 0 + 40
            var again = FramePoses.Of(live, assets);
            Assert.Equal(70f, again[again.IndexOf(frames[1])].Position.X, 3);   // and the live view gets its own poses back
        }

        /// <summary>
        /// ⭐ C1 ③ (R-2084) — 10 frames moving every frame: re-reading the poses and asking each frame a point allocates NOTHING once warm, and a
        /// frame nothing wrote in hands back the same table without re-reading. 🔴 Red-proof: the template looked up by name on every fill
        /// (<c>FixedString32.ToString</c> each time) ⇒ bytes allocated.
        /// </summary>
        [Fact]
        public void CE3605_TenFramesMoving_ReadTheirPosesWithNoAllocation()
        {
            using var repo = FramedWorld(10, out var frames);
            var assets = Assets();
            float sum = 0f;
            void Frame()
            {
                MoveFrames(repo, frames, 0.05f);
                var poses = FramePoses.Of(repo, assets);
                for (int i = 0; i < poses.Count; i++)
                {
                    ref readonly var p = ref poses[i];
                    var local = p.ToLocal(p.Position + new Vector3(1f, 2f, 0.5f));
                    if (p.BoxHolds(p.ToWorld(local))) sum += local.X;
                }
            }
            Frame(); Frame();   // warm-up: the template's pieces, the thread's table

            int fills = FramePoses.FillsOnThisThread;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) Frame();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, allocated);
            Assert.Equal(fills + 50, FramePoses.FillsOnThisThread);   // every moved frame re-read once …
            repo.Tick();                                              // … a frame nothing writes in: re-read once at its start,
            var a = FramePoses.Of(repo, assets);
            Assert.Same(a, FramePoses.Of(repo, assets));
            Assert.Equal(fills + 51, FramePoses.FillsOnThisThread);   // … and never again while nothing is written
            Assert.Equal(10, a.Count);
            Assert.True(sum > 0f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3425</c> — a world with NO framed building, where men move every frame (transforms written each tick), fills its table ONCE: asked 20 times a frame for 10 frames it is never
        /// re-read; the moment a framed building is ADDED it is (and holds it). 📐 1 000 men on the CGF: every <c>DoorStates.Of</c> re-filled — 7.1 s of a 15 s trace. 🔴 Red-proof (compiles): the
        /// fast path dropped ⇒ 200 fills ⇒ red.
        /// </summary>
        [Fact]
        public void CE3425_NoFramedBuilding_MenMovingEveryFrame_FillsOnce_UntilOneIsAdded()
        {
            using var repo = FramedWorld(0, out _);
            var assets = Assets();
            var men = new Entity[100];
            for (int i = 0; i < men.Length; i++) { men[i] = repo.CreateEntity(); repo.AddComponent(men[i], new SimTransform { Position = new Vector3(i, 0f, 0f) }); repo.AddComponent(men[i], new SimVelocity { Linear = Vector3.UnitX }); }
            FramePoses.Of(repo, assets);
            int fills = FramePoses.FillsOnThisThread;
            for (int f = 0; f < 10; f++)
            {
                MoveFrames(repo, men, 0.05f);
                for (int k = 0; k < 20; k++) Assert.Equal(0, FramePoses.Of(repo, assets).Count);
            }
            Assert.Equal(fills, FramePoses.FillsOnThisThread);
            var frame = repo.CreateEntity();
            repo.AddComponent(frame, new FramedBuilding { Template = new FixedString32(Template) });
            repo.AddComponent(frame, new SimTransform { Position = new Vector3(10f, 10f, 0f) });
            Assert.Equal(1, FramePoses.Of(repo, assets).Count);
        }

        /// <summary>
        /// ⭐ <c>CE-3606</c> — a table handed out for one view is never refilled for ANOTHER view on the same thread: a <see cref="DoorStates"/> built for the
        /// live world keeps its frames while the thread asks about a second world with none. 📌 Found by the C2 sight rail (one table per thread: the
        /// second view's empty table emptied the first's). 🔴 Red-proof: every view on a thread given the first slot ⇒ red.
        /// </summary>
        [Fact]
        public void CE3606_TwoViewsOnOneThread_KeepTheirOwnTables()
        {
            var assets = Assets();
            using var a = FramedWorld(3, out _);
            using var b = FramedWorld(0, out _);
            var onA = FramePoses.Of(a, assets);
            var onB = FramePoses.Of(b, assets);
            Assert.Equal(3, onA.Count);
            Assert.Equal(0, onB.Count);
            Assert.NotSame(onA, onB);
            Assert.Same(onA, FramePoses.Of(a, assets));
        }

        /// <summary>⭐ A view with no framed entity type answers the empty table at once (a world with no frames pays nothing).</summary>
        [Fact]
        public void CE3605_AViewWithNoFrames_IsEmpty()
        {
            using var repo = new EntityRepository();
            Assert.Same(FramePoses.Empty, FramePoses.Of(repo, Assets()));
        }
    }
}

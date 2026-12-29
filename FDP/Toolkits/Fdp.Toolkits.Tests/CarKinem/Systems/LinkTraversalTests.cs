using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐ <c>CE-3720</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md §5; behaviors' NOTE "The AI Climb" A1–A6) — a man's path over a trench's
    /// CLIMB link is crossed by the one <see cref="LinkTraversal"/>: out of the trench and in, low, his move Running, the requested stance after.
    /// The world: a 40 m V trench along y = 0 on flat 0 m ground (<c>DugoutTestWorld.Trench</c>), the boards at −1.5 m, the real Recast navmesh.
    /// </summary>
    public class LinkTraversalTests
    {
        /// <summary>
        /// ⭐⭐ <c>CE-16040</c> — 🔒 the USER, watching the Unreal render of a man boarding from the water AND of a man already aboard walking up to a gunner
        /// seat: <i>"much steeper climb would be apreaciated in both cases as there is no visual ramp"</i>; the men were <i>"float-walking"</i>.
        /// 📐 The old path rose over a QUARTER OF THE WHOLE SPAN, so the longer the crossing the shallower the ramp. This pins that the rise now happens
        /// within a SHORT FIXED DISTANCE whatever the span — ⭐ measured at the moment he reaches the top of the climb.
        /// </summary>
        [Theory]
        [InlineData(1.0f)]    // a man at the hull — the short case, which always looked fine
        [InlineData(4.0f)]    // ⭐ the GUNNER SEAT case the user saw aboard: a few metres across, and it float-walked
        [InlineData(16.0f)]   // the long case measured in a live run (CE-16039)
        public void CE16040_AnOverSideClimb_RisesWhereHeIs_WhateverTheSpan(float spanM)
        {
            var from = new Vector3(0f, 0f, 0f);
            var to = new Vector3(spanM, 0f, 2.0f);
            var c = LinkTraversals.Begin(TraversalKind.OverSide, from, to, 0, 0f)!.Value;

            // the top of the climb: the first t at which he has the full rise
            float topT = 0f;
            for (float t = 0f; t <= 1.0001f; t += 0.005f)
                if (LinkTraversals.At(in c, t).Z >= to.Z - 1e-3f) { topT = t; break; }
            var atTop = LinkTraversals.At(in c, topT);

            float acrossWhileRising = new Vector2(atTop.X - from.X, atTop.Y - from.Y).Length();
            // ⭐ THE ASSERTION: he is still within a short distance of where he started when he is already UP.
            Assert.True(acrossWhileRising <= LinkTraversals.ClimbSpanM + 0.05f,
                $"CE-16040: span {spanM} m — he moved {acrossWhileRising:0.00} m across while rising 2 m (limit {LinkTraversals.ClimbSpanM} m). " +
                "A rise spread over the span is the 'ramp at 45 degrees' with nothing under it.");
            // ⭐ and the climb is STEEP: the rise beats the across-travel by a wide margin
            Assert.True(2.0f / MathF.Max(acrossWhileRising, 1e-3f) >= 4f, "CE-16040: the climb must be far steeper than 45 degrees");
            // ⚠ and he still ARRIVES — a steeper climb must not strand him short of the far end
            Assert.Equal(to.X, LinkTraversals.At(in c, 1f).X, 2);
        }


        private static readonly float Boards = -DitchPresets.BoardDepth;
        private const uint Infantry = (uint)NavLayerMask.Infantry;
        private const uint Climbing = Infantry | NavLayerSelection.ClimbModifier;

        internal sealed class World : IDisposable
        {
            public EntityRepository Repo = null!;
            public Entity Man;
            public TrajectoryPoolManager Pool = new();
            public SpatialHashSystem Spatial = new();
            public CarKinematicsSystem Kin = null!;
            public List<OffMeshTraversalStartedEvent> Started = new();
            public List<OffMeshTraversalEndedEvent> Ended = new();
            public void Dispose() { Pool.Dispose(); Repo.Dispose(); }
        }

        private static TerrainWorld? s_trench;
        private static INavmeshProvider? s_nav;
        private static (TerrainWorld, INavmeshProvider) Trench()
        {
            if (s_trench == null)
            {
                s_trench = Fdp.Toolkit.Terrain.Tests.DugoutTestWorld.Trench(0f, new Vector2(-20f, 0f), new Vector2(20f, 0f));
                s_nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(s_trench)!;
            }
            return (s_trench, s_nav!);
        }

        /// <summary>A walker at <paramref name="from"/> with a path to <paramref name="to"/> planned on <paramref name="mask"/> (the move's own mask: in the intent too).</summary>
        private static World Walk(Vector3 from, Vector3 to, uint mask) { var (t, n) = Trench(); return Walk(t, n, from, to, mask); }

        /// <summary>The same on any world (⭐ CE-3721 — the ladder rails use it on a house with an outer ladder).</summary>
        internal static World Walk(TerrainWorld terrain, INavmeshProvider nav, Vector3 from, Vector3 to, uint mask)
        {
            var w = new World { Repo = new EntityRepository() };
            var repo = w.Repo;
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<LinkTraversal>(); repo.RegisterComponent<NavigationIntent>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(); repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.Bus.Register<OffMeshTraversalStartedEvent>(); repo.Bus.Register<OffMeshTraversalEndedEvent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            repo.SetSingletonManaged(terrain);
            repo.SetSingletonManaged<INavmeshProvider>(nav);

            Span<NavWaypoint> wps = new NavWaypoint[128];
            int n = nav.PlanPath(from, to, wps, mask);
            var points = new List<Vector3>(); var kinds = new List<byte>();
            for (int i = 0; i < n; i++) { points.Add(wps[i].Position); kinds.Add((byte)wps[i].Traversal); }
            if (points.Count < 2) { points.Clear(); kinds.Clear(); points.Add(from); points.Add(from + new Vector3(0.01f, 0f, 0f)); kinds.Add(0); kinds.Add(0); }
            w.Pool.RegisterTrajectoryWithKey(points.ToArray(), 7, kinds.ToArray());

            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            repo.AddComponent(e, new SimTransform { Position = from, Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity());
            repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 7, TargetSpeed = 1.5f, ArrivalRadius = 0.5f, FinalDestination = to });
            repo.AddComponent(e, new NavigationIntent { LayerMask = mask });
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing, AckVersion = 3 });
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Version = 3 });
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            w.Man = e;
            w.Kin = new CarKinematicsSystem(w.Pool);
            return w;
        }

        /// <summary>One tick; the bus swapped and the crossing events collected.</summary>
        internal static void Tick(World w, Action? before = null)
        {
            w.Repo.Tick();
            before?.Invoke();
            w.Spatial.Execute(w.Repo, 1f / 60f);
            w.Kin.Execute(w.Repo, 1f / 60f);
            w.Repo.Bus.SwapBuffers();
            foreach (var s in w.Repo.Bus.Read<OffMeshTraversalStartedEvent>()) w.Started.Add(s);
            foreach (var s in w.Repo.Bus.Read<OffMeshTraversalEndedEvent>()) w.Ended.Add(s);
        }

        internal static Vector3 At(World w) => w.Repo.GetComponent<SimTransform>(w.Man).Position.AsVector3;

        /// <summary>
        /// ⭐ <c>VT-14</c> (DESIGN_Earthworks_V_Trench §9; behaviors' NOTE_Behaviors_To_Backend_Men_Under_The_Boards) — the rescue's rule: a point in the SLOT beside the boards (inside the V, past
        /// the 1 m boards' edge, the V's ground under the boards' level) has a nearest board point — across the line, 0.15 m inside the edge, at the boards' height; a point outside every V has none.
        /// The walker's step uses it (a drop into the slot puts him there); ⚠ the walk itself is proven live (front-trench-occupy): in this fixture the navmesh keeps him on the boards anyway.
        /// 🔴 Red-proof: the lateral clamp out ⇒ the "board point" is the slot point.
        /// </summary>
        [Fact]
        public void VT14_APointInTheSlot_HasItsNearestBoardPoint_APointOutsideTheVNone()
        {
            var (terrain, _) = Trench();
            float y = DitchPresets.BoardWidth * 0.5f + 0.02f;                                                  // just past the boards' edge (the V's wall rises above them a little further out)
            Assert.True(terrain.GroundHeightAt(3f, y) < Boards - 0.25f, "the fixture's slot lies under the boards' level");
            Assert.True(FightingPositions.TryBoardPoint(terrain, new Vector2(3f, y), out var b));
            Assert.Equal(3f, b.X, 2);
            Assert.Equal(DitchPresets.BoardWidth * 0.5f - FightingPositions.BoardRescueMarginM, b.Y, 2);
            Assert.Equal(Boards, b.Z, 2);
            Assert.True(FightingPositions.TryBoardPoint(terrain, new Vector2(3f, -y), out var b2));
            Assert.Equal(-(DitchPresets.BoardWidth * 0.5f - FightingPositions.BoardRescueMarginM), b2.Y, 2);    // the near side's boards
            Assert.False(FightingPositions.TryBoardPoint(terrain, new Vector2(3f, 5f), out _), "outside the V");
        }

        /// <summary>
        /// ⭐ C ①②⑦ — with the climb opened, a man walks from the ground 5 m off the trench INTO it (onto the boards) and another from the boards OUT onto
        /// the ground: each crosses ONE climb link, never standing while on it (his stance low), within the time, and the crossing tells it (one Started,
        /// one Ended, Success). 🔴 Red-proofs: the crossing never begun ⇒ he stops at the lip; the posture not set ⇒ standing on the lip.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3720_AManWithTheClimbOpened_CrossesTheTrenchEdge_LowAndInTime(bool goingIn)
        {
            var from = goingIn ? new Vector3(0f, 5f, 0f) : new Vector3(0f, 0f, Boards);
            var to = goingIn ? new Vector3(3f, 0f, Boards) : new Vector3(3f, 5f, 0f);
            using var w = Walk(from, to, Climbing);
            bool crossing = false; float seconds = 0f;
            for (int i = 0; i < 20 * 60; i++)
            {
                Tick(w);
                if (w.Repo.HasComponent<LinkTraversal>(w.Man))
                {
                    crossing = true;
                    var stance = w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man).CurrentStance;
                    if (w.Repo.GetComponent<LinkTraversal>(w.Man).Phase == 1)
                        Assert.True(stance != Fdp.Toolkit.Tkb.Domain.StanceId.Standing, $"tick {i}: standing on the trench's edge");
                }
                var p = At(w);
                if (goingIn ? MathF.Abs(p.Z - Boards) < 0.15f && MathF.Abs(p.Y) < 0.5f : p.Z > -0.15f && p.Y > 1.5f) { seconds = i / 60f; break; }
            }
            Assert.True(crossing, "he never began a crossing");
            Assert.True(seconds > 0f, $"he never got {(goingIn ? "onto the boards" : "out onto the ground")}: at {At(w)}");
            Assert.True(seconds < (goingIn ? 15f : 20f), $"{seconds:0.0} s");
            Assert.Single(w.Started); Assert.Equal(TraversalKind.Climb, w.Started[0].TraversalKind);
            for (int i = 0; i < 60; i++) Tick(w);
            Assert.Single(w.Ended); Assert.Equal((byte)1, w.Ended[0].Success);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13206</c> (A) — A MAN STUCK SHORT OF HIS CLIMB MARK BEGINS THE CLIMB FROM WHERE HE STANDS: on the boards, his path out with its climb mark ~0.8 m ahead (beyond the
        /// 0.6 m reach), the watchdog's slow clock past <see cref="CarKinematicsSystem.StuckBeginSeconds"/> ⇒ the climb begins on the next step; one still walking there (no slow time) does
        /// not begin it yet. 📐 front-trench-exit: three men in their bays never covered the last 0.1–0.2 m and never climbed. 🔴 Red-proof: the stuck reach removed ⇒ no climb ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13206_AManStuckShortOfHisClimbMark_BeginsTheClimbFromWhereHeStands(bool stuck)
        {
            var (_, nav) = Trench();
            var to = new Vector3(3f, 5f, 0f);
            Span<NavWaypoint> wps = new NavWaypoint[128];
            int n = nav.PlanPath(new Vector3(0f, 0f, Boards), to, wps, Climbing);
            int k = -1;
            for (int i = 0; i < n; i++) if (wps[i].Traversal == TraversalKind.Climb) { k = i; break; }
            Assert.True(k > 0, "the premise: the path out has a climb mark");
            var mark = wps[k].Position;
            var back = new Vector2(0f, 0f) - new Vector2(mark.X, mark.Y);
            back = back.LengthSquared() > 1e-6f ? Vector2.Normalize(back) : new Vector2(-1f, 0f);
            var from = new Vector3(mark.X + back.X * 0.8f, mark.Y + back.Y * 0.8f, Boards);
            using var w = Walk(from, to, Climbing);
            var traj = w.Pool.TryGetTrajectory(7, out var t) ? t : default;
            float toMark = float.MaxValue;
            for (int i = 0; i < traj.Waypoints.Length; i++)
            {
                var p = traj.Waypoints[i];
                if ((TraversalKind)p.Traversal == TraversalKind.Climb) { toMark = Vector2.Distance(new Vector2(p.Position.X, p.Position.Y), new Vector2(from.X, from.Y)); break; }
            }
            Assert.InRange(toMark, Fdp.Toolkit.Navigation.LinkTraversals.StartReachM + 0.05f, CarKinematicsSystem.StuckReachM);   // the premise: beyond the reach, within the stuck reach
            w.Repo.RegisterComponent<FrustrationTicks>();
            w.Repo.AddComponent(w.Man, new FrustrationTicks { SlowSeconds = stuck ? 1f : 0f });
            Tick(w);
            Tick(w);
            Assert.Equal(stuck, w.Repo.HasComponent<LinkTraversal>(w.Man));
            if (stuck) Assert.Equal(TraversalKind.Climb, Assert.Single(w.Started).TraversalKind);
        }

        /// <summary>
        /// ⭐ <c>CE-3734</c> — A BIG STEP STILL BEGINS THE CLIMB AT THE LINK: the split cluster's SimHost steps the walker at ~5 Hz with 1 s hitches; with 1 s ticks the man still crosses by the
        /// climb (one Started), never STANDING above the boards and below the ground off the crossing (lt-trench-climb-out R1), and gets there. 🔴 Red-proof: the step's reach ignored (the old
        /// 0.6 m test alone) ⇒ the step carries him past the link start and he walks up the V's side standing.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3734_ABigStep_StillBeginsTheClimbAtTheLink(bool goingIn) => BigSteps(goingIn, hitchEvery: 1);

        /// <summary>
        /// ⭐ <c>CE-3734</c> — THE CLUSTER'S RHYTHM: 0.2 s steps with a 1 s hitch every fifth — one climb (⛔ never a second one begun from the top: the far end lies within a big step of the
        /// mark he has just crossed — 📐 measured, he re-began it every second on the cluster) and he reaches the goal. 🔴 Red-proof: the "still ahead / at his level" test dropped ⇒ a second Started.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3734_TheClustersRhythm_OneClimb_AndHeGetsThere(bool goingIn) => BigSteps(goingIn, hitchEvery: 5, toTheGoal: true);

        private static void BigSteps(bool goingIn, int hitchEvery, bool toTheGoal = false)
        {
            var from = goingIn ? new Vector3(0f, 5f, 0f) : new Vector3(0f, 0f, Boards);
            var to = goingIn ? new Vector3(3f, 0f, Boards) : new Vector3(3f, 5f, 0f);
            using var w = Walk(from, to, Climbing);
            bool arrived = false;
            for (int i = 0; i < 200; i++)
            {
                float dt = i % hitchEvery == 0 ? 1f : 0.2f;
                w.Repo.Tick();
                w.Spatial.Execute(w.Repo, dt);
                w.Kin.Execute(w.Repo, dt);
                w.Repo.Bus.SwapBuffers();
                foreach (var s in w.Repo.Bus.Read<OffMeshTraversalStartedEvent>()) w.Started.Add(s);
                var p = At(w);
                var stance = w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man).CurrentStance;
                if (!w.Repo.HasComponent<LinkTraversal>(w.Man) && stance == Fdp.Toolkit.Tkb.Domain.StanceId.Standing)
                    Assert.False(p.Z > Boards + 0.3f && p.Z < -0.3f, $"tick {i}: standing on the trench's side at {p}");
                bool there = toTheGoal ? Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(to.X, to.Y)) < 1f && MathF.Abs(p.Z - to.Z) < 0.3f
                    : goingIn ? MathF.Abs(p.Z - Boards) < 0.15f && MathF.Abs(p.Y) < 0.5f : !w.Repo.HasComponent<LinkTraversal>(w.Man) && p.Z > -0.15f && p.Y > 1.2f;   // out: on the ground past the lip
                if (there && !arrived) { arrived = true; if (!toTheGoal) break; }
            }
            Assert.True(arrived, $"he never got {(goingIn ? "onto the boards" : "out onto the ground")}: at {At(w)}");
            Assert.Single(w.Started);
            Assert.Equal(TraversalKind.Climb, w.Started[0].TraversalKind);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13062</c> / <c>CE-3726</c> (V-trench VT-12; DESIGN_Link_Traversal LT-9) — THE PLAYER CLIMBS OUT: an operator's man on the boards at the foot of an upward climb link,
        /// facing it, holding Space (<c>ManualDrive.Vertical</c> 1 — ui's CE-13063) crosses by the SAME climb the AI's path uses (one Started, low on it) and stands on the ground beside the
        /// trench; the link was found by <c>ClimbReach.TryFindUp</c> (the HUD's rule). Without Space, or facing along the trench, he stays on the boards. 🔴 Red-proof: the operator's
        /// climb never begun ⇒ he never leaves the boards.
        /// </summary>
        [Theory]
        [InlineData(1f, true, true)]
        [InlineData(0f, true, false)]     // no Space: nothing
        [InlineData(1f, false, false)]    // Space, but the bank is to his side: no link in reach (the HUD shows no hint either)
        public void CE13062_TheOperatorsMan_HoldsSpaceAtALink_AndClimbsOut(float vertical, bool facingTheBank, bool climbs)
        {
            var (terrain, nav) = Trench();
            var links = ClimbReach.LinksOf(terrain);
            JumpLinks.Link up = default;
            foreach (var l in links) if (l.Y1 > l.Y0 + 0.5f && l.Z1 > l.Z0 && MathF.Abs(l.X0) < 10f) { up = l; break; }   // an upward link out to the north bank
            Assert.True(up.Y1 > up.Y0, "the premise: the trench has an upward link north");
            var foot = new Vector3(up.X0, up.Z0, up.Y0);
            using var w = Walk(foot, foot, Infantry);
            var facing = facingTheBank ? new Vector2(up.X1 - up.X0, up.Z1 - up.Z0) : new Vector2(1f, 0f);
            float yaw = MathF.Atan2(facing.Y, facing.X);
            w.Repo.RegisterComponent<ManualDrive>();
            w.Repo.AddComponent(w.Man, new ManualDrive { Vertical = vertical, Yaw = yaw });
            w.Repo.SetComponent(w.Man, new SimTransform { Position = foot, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            var navState = w.Repo.GetComponent<NavState>(w.Man); navState.Mode = KinematicsMode.Manual; w.Repo.SetComponent(w.Man, navState);
            float top = float.MinValue;
            for (int i = 0; i < 6 * 60; i++)
            {
                Tick(w);
                if (w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Phase == 1)
                    Assert.True(w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man).CurrentStance != Fdp.Toolkit.Tkb.Domain.StanceId.Standing, $"tick {i}: standing on the lip");
                top = MathF.Max(top, At(w).Z);
            }
            if (climbs)
            {
                Assert.Single(w.Started);
                Assert.Equal(TraversalKind.Climb, w.Started[0].TraversalKind);
                Assert.True(At(w).Z > up.Y1 - 0.2f && At(w).Y > up.Z0 + 0.5f, $"he is out on the ground: {At(w)}");
                Assert.False(w.Repo.HasComponent<LinkTraversal>(w.Man), "the climb ended");
            }
            else
            {
                Assert.Empty(w.Started);
                Assert.True(top < Boards + 0.3f, $"he left the boards: {top:0.00}");
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3889</c> ① (unreal-ig's board note; coordinator: "the rail first") — A POSSESSED MAN PUT INTO THE SLOT beside the boards (0.56 m off the centreline, the V's
        /// ground there 0.26 m under the boards' top — off the walkable mesh, where <c>ManualMotion.KeepOnNavmesh</c> lets a step go free) who presses forward TOWARD the boards
        /// comes back onto them: within 3 s he stands on the boards (z at their top, inside their width). A measurement first — it decides whether the off-mesh step needs a rule.
        /// </summary>
        [Fact]
        public void CE3889_APossessedManInTheSlotBesideTheBoards_WalksBackOntoThem()
        {
            const float off = 0.56f;
            float ground = -DitchPresets.VDepth * (1f - off / Fdp.Toolkit.Terrain.GroundShapes.VHalfWidth);
            var slot = new Vector3(0f, off, ground);
            using var w = Walk(slot, slot, Infantry);
            float yaw = -MathF.PI / 2f;   // facing −y: toward the boards' centreline
            w.Repo.RegisterComponent<ManualDrive>();
            w.Repo.AddComponent(w.Man, new ManualDrive { Forward = 1f, Yaw = yaw });
            w.Repo.SetComponent(w.Man, new SimTransform { Position = slot, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            var navState = w.Repo.GetComponent<NavState>(w.Man); navState.Mode = KinematicsMode.Manual; w.Repo.SetComponent(w.Man, navState);
            var start = At(w);
            Assert.True(start.Z < Boards - 0.1f, $"the premise: he starts below the boards' top, in the slot: {start}");
            for (int i = 0; i < 3 * 60; i++) Tick(w);
            var end = At(w);
            Assert.True(MathF.Abs(end.Y) < DitchPresets.BoardWidth / 2f && MathF.Abs(end.Z - Boards) < 0.1f,
                $"he did not come back onto the boards: from {start} to {end}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13062</c> (V-trench VT-13 — 🔒 <i>"going down is something automatic"</i>) — THE PLAYER WALKS IN: an operator's man on the ground at a trench's lip walking TOWARD it (no key)
        /// goes down by the one climb onto the boards; walking ALONG the lip he stays on the ground. 🔴 Red-proof: the drop never begun ⇒ the mesh holds him at the lip.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13062_TheOperatorsMan_WalksOverTheLip_AndDropsIn(bool towardTheTrench)
        {
            var (terrain, nav) = Trench();
            JumpLinks.Link down = default;
            foreach (var l in ClimbReach.LinksOf(terrain)) if (l.Y1 < l.Y0 - 0.5f && l.Z0 > 0f && MathF.Abs(l.X0) < 10f) { down = l; break; }   // a link down from the north bank
            Assert.True(down.Y1 < down.Y0, "the premise: the trench has a downward link from the north");
            var start = new Vector3(down.X0, down.Z0 + 3f, down.Y0);   // 3 m back from the lip: he WALKS up to it
            using var w = Walk(start, start, Infantry);
            float yaw = towardTheTrench ? -MathF.PI / 2f : 0f;   // south, toward the trench · east, along it
            w.Repo.RegisterComponent<ManualDrive>();
            w.Repo.AddComponent(w.Man, new ManualDrive { Forward = 1f, Yaw = yaw, Gait = 1 });
            w.Repo.SetComponent(w.Man, new SimTransform { Position = start, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            var navState = w.Repo.GetComponent<NavState>(w.Man); navState.Mode = KinematicsMode.Manual; w.Repo.SetComponent(w.Man, navState);
            float lowest = float.MaxValue;
            for (int i = 0; i < 8 * 60; i++)
            {
                Tick(w);
                if (towardTheTrench && w.Repo.HasComponent<LinkTraversal>(w.Man)) w.Repo.SetComponent(w.Man, new ManualDrive { Yaw = yaw });   // he lets go once he is on it
                lowest = MathF.Min(lowest, At(w).Z);
            }
            if (towardTheTrench)
            {
                Assert.True(w.Started.Count == 1, $"one crossing begun, at {At(w)} (the down link's foot {down.X0:0.00}, {down.Z0:0.00}, {down.Y0:0.00})");
                Assert.True(MathF.Abs(At(w).Z - Boards) < 0.2f, $"he is on the boards: {At(w)}");
            }
            else
            {
                Assert.Empty(w.Started);
                Assert.True(lowest > -0.3f, $"he went down to {lowest:0.00}");
            }
        }

        /// <summary>
        /// ⭐ C ③ — WITHOUT the climb opened he never leaves the ground: no route over the edge, and nothing pulls him over it. 🔴 Red-proof: every link
        /// marked Climb opened for every mover ⇒ he crosses.
        /// </summary>
        [Fact]
        public void CE3720_WithoutTheClimbOpened_HeNeverLeavesTheGround()
        {
            using var w = Walk(new Vector3(0f, 5f, 0f), new Vector3(3f, 0f, Boards), Infantry);
            float lowest = 0f;
            for (int i = 0; i < 15 * 60; i++) { Tick(w); lowest = MathF.Min(lowest, At(w).Z); }
            Assert.True(lowest > -0.3f, $"he went down to {lowest:0.00}");
            Assert.Empty(w.Started);
        }

        /// <summary>
        /// ⭐ C ④ (the body half; the stance system's half is <c>StanceHoldsWhileCrossing</c> in the animation suite) — at the crossing's start his stance
        /// request is UN-ACKNOWLEDGED (so the stance system applies the brain's requested stance once it is over — the body reads no threat). 🔴 Red-proof:
        /// the un-ack skipped ⇒ the request stays acknowledged.
        /// </summary>
        [Fact]
        public void CE3720_TheCrossing_LeavesHisStanceRequestToBeAppliedAfter()
        {
            using var w = Walk(new Vector3(0f, 5f, 0f), new Vector3(3f, 0f, Boards), Climbing);
            for (int i = 0; i < 20 * 60 && !(w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Phase == 1); i++) Tick(w);
            var status = w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man);
            Assert.Equal(2u, status.AckVersion);                        // un-acknowledged: version 3 is applied again after
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, status.CurrentStance);   // low while on it
        }

        /// <summary>
        /// ⭐ VT-17 (unreal-ig's NOTE_UnrealIg_To_Backend_Climb_Out_Low; measured on <c>lt-trench-climb-out</c>) — a man whose brain made NO stance request (Version 0: a move
        /// with no stance) is not stood up by the climb: his request stays acknowledged, so after the crossing he keeps its LOW posture instead of the default
        /// intent (Standing) being applied as if asked. 🔴 Red-proof: un-ack Version 0 too ⇒ AckVersion wraps to uint.Max (the default applied).
        /// </summary>
        [Fact]
        public void VT17_NoStanceRequested_TheClimbDoesNotStandHimUp()
        {
            using var w = Walk(new Vector3(0f, 5f, 0f), new Vector3(3f, 0f, Boards), Climbing);
            w.Repo.SetComponent(w.Man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing, AckVersion = 0 });
            w.Repo.SetComponent(w.Man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Version = 0 });
            for (int i = 0; i < 20 * 60 && !(w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Phase == 1); i++) Tick(w);
            var status = w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man);
            Assert.Equal(0u, status.AckVersion);                        // nothing to apply after
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, status.CurrentStance);   // low while on it — and it stays so
        }

        /// <summary>
        /// ⭐ C ⑤ — a man shot down ON the climb stays where he fell: the crossing ends (Ended, not a Success) and he does not reach the far end.
        /// 🔴 Red-proof: the down check skipped ⇒ he finishes the climb.
        /// </summary>
        [Fact]
        public void CE3720_AManShotDownOnTheClimb_StaysWhereHeFell()
        {
            using var w = Walk(new Vector3(0f, 0f, Boards), new Vector3(3f, 5f, 0f), Climbing);
            int i = 0;
            for (; i < 20 * 60 && !(w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Elapsed > 1f); i++) Tick(w);
            Assert.True(w.Repo.HasComponent<LinkTraversal>(w.Man), "he never got onto the climb");
            var h = w.Repo.GetComponent<Fdp.Toolkit.Combat.Components.Health>(w.Man); h.Current = 0f; w.Repo.SetComponent(w.Man, h);
            var fell = At(w);
            for (int k = 0; k < 120; k++) Tick(w);
            Assert.False(w.Repo.HasComponent<LinkTraversal>(w.Man));
            Assert.Single(w.Ended); Assert.Equal((byte)0, w.Ended[0].Success);
            Assert.True(At(w).Y < 1.5f, $"he reached the far end: {At(w)} (fell at {fell})");
        }

        /// <summary>
        /// ⭐ C ⑥ — a NEW order mid-climb waits for the end: the crossing goes on to the far end with the new path in place, then he follows the new path.
        /// 🔴 Red-proof: the crossing dropped when the trajectory changes ⇒ he is left on the wall.
        /// </summary>
        [Fact]
        public void CE3720_ANewOrderMidClimb_WaitsForTheEnd()
        {
            using var w = Walk(new Vector3(0f, 0f, Boards), new Vector3(3f, 5f, 0f), Climbing);
            for (int i = 0; i < 20 * 60 && !(w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Elapsed > 0.5f); i++) Tick(w);
            var c = w.Repo.GetComponent<LinkTraversal>(w.Man);
            w.Pool.RegisterTrajectoryWithKey(new[] { c.To, c.To + new Vector3(0f, 6f, 0f) }, 8, null);   // a new move: on along the ground
            var nav = w.Repo.GetComponent<NavState>(w.Man); nav.TrajectoryId = 8; nav.ProgressS = 0f; nav.FinalDestination = c.To + new Vector3(0f, 6f, 0f); w.Repo.SetComponent(w.Man, nav);
            for (int i = 0; i < 4 * 60; i++) Tick(w);
            Assert.Single(w.Ended); Assert.Equal((byte)1, w.Ended[0].Success);
            Assert.True(At(w).Y > c.To.Y + 1f, $"after the climb he did not go on: {At(w)}");
        }

        /// <summary>
        /// ⭐ <c>CE-12036</c> (🔒 user <c>2026-12-22</c>: "implement the HROT backend change yourself") — the climb OUT follows the clip tuned in the image generator's
        /// trench lab: 2.87 s; he starts at the boards' edge, leans back to the wall (0.85 m short of the far end at 10 %), is half up at ~33 %, over the lip by
        /// half time, fully up at 70 % and ends at the far end - never past it, never back down. The far end: 0.45 m beyond the 1 m cut (1.45 m from the line).
        /// </summary>
        [Fact]
        public void CE12036_TheClimbOut_FollowsTheTunedClip()
        {
            var from = new Vector3(0f, 0.5f, Boards); var to = new Vector3(0f, ClimbLinks.ReachOutM, 0f);
            var c = LinkTraversals.Begin(TraversalKind.Climb, from, to, 0, 1f)!.Value;
            Assert.Equal(2.87f, c.Duration, 3);
            Assert.Equal(1.45f, ClimbLinks.ReachOutM, 3);
            Assert.Equal(from, LinkTraversals.At(in c, 0f));
            Assert.Equal(to, LinkTraversals.At(in c, 1f));
            var lean = LinkTraversals.At(in c, 0.10f);
            Assert.Equal(to.Y - 0.85f, lean.Y, 2); Assert.True(lean.Z < Boards + 0.25f, $"low at the wall: {lean}");
            Assert.Equal(Boards + 0.44f * (0f - Boards), LinkTraversals.At(in c, 0.30f).Z, 2);
            Assert.True(LinkTraversals.At(in c, 0.50f).Y > 1.0f - 0.02f, "over the lip by half time");
            Assert.Equal(0f, LinkTraversals.At(in c, 0.70f).Z, 3);
            float lastZ = float.MinValue;
            for (int i = 0; i <= 100; i++)
            {
                var p = LinkTraversals.At(in c, i / 100f);
                Assert.True(p.Z >= lastZ - 1e-4f, $"he went back down at {i} %: {p}"); lastZ = p.Z;
                Assert.True(p.Y <= to.Y + 1e-4f, $"past the far end at {i} %: {p}");
            }
        }
    }
}

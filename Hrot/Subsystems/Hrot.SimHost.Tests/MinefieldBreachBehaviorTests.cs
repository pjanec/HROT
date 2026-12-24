using System.Collections.Generic;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-4624</c> MS-B3 (Minefields MF-9, MF-11, MR-11; docs/designs/minefields/DESIGN_Minefields.md §11) — the SHIPPED <c>ClearLane</c>,
    /// <c>CrossLane</c> and <c>Breach</c> through the real ingress and brain tick.
    /// </summary>
    public sealed unsafe class MinefieldBreachBehaviorTests
    {
        private static Fdp.Toolkit.Navigation.MoveToParams Move(EntityRepository repo, Entity e)
        {
            var ch = repo.GetComponentRO<LocomotionChannel>(e);
            return *(Fdp.Toolkit.Navigation.MoveToParams*)ch.Params;
        }

        /// <summary>⭐ MF-9 / MR-11 / ⭐⭐ CE-6603 (`2026-12-24`, user: "fix the clearer's lining up and turn-round") — the clearer LINES UP with two planned moves (35 m
        /// back on the lane's axis, then 15 m back) so its last straight run sets its heading, then drives LEGS of ≤ 3 m to the mouth; knocked off the axis it lines up
        /// again. At the mouth the tool goes ON (the marker added, CE-6603) and it cuts the lane at the TOOL's pace on OUT past the lane's end (no known field ⇒
        /// ExitMetres past it); turns round with the same line-up, mirrored, OUTSIDE; cuts back down the lane in its own track (the proofing pass); at the near mouth the
        /// tool goes OFF and it parks AsideMetres off the axis — Success. ✅ Red-proofs: one move to the approach (no LineUpPoint) ⇒ red; no proofing pass ⇒ red;
        /// the tool left on at the end ⇒ red; the lane at the driving speed ⇒ red.</summary>
        [Fact]
        public void CE4624_MS_B3_ClearLane_LinesUpTwice_CutsOutOfTheField_TurnsOutside_ProofsBack_ParksAside()
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            Fdp.Toolkit.Terrain.MineClearing Tool() => repo.HasComponent<Fdp.Toolkit.Terrain.MineClearing>(w.Man) ? repo.GetComponentRO<Fdp.Toolkit.Terrain.MineClearing>(w.Man) : default;
            void At(float x, float y) { repo.GetComponentRW<SimTransform>(w.Man).Position = new Vector3(x, y, 0f); for (int i = 0; i < 3; i++) w.Tick(); }
            Vector3 Dest() => Move(repo, w.Man).Destination;
            w.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":1}");
            for (int i = 0; i < 3; i++) w.Tick();
            float lineUp = ClearLaneBehavior.ApproachMetres + ClearLaneBehavior.LineUpMetres;
            Assert.Equal(100f - lineUp, Dest().X, 1);                         // ★ first the far line-up point, on the axis
            Assert.Equal(0f, Dest().Y, 1);
            Assert.Equal(0, Tool().Active);
            At(100f - lineUp, 0f);
            Assert.Equal(100f - ClearLaneBehavior.ApproachMetres, Dest().X, 1);   // ★ then on to the approach point — a straight run along the axis
            At(100f - ClearLaneBehavior.ApproachMetres, 0f);
            Assert.Equal(100f - ClearLaneBehavior.ApproachMetres + ClearLaneBehavior.LegMetres, Dest().X, 1);   // legs to the mouth
            Assert.Equal(ClearLaneBehavior.DefaultSpeed, Move(repo, w.Man).Speed, 2);
            At(92f, 6f);                                                       // knocked 6 m off the axis before the mouth ⇒ lines up again
            Assert.Equal(100f - lineUp, Dest().X, 1);
            At(100f - lineUp, 0f); At(100f - ClearLaneBehavior.ApproachMetres, 0f); At(99f, 0f);
            Assert.Equal(1, Tool().Active);                                    // ON at the mouth, the ordered tool and swath
            Assert.Equal(Fdp.Toolkit.Terrain.MineClearingTool.Plough, Tool().Tool);
            Assert.Equal(5f, Tool().WidthM);
            Assert.Equal(100f + ClearLaneBehavior.LegMetres, Dest().X, 1);     // the lane by legs on its axis, at the tool's pace
            Assert.Equal(ClearLaneBehavior.DefaultPace, Move(repo, w.Man).Speed, 2);
            float far = 180f + ClearLaneBehavior.ExitMetres;                   // no known field: ExitMetres past the end
            for (float x = 101f; x < far - 2f; x += 3f)
            {
                At(x, 1f);
                Assert.Equal(0f, Dest().Y, 2);
                Assert.InRange(Dest().X, x, MathF.Min(far, x + ClearLaneBehavior.LegMetres) + 0.01f);
            }
            Assert.Null(w.Finished);
            At(far - 0.5f, 0f);
            Assert.Equal(far + lineUp, Dest().X, 1);                           // ★ the turn: lined up OUTSIDE, beyond the far end
            Assert.Equal(1, Tool().Active);
            At(far + lineUp, 0f);
            Assert.Equal(far + ClearLaneBehavior.ApproachMetres, Dest().X, 1);
            At(far + ClearLaneBehavior.ApproachMetres, 0f);
            At(far + 1f, 0f);                                                  // at the far mouth, heading back
            Assert.Equal(far - ClearLaneBehavior.LegMetres, Dest().X, 1);      // ★ the proofing pass (1 m past the mouth projects onto it): back down the lane by legs, tool on, at the tool's pace
            Assert.Equal(ClearLaneBehavior.DefaultPace, Move(repo, w.Man).Speed, 2);
            Assert.Equal(1, Tool().Active);
            At(100.5f, 0f);
            Assert.Equal(0, Tool().Active);                                    // off at the near mouth
            var aside = Dest();
            Assert.Equal(ClearLaneBehavior.AsideMetres, MathF.Abs(aside.Y), 1);
            Assert.Null(w.Finished);
            At(aside.X, aside.Y);
            Assert.Equal(NodeStatus.Success, w.Finished);
        }

        /// <summary>⭐ CE-6603 — knocked off the axis before the mouth more than <see cref="ClearLaneBehavior.MaxReLines"/> times, the clearer FAILS — it never circles
        /// for ever (📐 verify run: 340 s round its lining-up point). And with no progress for <see cref="ClearLaneBehavior.StuckSeconds"/> it fails too.
        /// ✅ Red-proof: the cap dropped ⇒ it lines up a third time.</summary>
        [Fact]
        public void CE6603_ClearLane_NeverLoopsLiningUp_NorStandsForEver()
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            void At(float x, float y) { repo.GetComponentRW<SimTransform>(w.Man).Position = new Vector3(x, y, 0f); for (int i = 0; i < 3; i++) w.Tick(); }
            w.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":2}");
            for (int i = 0; i < 3; i++) w.Tick();
            float lineUp = ClearLaneBehavior.ApproachMetres + ClearLaneBehavior.LegMetres + ClearLaneBehavior.LineUpMetres - ClearLaneBehavior.LegMetres;
            for (int k = 0; k <= ClearLaneBehavior.MaxReLines; k++)
            {
                Assert.Null(w.Finished);
                At(100f - lineUp, 0f); At(100f - ClearLaneBehavior.ApproachMetres, 0f);
                At(92f, 6f);                                                   // knocked off again
            }
            Assert.Equal(NodeStatus.Failure, w.Finished);                      // ★ the third time: Failure, not another lap

            var w2 = new StationWeaponBehaviorTests.World();
            if (!w2.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) w2.Repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            w2.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":2}");
            for (int i = 0; i < (int)((ClearLaneBehavior.StuckSeconds + 2f) / 0.016f) && w2.Finished == null; i++) w2.Tick();   // never moves
            Assert.Equal(NodeStatus.Failure, w2.Finished);                     // ★ no progress ⇒ Failure, never stands for ever
        }

        /// <summary>⭐ CE-6603 — the lane runs on past the side's KNOWN far edge of the field (its outline), not only to the order's end: a lane that ends inside the field
        /// is cut on out of it, so the turn for the proofing pass is made outside. 📐 <c>mf-clear-lane-and-cross</c>: the end inside Field D, the turn there left the swath.
        /// ✅ Red-proof: the outline ignored ⇒ the far end is the order's end + ExitMetres (inside a 100 m field).</summary>
        [Fact]
        public void CE6603_TheLaneRunsFromBeforeTheFieldsKnownNearEdge_ToPastItsFarEdge()
        {
            var repo = new StationWeaponBehaviorTests.World().Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            if (!repo.TryGetTable(typeof(Hrot.Map.Common.Components.EditablePolyline), out _)) repo.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
            var f = repo.CreateEntity();
            repo.AddComponent(f, new SimTransform { Position = new Vector3(100f, -20f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(f, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7302 });
            repo.SetManagedComponent(f, new Hrot.Map.Common.Components.EditablePolyline
            {
                Points = new[] { new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(100f, 40f), new Vector2(0f, 40f) },   // x 100…200, y −20…20
            });
            var p = new ClearLaneBehavior.ClearLaneParams { FieldNetId = 7302, Start = new Vector3(100f, 0f, 0f), End = new Vector3(150f, 0f, 0f) };
            Assert.Equal(100f + ClearLaneBehavior.ClearOfFieldMetres, ClearLaneBehavior.FarAlong(repo, in p), 2);   // ★ out to x 200 + 10, not 150 + 20
            // ⭐ the order's start INSIDE the field (where the patrol struck): the mouth is before the field's near edge, so the tool is on before the first mine
            var inside = new ClearLaneBehavior.ClearLaneParams { FieldNetId = 7302, Start = new Vector3(130f, 0f, 0f), End = new Vector3(160f, 0f, 0f) };
            Assert.Equal(-30f - ClearLaneBehavior.MouthMarginMetres, ClearLaneBehavior.NearAlong(repo, in inside), 2);   // ★ x 97, not 130
            Assert.Equal(-ClearLaneBehavior.MouthMarginMetres, ClearLaneBehavior.NearAlong(repo, in p), 2);                // a start ON the field's edge: 3 m before it
        }

        private static (StationWeaponBehaviorTests.World W, Entity[] Units) Commander(int n, int vehicles = 0)
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<UnitRoster>()) repo.RegisterComponent<UnitRoster>();
            if (vehicles > 0 && !repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>()) repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            var roster = new UnitRoster { Count = n };
            var units = new Entity[n];
            for (int i = 0; i < n; i++)
            {
                units[i] = repo.CreateEntity();
                repo.AddComponent(units[i], new SimTransform { Position = new Vector3(-30f - i, 3f * i, 0f), Rotation = Quaternion.Identity });
                if (i < vehicles) repo.AddComponent(units[i], new global::CarKinem.Core.VehicleState());
                roster.SubordinateEntities[i] = units[i];
            }
            repo.AddComponent(w.Man, roster);
            return (w, units);
        }

        private static Vector3 Target(string json)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var a = doc.RootElement.GetProperty("target");
            return new Vector3(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());
        }

        /// <summary>⭐ MF-11 — a squad crosses the lane in SINGLE FILE: every man first to the assembly point on the lane's axis 10 m short of its start;
        /// then man 1 only once man 0 is 5 m down the lane, man 2 once man 1 is; each straight to the exit 10 m past the end; Success once all are out.
        /// ✅ Red-proof: the spacing wait dropped ⇒ all three sent at once ⇒ red.</summary>
        [Fact]
        public void CE4624_MS_B3_CrossLane_AssemblesOnTheAxis_ThenOneManAtATime_FiveMetresApart()
        {
            var (w, men) = Commander(3);
            var repo = w.Repo;
            var last = new Dictionary<Entity, string>();
            void Tick(int k = 1)
            {
                for (int t = 0; t < k; t++)
                {
                    w.Tick();
                    foreach (var e in repo.ReadManagedEvents<AssignTacticalIntentEvent>())
                        if (e != null && e.IntentId == BehaviorNames.MoveToLocation) last[e.Entity] = e.JsonParams;
                }
            }
            w.Start(BehaviorNames.CrossLane, "{\"Start\":[0,0,0],\"End\":[60,0,0]}");
            Tick(3);
            Assert.Equal(3, last.Count);
            foreach (var m in men) Assert.Equal(new Vector3(-10f, 0f, 0f), Target(last[m]));   // the assembly point, on the axis
            foreach (var m in men) repo.GetComponentRW<SimTransform>(m).Position = new Vector3(-10f, 0f, 0f);
            Tick(3);
            Assert.Equal(new Vector3(70f, 0f, 0f), Target(last[men[0]]));                     // man 0 goes, straight down the axis to the exit
            Assert.Equal(new Vector3(-10f, 0f, 0f), Target(last[men[1]]));                    // man 1 waits
            repo.GetComponentRW<SimTransform>(men[0]).Position = new Vector3(-6f, 0f, 0f);    // 4 m on: not yet
            Tick(3);
            Assert.Equal(new Vector3(-10f, 0f, 0f), Target(last[men[1]]));
            repo.GetComponentRW<SimTransform>(men[0]).Position = new Vector3(-4f, 0f, 0f);    // 6 m on
            Tick(3);
            Assert.Equal(new Vector3(70f, 0f, 0f), Target(last[men[1]]));
            Assert.Equal(new Vector3(-10f, 0f, 0f), Target(last[men[2]]));
            repo.GetComponentRW<SimTransform>(men[1]).Position = new Vector3(-4f, 0f, 0f);
            Tick(3);
            Assert.Equal(new Vector3(70f, 0f, 0f), Target(last[men[2]]));
            Assert.Null(w.Finished);
            foreach (var m in men) repo.GetComponentRW<SimTransform>(m).Position = new Vector3(70f, 0f, 0f);
            Tick(3);
            Assert.Equal(NodeStatus.Success, w.Finished);
        }

        /// <summary>⭐ MF-11 — the breach play: the support unit is ordered <c>SupportByFire</c> on the FAR side (60 m past the lane's end), the vehicle
        /// <c>ClearLane</c> on the lane, and only once the clearer's order has ended is the assault unit (the last foot unit) ordered <c>CrossLane</c>.
        /// ✅ Red-proof: the crossing ordered with the clearing ⇒ red.</summary>
        [Fact]
        public void CE4624_MS_B3_Breach_FiresOnTheFarSide_ClearsTheLane_ThenTheAssaultCrosses()
        {
            var (w, units) = Commander(3, vehicles: 1);   // 0 the clearer, 1 the support, 2 the assault
            var repo = w.Repo;
            var orders = new List<(double T, Entity To, string What, string Json)>();
            double t0 = 0;
            for (int t = 0; t < 60 && w.Finished == null; t++)
            {
                w.Tick();
                foreach (var e in repo.ReadManagedEvents<AssignTacticalIntentEvent>())
                    if (e != null) orders.Add((t * 0.1, e.Entity, e.IntentId, e.JsonParams));
                if (t == 0) w.Start(BehaviorNames.Breach, "{\"Start\":[0,0,0],\"End\":[80,0,0]}");
            }
            var sbf = orders.Find(o => o.What == BehaviorNames.SupportByFire);
            Assert.Equal(units[1], sbf.To);
            var dto = System.Text.Json.JsonSerializer.Deserialize<SupportByFireParamsJsonDto>(sbf.Json, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(new Vector3(140f, 0f, 0f), dto.Post1);                                   // the far side
            var clear = orders.Find(o => o.What == BehaviorNames.ClearLane);
            Assert.Equal(units[0], clear.To);
            var cross = orders.Find(o => o.What == BehaviorNames.CrossLane);
            Assert.Equal(units[2], cross.To);
            Assert.True(cross.T >= clear.T + 2.0 - 1e-6, $"the crossing waits for the clearing: clear {clear.T} s, cross {cross.T} s");
            Assert.Equal(NodeStatus.Success, w.Finished);
            _ = t0;
        }
    }
}

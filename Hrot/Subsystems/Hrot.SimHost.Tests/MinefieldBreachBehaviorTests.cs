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

        /// <summary>⭐ MF-9 / MR-11 / CE-6603 — with NO known field: the clearer lines up behind the start (one planned move, the 12-23 build), drives LEGS of ≤ 3 m
        /// to the mouth, lines up again when off the axis AT the mouth, switches the tool ON at the start (the marker added), cuts the lane at the TOOL's pace on ExitMetres
        /// past its end, switches OFF and parks AsideMetres off the axis there — no proofing pass (the field's far edge is unknown). ✅ Red-proofs: no re-line ⇒ red;
        /// the lane at the driving speed ⇒ red; the tool left on ⇒ red.</summary>
        [Fact]
        public void CE4624_MS_B3_ClearLane_NoKnownField_LinesUp_CutsPastTheEnd_ParksAside()
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            Fdp.Toolkit.Terrain.MineClearing Tool() => repo.HasComponent<Fdp.Toolkit.Terrain.MineClearing>(w.Man) ? repo.GetComponentRO<Fdp.Toolkit.Terrain.MineClearing>(w.Man) : default;
            void At(float x, float y) { repo.GetComponentRW<SimTransform>(w.Man).Position = new Vector3(x, y, 0f); for (int i = 0; i < 3; i++) w.Tick(); }
            Vector3 Dest() => Move(repo, w.Man).Destination;
            w.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":1}");
            for (int i = 0; i < 3; i++) w.Tick();
            float app = 100f - ClearLaneBehavior.ApproachMetres;
            Assert.Equal(app, Dest().X, 1);                                    // lined up behind the start, on the axis
            Assert.Equal(0, Tool().Active);
            At(app, 0f);
            Assert.Equal(app + ClearLaneBehavior.LegMetres, Dest().X, 1);      // legs to the mouth
            Assert.Equal(ClearLaneBehavior.DefaultSpeed, Move(repo, w.Man).Speed, 2);
            At(92f, 6f);                                                       // knocked 6 m off the axis before the mouth ⇒ steers back onto it
            Assert.Equal(0f, Dest().Y, 2);
            Assert.True(Dest().X > 92f);
            At(99f, 6f);                                                       // still off it AT the mouth ⇒ lines up again
            Assert.Equal(app, Dest().X, 1);
            At(app, 0f); At(99f, 0f);
            Assert.Equal(1, Tool().Active);                                    // ON at the mouth, the ordered tool and swath
            Assert.Equal(Fdp.Toolkit.Terrain.MineClearingTool.Plough, Tool().Tool);
            Assert.Equal(5f, Tool().WidthM);
            Assert.Equal(100f + ClearLaneBehavior.LegMetres, Dest().X, 1);
            Assert.Equal(ClearLaneBehavior.DefaultPace, Move(repo, w.Man).Speed, 2);
            float far = 180f + ClearLaneBehavior.ExitMetres;
            for (float x = 101f; x < far - 2f; x += 3f)
            {
                At(x, 1f);
                Assert.Equal(0f, Dest().Y, 2);
                Assert.InRange(Dest().X, x, MathF.Min(far, x + ClearLaneBehavior.LegMetres) + 0.01f);
            }
            At(far - 0.5f, 0f);
            Assert.Equal(0, Tool().Active);                                    // off past the end; no proofing pass with the field unknown
            Assert.Equal(far, Dest().X, 1);
            Assert.Equal(ClearLaneBehavior.AsideMetres, MathF.Abs(Dest().Y), 1);   // parks off the axis
            At(Dest().X, Dest().Y);
            Assert.Equal(NodeStatus.Success, w.Finished);
        }

        /// <summary>⭐⭐ CE-6603 (`2026-12-24`, user: "roll the clearer back to the working build, keep the measured fixes") — with the field KNOWN (x 120…220) and the
        /// order's start INSIDE it (where the patrol struck): the MOUTH is 3 m before the near edge (the tool on there, not at the start), the lane is cut on 10 m past the
        /// far edge, the clearer turns OUTSIDE (only the approach point beyond counts as lined up — it starts the pass AT the far mouth facing away), cuts back down the lane
        /// in its own track (the proofing pass), switches off at the mouth and parks off the axis on the near side. ✅ Red-proofs: the mouth at the order's start ⇒ red;
        /// the far mouth accepted as lined up ⇒ no turn ⇒ red.</summary>
        [Fact]
        public void CE6603_ClearLane_KnownField_ToolOnBeforeTheNearEdge_TurnsOutsideTheFarEdge_ProofsBack()
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            if (!repo.TryGetTable(typeof(Hrot.Map.Common.Components.EditablePolyline), out _)) repo.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
            var f = repo.CreateEntity();
            repo.AddComponent(f, new SimTransform { Position = new Vector3(120f, -20f, 0f), Rotation = Quaternion.Identity });
            repo.AddComponent(f, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7303 });
            repo.SetManagedComponent(f, new Hrot.Map.Common.Components.EditablePolyline { Points = new[] { new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(100f, 40f), new Vector2(0f, 40f) } });
            Fdp.Toolkit.Terrain.MineClearing Tool() => repo.HasComponent<Fdp.Toolkit.Terrain.MineClearing>(w.Man) ? repo.GetComponentRO<Fdp.Toolkit.Terrain.MineClearing>(w.Man) : default;
            void At(float x, float y) { repo.GetComponentRW<SimTransform>(w.Man).Position = new Vector3(x, y, 0f); for (int i = 0; i < 3; i++) w.Tick(); }
            Vector3 Dest() => Move(repo, w.Man).Destination;
            w.Start(BehaviorNames.ClearLane, "{\"Field\":7303,\"Start\":[150,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":2}");
            for (int i = 0; i < 3; i++) w.Tick();
            float mouth = 120f - ClearLaneBehavior.MouthMarginMetres, farEnd = 220f + ClearLaneBehavior.ClearOfFieldMetres;
            Assert.Equal(mouth - ClearLaneBehavior.ApproachMetres, Dest().X, 1);   // ★ lined up behind the near EDGE, not behind the start at 150
            At(mouth - ClearLaneBehavior.ApproachMetres, 0f); At(mouth + 1f, 0f);
            Assert.Equal(1, Tool().Active);                                    // ★ ON before the first mine
            At(farEnd - 0.5f, 0f);
            Assert.Equal(1, Tool().Active);
            Assert.Equal(farEnd + ClearLaneBehavior.ApproachMetres, Dest().X, 1);  // ★ the turn: lined up OUTSIDE, beyond the far edge
            At(farEnd + ClearLaneBehavior.ApproachMetres, 0f); At(farEnd - 1f, 0f);
            Assert.Equal(farEnd - 1f - ClearLaneBehavior.LegMetres, Dest().X, 1);  // ★ the proofing pass: back down the lane, tool on, at the tool's pace
            Assert.Equal(ClearLaneBehavior.DefaultPace, Move(repo, w.Man).Speed, 2);
            Assert.Equal(1, Tool().Active);
            At(mouth + 0.5f, 0f);
            Assert.Equal(0, Tool().Active);                                    // off at the near mouth
            Assert.Equal(mouth - ClearLaneBehavior.ApproachMetres, Dest().X, 1);
            Assert.Equal(ClearLaneBehavior.AsideMetres, MathF.Abs(Dest().Y), 1);
            At(Dest().X, Dest().Y);
            Assert.Equal(NodeStatus.Success, w.Finished);
        }

        /// <summary>⭐⭐ CE-6603 (`2026-12-24`, measured: the clearer ORBITED its lining-up point 340 s — 1.5 m arrival and 3 m legs inside a ~7.5 m turning circle,
        /// and the re-line before the mouth sent it round again) — a clearer with vehicle params lines up by its OWN turning radius: the lining-up point ApproachTurns
        /// radii back, reached within one radius; on the axis it steers LookaheadTurns radii ahead; knocked off before the mouth it steers back (no re-line); off the
        /// axis AT the mouth it lines up again, at most MaxReLines times, then Failure. ✅ Red-proofs: 1.5 m arrival ⇒ red; the re-line before the mouth ⇒ red;
        /// no cap ⇒ red.</summary>
        [Fact]
        public void CE6603_ClearLane_LinesUpByItsTurningRadius_NeverOrbits_ReLinesAtTheMouthAtMostTwice()
        {
            var w = new StationWeaponBehaviorTests.World();
            var repo = w.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            if (!repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) repo.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            var vp = global::CarKinem.Core.VehiclePresets.GetPreset(global::CarKinem.Core.VehicleClass.Tank);
            vp.Length = 9f; vp.WheelBase = 5.4f;                               // the clearer as the TKB builds it (9 m ⇒ wheelbase 0.6 × length)
            repo.AddComponent(w.Man, vp);
            float r = ClearLaneBehavior.TurnRadiusOf(repo, w.Man, ClearLaneBehavior.DefaultSpeed);
            Assert.InRange(r, 7f, 8f);
            void At(float x, float y) { repo.GetComponentRW<SimTransform>(w.Man).Position = new Vector3(x, y, 0f); for (int i = 0; i < 3; i++) w.Tick(); }
            Vector3 Dest() => Move(repo, w.Man).Destination;
            w.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":2}");
            for (int i = 0; i < 3; i++) w.Tick();
            float app = 100f - ClearLaneBehavior.ApproachTurns * r;
            Assert.Equal(app, Dest().X, 1);                                    // ★ lined up ApproachTurns radii back
            At(app + 0.8f * r, 0.5f * r);                                      // ★ within a turning radius of it: reached (1.5 m would orbit)
            Assert.Equal(app + 0.8f * r + ClearLaneBehavior.LookaheadTurns * r, Dest().X, 1);   // ★ steers a look-ahead on the axis
            Assert.Equal(0f, Dest().Y, 2);
            At(90f, 6f);                                                       // ★ off the axis before the mouth: steers back, no re-line
            Assert.Equal(90f + ClearLaneBehavior.LookaheadTurns * r, Dest().X, 1);
            for (int n = 0; n < ClearLaneBehavior.MaxReLines; n++)
            {
                At(99f, 6f);                                                   // off the axis AT the mouth ⇒ lines up again
                Assert.Equal(app, Dest().X, 1);
                Assert.Null(w.Finished);
                At(app, 0f);
            }
            At(99f, 6f);                                                       // ★ once more ⇒ Failure, never a loop
            Assert.Equal(NodeStatus.Failure, w.Finished);
            Assert.Equal(0, repo.HasComponent<Fdp.Toolkit.Terrain.MineClearing>(w.Man) ? repo.GetComponentRO<Fdp.Toolkit.Terrain.MineClearing>(w.Man).Active : 0);
        }

        /// <summary>⭐ CE-6603 — no 0.5 m of progress for <see cref="ClearLaneBehavior.StuckSeconds"/> ⇒ Failure: a clearer never stands for ever (📐 the editor probe:
        /// 700 s 15 m off the lane). ✅ Red-proof: the rule dropped ⇒ still running.</summary>
        [Fact]
        public void CE6603_ClearLane_NeverStandsForEver()
        {
            var w2 = new StationWeaponBehaviorTests.World();
            if (!w2.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.MineClearing>()) w2.Repo.RegisterComponent<Fdp.Toolkit.Terrain.MineClearing>();
            w2.Start(BehaviorNames.ClearLane, "{\"Start\":[100,0,0],\"End\":[180,0,0],\"Width\":5,\"Tool\":2}");
            for (int i = 0; i < (int)((ClearLaneBehavior.StuckSeconds + 2f) / 0.016f) && w2.Finished == null; i++) w2.Tick();
            Assert.Equal(NodeStatus.Failure, w2.Finished);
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
            Assert.Equal(new Vector3(140f, 0f, 0f), (Vector3)dto.Post1);                                   // the far side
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

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Contracts;
using Hrot.MuscleCharacter.Animation.Look;
using Fdp.Core;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-2092</c> / <c>CE-2093</c> — the SHIPPED <c>TakeCover</c> / <c>FallBack</c> trees
    /// (<c>Assets/BTrees/Tactics/</c>) run from the PRODUCTION registry through the real ingress and brain: an order starts
    /// the tree, the tree's node owns a sensor pointed at the threat, an answer moves the unit, and the run ends when
    /// nothing is left to hide from. 📄 <c>docs/DESIGN_Eqs_Consuming_Behaviours.md</c> §2 (R-204).
    /// </summary>
    public sealed class TacticsTreesTests
    {
        private sealed class World
        {
            public readonly EntityRepository Repo = new();
            public readonly BehaviorRegistry Registry = new();
            public readonly Entity Unit;
            private readonly BehaviorIngressSystem _ingress;
            private readonly BrainTickSystem _brain;
            private double _time;
            private long _frame;

            public World()
            {
                SimHostComponentRegistry.RegisterAll(Repo);
                CognitiveComponentRegistry.RegisterAll(Repo);
                BlueprintTierTable.RegisterAll(Repo);
                var geo = UtmTransform.AtOrigin(0.0, 0.0, 0.0);
                Repo.SetSingletonManaged<IGeographicTransform>(geo);
                CgfBehaviorSetup.LoadFromAiAssembly(Registry);
                Fdp.Toolkit.Utility.StandardInputs.RegisterAll();   // ⭐ CE-2073 — as CgfLogicPack's input scan does in production
                _ingress = new BehaviorIngressSystem(Registry);
                _brain   = new BrainTickSystem(Registry);

                Unit = Repo.CreateEntity();
                Repo.AddComponent(Unit, new BehaviorState());
                Repo.AddComponent(Unit, new LocomotionChannel());
                Tick();
            }

            public string? TaskName => Registry.TryGetName(Repo.GetComponent<BehaviorState>(Unit).ActiveBehaviorHash, out var n) ? n : null;

            public void Tick()
            {
                _time += 0.016;
                Repo.SetSingleton(new GlobalTime { TotalTime = _time, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = ++_frame });
                Repo.SetSimulationTime((float)_time);
                // ⭐ CE-3469 — the kernel's order (as CivilianHsmTests / ScenarioRulesTests, CE-7035): version, swap, and the last-tick view before the brains;
                //   without it a declared cross-entity read under HROT_READ_CHECK=1 has no tick-start copy (it threw) or a stale one (a target's Health never fell)
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) Repo.Tick();
                Repo.Bus.SwapBuffers();
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) Repo.CaptureLastTick();
                _ingress.Execute(Repo, 0.016f);
                _brain.Execute(Repo, 0.016f);
                Repo.FlushCommandBuffers();
            }

            public void Order(string behaviour, string json = "{}")
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Unit, BehaviorName = behaviour, JsonParams = json, Origin = BehaviorOrigin.Superior });

            /// <summary>⭐ CE-2073 — the unit as a soldier: healthy, armed, able to fire.</summary>
            public void Arm(float health01 = 1f)
            {
                Repo.AddComponent(Unit, new Fdp.Toolkit.Combat.Components.Health { Current = health01 * 100f, Max = 100f });
                Repo.AddComponent(Unit, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 30, MaxAmmo = 30, MuzzleVelocity = 800f });
                Repo.AddComponent(Unit, new WeaponChannel());
            }

            /// <summary>⭐ WL-4 — the unit as the shipped Grenadier: its type's suite (mount 0 rifle, mount 1 an M67 thrown at 15 m/s,
            /// range 25 m) and the grenade mount child with four rounds.</summary>
            public void ArmGrenades()
            {
                var db = new Fdp.Toolkit.Tkb.TkbDatabase();
                db.Register(new Fdp.Interfaces.TkbTemplate("M67 grenade", 6001) { DisType = new DISEntityType { Kind = 2 } });
                var type = new Fdp.Interfaces.TkbTemplate("Grenadier", 77);
                type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
                {
                    new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Range = 300f },
                    new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { MuzzleVelocity = 15f, Range = 25f, AmmoGuid = 6001 },
                } });
                db.Register(type);
                Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                Repo.AddComponent(Unit, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(77) });
                if (!Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponMountInfo>())
                    Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();   // CGF registers it (CgfComponentRegistry)
                var grenade = Repo.CreateEntity();
                Repo.AddComponent(grenade, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = Unit, InstanceId = 1 });
                Repo.AddComponent(grenade, new Fdp.Toolkit.Combat.Components.WeaponMountInfo { MountIndex = 1 });
                Repo.AddComponent(grenade, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 4, MaxAmmo = 4, MuzzleVelocity = 15f });
            }

            /// <summary>An answer of <paramref name="score"/> (the best point's score) on <paramref name="sensor"/>.</summary>
            public void AnswerScored(Entity sensor, uint tick, float x, float y, float score)
            {
                var buf = new EqsCognitiveBuffer { Count = 1, LastUpdateTick = tick };
                buf.GetSpanRW()[0] = new EqsResult { PositionX = x, PositionY = y, Score = score };
                Repo.SetComponent(sensor, buf);
            }

            /// <summary>⭐ CE-2275 D-2d — an answer of several points, best first.</summary>
            public void AnswerPoints(Entity sensor, uint tick, params (float X, float Y)[] points)
            {
                var buf = new EqsCognitiveBuffer { Count = points.Length, LastUpdateTick = tick };
                for (int i = 0; i < points.Length; i++)
                    buf.GetSpanRW()[i] = new EqsResult { PositionX = points[i].X, PositionY = points[i].Y, Score = 1f - 0.1f * i };
                Repo.SetComponent(sensor, buf);
            }

            /// <summary>⭐ CE-2073 — a contact remembered FRESH (tracked to saturation), armed or not.</summary>
            public unsafe Entity Contact(bool armed)
            {
                var e = Repo.CreateEntity();
                if (armed) Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 30, MaxAmmo = 30 });
                if (!Repo.HasComponent<TargetMemory>(Unit)) Repo.AddComponent(Unit, new TargetMemory());
                ref var mem = ref Repo.GetComponentRW<TargetMemory>(Unit);
                mem.EntityIds[mem.Count] = (long)e.PackedValue;
                mem.Freshness[mem.Count] = Fdp.Toolkit.Perception.PerceptionConstants.FreshnessSaturation;
                mem.Modalities[mem.Count] = (byte)SensorModality.Visual;
                mem.Count++;
                return e;
            }

            public bool Finished(out Fbt.NodeStatus result)
            {
                result = default;
                foreach (var evt in Repo.Bus.Read<BehaviorFinishedEvent>())
                    if (evt.Entity.Equals(Unit)) { result = evt.Result; return true; }
                return false;
            }

            public unsafe void Remember(Entity threat)
            {
                if (!Repo.HasComponent<TargetMemory>(Unit)) Repo.AddComponent(Unit, new TargetMemory());
                ref var mem = ref Repo.GetComponentRW<TargetMemory>(Unit);
                if (threat.IsNull) { mem.Count = 0; return; }
                mem.EntityIds[0] = (long)threat.PackedValue;
                mem.Freshness[0] = 10f;
                mem.Count = 1;
            }

            /// <summary>⭐ CE-3063 — a HEARD contact (no entity) in the unit's memory; returns its memory id.</summary>
            public long Hear(float x, float y, float radius)
            {
                if (!Repo.HasComponent<TargetMemory>(Unit)) Repo.AddComponent(Unit, new TargetMemory());
                ref var mem = ref Repo.GetComponentRW<TargetMemory>(Unit);
                return TargetMemory.HearContact(ref mem, x, y, 0f, radius, 4 /* small arms */, 100f, (uint)_frame);
            }

            public void Answer(Entity sensor, uint tick, float x, float y)
            {
                var buf = new EqsCognitiveBuffer { Count = 1, LastUpdateTick = tick };
                buf.GetSpanRW()[0] = new EqsResult { PositionX = x, PositionY = y, Score = 1f };
                Repo.SetComponent(sensor, buf);
            }

            /// <summary>⭐ CE-3082 — the names of the HSM behaviour's active leaves (one per region).</summary>
            public unsafe string[] ActiveStates(string behaviour)
            {
                Assert.True(Registry.TryGetId(behaviour, out int id));
                Assert.True(Registry.TryGetDefinition(id, out var def));
                if (!Fdp.Toolkit.Behavior.RootHsmAccess.TryGetInstance(Repo, Unit, out byte* ptr, out int size)) return System.Array.Empty<string>();
                ushort* leaves = Fhsm.Kernel.HsmKernel.GetActiveLeafIds(ptr, size, out int count);
                var names = new string[count];
                for (int i = 0; i < count; i++) names[i] = leaves[i] == 0xFFFF ? "-" : def!.HsmMetadata?.GetStateName(leaves[i]) ?? $"State_{leaves[i]}";
                return names;
            }

            public void SetHealth(float health01) => Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(Unit).Current = health01 * 100f;

            /// <summary>⭐ CE-3082 / CE-3160 — the decision's CURRENT WINNER as the tree keeps it: <c>Choice</c> in the C# CombatPosture's block.</summary>
            public unsafe byte Winner(string behaviour)
            {
                Assert.True(Registry.TryGetId(behaviour, out int hash));
                Assert.True(Fdp.Toolkit.Behavior.RootParamsAccess.TryGetBlockFor<CombatPostureBehavior.CombatPostureBlackboard>(Repo, Unit, hash, out var b));
                return b->Choice.Winner;
            }

            /// <summary>⭐ CE-3084 — a sensor holds <paramref name="contact"/> NOW, by sight (what <c>ThreatInSight</c> reads).</summary>
            public unsafe void See(Entity contact)
            {
                if (!Repo.IsComponentTypeRegistered<ActiveSensorTracks>()) Repo.RegisterComponent<ActiveSensorTracks>();
                if (!Repo.HasComponent<ActiveSensorTracks>(Unit)) Repo.AddComponent(Unit, new ActiveSensorTracks());
                ref var t = ref Repo.GetComponentRW<ActiveSensorTracks>(Unit);
                t.EntityIds[t.Count] = (long)contact.PackedValue;
                t.Modalities[t.Count] = (byte)SensorModality.Visual;
                t.Count++;
            }

            /// <summary>⭐ CE-3084 — the nested approach decision's current winner (<c>St.approachChoice</c> in CombatPosture's block).</summary>
            public unsafe byte ApproachWinner()
            {
                Assert.True(Registry.TryGetId("CombatPosture", out int hash));
                Assert.True(Fdp.Toolkit.Behavior.RootParamsAccess.TryGetBlockFor<CombatPostureBehavior.CombatPostureBlackboard>(Repo, Unit, hash, out var b));
                return b->ApproachChoice.Winner;
            }

            public unsafe Vector3 Destination()
            {
                ref readonly var ch = ref Repo.GetComponentRO<LocomotionChannel>(Unit);
                fixed (byte* src = ch.Params) return ((MoveToParams*)src)->Destination;
            }
        }

        // ── ⭐ CE-2073 — the CombatPosture tree (docs/DESIGN_Decision_Layer.md §3.3b) ───────────────────────────────────

        private const string Objective = "{\"advance\":{\"Objective\":[200,0,0],\"Speed\":3,\"ArrivalRadius\":5,\"CooldownSeconds\":1}}";

        [Fact]
        public void CE2073_CombatPosture_IsCompiledAndRegistered()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId("CombatPosture", out _), "a mission task must be able to name it");
        }

        [Fact]
        public void CE2073_AgainstAWeakEnemy_ThePostureAdvancesFiring_AndEndsAtTheObjective()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: false);                       // a weak enemy ⇒ AdvanceAndAttack
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());  // towards the OBJECTIVE
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite).IsNull, "the posture keeps its own cover sensor");
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.RetreatSite).IsNull, "…and its retreat sensor");

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // arrived
            w.Tick();
            w.Tick();
            Assert.NotEqual("CombatPosture", w.TaskName);              // the mission task is done
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite).IsNull, "the run's sensors go with it");
        }

        /// <summary>⭐ <c>CE-4652</c> — the decision's cover query looks as far as the TakeCover branch (PeekAndFire) searches, the retreat
        /// query keeps its own: 📐 <c>uf-squad-under-fire</c> scored cover 60 m off, the branch searched 15 m, found none, waited, failed and
        /// was chosen again — the hostiles never fired.</summary>
        [Fact]
        public void CE4652_ThePosturesCoverQuery_LooksAsFarAsItsTakeCoverBranch_TheRetreatQueryKeepsItsOwn()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            var cover = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite);
            var retreat = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.RetreatSite);
            Assert.False(cover.IsNull);
            Assert.False(retreat.IsNull);
            Assert.Equal(PeekAndFireNodes.Defaults.SearchRadius, w.Repo.GetComponentRO<EqsSensor>(cover).SearchRadius);
            Assert.Equal(60f, w.Repo.GetComponentRO<EqsSensor>(retreat).SearchRadius);
        }

        private const string StayObjective ="{\"advance\":{\"Objective\":[200,0,0],\"Speed\":3,\"ArrivalRadius\":5,\"CooldownSeconds\":1},\"stay\":true}";

        /// <summary>⭐ <c>CE-2297</c> slice 2a (R-2055) — a STAYING posture: the same advance against a weak enemy does not end on
        /// arrival — he is still on the task and still firing (the twin of the rail above, which ends there).</summary>
        [Fact]
        public void CE2297_Staying_ArrivalDoesNotEndThePosture_AndHeKeepsFiring()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);                                   // a weak enemy ⇒ AdvanceAndAttack
            w.Order("CombatPosture", StayObjective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // arrived
            uint move = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);                 // he stays
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            // … THERE: the arrived advance holds (AdvanceParams.Stay) — without it the branch succeeds, restarts and re-issues the move
            Assert.Equal(move, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite).IsNull, "the run and its sensors go on");
        }

        /// <summary>⭐ <c>CE-2297</c> slice 2a — with nothing to fight a staying posture arrives and holds there (the squad's Hold /
        /// Watch man: before, the posture ended on arrival and he idled with no eyes — Look Direction §3.3a known-rot).</summary>
        [Fact]
        public void CE2297_Staying_WithNothingToFight_HeHoldsAtThePoint()
        {
            var w = new World();
            w.Arm();
            w.Order("CombatPosture", StayObjective);
            for (int i = 0; i < 4; i++) w.Tick();
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // arrived
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);
        }

        [Fact]
        /// <summary>⭐ <c>CE-2105</c> (R-208, 🔒 user: "advance without enemy") — with nothing to fight a healthy, armed unit ADVANCES
        /// on to its objective, firing at nothing. ⛔ SUPERSEDED (CE-2073): it held, and an advance whose enemy fell short of the
        /// objective never reached it.</summary>
        public void CE2105_WithNothingToFight_ThePostureAdvancesToTheObjective_WithoutFiring()
        {
            var w = new World();
            w.Arm();
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);                 // still on its way
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());
            Assert.NotEqual(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
        }

        /// <summary>
        /// ⭐ <c>CE-2123</c> — the library <c>AdvanceTo</c>: with an enemy IN SIGHT a healthy soldier still goes to its objective and
        /// fires on the way. 📐 Why it exists: <c>CombatPosture</c> in the same situation chooses Suppress and stays put (measured on
        /// this harness and live on <c>tt-suppress-flank</c>), so it cannot carry a squad leader's MOVE order. DESIGN_Squad_Tactics §3.6.
        /// </summary>
        [Fact]
        public void CE2123_AdvanceTo_MovesToItsObjective_UnderContact_FiringOnTheWay()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: true);
            w.See(enemy);
            w.Order("AdvanceTo", "{\"Objective\":[200,0,0],\"Speed\":3}");
            for (int i = 0; i < 6; i++) Step(w);
            Assert.Equal("AdvanceTo", w.TaskName);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Arrive(w);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { w.Tick(); done = w.Finished(out result); }
            Assert.True(done, "arrival ends the order");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        [Fact]
        public void CE2073_HurtWithCover_ThePostureSwitchesToTakeCover()
        {
            var w = new World();
            w.Arm(health01: 0.3f);
            var enemy = w.Contact(armed: true);
            w.Contact(armed: true);                                    // outnumbered
            w.Order("CombatPosture", Objective);
            w.Tick();
            w.Tick();
            var cover = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite);
            Assert.False(cover.IsNull);
            w.Answer(cover, 5, 30f, 40f);                              // good cover nearby ⇒ TakeCover wins
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal("CombatPosture", w.TaskName);
            // ⭐ CE-3158 G-6 — the TakeCover option runs the library's fight-from-cover node (PeekAndFire) and its sensor
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PeekAndFireNodes.CoverSite).IsNull,
                "the TakeCover child runs, with its own sensor");
        }

        /// <summary>
        /// ⭐ <c>CE-3090</c> (🔒 user 2026-10-07, docs/DESIGN_Decision_Layer.md §3.3f) — a WOUNDED unit on OPEN GROUND (no cover, no
        /// hidden retreat), outnumbered: the posture picks HoldProne, stops moving and returns fire. ⛔ SUPERSEDED: TakeCover and Flee
        /// both scored 0 and the unit kept advancing at 10 HP (U6, backend).
        /// </summary>
        [Fact]
        public void CE3090_WoundedOnOpenGround_HoldsProne_StopsAndReturnsFire()
        {
            const string host = "CombatPosture";   // ⭐ CE-3160 (R-266) — the HSM and blueprint hosts are retired
            var w = new World();
            w.Arm(health01: 0.2f);
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());   // CE-2121: a body that can lie down
            w.Contact(armed: true);
            w.Contact(armed: true);                                    // outnumbered
            w.Order(host, Objective);
            for (int i = 0; i < 8; i++) w.Tick();                      // the sensors answer nothing: open ground
            Assert.Equal((byte)Fdp.Toolkit.Utility.Posture.HoldProne, w.Winner(host));
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.Equal(host, w.TaskName);                            // the posture holds; the mission task does not end
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone,       // ⭐ CE-2121 — and asks the body to lie down
                w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Unit).TargetStance);
        }

        // ── ⭐ CE-3084 (G6) — the approach decision nested in the advance (docs/DESIGN_Decision_Layer.md §3.3e) ─────────────

        [Fact]
        public void CE3084_AttackApproach_IsRegistered_WithItsOptionNames()
        {
            Fdp.Toolkit.Utility.UtilityDecisionCatalog.EnsureRegistered();
            var id = Fdp.Toolkit.Utility.UtilityDecisionCatalog.ComputeId("3c6f9e42-5d10-6f3a-ac23-approach00001");
            Assert.True(Fdp.Toolkit.Utility.UtilityDecisionCatalog.Shared.TryGet(id, out var def, out _));
            Assert.Equal(typeof(Fdp.Toolkit.Utility.Approach), def!.OptionNames);
            Assert.Equal("Flank", def.OptionName((int)Fdp.Toolkit.Utility.Approach.Flank));
        }

        /// <summary>⭐ ④ — out of sight, with a scored flank, the advancing unit FLANKS (moving there, firing); on arrival it does not
        /// end the run — it sees the target from the flank and goes straight on to the objective (Direct).</summary>
        [Fact]
        public void CE3084_OutOfSight_TheAdvanceFlanksFirst_ThenGoesStraightOnFromTheFlank()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: false);                       // a weak enemy ⇒ AdvanceAndAttack; NOT in sight
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Direct, w.ApproachWinner());   // nothing scored yet ⇒ straight on
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());
            var flankScore = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite);
            Assert.False(flankScore.IsNull, "the approach keeps its own flank sensor");
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FiringScoreSite).IsNull, "…and its firing-position sensor");
            Assert.Equal(enemy, w.Repo.GetComponentRO<EqsSensor>(flankScore).ContextSlot1);

            w.Answer(flankScore, 5, 60f, 80f);                         // a good flank exists
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Flank, w.ApproachWinner());
            var flank = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FlankSite);
            Assert.False(flank.IsNull, "the Flank manoeuvre runs, with its own sensor");
            w.Answer(flank, 6, 30f, 40f);
            w.Tick();
            Assert.Equal(new Vector3(30f, 40f, 0f), w.Destination());   // to the flank …
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);   // … firing

            w.See(enemy);                                              // from the flank the target is in sight
            // ⭐ CE-4395 (R-3085) — as perception does when a contact enters his tracks (ActiveSensorTracksUpdateSystem.cs:95): the sighting WAKES
            //   the cadenced approach decision, which re-scores (→ Direct) before the finished flank can end the run
            if (!w.Repo.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SensorChangedEvent>()) w.Repo.RegisterEvent<Fdp.Toolkit.Perception.Events.SensorChangedEvent>();
            w.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = w.Unit, Target = enemy, What = Fdp.Toolkit.Perception.Events.SensorChange.Acquired });
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // arrived at the flank
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal("CombatPosture", w.TaskName);                 // ⭐ F2: arrival did NOT end the run
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Direct, w.ApproachWinner());
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());  // straight on to the objective
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
        }

        private const string PostedObjective = "{\"advance\":{\"Objective\":[0,0,0],\"Speed\":3,\"ArrivalRadius\":1,\"CooldownSeconds\":1},\"stay\":true,"
                                             + "\"post\":{\"point\":[0,0,0],\"radius\":4,\"window\":false}}";

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-2d (PC-14, DA-44) — a POSTED man's flank stays on his post: of a flank answer whose best point is 50 m off
        /// it and whose second is inside it, he takes the second; an answer with nothing on his post moves him nowhere and he fights
        /// from where he stands. 🔴 Red before: measured live (<c>sq-defend-house</c>) the approach moves took posted men 5–7 m off.
        /// </summary>
        [Fact]
        public void CE2275_APostedMansFlank_StaysOnHisPost_AndNothingOnItMeansHeFightsWhereHeStands()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: false);                       // a weak enemy ⇒ AdvanceAndAttack; NOT in sight
            w.Order("CombatPosture", PostedObjective);
            for (int i = 0; i < 4; i++) w.Tick();
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f);   // a good flank exists
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Flank, w.ApproachWinner());
            var flank = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FlankSite);
            Assert.False(flank.IsNull, "the Flank manoeuvre runs");

            w.AnswerPoints(flank, 6, (30f, 40f), (3f, 1f));            // best 50 m off his post, second inside it
            w.Tick();
            Assert.Equal(new Vector3(3f, 1f, 0f), w.Destination());     // ⭐ the best point ON his post

            var w2 = new World();
            w2.Arm();
            w2.Contact(armed: false);
            w2.Order("CombatPosture", PostedObjective);
            for (int i = 0; i < 4; i++) w2.Tick();
            w2.Answer(EqsChildSensor.Find(w2.Repo, w2.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f);
            Decide(w2);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            var flank2 = EqsChildSensor.Find(w2.Repo, w2.Unit, EqsTacticsNodes.FlankSite);
            Assert.False(flank2.IsNull, "the Flank manoeuvre runs");
            w2.AnswerPoints(flank2, 6, (30f, 40f), (12f, 9f));         // nothing on his post
            Decide(w2);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.NotEqual(new Vector3(30f, 40f, 0f), w2.Destination());
            Assert.NotEqual(new Vector3(12f, 9f, 0f), w2.Destination());
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w2.Repo.GetComponentRO<WeaponChannel>(w2.Unit).ActiveAction);   // … he fights
        }

        private const string PostedAway = "{\"advance\":{\"Objective\":[10,0,0],\"Speed\":3,\"ArrivalRadius\":1,\"CooldownSeconds\":1},\"stay\":true,"
                                        + "\"post\":{\"point\":[10,0,0],\"radius\":4,\"window\":false}}";

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-2e (PC-14, DA-45) — a POSTED man not yet on his post goes there whatever the fight's decision: here an armed
        /// enemy he remembers but cannot see makes the decision something other than the advance, and he still walks to his post. 🔴 Red
        /// before: measured live (<c>sq-defend-house</c>) the first contact flipped the posture to Suppress on the stairs and he stood there.
        /// </summary>
        [Fact]
        public unsafe void CE2275_APostedManNotYetOnHisPost_GoesThere_WhateverTheDecision()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero });
            w.Contact(armed: true);
            w.Repo.GetComponentRW<TargetMemory>(w.Unit).PositionsX[0] = 30f;   // ⭐ CE-2588 — 30 m off: an unseen man at his feet is not one Suppress fires at
            w.Order("CombatPosture", PostedAway);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.NotEqual((byte)Fdp.Toolkit.Utility.Posture.AdvanceAndAttack, w.Winner("CombatPosture"));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(10f, 0f, 0f), w.Destination());   // ⭐ to his post
        }

        /// <summary>⭐ D-2e — <see cref="PostureNodes.OffPost"/>'s latch: off ⇒ go; within 1.5 m ⇒ occupied, and inside his room (4 m) the fight
        /// may move him without being pulled back (D-2d's moves); carried out of the room ⇒ back; his alternate counts as on his post; no post
        /// ⇒ never.</summary>
        [Fact]
        public void CE2275_OffPost_LatchesOnArrival_FreesHisRoom_AndCallsHimBackFromOutsideIt()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero });
            var p = new PeekAndFireParams { Anchor = new Vector3(10f, 0f, 0f), AnchorRadius = 4f, MatchRadius = 1f,
                                            AnchorAlternate = new Vector3(0f, 10f, 0f), AnchorHasAlternate = 1 };
            var ws = default(OccupyState);
            void At(float x, float y) => w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(x, y, 0f);
            bool Off() => PostureNodes.OffPost(ref p, ref ws, w.Unit, w.Repo);

            Assert.True(Off(), "not yet on his post");
            At(7f, 0f);   Assert.True(Off(), "3 m off and never there yet: still going");
            At(9f, 0f);   Assert.False(Off());
            At(7f, 0f);   Assert.False(Off(), "inside his room after occupying: the fight may move him");
            At(4f, 0f);   Assert.True(Off(), "carried out of his room: back");
            At(9.2f, 0f); Assert.False(Off());
            var ws2 = default(OccupyState);
            At(0f, 10.5f); Assert.False(PostureNodes.OffPost(ref p, ref ws2, w.Unit, w.Repo), "his alternate is his post too");
            var none = new PeekAndFireParams();
            Assert.False(PostureNodes.OffPost(ref none, ref ws2, w.Unit, w.Repo), "no post: never");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2588</c> — a post SMALLER than <see cref="PostureNodes.OccupiedMetres"/> (a clearing drill's stack point, 1.2 m): occupied only
        /// within its radius, and called back only beyond 1.5 m — never a band where he flips every tick. 📐 bd-sixth-sense-clear-known: between
        /// 1.2 and 1.5 m the latch flipped each tick, the occupy branch stopped and re-issued his move, and he stood on the stair for 7 s.
        /// 🔴 Red-proof: the old latch (occupied within 1.5, back beyond the radius) ⇒ the 1.3 m reads flip true / false.
        /// </summary>
        [Fact]
        public void CE2588_OffPost_ASmallPost_HasNoBandWhereTheLatchFlips()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero });
            var p = new PeekAndFireParams { Anchor = new Vector3(10f, 0f, 0f), AnchorRadius = 1.2f, MatchRadius = 1f };
            var ws = default(OccupyState);
            void At(float x) => w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(x, 0f, 0f);
            bool Off() => PostureNodes.OffPost(ref p, ref ws, w.Unit, w.Repo);

            At(8.7f);                       // 1.3 m off: not yet within his post's 1.2 m
            for (int i = 0; i < 5; i++) Assert.True(Off(), $"1.3 m off, read {i}: still going, every time");
            At(9f);  Assert.False(Off());   // 1.0 m: occupied
            At(8.7f);
            for (int i = 0; i < 5; i++) Assert.False(Off(), $"1.3 m after occupying, read {i}: he stays — no flip");
            At(8.4f); Assert.True(Off(), "1.6 m: carried out, back");
        }

        /// <summary>
        /// ⭐⭐ WL-4 W-12f (DESIGN_Weapon_Layers §5f) — out of sight, a GRENADIER with an equally good flank and throwing spot CLOSES
        /// TO THROW: the approach keeps a throwing-position sensor pointed at the LAST-KNOWN point (L-5 — not the live entity), the
        /// CloseToThrow manoeuvre moves the unit there and the weapon keeps firing (the weapon brain throws while the target hides).
        /// 🔴 Red before: the approach had no throw option and no throw sensor.
        /// </summary>
        [Fact]
        public void WL4_OutOfSight_AGrenadier_ClosesToThrow_AtTheLastKnownPoint()
        {
            var w = new World();
            w.Arm();
            w.ArmGrenades();
            var enemy = w.Contact(armed: false);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            var throwScore = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.ThrowScoreSite);
            Assert.False(throwScore.IsNull, "a grenadier's approach keeps a throwing-position sensor");
            var cfg = w.Repo.GetComponentRO<EqsSensor>(throwScore);
            Assert.True(cfg.ContextSlot1.IsNull, "L-5: not pointed at the live entity");
            Assert.NotEqual(0, cfg.ContextPointMask & EqsSensor.Point1Bit);   // … but at the remembered point

            w.AnswerScored(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f, 0.5f);
            w.AnswerScored(throwScore, 5, 10f, 12f, 0.5f);
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.CloseToThrow, w.ApproachWinner());

            var close = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.CloseToThrowSite);
            Assert.False(close.IsNull, "the CloseToThrow manoeuvre runs, with its own sensor");
            w.Answer(close, 6, 10f, 12f);
            w.Tick();
            Assert.Equal(new Vector3(10f, 12f, 0f), w.Destination());
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            _ = enemy;
        }

        /// <summary>⭐ WL-4 W-12f — a RIFLEMAN (no throwable) keeps no throw sensor and never closes to throw: he flanks.</summary>
        [Fact]
        public void WL4_ARifleman_NeverClosesToThrow()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.ThrowScoreSite).IsNull);
            w.AnswerScored(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f, 0.5f);
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Flank, w.ApproachWinner());
        }

        // ── ⭐⭐ AQ89 (R-269) — Suppress at a HIDDEN, equally armed enemy (docs/blueprints/Architect_Question_89_Suppress_And_Close.md) ──

        private static void Temperament(World w, float? risk = null, float? obey = null)
        {
            if (!w.Repo.IsComponentTypeRegistered<CombatTemperament>()) w.Repo.RegisterComponent<CombatTemperament>();
            var t = new CombatTemperament();
            if (risk is { } r) { t.RiskAcceptance = r; t.Set |= CombatTemperament.RiskAcceptanceSet; }
            if (obey is { } o) { t.Obedience = o; t.Set |= CombatTemperament.ObedienceSet; }
            w.Repo.AddComponent(w.Unit, t);
        }

        /// <summary>The unit has a sensor that holds nothing NOW — without one, <c>SightNow</c> reads "seen" (a world with no sensor model).</summary>
        private static void SeesNothing(World w)
        {
            if (!w.Repo.IsComponentTypeRegistered<ActiveSensorTracks>()) w.Repo.RegisterComponent<ActiveSensorTracks>();
            if (!w.Repo.HasComponent<ActiveSensorTracks>(w.Unit)) w.Repo.AddComponent(w.Unit, new ActiveSensorTracks());
        }

        private static unsafe byte BlindFireAsked(World w)
        {
            ref readonly var ch = ref w.Repo.GetComponentRO<WeaponChannel>(w.Unit);
            fixed (byte* src = ch.Params) return ((Fdp.Toolkit.Combat.Executors.AimAndFireParams*)src)->BlindFire;
        }

        /// <summary>
        /// ⭐ AQ89 A — an equally armed enemy out of sight: the posture is Suppress and the weapon is asked to SUPPRESS BLIND (the weapon
        /// brain then fires at the last-known spot). No close for a rifleman. 🔴 Red before: Suppress asked for aimed fire only, which
        /// held at a hidden target until the memory faded.
        /// </summary>
        [Fact]
        public void AQ89_A_AHiddenEqualEnemy_IsSuppressedBlind()
        {
            var w = new World();
            w.Arm();
            SeesNothing(w);
            w.Contact(armed: true);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal((byte)Fdp.Toolkit.Utility.Posture.Suppress, w.Winner("CombatPosture"));
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.Equal(1, BlindFireAsked(w));
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.CloseToThrowSite).IsNull, "a rifleman does not close");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4989</c> — FIRE DISCIPLINE: the suppress posture fires blind at a hidden man only when he was just lost or the round REACHES
        /// his remembered spot (some stance's line is clear — <c>StanceToReach</c>). On bt-range: 50 m north through the 2 m wall at y 40
        /// (x 10-18) ⇒ no blind round; the same 50 m through the gap at x 141 ⇒ blind fire; through the wall under an ordered ASSAULT ⇒ blind
        /// fire (it buys the time to close, AQ89 / AQ115). 📐 Tutorial T4: 205 of the attackers' 216 rounds struck the houses a median 100 m short
        /// of a defender they never saw; ⚠ a "near" rule instead silenced village-street-mg-flank's base of fire on the gun's window.
        /// 🔴 Red-proof: the discipline off ⇒ blind fire through the wall.
        /// </summary>
        [Fact]
        public unsafe void CE4989_SuppressFiresBlind_OnlyAtAManJustLostOrWhereTheRoundReaches()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            int BlindFrom(float x, bool assault = false)
            {
                var w = new World();
                w.Repo.SetSingletonManaged(terrain);
                w.Arm();
                w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
                SeesNothing(w);
                w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[mem.Count - 1] = x;
                mem.PositionsY[mem.Count - 1] = 80f;
                w.Order("CombatPosture", assault ? Objective[..^1] + ",\"assault\":true}" : Objective);
                Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(x, 30f, 0f), Rotation = Quaternion.Identity });
                PostureNodes.StanceToReach(w.Repo, w.Unit, new Vector3(x, 80f, 0f), null, out bool reaches);
                Assert.Equal(x > 100f, reaches);   // the geometry this rail stands on
                for (int i = 0; i < 10; i++)
                {
                    if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.Suppress;
                    w.Tick();
                }
                Assert.Equal("CombatPosture", w.TaskName);
                return BlindFireAsked(w);
            }
            Assert.Equal(0, BlindFrom(14f));                  // never seen, the wall in the way: he holds his rounds until he sees him
            Assert.Equal(1, BlindFrom(141f));                 // the line is clear: the rounds reach the spot
            Assert.Equal(1, BlindFrom(14f, assault: true));   // ordered to assault: blind fire buys the time to close (AQ89, AQ115)
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8311</c> (D-15, user-approved 2026-11-20) — a man SUPPRESSING a hidden enemy never does it standing in the open, and never stops
        /// FIRING: while his firing-position search on the enemy's last-known spot has no answer he suppresses from the lowest stance whose line
        /// clears (no terrain here ⇒ prone); once it answers a point 4 m off he runs there crouched, still suppressing blind.
        /// 📐 live bt-window-duel: a lone attacker blind-fired standing for 12 s, Van 1 4.5 m away, and was shot; ⛔ a cut that ran to COVER
        /// crouched fired into the van (0 rounds out in 35 s). 🔴 Red-proofs: no stance ⇒ standing ⇒ red; no move ⇒ no MoveTo ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE8311_ASuppressingMan_LiesDownInTheOpen_AndRunsToAFiringPositionOnTheSpot()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            SeesNothing(w);
            w.Contact(armed: true);
            w.Repo.GetComponentRW<TargetMemory>(w.Unit).PositionsX[w.Repo.GetComponentRO<TargetMemory>(w.Unit).Count - 1] = 30f;   // ⭐ CE-2588 — 30 m off: an unseen man at his feet is not one Suppress fires at
            w.Order("CombatPosture", Objective);
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            void Suppressing(int ticks, Entity firing = default)
            {
                for (int i = 0; i < ticks; i++)
                {
                    if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.Suppress;
                    if (!firing.IsNull) w.AnswerScored(firing, 5, 3f, 3f, 0.8f);
                    w.Tick();
                }
            }
            if (!w.Repo.HasComponent<SimTransform>(w.Unit)) w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            Suppressing(10);
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            Assert.Equal(1, BlindFireAsked(w));   // suppressing, lying down
            Assert.NotEqual(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);

            var firingSensor = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.SuppressFromSite);
            Assert.False(firingSensor.IsNull, "the firing-position search on the spot is up");
            Suppressing(3, firingSensor);
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));
            Assert.Equal(1, BlindFireAsked(w));   // still suppressing on the way
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13008</c> (MF-1 H-1) — A MAN IN THE OPEN WITH NO COVER TO RUN TO FIGHTS FROM WHERE HE IS: fight-from-cover's open half
        /// (<c>TakeCover</c>, DownInTheOpen) with a SEEN armed enemy and no cover answer fires AIMED at him, not blind, and makes no move.
        /// 📐 front-open-fire: four riflemen saw two enemies for 25 s and never fired a round. 🔴 Red-proof: drop the holding branch from
        /// <c>FireOnTheMove</c> ⇒ the weapon is stopped ⇒ red.
        /// </summary>
        [Fact]
        public void CE13008_InTheOpenWithNoCoverAnswer_HeFiresAimedAtTheEnemyHeSees()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var enemy = w.Contact(armed: true);
            w.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(80f, 0f, 0f), Rotation = Quaternion.Identity });
            var p = FightFromCoverBehavior.OpenDefaults;
            var ws = new EqsTacticsState();
            for (int i = 0; i < 10; i++)
            {
                w.Tick();
                Assert.Equal(Fbt.NodeStatus.Running, EqsTacticsNodes.TakeCover(ref p, ref ws, w.Unit, w.Repo));
                w.Repo.FlushCommandBuffers();
            }
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.TakeCoverSite).IsNull, "the cover search is up, unanswered");
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.Equal(0, BlindFireAsked(w));   // aimed at the man he sees
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3627</c> (C9, Buried_And_Moving §7.12) — a man on a moving deck is sent to the DECK's point, walked in the frame (<c>MoveAboard</c>, local), and the
        /// ship sailing on with the same answer re-issues nothing; another place on the deck does. 🔴 Red-proofs: the frame branch dropped ⇒ a world <c>MoveTo</c>;
        /// the new-place test made on the world point ⇒ a new walk every answer.
        /// </summary>
        [Fact]
        public void CE3627_OnAMovingDeck_TheCoverMoveIsInTheShipsFrame_AndIsKeptAsSheSails()
        {
            var w = new World();
            w.Arm();
            var ship = w.Repo.CreateEntity();
            w.Repo.AddComponent(ship, new SimTransform { Position = new Vector3(100f, 0f, 0f), Rotation = Quaternion.Identity });
            w.Repo.AddComponent(ship, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 700 });
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(112f, 0f, 2.7f), Rotation = Quaternion.Identity });
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(700), Local = new Vector3(12f, 0f, 2.7f) });
            var enemy = w.Contact(armed: true);
            w.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(150f, 100f, 0f), Rotation = Quaternion.Identity });
            var p = FightFromCoverBehavior.OpenDefaults;
            var ws = new EqsTacticsState();
            void Step() { w.Tick(); EqsTacticsNodes.TakeCover(ref p, ref ws, w.Unit, w.Repo); w.Repo.FlushCommandBuffers(); }
            void Deck(uint tick, float x, float y)
            {
                var buf = new EqsCognitiveBuffer { Count = 1, LastUpdateTick = tick, LastUpdateTimeSeconds = (float)w.Repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime };
                buf.GetSpanRW()[0] = new EqsResult { PositionX = x, PositionY = y, PositionZ = 2.7f, Score = 1f, Flags = CoverPointsGenerator.FlagOnFrame, FlagsMeaningful = CoverPointsGenerator.FlagOnFrame };
                w.Repo.SetComponent(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.TakeCoverSite), buf);
            }
            for (int i = 0; i < 3; i++) Step();
            Deck(5, 104f, -4f); Step();

            var walk = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit);
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, walk.ActiveAction);
            Assert.True(Vector3.Distance(new Vector3(4f, -4f, 2.7f), Issued(w)) < 0.1f, $"in the ship's frame: {Issued(w)}");
            uint instance = walk.ActionInstanceId;

            w.Repo.SetComponent(ship, new SimTransform { Position = new Vector3(130f, 0f, 0f), Rotation = Quaternion.Identity });
            Deck(6, 134f, -4f); Step();   // the same deck point, 30 m on
            Assert.Equal(instance, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
            w.Repo.SetComponent(ship, new SimTransform { Position = new Vector3(150f, 0f, 0f), Rotation = Quaternion.Identity });
            Deck(8, 156f, -4f); Step();   // 2 m from it on the deck (22 m in the world): not a new place
            Assert.Equal(instance, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
            Deck(7, 142f, -4f); Step();   // 12 m aft of it on the deck
            Assert.NotEqual(instance, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);

            static unsafe Vector3 Issued(World w)
            {
                ref readonly var ch = ref w.Repo.GetComponentRO<LocomotionChannel>(w.Unit);
                fixed (byte* src = ch.Params) return ((Fdp.Toolkit.Navigation.Executors.MoveAboardParams*)src)->Local;
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3627</c> — the under-fire reflex's own cover search (<c>UnderFire.CoverNear</c>) obeys the same rule: a standing craft's point is taken only when no
        /// static point is in reach, even a farther one. 🔴 Red-proof: the two ranked by distance alone ⇒ the craft's nearer point.
        /// </summary>
        [Fact]
        public void CE3627_TheReflexsCoverSearch_TakesAStandingCraftsPointOnlyWhenNothingElseIsNear()
        {
            var w = new World();
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            w.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "c9", assets));
            var craft = w.Repo.CreateEntity();
            w.Repo.AddComponent(craft, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("lcm-well") });
            w.Repo.AddComponent(craft, new SimTransform { Position = new Vector3(20f, 0f, 0f), Rotation = Quaternion.Identity });
            var wall = new CoverPoint { PositionX = -25f, PositionY = 0f, DirectionX = 1f, Quality = 1f };
            w.Repo.SetSingletonManaged<ICoverProvider>(new ManualCoverProvider(new[] { wall }));
            var at = Vector3.Zero;

            Assert.True(UnderFire.CoverNear(w.Repo, w.Unit, at, 40f, out var cover, out _));
            Assert.Equal(-25f, cover.X);
            w.Repo.SetSingletonManaged<ICoverProvider>(new ManualCoverProvider(System.Array.Empty<CoverPoint>()));
            Assert.True(UnderFire.CoverNear(w.Repo, w.Unit, at, 40f, out cover, out _));
            Assert.True(cover.X > 5f, $"the craft's: {cover}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3810</c> (user: <i>"Crawl to it."</i>) — UNDER FIRE, a move to cover that would keep him up longer than a rush is crawled: a WOUNDED man 10 m from
        /// cover (crouched × wounded = 1.8 m/s: 5.6 s) goes prone; a healthy man 4 m from it (3 m/s) dashes crouched, and so does the wounded one when nobody has fired.
        /// The crawl is left alone by the reflex (no new drop). 🔴 Red-proofs: the test dropped ⇒ the wounded man stays crouched; the pace not slowed by the wound ⇒ crouched.
        /// </summary>
        [Fact]
        public void CE3810_UnderFire_AWoundedMansLongWayToCoverIsCrawled_AHealthyMansShortOneIsDashed()
        {
            (Fdp.Toolkit.Tkb.Domain.StanceId Stance, byte Crawl) Go(float healthFraction, float metres, bool firedOn)
            {
                var w = new World();
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationIntent());
                w.Repo.AddComponent(w.Unit, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian, MaxSpeedFwd = 6f });
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Combat.Components.Health { Current = healthFraction * 100f, Max = 100f });
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.75f, IncapacitatedBelow = 0.25f, WoundedSpeedFactor = 0.6f });
                var senses = new RecentSenses();
                if (firedOn) senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, w.Repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime);
                w.Repo.AddComponent(w.Unit, senses);
                Assert.True(LocomotionMoveTo.Issue(w.Repo, w.Unit, new Vector3(metres, 0f, 0f), 4f, 1f, MoveGait.Crouched, source: Fdp.Toolkit.Behavior.Diagnostics.MoveSource.CoverSearch));
                return (Stance(w), Reflex(w).CoverCrawl);
            }

            Assert.Equal((Fdp.Toolkit.Tkb.Domain.StanceId.Prone, (byte)1), Go(0.5f, 10f, firedOn: true));
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, (byte)0), Go(1f, 4f, firedOn: true));
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, (byte)0), Go(0.5f, 10f, firedOn: false));

            // on a moving deck the walk is no rush (his face to the enemy: the strafing pace) — 10 m is crawled even by a healthy man, 4 m is not
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Deck(10f));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Deck(4f));

            Fdp.Toolkit.Tkb.Domain.StanceId Deck(float metres)
            {
                var w = new World();
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
                w.Repo.AddComponent(w.Unit, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian, MaxSpeedFwd = 6f });
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(700), Local = Vector3.Zero });
                var senses = new RecentSenses();
                senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, w.Repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime);
                w.Repo.AddComponent(w.Unit, senses);
                LocomotionMoveTo.WalkAboard(w.Repo, w.Unit, 700, new Vector3(metres, 0f, 0f), 4f, 1f, toCover: true);
                return Stance(w);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8326</c> — suppressors of one squad take firing positions APART: the first man's pick is the best-ranked point and he CLAIMS it
        /// (<c>CoverClaim</c>, PeekAndFire's mechanism); the second man, whose search ranks that SAME point first, skips it (within
        /// <see cref="DefencePlan.DispersalMetres"/> of a squad-mate's live claim) and takes the next point 6 m away. 📐 live village-street-fight:
        /// three riflemen of Blue Squad 2 each picked a firing position within 1–2 m of each other (≈ 394, 275), lay bunched under fire, all hit.
        /// The second man runs in his own world carrying the first man's claim (one entity per world here — the claim is the whole interface).
        /// 🔴 Red-proof: the Disperse skip never firing ⇒ the second man's goal is the shared point ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE8326_TwoSuppressors_TakeFiringPositionsApart_TheSecondSkipsTheFirstsClaim()
        {
            var shared = new Vector3(10f, 10f, 0f);
            var other = new Vector3(10f, 16f, 0f);
            Vector3 Goal(World w, out bool claimed, Fdp.Toolkit.Combat.Components.CoverClaim? friend)
            {
                w.Arm();
                w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
                SeesNothing(w);
                w.Contact(armed: true);
                w.Repo.GetComponentRW<TargetMemory>(w.Unit).PositionsX[w.Repo.GetComponentRO<TargetMemory>(w.Unit).Count - 1] = 30f;   // ⭐ CE-2588 — 30 m off: an unseen man at his feet is not one Suppress fires at
                w.Order("CombatPosture", Objective);
                Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
                if (!w.Repo.HasComponent<SimTransform>(w.Unit)) w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                if (friend is { } fc)
                {
                    var mate = w.Repo.CreateEntity();
                    w.Repo.AddComponent(mate, fc);
                }
                for (int i = 0; i < 10; i++)
                {
                    if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.Suppress;
                    w.Tick();
                }
                var sensor = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.SuppressFromSite);
                Assert.False(sensor.IsNull, "the firing-position search on the spot is up");
                for (int i = 0; i < 3; i++)
                {
                    if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.Suppress;
                    w.AnswerPoints(sensor, 5, (shared.X, shared.Y), (other.X, other.Y));
                    w.Tick();
                }
                Assert.Equal(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
                claimed = w.Repo.HasComponent<Fdp.Toolkit.Combat.Components.CoverClaim>(w.Unit)
                          && w.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.CoverClaim>(w.Unit).Until > (SimInstant)w.Repo.SimulationTime;
                return w.Destination();
            }

            var first = new World();
            Assert.Equal(shared, Goal(first, out bool firstClaimed, null));
            Assert.True(firstClaimed, "the first man holds a live claim on his firing position");
            var claim = first.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.CoverClaim>(first.Unit);
            Assert.Equal(shared, claim.Hide);

            var second = new World();
            Assert.Equal(other, Goal(second, out _, claim));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8311</c> (D-15) — a suppressor takes the LOWEST stance whose round reaches the hidden enemy's last-known spot: a wall 2 m in
        /// front of him, 20 m from the spot — none ⇒ prone; knee-high (0.6 m) ⇒ crouched over it; chest-high (1.2 m, a car) ⇒ standing over it;
        /// 3 m ⇒ nothing clears ⇒ prone (his rounds cannot reach it, so he does not stand in it). 📐 live bt-window-duel: crouched behind Van 1
        /// he fired into the van. 🔴 Red-proofs: always crouched ⇒ the 0 / 1.2 / 3 rows red; the spot + 0.5 m always ⇒ the seen row red.
        /// </summary>
        [Theory]
        [InlineData(0f, Fdp.Toolkit.Tkb.Domain.StanceId.Prone)]
        [InlineData(0.6f, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched)]
        [InlineData(1.2f, Fdp.Toolkit.Tkb.Domain.StanceId.Standing)]
        [InlineData(3f, Fdp.Toolkit.Tkb.Domain.StanceId.Prone)]
        // ⭐ the round's own aim: an enemy SEEN standing is aimed at his chest (AimPoint.ForBodyAt, CE-2326), not 0.5 m over his feet —
        //   📐 live ia-house-hunt: a defender seen at an upstairs window was "below the sill" for the spot + 0.5 m, so no stance cleared
        [InlineData(1.08f, Fdp.Toolkit.Tkb.Domain.StanceId.Standing)]
        [InlineData(1.08f, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, true)]
        public unsafe void CE8311_ASuppressor_TakesTheLowestStanceThatClearsTheLineToTheSpot(float wall, Fdp.Toolkit.Tkb.Domain.StanceId expected, bool seenStanding = false)
        {
            var w = new World();
            string feature = wall <= 0f ? "" : $$"""
                { "type": "Feature", "properties": { "kind": "wall", "height": {{wall.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "material": "concrete", "thickness": 0.3 },
                  "geometry": { "type": "LineString", "coordinates": [[82, 95], [82, 105]] } }
                """;
            w.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse($$"""
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [ {{feature}} ] }
                """, "stance-range"));
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(80f, 100f, 0f), Rotation = Quaternion.Identity });
            var enemy = w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 100f; mem.PositionsY[0] = 100f; mem.PositionsZ[0] = 0f;
            if (seenStanding) mem.SeenStance[0] = (byte)(Fdp.Toolkit.Tkb.Domain.StanceId.Standing + 1);
            Willing(w, 0.8f);   // ⭐ CE-2494 — D-15 is the rule for a man WILLING to be exposed; the ordinary soldier in the open goes prone (CE2494 below)
            Assert.Equal(expected, PostureNodes.SuppressStance(w.Repo, w.Unit, enemy));
        }

        private static void Willing(World w, float riskAcceptance)
        {
            if (!w.Repo.IsComponentTypeRegistered<CombatTemperament>()) w.Repo.RegisterComponent<CombatTemperament>();
            w.Repo.AddComponent(w.Unit, new CombatTemperament { RiskAcceptance = riskAcceptance, Set = CombatTemperament.RiskAcceptanceSet });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2494</c> (R-2147 ③; user `2026-12-11`: "treat people as precious resource") — the same 0.6 m wall 2 m ahead (not cover at
        /// hand): the ORDINARY soldier (RiskAcceptance 0.5) suppresses PRONE although only a crouch clears it — in the open he is down; a brave man
        /// (0.8) keeps D-15's crouch; with no threat known he is not made to lie down at all (<c>MustGoDown</c> false). 📐 of-platoon-attack: a man
        /// fought crouched in the open 10 s in Red's sight. 🔴 Red-proof: MustGoDown always false ⇒ the ordinary man crouches.
        /// </summary>
        [Fact]
        public unsafe void CE2494_InTheOpen_TheOrdinarySoldierSuppressesProne_ABraveOneMayCrouch()
        {
            World Range(out Entity enemy, float wallX = 82f, float wallHeight = 0.6f)
            {
                var w = new World();
                string x = wallX.ToString(System.Globalization.CultureInfo.InvariantCulture), h = wallHeight.ToString(System.Globalization.CultureInfo.InvariantCulture);
                w.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse($$"""
                    { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [
                      { "type": "Feature", "properties": { "kind": "wall", "height": {{h}}, "material": "concrete", "thickness": 0.3 },
                        "geometry": { "type": "LineString", "coordinates": [[{{x}}, 95], [{{x}}, 105]] } } ] }
                    """, "stance-range"));
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(80f, 100f, 0f), Rotation = Quaternion.Identity });
                enemy = w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = 100f; mem.PositionsY[0] = 100f; mem.PositionsZ[0] = 0f;
                return w;
            }
            // a 0.6 m wall 13 m out, nearer the enemy than him (the ENEMY's cover, OwnCoverShare) blocks the prone line: in the open the ordinary man is prone,
            // a brave one takes D-15's higher stance
            var ordinary = Range(out var e1, 93f, 0.6f);
            Assert.True(PostureNodes.MustGoDown(ordinary.Repo, ordinary.Unit));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, PostureNodes.SuppressStance(ordinary.Repo, ordinary.Unit, e1));
            var brave = Range(out var e2, 93f, 0.6f);
            Willing(brave, 0.8f);
            Assert.False(PostureNodes.MustGoDown(brave.Repo, brave.Unit));
            Assert.NotEqual(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, PostureNodes.SuppressStance(brave.Repo, brave.Unit, e2));
            // ⭐ HIS OWN cover (the 0.6 m wall 2 m in front of him, in the half of the line nearer him): not the open — the ordinary man fires over it, crouched
            //   (📐 pc-defend-house: Red's suppressors behind their own garden walls went prone into them)
            var behindWall = Range(out var e4);
            Assert.True(PostureNodes.MustGoDown(behindWall.Repo, behindWall.Unit));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, PostureNodes.SuppressStance(behindWall.Repo, behindWall.Unit, e4));
            var calm = new World();
            calm.Repo.AddComponent(calm.Unit, new SimTransform { Position = new Vector3(80f, 100f, 0f), Rotation = Quaternion.Identity });
            Assert.False(PostureNodes.MustGoDown(calm.Repo, calm.Unit));   // nobody known, nobody shooting: no reason to lie down

            // ⭐ AQ115 (R-2154) — an ORDERED assault lets an obedient man (Obedience 0.8, the default) fire from the stance that reaches
            var ordered = Range(out var e3, 93f, 0.6f);
            Assert.False(PostureNodes.MustGoDown(ordered.Repo, ordered.Unit, assault: true));
            Assert.NotEqual(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, PostureNodes.SuppressStance(ordered.Repo, ordered.Unit, e3, assault: true));
            //   ⛔ not a reluctant one (Obedience 0.3)
            var reluctant = Range(out _);
            reluctant.Repo.AddComponent(reluctant.Unit, new CombatTemperament { Obedience = 0.3f, Set = CombatTemperament.ObedienceSet });
            Assert.True(PostureNodes.MustGoDown(reluctant.Repo, reluctant.Unit, assault: true));
            //   ⛔ not a wounded one (the shared Injury.StateOf)
            var hurt = Range(out _);
            hurt.Repo.AddComponent(hurt.Unit, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            hurt.Repo.AddComponent(hurt.Unit, new Fdp.Toolkit.Combat.Components.Health { Current = 50f, Max = 100f });
            Assert.True(PostureNodes.MustGoDown(hurt.Repo, hurt.Unit, assault: true));
            //   ⛔ not an assault his own SOP started (AQ89 D: only an order from above counts)
            var sop = Range(out _);
            sop.Repo.GetComponentRW<BehaviorState>(sop.Unit).Origin = BehaviorOrigin.Sop;
            Assert.True(PostureNodes.MustGoDown(sop.Repo, sop.Unit, assault: true));

            // ⭐ R-2148 ④ — the posture's Hold (HoldWatch, no frame post): the ordinary man in the open lies down
            var holding = Range(out _);
            holding.Repo.AddComponent(holding.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            var hp = default(PeekAndFireParams); var hws = default(FrameWatchState);
            PostureNodes.HoldWatch(ref hp, ref hws, holding.Unit, holding.Repo);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone,
                holding.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(holding.Unit).TargetStance);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> (R-2148 ④) — a man who ARRIVED where he is to stay (a squad's "hold here", <c>Stay</c>) is HOLDING there: threatened in
        /// the open he lies down, as the posture's Hold does; with no threat he is not made to. 📐 front-trench-occupy: both Grenadiers reached their
        /// spot before the first round and stood crouched in the open for a minute. 🔴 Red-proof: the arrived branch without the rule ⇒ no prone.
        /// </summary>
        [Fact]
        public unsafe void CE13015_AManArrivedWhereHeStays_ThreatenedInTheOpen_LiesDown()
        {
            Fdp.Toolkit.Tkb.Domain.StanceId Arrive(World w)
            {
                w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
                var p = new AdvanceParams { Objective = new Vector3(80f, 100f, 0f), Speed = 2f, ArrivalRadius = 1f, Stay = 1, Here = 1 };
                var ws = new AdvanceState();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // there
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                return w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Unit).TargetStance;
            }
            var threatened = new World();
            threatened.Repo.AddComponent(threatened.Unit, new SimTransform { Position = new Vector3(80f, 100f, 0f), Rotation = Quaternion.Identity });
            threatened.Contact(armed: true);
            ref var mem = ref threatened.Repo.GetComponentRW<TargetMemory>(threatened.Unit);
            mem.PositionsX[0] = 100f; mem.PositionsY[0] = 100f; mem.PositionsZ[0] = 0f;
            Assert.True(PostureNodes.MustGoDown(threatened.Repo, threatened.Unit));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Arrive(threatened));

            var calm = new World();
            calm.Repo.AddComponent(calm.Unit, new SimTransform { Position = new Vector3(80f, 100f, 0f), Rotation = Quaternion.Identity });
            Assert.NotEqual(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Arrive(calm));   // no threat: not made to lie down
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8315</c> — a BLIND round at an unseen man UPSTAIRS goes through the window, not into the wall under it: bt-range House A, the
        /// ia-house-hunt attacker's firing spot (104, 77.5) prone and the defender's remembered spot (107.1, 100.9, z 3). The spot + 0.5 m is
        /// behind the wall; <c>AimPoint.BlindAt</c> answers a point in an opening of House A on that storey that his eye reaches.
        /// 🔴 Red-proof: BlindAt returning the spot + height ⇒ blocked ⇒ red.
        /// </summary>
        [Fact]
        public void CE8315_ABlindRoundAtAnUnseenManUpstairs_GoesThroughTheWindow()
        {
            var w = new World();
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            w.Repo.SetSingletonManaged(terrain);
            var query = Fdp.Toolkit.World.WorldQuery.Of(w.Repo)!;
            Assert.NotNull(query);
            var feet = new Vector3(107.1f, 100.9f, 3f);
            foreach (float eyeZ in new[] { 0.35f, 1.1f })
            {
                var eye = new Vector3(104f, 77.5f, eyeZ);
                Assert.True(query.SightBlocked(eye, feet + new Vector3(0, 0, Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.BlindAimHeightMetres)), "the plain blind aim is in the wall");
                var aim = Fdp.Toolkit.Combat.AimPoint.BlindAt(w.Repo, query, eye, feet, Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.BlindAimHeightMetres);
                Assert.NotEqual(feet + new Vector3(0, 0, Fdp.Toolkit.Combat.Executors.AimAndFireExecutor.BlindAimHeightMetres), aim);
                bool inAnOpening = false;
                foreach (var panel in terrain.Panels)
                {
                    if (panel.Building < 0 || terrain.Buildings[panel.Building].Label != "House A") continue;
                    var dir = Vector2.Normalize(panel.B - panel.A);
                    foreach (var op in panel.Openings)
                    {
                        var c = panel.A + dir * (op.At + op.Width * 0.5f);
                        if (Vector2.Distance(c, new Vector2(aim.X, aim.Y)) < 0.01f && aim.Z > op.SillZ && aim.Z < op.HeadZ && op.SillZ >= 2.5f) inAnOpening = true;
                    }
                }
                Assert.True(inAnOpening, $"eye {eyeZ}: {aim} is not inside an upstairs opening of House A");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8317</c> (user-approved 2026-11-24) — the fire step shoots only what the man's weapons can HURT: a rifleman (5 mm penetration)
        /// remembering only a tank (600 mm all round) holds fire; remembering the tank AND a soldier, his round goes at the soldier. 📐 live
        /// village-street-fight: 517 rifle rounds at the M1, 158 at the T-72. 🔴 Red-proof: the CanHurt check dropped ⇒ he fires at the tank ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE8317_ARifleman_NeverFiresAtATank_HeShootsTheSoldierInstead()
        {
            var w = new World();
            w.Arm();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var rifleman = new Fdp.Interfaces.TkbTemplate("Rifleman", 78);
            rifleman.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Range = 500f, Penetration = 5f, DamagePerHit = 10f } } });
            db.Register(rifleman);
            var tankType = new Fdp.Interfaces.TkbTemplate("Tank", 79);
            tankType.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { MaxHealth = 2500, ArmorFront = 600, ArmorSide = 600, ArmorRear = 600, ArmorTop = 600 });
            db.Register(tankType);
            w.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)78 });
            var tank = w.Contact(armed: true);
            if (!w.Repo.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) w.Repo.RegisterComponent<CarKinem.Core.VehicleParams>();
            w.Repo.AddComponent(tank, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.Tank });
            w.Repo.AddComponent(tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)79 });

            var ws = new EngageState();
            Assert.True(PostureNodes.Fire(w.Repo, w.Unit, ref ws, 1f));
            Assert.NotEqual(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);   // only a tank: hold
            var atTank = new ThreatAim(tank, 0, default);
            Assert.True(PeekAndFireNodes.LockTarget(w.Repo, w.Unit, in atTank).IsNull);   // ⭐ the peek-and-fire lock too: no target at all

            var soldier = w.Contact(armed: true);
            Assert.True(PostureNodes.Fire(w.Repo, w.Unit, ref ws, 1f));
            Assert.Equal(soldier, PeekAndFireNodes.LockTarget(w.Repo, w.Unit, in atTank));   // he hides from the tank, he locks on the soldier
            ref readonly var ch = ref w.Repo.GetComponentRO<WeaponChannel>(w.Unit);
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, ch.ActiveAction);
            Assert.Equal(soldier, System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Combat.Executors.AimAndFireParams>(ref w.Repo.GetComponentRW<WeaponChannel>(w.Unit).Params[0]).Target);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8313</c> — a POSTED man (his squad's post: <c>Peek.AnchorRadius</c> &gt; 0) suppressing a hidden enemy fires blind FROM his post,
        /// in the stance he holds: never prone (behind a sill he cannot fire), never off to other cover, even with a cover point in reach.
        /// 📐 live bt-window-duel: D-15 laid the window rifleman prone at his window — 0 rounds in 60 s. 🔴 Red-proof: drop the posted branch ⇒
        /// prone ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE8313_APostedMan_SuppressesFromHisPost_NeitherProneNorMoved()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            SeesNothing(w);
            w.Contact(armed: true);
            w.Repo.GetComponentRW<TargetMemory>(w.Unit).PositionsX[w.Repo.GetComponentRO<TargetMemory>(w.Unit).Count - 1] = 30f;   // ⭐ CE-2588 — 30 m off: an unseen man at his feet is not one Suppress fires at
            w.Order("CombatPosture", Objective);
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            if (!w.Repo.HasComponent<SimTransform>(w.Unit)) w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var at = w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
            for (int i = 0; i < 12; i++)
            {
                if (w.TaskName == "CombatPosture")
                {
                    var b = Block(w, hash);
                    b->Peek.Anchor = at; b->Peek.AnchorRadius = 3f;   // on his post
                    b->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.Suppress;
                }
                var cover = EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite);
                if (!cover.IsNull) w.AnswerScored(cover, 5, 3f, 3f, 0.8f);   // cover in reach — not for him
                w.Tick();
            }
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.Equal(1, BlindFireAsked(w));
            Assert.NotEqual(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            Assert.NotEqual(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
        }

        /// <summary>
        /// ⭐⭐ AQ89 B/C/D — a grenadier at a hidden enemy CLOSES TO THROW under his own blind fire only when WILLING: brave on his own
        /// (risk 0.8), or ordered to assault (an ordinary soldier's obedience 0.8). An ordinary grenadier left to himself (0.5), or a
        /// disobedient one ordered to assault (0.3), suppresses where he is.
        /// </summary>
        [Theory]
        [InlineData(0.8f, null, false, true)]
        [InlineData(null, null, false, false)]
        [InlineData(null, null, true, true)]
        [InlineData(null, 0.3f, true, false)]
        public void AQ89_C_AGrenadierClosesToThrow_OnlyWhenWilling(float? risk, float? obey, bool assault, bool closes)
        {
            var w = new World();
            w.Arm();
            w.ArmGrenades();
            Temperament(w, risk, obey);
            SeesNothing(w);
            var enemy = w.Contact(armed: true);
            w.Order("CombatPosture", assault ? Objective[..^1] + ",\"assault\":true}" : Objective);
            for (int i = 0; i < 6; i++) w.Tick();
            Assert.Equal((byte)Fdp.Toolkit.Utility.Posture.Suppress, w.Winner("CombatPosture"));
            var close = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.CloseToThrowSite);
            Assert.True(closes == !close.IsNull,
                $"throwable={Fdp.Toolkit.Combat.HiddenTargetThrow.ThrowableMount(w.Repo, w.Unit, out _, out _, out _, out _)} " +
                $"lastKnown={Fdp.Toolkit.Combat.HiddenTargetThrow.LastKnown(w.Repo, w.Unit, enemy, out _)} " +
                $"seen={Fdp.Toolkit.Perception.SightNow.Sees(w.Repo, w.Unit, enemy)} " +
                $"willing={TemperamentOf.Willing(w.Repo, w.Unit, assault)} origin={w.Repo.GetComponentRO<BehaviorState>(w.Unit).Origin}");
            Assert.Equal(1, BlindFireAsked(w));   // closing or holding, he fires blind at the spot
            if (!closes) return;
            w.Answer(close, 6, 10f, 12f);
            w.Tick();
            Assert.Equal(new Vector3(10f, 12f, 0f), w.Destination());
        }

        /// <summary>⭐ ⑤ — with the target IN SIGHT a scored flank does not matter: Direct, the old advance.</summary>
        [Fact]
        public void CE3084_InSight_TheAdvanceGoesStraightOn()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: false);
            w.See(enemy);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f);
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FiringScoreSite), 5, 20f, 10f);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal((byte)Fdp.Toolkit.Utility.Approach.Direct, w.ApproachWinner());
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FlankSite).IsNull, "no manoeuvre runs");
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
        }

        /// <summary>⭐ ⑥ — the OUTER posture still decides: hurt and outnumbered while flanking ⇒ TakeCover, and the flank manoeuvre
        /// goes with the branch (its deactivator drops its sensor). The approach's SCORING sensors stay — they live in the outer
        /// parallel (§3.3e F3).</summary>
        [Fact]
        public void CE3084_WhileFlanking_TheOuterPostureStillSwitchesToTakeCover()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.FlankScoreSite), 5, 60f, 80f);
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FlankSite).IsNull, "flanking");

            w.SetHealth(0.3f);
            w.Remember(Entity.Null);
            w.Contact(armed: true);
            w.Contact(armed: true);                                    // hurt and outnumbered
            w.Tick();
            w.Tick();
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite), 6, 30f, 40f);
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.False(EqsChildSensor.Find(w.Repo, w.Unit, PeekAndFireNodes.CoverSite).IsNull, "TakeCover runs");   // ⭐ CE-3158 G-6 — PeekAndFire's sensor
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FlankSite).IsNull, "the flank manoeuvre (and its sensor) went with the branch");
            Assert.NotEqual(new Vector3(60f, 80f, 0f), w.Destination());
        }

        /// <summary>⭐ CE-2117 — the shipped CombatPosture BTree: when TakeCover takes over from the advance, the advance's
        /// deactivator runs and its fire stops. ✅ Red before the kernel fix (measured: fire still on, the move still at the
        /// objective, while TakeCover had already won).</summary>
        [Fact]
        public void CE2117_ThePostureBTree_SwitchingToTakeCover_StopsTheAdvancesFire()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            w.SetHealth(0.3f);
            w.Remember(Entity.Null);
            w.Contact(armed: true);
            w.Contact(armed: true);                                    // hurt and outnumbered
            w.Tick();
            w.Tick();
            w.Answer(EqsChildSensor.Find(w.Repo, w.Unit, PostureNodes.CoverSite), 6, 30f, 40f);
            Decide(w);   // ⭐ CE-4395 (R-3085) — the decision re-scores within 0.2 s, not the next tick
            Assert.Equal((byte)Fdp.Toolkit.Utility.Posture.TakeCover, w.Winner("CombatPosture"));
            Assert.NotEqual(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
        }

        // ⛔ CE-3082 (G4, the HSM host) and CE-3083 (G5, the blueprint host) rails RETIRED with those hosts — CE-3160 (R-266, R-258):
        //   the library's CombatPosture is ONE C#-built tree (docs/DESIGN_Decision_Layer.md §3.3h); nothing is left to compare.

        [Fact]
        public void CE2092_BothTrees_AreCompiledAndRegistered()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId("TakeCover", out _), "TakeCover must be registered so an order, an SOP reaction or a mission task can name it");
            Assert.True(w.Registry.TryGetId("FallBack", out _), "FallBack must be registered");
        }

        [Fact]
        public void CE2108_FlankAndFiringPosition_AreCompiledAndRegistered()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId("Flank", out _), "Flank must be registered so an order, an SOP row or a mission task can name it");
            Assert.True(w.Registry.TryGetId("FiringPosition", out _), "FiringPosition must be registered");
        }

        /// <summary>
        /// ⭐ <c>CE-2108</c> — the FiringPosition TREE through the real ingress and brain: it moves to the answer FIRING on the way
        /// (the tree's default <c>FireWhileMoving = 1</c>), and on arrival its sensor goes and the tree's <c>Engage</c> keeps the
        /// weapon on the threat. 📄 <c>docs/DESIGN_Eqs_Consuming_Behaviours.md</c> §9.
        /// </summary>
        [Fact]
        public void CE2108_FiringPosition_Ordered_MovesFiring_ThenEngagesOnArrival()
        {
            var w = new World();
            w.Arm();
            var enemy = w.Contact(armed: true);
            w.Order("FiringPosition");
            w.Tick();
            w.Tick();
            Assert.Equal("FiringPosition", w.TaskName);
            var sensor = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FiringPositionSite);
            Assert.False(sensor.IsNull);
            Assert.Equal(enemy, w.Repo.GetComponentRO<EqsSensor>(sensor).ContextSlot1);

            w.Answer(sensor, 5, 30f, 40f);
            w.Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(30f, 40f, 0f), w.Destination());
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // arrived
            w.Tick();
            w.Tick();
            Assert.Equal("FiringPosition", w.TaskName);   // Engage keeps the run going
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.FiringPositionSite).IsNull, "the sensor goes on arrival");
            Assert.Equal(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
        }

        // ── ⭐ CE-3079 H2 — the Sentry tree (docs/DESIGN_Utility_AI_Demo_Scenarios.md §10.5) ──────────────────────────────────

        /// <summary>Puts the unit at <paramref name="x"/>,0 and remembers one ARMED contact at (<paramref name="cx"/>, 0).</summary>
        private static unsafe Entity SentryAt(World w, float x, float cx)
        {
            if (!w.Repo.HasComponent<Fdp.Core.SimTransform>(w.Unit)) w.Repo.AddComponent(w.Unit, new Fdp.Core.SimTransform());
            w.Repo.GetComponentRW<Fdp.Core.SimTransform>(w.Unit).Position = new Vector3(x, 0f, 0f);
            var enemy = w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[mem.Count - 1] = cx;
            return enemy;
        }

        /// <summary>
        /// 🔴 <c>CE-3079</c> H2 — the Sentry run ENDS (Success) only after a dangerous contact is within its radius (90 m) AND
        /// the 15 s wait has run; a contact farther away keeps it watching. It never writes the weapon channel (no fire node).
        /// </summary>
        [Fact]
        public void CE3079_Sentry_EndsOnlyAfterAContactIsNear_AndTheWaitElapses_AndNeverFires()
        {
            var w = new World();
            w.Arm();
            Assert.True(w.Registry.TryGetId("Sentry", out _), "Sentry must be registered so a mission task can name it");
            SentryAt(w, 0f, 150f);                                    // an armed contact 150 m away: outside 90 m
            w.Order("Sentry");
            for (int i = 0; i < 1200; i++) { w.Tick(); Assert.False(w.Finished(out _), $"must keep watching while the contact is far (tick {i})"); }
            Assert.Equal("Sentry", w.TaskName);

            unsafe { w.Repo.GetComponentRW<TargetMemory>(w.Unit).PositionsX[0] = 60f; }   // it comes within 90 m
            int ticks = 0;
            bool done = false; Fbt.NodeStatus result = default;
            while (!done && ticks < 2000) { w.Tick(); ticks++; done = w.Finished(out result); }
            Assert.True(done, "the run must end once the contact is near and the wait has run");
            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.True(ticks * 0.016 >= 14.9, $"it must wait the 15 s first; ended after {ticks * 0.016:F1} s");
            Assert.NotEqual(Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActiveAction);
            Assert.Equal(0u, w.Repo.GetComponentRO<WeaponChannel>(w.Unit).ActionInstanceId);   // never written
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2133</c> (B1, <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §1 P2) — the Sentry's one Input IS its params
        /// DTO, so its JSON is <c>ThreatCountParams</c>' fields FLAT (the shape <c>ua-danger-crossing</c> now saves), overlaid
        /// onto the baked default: a sent key wins, an absent one keeps its default. The published contract is that DTO.
        /// ⛔ The old wrapped form <c>{"sentry":{…}}</c> is an unknown key now — ignored, so the defaults stand.
        /// </summary>
        [Fact]
        public unsafe void CE2133_TheSentryReadsFlatParams_OverItsBakedDefaults()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId("Sentry", out int id));
            Assert.True(w.Registry.TryGetDefinition(id, out var def));
            Assert.Equal(typeof(ThreatCountParams), def!.JsonParamsDtoType);

            ThreatCountParams Parse(string json)
            {
                var block = new byte[RootParamsAccess.RootParamsBytes(def)];
                fixed (byte* p = block) def.ParseParams!(json, p, block.Length, w.Repo, w.Unit);
                return System.Runtime.CompilerServices.Unsafe.ReadUnaligned<ThreatCountParams>(ref block[0]);
            }

            var flat = Parse("{\"WithinMetres\":145,\"count\":3}");
            Assert.Equal(145f, flat.WithinMetres);   // sent
            Assert.Equal(3, flat.Count);             // sent, case-insensitive like every params parse
            Assert.Equal(0.5f, flat.MinDanger);      // absent: the baked default (DefaultValueJson) stands

            var wrapped = Parse("{\"sentry\":{\"WithinMetres\":145}}");
            Assert.Equal(90f, wrapped.WithinMetres); // the retired wrapper is an unknown key
        }

        /// <summary>
        /// ⭐ <c>CE-3079</c> H2 — the point of the Sentry: a two-task mission ([Sentry, BehaviorFinished] → [next, BehaviorFinished])
        /// hands over to task 2 when the Sentry ends itself — the scenario's "sequencing of actions" (§10.5).
        /// </summary>
        [Fact]
        public void CE3079_ATwoTaskMission_AdvancesFromSentry_WhenItEndsItself()
        {
            var w = new World();
            Assert.True(w.Registry.TryGetId("Sentry", out int sentry));
            Assert.True(w.Registry.TryGetId("FallBack", out int next));
            var queue = new MissionPlanQueue { TaskCount = 2 };
            queue.Tasks[0] = new MissionTaskSlot { BehaviorId = sentry, Trigger = MissionTrigger.BehaviorFinished };
            queue.Tasks[1] = new MissionTaskSlot { BehaviorId = next,   Trigger = MissionTrigger.BehaviorFinished };
            w.Repo.AddComponent(w.Unit, queue);
            var director = new MissionDirectorSystem();
            SentryAt(w, 0f, 30f);                                     // a contact already near
            w.Order("Sentry");

            int ticks = 0;
            while (w.Repo.GetComponentRO<MissionPlanQueue>(w.Unit).CurrentTask == 0 && ticks < 2000)
            {
                w.Tick();
                director.Execute(w.Repo, 0.016f);
                ticks++;
            }
            Assert.Equal(1, w.Repo.GetComponentRO<MissionPlanQueue>(w.Unit).CurrentTask);
            Assert.True(ticks * 0.016 >= 14.9, $"task 2 only after the Sentry's wait; advanced after {ticks * 0.016:F1} s");
        }

        // ── ⭐ CE-3079 H5 — the DangerCrossing tree (docs/DESIGN_Utility_AI_Demo_Scenarios.md §10.4) ───────────────────────────────

        /// <summary>⭐ <c>CE-2132</c> — the resolver writes only what the contract names: the objective into the sensor's route and
        /// the walk, the speeds, <c>CrossWithin</c>; the asset's baked tuning (here <c>holdAhead.WithinMetres = 60</c>) stays.
        /// 🔴 Red-proof: drop the walk line → the walk goes to (0, 0).</summary>
        [Fact]
        public void CE2132_TheDangerCrossingResolver_WritesTheContract_AndKeepsTheBakedTuning()
        {
            var block = new Hrot.AI.Behaviors.Brains.DangerCrossingConfig();
            block.holdAhead.WithinMetres = 60f;   // as the asset's ParamsDefaultJson bakes it
            var authored = new Hrot.AI.Behaviors.Brains.DangerCrossingParams { Objective = new System.Numerics.Vector3(300, 250, 0), RushSpeed = 5f };
            Hrot.AI.Behaviors.Brains.DangerAreaNodes.ResolveDangerCrossing(authored, ref block, null!, default);

            Assert.Equal(new System.Numerics.Vector3(300, 250, 0), block.sensor.RouteTo);
            Assert.Equal(300f, block.walk.X);
            Assert.Equal(250f, block.walk.Y);
            Assert.Equal(1.5f, block.walk.Speed);      // the contract's default WalkSpeed
            Assert.Equal(1.5f, block.hold.Speed);
            Assert.Equal(5f, block.cross.Speed);
            Assert.Equal(15f, block.crossAhead.WithinMetres);
            Assert.Equal(60f, block.holdAhead.WithinMetres);
        }

        private const string Crossing = "{\"Objective\":[300,300,0]}";   // ⭐ CE-2132 — the flat contract (DangerCrossingParams), its twin's

        private static Fdp.Toolkit.Squad.DangerArea.DangerAreaDescriptor Area(uint id, float threat, float along,
            Fdp.Toolkit.Squad.DangerArea.DangerAreaKind kind = Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.StreetCrossing)
            => new()
            {
                FeatureId = id, ThreatRating = threat, Kind = kind, DistanceAlongRoute = along,
                NearSideHandle = new Vector3(100f + id, 100f, 0f), FarSideHandle = new Vector3(120f + id, 100f, 0f),
            };

        private static void DangerAnswer(World w, Entity sensor, uint tick, params Fdp.Toolkit.Squad.DangerArea.DangerAreaDescriptor[] areas)
        {
            var buf = new Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer { Count = areas.Length, LastUpdateTick = tick };
            for (int i = 0; i < areas.Length; i++) buf.GetSpanRW()[i] = areas[i];
            w.Repo.SetComponent(sensor, buf);
        }

        /// <summary>One frame, with the MoveTo executor's half emulated: a NEW action instance enters Running (its <c>OnEnter</c>).</summary>
        /// <summary>⭐ CE-4395 (R-3085, Cost & Cadence §11g-2) — the combat decisions re-score every 0.2 s of sim time on the man's phase (or at
        /// once when his senses change): tick one period, so a new EQS answer has been scored.</summary>
        private static void Decide(World w) { for (int i = 0; i < 14; i++) w.Tick(); }

        private static void Step(World w)
        {
            uint before = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            w.Tick();
            ref var ch = ref w.Repo.GetComponentRW<LocomotionChannel>(w.Unit);
            if (ch.ActionInstanceId != before && ch.ActiveAction == NavigationConstants.ActionIdMoveTo) ch.Status = Fbt.NodeStatus.Running;
        }

        private static void Arrive(World w) => w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;

        private static unsafe float Speed(World w)
        {
            ref readonly var ch = ref w.Repo.GetComponentRO<LocomotionChannel>(w.Unit);
            fixed (byte* src = ch.Params) return ((MoveToParams*)src)->Speed;
        }

        /// <summary>
        /// 🔴 <c>CE-3079</c> H5 — the shipped <c>DangerCrossing</c> tree through the real ingress and brain, against a HAND-FILLED
        /// answer on the run's own sensor: it walks → rushes across a 0-threat crossing (and does not cross it again on the stale
        /// answer) → walks on → holds short of a 0.8 crossing (and keeps holding at 0.45: hysteresis) → resumes when the route is
        /// clear → arrives, and the run ends Success.
        /// </summary>
        [Fact]
        public void CE3079_DangerCrossing_Walks_RushesACrossing_HoldsShortOfAWatchedOne_ThenArrives()
        {
            var w = new World();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>()) w.Repo.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>()) w.Repo.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>();
            Assert.True(w.Registry.TryGetId("DangerCrossing", out _), "DangerCrossing must be registered so an order can name it");
            w.Order("DangerCrossing", Crossing);
            Step(w); Step(w); Step(w);
            Assert.Equal("DangerCrossing", w.TaskName);

            var sensor = Fdp.Toolkit.Perception.Sensors.UnitSensors.Of(w.Repo, w.Unit, SensorModality.DangerArea);
            Assert.False(sensor.IsNull, "the tree's first step makes the run's danger sensor");
            Assert.Equal(new Fdp.Core.WorldPoint(300f, 300f, 0f), w.Repo.GetComponentRO<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>(sensor).Settings.RoutePoint);
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());               // no answer yet: walks
            Assert.Equal(1.5f, Speed(w));

            DangerAnswer(w, sensor, 1, Area(1, 0f, 10f));                               // an unwatched crossing, 10 m ahead
            Step(w);
            Assert.Equal(new Vector3(101f, 100f, 0f), w.Destination());               // rush: to the near side…
            Assert.Equal(4.5f, Speed(w));
            Arrive(w); Step(w);
            Assert.Equal(new Vector3(121f, 100f, 0f), w.Destination());               // …and across
            Arrive(w); Step(w);
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());               // walks on
            Assert.Equal(1.5f, Speed(w));
            for (int i = 0; i < 10; i++) Step(w);                                      // the stale answer still lists it:
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());               // ⛔ not crossed back

            DangerAnswer(w, sensor, 2, Area(2, 0.8f, 50f));                             // a WATCHED crossing, 50 m ahead
            Step(w);
            Assert.Equal(new Vector3(102f, 100f, 0f), w.Destination());               // hold short: to its near side
            Arrive(w);
            for (int i = 0; i < 300; i++) { Step(w); Assert.False(w.Finished(out _)); }
            DangerAnswer(w, sensor, 3, Area(2, 0.45f, 2f));                             // 0.45: still ≥ 0.5 − 0.1
            for (int i = 0; i < 5; i++) Step(w);
            Assert.Equal(new Vector3(102f, 100f, 0f), w.Destination());               // still holding

            DangerAnswer(w, sensor, 4);                                                 // the route is clear
            Step(w);
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());               // resumes
            Arrive(w);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 5 && !done; i++) { Step(w); done = w.Finished(out result); }
            Assert.True(done, "arriving at the objective ends the run");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>
        /// 🔴 <c>CE-3079</c> H7 / <c>CE-3078</c> — the same behaviour as a BLUEPRINT built only from the per-kind sensor nodes
        /// (<c>DangerCrossingBp</c>: SpawnSensor(DangerArea) → When SensorResult(ThreatCrossed ≥ 0.5) → ReadSensorResult(0) near /
        /// far handles → MoveTo), through the real ingress and brain, against a hand-filled answer: walks → rushes across a
        /// 0-threat crossing to its far side → walks on → holds at a 0.8 crossing's near side → resumes when the route is clear →
        /// arrives, and the run ends Success.
        /// </summary>
        [Fact]
        public void CE3079_DangerCrossingBlueprint_Walks_RushesACrossing_HoldsShortOfAWatchedOne_ThenArrives()
        {
            var w = new World();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>()) w.Repo.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>()) w.Repo.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>();
            Assert.True(w.Registry.TryGetId("DangerCrossingBp", out _), "the blueprint must be registered so an order can name it");
            w.Order("DangerCrossingBp", "{\"Objective\":[300,300,0]}");
            Step(w); Step(w); Step(w);
            Assert.Equal("DangerCrossingBp", w.TaskName);

            var sensor = Fdp.Toolkit.Perception.Sensors.UnitSensors.Of(w.Repo, w.Unit, SensorModality.DangerArea);
            Assert.False(sensor.IsNull, "SpawnSensor(DangerArea) makes the run's sensor");
            var settings = w.Repo.GetComponentRO<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>(sensor).Settings;
            Assert.Equal(Fdp.Toolkit.Squad.DangerArea.DangerRouteSource.ToPoint, settings.RouteSource);   // never the unit's own move
            Assert.Equal(new Fdp.Core.WorldPoint(300f, 300f, 0f), settings.RoutePoint);
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());   // no answer: walks
            Assert.Equal(1.5f, Speed(w));

            DangerAnswer(w, sensor, 1, Area(1, 0f, 10f));                  // an unwatched crossing 10 m ahead
            Step(w);
            Assert.Equal(new Vector3(121f, 100f, 0f), w.Destination());   // rush: straight to the FAR side
            Assert.Equal(4.5f, Speed(w));
            Arrive(w);
            for (int i = 0; i < 5; i++) Step(w);                           // the stale answer still lists it: no move back
            Assert.Equal(new Vector3(121f, 100f, 0f), w.Destination());

            DangerAnswer(w, sensor, 2, Area(2, 0.8f, 50f));                 // refreshed: past it; a WATCHED crossing 50 m on
            Step(w); Step(w);
            Assert.Equal(new Vector3(102f, 100f, 0f), w.Destination());   // When ThreatCrossed → hold at its near side
            Assert.Equal(1.5f, Speed(w));
            Arrive(w);
            for (int i = 0; i < 300; i++) { Step(w); Assert.False(w.Finished(out _)); }
            Assert.Equal(new Vector3(102f, 100f, 0f), w.Destination());   // still holding

            DangerAnswer(w, sensor, 3);                                     // the route is clear (threat falls with it)
            Step(w); Step(w);
            Assert.Equal(new Vector3(300f, 300f, 0f), w.Destination());   // resumes the walk
            Arrive(w);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 5 && !done; i++) { Step(w); done = w.Finished(out result); }
            Assert.True(done, "arriving at the objective ends the run");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        [Fact]
        public void CE2092_TakeCover_Ordered_MovesToTheAnswer_AndEndsWhenNothingIsLeftToHideFrom()
        {
            var w = new World();
            var threat = w.Repo.CreateEntity();
            w.Remember(threat);
            w.Order("TakeCover");
            w.Tick();
            w.Tick();
            Assert.Equal("TakeCover", w.TaskName);

            var sensor = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.TakeCoverSite);
            Assert.False(sensor.IsNull);
            Assert.Equal(threat, w.Repo.GetComponentRO<EqsSensor>(sensor).ContextSlot1);

            w.Answer(sensor, 5, 30f, 40f);
            w.Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(30f, 40f, 0f), w.Destination());

            w.Remember(Entity.Null);   // forgotten
            w.Tick();
            w.Tick();
            Assert.NotEqual("TakeCover", w.TaskName);
            Assert.True(EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.TakeCoverSite).IsNull, "the run's sensor must go with it");
        }

        /// <summary>
        /// ⭐ <c>CE-3063</c> ③ — a unit that only HEARD a shot hides from where it came from (🔒 user: "hide from a point is OK"):
        /// the run's sensor names no entity and carries the heard contact's point; the answer moves it. A NEW heard estimate far
        /// away re-points the sensor; a refresh of the same contact a little off does not. 📄 DESIGN_Thermal_And_Acoustic_Sensing §8.
        /// </summary>
        [Fact]
        public void CE3063_TakeCover_FromAHeardShot_PointsTheSensorAtThePoint_AndMoves()
        {
            var w = new World();
            w.Hear(80f, 20f, 15f);
            w.Order("TakeCover");
            w.Tick();
            w.Tick();
            Assert.Equal("TakeCover", w.TaskName);

            var sensor = EqsChildSensor.Find(w.Repo, w.Unit, EqsTacticsNodes.TakeCoverSite);
            Assert.False(sensor.IsNull, "a heard contact is something to hide from — TakeCover must not end at once");
            var cfg = w.Repo.GetComponentRO<EqsSensor>(sensor);
            Assert.True(cfg.ContextSlot1.IsNull, "a heard contact is not an entity");
            Assert.Equal(EqsSensor.Point1Bit, cfg.ContextPointMask);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(80f, 20f, 0f), cfg.ContextPoint1);
            uint epoch = cfg.Epoch;

            w.Answer(sensor, 5, -30f, -40f);
            w.Tick();
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);
            Assert.Equal(new Vector3(-30f, -40f, 0f), w.Destination());

            w.Hear(81f, 20.5f, 15f);   // the same shot heard again: fused, it hardly moves ⇒ no re-point
            w.Tick();
            Assert.Equal(epoch, w.Repo.GetComponentRO<EqsSensor>(sensor).Epoch);
        }
    
        /// <summary>
        /// ⭐ <c>AQ88</c> B (R-265) — the ONE move sets the body it is made in: a soldier moves UPRIGHT when nothing threatens him,
        /// CROUCHED when he remembers a live contact, a heard one, or was hit within 10 s; a cautious move (Crouched) always crouches,
        /// a civilian's (Upright) never does, and Keep leaves the stance to the caller. A corpse in memory is no threat (CE-2120).
        /// 🔴 Red before: no move touched the stance — every soldier ran upright under fire.
        /// </summary>
        [Fact]
        public void AQ88_TheMove_CrouchesWhenThreatenedOrCautious_UprightOtherwise()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            Fdp.Toolkit.Tkb.Domain.StanceId Move(MoveGait gait)
            {
                Assert.True(LocomotionMoveTo.Issue(w.Repo, w.Unit, new System.Numerics.Vector3(10f, 0f, 0f), 3f, 1f, gait));
                return w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Unit).TargetStance;
            }
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Move(MoveGait.Tactical));    // nothing known
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Move(MoveGait.Crouched));    // cautious
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Move(MoveGait.Keep));        // left as it was

            var corpse = w.Contact(armed: true);
            w.Repo.AddComponent(corpse, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Move(MoveGait.Tactical));    // a dead contact

            w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(corpse).Current = 50f;
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Move(MoveGait.Tactical));    // a live contact
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Move(MoveGait.Upright));     // a civilian runs upright

            w.Remember(Entity.Null);
            w.Hear(30f, 0f, 10f);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Move(MoveGait.Tactical));    // a heard shot

            w.Remember(Entity.Null);
            var senses = new RecentSenses();
            senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.Hit, w.Repo.GetSingleton<GlobalTime>().TotalTime);
            w.Repo.AddComponent(w.Unit, senses);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Move(MoveGait.Tactical));    // hit, shooter unknown
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8328</c> — contact is a UNIT state: a man with an EMPTY memory and no recent fire is NOT threatened while his squad's pool is
        /// empty, IS threatened while it holds a live enemy within small-arms range (he moves by rushes with his squad), and is NOT when that
        /// contact is dead, or beyond <see cref="TacticalGait.SquadContactMetres"/>. 📐 live village-street-fight: Blue Squad 1 Rifleman 3 walked
        /// 1.9 m/s upright across the open (Threatened 0) while his squad's pool held the enemy.
        /// 🔴 Red-proof: the squad branch skipped ⇒ the "live contact" row is not threatened ⇒ red.
        /// </summary>
        [Fact]
        public void CE8328_AManWhoseSquadIsInContact_IsThreatened_EvenWithAnEmptyMemory()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var commander = w.Repo.CreateEntity();
            w.Repo.AddComponent(commander, new Fdp.Toolkit.Squad.SquadCognitiveState());
            w.Repo.AddComponent(w.Unit, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = commander });
            var enemy = w.Repo.CreateEntity();
            w.Repo.AddComponent(enemy, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });

            void Pool(Entity who, Vector3 at)
            {
                ref var squad = ref w.Repo.GetComponentRW<Fdp.Toolkit.Squad.SquadCognitiveState>(commander);
                var slots = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                    ref System.Runtime.CompilerServices.Unsafe.As<Fdp.Toolkit.Squad.SquadContactPoolSlots, Fdp.Toolkit.Squad.SquadContact>(ref squad.Contacts.Contacts), 16);
                slots[0] = new Fdp.Toolkit.Squad.SquadContact { EntityId = (long)who.PackedValue, PositionX = at.X, PositionY = at.Y, ThreatScore = 0.9f };
                squad.Contacts.Count = who.IsNull ? (byte)0 : (byte)1;
            }

            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "his squad's pool is empty");
            Pool(enemy, new Vector3(120f, 0f, 0f));
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "his squad holds a live enemy in range");
            w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 0f;
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "the contact is dead");
            w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 100f;
            Pool(enemy, new Vector3(600f, 0f, 0f));
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "the contact is beyond small-arms range");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13435</c> — a NEUTRAL man (a paramedic) is not threatened by the men he remembers — a policeman (Friend), a soldier (Hostile) —
        /// only by fire: a near miss; ⭐ and a soldier is not threatened by a NEUTRAL he remembers (a civilian, the ONE enemy test's rule, CE-2353)
        /// while a Hostile one still threatens him. 📐 ir-incident-medics (live): the ambulance crew remembered the police and bounded — crouched,
        /// prone, crouched — every move on a secured scene. 🔴 Red-proof: the neutral test removed ⇒ the paramedic remembering a policeman is threatened.
        /// </summary>
        [Fact]
        public void CE13435_ANeutralMan_IsNotThreatenedByTheMenHeKnows_OnlyByFire_AndANeutralThreatensNobody()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            Entity Man(ForceId force)
            {
                var e = w.Repo.CreateEntity();
                w.Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                w.Repo.AddComponent(e, new EntityInfo { ForceId = force });
                return e;
            }
            var police = Man(ForceId.Friend);
            var soldier = Man(ForceId.Hostile);
            var civilian = Man(ForceId.Neutral);

            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Neutral });   // ⭐ the paramedic
            w.Remember(police);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a paramedic remembering a policeman");
            w.Remember(soldier);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a paramedic remembering an armed man who has not fired");
            var senses = new RecentSenses();
            senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, w.Repo.GetSingleton<GlobalTime>().TotalTime);
            w.Repo.AddComponent(w.Unit, senses);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a paramedic shot at");
            w.Repo.RemoveComponent<RecentSenses>(w.Unit);
            unsafe void Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass cls)
            {
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.Count = 1; mem.EntityIds[0] = 0; mem.Anonymous[0] = 1; mem.SourceClass[0] = (byte)cls; mem.Freshness[0] = 10f;
            }
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Footsteps);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a paramedic hearing the footsteps round him");
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a paramedic hearing gunfire");
            unsafe { w.Repo.GetComponentRW<TargetMemory>(w.Unit).Anonymous[0] = 0; }

            w.Repo.SetComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });   // ⭐ a soldier
            w.Remember(civilian);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a soldier remembering a civilian");
            w.Remember(soldier);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a soldier remembering a hostile");

            // ⭐⭐ CE-13472 — a POLICEMAN: the footsteps of the street are no threat, gunfire and an enemy he knows are. A soldier keeps his rule (what he hears and cannot name is).
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Footsteps);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a soldier hearing somebody");
            w.Repo.SetDisType(w.Unit, new DISEntityType { Kind = 3, Domain = 1, Category = Fdp.Toolkit.Combat.Armament.SecurityForceCategory });
            Assert.True(Fdp.Toolkit.Combat.Armament.IsSecurityForce(w.Repo, w.Unit));
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a policeman hearing the street");
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a policeman hearing gunfire");
            unsafe { w.Repo.GetComponentRW<TargetMemory>(w.Unit).Anonymous[0] = 0; }
            w.Remember(soldier);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a policeman remembering a hostile");

            // ⭐⭐ CE-13492 — a CRIMINAL: a civilian by his class, Hostile by what he did. Nobody shoots at him ⇒ he is not threatened; fire is a threat
            w.Repo.SetComponent(w.Unit, new EntityInfo { ForceId = ForceId.Hostile });
            w.Repo.SetDisType(w.Unit, new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.CivilianFirst });
            w.Remember(police);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a carjacker who sees a policeman");
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Footsteps);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "a carjacker hearing the street");
            Heard(Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "a carjacker hearing gunfire");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13464</c> — AN ANIMAL IS NO FIRE THREAT: an officer who remembers a DANGEROUS animal (a goring buffalo: hostile to everybody) or hears its
        /// growl is not threatened — he does not move by rushes; a hostile MAN he remembers still threatens him. 📐 lc-showcase-buffalo (the user, live): the
        /// officers bounded crouched → prone → running towards the buffalo; lc-showcase-dog-attack: the BITTEN officer lay prone (the Hit alone). 🔴 Red-proofs: the animal
        /// test removed ⇒ the officer remembering the buffalo is threatened · the bite test removed ⇒ the bitten officer is threatened.
        /// </summary>
        [Fact]
        public void CE13464_AnOfficerIsNotThreatenedByADangerousAnimal_NorItsGrowl_OnlyByAManWhoCanShoot()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });   // ⭐ the officer
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) w.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var buffalo = w.Repo.CreateEntity();
            w.Repo.AddComponent(buffalo, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            w.Repo.AddComponent(buffalo, new EntityInfo { ForceId = ForceId.Neutral });
            w.Repo.AddComponent(buffalo, new Fdp.Toolkit.Animals.AnimalState { Flags = Fdp.Toolkit.Animals.AnimalFlags.Dangerous });
            Assert.False(Fdp.Toolkit.Perception.ThreatDanger.IsNeutral(w.Repo, buffalo));                  // the premise: a dangerous animal IS an enemy
            w.Remember(buffalo);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "an officer remembering a goring buffalo");
            // ⭐ BITTEN: hurt (a Hit) with the animal at his side and no round near him — still no rushes; the same Hit with the animal far off is fire
            w.Repo.AddComponent(buffalo, new SimTransform { Position = new Vector3(1.5f, 0f, 0f), Rotation = Quaternion.Identity });
            var bite = new RecentSenses();
            bite.Record(Fdp.Toolkit.Perception.Events.SensorChange.Hit, w.Repo.GetSingleton<GlobalTime>().TotalTime);
            w.Repo.AddComponent(w.Unit, bite);
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "an officer bitten by the animal at his side");
            w.Repo.SetComponent(buffalo, new SimTransform { Position = new Vector3(40f, 0f, 0f), Rotation = Quaternion.Identity });
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "an officer hit with no animal near him: that was a round");
            w.Repo.RemoveComponent<RecentSenses>(w.Unit);
            unsafe
            {
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.Count = 1; mem.EntityIds[0] = 0; mem.Anonymous[0] = 1; mem.SourceClass[0] = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Animal; mem.Freshness[0] = 10f;
            }
            Assert.False(TacticalGait.Threatened(w.Repo, w.Unit), "an officer hearing its growl");
            unsafe { w.Repo.GetComponentRW<TargetMemory>(w.Unit).Anonymous[0] = 0; }
            var gunman = w.Repo.CreateEntity();
            w.Repo.AddComponent(gunman, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            w.Repo.AddComponent(gunman, new EntityInfo { ForceId = ForceId.Hostile });
            w.Remember(gunman);
            Assert.True(TacticalGait.Threatened(w.Repo, w.Unit), "an officer remembering a hostile man");
        }

        // ── ⭐ AQ96 (CE-2319 / CE-2320) — how a soldier moves under fire: docs/blueprints/Architect_Question_96_Movement_Under_Fire.md ────

        /// <summary>A soldier on the move, as the dispatcher leaves him: the move issued through the one helper and its intent written.</summary>
        private static unsafe Fdp.Toolkit.Navigation.MoveToParams Mover(World w, Vector3 to, float speed = 2f, MoveGait gait = MoveGait.Tactical)
        {
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            if (!w.Repo.HasComponent<SimTransform>(w.Unit))
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            if (!w.Repo.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(w.Unit))
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationIntent());
            if (!w.Repo.HasComponent<RecentSenses>(w.Unit)) w.Repo.AddComponent(w.Unit, new RecentSenses());
            Assert.True(LocomotionMoveTo.Issue(w.Repo, w.Unit, to, speed, 1f, gait));
            ref var ch = ref w.Repo.GetComponentRW<LocomotionChannel>(w.Unit);
            new Fdp.Toolkit.Navigation.Executors.MoveToExecutor().OnEnter(w.Unit, ref ch, w.Repo);
            fixed (byte* src = ch.Params) return *(Fdp.Toolkit.Navigation.MoveToParams*)src;
        }

        private static Fdp.Toolkit.Tkb.Domain.StanceId Stance(World w)
            => w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Unit).TargetStance;

        /// <summary>
        /// ⭐⭐ <c>CE-2538</c> (R-2156; user `2026-12-12`: "short fast runs not going slow like hell" · "unaimed shooting on the move if not having
        /// anyone to cover him") — a THREATENED move on his feet is a RUSH: with a friend near he HOLDS his fire (RushFire.HoldsFire); alone he may
        /// fire, and so may a man running at a close enemy (the assault); either way an "aimed" weapon report reads READY on a rush, so the gait
        /// never turns him to the aim (full pace). 🔴 Red-proof: no Rushing ⇒ nothing holds.
        /// </summary>
        [Fact]
        public unsafe void CE2538_ARushBetweenCovers_HoldsFire_AloneOrAssaulting_FiresUnaimed()
        {
            World Man(bool friend, Vector3 enemy, Vector3 to, bool friendMoves = false, bool friendSees = true)
            {
                var w = new World();
                w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });
                if (friend)
                {
                    var f = w.Repo.CreateEntity();
                    w.Repo.AddComponent(f, new EntityInfo { ForceId = ForceId.Friend });
                    w.Repo.AddComponent(f, new SimTransform { Position = new Vector3(-10f, 0f, 0f), Rotation = Quaternion.Identity });
                    w.Repo.AddComponent(f, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                    // ⭐ covered = a STATIONARY friend (his channel runs no move); a moving one covers nobody
                    w.Repo.AddComponent(f, friendMoves
                        ? new LocomotionChannel { ActiveAction = Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, ActionInstanceId = 7, Status = Fbt.NodeStatus.Running }
                        : new LocomotionChannel());
                    var tracks = new ActiveSensorTracks();
                    if (friendSees) { tracks.Count = 1; tracks.EntityIds[0] = 1; tracks.Modalities[0] = (byte)SensorModality.Visual; }   // ⭐ he sees an enemy
                    if (!w.Repo.IsComponentTypeRegistered<ActiveSensorTracks>()) w.Repo.RegisterComponent<ActiveSensorTracks>();
                    w.Repo.AddComponent(f, tracks);
                }
                w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = enemy.X; mem.PositionsY[0] = enemy.Y;
                Mover(w, to);
                StepAt(w, 5.0);
                return w;
            }
            var covered = Man(friend: true, new Vector3(0f, 100f, 0f), new Vector3(20f, 0f, 0f));   // to cover, sideways to the enemy
            Assert.Equal(1, Reflex(covered).Rushing);
            Assert.Equal(0, Reflex(covered).FiresOnTheRush);   // a stationary friend covers him: he holds
            Assert.True(Fdp.Toolkit.Behavior.Components.RushFire.HoldsFire(covered.Repo, covered.Unit));
            var bothMove = Man(friend: true, new Vector3(0f, 100f, 0f), new Vector3(20f, 0f, 0f), friendMoves: true);   // the friend is moving too
            Assert.Equal(1, Reflex(bothMove).FiresOnTheRush);   // nobody covers: he fires on the move
            var blind = Man(friend: true, new Vector3(0f, 100f, 0f), new Vector3(20f, 0f, 0f), friendSees: false);   // the friend stands but sees nothing
            Assert.Equal(1, Reflex(blind).FiresOnTheRush);   // he covers nobody (📐 bounding-overwatch)
            if (!covered.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) covered.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            covered.Repo.AddComponent(covered.Unit, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Fdp.Toolkit.Combat.WeaponPostureOf.Report(covered.Repo, covered.Unit, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldMoving, Entity.Null, new Vector3(0f, 100f, 0f));
            Assert.Equal(Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready, covered.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponPosture>(covered.Unit).Kind);   // held: not shouldered, he keeps his pace

            var alone = Man(friend: false, new Vector3(0f, 100f, 0f), new Vector3(20f, 0f, 0f));
            Assert.Equal(1, Reflex(alone).Rushing);
            Assert.Equal(1, Reflex(alone).FiresOnTheRush);   // nobody covers him: unaimed fire on the move
            // ⛔ a man ALLOWED to fire on the move stays Aimed: Ready would keep the gait from turning him to the target, and his aim would wait for ever (📐 bc-room-clear)
            if (!alone.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) alone.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            alone.Repo.AddComponent(alone.Unit, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Fdp.Toolkit.Combat.WeaponPostureOf.Report(alone.Repo, alone.Unit, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Firing, Entity.Null, new Vector3(0f, 100f, 0f));
            Assert.Equal(Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, alone.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponPosture>(alone.Unit).Kind);

            var assault = Man(friend: true, new Vector3(0f, 30f, 0f), new Vector3(0f, 25f, 0f));   // running at a close enemy
            Assert.Equal(1, Reflex(assault).FiresOnTheRush);

            var quarters = Man(friend: true, new Vector3(0f, 10f, 0f), new Vector3(20f, 0f, 0f));   // an enemy 10 m to his side: close quarters
            Assert.Equal(1, Reflex(quarters).FiresOnTheRush);   // 📐 bc-house-clear
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13015</c> (D-16; Squad Tactics §7.6.5) — A MAN MOVING UNDER THREAT BOUNDS WHERE HE IS SEEN: seen by a known threat (his exposure
        /// answer) he goes down after his 3–5 s up, stays down 2–3 s, and rises on — even though nothing fired at him; with no known threat, in the open
        /// (no cover at hand), the same; hidden from every known threat (behind a wall) he keeps moving. 🔴 Red-proofs: the bound's GoDown dropped ⇒ the
        /// seen man is still up at 10.5 s; the bound's rise dropped ⇒ still down at 14 s; ⭐ CE-6595 the bound's stay-down dropped ⇒ side-stepping at 11.5 s.
        /// </summary>
        [Fact]
        public unsafe void CE13015_AManMovingUnderThreat_BoundsWhereHeIsSeen_NotWhereHeIsHidden()
        {
            World Moving(byte exposure)
            {
                var w = new World();
                w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });
                w.Contact(armed: true);   // he knows of an armed enemy: threatened
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;
                Mover(w, new Vector3(60f, 0f, 0f));
                StepAt(w, 5.0);
                ref var u = ref w.Repo.GetComponentRW<UnderFireMove>(w.Unit);
                u.UpSince = new SimInstant(5.0);   // up from 5 s
                u.Exposure = exposure;
                return w;
            }
            var seen = Moving(UnderFire.ExposureSeen);
            StepAt(seen, 7.0);
            Assert.Equal(UnderFirePhase.Moving, Reflex(seen).Phase);   // 2 s up: on he goes
            StepAt(seen, 10.5);
            Assert.Equal(UnderFirePhase.Down, Reflex(seen).Phase);     // 5.5 s up, seen: down — no round came near him
            Assert.Equal(1, Reflex(seen).Bounding);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(seen));
            StepAt(seen, 11.5);
            Assert.Equal(UnderFirePhase.Down, Reflex(seen).Phase);     // ⭐ CE-6595 — 1 s down, no fire on him: STILL down (the lapse rule does not stand him up)
            StepAt(seen, 14.0);
            Assert.Equal(UnderFirePhase.Moving, Reflex(seen).Phase);   // 3.5 s down: up and on
            Assert.Equal(0, Reflex(seen).Bounding);

            // ⭐ CE-13206 — his drop STARTS its blend before his BoundUp is out, so he is down (the blend done) within the 3–5 s up
            var timed = Moving(UnderFire.ExposureSeen);
            double due = 5.0 + UnderFire.BoundUp(timed.Unit, 5.0), downAt = double.NaN;
            for (double t = 7.0; t <= 11.0 && double.IsNaN(downAt); t += 0.05)
            {
                StepAt(timed, t);
                if (Reflex(timed).Phase == UnderFirePhase.Down) downAt = t;
            }
            Assert.InRange(downAt, due - UnderFire.DropBlendSeconds - 0.06, due - UnderFire.DropBlendSeconds + 0.06);

            var open = Moving(UnderFire.ExposureNoThreat);   // no known threat position: the open ground (no cover at hand) decides
            StepAt(open, 10.5);
            Assert.Equal(UnderFirePhase.Down, Reflex(open).Phase);

            var hidden = Moving(UnderFire.ExposureHidden);   // behind a wall from every known threat
            StepAt(hidden, 10.5);
            StepAt(hidden, 15.0);
            Assert.Equal(UnderFirePhase.Moving, Reflex(hidden).Phase);

            // ⭐⭐ CE-2614 (user 2026-12-28: "a man who has been fired on recently counts as seen") — hidden by his knowledge, but a round came near him 2.5 s ago
            //   (already reacted to: no fresh drop) ⇒ being shot at proves someone sees him ⇒ he BOUNDS. 🔴 Red-proof: the fired-on rule dropped from Exposed ⇒ he walks on.
            var firedOn = Moving(UnderFire.ExposureHidden);
            if (!firedOn.Repo.HasComponent<RecentSenses>(firedOn.Unit)) firedOn.Repo.AddComponent(firedOn.Unit, new RecentSenses());
            ShotAt(firedOn, 8.0);
            firedOn.Repo.GetComponentRW<UnderFireMove>(firedOn.Unit).ReactedFireAt = new SimInstant(8.0);   // the drop for that round is spent
            StepAt(firedOn, 10.5);
            Assert.Equal(UnderFirePhase.Down, Reflex(firedOn).Phase);   // ★ fired on 2.5 s ago: seen ⇒ the bound
            Assert.Equal(1, Reflex(firedOn).Bounding);
            var stale = Moving(UnderFire.ExposureHidden);
            if (!stale.Repo.HasComponent<RecentSenses>(stale.Unit)) stale.Repo.AddComponent(stale.Unit, new RecentSenses());
            ShotAt(stale, 1.0);
            stale.Repo.GetComponentRW<UnderFireMove>(stale.Unit).ReactedFireAt = new SimInstant(1.0);
            StepAt(stale, 10.5);
            Assert.Equal(UnderFirePhase.Moving, Reflex(stale).Phase);   // ★ fired on 9.5 s ago (past the 5 s window), hidden: he walks on
        }

        /// <summary>
        /// ⭐ <c>CE-6595</c> (the CE-13015 bound, at the END of a move) — a man whose threatened move ends while he is SEEN, up longer than a bound, goes DOWN
        /// on arrival as the bound's drop (Bounding 1, prone); hidden on arrival he stays up. 📐 tut-m1-ground: a short formation move ended before the bound came
        /// due and he stood at the post in an enemy's sight. 🔴 Red-proof: <c>BoundsOnArrival</c> forced false ⇒ the seen man is still up after his move ends.
        /// </summary>
        [Fact]
        public unsafe void CE6595_AMoveThatEndsSeenUnderThreat_EndsDown_AsTheBoundsDrop()
        {
            World Arrived(byte exposure)
            {
                var w = new World();
                w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });
                w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;
                Mover(w, new Vector3(60f, 0f, 0f));
                StepAt(w, 5.0);
                ref var u = ref w.Repo.GetComponentRW<UnderFireMove>(w.Unit);
                u.UpSince = new SimInstant(5.0);
                u.Exposure = exposure;
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // the move ENDS (his post) after 5.5 s up
                StepAt(w, 10.5);
                return w;
            }
            var seen = Arrived(UnderFire.ExposureSeen);
            Assert.Equal(UnderFirePhase.Down, Reflex(seen).Phase);                    // ★ down on arrival, seen — no round came near him
            Assert.Equal(1, Reflex(seen).Bounding);                                    // ★ as the bound's drop: he rises into his next move after BoundDown
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(seen));
            var hidden = Arrived(UnderFire.ExposureHidden);
            Assert.Equal(UnderFirePhase.Moving, Reflex(hidden).Phase);                // ★ hidden on arrival: he stays up
        }

        /// <summary>
        /// ⭐ <c>CE-13015</c> — the EXPOSURE ASK: a threatened mover asks <c>MoverExposure</c> on his own spot; the answer's flags become his exposure
        /// (bit 5 seen · bit 4 hidden · neither meaningful = no known threat), read once, the sensor dropped; not again before 1 s.
        /// 🔴 Red-proof: the flag read inverted ⇒ the seen answer reads hidden.
        /// </summary>
        [Fact]
        public unsafe void CE13015_TheExposureAsk_ReadsTheEqsFlags_OnceAndDropsTheSensor()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });
            w.Contact(armed: true);
            Mover(w, new Vector3(60f, 0f, 0f));
            StepAt(w, 5.0);
            Assert.Equal(1, Reflex(w).Threatened);
            UnderFire.AskExposure(w.Repo, w.Unit, 5.0);
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(w.Repo, w.Unit, UnderFire.ExposureSite);
            Assert.False(child.IsNull);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.MoverExposure.BlueprintId, w.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(child).BlueprintId);
            var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = 1, LastUpdateTick = 9 };
            buf.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { FlagsMeaningful = (short)((1 << 4) | (1 << 5)), Flags = (short)(1 << 5) };
            w.Repo.SetComponent(child, buf);
            UnderFire.AskExposure(w.Repo, w.Unit, 5.2);
            Assert.Equal(UnderFire.ExposureSeen, Reflex(w).Exposure);
            Assert.Equal(9u, Reflex(w).ExposureTick);
        }

        private static Fdp.Toolkit.Navigation.NavigationIntent Intent(World w) => w.Repo.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(w.Unit);

        private static UnderFireMove Reflex(World w) => w.Repo.GetComponentRO<UnderFireMove>(w.Unit);

        private static void ShotAt(World w, double at) => w.Repo.GetComponentRW<RecentSenses>(w.Unit).Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, at);

        /// <summary>One pass of the reflex at sim time <paramref name="t"/> (the clock every reader of the senses uses, set to it).</summary>
        private static void StepAt(World w, double t)
        {
            w.Repo.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.016f, TimeScale = 1f });
            UnderFire.Step(w.Repo, w.Unit, t);
        }

        /// <summary>Moves the clock on by <paramref name="seconds"/> without ticking any system (the node under test reads the clock itself).</summary>
        private static void Later(World w, double seconds)
        {
            var t = w.Repo.GetSingleton<GlobalTime>();
            w.Repo.SetSingleton(new GlobalTime { TotalTime = t.TotalTime + seconds, DeltaTime = t.DeltaTime, TimeScale = 1f, FrameNumber = t.FrameNumber + (long)(seconds / 0.016) });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2371</c> (AQ104 D, R-2079) — an attack order's target stays KNOWN until he is down: the alert renews while he is in the
        /// fight and the man has evidence of him from the last 10 min; old evidence, or the target gone, lets him forget normally.
        /// 🔴 Red-proof: the evidence age check dropped ⇒ the 1000-s-old contact is still pinned.
        /// </summary>
        [Fact]
        public unsafe void CE2371_TheAttackTarget_StaysKnownUntilDown_ButNotOnOldEvidence()
        {
            var w = new World();
            var enemy = w.Contact(armed: true);
            long id = (long)enemy.PackedValue;
            w.Repo.SetSingleton(new GlobalTime { TotalTime = 30.0, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = 1800 });
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.LastSeenTick[0] = 1700;   // seen ~1.7 s ago
            Assert.True(AreaAlert.Keep(w.Repo, w.Unit, enemy, 30.0));
            Assert.True(Fdp.Toolkit.Perception.Components.Alerts.IsPinned(w.Repo, w.Unit, id, 31.0));
            Assert.False(Fdp.Toolkit.Perception.Components.Alerts.IsPinned(w.Repo, w.Unit, id, 30.0 + Fdp.Toolkit.Perception.Components.Alerts.LeaseSeconds + 0.1));

            w.Repo.SetSingleton(new GlobalTime { TotalTime = 1000.0, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = 60000 });
            w.Repo.GetComponentRW<TargetMemory>(w.Unit).LastSeenTick[0] = 0;   // last evidence 1000 s ago
            Assert.False(AreaAlert.Keep(w.Repo, w.Unit, enemy, 1000.0));

            w.Repo.GetComponentRW<TargetMemory>(w.Unit).LastSeenTick[0] = 59990;
            w.Repo.DestroyEntity(enemy);
            Assert.False(AreaAlert.Keep(w.Repo, w.Unit, enemy, 1000.0));   // gone: nothing to stay alert on
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2371</c> (AQ104 I, R-2079) — HUNTING an attack order's target that is one floor up, a move that reports "arrived" while he
        /// stands a floor below is re-issued (every 3 s at most) instead of held for ever; on the target's own floor "arrived" holds as before.
        /// 📐 Peek and Fire §12.7. 🔴 Red-proof: the storey check removed ⇒ no second move.
        /// </summary>
        [Fact]
        public unsafe void CE2371_HuntingATargetUpstairs_AnArrivalBelowHim_IsReissued()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = Quaternion.Identity });
            var enemy = w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 1f; mem.PositionsY[0] = 0f; mem.PositionsZ[0] = 3f;   // one floor up
            mem.LastSeenTick[0] = (uint)w.Repo.GetSingleton<GlobalTime>().FrameNumber;
            Fdp.Toolkit.Behavior.Components.DesignatedTarget.Set(w.Repo, w.Unit, enemy);
            var p = new AdvanceParams { Speed = 2f, ArrivalRadius = 5f };
            var ws = new AdvanceState();
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            uint first = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            Assert.Equal(3f, ws.IssuedTo.Z);
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // the 2-D mover says "arrived" below him
            Later(w, 0.2);
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Assert.NotEqual(first, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);   // re-issued

            // on his floor: "arrived" holds, no new move
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(0, 0, 3f);
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;
            uint held = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            Later(w, 10.0);
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Assert.Equal(held, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2549</c> (R-2161) — a HOLD WHERE HE STANDS that RESUMES (a reaction restamped the task's <c>RunSince</c>) holds him where he is
        /// now; a move of his own posture (same run) does not move the hold; a hold that is not "here" (a watch: go there) and a posted hold
        /// keep their point. 📐 rf-pinned-in-open: after his break to the wreck Pinned walked back into the open. 🔴 Red-proof: the re-anchor
        /// line removed ⇒ the resumed objective stays at the old spot.
        /// </summary>
        [Fact]
        public void CE2549_AResumedHoldWhereHeStands_HoldsWhereTheReactionLeftHim()
        {
            var w = new World();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(125f, 112f, 0f), Rotation = Quaternion.Identity });
            void Run(double since) => w.Repo.GetComponentRW<BehaviorState>(w.Unit).RunSince = new SimInstant(since);
            void At(float x, float y) => w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(x, y, 0f);
            Run(5.0);
            var p = new AdvanceParams { Objective = new Vector3(125f, 112f, 0f), Stay = 1, Here = 1, ArrivalRadius = 1f };
            var ws = new HoldHereState();
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.HoldWhereHeIs(ref p, ref ws, w.Unit, w.Repo));
            Assert.Equal(new Vector3(125f, 112f, 0f), p.Objective);

            At(130f, 112f);   // his posture moved him (a flank): the same run ⇒ he comes back to his hold
            PostureNodes.HoldWhereHeIs(ref p, ref ws, w.Unit, w.Repo);
            Assert.Equal(new Vector3(125f, 112f, 0f), p.Objective);

            At(111.9f, 98.3f); Run(37.0);   // a break took him to the wreck; the hold resumed
            PostureNodes.HoldWhereHeIs(ref p, ref ws, w.Unit, w.Repo);
            Assert.Equal(new Vector3(111.9f, 98.3f, 0f), p.Objective);

            var watch = new AdvanceParams { Objective = new Vector3(125f, 112f, 0f), Stay = 1, Here = 0 };   // a watch: he goes there
            var ws2 = new HoldHereState();
            PostureNodes.HoldWhereHeIs(ref watch, ref ws2, w.Unit, w.Repo);
            Run(50.0);
            PostureNodes.HoldWhereHeIs(ref watch, ref ws2, w.Unit, w.Repo);
            Assert.Equal(new Vector3(125f, 112f, 0f), watch.Objective);

            // the order's flag: a hold here sets it; with a post (he goes back to it) or without Stay it is off
            var block = CombatPostureBehavior.Defaults();
            var dto = new Hrot.Map.Definitions.Behavior.CombatPostureParamsJsonDto { Stay = true };
            dto.Advance.Here = true;
            CombatPostureBehavior.Resolve(in dto, ref block, w.Repo, w.Unit);
            Assert.Equal((byte)1, block.Advance.Here);
            dto.Post.Radius = 2f; dto.Post.Point = new Vector3(125f, 112f, 0f);
            CombatPostureBehavior.Resolve(in dto, ref block, w.Repo, w.Unit);
            Assert.Equal((byte)0, block.Advance.Here);
            dto.Post = default; dto.Stay = false;
            CombatPostureBehavior.Resolve(in dto, ref block, w.Repo, w.Unit);
            Assert.Equal((byte)0, block.Advance.Here);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2550</c> (R-2162) — a man HOLDING WHERE HE STANDS, in cover there, with an enemy he knows of, fights from the cover (the
        /// peek cycle's branch): at his hold in cover ⇒ yes; in the open, with no enemy, or on a hold that is not "here" ⇒ no; once the cycle
        /// runs it holds within <see cref="PostureNodes.HoldCoverMetres"/>, not before it and not further. 📐 rf-pinned-in-open: at the wreck he
        /// "advanced" onto his own spot and never fired. 🔴 Red-proof: the condition answers Failure ⇒ the first case reds.
        /// </summary>
        [Fact]
        public unsafe void CE2550_AManHoldingAtCover_WithAKnownEnemy_FightsFromIt()
        {
            World Setup(bool enemy)
            {
                var w = new World();
                w.Repo.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
                {
                    new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 0f, PositionY = 0.5f, DirectionX = 0f, DirectionY = 1f, Quality = 1f, StanceHeight = 1 },
                }));
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                if (enemy)
                {
                    w.Contact(armed: true);
                    ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                    mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;   // the enemy, north: the cover faces him
                }
                return w;
            }
            var w = Setup(enemy: true);
            void At(float x) => w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(x, 0f, 0f);
            var hold = new AdvanceParams { Objective = Vector3.Zero, Stay = 1, Here = 1 };
            var peek = new PeekAndFireState();
            Assert.True(PostureNodes.HoldingAtCover(ref hold, ref peek, w.Unit, w.Repo));   // at his hold, in cover

            var notHere = hold; notHere.Here = 0;
            Assert.False(PostureNodes.HoldingAtCover(ref notHere, ref peek, w.Unit, w.Repo));

            At(4f);   // 4 m off: not yet at it — unless the cycle already runs (its hide / step out)
            Assert.False(PostureNodes.HoldingAtCover(ref hold, ref peek, w.Unit, w.Repo));
            peek.Phase = Fdp.Toolkit.Combat.PeekPhase.Hidden;
            Assert.True(PostureNodes.HoldingAtCover(ref hold, ref peek, w.Unit, w.Repo));
            At(8f);
            Assert.False(PostureNodes.HoldingAtCover(ref hold, ref peek, w.Unit, w.Repo));

            // in the open: a hold 30 m off any cover
            peek = default; At(30f);
            var open = new AdvanceParams { Objective = new Vector3(30f, 0f, 0f), Stay = 1, Here = 1 };
            Assert.False(PostureNodes.HoldingAtCover(ref open, ref peek, w.Unit, w.Repo));

            // no enemy he knows of
            var calm = Setup(enemy: false);
            Assert.False(PostureNodes.HoldingAtCover(ref hold, ref peek, calm.Unit, calm.Repo));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2376</c> (AQ104 C, Temperament §7.6 DS-1/DS-2) — the attack order's hunt asks his DISPOSITION about a target he cannot see:
        /// with no temperament (Unset) he goes after him as before; an obedient man ordered to assault (Willing) goes; a man the order cannot
        /// move (obedience 0.3 ⇒ Hold) keeps his place — no move is issued. 🔴 Red-proof: the disposition check dropped ⇒ the holding man moves.
        /// </summary>
        [Theory]
        [InlineData(null, true)]
        [InlineData(0.9f, true)]
        [InlineData(0.3f, false)]
        public unsafe void CE2376_TheHunt_AHoldingMan_DoesNotChaseATargetHeCannotSee(float? obedience, bool chases)
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            if (obedience is { } o)
            {
                if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CombatTemperament>()) w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Behavior.Components.CombatTemperament { Obedience = o, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.ObedienceSet });
            }
            var enemy = w.Contact(armed: true);
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>()) w.Repo.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Perception.Components.ActiveSensorTracks());   // tracks nothing: he does not see him now
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 20f; mem.PositionsY[0] = 0f; mem.PositionsZ[0] = 0f;
            mem.LastSeenTick[0] = (uint)w.Repo.GetSingleton<GlobalTime>().FrameNumber;
            Fdp.Toolkit.Behavior.Components.DesignatedTarget.Set(w.Repo, w.Unit, enemy);
            var p = new AdvanceParams { Speed = 2f, ArrivalRadius = 2f };
            var ws = new AdvanceState();
            uint before = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Assert.Equal(chases, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId != before);
        }

        /// <summary>
        /// ⭐ <c>CE-2373</c> — a POSTED man (Stay) whose post is one floor up, standing under it: the mover neither arrives (backend's
        /// storey-aware arrival, CE-3319) nor moves — after <see cref="PostureNodes.StoreyRetrySeconds"/> without half a metre of progress the move
        /// is re-sent (the planner then takes the stairs); a man who IS moving is left alone. 📐 Live <c>ia-area-defend</c>: the guard's coverage
        /// post was an upstairs frame and he stood under it on the ground floor, never firing. 🔴 Red-proof: the belt kept to hunting only ⇒ no
        /// re-issue.
        /// </summary>
        [Fact]
        public void CE2373_APostedManUnderHisUpstairsPost_NotMoving_IsSentAgain()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = Quaternion.Identity });
            var p = new AdvanceParams { Objective = new Vector3(0.5f, 0, 3f), Speed = 2f, ArrivalRadius = 1f, Stay = 1 };
            var ws = new AdvanceState();
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            uint first = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Running;   // not arrived (other level), not moving
            Later(w, 1.0);
            PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo);
            Assert.Equal(first, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);   // too soon
            Later(w, PostureNodes.StoreyRetrySeconds);
            PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo);
            uint second = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            Assert.NotEqual(first, second);   // sent again

            // walking (to the stairs): no re-issue
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Running;
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(3f, 0, 0);
            Later(w, PostureNodes.StoreyRetrySeconds + 1);
            PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo);
            Assert.Equal(second, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2523</c> (CE-4866; CE-2450's give-up, approved 2026-12-10) — an advance whose move fails UNREACHABLE is not re-sent on the
        /// same tick: it waits <see cref="PostureNodes.UnreachableRetrySeconds"/>, is sent again, and after <see cref="PostureNodes.UnreachableGiveUp"/>
        /// unreachable failures in a row the step fails. A BLOCKED failure is still re-sent at once. 📐 Live city-battle: 18 men posted on upper floors
        /// the mesh does not reach asked for a path ~5×/s each, for good. 🔴 Red-proof: the unreachable branch removed ⇒ re-sent at once, never fails.
        /// </summary>
        [Fact]
        public void CE2523_AnUnreachableObjective_IsRetriedEveryThreeSeconds_ThenTheAdvanceFails_ABlockedOneAtOnce()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            if (!w.Repo.IsComponentTypeRegistered<NavigationIntent>()) w.Repo.RegisterComponent<NavigationIntent>();
            if (!w.Repo.IsComponentTypeRegistered<NavigationStatus>()) w.Repo.RegisterComponent<NavigationStatus>();
            w.Repo.AddComponent(w.Unit, new NavigationIntent { IntentId = 7 });
            w.Repo.AddComponent(w.Unit, new NavigationStatus { IntentId = 7, Result = NavigationResult.InProgress });
            var p = new AdvanceParams { Objective = new Vector3(30f, 0, 8f), Speed = 2f, ArrivalRadius = 1f };
            var ws = new AdvanceState();
            void Fails(NavigationResult why)
            {
                w.Repo.GetComponentRW<NavigationStatus>(w.Unit).Result = why;
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Failure;
            }
            uint Sent() => w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;

            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Fails(NavigationResult.FailedUnreachable);   // ⭐ CE-13017 — the first unreachable failure is sent again at once, over an earthwork's edge
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            for (int k = 1; k < PostureNodes.UnreachableGiveUp; k++)
            {
                uint before = Sent();
                Fails(NavigationResult.FailedUnreachable);
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Later(w, 1.0);
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.Equal(before, Sent());                                                  // not yet: it waits
                Later(w, PostureNodes.UnreachableRetrySeconds);
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.NotEqual(before, Sent());                                               // sent again after the wait
            }
            Fails(NavigationResult.FailedUnreachable);
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));   // the third in a row: gives up

            // a BLOCKED failure after he moved: sent again on the same tick, as before (⭐ CE-13017: one that never moved counts as above —
            //   CE13017_ABlockedMoveThatNeverMoved_WaitsAndGivesUpAsAnUnreachableOne)
            var ws2 = new AdvanceState();
            PostureNodes.AdvanceAndAttack(ref p, ref ws2, w.Unit, w.Repo);
            uint b0 = Sent();
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(3f, 0f, 0f);
            Fails(NavigationResult.FailedBlocked);
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws2, w.Unit, w.Repo));
            Assert.NotEqual(b0, Sent());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13017</c> (the trace) — a move that fails BLOCKED while he has not moved counts toward CE-2523's give-up — waits, retries (never over
        /// the lip: that sent a blocked man out under fire), fails after <see cref="PostureNodes.UnreachableGiveUp"/>; a blocked man who MOVED is still re-sent at once (CE-2450).
        /// 📐 front-trench-exit: men on the trench floor, blocked by their squad-mates in the bays, were re-sent every ~2 s for good.
        /// 🔴 Red-proof: the no-progress branch removed ⇒ re-sent at once for ever, never fails.
        /// </summary>
        [Fact]
        public unsafe void CE13017_ABlockedMoveThatNeverMoved_WaitsAndGivesUpAsAnUnreachableOne()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            if (!w.Repo.IsComponentTypeRegistered<NavigationIntent>()) w.Repo.RegisterComponent<NavigationIntent>();
            if (!w.Repo.IsComponentTypeRegistered<NavigationStatus>()) w.Repo.RegisterComponent<NavigationStatus>();
            w.Repo.AddComponent(w.Unit, new NavigationIntent { IntentId = 7 });
            w.Repo.AddComponent(w.Unit, new NavigationStatus { IntentId = 7, Result = NavigationResult.InProgress });
            var p = new AdvanceParams { Objective = new Vector3(30f, 0, 8f), Speed = 2f, ArrivalRadius = 1f };
            var ws = new AdvanceState();
            void Blocked()
            {
                ref var st = ref w.Repo.GetComponentRW<NavigationStatus>(w.Unit);
                st.Result = NavigationResult.FailedBlocked; st.IntentId = w.Repo.GetComponentRO<NavigationIntent>(w.Unit).IntentId;
                w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Failure;
            }
            uint Sent() => w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            uint Mask() { var ch = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit); return ((MoveToParams*)ch.Params)->LayerMask; }

            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            for (int k = 1; k < PostureNodes.UnreachableGiveUp; k++)
            {
                uint before = Sent();
                Blocked();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.Equal(before, Sent());                                                            // it waits
                Assert.Equal(0u, Mask() & Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier);        // ⛔ never out over the lip
                Later(w, PostureNodes.UnreachableRetrySeconds);
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.NotEqual(before, Sent());
            }
            Blocked();
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));   // gives up: his squad posts him elsewhere

            // he MOVED before he was blocked: re-sent at once, as CE-2450 says
            var ws2 = new AdvanceState();
            PostureNodes.AdvanceAndAttack(ref p, ref ws2, w.Unit, w.Repo);
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(4f, 0f, 0f);
            for (int k = 0; k < 4; k++)
            {
                uint b = Sent();
                Blocked();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws2, w.Unit, w.Repo));
                Assert.NotEqual(b, Sent());
                w.Repo.GetComponentRW<SimTransform>(w.Unit).Position += new Vector3(1f, 0f, 0f);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13017</c> — the squad's order to move on (it reaches its men as <c>AdvanceTo</c>) lets a man standing IN a fighting position climb out
        /// from the first try — the squad leaves its trench as one act; a man not in one gets no climb. 🔴 Red-proof: the resolve's MayClimb dropped ⇒ 0.
        /// </summary>
        [Fact]
        public void CE13017_AnAdvanceToOrderedToAManInAFightingPosition_MayClimbOut()
        {
            var w = new World();
            w.Arm();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) w.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            var dto = new AdvanceToParamsJsonDto { Objective = new Vector3(0f, 150f, 0f) };
            var block = new AdvanceToBehavior.AdvanceToBlackboard();
            AdvanceToBehavior.Resolve(in dto, ref block, w.Repo, w.Unit);
            Assert.Equal(0, block.Advance.MayClimb);                                         // on open ground: no climb
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = Vector3.Zero, LipFacing = Vector2.UnitY, Depth = 1.5f });
            AdvanceToBehavior.Resolve(in dto, ref block, w.Repo, w.Unit);
            Assert.Equal(1, block.Advance.MayClimb);                                         // in his bay: out over the edge
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13017</c> (VT-4: the order opens the climb) — an ordered move that fails UNREACHABLE is sent again AT ONCE over an earthwork's edge
        /// (the climb modifier), once: into a trench (the defend's march to a point on its floor) or out of one (the squad's move out of its bays), a
        /// man in a hole or not. Its first try never carries it (a way along the floor or round the trench is kept — front-trench-move); a second
        /// unreachable failure while climbing waits as CE-2523 says. 🔴 Red-proof: the climb branch dropped ⇒ he waits, no climb modifier.
        /// </summary>
        [Fact]
        public unsafe void CE13017_AnOrderedMoveWithNoWay_ClimbsOnce_AtOnce_ThenWaitsAsBefore()
        {
            foreach (bool inAHole in new[] { true, false })
            {
                var w = new World();
                w.Arm();
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                if (!w.Repo.IsComponentTypeRegistered<NavigationIntent>()) w.Repo.RegisterComponent<NavigationIntent>();
                if (!w.Repo.IsComponentTypeRegistered<NavigationStatus>()) w.Repo.RegisterComponent<NavigationStatus>();
                if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) w.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
                w.Repo.AddComponent(w.Unit, new NavigationIntent { IntentId = 7 });
                w.Repo.AddComponent(w.Unit, new NavigationStatus { IntentId = 7, Result = NavigationResult.InProgress });
                if (inAHole) w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = Vector3.Zero, LipFacing = Vector2.UnitY, Depth = 1.5f });
                var p = new AdvanceParams { Objective = new Vector3(30f, 0, 8f), Speed = 2f, ArrivalRadius = 1f };
                uint Sent() => w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
                uint Mask() { var ch = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit); return ((MoveToParams*)ch.Params)->LayerMask; }
                void Unreachable()
                {
                    w.Repo.GetComponentRW<NavigationStatus>(w.Unit).Result = NavigationResult.FailedUnreachable;
                    w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Failure;
                }

                var ws = new AdvanceState();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.Equal(0u, Mask() & Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier);        // the first try keeps to the ground
                uint before = Sent();
                Unreachable();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                if (!inAHole)
                {
                    // ⭐ narrowed 2026-12-23 — a man in the OPEN gets no climb: CE-2523's wait (📐 front-trench-occupy (3), the bisect)
                    Assert.Equal(before, Sent());
                    continue;
                }
                Assert.NotEqual(before, Sent());                                                         // at once — no CE-2523 wait
                Assert.NotEqual(0u, Mask() & Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier);     // over the edge

                uint climbed = Sent();                                                                   // still no way, climbing: CE-2523's wait
                Unreachable();
                Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
                Assert.Equal(climbed, Sent());
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2527</c> (CE-4868) — an unreachable failure the navigation layer RE-PLANS in the same frame (CE-4674: the status reads InProgress
        /// with a re-plan counted) is still unreachable: the advance waits, it does not re-send on the next tick. 📐 pc-defend-house's fall-back: three
        /// Red men re-sent one move every tick for 90 s, standing still. 🔴 Red-proof: the re-planned reading removed ⇒ re-sent at once.
        /// </summary>
        [Fact]
        public void CE2527_AnUnreachableMoveTheNavigationReplans_StillWaits_NotReSentNextTick()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            if (!w.Repo.IsComponentTypeRegistered<NavigationIntent>()) w.Repo.RegisterComponent<NavigationIntent>();
            if (!w.Repo.IsComponentTypeRegistered<NavigationStatus>()) w.Repo.RegisterComponent<NavigationStatus>();
            w.Repo.AddComponent(w.Unit, new NavigationIntent { IntentId = 7 });
            w.Repo.AddComponent(w.Unit, new NavigationStatus { IntentId = 7, Result = NavigationResult.InProgress });
            var p = new AdvanceParams { Objective = new Vector3(30f, 0, 8f), Speed = 2f, ArrivalRadius = 1f };
            var ws = new AdvanceState { ClimbOut = 1 };   // ⭐ CE-13017 — its one climb try already spent: this rail is about the wait
            uint Sent() => w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;

            PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo);
            uint before = Sent();
            ref var st = ref w.Repo.GetComponentRW<NavigationStatus>(w.Unit);
            st.Result = NavigationResult.InProgress; st.ReplanCount = 1;                          // failed unreachable, re-planned in the same frame
            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Failure;
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Later(w, 0.1);
            Assert.Equal(Fbt.NodeStatus.Running, PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo));
            Assert.Equal(before, Sent());                                                         // it waits
            Later(w, PostureNodes.UnreachableRetrySeconds);
            PostureNodes.AdvanceAndAttack(ref p, ref ws, w.Unit, w.Repo);
            Assert.NotEqual(before, Sent());                                                      // and is sent again after the wait
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2366</c> (R-2078; R-2061 "a near miss IN THE OPEN drops him") — INSIDE a building a near miss does not drop him: his move
        /// stays the crouched rush. In the open the same near miss drops him (the AQ96 C rail below). 📐 Live <c>bt-window-duel</c>: a defender
        /// moving between two windows dropped and crawled the long way round the stairwell. 🔴 Red-proof: the indoors test dropped from the
        /// drop ⇒ Down.
        /// </summary>
        [Fact]
        public void CE2366_ANearMissIndoors_DoesNotDropHim_TheMoveStaysTheCrouchedRush()
        {
            var w = new World();
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            w.Repo.SetSingletonManaged(terrain);
            var house = terrain.Buildings.Single(b => b.Label == "House A").Footprint;
            var mid = new Vector3(house.Average(v => v.X), house.Average(v => v.Y), 0f);
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = mid, Rotation = Quaternion.Identity });
            w.Contact(armed: true);
            Mover(w, mid + new Vector3(20f, 0f, 0f));   // farther than ArrivingMetres: the drop's own distance rule passes
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            Assert.Equal(UnderFirePhase.Moving, Reflex(w).Phase);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));
            Assert.Equal(UnderFire.RushSpeed, Intent(w).TargetSpeed);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — ON A TRENCH'S BOARDS a near miss does not drop him either (the earth is beside him): his move stays the crouched rush along them. A
        /// man at the same spot but on the GROUND beside the trench (2 m above the bay's floor) is in the open and drops. 📐 logged on front-trench-clear: the file
        /// dropped flat on the boards at the first near miss and never rose under the remnant's fire. Neither the near-miss drop nor the bound (CE-13015) takes him
        /// down there. 🔴 Red-proof: the boards test dropped from the drop ⇒ Down.
        /// </summary>
        [Theory]
        [InlineData(0.5f, false)]   // on the boards, at the bay's floor
        [InlineData(2.5f, true)]    // on the ground beside the trench: in the open
        public void CE13049_ANearMissOnTheTrenchBoards_DoesNotDropHim(float z, bool drops)
        {
            var w = new World();
            var at = new Vector3(10f, 0f, z);
            w.Repo.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
            {
                new CoverPoint { PositionX = 11f, PositionY = 0f, PositionZ = 0.5f, DirectionX = 0f, DirectionY = 1f, Quality = 1f, Kind = CoverKind.FightingPosition },
            }));
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.Contact(armed: true);
            Mover(w, at + new Vector3(20f, 0f, 0f));
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            Assert.Equal(drops ? UnderFirePhase.Down : UnderFirePhase.Moving, Reflex(w).Phase);
        }

        /// <summary>
        /// ⭐⭐ AQ96 A + B — a soldier who set off unthreatened (upright, the order's 2 m/s) crouches and rushes when a threat appears MID-MOVE,
        /// and the play's move is the same move (its instance unchanged). 🔴 Red before: the gait and the pace were fixed at issue (CE-2319).
        /// ✅ Red-proof: the threat re-check removed from <c>UnderFire.Step</c> ⇒ he stays upright at 2 ⇒ red.
        /// </summary>
        [Fact]
        public void AQ96_AThreatMidMove_CrouchesHim_AndRushes_TheSameMove()
        {
            var w = new World();
            Mover(w, new Vector3(50f, 0f, 0f));
            uint instance = w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId;
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Stance(w));
            Assert.Equal(2f, Intent(w).TargetSpeed);

            w.Contact(armed: true);
            StepAt(w, 10.0);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));
            Assert.Equal(UnderFire.RushSpeed, Intent(w).TargetSpeed);
            Assert.Equal(instance, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActionInstanceId);
            Assert.Equal(Fbt.NodeStatus.Running, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).Status);
        }

        /// <summary>
        /// ⭐⭐ AQ96 C + C2 — a near miss in the open DROPS him: prone, the move halted, and the move's executor keeps the play Running even
        /// when the halted intent reports a result. While rounds keep coming he stays down; 3 s without one ⇒ he side-steps 1.5 m prone
        /// (never up where he dropped), then rises crouched and rushes on to the play's point. ✅ Red-proof: the executor's hold check
        /// removed ⇒ the halted intent's "arrived" ends the play's move ⇒ red.
        /// </summary>
        [Fact]
        public void AQ96_ANearMissInTheOpen_DropsHim_HeStaysDownUnderFire_ThenShiftsAndRises()
        {
            var w = new World();
            var move = Mover(w, new Vector3(50f, 0f, 0f));
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationMode.None, Intent(w).Mode);
            Assert.Equal(Intent(w).IntentId, Reflex(w).HoldIntentId);

            // the halted intent "arrives" (the muscle reports on it): the play's move does not end
            if (!w.Repo.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(w.Unit))
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationStatus());
            w.Repo.SetComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = Intent(w).IntentId, Result = Fdp.Toolkit.Navigation.NavigationResult.Arrived });
            ref var ch = ref w.Repo.GetComponentRW<LocomotionChannel>(w.Unit);
            new Fdp.Toolkit.Navigation.Executors.MoveToExecutor().Execute(w.Unit, ref ch, w.Repo, 0.016f);
            Assert.Equal(Fbt.NodeStatus.Running, ch.Status);

            // ⭐ CE-2593 — his play sends its move AGAIN while he is down (the issue asks the move's crouch): he is halted and stays PRONE.
            //   🔴 Red-proof: the Down phase's stance request removed ⇒ crouched ⇒ red
            Assert.True(LocomotionMoveTo.Issue(w.Repo, w.Unit, move.Destination, 2f, 1f, MoveGait.Tactical));
            new Fdp.Toolkit.Navigation.Executors.MoveToExecutor().OnEnter(w.Unit, ref w.Repo.GetComponentRW<LocomotionChannel>(w.Unit), w.Repo);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));   // what the issue asked
            StepAt(w, 21.0);
            Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationMode.None, Intent(w).Mode);

            // still under fire: a round every 2 s keeps him down
            ShotAt(w, 22.0);
            StepAt(w, 22.5);
            ShotAt(w, 24.0);
            StepAt(w, 25.0);
            Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);

            // 3 s without one: the side step, prone, across his line of advance
            StepAt(w, 27.1);
            Assert.Equal(UnderFirePhase.Shifting, Reflex(w).Phase);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            var step = Reflex(w).SubTarget;
            Assert.Equal(UnderFire.ShiftMetres, MathF.Abs(step.Y), 3);
            Assert.Equal(0f, step.X, 3);

            // there: up, crouched, on to the play's point at the rush speed — the move's own intent again
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = step;
            StepAt(w, 28.5);
            Assert.Equal(UnderFirePhase.Moving, Reflex(w).Phase);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));
            Assert.Equal<System.Numerics.Vector3>(move.Destination, Intent(w).FinalDestination);
            Assert.Equal(UnderFire.RushSpeed, Intent(w).TargetSpeed);
            Assert.Equal(0u, Reflex(w).HoldIntentId);

            // and not down again straight away: one rush first
            ShotAt(w, 29.0);
            StepAt(w, 29.1);
            Assert.Equal(UnderFirePhase.Moving, Reflex(w).Phase);
        }

        /// <summary>
        /// ⭐ AQ96 C3 — in a squad, his half COVERED by the other half's fire: he rises even with rounds still coming (that is what covering
        /// fire is for); alone, the same fire keeps him down. ✅ Red-proof: the covered test removed ⇒ he stays down ⇒ red.
        /// </summary>
        [Fact]
        public void AQ96_CoveredByHisHalf_HeRisesUnderFire_AloneHeStaysDown()
        {
            var w = new World();
            Mover(w, new Vector3(50f, 0f, 0f));
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            ShotAt(w, 21.0);
            StepAt(w, 21.1);
            Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);   // alone: still down

            UnderFire.MarkCovered(w.Repo, w.Unit, 21.2);
            ShotAt(w, 21.3);
            StepAt(w, 21.4);
            Assert.Equal(UnderFirePhase.Shifting, Reflex(w).Phase);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2343</c> (R-2066 C) — he drops short of his post, crawls to the cover point near him (a berm's safe face, facing the
        /// enemy to the north) and, when the fire lapses, does NOT rise and walk back to a post just past the berm in the enemy's view: the
        /// move ends at his cover, crouched. 📌 Live on <c>pc-defend-house</c>: crawl round the corner to safety, up, back, down — again.
        /// The control: a destination on his side of the cover ⇒ the side step and the rise as before. ✅ Red-proof: the
        /// <c>Exposed</c> check dropped ⇒ he shifts and rises back toward the post.
        /// </summary>
        [Fact]
        public unsafe void CE2343_AfterACrawlToCover_HeDoesNotRiseBackIntoTheEnemysView()
        {
            World Crawled(Vector3 post)
            {
                var w = new World();
                w.Repo.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
                {
                    new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 2f, PositionY = 2.25f, DirectionX = 0f, DirectionY = 1f, Quality = 1f, StanceHeight = 1 },
                }));
                w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;   // the enemy, north
                Mover(w, post);
                ShotAt(w, 20.0);
                StepAt(w, 20.1);
                StepAt(w, 20.2);
                Assert.Equal(UnderFirePhase.Crawling, Reflex(w).Phase);
                w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(2f, 2.25f, 0f);
                StepAt(w, 21.0);
                Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);
                StepAt(w, 23.2);   // 3 s without a round
                return w;
            }

            var w = Crawled(new Vector3(0f, 6f, 0f));   // the post: past the berm, in the enemy's view
            Assert.Equal(UnderFirePhase.Moving, Reflex(w).Phase);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(2f, 2.25f, 0f), Intent(w).FinalDestination);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance(w));

            var c = Crawled(new Vector3(6f, 0f, 0f));   // the post: on his side of it
            Assert.Equal(UnderFirePhase.Shifting, Reflex(c).Phase);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2363</c> (AQ102 R2-3) — pinned in the open under steady fire with no cover near, he does not lie on one spot: after a
        /// seeded 6–12 s down he scoots 2–4 m square to the line to his shooter (north ⇒ along x), down again there, and the next scoot goes
        /// the other way. 🔒 User: <i>"each of them would fire a few shots and then take a pause and move to a different spot. In the open
        /// area, that means the guy would be crawling"</i>. ✅ Red-proof: the scoot branch removed ⇒ he stays Down ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE2363_PinnedInTheOpen_HeScootsSideways_OnAlternatingSides()
        {
            var w = new World();
            w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;   // the shooter, north
            Mover(w, new Vector3(0f, 50f, 0f));
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);

            double ScootDue(out float side)
            {
                double down = Reflex(w).DownSince, after = UnderFire.ScootAfter(w.Unit, down);
                Assert.InRange(after, UnderFire.ScootAfterMinSeconds, UnderFire.ScootAfterMaxSeconds);
                for (double t = down + 0.5; t < down + after - 0.05; t += 0.5)   // a round every half second: still down, no scoot yet
                {
                    ShotAt(w, t);
                    StepAt(w, t + 0.01);
                    Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);
                }
                ShotAt(w, down + after);
                StepAt(w, down + after + 0.01);
                Assert.Equal(UnderFirePhase.Scooting, Reflex(w).Phase);
                Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
                var at = w.Repo.GetComponentRO<SimTransform>(w.Unit).Position;
                var off = Reflex(w).SubTarget - at;
                var toShooter = Vector3.Normalize(new Vector3(0f, 100f, 0f) - at);
                Assert.Equal(0f, Vector3.Dot(off, toShooter), 3);                    // square to the line to the shooter
                Assert.InRange(off.Length(), UnderFire.ScootMinMetres, UnderFire.ScootMaxMetres);
                Assert.Equal<System.Numerics.Vector3>(Reflex(w).SubTarget, Intent(w).FinalDestination);
                side = MathF.Sign(off.X);
                // there: down again, his play's move still in hand
                w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = Reflex(w).SubTarget;
                ShotAt(w, down + after + 0.5);
                StepAt(w, down + after + 0.6);
                Assert.Equal(UnderFirePhase.Down, Reflex(w).Phase);
                return down + after;
            }

            ScootDue(out float first);
            ScootDue(out float second);
            Assert.Equal(-first, second);
        }

        /// <summary>
        /// ⭐ <c>CE-2363</c> (AQ102 R2-3) — pinned 30 s with no friend within 30 m, his next move is a crawl to cover out to 30 m (20 m here,
        /// beyond the 10 m crawl); a friend 15 m off and he scoots instead. ✅ Red-proof: the widened search removed ⇒ he only scoots ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE2363_PinnedAloneThirtySeconds_CrawlsToCoverOutTo30m_WithAFriendNearHeScoots()
        {
            World Pinned(bool friend, out double crawlAt)
            {
                var w = new World();
                w.Repo.SetSingletonManaged<Fdp.Toolkit.Spatial.Eqs.ICoverProvider>(new Fdp.Toolkit.Spatial.Eqs.ManualCoverProvider(new[]
                {
                    new Fdp.Toolkit.Spatial.Eqs.CoverPoint { PositionX = 20f, PositionY = 0f, DirectionX = 0f, DirectionY = 1f, Quality = 1f, StanceHeight = 1 },
                }));
                w.Repo.AddComponent(w.Unit, new EntityInfo { ForceId = ForceId.Friend });
                if (friend)
                {
                    var f = w.Repo.CreateEntity();
                    w.Repo.AddComponent(f, new EntityInfo { ForceId = ForceId.Friend });
                    w.Repo.AddComponent(f, new SimTransform { Position = new Vector3(-15f, 0f, 0f), Rotation = Quaternion.Identity });
                    w.Repo.AddComponent(f, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                }
                w.Contact(armed: true);
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
                mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;
                Mover(w, new Vector3(0f, 50f, 0f));
                ShotAt(w, 20.0);
                StepAt(w, 20.1);
                crawlAt = -1;
                for (double t = 20.5; t < 75.0; t += 0.5)
                {
                    ShotAt(w, t);
                    StepAt(w, t + 0.01);
                    var phase = Reflex(w).Phase;
                    if (phase == UnderFirePhase.Crawling) { crawlAt = t + 0.01; break; }
                    if (phase == UnderFirePhase.Scooting) w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = Reflex(w).SubTarget;
                }
                return w;
            }

            var alone = Pinned(friend: false, out double crawlAt);
            Assert.True(crawlAt >= 20.1 + UnderFire.AlonePinnedSeconds, $"crawled at {crawlAt}");
            Assert.Equal(new Vector3(20f, 0f, 0f), Reflex(alone).SubTarget);
            Assert.True(Reflex(alone).SubSeconds >= 18f / UnderFire.CrawlSpeed, $"{Reflex(alone).SubSeconds} s for the far crawl");
            Assert.True(Reflex(alone).Scoots > 0);   // he scooted while he waited

            var near = Pinned(friend: true, out double never);
            Assert.Equal(-1, never);
            Assert.True(Reflex(near).Scoots >= 3, $"{Reflex(near).Scoots} scoots");
        }

        // ── CE-2368 (AQ103, R-2074) — idle life: a stationary person shifts a little ─────────────────────────────────────────────

        /// <summary>A person standing (or lying) still at the origin with the SOP's idle choice: a stance, a move intent, the senses.</summary>
        private static void Idler(World w, Fdp.Toolkit.Tkb.Domain.StanceId stance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing,
                                  BehaviorOrigin origin = BehaviorOrigin.Sop, string behaviour = BehaviorNames.Idle)
        {
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = stance });
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationIntent());
            w.Repo.AddComponent(w.Unit, new RecentSenses());
            ref var task = ref w.Repo.GetComponentRW<BehaviorState>(w.Unit);
            task.ActiveBehaviorHash = BehaviorHash.FromName(behaviour);
            task.Origin = origin;
        }

        /// <summary>
        /// ⭐ AQ103 I (ui's ask, <c>NOTE_Ui_To_Behaviors_Idle_Gestures_Drawn</c>) — <c>IdleLookAbout</c> drives his REAL eyes: a slow scan ±60° about
        /// his facing on a free look channel, marked as the glance's; when the gesture ends the glance releases ITS look — and a look anyone
        /// else wrote is never touched. ✅ Red-proofs: the glance call removed ⇒ the channel stays empty; the ownership test removed ⇒ the
        /// other writer's look is replaced.
        /// </summary>
        [Fact]
        public unsafe void CE2368_IdleLookAbout_MovesHisRealEyes_AndReleasesOnlyItsOwnLook()
        {
            var w = new World();
            Idler(w);
            CanLook(w);
            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.IdleLookAbout);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 10.0);
            ref readonly var ch = ref w.Repo.GetComponentRO<LookAtChannel>(w.Unit);
            Assert.Equal(LookAtActionIds.LookAtPoint, ch.ActiveAction);
            Assert.Equal(Restlessness.GlanceInstance, ch.BehaviorInstanceId);
            var first = LookPoint(w);
            float off = AngleOff(LookAt.BearingTo(Vector3.Zero, first), LookAt.FacingBearing(Quaternion.Identity));
            Assert.InRange(off, 0f, Restlessness.GlanceHalfDegrees + 0.5f);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 10.0 + Restlessness.GlanceStepSeconds);
            Assert.NotEqual(first, LookPoint(w));                                                             // it scans

            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.None);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 20.0);
            Assert.Equal(LookAtActionIds.ReleaseLook, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).ActiveAction);   // its own look released

            Assert.True(LookRequest.AtPoint(w.Repo, w.Unit, new Vector3(0, 50, 0), behaviorInstance: 4242));        // a play's look
            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.IdleLookAbout);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 30.0);
            Assert.Equal(4242u, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).BehaviorInstanceId);                 // never taken over
            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.None);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 40.0);
            Assert.Equal(LookAtActionIds.LookAtPoint, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).ActiveAction);  // nor released
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3572</c> — the idle look-about never spins him: its scan is centred on his facing when it STARTED. The body is turned to each look the
        /// way the gait turns a standing man (CE-3252) — here set to face it outright, every frame — and the look stays within ±60° of where he first faced.
        /// 📌 uf-corner-fight: centred on the current facing, the look stayed 60° ahead of the body while it turned 190° in 3 s. 🔴 Red-proof: centre on the
        /// facing now ⇒ the look walks round him.
        /// </summary>
        [Fact]
        public void CE3572_IdleLookAbout_TheBodyFollowingTheLook_NeverSpinsHim()
        {
            var w = new World();
            Idler(w);
            CanLook(w);
            if (!w.Repo.HasComponent<Restless>(w.Unit)) w.Repo.AddComponent(w.Unit, new Restless());
            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.IdleLookAbout);
            float start = LookAt.FacingBearing(w.Repo.GetComponentRO<SimTransform>(w.Unit).Rotation);
            for (int i = 0; i < 600; i++)   // 10 s at 60 Hz: three fixations
            {
                Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 10.0 + i / 60.0);
                float look = LookAt.BearingTo(Vector3.Zero, LookPoint(w));
                Assert.True(AngleOff(look, start) <= Restlessness.GlanceHalfDegrees + 0.5f, $"frame {i}: the look {look:F0}° is {AngleOff(look, start):F0}° off where he first faced ({start:F0}°)");
                // the body follows the look (the gait's standing turn, at its limit): face it
                float yaw = (90f - look) * MathF.PI / 180f;   // compass ° → ENU rad
                w.Repo.GetComponentRW<SimTransform>(w.Unit).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
            }
            Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, Fdp.Toolkit.Combat.GestureKind.None);
            Restlessness.Glance(w.Repo, w.Unit, Vector3.Zero, 30.0);
            Assert.Equal(0, w.Repo.GetComponentRO<Restless>(w.Unit).GlanceHeld);   // the next glance takes its own centre
        }

        private static Restless Settle(World w) => w.Repo.GetComponentRO<Restless>(w.Unit);

        /// <summary>His shift arrives (the muscle reports on the reflex's intent) and he stands where it went.</summary>
        private static void ShiftArrives(World w)
        {
            var to = Intent(w).FinalDestination;
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = to;
            if (!w.Repo.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(w.Unit))
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationStatus());
            w.Repo.SetComponent(w.Unit, new Fdp.Toolkit.Navigation.NavigationStatus { IntentId = Intent(w).IntentId, Result = Fdp.Toolkit.Navigation.NavigationResult.Arrived });
        }

        private static void IdleAt(World w, double t)
        {
            w.Repo.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.016f, TimeScale = 1f });
            Restlessness.Step(w.Repo, w.Unit, t);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2368</c> (AQ103 A/C) — a soldier on the SOP's idle choice, still 6 s, takes a 0.5–2 m step (his own intent, the play's
        /// channel untouched), then waits a seeded 8–20 s for the next — and across many shifts never strays past 3 m from where he settled.
        /// 🔒 User: <i>"Any entity which is just standing doing nothing is feeling weird … it should move a little bit here and there"</i>.
        /// ✅ Red-proof: the shift removed ⇒ no intent is written ⇒ red.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-2605</c> — an idle soldier RIDING a moving room (<c>Aboard</c> a frame: a train car, a lift) takes no idle step: the step is planned on
        /// the ground's mesh, which does not know the frame, and led a rider out through a stopped car's open door (📐 ui's T17, 1.9 m at 9.2 s). Off the
        /// frame he steps again. ✅ Red-proof: the Aboard hold removed ⇒ a shift intent is written ⇒ red.
        /// </summary>
        [Fact]
        public void CE2605_AnIdleSoldierRidingAMovingRoom_TakesNoIdleStep_OffItHeStepsAgain()
        {
            var w = new World();
            Idler(w);
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>()) w.Repo.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Terrain.Aboard { Local = new System.Numerics.Vector3(1f, 0f, 0f) });
            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            IdleAt(w, Restlessness.StillSeconds + 0.1);
            IdleAt(w, Restlessness.StillSeconds + 30.0);
            Assert.Equal(before, Intent(w).IntentId);                       // ★ aboard: no step
            Assert.Equal(0, Settle(w).Moving);
            w.Repo.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(w.Unit);
            IdleAt(w, Restlessness.StillSeconds + 30.0 + Restlessness.HeldRecheckSeconds + 0.1);
            Assert.NotEqual(before, Intent(w).IntentId);                    // off the frame: idle life again
        }

        /// <summary>⭐⭐ <c>CE-18132</c> — a man treating another, on the phone or with his hands up takes no idle step (📌 lc-showcase-square: a first aider stepped out of reach every 6 s and never finished);
        /// one holding a sign still shifts. 🔴 Red-proof: the Busy hold removed ⇒ the first three rows.</summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.Treating, false)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.PhoneCall, false)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.HandsUp, false)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.HoldSign, true)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.Talking, false)]   // ⭐ CE-13405
        [InlineData(Fdp.Toolkit.Combat.GestureKind.Pointing, false)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.Yelling, false)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.Sitting, false)]   // ⭐ CE-13406
        [InlineData(Fdp.Toolkit.Combat.GestureKind.SittingTalking, false)]
        public void CE18132_AManBusyWithHisHands_TakesNoIdleStep(Fdp.Toolkit.Combat.GestureKind act, bool steps)
        {
            var w = new World();
            Idler(w);
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Demeanour>()) w.Repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(w.Repo, w.Unit, act));
            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            for (double t = 1; t < 40; t += 1) IdleAt(w, t);
            Assert.Equal(steps, before != Intent(w).IntentId);
        }

        /// <summary>⭐ <c>CE-13405</c> — a man listening (no gesture, but he attends to somebody) takes no idle step either. 🔴 Red-proof: the partner hold removed.</summary>
        [Fact]
        public void CE13405_AListener_TakesNoIdleStep()
        {
            var w = new World();
            Idler(w);
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Partner>()) w.Repo.RegisterComponent<Fdp.Toolkit.Civilians.Partner>();
            Assert.True(Fdp.Toolkit.Civilians.Partners.Set(w.Repo, w.Unit, w.Repo.CreateEntity()));
            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            for (double t = 1; t < 40; t += 1) IdleAt(w, t);
            Assert.Equal(before, Intent(w).IntentId);
        }

        /// <summary>⭐⭐ <c>CE-18131</c> — a wounded man takes no idle step (📌 ir-incident-medics: he stepped away from every medic who came); healed, he does again.
        /// 🔴 Red-proof: <c>RestlessHolds.Hurt</c> answers false ⇒ a step is written.</summary>
        [Fact]
        public void CE18131_AWoundedMan_TakesNoIdleStep()
        {
            var w = new World();
            Idler(w);
            w.Arm(0.45f);
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>()) w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            Assert.Equal(Fdp.Toolkit.Combat.InjuryState.Wounded, Fdp.Toolkit.Combat.Injury.StateOf(w.Repo, w.Unit));
            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            for (double t = 1; t < 60; t += 1) IdleAt(w, t);
            Assert.Equal(before, Intent(w).IntentId);
            w.SetHealth(1f);
            for (double t = 60; t < 90; t += 1) IdleAt(w, t);
            Assert.NotEqual(before, Intent(w).IntentId);
        }

        /// <summary>
        /// ⭐ <c>CE-16031</c> — an idle soldier standing BESIDE a bus (its side 0.2 m from him) goes on taking idle steps, and none of them ends inside it. 📐 bus-stand-and-sit: just out of the bus, he stepped
        /// back in through its open door. 🔴 Red-proof: the vehicle not looked at ⇒ a step into the bus.
        /// </summary>
        [Fact]
        public void CE16031_AnIdleSoldierBesideABus_NeverStepsIntoIt()
        {
            var w = new World();
            Idler(w);
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            w.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[]}", "beside", assets));
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FramedBuilding>()) w.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            var bus = w.Repo.CreateEntity();
            w.Repo.AddComponent(bus, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("bus-saloon") });
            w.Repo.AddComponent(bus, new SimTransform { Position = new System.Numerics.Vector3(0f, 1.45f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            uint last = Intent(w).IntentId;
            int steps = 0;
            for (double t = 0; t < 900; t += 0.5)
            {
                IdleAt(w, t);
                if (Intent(w).IntentId == last) continue;
                last = Intent(w).IntentId;
                steps++;
                var to = (System.Numerics.Vector3)Intent(w).FinalDestination;
                Assert.False(to.Y > 0f && to.Y < 2.9f && System.Math.Abs(to.X) < 5.7f, $"step {steps} at {t} s ends in the bus: {to}");
            }
            Assert.True(steps > 5, $"he stands like a statue beside it: {steps} steps in 15 minutes");
        }

        [Fact]
        public void CE2368_AnIdleSoldier_StepsALittle_NowAndThen_AndNeverStraysPast3m()
        {
            var w = new World();
            Idler(w);
            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            IdleAt(w, Restlessness.StillSeconds - 0.1);
            Assert.Equal(before, Intent(w).IntentId);                       // not before he has been still a while
            IdleAt(w, Restlessness.StillSeconds + 0.1);
            Assert.NotEqual(before, Intent(w).IntentId);
            Assert.Equal(Settle(w).HoldIntentId, Intent(w).IntentId);       // the reflex's own intent
            Assert.InRange(((System.Numerics.Vector3)Intent(w).FinalDestination).Length(), Restlessness.StepMinMetres - 1e-3f, Restlessness.StepMaxMetres + 1e-3f);
            Assert.Equal(0, w.Repo.GetComponentRO<LocomotionChannel>(w.Unit).ActiveAction);   // the play's channel untouched

            double t = Restlessness.StillSeconds + 0.2;
            for (int shift = 0; shift < 12; shift++)
            {
                ShiftArrives(w);
                IdleAt(w, t);
                var r = Settle(w);
                Assert.Equal(0, r.Moving);
                double wait = r.NextAt - t;
                Assert.InRange(wait, Restlessness.StandMinSeconds, Restlessness.StandMaxSeconds);
                IdleAt(w, r.NextAt + 0.01);
                Assert.Equal(1, Settle(w).Moving);
                Assert.True(((System.Numerics.Vector3)Intent(w).FinalDestination).Length() <= Restlessness.TetherMetres + 1e-3f,
                            $"shift {shift} to {Intent(w).FinalDestination}, past the 3 m tether");
                t = r.NextAt + 0.02;
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2368</c> (AQ103 B) — the ONE stay-still rule: each hold keeps him still; the SOP's own idle choice does not (the default).
        /// ✅ Red-proof: each clause of <see cref="RestlessHolds.Holds"/> dropped in turn ⇒ its row goes red.
        /// </summary>
        [Theory]
        [InlineData("default", RestlessHold.None)]
        [InlineData("ordered hold", RestlessHold.OrderedToStay)]
        [InlineData("dead", RestlessHold.Down)]
        [InlineData("possessed", RestlessHold.Possessed)]
        [InlineData("ambush", RestlessHold.HiddenOnPurpose)]
        [InlineData("aiming", RestlessHold.WeaponUp)]
        [InlineData("on a move", RestlessHold.Moving)]
        [InlineData("on an upright move", RestlessHold.Moving)]
        [InlineData("sentry", RestlessHold.OrderedToStay)]
        [InlineData("inert sop", RestlessHold.HiddenOnPurpose)]   // ⭐ smoke B-1 — InertSop, the explicit "no response" (df-lone-soldier-reflex: stepped 1–2 m west at 8 s)
        public void CE2368_TheStayStillRule_EachHoldKeepsHimStill_TheDefaultDoesNot(string why, RestlessHold expected)
        {
            var w = new World();
            switch (why)
            {
                case "ordered hold": Idler(w, origin: BehaviorOrigin.Superior); break;
                case "possessed": Idler(w, origin: BehaviorOrigin.Possession); break;
                case "ambush": Idler(w, behaviour: BehaviorNames.Ambush, origin: BehaviorOrigin.Superior); break;
                case "sentry": Idler(w, behaviour: "Sentry", origin: BehaviorOrigin.Sop); break;
                default: Idler(w); break;
            }
            if (why == "dead") { w.Arm(); w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(w.Unit).Current = 0f; }
            if (why == "inert sop")
            {
                if (!w.Repo.IsComponentTypeRegistered<SopState>()) w.Repo.RegisterComponent<SopState>();
                var sop = new SopState { SopHash = BehaviorHash.FromName(BehaviorNames.InertSop) };
                if (w.Repo.HasComponent<SopState>(w.Unit)) w.Repo.SetComponent(w.Unit, sop); else w.Repo.AddComponent(w.Unit, sop);
            }
            if (why == "aiming")
            {
                if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
                w.Repo.AddComponent(w.Unit, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed });
            }
            if (why == "on a move") Mover(w, new Vector3(30f, 0f, 0f));
            if (why == "on an upright move") Mover(w, new Vector3(30f, 0f, 0f), gait: MoveGait.Upright);   // the channel alone (the reflex keeps no upright move)
            Assert.Equal(expected, RestlessHolds.Holds(w.Repo, w.Unit));

            IdleAt(w, 0.0);
            uint before = Intent(w).IntentId;
            IdleAt(w, Restlessness.StillSeconds + 0.1);
            Assert.Equal(expected == RestlessHold.None, Intent(w).IntentId != before);
        }

        /// <summary>
        /// ⭐ <c>CE-2368</c> (AQ103 C/D) — lying calm he crawls 0.5–1.5 m; lying UNDER FIRE he scoots 2–4 m square to the shooter (R2-3's rule),
        /// even with his weapon up (the pinned man's scoot is made firing). ✅ Red-proof: the under-fire branch dropped ⇒ a calm crawl ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE2368_LyingHeCrawls_UnderFireHeScootsSquareToTheShooter()
        {
            var calm = new World();
            Idler(calm, Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
            IdleAt(calm, 0.0);
            IdleAt(calm, Restlessness.StillSeconds + 0.1);
            Assert.InRange(((System.Numerics.Vector3)Intent(calm).FinalDestination).Length(), Restlessness.CrawlMinMetres - 1e-3f, Restlessness.CrawlMaxMetres + 1e-3f);

            var shot = new World();
            Idler(shot, Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
            shot.Contact(armed: true);
            ref var mem = ref shot.Repo.GetComponentRW<TargetMemory>(shot.Unit);
            mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;   // the shooter, north
            if (!shot.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) shot.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            shot.Repo.AddComponent(shot.Unit, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed });
            IdleAt(shot, 0.0);
            ShotAt(shot, Restlessness.StillSeconds);
            IdleAt(shot, Restlessness.StillSeconds + 0.1);
            var to = Intent(shot).FinalDestination;
            Assert.Equal(0f, to.Y, 3);                                     // square to the line to the shooter
            Assert.InRange(MathF.Abs(to.X), UnderFire.ScootMinMetres, UnderFire.ScootMaxMetres);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2368</c> (AQ103 I) — a relaxed man with nothing to do shows an IDLE gesture (the flag the IG animates: smoking, shifting
        /// weight…) within the first minute, holds it a while, and a round near him clears it within a second; a gesture his BEHAVIOUR set
        /// (hands up) is never touched. 🔒 User: <i>"This might need some flag that the IG can run an animation in such a case"</i>.
        /// ✅ Red-proof: the calm test dropped ⇒ the idle gesture survives the near miss ⇒ red.
        /// </summary>
        [Fact]
        public void CE2368_ARelaxedIdleMan_ShowsAnIdleGesture_AThreatClearsIt_AnActIsNeverTouched()
        {
            var w = new World();
            Idler(w);
            double t = 0, shownAt = -1;
            for (; t < 60.0; t += 0.5)
            {
                IdleAt(w, t);
                if (Fdp.Toolkit.Combat.Gestures.IsIdle(Fdp.Toolkit.Combat.Gestures.Of(w.Repo, w.Unit))) { shownAt = t; break; }
            }
            Assert.True(shownAt >= 0, "no idle gesture within a minute of idling");
            ShotAt(w, t + 0.5);
            IdleAt(w, t + 0.6);
            IdleAt(w, t + 1.7);
            Assert.Equal(Fdp.Toolkit.Combat.GestureKind.None, Fdp.Toolkit.Combat.Gestures.Of(w.Repo, w.Unit));

            // ⭐ a CIVILIAN is calm by his own fear, not by the armed men he sees (📐 live: soldiers beside him read as hostiles seen)
            var civ = new World();
            Idler(civ, origin: BehaviorOrigin.Superior);
            if (!civ.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) civ.Repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            civ.Repo.AddComponent(civ.Unit, new Fdp.Toolkit.Civilians.CivilianState());
            civ.Contact(armed: true);
            bool shown = false;
            for (double s = 0; s < 60.0 && !shown; s += 0.5) { IdleAt(civ, s); shown = Fdp.Toolkit.Combat.Gestures.IsIdle(Fdp.Toolkit.Combat.Gestures.Of(civ.Repo, civ.Unit)); }
            Assert.True(shown, "a calm civilian waiting beside armed men shows no idle gesture");

            // ⭐ a man merely STILL inside another play (a protester resting between his fists) is not idle: no idle gesture
            var busy = new World();
            Idler(busy, behaviour: BehaviorNames.CombatPosture);
            for (double s = 0; s < 90.0; s += 0.5) IdleAt(busy, s);
            Assert.Equal(Fdp.Toolkit.Combat.GestureKind.None, Fdp.Toolkit.Combat.Gestures.Of(busy.Repo, busy.Unit));

            var act = new World();
            Idler(act);
            Fdp.Toolkit.Combat.Gestures.Set(act.Repo, act.Unit, Fdp.Toolkit.Combat.GestureKind.HandsUp);
            for (double s = 0; s < 90.0; s += 0.5) IdleAt(act, s);
            Assert.Equal(Fdp.Toolkit.Combat.GestureKind.HandsUp, Fdp.Toolkit.Combat.Gestures.Of(act.Repo, act.Unit));
        }

        /// <summary>
        /// ⭐ <c>CE-2368</c> — lying under steady fire his scoots (2–4 m, sides alternating) would drift him off; the 3 m tether holds every one of
        /// them. ✅ Red-proof: the clamp dropped ⇒ a scoot ends past 3 m ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE2368_PinnedHisScootsStayWithin3mOfWhereHeSettled()
        {
            var w = new World();
            Idler(w, Fdp.Toolkit.Tkb.Domain.StanceId.Prone);
            w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 0f; mem.PositionsY[0] = 100f;
            IdleAt(w, 0.0);
            double t = 0.0;
            for (int scoot = 0; scoot < 20; scoot++)
            {
                for (int i = 0; i < 30 && Settle(w).Moving == 0; i++) { t += 0.5; ShotAt(w, t); IdleAt(w, t + 0.01); }
                Assert.Equal(1, Settle(w).Moving);
                var to = Intent(w).FinalDestination;
                Assert.True(new Vector2(to.X, to.Y).Length() <= Restlessness.TetherMetres + 1e-3f, $"scoot {scoot} to {to}, past the 3 m tether");
                ShiftArrives(w);
                t += 0.5; ShotAt(w, t); IdleAt(w, t + 0.01);
            }
        }

        /// <summary>⭐ <c>CE-2368</c> — moved by anything else (a play's move, a push), he settles anew where he stands: the tether follows him,
        /// and the 6 s of stillness start again.</summary>
        [Fact]
        public void CE2368_MovedByAnythingElse_HeSettlesAnew()
        {
            var w = new World();
            Idler(w);
            IdleAt(w, 0.0);
            w.Repo.GetComponentRW<SimTransform>(w.Unit).Position = new Vector3(20f, 0f, 0f);
            IdleAt(w, 3.0);
            Assert.Equal(new Vector3(20f, 0f, 0f), Settle(w).Anchor);
            uint before = Intent(w).IntentId;
            IdleAt(w, 3.0 + Restlessness.StillSeconds - 0.1);
            Assert.Equal(before, Intent(w).IntentId);
        }

        /// <summary>AQ96 C — no drop while arriving at his point (within 3 m — he is getting into his cover), and a civilian's upright run
        /// is never kept by the reflex.</summary>
        [Fact]
        public void AQ96_NoDropWhenArriving_AndAnUprightRunIsNotKept()
        {
            var w = new World();
            Mover(w, new Vector3(2f, 0f, 0f));
            ShotAt(w, 20.0);
            StepAt(w, 20.1);
            Assert.Equal(UnderFirePhase.Moving, Reflex(w).Phase);

            var c = new World();
            Mover(c, new Vector3(50f, 0f, 0f), gait: MoveGait.Upright);
            Assert.False(c.Repo.HasComponent<UnderFireMove>(c.Unit));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2318</c> (Injury States I4) — A MAN DOWN IS NO THREAT AND NO TARGET. An enemy who is incapacitated (alive, bleeding,
        /// below the band) is dropped as the top threat even while he is the CURRENT one and nothing else scores — the case live, where
        /// soldiers kept firing at a man lying wounded — and a mover no longer crouches for him. Wounded he is still fought.
        /// ✅ Red-proof: <c>Engageable</c> back to <c>CombatLife.IsAlive</c> ⇒ he stays the threat ⇒ red.
        /// </summary>
        [Fact]
        public void CE2318_AnIncapacitatedEnemy_IsNoLongerTheThreat_NorAThreatToMoveFrom()
        {
            var w = new World();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>())
                w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            var enemy = w.Contact(armed: true);
            w.Repo.AddComponent(enemy, new Fdp.Toolkit.Combat.Components.Health { Current = 20f, Max = 100f });   // below 0.3: down
            w.Repo.AddComponent(enemy, Fdp.Toolkit.Combat.Translators.InjuryTkbTranslator.Thresholds(new Fdp.Toolkit.Tkb.Domain.InjuryDefDto()));

            Assert.True(Fdp.Toolkit.Combat.CombatLife.IsAlive(w.Repo, enemy));                          // alive — he bleeds
            Assert.False(EqsTacticsNodes.TopThreat(w.Repo, w.Unit, enemy, out _));                        // but not the threat
            Assert.True(LocomotionMoveTo.Issue(w.Repo, w.Unit, new Vector3(10f, 0f, 0f), 3f, 1f, MoveGait.Tactical));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing,
                w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Unit).TargetStance);

            w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 50f;            // wounded: still a fighter
            Assert.True(EqsTacticsNodes.TopThreat(w.Repo, w.Unit, enemy, out var threat));
            Assert.Equal(enemy, threat);
        }

        // ── ⭐ CE-2297 LD-3 — who points the eyes (docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md §3.3a) ─────────────────

        private static void CanLook(World w)
        {
            if (!w.Repo.IsComponentTypeRegistered<LookAtChannel>()) w.Repo.RegisterComponent<LookAtChannel>();
            w.Repo.AddComponent(w.Unit, new LookAtChannel());
            if (!w.Repo.HasComponent<SimTransform>(w.Unit))
                w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        }

        private static unsafe Vector3 LookPoint(World w)
        {
            ref readonly var ch = ref w.Repo.GetComponentRO<LookAtChannel>(w.Unit);
            Assert.Equal(LookAtActionIds.LookAtPoint, ch.ActiveAction);
            LookAtPointParams p;
            fixed (byte* src = ch.Params) p = *(LookAtPointParams*)src;
            return new Vector3(p.WorldPointX, p.WorldPointY, p.WorldPointZ);
        }

        private static float AngleOff(float a, float b) => MathF.Abs(((a - b) % 360f + 540f) % 360f - 180f);

        /// <summary>⭐ The compass and the scan: 0 = north (+Y), clockwise; five fixations across ±half, ping-pong, each held a step.</summary>
        [Fact]
        public void CE2297_TheScan_FiveFixations_PingPong_OnTheCompass()
        {
            Assert.Equal(90f, LookAt.BearingTo(Vector3.Zero, new Vector3(10, 0, 0)), 3);
            Assert.Equal(180f, LookAt.BearingTo(Vector3.Zero, new Vector3(0, -10, 0)), 3);
            var p = LookAt.PointAt(Vector3.Zero, 90f, 100f);
            Assert.Equal(100f, p.X, 3);
            Assert.Equal(0f, p.Y, 3);
            Assert.Equal(90f, LookAt.FacingBearing(Quaternion.Identity), 3);               // the body's forward is +X ⇒ east
            float[] expected = { 60, 75, 90, 105, 120, 105, 90, 75, 60 };
            for (int k = 0; k < expected.Length; k++)
                Assert.Equal(expected[k], LookAt.ScanBearing(90f, 30f, 2f, k * 2.0 + 0.5), 3);
        }

        /// <summary>⭐⭐ LD-3 in the posture every holding man runs: a threat takes his eyes (the channel follows the entity, this run
        /// stamped on it). ✅ Red-proof: the Look node removed from CombatPosture's decide Parallel ⇒ the channel stays empty.</summary>
        [Fact]
        public unsafe void CE2297_CombatPosture_LooksAtItsTopThreat()
        {
            var w = new World();
            w.Arm();
            CanLook(w);
            var enemy = w.Contact(armed: true);
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);
            ref readonly var ch = ref w.Repo.GetComponentRO<LookAtChannel>(w.Unit);
            Assert.Equal(LookAtActionIds.LookAtEntity, ch.ActiveAction);
            Assert.Equal(w.Repo.GetComponentRO<BehaviorState>(w.Unit).InstanceId, ch.BehaviorInstanceId);
            Assert.Equal((uint)enemy.Index, Unsafe.As<byte, LookAtEntityParams>(ref Unsafe.AsRef(in ch.Params[0])).TargetEntityId);
        }

        /// <summary>⭐ LD-3b / LD-3c — with no threat his SECTOR points his eyes: the watch bearing, stepped across ±30°; with no sector
        /// either, a look this run wrote is released. ✅ Red-proof: the scan step removed ⇒ the point never moves.</summary>
        [Fact]
        public void CE2297_NoThreat_TheSectorPointsTheEyes_Scanning_ThenReleased()
        {
            var w = new World();
            w.Arm();
            CanLook(w);
            Assert.True(Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem.Apply(w.Repo, new Fdp.Toolkit.Behavior.Components.SetEngagementAreaEvent
                { Entity = w.Unit, Origin = BehaviorOrigin.Superior, WatchSet = 1, WatchBearing = 90f }));
            w.Order("CombatPosture", Objective);
            for (int i = 0; i < 4; i++) w.Tick();
            var first = LookPoint(w);
            Assert.InRange(LookAt.BearingTo(Vector3.Zero, first), 60f - 0.5f, 120f + 0.5f);   // east, within ±30°
            for (int i = 0; i < 130; i++) w.Tick();                                          // > one 2 s step
            Assert.NotEqual(first, LookPoint(w));                                            // the scan moved on

            Assert.True(Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem.Apply(w.Repo, new Fdp.Toolkit.Behavior.Components.SetEngagementAreaEvent
                { Entity = w.Unit, Origin = BehaviorOrigin.Superior }));                    // withdrawn
            w.Tick();
            Assert.Equal(LookAtActionIds.ReleaseLook, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).ActiveAction);
        }

        /// <summary>LD-3d — a look another run wrote is NOT released by this one (a reaction's look stays its own).</summary>
        [Fact]
        public void CE2297_ALookAnotherRunWrote_IsNotReleased()
        {
            var w = new World();
            CanLook(w);
            Assert.True(LookRequest.AtPoint(w.Repo, w.Unit, new Vector3(0, 50, 0), behaviorInstance: 9999));
            var p = new LookParams();
            var ws = new LookNodeState { Source = LookChoice.Sector };
            Assert.Equal(LookChoice.Released, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 1.0));
            Assert.Equal(LookAtActionIds.LookAtPoint, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).ActiveAction);
        }

        /// <summary>LD-3b — SectorOnly: a threat elsewhere does not take a security man's eyes off his sector.</summary>
        [Fact]
        public void CE2297_SectorOnly_KeepsTheSector_WhenAThreatIsKnown()
        {
            var w = new World();
            w.Arm();
            CanLook(w);
            w.Contact(armed: true);
            Assert.True(Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem.Apply(w.Repo, new Fdp.Toolkit.Behavior.Components.SetEngagementAreaEvent
                { Entity = w.Unit, Origin = BehaviorOrigin.Superior, WatchSet = 1, WatchBearing = 0f }));
            var p = new LookParams { Mode = LookMode.SectorOnly, HalfWidth = 0.001f };
            var ws = new LookNodeState();
            Assert.Equal(LookChoice.Sector, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));
            var at = LookPoint(w);
            Assert.True(AngleOff(LookAt.BearingTo(Vector3.Zero, at), 0f) < 1f);   // north
        }

        /// <summary>⭐ LD-5 ④'s half on the brain — a shot HEARD behind him (an anonymous memory slot, which <c>TopThreat</c> never
        /// ranks) takes his eyes to the sound while it is fresh; once older than the window his order's bearing has them again.
        /// ✅ Red-proof: the heard source removed ⇒ he keeps looking north.</summary>
        [Fact]
        public unsafe void CE2297_AHeardShot_TurnsTheEyesToTheSound_WhileItIsFresh()
        {
            var w = new World();
            CanLook(w);
            w.Hear(0f, -50f, 5f);                                                           // behind him (south)
            w.Repo.GetComponentRW<TargetMemory>(w.Unit).LastSeenTick[0] = Fdp.Toolkit.Perception.PerceptionClock.Now(w.Repo);   // CE-3292: the step clock
            var p = new LookParams { BearingSet = 1, Bearing = 0f };                        // ordered to watch north
            var ws = new LookNodeState();
            Assert.Equal(LookChoice.Heard, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));
            Assert.True(AngleOff(LookAt.BearingTo(Vector3.Zero, LookPoint(w)), 180f) < 1f);
            var clock = w.Repo.GetSingletonUnmanaged<GlobalTime>();                          // the sound is old now (CE-3292: in sim steps)
            clock.FrameNumber += LookAt.HeardWindowTicks + 1;
            w.Repo.SetSingletonUnmanaged(clock);
            Assert.Equal(LookChoice.Bearing, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));
            Assert.True(AngleOff(LookAt.BearingTo(Vector3.Zero, LookPoint(w)), 0f) < 1f);
        }

        /// <summary>⭐ <c>CE-2528</c> — of two sounds still in the window his eyes take the NEWEST, not the first in memory order: an older shot
        /// to the south (slot 0), a newer one to the east (slot 1) ⇒ he looks east. 📐 pc-defend-house: the first-slot rule moved his look
        /// each time an older sound left the window — 154° → 110° → 79° → -27° with nothing new heard, nobody in sight.
        /// 🔴 Red-proof: the first-slot rule ⇒ he looks south.</summary>
        [Fact]
        public unsafe void CE2528_OfTwoHeardSounds_TheEyesTakeTheNewest()
        {
            var w = new World();
            CanLook(w);
            w.Hear(0f, -50f, 5f);                                                           // south — the older
            w.Hear(50f, 0f, 5f);                                                            // east — the newer
            var clock = w.Repo.GetSingletonUnmanaged<GlobalTime>();
            clock.FrameNumber = 10_000;
            w.Repo.SetSingletonUnmanaged(clock);
            uint now = Fdp.Toolkit.Perception.PerceptionClock.Now(w.Repo);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            Assert.Equal(2, mem.Count);
            mem.LastSeenTick[0] = now - 120;   // 2 s ago, still inside the window
            mem.LastSeenTick[1] = now - 10;
            var p = new LookParams { BearingSet = 1, Bearing = 0f };
            var ws = new LookNodeState();
            Assert.Equal(LookChoice.Heard, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));
            Assert.True(AngleOff(LookAt.BearingTo(Vector3.Zero, LookPoint(w)), 90f) < 1f, $"east, got {LookAt.BearingTo(Vector3.Zero, LookPoint(w)):F0}");
        }

        /// <summary>⭐ <c>CE-2356</c> (AQ102 C, R-2072) — a threat IN SIGHT is followed; once out of sight he is looked for where he is
        /// remembered, at the eyes of the stance he was seen in — never followed through the wall. 📌 User, 2026-10-23 (a defender's head
        /// tracked a player under the wall). 🔴 Red-proof: drop the InSightNow branch (always AtEntity) ⇒ the second half is red.</summary>
        [Fact]
        public unsafe void CE2356_AThreatOutOfSight_IsLookedForWhereRemembered_NotFollowed()
        {
            var w = new World();
            w.Arm();
            CanLook(w);
            var enemy = w.Contact(armed: true);
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.PositionsX[0] = 5f; mem.PositionsY[0] = 20f; mem.PositionsZ[0] = 0f;
            mem.SeenStance[0] = (byte)Fdp.Toolkit.Tkb.Domain.StanceId.Crouched + 1;
            mem.LastSeenTick[0] = 100;
            var p = new LookParams();
            var ws = new LookNodeState();
            w.Repo.SetSingleton(new GlobalTime { TotalTime = 2.0, FrameNumber = 110 });   // seen 10 ticks ago: in sight
            Assert.Equal(LookChoice.Threat, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 2.0));
            Assert.Equal(LookAtActionIds.LookAtEntity, w.Repo.GetComponentRO<LookAtChannel>(w.Unit).ActiveAction);
            w.Repo.SetSingleton(new GlobalTime { TotalTime = 5.0, FrameNumber = 300 });   // 200 ticks ago: out of sight
            Assert.Equal(LookChoice.Threat, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 5.0));
            Assert.Equal(new Vector3(5f, 20f, 1.0f), LookPoint(w));                       // the remembered spot, crouched eyes
            Assert.False(enemy.IsNull);
        }

        /// <summary>⭐ <c>CE-2356</c> (AQ102 B) — a post at an OPENING (window shape, frame) is one PeekAndFire fights from; a plain cover post
        /// and an unposted man are not. 🔴 Red-proof: return Success for any post ⇒ the cover-post half is red.</summary>
        [Fact]
        public void CE2356_AtOpeningPost_IsAWindowOrFramePost_NotACoverPost()
        {
            var w = new World();
            var window = new PeekAndFireParams();
            CombatPostureBehavior.Post(new Hrot.Map.Definitions.Behavior.CombatPosturePostJsonDto { Point = new Vector3(1, 2, 3), Radius = 4f, Window = true }, ref window);
            var cover = new PeekAndFireParams();
            CombatPostureBehavior.Post(new Hrot.Map.Definitions.Behavior.CombatPosturePostJsonDto { Point = new Vector3(1, 2, 0), Radius = 4f }, ref cover);
            var none = new PeekAndFireParams();
            Assert.Equal(Fbt.NodeStatus.Success, PostureNodes.AtOpeningPost(ref window, w.Unit, w.Repo));
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.AtOpeningPost(ref cover, w.Unit, w.Repo));
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.AtOpeningPost(ref none, w.Unit, w.Repo));
        }

        /// <summary>⭐ <c>CE-2366</c> A (R-2077) — the posted branch's guard: an opening post WITH something to fight; a cover post, or nothing
        /// to fight, is not it.</summary>
        [Fact]
        public void CE2366_PostedWithThreat_IsAnOpeningPostWithSomethingToFight()
        {
            var w = new World();
            var window = new PeekAndFireParams();
            CombatPostureBehavior.Post(new Hrot.Map.Definitions.Behavior.CombatPosturePostJsonDto { Point = new Vector3(1, 2, 3), Radius = 4f, Window = true }, ref window);
            var cover = new PeekAndFireParams();
            CombatPostureBehavior.Post(new Hrot.Map.Definitions.Behavior.CombatPosturePostJsonDto { Point = new Vector3(1, 2, 0), Radius = 4f }, ref cover);
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.PostedWithThreat(ref window, w.Unit, w.Repo));   // nothing to fight
            w.Contact(armed: true);
            Assert.Equal(Fbt.NodeStatus.Success, PostureNodes.PostedWithThreat(ref window, w.Unit, w.Repo));
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.PostedWithThreat(ref cover, w.Unit, w.Repo));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3463</c> (D-2l DA-80; 📐 live <c>ia-area-defend</c>) — a man at a FRAME post with NOTHING to fight leans out to watch
        /// (HoldWatch) whatever the posture decision chose: with no enemy its AdvanceAndAttack wins (≈ 1.0 against Hold's 0.38) and that branch
        /// never leans — the guard stood behind his wall, blind. The winner is forced to Advance; he leans. 🔴 Red-proof: the quiet frame
        /// branch removed ⇒ no lean. A plain WINDOW post (no frame) is not this branch (its quiet hold is the decision's, unchanged).
        /// </summary>
        [Fact]
        public unsafe void CE3463_AQuietFramePost_LeansOutToWatch_EvenWithAdvanceChosen()
        {
            var w = new World();
            w.Arm();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Lean>()) w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Lean>();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });   // at his frame point, facing east
            w.Order("CombatPosture", "{\"stay\":true,\"post\":{\"point\":[0,0,0],\"radius\":4,\"window\":true,\"frame\":true,"
                                     + "\"frameA\":[0,0,0],\"frameB\":[0,-1.7,0],\"opening\":[0.5,-0.85,0]}}");
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            for (int i = 0; i < 30; i++)
            {
                if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.AdvanceAndAttack;
                w.Tick();
            }
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.NotEqual(Fdp.Toolkit.Combat.LeanSide.LeanNone, Fdp.Toolkit.Combat.Leans.Of(w.Repo, w.Unit));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13417</c> — a quiet frame post whose man stands at the OTHER frame side, 1.7 m from his anchor, is ON his post and leans out to
        /// watch from where he is (both sides are "beside the frame", DA-80). 📐 ia-area-defend (traced): the occupy advance left the guard at frame A
        /// 1.7 m from his anchor B; "on his post" needed 1.5 m of the anchor, so the occupy branch held him there for the whole watch, unleaned, blind.
        /// 🔴 Red-proof: on-post measured from the anchor only ⇒ no lean.
        /// </summary>
        [Fact]
        public unsafe void CE13417_AQuietFramePost_AtTheOtherFrameSide_IsOnHisPost_AndLeansOut()
        {
            var w = new World();
            w.Arm();
            if (!w.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Lean>()) w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Lean>();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });   // at frame A, facing east
            w.Order("CombatPosture", "{\"stay\":true,\"post\":{\"point\":[0,-1.7,0],\"radius\":4,\"window\":true,\"frame\":true,"
                                     + "\"frameA\":[0,0,0],\"frameB\":[0,-1.7,0],\"opening\":[0.5,-0.85,0]}}");   // ⭐ his anchor is frame B
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            for (int i = 0; i < 30; i++)
            {
                if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.AdvanceAndAttack;
                w.Tick();
            }
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.NotEqual(Fdp.Toolkit.Combat.LeanSide.LeanNone, Fdp.Toolkit.Combat.Leans.Of(w.Repo, w.Unit));
        }

        /// <summary>
        /// ⭐⭐ D-13 (CE-4666, the prone half; Defend &amp; Attack §8f D-2n) — a man ON an OPEN post (his squad's dispersal spot: no cover in
        /// reach) lies PRONE there whatever the posture decision chose — quiet (Advance forced, which wins with no enemy) and with a threat (TakeCover
        /// forced). 🔴 Red-proof: the open branch removed ⇒ he never asks for prone. A plain cover post (not open) is not this branch.
        /// </summary>
        [Fact]
        public unsafe void D13_AManOnAnOpenPost_LiesProne_WhateverTheDecisionChooses()
        {
            var w = new World();
            w.Arm();
            w.Repo.AddComponent(w.Unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });   // on his post
            w.Repo.AddComponent(w.Unit, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());   // a body that can lie down (CE-2121)
            w.Order("CombatPosture", "{\"stay\":true,\"post\":{\"point\":[0,0,0],\"radius\":4,\"open\":true}}");
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            for (int i = 0; i < 30; i++)
            {
                if (w.TaskName == "CombatPosture") Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.AdvanceAndAttack;
                w.Tick();
            }
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            w.Contact(armed: true);
            for (int i = 0; i < 30; i++)
            {
                Block(w, hash)->Choice.Winner = (byte)Fdp.Toolkit.Utility.Posture.TakeCover;
                w.Tick();
            }
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, Stance(w));
            var cover = new PeekAndFireParams { Anchor = Vector3.Zero, AnchorRadius = 4f };
            Assert.Equal(Fbt.NodeStatus.Failure, PostureNodes.AtOpenPost(ref cover, w.Unit, w.Repo));
            cover.Open = 1;
            Assert.Equal(Fbt.NodeStatus.Success, PostureNodes.AtOpenPost(ref cover, w.Unit, w.Repo));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2366</c> A (R-2077; Peek and Fire §12.2) — a man POSTED at a window with a threat runs PeekAndFire WHATEVER the posture
        /// decision chose, and the decision changing its winner does not reset the cycle. 📐 Live <c>bt-window-duel</c>: each switch between
        /// TakeCover / Suppress / Advance reset it, and on Advance a posted man only stood at his post. The decision's winner is forced through
        /// each fighting option every half second; the node's working state (its peek counter, set by the test) survives every switch.
        /// 🔴 Red-proof: the posted branch removed ⇒ on Advance PeekAndFire does not run (its cover sensor is dropped) and the marker resets.
        /// </summary>
        [Fact]
        public unsafe void CE2366_APostedWindowMan_RunsOnePeekCycle_WhateverTheDecisionChooses()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: true);
            w.Order("CombatPosture", "{\"post\":{\"point\":[0,0,0],\"radius\":4,\"window\":true}}");
            for (int i = 0; i < 10; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.True(w.Registry.TryGetId("CombatPosture", out int hash));
            var b0 = Block(w, hash);
            Assert.True(b0->PeekState.CoverSensor.IsValid, "PeekAndFire runs: its cover sensor is up");
            b0->PeekState.PeeksPicked = 77;   // a marker only the node's own state carries
            foreach (var option in new[] { Fdp.Toolkit.Utility.Posture.AdvanceAndAttack, Fdp.Toolkit.Utility.Posture.Suppress, Fdp.Toolkit.Utility.Posture.TakeCover, Fdp.Toolkit.Utility.Posture.HoldProne, Fdp.Toolkit.Utility.Posture.AdvanceAndAttack })
                for (int i = 0; i < 30; i++)
                {
                    Block(w, hash)->Choice.Winner = (byte)option;   // the decision's winner, as ChooseOption leaves it
                    w.Tick();
                    var b = Block(w, hash);
                    Assert.True(b->PeekState.CoverSensor.IsValid, $"PeekAndFire still runs with {option} chosen");
                    Assert.Equal(77, b->PeekState.PeeksPicked);
                }
        }

        private static unsafe CombatPostureBehavior.CombatPostureBlackboard* Block(World w, int hash)
        {
            Assert.True(Fdp.Toolkit.Behavior.RootParamsAccess.TryGetBlockFor<CombatPostureBehavior.CombatPostureBlackboard>(w.Repo, w.Unit, hash, out var b));
            return b;
        }

        /// <summary>⭐ LD-3b — SHOT AT: with a threat in sight in front of him, a near miss turns his eyes to the sound of the shot behind
        /// him; without the near miss the seen threat keeps them. 📌 Found live in ld-sentry-surprise. ✅ Red-proof: the under-fire branch
        /// removed ⇒ he keeps looking at the threat.</summary>
        [Fact]
        public unsafe void CE2297_ShotAt_TheSoundOfTheShot_BeatsTheThreatInSight()
        {
            var w = new World();
            w.Arm();
            CanLook(w);
            var front = w.Contact(armed: true);                                             // a threat he sees
            w.Hear(0f, -40f, 5f);                                                           // a shot behind him
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            for (int i = 0; i < mem.Count; i++) if (TargetMemory.IsAnonymous(in mem, i)) mem.LastSeenTick[i] = Fdp.Toolkit.Perception.PerceptionClock.Now(w.Repo);   // ⭐ CE-3469 — LastSeenTick's OWN clock (CE-3292: the sim step, FrameNumber); SimulationTick only matched it while the fixture never ticked the repository
            var p = new LookParams();
            var ws = new LookNodeState();
            Assert.Equal(LookChoice.Threat, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));    // not shot at: the threat in sight
            var senses = new RecentSenses();
            senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, w.Repo.GetSingleton<GlobalTime>().TotalTime);
            w.Repo.AddComponent(w.Unit, senses);
            Assert.Equal(LookChoice.Heard, LookAt.Want(w.Repo, w.Unit, in p, ref ws, 0.0));     // shot at: the sound of the shot
            Assert.True(AngleOff(LookAt.BearingTo(Vector3.Zero, LookPoint(w)), 180f) < 1f);
        }

        /// <summary>⭐ LD-3 — the operator's HOLD carries his eyes: a sector set on him (the ROE-twin event, as the debug route raises it)
        /// points them, scanned ±30° around its watch bearing. ✅ Red-proof: PersonHold without its Look activity ⇒ the channel stays empty.</summary>
        [Fact]
        public void CE2297_Hold_TheSectorPointsTheEyes()
        {
            var w = new World();
            CanLook(w);
            Assert.True(Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem.Apply(w.Repo, new Fdp.Toolkit.Behavior.Components.SetEngagementAreaEvent
                { Entity = w.Unit, Origin = BehaviorOrigin.Operator, WatchSet = 1, WatchBearing = 0f }));
            w.Order(BehaviorNames.PersonHold);
            for (int i = 0; i < 4; i++) w.Tick();
            Assert.Equal(BehaviorNames.PersonHold, w.TaskName);
            float bearing = LookAt.BearingTo(Vector3.Zero, LookPoint(w));
            Assert.True(AngleOff(bearing, 0f) <= 30.5f, $"looks north within the scan, at {bearing}");
        }

        // ── ⭐ CE-3170 — an ATTACK order: CombatPosture with a designated target (docs/DESIGN_Entity_Control.md C-5) ──────────

        private const int NamedId = 2000;

        /// <summary>The enemy an attack order names: alive, on the map at <paramref name="at"/>, known to the node by
        /// <see cref="NamedId"/>, and NOT in the unit's memory yet.</summary>
        private static Entity NamedEnemy(World w, Vector3 at)
        {
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            map.Register(NamedId, e);
            w.Repo.SetSingletonManaged(map);
            return e;
        }

        /// <summary>The unit has SEEN <paramref name="e"/>: a visual memory slot, as perception writes on a sighting (this world runs
        /// no perception system), and a sensor track.</summary>
        private static unsafe void SeenBefore(World w, Entity e)
        {
            ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);
            mem.EntityIds[mem.Count] = (long)e.PackedValue;
            mem.Freshness[mem.Count] = Fdp.Toolkit.Perception.PerceptionConstants.FreshnessSaturation;
            mem.Modalities[mem.Count] = (byte)SensorModality.Visual;
            mem.Count++;
            w.See(e);
        }

        private static unsafe Entity AimedAt(World w)
        {
            ref readonly var ch = ref w.Repo.GetComponentRO<WeaponChannel>(w.Unit);
            if (ch.ActiveAction != Fdp.Toolkit.Combat.CombatConstants.ActionIdAimAndFire) return Entity.Null;
            fixed (byte* src = ch.Params) return ((Fdp.Toolkit.Combat.Executors.AimAndFireParams*)src)->Target;
        }

        [Fact]
        public void CE3170_AnAttackOrder_FightsTheNamedEnemy_NotTheNearerThreat_AndSucceedsWhenItIsDown()
        {
            var w = new World();
            w.Arm();
            var nearer = w.Contact(armed: false);                      // remembered, in sight
            var named = NamedEnemy(w, new Vector3(80f, 10f, 0f));      // NOT remembered: the order tells the unit
            w.Order("CombatPosture", "{\"target\":" + NamedId + ",\"assault\":true}");
            for (int i = 0; i < 4; i++) w.Tick();

            Assert.Equal("CombatPosture", w.TaskName);
            Assert.True(DesignatedTarget.Of(w.Repo, w.Unit, out var designated), "the run designates its target");
            Assert.Equal(named, designated);
            Assert.True(Fdp.Toolkit.Combat.HiddenTargetThrow.LastKnown(w.Repo, w.Unit, named, out var told), "the order TELLS the unit where it is");
            Assert.Equal(new Vector3(80f, 10f, 0f), told);
            Assert.Equal(named, AimedAt(w));                            // ⭐ whichever branch the decision picked — never the nearer one
            Assert.NotEqual(nearer, AimedAt(w));

            w.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(named).Current = 0f;    // down
            bool finished = false;
            Fbt.NodeStatus result = default;
            for (int i = 0; i < 3 && !finished; i++) { w.Tick(); finished = w.Finished(out result); }
            Assert.True(finished, "the order ends when its target is out of the fight");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        [Fact]
        public void CE3170_AdvancingOnTheNamedEnemy_HuntsItsLastKnownPoint_AndArrivingDoesNotEndTheOrder()
        {
            var w = new World();
            w.Arm();
            var named = NamedEnemy(w, new Vector3(80f, 10f, 0f));
            w.Repo.AddComponent(w.Unit, new TargetMemory());
            SeenBefore(w, named);                                       // one weak enemy in sight ⇒ the decision advances (two outnumber: Suppress)
            w.Order("CombatPosture", "{\"target\":" + NamedId + "}");
            for (int i = 0; i < 4; i++) w.Tick();

            Assert.Equal((byte)Fdp.Toolkit.Utility.Posture.AdvanceAndAttack, w.Winner("CombatPosture"));
            Assert.Equal(new Vector3(80f, 10f, 0f), w.Destination());   // the TARGET, not an authored objective
            Assert.Equal(named, AimedAt(w));

            w.Repo.GetComponentRW<LocomotionChannel>(w.Unit).Status = Fbt.NodeStatus.Success;   // there — the fight goes on
            w.Tick();
            w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);

            unsafe
            {
                ref var mem = ref w.Repo.GetComponentRW<TargetMemory>(w.Unit);                    // it was seen further on
                for (int i = 0; i < mem.Count; i++)
                    if (mem.EntityIds[i] == (long)named.PackedValue) { mem.PositionsX[i] = 120f; mem.PositionsY[i] = 10f; }
            }
            w.Tick();
            w.Tick();
            Assert.Equal(new Vector3(120f, 10f, 0f), w.Destination());  // the move follows it
        }

        [Fact]
        public void CE3170_TheDesignation_BelongsToItsRun_ALaterBehaviourDoesNotInheritIt()
        {
            var w = new World();
            w.Arm();
            w.Contact(armed: false);
            NamedEnemy(w, new Vector3(80f, 10f, 0f));
            w.Order("CombatPosture", "{\"target\":" + NamedId + "}");
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.True(DesignatedTarget.Of(w.Repo, w.Unit, out _));

            w.Order("CombatPosture", Objective);                       // a new run, no target named
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.False(DesignatedTarget.Of(w.Repo, w.Unit, out _), "a new run starts with no designated target");
        }

        [Fact]
        public void CE3170_AnUnknownTarget_LeavesThePostureAsAuthored()
        {
            var w = new World();
            w.Arm();
            w.Order("CombatPosture", "{\"target\":4242,\"advance\":{\"Objective\":[200,0,0]}}");
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal("CombatPosture", w.TaskName);
            Assert.False(DesignatedTarget.Of(w.Repo, w.Unit, out _));
            Assert.Equal(new Vector3(200f, 0f, 0f), w.Destination());
        }
}
}

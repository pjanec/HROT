using Fdp.Testing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Maneuvers;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Hrot.Map.Definitions.Behavior;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3160</c> / <c>CE-507</c> D2 (a) (R-264) — the first squad manoeuvre that RUNS, on the commander:
    /// <see cref="BoundingOverwatchBehavior"/>. 📄 docs/designs/group-maneuvers/DESIGN_Squad_Wiring.md §6.
    /// </summary>
    public partial class SquadManeuverTests : IDisposable
    {
        // Every world a test builds is disposed after it: an undisposed repository keeps its native maps, and the
        // suite's leaked worlds once reached the process's map limit (`OutOfMemoryException` in later classes).
        private static readonly List<Squad> Built = new();

        public void Dispose()
        {
            lock (Built) { foreach (var s in Built) s.Repo.Dispose(); Built.Clear(); }
        }

        private sealed class Squad
        {
            public readonly EntityRepository Repo = new();
            public readonly BehaviorRegistry Registry = new();
            public readonly Entity Commander;
            public readonly Entity[] Members;
            private readonly BehaviorIngressSystem _ingress;
            private readonly BrainTickSystem _brain;
            private readonly RecentSensesSystem _senses = new();   // ⭐ CE-2123 S2 — the squad edges reach the leader's SOP
            private readonly Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem _sectors = new();   // ⭐ CE-2302 — the runner's arcs land
            private readonly Fdp.Toolkit.Behavior.Systems.RoeSystem _roe = new();   // ⭐ CE-2275 DA-35 — a squad's own hold-fire lift lands
            private double _time;
            private long _frame;
            public readonly List<AssignTacticalIntentEvent> Orders = new();
            /// <summary>⭐ CE-2141 — the CLEAR intents the commander's ended runs sent (the release, AQ90 A5).</summary>
            public readonly List<AssignTacticalIntentEvent> Clears = new();

            public Squad(int members)
            {
                lock (Built) Built.Add(this);
                SimHostComponentRegistry.RegisterAll(Repo);
                CognitiveComponentRegistry.RegisterAll(Repo);
                BlueprintTierTable.RegisterAll(Repo);
                if (!Repo.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SensorChangedEvent>())
                    Repo.Bus.Register<Fdp.Toolkit.Perception.Events.SensorChangedEvent>();
                var geo = UtmTransform.AtOrigin(0.0, 0.0, 0.0);
                Repo.SetSingletonManaged<IGeographicTransform>(geo);
                if (!Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
                if (!Repo.IsComponentTypeRegistered<UnitEntity>()) Repo.RegisterComponent<UnitEntity>();
                CgfBehaviorSetup.LoadFromAiAssembly(Registry);
                Fdp.Toolkit.Utility.StandardInputs.RegisterAll();
                Fdp.Toolkit.Utility.SquadInputs.RegisterAll();          // ⭐ CE-2123 S2 — the squad's contact response reads them
                Fdp.Toolkit.Utility.UtilityDecisionCatalog.EnsureRegistered();
                _ingress = new BehaviorIngressSystem(Registry);
                _brain   = new BrainTickSystem(Registry);

                Commander = Repo.CreateEntity();
                Repo.AddComponent(Commander, new BehaviorState());
                Repo.AddComponent(Commander, new SquadCognitiveState());
                var roster = new UnitRoster();
                Members = new Entity[members];
                for (int i = 0; i < members; i++)
                {
                    var m = Repo.CreateEntity();
                    Repo.AddComponent(m, new SimTransform { Position = new Vector3(i * 4f, 0f, 0f), Rotation = Quaternion.Identity });
                    Repo.AddComponent(m, new UnitSubordinate { Commander = Commander });
                    UnitRoster.Add(ref roster, m);
                    Members[i] = m;
                }
                Repo.AddComponent(Commander, roster);
                Tick();
            }

            /// <summary>
            /// ⭐⭐ E-2 (CE-4508) — ONE FRAME IN THE KERNEL'S ORDER (<c>ModuleHostKernel.Update</c>), so the drills run as they do in a node, serial
            /// and with <c>HROT_PARALLEL_SIM=1</c>: ① the world advances (<c>Tick</c>: a new version) and its clock; ② the Input phase (the
            /// arcs, ROE, recent senses, the order ingress) and its command buffers played back; ③ the event swap (Input's events readable this
            /// frame); ④ the stand-in solves land (the EQS module's harvest); ⑤ the tick-start view is taken, serially, before the Simulation
            /// phase; ⑥ the Simulation phase (the squad merge's sense edges, then the brains); ⑦ its command buffers played back.
            /// ⛔ SUPERSEDED: the swap first and the Input systems after it, and a world that never advanced — its tick-start view taken at the
            /// first frame was kept (M-5's 78 reds with parallel brains; ac888f4cc's capture alone could not fix that).
            /// </summary>
            public void Tick()
            {
                _time += 0.016;
                Repo.Tick();                                                                                       // ①
                Repo.SetSimulationTime((float)_time);
                Repo.SetSingleton(new GlobalTime { TotalTime = _time, DeltaTime = 0.016f, TimeScale = 1f, FrameNumber = ++_frame });
                _sectors.Execute(Repo, 0.016f);                                                                    // ② Input
                _roe.Execute(Repo, 0.016f);
                _senses.Execute(Repo, 0.016f);
                _ingress.Execute(Repo, 0.016f);
                Repo.FlushCommandBuffers();
                Repo.Bus.SwapBuffers();                                                                            // ③
                foreach (var o in Repo.Bus.ReadManaged<AssignTacticalIntentEvent>()) (o.Kind == TacticalIntentKind.Clear ? Clears : Orders).Add(o);
                AnswerFrameSurvey();                                                                               // ④
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) Repo.CaptureLastTick();                            // ⑤
                Sensing.Squad(Repo, Commander, _time);           // ⑥ ⭐ CE-2283 — what SquadCoordinationSystem raises after its merge (no merge here:
                Sensing.Rounds(Repo, false, _time);              //   the rails write the pool themselves)
                _brain.Execute(Repo, 0.016f);
                Repo.FlushCommandBuffers();                                                                        // ⑦
            }

            /// <summary>⭐ <c>CE-2275</c> D-2l — the answer the squad's frame survey gets at once (standing in for SimHost's solve): empty by
            /// default (no windows found ⇒ no frame posts, DA-84); null = never answered (the 5 s fallback).</summary>
            public Fdp.Toolkit.Perception.Survey.WorldSurveyPayload? FrameSurvey = new();
            /// <summary>⭐ <c>CE-2283</c> — the fighting-position sensor changes, raised each tick as the squad driver raises them.</summary>
            public readonly Fdp.Toolkit.Squad.Systems.SquadSenseChanges Sensing = new();
            /// <summary>⭐ <c>CE-2257</c> BC-1 — the answers other plays' building surveys get at once, by site (absent = never answered).</summary>
            public readonly Dictionary<int, Fdp.Toolkit.Perception.Survey.WorldSurveyPayload> Surveys = new();

            private void AnswerFrameSurvey()
            {
                foreach (var (site, payload) in Surveys) AnswerSurvey(site, payload);
                AnswerSurvey(SquadDefendPlay.FrameSite, FrameSurvey);
                AnswerSurvey(SquadDefendPlay.CoverageSite, CoverageSurvey);
                AnswerHoles();
                AnswerWorks();
            }

            /// <summary>⭐ <c>CE-13015</c> (DA-107) — the answer the defence's fighting-position ask gets at once (standing in for SimHost's solve):
            /// none by default (no trench, no foxhole); null = never answered (the ask's timeout).</summary>
            public Vector3[]? Holes = Array.Empty<Vector3>();
            /// <summary>⭐ <c>CE-13015</c> — when set, the hole answer is computed from the ASKER's position (overrides <see cref="Holes"/>' points).</summary>
            public Func<Vector3, Vector3[]>? HolesNear;
            /// <summary>⭐ CE-13049 stage B — the trench-ahead ask (CE-13043's <c>TrenchAhead</c>): the answer for (the asker's position, the point he asks toward).</summary>
            public Func<Vector3, Vector3, Fdp.Toolkit.Spatial.Eqs.EqsResult[]>? TrenchAheadOf;
            /// <summary>⭐ CE-13049 — the trench-corners-near ask (CE-13043's <c>TrenchCornersNear</c>: every leg at the vertices near the asker, both ways), for the asker's position.</summary>
            public Func<Vector3, Fdp.Toolkit.Spatial.Eqs.EqsResult[]>? TrenchNearOf;

            /// <summary>⭐ <c>CE-6605</c> (R-4437) — the answer the march's works ask gets at once (standing in for SimHost's FindFightingPosition at the objective):
            /// none by default (the objective is not in the works ⇒ over the top, as ruled); null = never answered (the ask's give-up).</summary>
            public Vector3[]? WorksHoles = Array.Empty<Vector3>();

            private void AnswerWorks()
            {
                if (WorksHoles == null) return;
                var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, SquadMarchPlay.WorksSite);
                if (child.IsNull || !Repo.IsAlive(child) || !Repo.HasComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child)
                    || Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child).IsReady) return;
                var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = WorksHoles.Length, LastUpdateTick = 7 };
                for (int i = 0; i < WorksHoles.Length; i++)
                    buf.GetSpanRW()[i] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = WorksHoles[i].X, PositionY = WorksHoles[i].Y, PositionZ = WorksHoles[i].Z, Score = 1f };
                Repo.SetComponent(child, buf);
            }

            private void AnswerHoles()
            {
                AnswerHoles(SquadDefendPlay.HoleSite);
                AnswerHoles(TrenchClearPlay.BaySite);   // ⭐ CE-13049 — the trench assault's bay ask, answered the same way
                AnswerTrenchAhead();
            }

            private void AnswerTrenchAhead()
            {
                AnswerTrench(TrenchClearPlay.CornerSite, TrenchAheadOf == null ? null : (from, toward) => TrenchAheadOf(from, toward));
                AnswerTrench(TrenchClearPlay.BackSite, TrenchNearOf == null ? null : (from, _) => TrenchNearOf(from));
            }

            private void AnswerTrench(int site, Func<Vector3, Vector3, Fdp.Toolkit.Spatial.Eqs.EqsResult[]>? of)
            {
                if (of == null) return;
                var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, site);
                if (child.IsNull || !Repo.IsAlive(child) || !Repo.HasComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child)
                    || Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child).IsReady) return;
                ref readonly var q = ref Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(child);
                var answer = of(Repo.GetComponentRO<SimTransform>(q.ContextSlot0).Position, q.ContextPoint1);
                var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = answer.Length, LastUpdateTick = ++_trenchTick };
                for (int i = 0; i < answer.Length; i++) buf.GetSpanRW()[i] = answer[i];
                Repo.SetComponent(child, buf);
            }
            private uint _trenchTick = 100;

            private void AnswerHoles(int site)
            {
                if (Holes == null && HolesNear == null) return;
                var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, site);
                if (child.IsNull || !Repo.IsAlive(child) || !Repo.HasComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child)
                    || Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(child).IsReady) return;
                var answer = Holes ?? Array.Empty<Vector3>();
                if (HolesNear != null)   // ⭐ CE-13015 — the solver's answer depends on who asks (slot 0): the bays nearest him
                {
                    ref readonly var q = ref Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(child);
                    var asker = q.ContextSlot0;
                    answer = q.BlueprintId == Fdp.Toolkit.Spatial.Eqs.FindFightingPositionNearPoint.BlueprintId
                        ? HolesNear(q.ContextPoint1)   // ⭐ CE-2604 — asked at a point: the bays nearest it
                        : HolesNear(Repo.HasComponent<SimTransform>(asker) ? (Vector3)Repo.GetComponentRO<SimTransform>(asker).Position : default);
                }
                var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = answer.Length, LastUpdateTick = 7 };
                for (int i = 0; i < answer.Length; i++)
                    buf.GetSpanRW()[i] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = answer[i].X, PositionY = answer[i].Y, PositionZ = answer[i].Z, Score = 1f - i * (HolesNear != null ? 0.01f : 0.1f) };
                Repo.SetComponent(child, buf);
            }

            /// <summary>⭐ <c>CE-2373</c> D-2m — the answer the all-round defence's coverage fan gets at once: empty by default (no rays ⇒ every
            /// candidate sees nothing ⇒ the ask's own order, no round); null = never answered (the 5 s fallback).</summary>
            public Fdp.Toolkit.Perception.Survey.WorldSurveyPayload? CoverageSurvey = new();

            private void AnswerSurvey(int site, Fdp.Toolkit.Perception.Survey.WorldSurveyPayload? payload)
            {
                if (payload == null) return;
                var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, site);
                if (child.IsNull || !Repo.IsAlive(child)) return;
                if (Repo.HasComponent<Fdp.Toolkit.Perception.Survey.WorldSurveyStatus>(child)
                    && Repo.GetComponentRO<Fdp.Toolkit.Perception.Survey.WorldSurveyStatus>(child).Version != 0) return;
                Repo.SetComponent(child, new Fdp.Toolkit.Perception.Survey.WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)_time, Version = 1 });
                Repo.SetManagedComponent(child, new Fdp.Toolkit.Perception.Survey.WorldSurveyAnswer { Payload = payload });
            }

            public void Order(string json, string behaviour = BehaviorNames.BoundingOverwatch)
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Commander, BehaviorName = behaviour, JsonParams = json, Origin = BehaviorOrigin.Superior });

            /// <summary>⭐ CE-2123 — time passes with the commander's task not ticked (a pause).</summary>
            public void Pause(double seconds) => _time += seconds;

            /// <summary>⭐ CE-2123 — the last order each member got: which behaviour, and where.</summary>
            public Dictionary<Entity, (string Intent, Vector3 Objective)> LastOrders()
            {
                var d = new Dictionary<Entity, (string, Vector3)>();
                var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
                foreach (var o in Orders)
                {
                    Assert.Equal(BehaviorOrigin.Superior, o.Origin);
                    d[o.Entity] = o.IntentId switch
                    {
                        BehaviorNames.CombatPosture => (o.IntentId, System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, opts).Advance.Objective),
                        BehaviorNames.AdvanceTo     => (o.IntentId, System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, opts).Objective),
                        BehaviorNames.AirPlatformMove => (o.IntentId, (Vector3)System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.MoveOrder>(o.JsonParams, opts).Location),   // ⭐ CE-13085 — an aircraft member
                        BehaviorNames.AirPlatformAttack => (o.IntentId, Vector3.Zero),   // ⭐ CE-13085 — a drone sent to strike
                        _ => throw new Xunit.Sdk.XunitException("unexpected order " + o.IntentId),
                    };
                }
                return d;
            }

            /// <summary>⭐ CE-2123 — the squad's merged pool holds <paramref name="enemy"/> at <paramref name="at"/>, reported by the
            /// roster slots in <paramref name="reporters"/> (what <c>SquadPerceptionMergeSystem</c> writes).</summary>
            public void Pool(Entity enemy, Vector3 at, ushort reporters)
            {
                ref var squad = ref Repo.GetComponentRW<SquadCognitiveState>(Commander);
                var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                    ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
                span[0] = new SquadContact { EntityId = (long)enemy.PackedValue, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z,
                                             ThreatScore = 1f, SourceMembersMask = reporters };
                squad.Contacts.Count = 1;
            }

            /// <summary>⭐ CE-2123 S2 — <paramref name="enemies"/> pooled contacts, all reported by slot 0.</summary>
            public Entity[] PoolMany(int enemies, Vector3 at)
            {
                var es = new Entity[enemies];
                ref var squad = ref Repo.GetComponentRW<SquadCognitiveState>(Commander);
                var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                    ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
                for (int i = 0; i < enemies; i++)
                {
                    es[i] = Repo.CreateEntity();
                    Repo.AddComponent(es[i], new SimTransform { Position = at, Rotation = Quaternion.Identity });
                    span[i] = new SquadContact { EntityId = (long)es[i].PackedValue, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z,
                                                 ThreatScore = 1f - i * 0.01f, SourceMembersMask = 1 };
                }
                Repo.GetComponentRW<SquadCognitiveState>(Commander).Contacts.Count = enemies;
                return es;
            }

            public void ClearPool() => Repo.GetComponentRW<SquadCognitiveState>(Commander).Contacts.Count = 0;

            /// <summary>⭐ CE-2123 S2 — what the commander's standing orders do on a squad edge: a REACTION (it pauses the task).</summary>
            public void React(string behaviour, string json = "{}")
                => Repo.Bus.PublishManaged(new AssignBehaviorEvent { Entity = Commander, BehaviorName = behaviour, JsonParams = json,
                                                                     Origin = BehaviorOrigin.Reaction, Urgency = ReactionUrgency.Contact });

            /// <summary>⭐ CE-2123 S2 — the leader's standing orders, and a squad edge on the leader.</summary>
            public void StartSop(string sop)
                => Repo.Bus.PublishManaged(new AssignSopEvent { Entity = Commander, BehaviorName = sop, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
            public void Sense(Fdp.Toolkit.Perception.Events.SensorChange what)
                => Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = Commander, What = what });
            public string? TaskName => Registry.TryGetName(Repo.GetComponent<BehaviorState>(Commander).ActiveBehaviorHash, out var n) ? n : null;

            public ushort Kind => Repo.GetComponentRO<SquadCognitiveState>(Commander).ManeuverKind;
            public Entity RetreatQuery() => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, BreakContactPlay.RetreatSite);

            /// <summary>⭐ CE-2460 — the commander's cover query for the break-contact bound now being made.</summary>
            public Entity BreakCoverQuery() => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, BreakContactPlay.CoverSite);

            /// <summary>⭐ CE-2123 — the commander's flank query, and SimHost's answer to it.</summary>
            public Entity FlankQuery() => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(Repo, Commander, SuppressAndManeuverPlay.FlankSite);
            /// <summary>⭐ CE-2467 — the flank query once the play asks it: it waits up to <see cref="SuppressAndManeuverPlay.FlankWaitSeconds"/> for the
            /// enemy's covered ground to be known (no writer lands a record here, so the wait runs out) — tick until it is there.</summary>
            public Entity AwaitFlank()
            {
                for (int i = 0; i < (int)(SuppressAndManeuverPlay.FlankWaitSeconds / 0.016) + 10; i++) { var q = FlankQuery(); if (!q.IsNull) return q; Tick(); }
                return FlankQuery();
            }

            public void Answer(Entity sensor, Vector3? best) => Answer(sensor, best, 0, 0);

            /// <summary>⭐ CE-2496 — an answer whose point carries result flags (e.g. ThreatExposureTest's exposed bit).</summary>
            public void Answer(Entity sensor, Vector3? best, short flags, short meaningful)
            {
                var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = best.HasValue ? 1 : 0, LastUpdateTick = 7 };
                if (best.HasValue) buf.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = best.Value.X, PositionY = best.Value.Y, Score = 1f, Flags = flags, FlagsMeaningful = meaningful };
                Repo.SetComponent(sensor, buf);
            }

            /// <summary>The last order each member got: a HOLD is CombatPosture at its own position, a MOVE the library AdvanceTo
            /// (⭐ CE-2123). Either way from the commander (Superior).</summary>
            public Dictionary<Entity, Vector3> LastObjectives() => LastOrders().ToDictionary(kv => kv.Key, kv => kv.Value.Objective);
            public Vector3 At(Entity m) => Repo.GetComponentRO<SimTransform>(m).Position;
            public void Teleport(Entity m, Vector3 p) => Repo.GetComponentRW<SimTransform>(m).Position = p;
            public ushort Phase => Repo.GetComponentRO<SquadCognitiveState>(Commander).PhaseId;

            public bool Finished(out Fbt.NodeStatus result)
            {
                result = default;
                foreach (var evt in Repo.Bus.Read<BehaviorFinishedEvent>())
                    if (evt.Entity.Equals(Commander)) { result = evt.Result; return true; }
                return false;
            }
        }

        /// <summary>
        /// ⭐ The squad bounds: element Alpha advances <c>BoundMetres</c> toward the objective while Bravo covers where it stands; when
        /// every Alpha mover is at its point the library shell flips the phase and Bravo bounds; with both elements at the objective the
        /// commander's behaviour ends in Success. Every order is the library CombatPosture, from the commander (Superior).
        /// 🔴 Red before: no squad manoeuvre ran anywhere (CE-507: <c>SquadHsmShell</c> had no production caller).
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-2599</c> — a defend's march to a centre point the ground does not let it reach (in a trench) ARRIVES when its lead is stuck within the
        /// area plus the arrival tolerance — 📐 front-trench-exit: radius 12, the lead's move failed 14.2 m out and the squad ratcheted south. 🔴 Red-proof:
        /// near-enough = the radius alone ⇒ 12 &lt; 14.2.
        /// </summary>
        [Fact]
        public void CE2599_ADefendsMarch_StuckJustOutsideItsArea_HasArrived()
        {
            var p = new SquadDefendParams { Position = new System.Numerics.Vector3(620f, 100f, 0f), SearchRadius = 12f };
            var march = SquadDefendPlay.MarchTo(in p);
            Assert.True(march.NearEnoughMetres >= 14.2f + 0.5f, $"near enough {march.NearEnoughMetres} m: the lead stuck 14.2 m out never arrives");
            Assert.True(march.NearEnoughMetres <= p.SearchRadius + SquadDefendPlay.ArrivedMetres + 0.01f);
        }

        /// <summary>
        /// ⭐ <c>CE-13017</c> (R-4406, leaving is a squad act) — a march begun with men in fighting positions first sends EACH of them over the lip that faces the
        /// objective, 2.5 m onto the ground beside it, all at once; the man not in one holds (no slot yet); once they are out the march takes its lead and orders him.
        /// 📐 front-trench-exit: the wedge gave the men in their bays slots on the trench floor; four were still in them 35 s after the order. 🔴 Red-proof: no
        /// <c>SendOut</c> ⇒ the bay men get wedge slots at once.
        /// </summary>
        [Fact]
        public void CE13017_AMarchFromATrench_SendsItsMenOutOverTheLipFirst_ThenMarches()
        {
            var s = new Squad(members: 3);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            Vector3 at0 = s.At(s.Members[0]), at1 = s.At(s.Members[1]);
            s.Repo.AddComponent(s.Members[0], new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = at0, LipFacing = new Vector2(0f, -1f), Depth = 1f });   // faces away: the other lip
            s.Repo.AddComponent(s.Members[1], new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = at1, LipFacing = new Vector2(0f, 1f), Depth = 1f });
            s.WorksHoles = new[] { at0, at1 };   // ⭐ CE-6605 — the works ask answers the bays round the ASKER (📐 front-trench-exit), none at the objective
            s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);
            for (int i = 0; i < 6; i++) s.Tick();   // ⭐ CE-6605 — the works ask is answered first (no bay at the objective ⇒ over the top, as ruled)
            var o = s.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, o[s.Members[0]].Intent);
            Assert.Equal(at0.Y + SquadMarchPlay.OutMetres, o[s.Members[0]].Objective.Y, 1);   // over the NORTH lip, toward the objective
            Assert.Equal(at0.X, o[s.Members[0]].Objective.X, 1);
            Assert.Equal(at1.Y + SquadMarchPlay.OutMetres, o[s.Members[1]].Objective.Y, 1);
            Assert.Equal(BehaviorNames.CombatPosture, o[s.Members[2]].Intent);   // he waits for them: no slot before the men are out of the trench
            s.Repo.RemoveComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(s.Members[0]);
            s.Repo.RemoveComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(s.Members[1]);
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Equal(BehaviorNames.AdvanceTo, s.LastOrders()[s.Members[2]].Intent);   // out of the trench: the march takes its lead and gives the slots
        }

        /// <summary>
        /// ⭐ <c>CE-6605</c> (R-4437, found walking tutorial T9) — a march from a trench to an objective IN THE WORKS (a bay at it — the works ask's answer) does not
        /// climb out: the lead walks there KEPT TO THE WORKS while the others wait in their bays (no out-over-the-lip orders), and once his way stands they follow in
        /// file, kept to the works too. 🔴 Red-proofs (compile): the works ask's answer ignored (always over the top) ⇒ the bay men get out orders ⇒ red; the
        /// probe's <c>KeepToWorks</c> dropped ⇒ the lead's order may climb ⇒ red.
        /// </summary>
        [Fact]
        public void CE6605_AMarchFromATrenchToATrenchReachedThroughTheWorks_StaysInAndFiles()
        {
            var s = new Squad(members: 3);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            Vector3 at0 = s.At(s.Members[0]), at1 = s.At(s.Members[1]);
            s.Repo.AddComponent(s.Members[0], new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = at0, LipFacing = new Vector2(0f, 1f), Depth = 1.5f });
            s.Repo.AddComponent(s.Members[1], new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = at1, LipFacing = new Vector2(0f, 1f), Depth = 1.5f });
            s.WorksHoles = new[] { new Vector3(0f, 100f, 0f), new Vector3(2.5f, 100f, 0f), new Vector3(-2.5f, 100f, 0f) };   // the far trench's bays at the objective: it is in the works
            s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);
            for (int i = 0; i < 6; i++) s.Tick();
            var o = s.LastOrders();
            var keep = new Dictionary<Entity, byte>();
            foreach (var e in s.Orders)
                if (e.IntentId == BehaviorNames.AdvanceTo)
                    keep[e.Entity] = System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(e.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).KeepToWorks;
            var leads = s.Members.Where(m => o.TryGetValue(m, out var x) && x.Intent == BehaviorNames.AdvanceTo).ToList();
            Assert.Single(leads);                                                      // only the lead moves — no one is sent out over the lip
            Assert.Equal(100f, o[leads[0]].Objective.Y, 1);                            // straight for the objective …
            Assert.Equal(1, keep[leads[0]]);                                           // … kept to the works
            Assert.All(s.Members.Where(m => m != leads[0]), m => Assert.Equal(BehaviorNames.CombatPosture, o[m].Intent));   // the others wait in their bays
            foreach (var m in s.Members) s.Teleport(m, s.At(m) + new Vector3(0f, m == leads[0] ? 8f : 0f, 0f));   // the lead walks on: a trail to file on
            for (int i = 0; i < (int)(SquadMarchPlay.WorksProbeSeconds / 0.016f) + 20; i++) s.Tick();
            keep.Clear();
            foreach (var e in s.Orders)
                if (e.IntentId == BehaviorNames.AdvanceTo)
                    keep[e.Entity] = System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(e.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).KeepToWorks;
            Assert.True(keep.Count >= 2, $"the others follow once the way stands ({keep.Count} moving)");
            Assert.All(keep.Values, k => Assert.Equal(1, k));                          // every move kept to the works
            // the lead reaches the far trench ⇒ each follower takes one of ITS bays (📐 T9: strung back in the tunnel on the trail, 3 of 9 past its end)
            s.Teleport(leads[0], new Vector3(0f, 100f, 0f));
            for (int i = 0; i < 40; i++) s.Tick();
            var last = s.LastOrders();
            var bays = s.WorksHoles.Select(b => (b.X, b.Y)).ToHashSet();
            var followers = s.Members.Where(m => m != leads[0] && last.TryGetValue(m, out var x) && x.Intent == BehaviorNames.AdvanceTo).ToList();
            Assert.NotEmpty(followers);
            Assert.All(followers, m => Assert.Contains((last[m].Objective.X, last[m].Objective.Y), bays));
        }

        // ⭐ CE-6617 (tutorial T13's realism row R1) — a wedge crossing a 4 m bridge: a follower's slot beside the deck is in the river. A slot in
        //   the water while the objective is dry files the man on the lead's trail at once (the deck), never a "goal in the water" that lets him
        //   wade (MoveToExecutor.MaySwimOf ③); an objective IN the water keeps the shape (a ford is what was ordered).
        //   🔴 Red-proof (compiles): in SquadMarchPlay.ConsiderWater return false before setting FileUntil ⇒ the slot stays the wedge offset ⇒ red.
        [Fact]
        public void CE6617_AWedgeSlotInTheRiver_FilesTheManOnTheLeadsTrail_UnlessTheObjectiveIsInTheWater()
        {
            var p = new SquadMarchParams { Shape = SquadMarchManeuver.ShapeWedge, Spacing = 5f, Objective = new Vector3(80, 108, 0) };
            var march = default(MarchMemory);
            march.Trail.Reset(new Vector3(80, 40, 0));
            for (float y = 42; y <= 64; y += 2) march.Trail.Record(new Vector3(80, y, 0));   // the lead walked north onto the deck
            var lead = new Vector3(80, 64, 0); var member = new Vector3(84, 58, 0); var north = Vector2.UnitY;

            Assert.True(SquadMarchPlay.Slot(in p, ref march, lead, member, north, 0, 1, 100f, out var wedge));
            Assert.NotEqual(80f, wedge.X, 1);                                                   // a wedge slot: off the lead's line (beside the deck)

            Assert.False(SquadMarchPlay.ConsiderWater(ref march, 1, 100f, slotWet: true, objectiveWet: true));   // a ford: the shape holds
            Assert.False(SquadMarchPlay.ConsiderWater(ref march, 1, 100f, slotWet: false, objectiveWet: false)); // dry: the shape holds
            Assert.True(SquadMarchPlay.ConsiderWater(ref march, 1, 100f, slotWet: true, objectiveWet: false));   // the river beside the deck: files
            Assert.True(SquadMarchPlay.Slot(in p, ref march, lead, member, north, 0, 1, 100.1f, out var filed));
            Assert.Equal(80f, filed.X, 1);                                                      // on the lead's trail — the deck
            Assert.Equal(64f - p.Spacing, filed.Y, 1);                                          // one spacing behind him
        }

        /// <summary>⭐ <c>CE-16047</c> — a slot inside a vehicle that stands files the man on the lead's trail; the same vehicle driving, or 3 m off, does not. 🔴 Red-proof: <c>InStanding</c> false.</summary>
        [Fact]
        public void CE16047_ASlotInsideAParkedVehicle_FilesTheManOnTheLeadsTrail()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(); w.RegisterComponent<CarKinem.Core.VehicleParams>(); w.RegisterComponent<CarKinem.Core.VehicleState>();
            var car = w.CreateEntity();
            w.AddComponent(car, new SimTransform { Position = new Vector3(84, 58, 0), Rotation = Quaternion.Identity });
            w.AddComponent(car, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3f });
            w.AddComponent(car, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.PersonalCar, Length = 7f, Width = 3f });
            w.AddComponent(car, new CarKinem.Core.VehicleState());
            var march = default(MarchMemory);
            Assert.False(SquadMarchPlay.FilesRoundHull(w, ref march, 1, 100f, new Vector3(84, 62.5f, 0)));
            w.GetComponentRW<CarKinem.Core.VehicleState>(car).Speed = 4f;
            Assert.False(SquadMarchPlay.FilesRoundHull(w, ref march, 1, 100f, new Vector3(86, 58.5f, 0)));
            w.GetComponentRW<CarKinem.Core.VehicleState>(car).Speed = 0f;
            Assert.True(SquadMarchPlay.FilesRoundHull(w, ref march, 1, 100f, new Vector3(86, 58.5f, 0)));
            unsafe { Assert.True(march.FileUntil[1] > 100f); }
        }

        [Fact]
        public void CE507_BoundingOverwatch_OneElementMovesWhileTheOtherCovers_ThenTheyLeapfrog_ToTheObjective()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            var first = s.LastObjectives();
            Assert.Equal(4, first.Count);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            var alpha = s.Members.Take(2).ToArray();
            var bravo = s.Members.Skip(2).ToArray();
            foreach (var m in alpha) Assert.Equal(30f, first[m].Y - s.At(m).Y, 1);   // a 30 m bound north
            foreach (var m in bravo) Assert.Equal(s.At(m), first[m]);                 // covering where it stands

            foreach (var m in alpha) s.Teleport(m, first[m]);                         // Alpha arrives
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            var second = s.LastObjectives();
            foreach (var m in bravo) Assert.True(second[m].Y > s.At(m).Y + 25f, "Bravo now bounds");
            foreach (var m in alpha) Assert.Equal(s.At(m), second[m]);               // Alpha covers

            foreach (var m in s.Members) s.Teleport(m, new Vector3(s.At(m).X, 100f, 0f));
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "both elements at the objective ⇒ the manoeuvre ends");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8329</c> — before contact the COVERING element of a bound holds from an OPEN POST at its own spot (D-13: prone where there is no
        /// cover, ATP 3-21.8), not a bare Hold that left it standing crouched in the open. 📐 live village-street-fight: the covering pair of Blue Squad 3
        /// stood crouched > 5 s while the bounders moved. The movers' orders carry no post. 🔴 Red-proof: the post dropped from the watcher's order ⇒ red.
        /// </summary>
        [Fact]
        public void CE8329_TheCoveringElement_BeforeContact_HoldsFromAnOpenPost_AtItsOwnSpot()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15}");
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            CombatPostureParamsJsonDto Posture(Entity m) => System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(
                s.Orders.Last(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)!;
            foreach (var m in s.Members.Skip(2))   // Bravo covers
            {
                var post = Posture(m).Post;
                Assert.True(post.Open, "an open post: prone where there is no cover");
                Assert.True(Posture(m).Stay);
                Assert.Equal<Vector3>(s.At(m), post.Point.Local);
                Assert.Equal(SquadDefendPlay.PostRadius, post.Radius);
            }
            foreach (var m in s.Members.Take(2))   // Alpha moves
                Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture);
        }

        /// <summary>⭐ A mover that never arrives (pinned, lost) does not stall the squad: the bound times out and the other element goes.</summary>
        /// <summary>
        /// ⭐ <c>CE-2157</c> (O-a, Squad Tactics §7.8.1) — the drill trace the debug route reads: the drill and its phase, the history
        /// (Start, then each phase change with the event that caused it — a finished bound vs a timed-out one), each member's order.
        /// 🔴 Red before: nothing recorded a squad drill outside the behaviour block, so a debug route could not show it.
        /// </summary>
        [Fact]
        public void CE2157_TheDrillTrace_ShowsThePhase_TheHistoryWithItsCause_AndEachMembersOrder()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":5}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            var t = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.True(t.Active);
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, t.Kind);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, t.Phase);
            Assert.Equal(SquadDrillTrace.EventStart, Assert.Single(t.History).Event);
            Assert.Equal(4, t.Orders.Length);
            Assert.Equal((byte)MemberOrderKind.AdvanceTo, t.Orders[0].Kind);
            Assert.Equal((byte)MemberOrderKind.Hold, t.Orders[3].Kind);
            Assert.Equal(s.Members[0], t.Orders[0].Member);
            Assert.Equal(s.LastObjectives()[s.Members[0]], t.Orders[0].Point);

            foreach (var m in s.Members.Take(2)) s.Teleport(m, s.LastObjectives()[m]);   // Alpha arrives: the bound is complete
            s.Tick(); s.Tick();
            t = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, t.Phase);
            Assert.Equal(2, t.History.Length);
            // ⭐ CE-2158 F-c — an arrived bound is "set" (DefiladeReached); BoundComplete is now only the timed-out one
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, t.History[1].Event);
            Assert.Equal((byte)MemberOrderKind.AdvanceTo, t.Orders[3].Kind);   // Bravo now bounds

            for (int i = 0; i < 400; i++) s.Tick();                              // Bravo never arrives: the bound times out
            t = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal(SquadDrillTrace.EventTimeout, t.History[2].Event);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, t.History[2].Phase);
        }

        /// <summary>
        /// ⭐ <c>CE-1250</c> (Brain View BV-10, BV-14; ui's handoff) — every play ALSO writes the commander's brain journal: the play started,
        /// each phase change with its cause, and each order to a member (his network id, the behaviour) — the drill trace stays as it was.
        /// 🔴 Red-proof: drop the <c>PlayPhase</c> write in <c>SquadDrillTrace.PhaseChanged</c> ⇒ red; drop <c>CommandOrders.Journal</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE1250_APlay_WritesTheCommandersJournal_ItsPhasesWithTheirCause_AndEachOrder()
        {
            var s = new Squad(members: 4);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>())
                s.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>();
            Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Attach(s.Repo, s.Commander);
            for (int i = 0; i < s.Members.Length; i++)
                s.Repo.AddComponent(s.Members[i], new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1000 + i });
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":5}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            foreach (var m in s.Members.Take(2)) s.Teleport(m, s.LastObjectives()[m]);   // Alpha arrives: the next phase
            s.Tick(); s.Tick();

            var j = s.Repo.GetComponent<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>(s.Commander);
            var entries = Enumerable.Range(0, j.Count).Select(j.At).ToList();
            var started = Assert.Single(entries, e => e.Kind == Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayStarted);
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, started.A);
            var phase = Assert.Single(entries, e => e.Kind == Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayPhase);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, phase.B);
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, phase.Cause);   // the trace's own cause
            var orders = entries.Where(e => e.Kind == Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.OrderIssued).ToList();
            Assert.Contains(orders, e => e.A == 1000);                                  // the first issue ordered member 0 by network id
            Assert.Contains(orders, e => e.A == 1003);                                  // and Bravo's man, once Bravo bounds
            Assert.All(orders, e => Assert.NotEqual(0, e.B));                          // each names its behaviour
            Assert.Equal(2, SquadDrillTrace.Of(s.Repo, s.Commander).History.Length); // BV-14: the trace is unchanged
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1319</c> (Brain View §12e BV-58, BV-60) — a play's orders land in the commander's ORDER HISTORY, newest first, each
        /// with its WHY copied from the journal (the play start or the phase change that issued it); the runner's re-send is counted, not
        /// listed; and the cause SURVIVES the 24-entry journal's eviction. Provisioned by the commander fact (<c>EnsureForCommander</c>).
        /// 🔴 Red-proof: drop <c>CommandHistoryOf.Order</c> from <c>CommandOrders.Journal</c> ⇒ red; drop <c>CauseOf</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE1319_APlaysOrders_LandInTheCommandersOrderHistory_WithTheirCause_ThatOutlivesTheJournal()
        {
            var s = new Squad(members: 4);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>())
                s.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>();
            Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Attach(s.Repo, s.Commander);
            Fdp.Toolkit.Squad.SquadStateProvisioning.EnsureForCommander(s.Repo, s.Commander);
            Assert.True(s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandOrderHistory>(s.Commander));
            Assert.True(s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandReportHistory>(s.Commander));
            Assert.False(s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandOrderHistory>(s.Members[0]));   // a soldier pays nothing
            for (int i = 0; i < s.Members.Length; i++)
                s.Repo.AddComponent(s.Members[i], new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1000 + i });
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":5}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            foreach (var m in s.Members.Take(2)) s.Teleport(m, s.LastObjectives()[m]);   // Alpha arrives: the next phase
            for (int i = 0; i < 6; i++) s.Tick();

            var h = s.Repo.GetComponent<Fdp.Toolkit.Squad.Command.CommandOrderHistory>(s.Commander);
            Assert.InRange(h.Count, 2, Fdp.Toolkit.Squad.Command.CommandOrderHistory.Capacity);
            var entries = Enumerable.Range(0, h.Count).Select(i => h.Items[i]).ToList();
            Assert.All(entries, e => Assert.Equal(Fdp.Toolkit.Squad.Command.CommandTraffic.Outgoing, e.Traffic));
            Assert.All(entries, e => Assert.NotEqual(0, e.Behaviour));
            Assert.Contains(entries, e => e.CounterpartNetId == 1000);
            Assert.Contains(entries, e => e.CounterpartNetId == 1003);                    // Bravo's man, once Bravo bounds
            Assert.True(entries.Zip(entries.Skip(1)).All(p => p.First.At >= p.Second.At), "newest first");
            Assert.All(entries, e => Assert.Contains(e.CauseKind, new[]
                { Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayStarted, Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayPhase,
                  Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.TaskStarted }));
            var bravo = entries.First(e => e.CounterpartNetId == 1003);
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayPhase, bravo.CauseKind);   // Bravo moves BECAUSE Alpha arrived
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, bravo.Cause);

            // the journal forgets — 30 later changes evict every entry — the history keeps its why
            for (int i = 0; i < 30; i++)
                Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Write(s.Repo, s.Commander, Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.MoveStarted, a: 7000 + i);
            var later = s.Repo.GetComponent<Fdp.Toolkit.Squad.Command.CommandOrderHistory>(s.Commander);
            var kept = Enumerable.Range(0, later.Count).Select(i => later.Items[i]).First(e => e.CounterpartNetId == 1003);
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.BrainJournalKind.PlayPhase, kept.CauseKind);
        }

        /// <summary>
        /// ⭐ <c>CE-1250</c> (BV-12) — a squad member's advance is a <c>SquadPost</c> move in his journal, an operator's the same advance an
        /// <c>Order</c>: the move's source is noted for the command instance the dispatcher will start.
        /// 🔴 Red-proof: drop <c>source:</c> from <c>PostureNodes.AdvanceAndAttack</c>'s <c>Issue</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE1250_AnAdvance_IsASquadPostMove_UnderItsCommander_AndAnOrder_FromAnOperator()
        {
            var s = new Squad(members: 1);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>())
                s.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.BrainJournal>();
            var m = s.Members[0];
            s.Repo.AddComponent(m, new BehaviorState { Origin = BehaviorOrigin.Superior });
            s.Repo.AddComponent(m, new LocomotionChannel());
            Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.Attach(s.Repo, m);

            var p = new AdvanceParams { Objective = new Vector3(0f, 50f, 0f), Speed = 2f, ArrivalRadius = 1f };
            var ws = new AdvanceState();
            PostureNodes.AdvanceAndAttack(ref p, ref ws, m, s.Repo);
            uint instance = s.Repo.GetComponent<LocomotionChannel>(m).ActionInstanceId;
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.MoveSource.SquadPost,
                Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.MoveSourceOf(s.Repo, m, instance));

            s.Repo.SetComponent(m, new BehaviorState { Origin = BehaviorOrigin.Operator });
            ws = new AdvanceState();
            PostureNodes.AdvanceAndAttack(ref p, ref ws, m, s.Repo);
            uint next = s.Repo.GetComponent<LocomotionChannel>(m).ActionInstanceId;
            Assert.NotEqual(instance, next);
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.MoveSource.Order,
                Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.MoveSourceOf(s.Repo, m, next));
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.MoveSource.SourceUnknown,
                Fdp.Toolkit.Behavior.Diagnostics.BrainJournalOf.MoveSourceOf(s.Repo, m, instance));   // one note, for one instance
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13075</c> (R-4420) — a squad's target pick never takes an AIRCRAFT: a hovering drone (the higher threat) and a ground enemy ⇒ the
        /// ground enemy; the drone alone ⇒ none. 📐 front-trench-assault-under-drone: the squad's Suppress aimed at the recon drone 80 m up — area
        /// fire bypasses each man's air gate. 🔴 Red-proof: drop the aircraft skip ⇒ the drone is picked.
        /// </summary>
        [Fact]
        public void CE13075_ASquadsTargetPick_NeverTakesAnAircraft()
        {
            var s = new Squad(members: 2);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var es = s.PoolMany(2, new Vector3(0f, 60f, 0f));   // es[0] scores higher
            s.Repo.AddComponent(es[0], new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var roster = s.Repo.GetComponentRO<Fdp.Core.CommandHierarchy.UnitRoster>(s.Commander);
            var ctx = new SquadPlayContext(s.Repo, s.Commander, 0d, in roster);
            Assert.True(SquadManeuverRunner.TopContact(in ctx, 0, out var top));
            Assert.Equal((long)es[1].PackedValue, top.EntityId);
            s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander).Contacts.Count = 1;   // the drone alone
            Assert.False(SquadManeuverRunner.TopContact(in ctx, 0, out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13040</c> (VT-4, LT-2) — a posted man's advance to a FIGHTING POSITION carries the climb on THAT move (Infantry | ClimbModifier);
        /// the same advance to an ordinary post carries none (0 = the mover's own mask — ⛔ never a per-man climb). 📐 front-trench-occupy: bay posts on the
        /// boards, the men stopped at the lip. 🔴 Red-proof: drop the layerMask argument ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE13040_AnAdvanceIntoAFightingPosition_MayClimb_AnOrdinaryOneMayNot()
        {
            var s = new Squad(members: 1);
            var m = s.Members[0];
            s.Repo.AddComponent(m, new BehaviorState { Origin = BehaviorOrigin.Superior });
            s.Repo.AddComponent(m, new LocomotionChannel());
            uint Mask(byte mayClimb)
            {
                var p = new AdvanceParams { Objective = new Vector3(0f, 50f, 0f), Speed = 2f, ArrivalRadius = 1f, MayClimb = mayClimb };
                var ws = new AdvanceState();
                PostureNodes.AdvanceAndAttack(ref p, ref ws, m, s.Repo);
                var ch = s.Repo.GetComponent<LocomotionChannel>(m);
                return ((Fdp.Toolkit.Navigation.MoveToParams*)ch.Params)->LayerMask;
            }
            Assert.Equal(0u, Mask(0));
            Assert.Equal(PostureNodes.ClimbMask, Mask(1));
            Assert.NotEqual(0u, PostureNodes.ClimbMask & Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier);
        }

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-c (R-2012 K6, R-a) — a man who is DOWN gets no order, and a bound does not wait for him: the runner's live
        /// test is "in the fight". 🔴 Red before: <c>SquadPlayContext.Live</c> tested <c>CombatLife.IsAlive</c>, so a down mover got
        /// orders he could not carry out and held the bound open until it timed out.
        /// </summary>
        [Fact]
        public void CE2152_ADownMember_GetsNoOrder_AndTheBoundDoesNotWaitForHim()
        {
            var s = new Squad(members: 4);
            var down = s.Members[1];
            s.Repo.AddComponent(down, new Fdp.Toolkit.Combat.Components.Health { Current = 25f, Max = 100f });
            s.Repo.AddComponent(down, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":60}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            var orders = s.LastObjectives();
            Assert.False(orders.ContainsKey(down));
            Assert.Equal(3, orders.Count);
            Assert.Equal(255, SquadDrillTrace.Of(s.Repo, s.Commander).Orders[1].Kind);

            s.Teleport(s.Members[0], orders[s.Members[0]]);   // the one Alpha mover in the fight arrives
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
        }

        // ── CE-2152 C-c R-c — the casualty-care play ───────────────────────────────────────────────────────────────────────

        /// <summary>A squad of 4: member 1 is DOWN (25 of 100 HP), member 2 the designated Medic, everyone armed; one pooled enemy.</summary>
        private static (Squad s, Entity casualty, Entity medic, Entity enemy) CareSquad()
        {
            var s = new Squad(members: 4);
            foreach (var m in s.Members)
                s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 100, MaxAmmo = 100, MagazineSize = 30, MagazineRounds = 30 });
            var casualty = s.Members[1];
            s.Repo.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.Health { Current = 25f, Max = 100f });
            s.Repo.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            var medic = s.Members[2];
            s.Repo.GetComponentRW<Fdp.Core.CommandHierarchy.UnitSubordinate>(medic).Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.Medic;
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(0, 80, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(0, 80, 0), reporters: 1);
            return (s, casualty, medic, enemy);
        }

        private static string LastIntent(Squad s, Entity m) => s.Orders.Last(o => o.Entity.Equals(m)).IntentId;
        private static void Fire(Squad s, Entity m) => s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(m).Ammo -= 1;
        private static Entity CoverQuery(Squad s) => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, SquadCasualtyCarePlay.CoverSite);

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-c (R-c, Squad Tactics §7.5.3) — the coverers suppress the enemy while the MEDIC holds; he goes only once every
        /// coverer has fired ("covering"); he is sent to bring the man to the cover point the terrain answered; the man lying there ends
        /// the drill (Success) and the squad remembers him as cared for. 🔴 Red before: no play cared for a casualty.
        /// </summary>
        [Fact]
        public void CE2152_CasualtyCare_TheOthersCover_TheMedicGoesOnlyWhenTheyFired_AndBringsHimToCover()
        {
            var (s, casualty, medic, enemy) = CareSquad();
            s.Order("{}", BehaviorNames.CasualtyCare);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
            Assert.Equal(CasualtyCareManeuver.PhaseSuppress, s.Phase);
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[0]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[3]));
            Assert.Equal(BehaviorNames.CombatPosture, LastIntent(s, medic));      // he holds in cover
            Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(casualty));     // the man down gets nothing
            var query = CoverQuery(s);
            Assert.False(query.IsNull);                                          // the cover query, slot 0 the casualty
            var cover = new Vector3(6, -4, 0);
            s.Answer(query, cover);
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseSuppress, s.Phase);            // nobody has fired yet: he waits

            Fire(s, s.Members[0]); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseSuppress, s.Phase);            // one coverer is not "covering"
            Fire(s, s.Members[3]); s.Tick(); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);
            Assert.Equal(BehaviorNames.CarryCasualty, LastIntent(s, medic));
            var trace = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal(cover, trace.Orders[2].Point);
            Assert.Equal(casualty, trace.Orders[2].Target);
            Assert.Equal(medic, trace.Care.Medic);
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.ShotFired, trace.History[^1].Event);

            s.Teleport(casualty, cover + new Vector3(1, 0, 0));                  // he lies at the cover point
            s.Tick(); s.Tick();
            Assert.True(s.Finished(out var result));
            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.Equal(0, CasualtyCare.UncaredCount(s.Repo, s.Commander));      // cared for: not again
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13206</c> — a coverer POSTED by the squad's defence (his last order a CombatPosture with a post) is not stopped to suppress: he
        /// keeps his post (Stay — no new order); an unposted coverer still suppresses. 📐 front-trench-assault-under-drone: the drill's suppress stopped
        /// a man 4 m short of his trench bay and he stood on the bank above it. 🔴 Red-proof: the posted check dropped ⇒ the posted man is sent Suppress.
        /// </summary>
        [Fact]
        public void CE13206_CasualtyCare_APostedCovererKeepsHisPost_AnUnpostedOneSuppresses()
        {
            var (s, casualty, medic, enemy) = CareSquad();
            // the squad's defence posted him (its run's record: a CombatPosture with a post — a trench bay)
            if (!s.Repo.TryGetTable(typeof(SubordinateOrders), out _)) s.Repo.RegisterManagedComponent<SubordinateOrders>();
            s.Repo.SetManagedComponent(s.Commander, new SubordinateOrders(new[] { new SubordinateOrders.Entry(s.Members[0], BehaviorNames.CombatPosture,
                BehaviorOrigin.Superior, 1u, "{\"Post\":{\"Set\":true,\"Point\":[2,6,0],\"Radius\":0.6,\"Hole\":true}}") }));
            s.Order("{}", BehaviorNames.CasualtyCare);
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseSuppress, s.Phase);
            Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(s.Members[0]) && o.IntentId == BehaviorNames.Suppress);   // ★ posted: no stop-and-suppress, he keeps his post (Stay)
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[3]));        // unposted: suppresses as before
        }

        /// <summary>
        /// ⭐ <c>CE-2173</c> slice 3c (Air Operations §9j) — <c>SquadRecover</c>: a downed pilot who is NOT of the squad is brought to the
        /// named point (the LZ — no cover query) and KEPT on his carrier: the medic's <c>CarryCasualty</c> says <c>keep</c>, and the drill
        /// is done when the medic carries him there (not when he lies there). 🔴 Red-proof: the outsider branch off ⇒ the play fails at
        /// start (no member is down); <c>Keep</c> off ⇒ carried there is not done.
        /// </summary>
        [Fact]
        public void CE2173_SquadRecover_ADownedPilotNotOfTheSquad_IsCarriedToTheLz_AndKept()
        {
            var s = new Squad(members: 4);
            foreach (var m in s.Members)
                s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 100, MaxAmmo = 100, MagazineSize = 30, MagazineRounds = 30 });
            var medic = s.Members[2];
            s.Repo.GetComponentRW<Fdp.Core.CommandHierarchy.UnitSubordinate>(medic).Designation = Fdp.Core.CommandHierarchy.TacticalDesignation.Medic;
            var pilot = s.Repo.CreateEntity();
            s.Repo.AddComponent(pilot, new SimTransform { Position = new Vector3(20, 20, 0), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(pilot, new Fdp.Toolkit.Combat.Components.Health { Current = 20f, Max = 100f });
            s.Repo.AddComponent(pilot, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            s.Repo.AddComponent(pilot, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 777 });
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            map.Register(777, pilot);
            s.Repo.SetSingletonManaged(map);
            var lz = new Vector3(50, 0, 0);
            s.Order("{\"casualty\":777,\"to\":[50,0,0]}", BehaviorNames.SquadRecover);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
            Assert.True(CoverQuery(s).IsNull, "a named point: no cover query");
            for (int i = 0; i < 370; i++) s.Tick();                               // nobody to suppress: the medic goes after CoveringSeconds (5 s)
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);
            var carry = s.Orders.Last(o => o.Entity.Equals(medic));
            Assert.Equal(BehaviorNames.CarryCasualty, carry.IntentId);
            var dto = System.Text.Json.JsonSerializer.Deserialize<CarryCasualtyParamsJsonDto>(carry.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(dto.Keep, "he keeps him");
            Assert.Equal((lz.X, lz.Y), (dto.X, dto.Y));
            Assert.Equal(pilot, SquadDrillTrace.Of(s.Repo, s.Commander).Orders[2].Target);

            s.Repo.AddComponent(pilot, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = medic });   // he has him
            s.Tick(); s.Tick();
            Assert.False(s.Finished(out _), "carried, but not there yet");
            s.Teleport(medic, lz + new Vector3(1, 0, 0));
            s.Tick(); s.Tick();
            Assert.True(s.Finished(out var result));
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ R-c — the covering never comes (nobody fires): after <c>CoveringSeconds</c> the medic goes anyway, and the trace says
        /// it was a Timeout, not the gate. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2152_CasualtyCare_NoCoveringFire_TheMedicGoesAfterAWhile_AndTheTraceSaysTimeout()
        {
            var (s, _, medic, _) = CareSquad();
            s.Order("{}", BehaviorNames.CasualtyCare);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Answer(CoverQuery(s), new Vector3(6, -4, 0));
            for (int i = 0; i < 250; i++) s.Tick();                               // 4 s: the covering may still come (CE-2227 — 5 s)
            Assert.Equal(CasualtyCareManeuver.PhaseSuppress, s.Phase);
            for (int i = 0; i < 120; i++) s.Tick();                               // 6 s > CoveringSeconds (5 s)
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);
            Assert.Equal(BehaviorNames.CarryCasualty, LastIntent(s, medic));
            Assert.Equal(SquadDrillTrace.EventTimeout, SquadDrillTrace.Of(s.Repo, s.Commander).History[^1].Event);
        }

        /// <summary>⭐ R-c (§7.5.4 mid-rescue) — fire picks up while the medic is still WALKING to him: he is called back to where he waited,
        /// and the drill fails once he is back (the reaction decides again). 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2152_CasualtyCare_FireWhileTheMedicIsOnTheWay_CallsHimBack()
        {
            var (s, _, medic, _) = CareSquad();
            var waited = s.At(medic);
            s.Order("{}", BehaviorNames.CasualtyCare);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Answer(CoverQuery(s), new Vector3(6, -4, 0));
            Fire(s, s.Members[0]); Fire(s, s.Members[3]); s.Tick(); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);

            s.Teleport(medic, waited + new Vector3(0, 5, 0));                      // on his way
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseRecall, s.Phase);
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, medic));

            s.Teleport(medic, waited);
            s.Tick(); s.Tick();
            Assert.True(s.Finished(out var result));
            Assert.Equal(Fbt.NodeStatus.Failure, result);
        }

        /// <summary>⭐ <c>CE-2152</c> R-e — the medic's carry ENDED without the man (📐 measured live: he could not reach him, and the drill
        /// waited in Go while the man bled out): the play sends him again. 🔴 Red before: Go only waited for the man to lie in cover.</summary>
        [Fact]
        public void CE2152_CasualtyCare_AMedicWhoStoppedCarrying_IsSentAgain()
        {
            var (s, _, medic, _) = CareSquad();
            s.Order("{}", BehaviorNames.CasualtyCare);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Answer(CoverQuery(s), new Vector3(6, -4, 0));
            Fire(s, s.Members[0]); Fire(s, s.Members[3]); s.Tick(); s.Tick();
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);
            int sent = s.Orders.Count(o => o.Entity.Equals(medic) && o.IntentId == BehaviorNames.CarryCasualty);
            Assert.Equal(1, sent);
            s.Repo.AddComponent(medic, new BehaviorState());                                     // his brain runs nothing: the carry is over
            for (int i = 0; i < 200; i++) { s.Tick(); s.Repo.GetComponentRW<BehaviorState>(medic).ActiveBehaviorHash = 0; }   // 3.2 s
            Assert.Equal(CasualtyCareManeuver.PhaseGo, s.Phase);
            Assert.True(s.Orders.Count(o => o.Entity.Equals(medic) && o.IntentId == BehaviorNames.CarryCasualty) > sent);
        }

        // ── CE-2152 C-c R-d — the rescue decision inside the contact reaction ────────────────────────────────────────────────

        /// <summary>The care squad, everyone at full health but the casualty, the enemy pooled at <paramref name="enemyAt"/>; the casualty
        /// bleeds at <paramref name="bleed"/> of max per second.</summary>
        private static (Squad s, Entity casualty) RescueSquad(Vector3 enemyAt, float bleed)
        {
            var (s, casualty, _, enemy) = CareSquad();
            foreach (var m in s.Members)
                if (!m.Equals(casualty)) s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.InjuryThresholds>(casualty).BleedPerSecond = bleed;
            s.Teleport(enemy, enemyAt);
            s.Pool(enemy, enemyAt, reporters: 1);
            return (s, casualty);
        }

        private static void Seconds(Squad s, double seconds) { for (int i = 0; i < (int)(seconds / 0.016); i++) s.Tick(); }

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-c (R-d, §7.5.4) — a QUIET squad whose casualty no contact can see: after returning fire the reaction scores
        /// Rescue above Assault and Hold and runs the care drill. 🔴 Red before: the decision had no Rescue option.
        /// </summary>
        [Fact]
        public void CE2152_Rescue_AQuietSquad_HiddenCasualty_RescueWins()
        {
            var (s, _) = RescueSquad(new Vector3(0, 400, 0), bleed: 0.001f);   // beyond the no-terrain sight fallback (150 m)
            s.React(BehaviorNames.ReactToContact);
            Seconds(s, 4);
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>
        /// ⭐ R-d — HEAVY fire (under fire now, the enemy close enough to see the casualty): Rescue loses and the casualty waits; once the
        /// enemy is out of sight of him and the squad has been quiet, the reaction's re-decide (every 5 s) picks Rescue.
        /// 🔴 Red before: as above.
        /// </summary>
        [Fact]
        public void CE2152_Rescue_UnderHeavyFire_TheManWaits_ThenWhenQuiet_TheReDecideGoesForHim()
        {
            var (s, _) = RescueSquad(new Vector3(0, 60, 0), bleed: 0.001f);
            s.React(BehaviorNames.ReactToContact);
            for (int k = 0; k < 8; k++) { s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire); Seconds(s, 1); }
            Assert.NotEqual(CasualtyCareManeuver.ManeuverKind, s.Kind);

            var enemy = s.Repo.CreateEntity();                                   // the fight moves off: a contact far from him
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(0, 400, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(0, 400, 0), reporters: 1);
            Seconds(s, 16);                                                      // 10 s quiet + a 5 s re-decide
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ R-d — a man about to BLEED OUT under light fire (shot at 3 s ago, nobody sees him): the squad accepts the risk.
        /// 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2152_Rescue_AManAboutToBleedOut_UnderLightFire_RescueWins()
        {
            var (s, _) = RescueSquad(new Vector3(0, 400, 0), bleed: 0.012f);    // 25 % health ⇒ ~20 s left
            s.React(BehaviorNames.ReactToContact);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Seconds(s, 4);
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ R-d — the same man, NOT dying, under the same light fire: holding (or assaulting) wins — the contrast that makes
        /// the bleed-out case mean something. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2152_Rescue_AFreshCasualty_UnderLightFire_TheSquadFightsFirst()
        {
            var (s, _) = RescueSquad(new Vector3(0, 400, 0), bleed: 0.001f);
            s.React(BehaviorNames.ReactToContact);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Seconds(s, 3.2);
            Assert.NotEqual(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ R-d — a man down and NOTHING to fight (the pool is empty): the reaction does not decide, it brings him in.
        /// 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2152_Rescue_NothingToFight_TheReactionBringsHimInStraightAway()
        {
            var (s, _) = RescueSquad(new Vector3(0, 400, 0), bleed: 0.001f);
            s.ClearPool();
            s.React(BehaviorNames.ReactToContact);
            Seconds(s, 0.5);
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ R-d — the reaction is HOLDING (the casualty waited under fire) when the enemy is gone: the pool emptying must not
        /// end the reaction with the man left lying — it goes for him at once. 🔴 Red before this rail's fix: the hold ended "clear"
        /// before the 5-s re-decide and the casualty was abandoned (found while writing the `-heavy` demo).</summary>
        [Fact]
        public void CE2152_Rescue_TheEnemyGoneWhileHolding_DoesNotLeaveTheMan()
        {
            var (s, _) = RescueSquad(new Vector3(0, 60, 0), bleed: 0.001f);   // close enough to see him: no rescue while he is there
            s.React(BehaviorNames.ReactToContact);
            for (int k = 0; k < 5; k++) { s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire); Seconds(s, 1); }
            Assert.NotEqual(CasualtyCareManeuver.ManeuverKind, s.Kind);
            s.ClearPool();
            Seconds(s, 0.5);
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ R-e — the enemy is KILLED but the squad still remembers him (the pool is rebuilt from the members' memories, which
        /// keep him until they fade — measured live on <c>ua-casualty-care-heavy</c>): there is nothing left to fight, so the squad goes
        /// for the man now, not when the memory fades. 🔴 Red before: "nothing to fight" was "the pool is empty".</summary>
        [Fact]
        public void CE2152_Rescue_TheEnemyKilledButStillRemembered_TheSquadGoesForHim()
        {
            var (s, _) = RescueSquad(new Vector3(0, 60, 0), bleed: 0.001f);
            s.React(BehaviorNames.ReactToContact);
            for (int k = 0; k < 5; k++) { s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire); Seconds(s, 1); }
            Assert.NotEqual(CasualtyCareManeuver.ManeuverKind, s.Kind);
            var enemy = PooledEnemy(s);
            s.Repo.AddComponent(enemy, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });   // dead, still pooled
            Seconds(s, 0.5);
            Assert.Equal(CasualtyCareManeuver.ManeuverKind, s.Kind);
        }

        private static Entity PooledEnemy(Squad s)
        {
            ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
            var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
            return new Entity((ulong)span[0].EntityId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8321</c> — a bound never takes a man past the overwatch's support: Bravo's front man (his teammate left behind — 📐 live
        /// village-street-mg-flank: a stalled move held the element's centre back, and each bound sent the front man 30 m beyond where he stood,
        /// 75 m ahead of his overwatch) is ordered no farther than <see cref="BoundingOverwatchPlay.MaxLeadMetres"/> from Alpha's centre; one
        /// already that far holds where he stands. 🔴 Red-proof: the clamp dropped ⇒ 30 m past where he stands ⇒ red.
        /// </summary>
        [Fact]
        public void CE8321_ABound_NeverTakesAManPastTheOverwatchsSupport()
        {
            foreach (float ahead in new[] { 40f, 70f })
            {
                var s = new Squad(members: 4);
                s.Order("{\"Objective\":[0,300,0],\"BoundMetres\":30,\"ArrivalRadius\":15}");
                s.Tick(); s.Tick(); s.Tick();
                var first = s.LastObjectives();
                var alpha = s.Members.Take(2).ToArray();
                var bravo = s.Members.Skip(2).ToArray();
                foreach (var m in alpha) s.Teleport(m, first[m]);                                  // Alpha arrives, 30 m north
                var watch = (s.At(alpha[0]) + s.At(alpha[1])) * 0.5f;
                s.Teleport(bravo[1], new Vector3(s.At(bravo[1]).X, watch.Y + ahead, 0f));          // Bravo's front man far ahead, his mate behind
                s.Orders.Clear();
                s.Tick(); s.Tick();
                Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
                var to = s.LastObjectives()[bravo[1]];
                float lead = Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(watch.X, watch.Y));
                if (ahead >= BoundingOverwatchPlay.MaxLeadMetres)
                    Assert.True(Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(s.At(bravo[1]).X, s.At(bravo[1]).Y)) < 0.5f, "already that far: he holds, no farther");
                else
                    Assert.True(lead <= BoundingOverwatchPlay.MaxLeadMetres + 0.5f, $"{ahead} m ahead: ordered {lead:0.0} m from the overwatch");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2535</c> — a man BEHIND the overwatch is not past it: Bravo's straggler, 80 m behind Alpha's centre (📐 of-platoon-attack:
        /// Squad 1's leader, left 108 m back by a stress break, was ordered his own spot every bound — CE-8321's distance clamp read "behind"
        /// as "too far ahead" — so his element and the assault were never set), is ordered forward, at least to the overwatch's line.
        /// 🔴 Red-proof: the behind-branch dropped ⇒ he is ordered where he stands ⇒ red.
        /// </summary>
        [Fact]
        public void CE2535_AManBehindTheOverwatch_ClosesUp_NeverHoldsWhereHeIs()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,300,0],\"BoundMetres\":30,\"ArrivalRadius\":15}");
            s.Tick(); s.Tick(); s.Tick();
            var first = s.LastObjectives();
            var alpha = s.Members.Take(2).ToArray();
            var bravo = s.Members.Skip(2).ToArray();
            foreach (var m in alpha) s.Teleport(m, first[m]);                                  // Alpha arrives, 30 m north
            var watch = (s.At(alpha[0]) + s.At(alpha[1])) * 0.5f;
            s.Teleport(bravo[1], new Vector3(s.At(bravo[1]).X, watch.Y - 80f, 0f));            // Bravo's straggler far behind
            var from = s.At(bravo[1]);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            var to = s.LastObjectives()[bravo[1]];
            Assert.True(to.Y >= watch.Y - 0.5f, $"80 m behind: ordered to y {to.Y:0.0}, the overwatch's line is y {watch.Y:0.0} (he stood at y {from.Y:0.0})");
        }

        [Fact]
        public void CE507_BoundingOverwatch_ABoundThatNeverCompletes_TimesOut_AndTheOtherElementMoves()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundTimeoutSeconds\":0.1}");
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            for (int i = 0; i < 10; i++) s.Tick();                                    // 0.16 s, nobody moved
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2284</c> — an objective the squad cannot reach (📌 pc-urban-ambush: a flank point behind the buildings; both elements
        /// stood at the wall face while every bound re-issued the same blocked line for 9 minutes, so the squad never reported Set and the
        /// platoon never assaulted): after <see cref="BoundingOverwatchPlay.StallsToSet"/> bounds in a row that time out having gained
        /// under <see cref="BoundingOverwatchPlay.StallMetres"/>, the drill ends SUCCEEDED — set where it stands. One stall alone does not.
        /// ✅ Red-proof: the stall rule removed ⇒ it runs on.
        /// </summary>
        [Fact]
        public void CE2284_BoundingOverwatch_BoundsThatGainNothing_EndSet_WhereTheSquadStands()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundTimeoutSeconds\":0.1}");
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            bool done = false;
            for (int i = 0; i < 10 && !done; i++) { s.Tick(); done = s.Finished(out _); }   // the first bound times out, nobody moved
            Assert.False(done, "one stall: still bounding");
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            var result = Fbt.NodeStatus.Running;
            for (int i = 0; i < 30 && !done; i++) { s.Tick(); done = s.Finished(out result); }   // the second stalls too
            Assert.True(done, "two stalls in a row: set where it stands");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        // ── ⭐ CE-2123 (S1) — suppress and manoeuvre on the generic runner ─────────────────────────────────────────────────────────

        private static Entity Enemy(Squad s, Vector3 at)
        {
            var e = s.Repo.CreateEntity();
            s.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            return e;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2123</c> S1 — the members who REPORTED the enemy hold and fire (base of fire); the rest hold until the COMMANDER's
        /// own flank query answers (measured from a base member, aimed at the enemy), then go there as an assault; at the flank the
        /// table's Assaulting phase sends them through the enemy's position, and reaching it ends the drill. 📄 DESIGN_Squad_Tactics §3.3.
        /// </summary>
        [Fact]
        public void CE2123_SuppressAndManeuver_TheSeersHold_TheRestFlankWhereTheLeaderAsks_ThenAssaultThrough()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b1100);          // members 2 and 3 see him (not the first half)
            s.Order("{}", BehaviorNames.SuppressAndManeuver);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            Assert.Equal(SuppressAndManeuverManeuver.PhaseSuppressing, s.Phase);
            var first = s.LastOrders();
            Assert.Equal(4, first.Count);
            foreach (var m in s.Members) Assert.Equal((BehaviorNames.CombatPosture, s.At(m)), first[m]);   // everyone holds until the terrain answers

            var query = s.AwaitFlank();
            Assert.False(query.IsNull, "the commander owns a flank query");
            var cfg = s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(query);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindFlankingPosition.BlueprintId, cfg.BlueprintId);
            Assert.Equal(s.Members[2], cfg.ContextSlot0);                            // measured from a member that sees the enemy
            Assert.Equal(enemy, cfg.ContextSlot1);                                   // aimed at the enemy

            s.Orders.Clear();
            s.Answer(query, new Vector3(40f, 60f, 0f));
            s.Tick(); s.Tick();
            var flank = s.LastOrders();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(40f, 60f, 0f)), flank[s.Members[0]]);   // the two who did NOT see him MOVE
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(40f, 60f, 0f)), flank[s.Members[1]]);
            Assert.Equal((BehaviorNames.CombatPosture, s.At(s.Members[2])), flank[s.Members[2]]);     // the base (the seers) keeps holding
            Assert.True(s.FlankQuery().IsNull, "the answered query goes");

            s.Orders.Clear();
            s.Teleport(s.Members[0], new Vector3(39f, 60f, 0f));
            s.Teleport(s.Members[1], new Vector3(41f, 61f, 0f));
            s.Tick(); s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.PhaseAssaulting, s.Phase);
            var through = s.LastOrders();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(0f, 60f, 0f)), through[s.Members[0]]);   // onto the enemy's position

            s.Teleport(s.Members[0], new Vector3(2f, 60f, 0f));
            s.Teleport(s.Members[1], new Vector3(1f, 58f, 0f));
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "the assault through the position ends the drill");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-2281</c> DA-19 — the squad's MACHINE GUNNER goes to the base of fire whoever saw the enemy: members 2 and 3
        /// report him, member 1 carries the MG ⇒ he holds and fires with them, and only member 0 flanks. ✅ Red-proof: the role pass
        /// removed ⇒ member 1 flanks.</summary>
        [Fact]
        public void CE2281_SuppressAndManeuver_TheMachineGunnerJoinsTheBaseOfFire()
        {
            var s = new Squad(members: 4);
            ref var sub = ref s.Repo.GetComponentRW<UnitSubordinate>(s.Members[1]);
            sub.Designation = TacticalDesignation.MachineGunner;
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b1100);
            s.Order("{}", BehaviorNames.SuppressAndManeuver);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Orders.Clear();
            s.Answer(s.AwaitFlank(), new Vector3(40f, 60f, 0f));
            s.Tick(); s.Tick();
            var flank = s.LastOrders();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(40f, 60f, 0f)), flank[s.Members[0]]);   // the one rifleman who did not see him
            Assert.Equal((BehaviorNames.CombatPosture, s.At(s.Members[1])), flank[s.Members[1]]);     // the MG holds with the base
        }

        /// <summary>⭐ <c>CE-2123</c> — no flank to be had (an empty answer): the assault goes straight through.</summary>
        [Fact]
        public void CE2123_SuppressAndManeuver_NoFlankPoint_TheAssaultGoesStraightThrough()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0001);
            s.Order("{}", BehaviorNames.SuppressAndManeuver);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Orders.Clear();
            s.Answer(s.AwaitFlank(), null);
            s.Tick(); s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.PhaseAssaulting, s.Phase);
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(0f, 60f, 0f)), s.LastOrders()[s.Members[3]]);
        }

        /// <summary>⭐ <c>CE-2123</c> — the enemy down ends the drill in Success; ordered before any contact, the commander WAITS (no
        /// orders) and starts the moment the squad pools an identified enemy.</summary>
        [Fact]
        public void CE2123_SuppressAndManeuver_EndsWhenTheEnemyIsDown_AndWaitsForContact()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Order("{}", BehaviorNames.SuppressAndManeuver);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 0f;
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);

            var early = new Squad(members: 4);
            early.Order("{}", BehaviorNames.SuppressAndManeuver);
            done = false;
            for (int i = 0; i < 6 && !done; i++) { early.Tick(); done = early.Finished(out result); }
            Assert.False(done, "no contact yet: the commander waits");
            Assert.Empty(early.Orders);
            var later = Enemy(early, new Vector3(0f, 60f, 0f));
            early.Pool(later, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            early.Tick(); early.Tick(); early.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.Equal(4, early.LastOrders().Count);                               // contact: the drill starts
        }

        /// <summary>⭐ <c>CE-2534</c> (Squad Tactics §7.10: an attack is carried through) — the drill's threat down while a second enemy at his
        /// POSITION (8 m off) still fights: the drill goes on against him; only when he is down too does it end in Success. An enemy far from it
        /// (100 m) is another fight, not this position. 📐 uf-corner-assault: the named Red leader fell first and the squad held while his
        /// rifleman fired on. 🔴 Red-proof: no retarget ⇒ Success with the rifleman still up.</summary>
        [Fact]
        public void CE2534_SuppressAndManeuver_TheThreatDown_ItCarriesThroughOnTheNextManAtHisPosition()
        {
            var s = new Squad(members: 4);
            var leader = Enemy(s, new Vector3(0f, 60f, 0f));
            var rifleman = Enemy(s, new Vector3(8f, 60f, 0f));
            var far = Enemy(s, new Vector3(0f, 160f, 0f));
            void PoolAll()
            {
                ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
                var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                    ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
                span[0] = new SquadContact { EntityId = (long)leader.PackedValue, PositionX = 0f, PositionY = 60f, ThreatScore = 2f, SourceMembersMask = 0b0011 };   // the drill's threat
                span[1] = new SquadContact { EntityId = (long)rifleman.PackedValue, PositionX = 8f, PositionY = 60f, ThreatScore = 1f, SourceMembersMask = 0b0011 };
                span[2] = new SquadContact { EntityId = (long)far.PackedValue, PositionX = 0f, PositionY = 160f, ThreatScore = 0.5f, SourceMembersMask = 0b0011 };
                squad.Contacts.Count = 3;
            }
            PoolAll();
            s.Order("{}", BehaviorNames.SuppressAndManeuver);
            s.Tick(); s.Tick(); s.Tick();
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(leader).Current = 0f;
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { PoolAll(); s.Tick(); done = s.Finished(out result); }
            Assert.False(done, "his rifleman at the same position still fights: the attack carries through");
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(rifleman).Current = 0f;
            for (int i = 0; i < 6 && !done; i++) { PoolAll(); s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "the position is down (the enemy 100 m off is another fight)");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-2123</c> S1-G — a resumed task keeps its state but sends nothing again (Decision Layer §4.9); the runner
        /// notices the gap in its own ticks and re-sends every member's order, so a reaction's orders do not stand.</summary>
        [Fact]
        public void CE2123_AfterAPause_TheRunnerReSendsEveryOrder()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(4, s.LastOrders().Count);
            s.Orders.Clear();
            s.Tick();
            Assert.Empty(s.Orders);                                                  // nothing new while running
            s.Pause(1.0);
            s.Tick(); s.Tick();
            Assert.Equal(4, s.LastOrders().Count);                                   // back from the pause: every order again
        }

        // ── ⭐ CE-2123 (S2) — react to contact ─────────────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ S2-G — a drill paused under a reaction finds the squad state ANOTHER drill left (here a suppress drill that
        /// ended Aborted, whose id 2 is bounding's own abort id, and a swapped partition): it restores its own kind, phase and
        /// partition, re-sends every order and carries on. ✅ Red-proof: skip the re-take ⇒ the bounding ends in Failure.</summary>
        [Fact]
        public void CE2123_S2G_ADrillResumedAfterAnotherDrill_RestoresItsOwnSquadState_AndCarriesOn()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, s.Kind);
            var alpha = s.Members.Take(2).ToArray();

            ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);   // another drill ran meanwhile
            squad.ManeuverKind = SuppressAndManeuverManeuver.ManeuverKind;
            squad.PhaseId = SuppressAndManeuverManeuver.PhaseAborted;
            for (int i = 0; i < 4; i++) squad.Elements.MemberElements[i] = (byte)(i < 2 ? 1 : 0);
            s.Pause(1.0);
            s.Orders.Clear();
            s.Tick(); s.Tick();

            Assert.False(s.Finished(out _), "the bounding keeps going");
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, s.Kind);
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            var orders = s.LastOrders();
            Assert.Equal(4, orders.Count);                                            // every order sent again
            foreach (var m in alpha) Assert.Equal(BehaviorNames.AdvanceTo, orders[m].Intent);   // its OWN movers move
        }

        /// <summary>⭐ S2 §4.3 — the reaction holds and returns fire (every member CombatPosture where it stands), then a squad that
        /// outmatches the enemy ASSAULTS: the suppress-and-manoeuvre drill starts and the leader asks for a flank.</summary>
        [Fact]
        public void CE2123_ReactToContact_HoldsAndReturnsFire_ThenAStrongSquadAssaults()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);
            var hold = s.LastOrders();
            Assert.Equal(4, hold.Count);
            foreach (var m in s.Members) Assert.Equal((BehaviorNames.CombatPosture, s.At(m)), hold[m]);
            // ⭐ CE-2297 slice 2a (R-2055) — a holder STAYS: arriving at his own spot does not end his posture
            Assert.All(s.Orders.Where(o => o.IntentId == BehaviorNames.CombatPosture), o => Assert.True(
                System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).Stay));

            for (int i = 0; i < 10; i++) s.Tick();                                   // past DecideAfterSeconds
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);
            Assert.False(s.AwaitFlank().IsNull, "the leader asks the terrain for a flank");
        }

        /// <summary>⭐⭐ <c>CE-2158</c> F-e (§7.6.3) — a FAR contact is CLOSED on first: the assault starts as fire and movement toward
        /// where the contact stands; once MOST of the squad is within <c>CloseMetres</c> (one man left behind does not hold it back) the
        /// flank (suppress and manoeuvre) takes over and the leader asks the terrain for it. 🔴 Red before: the assault went straight to
        /// the flank at any range; red-proved also with the "most" rule removed (the stuck man's half never arrives).</summary>
        [Fact]
        public void CE2158_ReactToContact_AFarContact_IsClosedByFireAndMovement_ThenFlanked()
        {
            var s = new Squad(members: 4);
            var far = new Vector3(0f, 150f, 0f);
            var enemy = Enemy(s, far);
            s.Pool(enemy, far, reporters: 0b0011);
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();                                   // past DecideAfterSeconds

            Assert.Equal(FireAndMovementManeuver.ManeuverKind, s.Kind);              // closing, not flanking from 150 m
            Assert.True(s.FlankQuery().IsNull, "no flank asked while the squad closes");

            foreach (var m in s.Members.Skip(1)) s.Teleport(m, s.At(m) + new Vector3(0f, 110f, 0f));   // MOST of the squad within 50 m;
            for (int i = 0; i < 4; i++) s.Tick();                                                       // member 0 stays behind (stuck)
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);
            Assert.False(s.AwaitFlank().IsNull, "closed: the leader asks the terrain for a flank");
        }

        /// <summary>⭐ S2-F — an outmatched squad BREAKS CONTACT: the leader asks for a point the enemy cannot see; element 0 goes toward it
        /// while element 1 holds and fires, then element 1 goes; both there ⇒ Success. ⭐ CE-2460: with no cover on the way each bound is ONE
        /// rush of <see cref="BreakContactPlay.BoundMetres"/> toward the point. ✅ Red-proof: the fallback back to the answer ⇒ red.</summary>
        [Fact]
        public void CE2123_ReactToContact_AnOutmatchedSquadBreaksContact_ElementByElement_ToTheLeadersRetreatPoint()
        {
            var s = new Squad(members: 2);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            var query = s.RetreatQuery();
            Assert.False(query.IsNull, "the leader asks the terrain for a hidden point");
            var cfg = s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(query);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindSafeRetreatPoint.BlueprintId, cfg.BlueprintId);

            var hidden = new Vector3(-40f, -30f, 0f);
            s.Answer(query, hidden);
            s.Tick(); s.Tick();
            s.Answer(s.BreakCoverQuery(), null);   // ⭐ CE-2460 — no cover on the way: ONE rush (BoundMetres) toward the answer, not the whole way
            s.Orders.Clear();
            s.Tick(); s.Tick();
            var first = s.LastOrders();
            var at0 = s.At(s.Members[0]);
            var rush0 = SquadCover.OneRush(at0, hidden, BreakContactPlay.BoundMetres);
            Assert.Equal(BehaviorNames.AdvanceTo, first[s.Members[0]].Intent);
            Assert.True(Vector3.Distance(first[s.Members[0]].Objective, rush0) < 0.5f, $"one rush toward the answer {rush0}, not the answer: {first[s.Members[0]].Objective}");
            Assert.Equal(BehaviorNames.CombatPosture, first[s.Members[1]].Intent);   // covering

            s.Teleport(s.Members[0], rush0);
            s.Tick(); s.Tick();
            s.Answer(s.BreakCoverQuery(), null);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            var at1 = s.At(s.Members[1]);
            var second = s.LastOrders()[s.Members[1]];
            Assert.Equal(BehaviorNames.AdvanceTo, second.Intent);
            Assert.True(Vector3.Distance(second.Objective, SquadCover.OneRush(at1, hidden, BreakContactPlay.BoundMetres)) < 0.5f, $"element 1 rushes too: {second.Objective}");

            s.Teleport(s.Members[0], hidden);

            s.Teleport(s.Members[1], hidden);
            bool done = false; Fbt.NodeStatus result = default;
            // ⭐ CE-2466 R2 — the enemy is still there: the squad RALLIES (a hold of AfterContact.RallySeconds) before the reaction ends
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.False(done, "the squad rallies first");
            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);
            for (int i = 0; i < 60 * 40 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐⭐ <c>CE-2460</c> (user `2026-11-20`, the lean; Urban Fight Suite U1) — BREAK CONTACT BOUNDS COVER TO COVER: with a cover point on the way
        /// (≤ <see cref="BreakContactPlay.BoundMetres"/> nearer the retreat answer) the mover bounds THERE, not straight to the answer; meanwhile (the picks being
        /// made) he holds. 📐 Live before: <c>uf-car-shootout</c>, one ~50 m bound across the open in the enemy's sight. ✅ Red-proof: <c>OrderFor</c> back to
        /// the answer ⇒ red.</summary>
        [Fact]
        public void CE2460_BreakContact_BoundsCoverToCover_TowardTheAnswer()
        {
            var s = new Squad(members: 2);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            var hidden = new Vector3(-40f, -30f, 0f);
            s.Answer(s.RetreatQuery(), hidden);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Equal(BehaviorNames.CombatPosture, s.LastOrders()[s.Members[0]].Intent);   // waiting for the picks: a hold, not the long run
            var me = s.At(s.Members[0]);
            var dir = Vector3.Normalize(hidden - me);
            var cover = me + dir * 10f;                                                       // a cover point 10 m toward the answer
            var q = s.BreakCoverQuery();
            Assert.False(q.IsNull, "the commander asks the terrain for cover on the way");
            s.Answer(q, cover);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            var bound = s.LastOrders()[s.Members[0]];
            Assert.Equal(BehaviorNames.AdvanceTo, bound.Intent);
            Assert.True(Vector3.Distance(bound.Objective, cover) < 0.5f, $"bounds to the cover point {cover}, not the answer: {bound.Objective}");
        }

        /// <summary>⭐ <c>CE-2351</c> (user, option 1) — a squad ORDERED TO HOLD does not break contact on its own: outmatched (six in the
        /// pool), the reaction paused on <c>SquadHold</c> holds instead of breaking; the same squad on a bound breaks as before.
        /// ✅ Red-proof: <c>Firm</c> removed ⇒ the held squad breaks contact too.</summary>
        [Theory]
        [InlineData("SquadHold", "{}", false)]
        [InlineData("InfantrySquadHold", "{}", false)]   // ⭐ CE-4609 / CE-4612 — Order.Hold's routed behaviour: a Hold by its KIND, not its name
        [InlineData("BoundingOverwatch", "{\"Objective\":[0,100,0],\"BoundMetres\":30}", true)]
        public void CE2351_ReactToContact_ASquadOrderedToHold_DoesNotBreakContact_OnItsOwn(string task, string json, bool breaks)
        {
            var s = new Squad(members: 2);
            s.Order(json, task);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 6; i++) s.Tick();
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            Assert.Equal(task, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            for (int i = 0; i < 250; i++) s.Tick();   // 4 s: past the return-fire hold, the choice made
            Assert.Equal(breaks, s.Kind == BreakContactManeuver.ManeuverKind);
        }

        private const string CE2453House = """
            { "type": "Feature", "properties": { "kind": "building", "label": "H",
                "building": { "footprint": [[0,0],[10,0],[10,8],[0,8]],
                  "storeys": [ { "height": 3, "walls": [
                    { "from": [0,0], "to": [10,0], "thickness": 0.3, "openings": [ { "kind": "door", "at": 5, "width": 1.0 } ] },
                    { "from": [10,0], "to": [10,8], "thickness": 0.3 },
                    { "from": [10,8], "to": [0,8], "thickness": 0.3 }, { "from": [0,8], "to": [0,0], "thickness": 0.3 } ] } ] } },
              "geometry": { "type": "Point", "coordinates": [0, 0] } }
            """;

        /// <summary>⭐⭐ <c>CE-2453</c> (Building Clearing CB-66 / CB-72; the <c>NotDefending</c> precedent) — a squad CLEARING a house whose contact is INSIDE
        /// that house keeps clearing (its room drill answers: the heard man suspects the room); a contact in the STREET still pauses the clear with
        /// <c>ReactToContact</c>; a squad on any other order reacts as before. 📐 Live before: <c>ia-area-defend</c>, the clearer held at the door 60 s+.
        /// ✅ Red-proof: the condition always true ⇒ the inside case reacts ⇒ red.</summary>
        [Theory]
        [InlineData(5f, 4f, false)]     // inside the house he is at the door of ⇒ the drill answers
        [InlineData(5f, -30f, true)]    // in the street ⇒ the SOP reacts
        public void CE2453_AClearingSquad_KeepsClearing_WhenItsContactIsInTheHouse_ButReactsToOneInTheStreet(float x, float y, bool reacts)
        {
            var s = new Squad(members: 2);
            s.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{ \"type\": \"FeatureCollection\", \"features\": [ " + CE2453House + " ] }", "range"));
            s.Order("{\"Point\":[5,4,0]}", BehaviorNames.ClearBuilding);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(Hrot.AI.Behaviors.Orders.OrderKind.ClearBuilding, Hrot.AI.Behaviors.Orders.CurrentOrders.Of(s.Repo, s.Commander).Kind);
            s.PoolMany(1, new Vector3(x, y, 0f));
            Assert.Equal(reacts, RoomSuspicion.NotClearingItsContact(s.Commander, s.Repo));
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();
            if (reacts) Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            else Assert.NotEqual(BehaviorNames.ReactToContact, s.TaskName);
        }

        /// <summary>⭐ <c>CE-2454</c> (Aggregate Squad D-5 / §5) — a LONE man clearing a house, shot at from the street, cannot fix and flank: once
        /// the return-fire hold is over the reaction ENDS and the clear resumes (he fights from its own posture). A lone man on a march, and a
        /// squad of two on the clear, are unchanged (hold until clear · the flank). 📐 Live before: <c>ia-area-defend</c>, Blue East held 46 s in
        /// the open 20 m from House A until the contact was forgotten. ✅ Red-proof: <c>PressesOn</c> always false ⇒ the lone clearer holds.</summary>
        [Theory]
        [InlineData(1, "ClearBuilding", "{\"Point\":[5,4,0]}", true)]
        [InlineData(1, "SquadMarch", "{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", false)]
        [InlineData(2, "ClearBuilding", "{\"Point\":[5,4,0]}", false)]
        public void CE2454_ALoneClearer_PressesOn_WhenHeCannotAssault(int members, string task, string json, bool pressesOn)
        {
            var s = new Squad(members: members);
            s.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{ \"type\": \"FeatureCollection\", \"features\": [ " + CE2453House + " ] }", "range"));
            s.Order(json, task);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 4; i++) s.Tick();
            var enemy = Enemy(s, new Vector3(5f, -30f, 0f));
            s.Pool(enemy, new Vector3(5f, -30f, 0f), reporters: 0b0001);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            for (int i = 0; i < 300; i++) s.Tick();   // 5 s: past the 3 s return-fire hold, the assault tried
            Assert.Equal(pressesOn, s.TaskName == task);
            if (!pressesOn) Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
        }

        /// <summary>⭐ <c>CE-2457</c> (Urban Fight Suite U1) — a squad with NO task that still knows an enemy HOLDS (the SOP's last row, do-when-idle
        /// <c>SquadHold</c>: every man <c>CombatPosture</c> where he is) instead of its men standing about; with no enemy known it stays idle; a squad
        /// with an order keeps it. 📐 Live before: <c>uf-car-shootout</c>, both squads broke contact and the survivors stood in the street 60–120 s.
        /// ✅ Red-proof: <c>KnowsAnEnemy</c> always false ⇒ the squad stays idle ⇒ red.</summary>
        [Theory]
        [InlineData(null, true, true)]
        [InlineData(null, false, false)]
        [InlineData("SquadMarch", true, false)]
        public void CE2457_ASquadWithNoTask_HoldsWhileItKnowsAnEnemy(string? task, bool enemy, bool holds)
        {
            var s = new Squad(members: 2);
            if (task != null) s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", task);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 4; i++) s.Tick();
            var far = new Vector3(0f, 200f, 0f);
            if (enemy) s.Pool(Enemy(s, far), far, reporters: 0b0001);   // known, far off: no fresh contact edge, nothing to react to
            for (int i = 0; i < SopReactionFrames + 30; i++) s.Tick();
            Assert.Equal(holds, s.TaskName == BehaviorNames.SquadHold);
            if (holds) Assert.All(s.Members, m => Assert.Equal(BehaviorNames.CombatPosture, s.LastOrders()[m].Intent));
            if (task != null) Assert.Equal(task, s.TaskName);
        }

        /// <summary>⭐ <c>CE-2617</c> — a squad UNDER A LIVE PLATOON whose task ended (no order) and that still knows an enemy HOLDS too (do-when-idle
        /// <c>SquadHold</c>, the row above the platoon's) — before, the <c>UnderCommand</c> row won first and the squad's men stood in the open until the
        /// platoon ordered again (📐 <c>of-platoon-flank-contact</c>: 5–20 s). With no enemy known it stays idle; an order is kept (the platoon's). The
        /// platoon still reacts for it: <c>CE2358_*</c>. 🔴 Red-proof: the new row's <c>KnowsAnEnemy</c> forced false ⇒ the platoon's squad stays idle ⇒ red.</summary>
        [Theory]
        [InlineData(null, true, true)]
        [InlineData(null, false, false)]
        [InlineData("SquadMarch", true, false)]
        public void CE2617_ASquadUnderAPlatoon_WithNoTask_HoldsWhileItKnowsAnEnemy(string? task, bool enemy, bool holds)
        {
            var s = new Squad(members: 2);
            var platoon = s.Repo.CreateEntity();
            s.Repo.AddComponent(platoon, new UnitEntity());
            s.Repo.AddComponent(s.Commander, new UnitSubordinate { Commander = platoon });
            if (task != null) s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", task);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 4; i++) s.Tick();
            var far = new Vector3(0f, 200f, 0f);
            if (enemy) s.Pool(Enemy(s, far), far, reporters: 0b0001);
            for (int i = 0; i < SopReactionFrames + 30; i++) s.Tick();
            Assert.Equal(holds, s.TaskName == BehaviorNames.SquadHold);
            if (task != null) Assert.Equal(task, s.TaskName);
        }

        /// <summary>⭐⭐ <c>CE-4612</c> (R-2088…R-2090; DESIGN_Orders_Params_Entity_Classes.md §15) — the squad's ORDER, typed and derived: a
        /// superior's <c>SquadHold</c> reads as a Hold with a request id; a reaction PAUSES it and the order is the same order (kind, request
        /// id), marked paused; the SOP's own task is no order. ✅ Red-proofs: the paused arm of <c>CurrentOrders.Of</c> dropped ⇒ None under the
        /// reaction · <c>PauseRecord</c> not copying the request id ⇒ a different id.</summary>
        [Fact]
        public void CE4612_TheSquadsOrder_IsTyped_AndAReactionPausesTheSameOrder_NotAnotherOne()
        {
            var s = new Squad(members: 2);
            s.Order("{}", BehaviorNames.SquadHold);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 6; i++) s.Tick();
            var held = Hrot.AI.Behaviors.Orders.CurrentOrders.Of(s.Repo, s.Commander);
            Assert.True(held.Exists);
            Assert.Equal(Hrot.AI.Behaviors.Orders.OrderKind.Hold, held.Kind);
            Assert.Equal(BehaviorOrigin.Superior, held.Origin);
            Assert.NotEqual(System.Guid.Empty, held.RequestId);
            Assert.False(held.Paused);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            var paused = Hrot.AI.Behaviors.Orders.CurrentOrders.Of(s.Repo, s.Commander);
            Assert.True(paused.Paused);
            Assert.Equal(Hrot.AI.Behaviors.Orders.OrderKind.Hold, paused.Kind);
            Assert.Equal(held.RequestId, paused.RequestId);
            Assert.True(ReactToContactBehavior.HoldsFirm(s.Repo, s.Commander));
            // the SOP's own choice is no order
            var idle = new Squad(members: 2);
            idle.StartSop("BasicSquadSop");
            for (int i = 0; i < 6; i++) idle.Tick();
            Assert.False(Hrot.AI.Behaviors.Orders.CurrentOrders.Of(idle.Repo, idle.Commander).Exists);
            Assert.Equal(Hrot.AI.Behaviors.Orders.OrderKind.Defend, Hrot.AI.Behaviors.Orders.OrderKinds.Of(Fdp.Toolkit.Behavior.BehaviorHash.FromName(BehaviorNames.SquadDefend)));
            Assert.Equal(Hrot.AI.Behaviors.Orders.OrderKind.Hold, Hrot.AI.Behaviors.Orders.OrderKinds.Of(Fdp.Toolkit.Behavior.BehaviorHash.FromName(BehaviorNames.InfantrySquadHold)));
        }

        /// <summary>⭐⭐ <c>CE-4621</c> M-3 (CD-1/CD-2, R-4263) — the ONE conduct table THE ONE GATE reads is built from the real declarations:
        /// a reaction's <c>[Behavior(Conduct = …)]</c> and its order kind's row in <c>OrderConduct</c> (a Dash forbids all four; Defend / Hold the
        /// leaving of the position, which <c>HoldsFirm</c> reads too). ✅ Red-proof: drop the <c>Install</c> call in <c>OrderKinds.Build</c> ⇒ red.</summary>
        [Fact]
        public void CE4621_TheConductTable_IsBuiltFromTheDeclarations_AndTheOrderKinds()
        {
            Hrot.AI.Behaviors.Orders.OrderKinds.Build();
            int H(string n) => Fdp.Toolkit.Behavior.BehaviorHash.FromName(n);
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.Dismounts | Fdp.Toolkit.Behavior.Conduct.Halts, Fdp.Toolkit.Behavior.BehaviorConduct.Of(H(BehaviorNames.SquadDismount)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.Halts | Fdp.Toolkit.Behavior.Conduct.SeeksCover, Fdp.Toolkit.Behavior.BehaviorConduct.Of(H(BehaviorNames.ShelterFromAir)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.Halts | Fdp.Toolkit.Behavior.Conduct.SeeksCover, Fdp.Toolkit.Behavior.BehaviorConduct.Of(H(BehaviorNames.ReactToContact)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.None, Fdp.Toolkit.Behavior.BehaviorConduct.Of(H(BehaviorNames.PushThrough)));   // drives on: nothing to forbid
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.LeavesRoute, Fdp.Toolkit.Behavior.BehaviorConduct.ForbiddenBy(H(BehaviorNames.SquadDefend)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.LeavesRoute, Fdp.Toolkit.Behavior.BehaviorConduct.ForbiddenBy(H(BehaviorNames.InfantrySquadHold)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.None, Fdp.Toolkit.Behavior.BehaviorConduct.ForbiddenBy(H(BehaviorNames.SquadMarch)));
            Assert.Equal(Fdp.Toolkit.Behavior.Conduct.All, Hrot.AI.Behaviors.Orders.OrderConduct.Forbids(Hrot.AI.Behaviors.Orders.OrderKind.Dash));
            // ⭐ no current reaction declares LeavesRoute ⇒ a Defend / Hold order refuses no reaction (lane decision; HoldsFirm keeps its job)
            //   ⭐ CE-4624 MS-B1 — the ONE ruled exception: MineStrike declares Halts | LeavesRoute (Minefields MR-6, R-4272) — a unit holding a
            //   position that sets off a mine keeps holding (it is not moving through the field)
            //   ⭐ CE-3474 — and BackOut, the drill's own leg (MR-5, R-2125: the men back out along their tracks): the same exception
            foreach (var d in Hrot.Map.Definitions.Behavior.ParamsDtoRegistry.Default.Behaviors)
                Assert.True((d.Conduct & Fdp.Toolkit.Behavior.Conduct.LeavesRoute) == 0 || d.Name == BehaviorNames.MineStrike || d.Name == BehaviorNames.BackOut,
                    $"{d.Name} leaves the route: a Defend / Hold order would now refuse it");
        }

        /// <summary>⭐ <c>CE-2276</c> E-3a (DA-68) — <c>BreakContact {To}</c>: told where to go, the squad asks no terrain and needs no contact;
        /// element 0 goes there while element 1 covers, then element 1; both there ⇒ Success. ✅ Red-proof: the <c>To</c> arm dropped ⇒
        /// no contact, so the play fails at once.</summary>
        [Fact]
        public void CE2276_E3a_BreakContactTo_GoesThere_ElementByElement_WithNoContactAndNoTerrainQuery()
        {
            var s = new Squad(members: 2);
            var to = new Vector3(20f, -60f, 0f);
            s.Order("{\"To\":[20,-60,0]}", BehaviorNames.BreakContact);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            Assert.True(s.RetreatQuery().IsNull, "no terrain asked");
            var first = s.LastOrders();
            Assert.Equal((BehaviorNames.AdvanceTo, to), first[s.Members[0]]);
            Assert.Equal(BehaviorNames.CombatPosture, first[s.Members[1]].Intent);
            s.Teleport(s.Members[0], to);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Equal((BehaviorNames.AdvanceTo, to), s.LastOrders()[s.Members[1]]);
            s.Teleport(s.Members[1], to);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ S2-F — no hidden point anywhere ⇒ ⛔ SUPERSEDED by <c>CE-2496</c> (R-2145): the squad no longer fails into a hold in the open; it
        /// withdraws the way it came — and the reaction still ends when the squad knows no contact.</summary>
        [Fact]
        public void CE2123_ReactToContact_NoRetreatPoint_WithdrawsAndEndsWhenClear()
        {
            var s = new Squad(members: 2);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            s.Answer(s.RetreatQuery(), null);
            s.Tick(); s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);   // CE-2496: not SquadHold
            Assert.False(s.Finished(out _));

            s.ClearPool();
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "no contact left ⇒ the reaction ends");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-2353</c> — "clear" is NO ENEMY, not an empty pool: the hold ends while the squad still sees men who are neutral
        /// (<see cref="Fdp.Toolkit.Squad.SquadContacts.IsEnemy"/>). 📌 Live on <c>uc-urban-battle</c>: civilians in view kept Squad A's
        /// reaction holding for 30 minutes, so the convoy never secured. ✅ Red-proof: the hold's end back on <c>Contacts.Count == 0</c> ⇒ red.</summary>
        [Fact]
        public void CE2353_ReactToContact_HoldsUntilNoEnemy_ANeutralInViewIsNone()
        {
            var s = new Squad(members: 2);
            var seen = s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            s.Answer(s.RetreatQuery(), null);
            s.Tick(); s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);   // CE-2496: the no-answer path withdraws, no hold
            Assert.False(s.Finished(out _));

            foreach (var e in seen) s.Repo.AddComponent(e, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Neutral });   // still pooled
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "only neutrals in view ⇒ the reaction ends");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐⭐ S2 end to end on the commander: bounding (its task) → contact ⇒ the reaction PAUSES it, holds, assaults → the
        /// enemy is down ⇒ the reaction ends ⇒ the bounding RESUMES with its own squad state and re-sends its orders (S1-G + S2-G).</summary>
        [Fact]
        public void CE2123_ABoundingSquadReactsToContact_ThenResumesItsBound()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, s.Kind);

            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.React(BehaviorNames.ReactToContact, "{\"DecideAfterSeconds\":0.1}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);                   // the bound is paused, the squad holds
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);         // decided: assault

            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 0f;
            s.Orders.Clear();
            for (int i = 0; i < 6; i++) s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, s.Kind);           // the bound resumed, its own squad state back
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            var orders = s.LastOrders();
            foreach (var m in s.Members.Take(2)) Assert.Equal(BehaviorNames.AdvanceTo, orders[m].Intent);
        }

        /// <summary>⭐ S2-C — the shipped leader SOP (<c>BasicSquadSop</c>, compiled from its asset): a fresh <c>SquadContact</c> on the
        /// leader ⇒ React <c>ReactToContact</c>, which PAUSES the leader's task (here a bound); a <c>SquadUnderFire</c> while it runs
        /// does not restart it (<c>SopActions.React</c>: already running as a reaction ⇒ nothing published).</summary>
        [Fact]
        public void CE2123_BasicSquadSop_ASquadContact_PausesTheLeadersTask_WithReactToContact()
        {
            var s = new Squad(members: 4);
            Assert.True(s.Registry.TryGetId("BasicSquadSop", out _), "the shipped squad SOP must be compiled and registered");
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);

            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men

            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            var task = s.Repo.GetComponent<BehaviorState>(s.Commander);
            Assert.Equal(BehaviorOrigin.Reaction, task.Origin);
            Assert.Equal(ReactionUrgency.Contact, task.Urgency);
            Assert.Equal(BehaviorNames.BoundingOverwatch, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            uint run = task.InstanceId;

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(run, s.Repo.GetComponent<BehaviorState>(s.Commander).InstanceId);   // not restarted
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐⭐ <c>CE-7029</c> (City Battle R-1d) — the shipped squad SOP under a DRONE: the squad's <c>AirThreat</c> (a man sensed it) ⇒ React
        /// <c>SquadShelterFromAir</c>, which PAUSES the task and sends EVERY man <c>ShelterFromAir</c>; while the drone is still sensed the reaction runs,
        /// and <c>ClearSeconds</c> after the last sensing it ends and the task resumes. ✅ Red-proof: the squad SOP's drone row removed ⇒ the task stays.</summary>
        [Fact]
        public void CE7029_BasicSquadSop_ADroneOverTheSquad_EveryManTakesCover_ThenTheTaskResumes()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);

            s.Orders.Clear();
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.AirThreat);
            for (int i = 0; i < SopReactionFrames + 2; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadShelterFromAir, s.TaskName);
            Assert.Equal(ReactionUrgency.UnderFire, s.Repo.GetComponent<BehaviorState>(s.Commander).Urgency);
            foreach (var m in s.Members)
                Assert.Contains(s.Orders, o => o.Entity == m && o.IntentId == BehaviorNames.ShelterFromAir);

            for (int k = 0; k < 4; k++) { s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.AirThreat); Seconds(s, 2); }   // still overhead
            Assert.Equal(BehaviorNames.SquadShelterFromAir, s.TaskName);
            Seconds(s, SquadShelterFromAirBehavior.ClearSeconds + 1);                                                         // the sky clear
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);
        }

        /// <summary>⭐ <c>CE-13057</c> ① (R-4416, Trench Fighting §13.2) — A SQUAD IN A GROUND FIGHT KEEPS FIGHTING when a drone is sensed: on contact
        /// it reacts (Contact urgency, which the drone row's UnderFire would interrupt), and a drone sensed mid-fight sends NO man to shelter; quiet for <c>GroundFightConditions.Seconds</c>, the drone row
        /// is the squad's again. 🔴 Red-proof: the guard removed ⇒ SquadShelterFromAir mid-fight.</summary>
        [Fact]
        public void CE13057_ASquadInAGroundFight_KeepsFighting_WhenADroneIsSensed()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);   // Contact urgency: the drone's UnderFire would interrupt it
            for (int i = 0; i < SopReactionFrames + 2; i++) s.Tick();
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);

            s.Orders.Clear();
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.AirThreat);
            for (int i = 0; i < SopReactionFrames + 2; i++) s.Tick();
            Assert.NotEqual(BehaviorNames.SquadShelterFromAir, s.TaskName);
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.ShelterFromAir);

            Seconds(s, GroundFightConditions.Seconds + 1);   // the ground quiet
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.AirThreat);
            for (int i = 0; i < SopReactionFrames + 2; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadShelterFromAir, s.TaskName);
        }

        /// <summary>⭐ <c>CE-2358</c> (AQ102 G, R-2072) — a squad under a LIVE platoon lets its own contact rows stand aside (the platoon's
        /// play fights for it, AQ97 A at the squad level): the same <c>SquadContact</c> that pauses a lone squad's bound leaves this one's
        /// bound running. ✅ Red-proof: drop the <c>UnderCommand</c> row from <c>BasicSquadSop</c> ⇒ ReactToContact ⇒ red.</summary>
        [Fact]
        public void CE2358_BasicSquadSop_UnderALivePlatoon_ASquadContact_LeavesTheTaskToThePlatoon()
        {
            var s = new Squad(members: 4);
            var platoon = s.Repo.CreateEntity();
            s.Repo.AddComponent(platoon, new UnitEntity());
            s.Repo.AddComponent(s.Commander, new UnitSubordinate { Commander = platoon });
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);

            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men

            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);               // the platoon reacts, not the squad's own row
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);

            s.Repo.DestroyEntity(platoon);                                            // the platoon gone ⇒ the squad is its own master again
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
        }

        // ── ⭐ CE-2125 — the leader falls: a lull, then the squad goes on ─────────────────────────────────────────────────

        private static void Silence(Squad s, double seconds)
        {
            var now = s.Repo.GetSingleton<GlobalTime>().TotalTime;
            var lead = new Fdp.Toolkit.Squad.SquadLeadership { SilentUntil = (SimInstant)(now + seconds) };
            if (s.Repo.HasComponent<Fdp.Toolkit.Squad.SquadLeadership>(s.Commander)) s.Repo.SetComponent(s.Commander, lead);
            else s.Repo.AddComponent(s.Commander, lead);
        }

        /// <summary>⭐ §7.2 L2 — while the commander is silent it sends NO order (members keep theirs); when the lull ends every order goes
        /// out again. ✅ Red-proof: drop the silence check in the runner ⇒ red.</summary>
        [Fact]
        public void CE2125_TheSilentCommander_SendsNoOrders_ThenReSendsThemAll()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(4, s.LastOrders().Count);

            Silence(s, 0.2);
            s.Orders.Clear();
            foreach (var m in s.Members.Take(2)) s.Teleport(m, new Vector3(s.At(m).X, 30f, 0f));   // a phase would complete …
            for (int i = 0; i < 6; i++) s.Tick();
            Assert.Empty(s.Orders);                                                               // … but nobody gives the order
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);

            for (int i = 0; i < 12; i++) s.Tick();                                               // the lull is over
            Assert.Equal(4, s.LastOrders().Count);
        }

        /// <summary>⭐ §7.2 L3 — the leader falls during the reaction's drill ⇒ the squad holds and the commander decides again.</summary>
        [Fact]
        public void CE2125_TheLeaderFallsDuringTheDrill_TheSquadHoldsAndDecidesAgain()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadLeaderDown);
            s.Tick(); s.Tick();
            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);                                 // back to holding …
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);                       // … and decided again
        }

        /// <summary>⭐ L3 — the shipped leader SOP reacts to <c>SquadLeaderDown</c> even with no contact (an unseen sniper).</summary>
        [Fact]
        public void CE2125_BasicSquadSop_TheLeaderDown_PausesTheTask_WithReactToContact()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadLeaderDown);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men

            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            Assert.Equal(ReactionUrgency.UnderFire, s.Repo.GetComponent<BehaviorState>(s.Commander).Urgency);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐⭐ <c>CE-2344</c> (R-2066 E) — the shipped squad SOP's LULL row: a man down still to care for and no round at the squad
        /// for 10 s ⇒ the squad pauses its task and brings him in itself (<c>CasualtyCare</c>, urgency Contact); a round at the squad ⇒ the
        /// under-fire row replaces it (<c>ReactToContact</c>, UnderFire) — under fire the care waits. 📌 Live on <c>pc-defend-house</c>: four
        /// down by 60 s, one carried in six minutes. ✅ Red-proof: <c>CasualtyInALull</c> false ⇒ the task runs on and he lies there.</summary>
        [Fact]
        public void CE2344_BasicSquadSop_AManDownInALull_TheSquadBringsHimIn_UnderFireItWaits()
        {
            var (s, _, _, _) = CareSquad();
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(BehaviorNames.CasualtyCare, s.TaskName);
            Assert.Equal(ReactionUrgency.Contact, s.Repo.GetComponent<BehaviorState>(s.Commander).Urgency);

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐ <c>CE-2351</c> — a LULL is quiet counted from the fight's start: a contact 2 s old with no round yet is not a lull;
        /// 10 s on, still no round, it is. ✅ Red-proof: the contact clause removed ⇒ a lull at once.</summary>
        [Fact]
        public void CE2351_ALull_IsCountedFromTheContact_NotFromBeforeTheFight()
        {
            var s = new Squad(members: 2);
            s.Tick();
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < 125; i++) s.Tick();   // 2 s
            Assert.False(SquadSopConditions.InALull(s.Repo, s.Commander));
            for (int i = 0; i < 560; i++) s.Tick();   // ~11 s since the contact
            Assert.True(SquadSopConditions.InALull(s.Repo, s.Commander));
        }

        // ── ⭐ CE-2123 (S3) — the squad march (DESIGN_Squad_Tactics §6.1) ─────────────────────────────────────────────────────────────

        private static void Walk(Squad s, Entity m, Vector3 to, float step = 2f)
        {
            while (true)
            {
                var d = to - s.At(m);
                if (d.Length() <= step) { s.Teleport(m, to); s.Tick(); return; }
                s.Teleport(m, s.At(m) + Vector3.Normalize(d) * step);
                s.Tick();
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2123</c> S3 — a WEDGE march: the lead (the first member) goes to the objective; the others go to their wedge slots
        /// turned to the lead's heading; when the lead walks on, each follower is re-ordered ONCE per 3 m its slot moved — never every
        /// tick, and never the whole squad for one member's slot. 🔴 Red-proved: re-ordering through the runner's issue-all (Reissue)
        /// sends the lead again and fails the per-member count.
        /// </summary>
        [Fact]
        public void CE2123_SquadMarch_Wedge_TheLeadGoesToTheObjective_TheOthersToTheirSlots_ReorderedOnlyWhenTheirSlotMoves()
        {
            var s = new Squad(members: 4);
            foreach (var (m, i) in s.Members.Select((m, i) => (m, i))) s.Teleport(m, new Vector3(i * 2f, -i * 2f, 0f));
            s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);   // no halting in this rail
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            Assert.Equal(SquadMarchManeuver.ManeuverKind, s.Kind);
            var first = s.LastOrders();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(0f, 100f, 0f)), first[s.Members[0]]);
            // heading north (lead → objective): forward (0,1), right (1,0); the wedge's rows 4 m back, 3 m out (× Spacing 5 / 5)
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(3f, -4f, 0f)), first[s.Members[1]]);
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(-3f, -4f, 0f)), first[s.Members[2]]);
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(6f, -8f, 0f)), first[s.Members[3]]);

            s.Orders.Clear();
            Walk(s, s.Members[0], new Vector3(0f, 10f, 0f), step: 1f);
            var perMember = s.Orders.GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Count());
            Assert.False(perMember.ContainsKey(s.Members[0]), "the lead keeps its order to the objective");
            foreach (var m in s.Members.Skip(1))
                Assert.Equal(3, perMember.GetValueOrDefault(m));                                      // 10 m walked ⇒ one order per 3 m (at 3, 6, 9)
            var now = s.LastOrders();
            Assert.Equal(new Vector3(3f, 5f, 0f), now[s.Members[1]].Objective);                    // the slot rides on the lead (ordered at y 9)

            s.Orders.Clear();
            s.Teleport(s.Members[0], new Vector3(0f, 11f, 0f));
            s.Tick(); s.Tick();
            Assert.Empty(s.Orders);                                                                // a 1 m step re-orders nobody
        }

        /// <summary>
        /// ⭐ <c>CE-2123</c> S3 — a FILE march walks on the lead's own trail: a follower holds until the lead has walked its distance,
        /// then goes to the point (rank+1) × Spacing behind the lead ON THE PATH the lead took — round the corner it turned, not a
        /// straight line behind it.
        /// </summary>
        [Fact]
        public void CE2123_SquadMarch_File_FollowersWalkOnTheLeadsTrail_RoundItsCorner()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Objective\":[0,100,0],\"Shape\":0}", BehaviorNames.SquadMarch);   // member 0 is nearest: it leads
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            var first = s.LastOrders();
            Assert.Equal((BehaviorNames.CombatPosture, s.At(s.Members[1])), first[s.Members[1]]);      // the trail is not 5 m long yet: hold

            Walk(s, s.Members[0], new Vector3(0f, 20f, 0f));                                            // north 20 m …
            Walk(s, s.Members[0], new Vector3(8f, 20f, 0f));                                            // … then east 8 m
            // the walked path: (0,0) → (0,20) → (8,20). 5 m behind the lead is (3,20) on the east leg; 10 m is (0,18), round the corner.
            static bool OnTrail(Vector3 p) => (MathF.Abs(p.X) < 0.1f && p.Y is >= -0.1f and <= 20.1f) || (MathF.Abs(p.Y - 20f) < 0.1f && p.X is >= -0.1f and <= 8.1f);
            var orders = s.LastOrders();
            foreach (var (m, behind) in new[] { (s.Members[1], new Vector3(3f, 20f, 0f)), (s.Members[2], new Vector3(0f, 18f, 0f)) })
            {
                Assert.Equal(BehaviorNames.AdvanceTo, orders[m].Intent);
                Assert.True(OnTrail(orders[m].Objective), $"a file slot lies on the lead's trail: {orders[m].Objective}");
                Assert.True(Vector3.Distance(orders[m].Objective, behind) < SquadMarchPlay.ReorderMetres, $"{orders[m].Objective} vs {behind}");
            }
        }

        /// <summary>⭐ <c>CE-2159</c> (§6.1b) — a follower far behind his slot is sent FASTER than the march (a slot on the trail moves at
        /// the march speed, so the march speed never closes the gap); one near his slot at the march speed. 🔴 Red before: always the
        /// march speed.</summary>
        [Fact]
        public void CE2159_SquadMarch_AFollowerFarBehindHisSlot_IsSentFaster_ANearOneAtTheMarchSpeed()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Objective\":[0,100,0],\"Shape\":0,\"Speed\":1.5}", BehaviorNames.SquadMarch);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Walk(s, s.Members[0], new Vector3(0f, 20f, 0f));                                            // slots 5 and 10 m behind the lead
            s.Teleport(s.Members[1], new Vector3(0f, 19f, 0f));                                         // where his slot will be (5 m behind)
            s.Orders.Clear();
            Walk(s, s.Members[0], new Vector3(0f, 26f, 0f));                                            // the slots move on: both re-ordered
            float Speed(Entity m)
            {
                var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
                var o = s.Orders.Last(x => x.Entity == m && x.IntentId == BehaviorNames.AdvanceTo);
                return System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, opts).Speed;
            }
            Assert.Equal(1.5f * SquadMarchPlay.CatchUpFactor, Speed(s.Members[2]), 3);                 // ~16 m behind: catches up
            Assert.Equal(1.5f, Speed(s.Members[1]), 3);                                                 // ≤ 3 m from it: the march speed
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2123</c> S3 — a slot that does not work: followers that make no progress for 3 s walk ON FILE on the lead's trail
        /// (a point the lead stood on — walkable); and while they lag more than MaxLagMetres the lead HALTS (a hold), going on once they
        /// close up. 🔴 Red-proved: without the stuck fallback the followers' orders stay on their wedge slots.
        /// </summary>
        [Fact]
        public void CE2123_SquadMarch_AStuckFollowerFallsBackToFile_AndTheLeadWaitsForStragglers()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Objective\":[0,200,0],\"Shape\":2,\"MaxLagMetres\":10}", BehaviorNames.SquadMarch);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Walk(s, s.Members[0], new Vector3(0f, 16f, 0f));                                           // the followers never move
            for (int i = 0; i < 220; i++) s.Tick();                                                   // > 3 s with no progress

            var orders = s.LastOrders();
            Assert.Equal(BehaviorNames.CombatPosture, orders[s.Members[0]].Intent);                    // the lead waits …
            foreach (var m in s.Members.Skip(1))
            {
                var o = orders[m].Objective;
                Assert.Equal(BehaviorNames.AdvanceTo, orders[m].Intent);
                Assert.Equal(0f, o.X, 1);                                                             // … and they walk on the trail (x = 0)
            }

            s.Orders.Clear();
            foreach (var m in s.Members.Skip(1)) s.Teleport(m, orders[m].Objective);                   // they close up
            s.Tick(); s.Tick();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(0f, 200f, 0f)), s.LastOrders()[s.Members[0]]);   // the lead goes on
        }

        /// <summary>⭐ <c>CE-2123</c> S3 — the lead falls: the next live member leads (to the objective), and the march ends in Success
        /// when the lead is there and everyone stands at its slot.</summary>
        [Fact]
        public void CE2123_SquadMarch_TheLeadFalls_TheNextMemberLeads_ThenEveryoneArrives()
        {
            var s = new Squad(members: 3);
            foreach (var m in s.Members) s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            s.Order("{\"Objective\":[0,30,0],\"Shape\":1}", BehaviorNames.SquadMarch);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Orders.Clear();
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(s.Members[0]).Current = 0f;
            s.Tick(); s.Tick();
            Assert.Equal((BehaviorNames.AdvanceTo, new Vector3(0f, 30f, 0f)), s.LastOrders()[s.Members[1]]);

            Walk(s, s.Members[1], new Vector3(0f, 30f, 0f));
            var slot = s.LastOrders()[s.Members[2]].Objective;
            s.Teleport(s.Members[2], slot);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "the lead at the objective and the follower at its slot ⇒ the march ends");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-5051</c> — a march whose objective has NO WAY to it fails: <see cref="SquadMarchPlay.NoWayLeadsToFail"/> leads in a row handed on
        /// without having walked at all ⇒ Failure (never an endless hand-over). 📐 live (stechovice-battle): the attack position lay on ground no path
        /// reaches, each hand-over sent the followers to slots behind the next lead, and the squad ratcheted 130 m AWAY in 150 s.</summary>
        [Fact]
        public void CE5051_SquadMarch_AnObjectiveWithNoWayToIt_FailsAfterThreeLeadsThatNeverWalked()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,200,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — the order enters one frame later, its member orders one frame after
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 720 && !done; i++) { s.Tick(); done = s.Finished(out result); }   // ~12 s, nobody can move: two hand-overs
            Assert.False(done, "two leads that could not start are not yet the ground");
            for (int i = 0; i < 600 && !done; i++) { s.Tick(); done = s.Finished(out result); }   // the third
            Assert.True(done, "the third lead that never walked ends the march");
            Assert.Equal(Fbt.NodeStatus.Failure, result);
        }

        // ── ⭐ CE-2141 (D2, docs/DESIGN_Orders_Params_Entity_Classes.md §7) — the orders a squad fulfils, and the release ──

        private static string MoveJson(Squad s, Vector3 to, string roadUse = "Unspecified")
        {
            // ⭐ S0 item 5 (SR-135): a place is LOCAL METRES [x, y, z] on the wire; a pick converts once, at the gesture
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            return "{\"Location\":[" + to.X.ToString("R", inv) + "," + to.Y.ToString("R", inv) + "," + to.Z.ToString("R", inv) + "],\"RoadUse\":\"" + roadUse + "\"}";   // enums are names (strict)
        }

        private static void Ticks(Squad s, int n) { for (int i = 0; i < n; i++) s.Tick(); }

        /// <summary>⭐ D2-E/F — MOVE: a local Location is the march's local objective; the squad chooses its shape — a Wedge
        /// (every follower goes to its slot at once), or File when the order prefers roads (followers wait for the lead's trail).</summary>
        [Fact]
        public void CE2141_InfantrySquadMove_ALocalPoint_TheSquadMarchesThere_InAWedge_OrInFileOnARoad()
        {
            var s = new Squad(members: 4);
            s.Order(MoveJson(s, new Vector3(0f, 80f, 0f)), BehaviorNames.InfantrySquadMove);
            Ticks(s, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.True(SquadMarchManeuver.ManeuverKind == s.Kind, $"task={s.TaskName} kind={s.Kind} orders={s.Orders.Count} json={MoveJson(s, new Vector3(0f, 80f, 0f))}");
            var o = s.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, o[s.Members[0]].Intent);                              // the lead: nearest the point
            Assert.InRange(Vector2.Distance(new Vector2(o[s.Members[0]].Objective.X, o[s.Members[0]].Objective.Y), new Vector2(0f, 80f)), 0f, 0.5f);
            Assert.All(s.Members.Skip(1), m => Assert.Equal(BehaviorNames.AdvanceTo, o[m].Intent));       // wedge slots

            var road = new Squad(members: 4);
            road.Order(MoveJson(road, new Vector3(0f, 80f, 0f), roadUse: nameof(Fdp.Toolkit.Navigation.RoadUse.Prefer)), BehaviorNames.InfantrySquadMove);
            Ticks(road, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            var r = road.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, r[road.Members[0]].Intent);
            Assert.All(road.Members.Skip(1), m => Assert.Equal(BehaviorNames.CombatPosture, r[m].Intent)); // file: wait for the trail
        }

        /// <summary>⭐ HOLD: every member holds and fights where it stands, and the order never ends by itself.</summary>
        [Fact]
        public void CE2141_InfantrySquadHold_EveryoneHolds_AndItNeverEndsByItself()
        {
            var s = new Squad(members: 3);
            s.Order("{}", BehaviorNames.InfantrySquadHold);
            for (int i = 0; i < 300; i++) { s.Tick(); Assert.False(s.Finished(out _), "a hold order ends only when replaced or released"); }
            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);
            var o = s.LastOrders();
            Assert.All(s.Members, m => Assert.Equal(BehaviorNames.CombatPosture, o[m].Intent));
        }

        /// <summary>⭐ D2-G — ATTACK on an enemy the squad never saw: the designation is the knowledge — the drill starts at once, the
        /// leader's flank query is aimed at that enemy, and its death ends the drill.</summary>
        [Fact]
        public void CE2141_InfantrySquadAttack_ANamedTargetTheSquadNeverSaw_IsAttacked_ItsDeathEndsTheDrill()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Repo.AddComponent(enemy, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 2141 });
            s.Order("{\"Target\":2141}", BehaviorNames.InfantrySquadAttack);
            Ticks(s, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);
            Assert.Equal(4, s.LastOrders().Count);
            var query = s.AwaitFlank();
            Assert.False(query.IsNull, "the leader asks the terrain for a flank on the designated enemy");
            Assert.Equal(enemy, s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(query).ContextSlot1);

            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(enemy).Current = 0f;
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐⭐ <c>CE-2473</c> (R-8316; 📐 U2b: a place order left six men idle for 120 s) — ATTACK on a PLACE, nobody in sight: the squad
        /// BOUNDS to it at once (the bounding-overwatch play a platoon gives its assault squad for an objective) — its movers advance toward the place.
        /// 🔴 Red-proof: skip the bound ⇒ the drill waits for a contact, kind None, no orders.</summary>
        [Fact]
        public void CE2473_InfantrySquadAttack_APlaceWithNobodyInSight_TheSquadBoundsToIt()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Position\":[0,60,0]}", BehaviorNames.InfantrySquadAttack);
            Ticks(s, 3);   // the order enters Input one frame later (E-3)
            Assert.True(BoundingOverwatchManeuver.ManeuverKind == s.Kind, $"task={s.TaskName} kind={s.Kind} orders={s.Orders.Count}");
            var o = s.LastOrders();
            Assert.Contains(s.Members, m => o.TryGetValue(m, out var x) && x.Intent == BehaviorNames.AdvanceTo && x.Objective.Y > 1f);
        }

        /// <summary>⭐⭐ D2-B (AQ90 A5) — a drill that ENDS clears each member's order, naming what it was told (so a member's own
        /// reaction or a newer order is left alone); a drill REPLACED from outside does the same.</summary>
        [Fact]
        public void CE2141_ADrillThatEnds_OrIsReplaced_ClearsTheOrdersItGave_NamingEach()
        {
            var s = new Squad(members: 3);
            s.Order("{\"DurationSeconds\":0.5}", BehaviorNames.SquadHold);
            bool done = false;
            for (int i = 0; i < 60 && !done; i++) { s.Tick(); done = s.Finished(out _); }
            Assert.True(done);
            s.Tick();                                                                          // the release went out with the finish
            Assert.Equal(s.Members.OrderBy(m => m.Index), s.Clears.Select(c => c.Entity).OrderBy(m => m.Index));
            Assert.All(s.Clears, c => { Assert.Equal(BehaviorNames.CombatPosture, c.IntentId); Assert.Equal(BehaviorOrigin.Superior, c.Origin); });

            var r = new Squad(members: 3);
            r.Order("{}", BehaviorNames.InfantrySquadHold);
            Ticks(r, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Empty(r.Clears);
            r.Order(MoveJson(r, new Vector3(0f, 80f, 0f)), BehaviorNames.InfantrySquadMove);   // a new order from outside
            Ticks(r, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(3, r.Clears.Count);
            Assert.All(r.Clears, c => Assert.Equal(BehaviorNames.CombatPosture, c.IntentId));
        }

        /// <summary>⭐ D2-B — a drill PAUSED under the leader's reaction releases nothing; the reaction's own orders are released when
        /// it ends, and the resumed drill sends its orders again (S1-G).</summary>
        [Fact]
        public void CE2141_APausedDrill_ReleasesNothing_TheReactionsOrdersGoWhenItEnds()
        {
            var s = new Squad(members: 3);
            s.Order("{}", BehaviorNames.InfantrySquadHold);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            s.React(BehaviorNames.SquadHold, "{\"DurationSeconds\":0.5}");
            Ticks(s, 3);
            Assert.Equal(BehaviorNames.SquadHold, s.TaskName);
            Assert.Empty(s.Clears);
            Ticks(s, 60);
            Assert.Equal(BehaviorNames.InfantrySquadHold, s.TaskName);                       // resumed
            Assert.Equal(3, s.Clears.Count);                                                  // the reaction's three orders
            int before = s.Orders.Count;
            Ticks(s, 2);
            Assert.True(s.Orders.Count >= before, "the resumed drill's orders stand");
        }

        /// <summary>⭐ D2-H (AQ90 A4) — a member that is itself a UNIT gets an ORDER (<c>Order.Hold</c>), not a behaviour, and its
        /// release is an unnamed clear (the commander cannot know what it resolved to).</summary>
        [Fact]
        public void CE2141_AMemberThatIsAUnit_GetsAnOrder_AndAnUnnamedRelease()
        {
            var s = new Squad(members: 3);
            s.Repo.AddComponent(s.Members[1], new UnitEntity());
            s.Order("{\"DurationSeconds\":0.5}", BehaviorNames.SquadHold);
            bool done = false;
            for (int i = 0; i < 60 && !done; i++) { s.Tick(); done = s.Finished(out _); }
            Assert.True(done);
            var toUnit = s.Orders.Where(o => o.Entity.Equals(s.Members[1])).ToList();
            Assert.NotEmpty(toUnit);
            Assert.All(toUnit, o => Assert.Equal(Hrot.Map.Definitions.Behavior.Orders.OrderAttribute.IntentFor("Hold"), o.IntentId));
            Assert.All(s.Orders.Where(o => !o.Entity.Equals(s.Members[1])), o => Assert.Equal(BehaviorNames.CombatPosture, o.IntentId));

            s.Tick(); s.Tick();
            Assert.Equal(string.Empty, s.Clears.Single(c => c.Entity.Equals(s.Members[1])).IntentId);
            Assert.Equal(BehaviorNames.CombatPosture, s.Clears.First(c => c.Entity.Equals(s.Members[0])).IntentId);
        }

        /// <summary>⭐⭐ agg-behaviors <c>R-8301</c> (DESIGN_Stochastic_Units_And_Resolution.md §23.5) — a routed ORDER records its intent and its json on the
        /// commander's entry, so an unchanged re-send is recognised (<c>CommandOrders.Gave</c> by <c>Order.&lt;K&gt;</c>), and its release is still the
        /// UNNAMED clear — while a concrete <c>Assign</c> releases NAMED. ✅ Red-proofs: <c>Order</c> recording "" again ⇒ ① red · the <c>Order.</c> test dropped
        /// from <c>SubordinateOrders.Release</c> ⇒ ② red (the clear names <c>Order.Defend</c>) · every release made unnamed ⇒ ③ red.</summary>
        [Fact]
        public void R8301_ARoutedOrder_RecordsItsIntentAndJson_ReleasesUnnamed_AnAssignReleasesNamed()
        {
            Assert.Equal(Hrot.Map.Definitions.Behavior.Orders.OrderAttribute.IntentPrefix, SubordinateOrders.OrderIntentPrefix);
            var s = new Squad(members: 2);
            s.Order("{\"DurationSeconds\":0}", BehaviorNames.SquadHold);   // the commander's run the orders belong to
            Ticks(s, 3);
            const string json = "{\"Speed\":2}";
            string intent = Hrot.Map.Definitions.Behavior.Orders.OrderAttribute.IntentFor("Defend");
            CommandOrders.Order(s.Repo, s.Commander, s.Members[0], "Defend", json);
            CommandOrders.Assign(s.Repo, s.Commander, s.Members[1], BehaviorNames.CombatPosture, "{}");
            var held = SubordinateOrders.Of(s.Repo, s.Commander)!.Orders;
            var routed = held.Single(e => e.Member.Equals(s.Members[0]));
            // ① recorded: the intent and the json
            Assert.Equal(intent, routed.Behavior);
            Assert.Equal(json, routed.Json);
            Assert.True(CommandOrders.Gave(s.Repo, s.Commander, s.Members[0], intent, json));
            Assert.False(CommandOrders.Gave(s.Repo, s.Commander, s.Members[0], intent, "{\"Speed\":3}"));
            // ② its release is the unnamed clear · ③ the Assign's is named
            s.Repo.Bus.SwapBuffers();
            s.Repo.Bus.ReadManaged<AssignTacticalIntentEvent>().Count();   // drain what the orders published
            Assert.Equal(2, SubordinateOrders.Release(s.Repo, s.Commander, routed.Run));
            s.Repo.Bus.SwapBuffers();
            var clears = s.Repo.Bus.ReadManaged<AssignTacticalIntentEvent>().Where(c => c.Kind == TacticalIntentKind.Clear).ToList();
            Assert.Equal(string.Empty, clears.Single(c => c.Entity.Equals(s.Members[0])).IntentId);
            Assert.Equal(BehaviorNames.CombatPosture, clears.Single(c => c.Entity.Equals(s.Members[1])).IntentId);
        }

        /// <summary>⭐ D2-H — a unit member told to MOVE gets <c>Order.Move</c> with the point as a geodetic Location.</summary>
        [Fact]
        public void CE2141_AUnitMemberToldToMove_GetsOrderMove_WithAGeodeticLocation()
        {
            var s = new Squad(members: 2);
            s.Repo.AddComponent(s.Members[0], new UnitEntity());
            SquadManeuverRunner.Move(s.Repo, s.Commander, s.Members[0], new Vector3(30f, 40f, 0f), 2f, 5f);
            s.Tick();
            var o = s.Orders.Single();
            Assert.Equal("Order.Move", o.IntentId);
            var move = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.MoveOrder>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var back = move.Location.Local;
            Assert.InRange(Vector2.Distance(new Vector2(back.X, back.Y), new Vector2(30f, 40f)), 0f, 0.1f);
            Assert.Equal(2f, move.Speed);
        }

        // ── CE-2262 SL-0 — the squad layer one echelon up: a platoon whose members are squads ─────────────────────────────

        /// <summary>Makes the platoon's member <paramref name="i"/> a SQUAD: a body-less unit with <paramref name="men"/> men of its own
        /// standing around it, each with <paramref name="health"/>.</summary>
        private static Entity[] MakeSquad(Squad platoon, int i, int men, float health)
        {
            var squad = platoon.Members[i];
            platoon.Repo.AddComponent(squad, new UnitEntity());
            var roster = new UnitRoster();
            var them = new Entity[men];
            var at = platoon.At(squad);
            for (int k = 0; k < men; k++)
            {
                var m = platoon.Repo.CreateEntity();
                platoon.Repo.AddComponent(m, new SimTransform { Position = at + new Vector3(k, 0f, 0f), Rotation = Quaternion.Identity });
                platoon.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
                platoon.Repo.AddComponent(m, new UnitSubordinate { Commander = squad });
                UnitRoster.Add(ref roster, m);
                them[k] = m;
            }
            platoon.Repo.AddComponent(squad, roster);
            return them;
        }

        /// <summary>⭐⭐ <c>CE-2262</c> SL-0 (CB-16) — the first NESTED hierarchy run: a platoon commander marching three SQUADS orders each
        /// effective squad an ORDER (it decides how — <c>Order.Move</c> / <c>Order.Hold</c>, D3) and a wiped-out squad NOTHING. 🔴 Before:
        /// a squad has no Health, so <c>Live(i)</c> read the dead squad as in the fight and kept ordering it. ✅ Red-proof: <c>Live(i)</c>
        /// back to <c>Injury.IsInTheFight</c> ⇒ the dead squad gets an order.</summary>
        [Fact]
        public void CE2262_APlatoonMarchingItsSquads_OrdersEachEffectiveSquad_AndAWipedOutSquadNothing()
        {
            var p = new Squad(members: 3);
            MakeSquad(p, 0, men: 4, health: 100f);
            MakeSquad(p, 1, men: 4, health: 100f);
            MakeSquad(p, 2, men: 4, health: 0f);                    // every man dead
            Assert.False(CombatEffective.IsInTheFight(p.Repo, p.Members[2]));

            p.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);
            Ticks(p, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(SquadMarchManeuver.ManeuverKind, p.Kind);
            for (int i = 0; i < 2; i++)
            {
                var toSquad = p.Orders.Where(o => o.Entity.Equals(p.Members[i])).ToList();
                Assert.NotEmpty(toSquad);
                Assert.All(toSquad, o => Assert.StartsWith("Order.", o.IntentId));   // an order, never a soldier's behaviour
            }
            Assert.DoesNotContain(p.Orders, o => o.Entity.Equals(p.Members[2]));
        }

        /// <summary>⭐ <c>CE-2291</c> CC-A (R-2042) — the commander's picture is the UNIT's knowledge: a task switch and a reaction pausing the
        /// task (through the real ingress) leave it exactly as the staff wrote it — a guard against any future admit step that resets unit
        /// state.</summary>
        [Fact]
        public void CE2291_ThePicture_SurvivesATaskSwitch_AndAReaction()
        {
            var s = new Squad(members: 3);
            var picture = new Fdp.Toolkit.Squad.Command.CommandPicture();
            picture.Elements.Items[0] = new Fdp.Toolkit.Squad.Command.ReportedElement { At = new Vector3(10, 200, 0), Count = 3, FromNetId = 5002, Seq = 7 };
            picture.Elements.Count = 1;
            picture.Subordinates.Items[0] = new Fdp.Toolkit.Squad.Command.SubordinateRow { UnitNetId = 5002, Progress = Fdp.Toolkit.Squad.Command.ProgressKind.Set };
            picture.Subordinates.Count = 1;
            s.Repo.AddComponent(s.Commander, picture);

            s.Order("{\"DurationSeconds\":0}", BehaviorNames.SquadHold);
            Ticks(s, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            s.Order("{\"Objective\":[0,100,0],\"Shape\":1,\"MaxLagMetres\":50}", BehaviorNames.SquadMarch);   // a task switch
            Ticks(s, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(BehaviorNames.SquadMarch, s.TaskName);
            s.React(BehaviorNames.SquadHold);                                                                       // a reaction pauses it
            Ticks(s, 2);
            Assert.Equal(BehaviorNames.SquadHold, s.TaskName);

            var after = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.CommandPicture>(s.Commander);
            Assert.Equal(1, after.Elements.Count);
            Assert.Equal((5002L, 7u, (byte)3), (after.Elements.Items[0].FromNetId, after.Elements.Items[0].Seq, after.Elements.Items[0].Count));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Set, after.Subordinates.Items[0].Progress);
        }

        // ── CE-2292 CC-B — the command actions on a real commander ─────────────────────────────────────────────────────────

        /// <summary>⭐⭐ <c>CE-2292</c> CC-B — <c>OrderSubordinate</c> sends the squad in roster slot 1 an ABSTRACT order (<c>Order.Move</c>,
        /// the point geodetic), records it on the commander's run like the runner's own orders, and makes the picture forget that squad's
        /// last progress; the runner's re-send (the same helper) does NOT. ✅ Red-proof: the node's <c>newOrder: true</c> dropped ⇒ the
        /// progress stays Set.</summary>
        [Fact]
        public void CE2292_OrderSubordinate_SendsAnAbstractOrder_RecordsIt_AndResetsTheProgress()
        {
            var s = new Squad(members: 2);
            foreach (var m in s.Members) s.Repo.AddComponent(m, new UnitEntity());
            s.Order("{\"DurationSeconds\":0}", BehaviorNames.SquadHold);   // the commander's run that the orders belong to
            Ticks(s, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            int row = Fdp.Toolkit.Squad.Command.CommandPictureOps.EnsureRow(s.Repo, s.Commander,
                Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(s.Repo, s.Members[1]));
            s.Repo.GetComponentRW<Fdp.Toolkit.Squad.Command.CommandPicture>(s.Commander).Subordinates.Items[row].Progress
                = Fdp.Toolkit.Squad.Command.ProgressKind.Set;
            s.Orders.Clear();

            var p = new OrderSubordinateParams { Slot = 1, Order = Hrot.AI.Behaviors.Orders.OrderKind.Move, Point = new Vector3(30f, 40f, 0f), Speed = 2f };
            Assert.Equal(Fbt.NodeStatus.Success, CommandNodes.OrderSubordinate(ref p, s.Commander, s.Repo));
            s.Tick();
            var o = Assert.Single(s.Orders.Where(x => x.Entity.Equals(s.Members[1])));
            Assert.Equal("Order.Move", o.IntentId);
            var move = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.MoveOrder>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var back = move.Location.Local;
            Assert.InRange(Vector2.Distance(new Vector2(back.X, back.Y), new Vector2(30f, 40f)), 0f, 0.1f);
            Assert.Contains(SubordinateOrders.Of(s.Repo, s.Commander)!.Orders, e => e.Member.Equals(s.Members[1]));
            var slot1 = new Fdp.Toolkit.Squad.Command.ProgressReachedParams { Slot = 1, Progress = Fdp.Toolkit.Squad.Command.ProgressKind.Set };
            Assert.False(Fdp.Toolkit.Squad.Command.PictureConditions.ProgressReached(ref slot1, s.Commander, s.Repo));

            s.Repo.GetComponentRW<Fdp.Toolkit.Squad.Command.CommandPicture>(s.Commander).Subordinates.Items[row].Progress
                = Fdp.Toolkit.Squad.Command.ProgressKind.Set;
            SquadManeuverRunner.Move(s.Repo, s.Commander, s.Members[1], new Vector3(30f, 40f, 0f), 2f, 5f);   // the runner's re-send
            Assert.True(Fdp.Toolkit.Squad.Command.PictureConditions.ProgressReached(ref slot1, s.Commander, s.Repo));

            var none = new OrderSubordinateParams { Slot = 5, Order = Hrot.AI.Behaviors.Orders.OrderKind.Hold };
            Assert.Equal(Fbt.NodeStatus.Failure, CommandNodes.OrderSubordinate(ref none, s.Commander, s.Repo));   // no such slot
        }

        /// <summary>⭐ <c>CE-2292</c> CC-B — <c>SetSubordinateReporting</c> reaches the subordinate's <c>ReportingRequirements</c> through
        /// its system (Superior); <c>SendReport</c> queues the play's milestone, due 3 s later; a SPOT is the staff's, not the play's.</summary>
        [Fact]
        public void CE2292_SetSubordinateReporting_AndSendReport()
        {
            var s = new Squad(members: 2);
            var p = new SetSubordinateReportingParams { Slot = 0, Pir = Fdp.Toolkit.Squad.Command.PirFlags.AnyElement, SitrepEverySeconds = 15f };
            Assert.Equal(Fbt.NodeStatus.Success, CommandNodes.SetSubordinateReporting(ref p, s.Commander, s.Repo));
            s.Repo.Bus.SwapBuffers();
            new Fdp.Toolkit.Squad.Command.ReportingRequirementsSystem().Execute(s.Repo, 0.016f);
            var req = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportingRequirements>(s.Members[0]);
            Assert.Equal((Fdp.Toolkit.Squad.Command.PirFlags.AnyElement, 15f, BehaviorOrigin.Superior), (req.Pir, (float)(req.SitrepEverySeconds), req.SetBy));

            double now = s.Repo.GetSingletonUnmanaged<GlobalTime>().TotalTime;
            var phase = new SendReportParams { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.PhaseLine, Count = 2 };
            Assert.Equal(Fbt.NodeStatus.Success, CommandNodes.SendReport(ref phase, s.Commander, s.Repo));
            var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
            Assert.Equal(1, q.Count);
            Assert.Equal((Fdp.Toolkit.Squad.Command.ReportKind.Progress, (byte)2, 1u), (q.Items[0].Report.Kind, q.Items[0].Report.Count, q.Items[0].Report.Seq));
            Assert.Equal((float)now + CommandNodes.ReportDelaySeconds, q.Items[0].DueAt, 3);
            var spot = new SendReportParams { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot };
            Assert.Equal(Fbt.NodeStatus.Failure, CommandNodes.SendReport(ref spot, s.Commander, s.Repo));
        }

        // ── CE-2293 CC-C — the staff: a squad reports to its platoon, on one node (the BR-3 event, looped back) ──────────────

        /// <summary>The squad <paramref name="s"/> under a body-less platoon commander; the staff's two systems, ticked with it.</summary>
        private sealed class Chain
        {
            public readonly Squad S;
            public readonly Entity Platoon;
            public readonly Fdp.Toolkit.Squad.Command.StaffComposerSystem Composer = new();
            public readonly Fdp.Toolkit.Squad.Command.StaffInboxSystem Inbox = new();
            public readonly List<Fdp.Toolkit.Perception.Events.SensorChange> PlatoonSensed = new();

            public Chain(int members)
            {
                S = new Squad(members);
                Platoon = S.Repo.CreateEntity();
                S.Repo.AddComponent(Platoon, new UnitEntity());
                var roster = new UnitRoster();
                UnitRoster.Add(ref roster, S.Commander);
                S.Repo.AddComponent(Platoon, roster);
                S.Repo.AddComponent(S.Commander, new UnitSubordinate { Commander = Platoon });
            }

            /// <summary>One frame: the squad's own systems, then the staff (as the pack orders them), the bus swapped between.</summary>
            public void Tick()
            {
                S.Tick();
                Composer.Execute(S.Repo, 0.016f);
                Inbox.Execute(S.Repo, 0.016f);
                foreach (var e in S.Repo.Bus.Read<Fdp.Toolkit.Perception.Events.SensorChangedEvent>())
                    if (e.Unit.Equals(Platoon)) PlatoonSensed.Add(e.What);
            }

            public void Ticks(int n) { for (int i = 0; i < n; i++) Tick(); }

            public Fdp.Toolkit.Squad.Command.CommandPicture Picture
                => S.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandPicture>(Platoon)
                    ? S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.CommandPicture>(Platoon) : default;

            public Fdp.Toolkit.Squad.Command.ProgressKind SquadProgress
                => Fdp.Toolkit.Squad.Command.CommandPictureOps.ProgressOf(S.Repo, Platoon, 0);
        }

        /// <summary>⭐⭐ <c>CE-2293</c> CC-C (CC-5, cc-platoon-bound ①) — the squad's TASK ends and its staff, with no play changing, reports
        /// PROGRESS Set: 3 s later (not before) the platoon's picture shows it, the platoon senses <c>ReportReceived</c>, and its
        /// <c>ProgressReached</c> guard turns true. ✅ Red-proof: the composer's BehaviorFinishedEvent read removed ⇒ nothing arrives.</summary>
        [Fact]
        public void CE2293_ATaskThatEnds_ReportsSet_ThreeSecondsLater_IntoThePlatoonsPicture()
        {
            var c = new Chain(members: 3);
            c.S.Order("{\"DurationSeconds\":0.5}", BehaviorNames.SquadHold);
            bool done = false;
            for (int i = 0; i < 80 && !done; i++) { c.Tick(); done = c.S.Finished(out _); }
            Assert.True(done);
            c.Ticks(2);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.NoProgress, c.SquadProgress);   // held for the delay
            c.Ticks(60);                                                                        // ~1 s more: still held
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.NoProgress, c.SquadProgress);
            c.S.Pause(2.5);
            c.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Set, c.SquadProgress);
            Assert.Contains(Fdp.Toolkit.Perception.Events.SensorChange.ReportReceived, c.PlatoonSensed);
            var set = new Fdp.Toolkit.Squad.Command.ProgressReachedParams { Slot = 0, Progress = Fdp.Toolkit.Squad.Command.ProgressKind.Set };
            Assert.True(Fdp.Toolkit.Squad.Command.PictureConditions.ProgressReached(ref set, c.Platoon, c.S.Repo));
            Assert.Equal(1, c.Composer.SentCount);
        }

        /// <summary>⭐⭐ <c>CE-1319</c> (Brain View §12e BV-57, BV-60) — the report the squad's staff sends lands in BOTH commanders' REPORT
        /// HISTORY: incoming on the platoon (folded), outgoing on the squad leader — the one inbox writes both, beside the node-wide log.
        /// ✅ Red-proof: drop <c>CommandHistoryOf.Report</c> from <c>StaffInboxSystem.Execute</c> ⇒ both empty.</summary>
        [Fact]
        public void CE1319_AReport_IsInBothCommandersHistory_IncomingFolded_AndOutgoing()
        {
            var c = new Chain(members: 3);
            Fdp.Toolkit.Squad.SquadStateProvisioning.EnsureForCommander(c.S.Repo, c.Platoon);
            Fdp.Toolkit.Squad.SquadStateProvisioning.EnsureForCommander(c.S.Repo, c.S.Commander);
            c.S.Order("{\"DurationSeconds\":0.5}", BehaviorNames.SquadHold);
            bool done = false;
            for (int i = 0; i < 80 && !done; i++) { c.Tick(); done = c.S.Finished(out _); }
            Assert.True(done);
            c.Ticks(2); c.S.Pause(3.5); c.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Set, c.SquadProgress);

            var platoon = c.S.Repo.GetComponent<Fdp.Toolkit.Squad.Command.CommandReportHistory>(c.Platoon);
            var squad = c.S.Repo.GetComponent<Fdp.Toolkit.Squad.Command.CommandReportHistory>(c.S.Commander);
            Assert.True(platoon.Count >= 1);
            Assert.True(squad.Count >= 1);
            var inbound = Enumerable.Range(0, platoon.Count).Select(i => platoon.Items[i])
                .First(e => e.Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Progress);
            Assert.Equal((Fdp.Toolkit.Squad.Command.CommandTraffic.Incoming, Fdp.Toolkit.Squad.Command.ReportFate.Folded), (inbound.Traffic, inbound.Fate));
            Assert.Equal((byte)Fdp.Toolkit.Squad.Command.ProgressKind.Set, inbound.Report.Subtype);
            var outbound = Enumerable.Range(0, squad.Count).Select(i => squad.Items[i])
                .First(e => e.Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Progress);
            Assert.Equal(Fdp.Toolkit.Squad.Command.CommandTraffic.Outgoing, outbound.Traffic);
            Assert.Equal((inbound.FromNetId, inbound.ToNetId, inbound.At), (outbound.FromNetId, outbound.ToNetId, outbound.At));
        }

        /// <summary>⭐⭐ <c>CE-2293</c> CC-C (CC-7, cc-platoon-bound ③) — three contacts in the squad's pool are ONE element: one SPOT (size
        /// Team, count 3), not one per contact; the element moving 10 m sends nothing new, 40 m sends an update that REPLACES it; the pool
        /// emptying sends a lost SPOT that removes it. ✅ Red-proof: the size/move check removed ⇒ a SPOT every frame.</summary>
        [Fact]
        public void CE2293_ThePoolIsOneElement_OneSpot_MovedOnlyWhenItMoves_LostWhenItEmpties()
        {
            var c = new Chain(members: 3);
            c.S.PoolMany(3, new Vector3(0f, 200f, 0f));
            c.Ticks(2);
            c.S.Pause(3.1);
            c.Ticks(2);
            var pic = c.Picture;
            Assert.Equal(1, pic.Elements.Count);
            Assert.Equal((Fdp.Toolkit.Squad.Command.ElementSize.Team, (byte)3), (pic.Elements.Items[0].Size, pic.Elements.Items[0].Count));
            int sent = c.Composer.SentCount;

            MoveAll(c.S, new Vector3(0f, 210f, 0f));
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(sent, c.Composer.SentCount);                                   // 10 m: not news

            MoveAll(c.S, new Vector3(0f, 250f, 0f));
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            pic = c.Picture;
            Assert.Equal(1, pic.Elements.Count);                                         // the update replaced it
            Assert.InRange(pic.Elements.Items[0].At.Y, 249f, 251f);

            c.S.ClearPool();
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(0, c.Picture.Elements.Count);                                   // lost
        }

        /// <summary>⭐⭐ <c>CE-5068</c> A (user 2026-12-20; CC-6) — a squad that knows an enemy and is FIRED ON reports a CONTACT at once: 3 s later the
        /// platoon's picture holds an element FIRING where the squad places the shooter; fired on again 5 s later, it sends nothing new (one per
        /// 30 s). Quiet first: no CONTACT without fire. 🔴 Red-proof: no ComposeContact ⇒ the element is the SPOT's (activity unknown) ⇒ red.</summary>
        [Fact]
        public void CE5068_ASquadFiredOn_ReportsAContactFiring_OncePerThirtySeconds()
        {
            var c = new Chain(members: 3);
            c.S.PoolMany(1, new Vector3(0f, 200f, 0f));
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.DoesNotContain(Elements(c), e => e.Activity == Fdp.Toolkit.Squad.Command.ElementActivity.Firing);   // quiet: a SPOT only
            c.S.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Contains(Elements(c), e => e.Activity == Fdp.Toolkit.Squad.Command.ElementActivity.Firing && MathF.Abs(e.At.Y - 200f) < 1f);
            int sent = c.Composer.SentCount;
            c.S.Pause(5);
            c.S.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(sent, c.Composer.SentCount);   // within 30 s: no second CONTACT

            static Fdp.Toolkit.Squad.Command.ReportedElement[] Elements(Chain c)
            {
                var pic = c.Picture;
                var all = new Fdp.Toolkit.Squad.Command.ReportedElement[pic.Elements.Count];
                for (int i = 0; i < all.Length; i++) all[i] = pic.Elements.Items[i];
                return all;
            }
        }

        /// <summary>A sound one of <paramref name="c"/>'s men hears, as the acoustic sensor's answer reaches the brain.</summary>
        private static void Hear(Chain c, Vector3 at, Fdp.Toolkit.Tkb.Domain.SoundSourceClass what,
                                 Fdp.Toolkit.Perception.Signatures.SoundKind kind = Fdp.Toolkit.Perception.Signatures.SoundKind.Shot,
                                 Fdp.Toolkit.Tkb.Domain.SoundFamily family = Fdp.Toolkit.Tkb.Domain.SoundFamily.Untold, byte via = 0)
        {
            if (!c.S.Repo.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SoundContactEvent>())
                c.S.Repo.Bus.Register<Fdp.Toolkit.Perception.Events.SoundContactEvent>();
            c.S.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SoundContactEvent
            {
                Observer = c.S.Members[0], X = at.X, Y = at.Y, Z = at.Z, Radius = 80f, Kind = (byte)kind, SourceClass = (byte)what,
                Family = (byte)family, Via = via,
            });
        }

        /// <summary>⭐⭐ <c>CE-2309</c> (HQ-1, Command Chain §8d) as Q95 E1 left it — a LAUNCH is a mortar's or a gun's shot as the ear TOLD it, at
        /// any range: after the report delay the platoon's picture holds one element there, Count 1, flagged IndirectFire, the estimate's radius;
        /// the same launch again (60 m off, 5 s later) adds nothing. No launch: a heavy MG 1.2 km off (once a launch by range alone), a heavy
        /// shot the ear could not tell (family 0 — an ear below Regular), rifles, a mortar's BURST, ⭐ a launch heard FROM AN OPENING (CE-4702: its point is
        /// the corner it came in by, never the gun — 📐 uc-urban-battle's mortar SPOTted round the convoy, the platoon never quiet).
        /// ✅ Red-proofs: the family test dropped ⇒ the HMG / the untold shot · the kind test dropped ⇒ the burst · the same-launch memory
        /// dropped ⇒ two elements · ⭐ the Via test dropped ⇒ the corner is SPOTted.</summary>
        [Fact]
        public void CE2309_ALaunchToldByTheEar_IsSpottedAsIndirectFire_OnceAtAnyRange_NotAnHmgOrAnUntoldShot()
        {
            var c = new Chain(members: 3);
            var near = c.S.Repo.GetComponentRO<SimTransform>(c.S.Members[0]).Position;
            var heavy = Fdp.Toolkit.Tkb.Domain.SoundSourceClass.HeavyWeapon;
            var shot = Fdp.Toolkit.Perception.Signatures.SoundKind.Shot;
            Hear(c, near + new Vector3(0f, 1200f, 0f), heavy, shot, Fdp.Toolkit.Tkb.Domain.SoundFamily.HeavyMg);              // an HMG, far off
            Hear(c, near + new Vector3(0f, -1300f, 0f), heavy);                                                              // untold
            Hear(c, near + new Vector3(0f, -1200f, 0f), Fdp.Toolkit.Tkb.Domain.SoundSourceClass.SmallArms, shot,
                 Fdp.Toolkit.Tkb.Domain.SoundFamily.Rifle);                                                                // rifles
            Hear(c, near + new Vector3(1200f, 0f, 0f), heavy, Fdp.Toolkit.Perception.Signatures.SoundKind.Detonation,
                 Fdp.Toolkit.Tkb.Domain.SoundFamily.Mortar);                                                              // a burst
            Hear(c, near + new Vector3(40f, 30f, 0f), heavy, shot, Fdp.Toolkit.Tkb.Domain.SoundFamily.Mortar, via: 1);   // ⭐ CE-4702 — heard round a corner: the corner, not the gun
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(0, c.Picture.Elements.Count);

            var launch = near + new Vector3(-300f, 250f, 0f);   // ⭐ well inside the old 1 km: a told mortar is a launch at any range
            Hear(c, launch, heavy, shot, Fdp.Toolkit.Tkb.Domain.SoundFamily.Mortar);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            var pic = c.Picture;
            Assert.Equal(1, pic.Elements.Count);
            var e = pic.Elements.Items[0];
            Assert.Equal((Fdp.Toolkit.Squad.Command.ElementEquipment.IndirectFire, (byte)1, 80f), (e.Equipment, e.Count, e.Radius));
            Assert.True(Vector3.Distance(e.At, launch) < 0.01f);
            c.S.Pause(5.0);
            Hear(c, launch + new Vector3(60f, 0f, 0f), heavy, shot, Fdp.Toolkit.Tkb.Domain.SoundFamily.Gun);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(1, c.Picture.Elements.Count);
        }

        /// <summary>⭐ <c>CE-2309</c> (HQ-2) — a SPOT says what it saw: an identified vehicle in the pool flags the element Vehicle; a man
        /// does not. ✅ Red-proof: the identified contacts' equipment not read ⇒ no flag.</summary>
        [Fact]
        public void CE2309_ASpotOfAVehicle_IsFlaggedVehicle()
        {
            var c = new Chain(members: 3);
            if (!c.S.Repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>()) c.S.Repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            var truck = c.S.Repo.CreateEntity();
            c.S.Repo.AddComponent(truck, new SimTransform { Position = new Vector3(0f, 200f, 0f), Rotation = Quaternion.Identity });
            c.S.Repo.AddComponent(truck, new global::CarKinem.Core.VehicleState());
            c.S.Pool(truck, new Vector3(0f, 200f, 0f), reporters: 1);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ElementEquipment.Vehicle, c.Picture.Elements.Items[0].Equipment);
        }

        private static void MoveAll(Squad s, Vector3 at)
        {
            ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
            for (int i = 0; i < squad.Contacts.Count; i++)
            {
                var c = squad.Contacts.Contacts[i];
                c.PositionX = at.X; c.PositionY = at.Y; c.PositionZ = at.Z;
                squad.Contacts.Contacts[i] = c;
            }
        }

        /// <summary>⭐ <c>CE-2293</c> CC-C — a SITREP at the superior's requested rate (none without a request), its strength a colour from
        /// the men in the fight; lost comms (mute) and a Silent posture hold the outbox, CONTACT excepted under Silent.</summary>
        [Fact]
        public void CE2293_SitrepAtTheRequestedRate_MuteAndSilentHoldTheOutbox()
        {
            var c = new Chain(members: 4);
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(0, c.Composer.SentCount);                                       // no request ⇒ no routine SITREP
            c.S.Repo.AddComponent(c.S.Commander, new Fdp.Toolkit.Squad.Command.ReportingRequirements { SitrepEverySeconds = 15f });
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(1, c.Composer.SentCount);
            Assert.Equal(Fdp.Toolkit.Squad.Command.StatusColour.Green, c.Picture.Subordinates.Items[0].Strength);
            c.S.Pause(5); c.Ticks(2);
            Assert.Equal(1, c.Composer.SentCount);                                       // not yet 15 s

            ref var outbox = ref c.S.Repo.GetComponentRW<Fdp.Toolkit.Squad.Command.ReportOutbox>(c.S.Commander);
            outbox.MutedUntil = (Fdp.Core.SimInstant)(c.S.Repo.GetSingletonUnmanaged<GlobalTime>().TotalTime + 60d);
            c.S.Pause(11); c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(1, c.Composer.SentCount);                                       // muted: queued, not sent
            Assert.True(c.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(c.S.Commander).Queued.Count > 0);
        }

        /// <summary>⭐ <c>CE-2293</c> CC-C (CB-32, CC-14) — the inbox keeps the newest per sender: a late OLDER report is dropped, a
        /// Synthetic one (the HTTP fake) is always taken.</summary>
        [Fact]
        public void CE2293_TheInbox_DropsALateOlderReport_TakesASyntheticOne()
        {
            var c = new Chain(members: 2);
            Fdp.Core.SimInstant now = (Fdp.Core.SimInstant)10d;
            Fdp.Toolkit.Squad.Command.CommandReport R(Fdp.Toolkit.Squad.Command.ProgressKind p, uint seq, byte synthetic = 0)
                => new() { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)p, Seq = seq, Synthetic = synthetic };
            Assert.True(Fdp.Toolkit.Squad.Command.StaffInboxSystem.Fold(c.S.Repo, c.S.Commander, c.Platoon, R(Fdp.Toolkit.Squad.Command.ProgressKind.Foothold, 5), now));
            Assert.False(Fdp.Toolkit.Squad.Command.StaffInboxSystem.Fold(c.S.Repo, c.S.Commander, c.Platoon, R(Fdp.Toolkit.Squad.Command.ProgressKind.Set, 4), now));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Foothold, c.SquadProgress);
            Assert.True(Fdp.Toolkit.Squad.Command.StaffInboxSystem.Fold(c.S.Repo, c.S.Commander, c.Platoon, R(Fdp.Toolkit.Squad.Command.ProgressKind.Set, 0, synthetic: 1), now));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Set, c.SquadProgress);
        }

        // ── CE-2295 CC-E — faking reports and cutting the radio (the service the debug HTTP calls) ──────────────────────────

        /// <summary>⭐⭐ <c>CE-2295</c> CC-E (CC-13, CC-14) — a SPOT faked as the squad's (<c>ReportInjection.Inject</c>) reaches the platoon's
        /// picture marked synthetic, aged from its <c>observedAgoSeconds</c>, logged; the squad's next REAL SPOT of the same element replaces
        /// it. ✅ Red-proof: the inbox dropping a <c>Seq</c>-0 synthetic as stale ⇒ the fake never arrives.</summary>
        [Fact]
        public void CE2295_AFakeSpot_ReachesThePlatoon_Synthetic_AndTheSquadsRealOneReplacesIt()
        {
            var c = new Chain(members: 3);
            c.Ticks(2);
            var fake = new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = new Vector3(0f, 300f, 0f), Count = 9,
                Size = Fdp.Toolkit.Squad.Command.ElementSize.SquadSize,
            };
            Assert.Null(Fdp.Toolkit.Squad.Command.ReportInjection.Inject(c.S.Repo, c.S.Commander, fake, observedAgoSeconds: 4f));
            c.Ticks(2);
            var e = c.Picture.Elements.Items[0];
            Assert.Equal(1, c.Picture.Elements.Count);
            Assert.Equal((byte)1, e.Synthetic);
            double now = c.S.Repo.GetSingletonUnmanaged<GlobalTime>().TotalTime;
            Assert.InRange(now - e.ObservedAt, 3.9, 4.2);
            var logged = Fdp.Toolkit.Squad.Command.SquadReportLog.Peek(c.S.Repo)!;
            Assert.Contains(logged.Recent(10), x => x.Report.Synthetic == 1 && x.Verdict == "folded");

            c.S.PoolMany(2, new Vector3(5f, 305f, 0f));   // the squad's own eyes: the same place, two men
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            e = c.Picture.Elements.Items[0];
            Assert.Equal(1, c.Picture.Elements.Count);
            Assert.Equal(((byte)0, (byte)2), (e.Synthetic, e.Count));

            Assert.NotNull(Fdp.Toolkit.Squad.Command.ReportInjection.Inject(c.S.Repo, c.Platoon, fake));   // the platoon has no superior
        }

        /// <summary>⭐ <c>CE-2295</c> CC-E (CC-15) — a muted squad sends nothing, its PROGRESS waits in the outbox; restored, it goes.</summary>
        [Fact]
        public void CE2295_AMutedSquad_SendsNothing_UntilItsRadioIsBack()
        {
            var c = new Chain(members: 3);
            Assert.Null(Fdp.Toolkit.Squad.Command.ReportInjection.Mute(c.S.Repo, c.S.Commander, 120f));
            c.S.Order("{\"DurationSeconds\":0.5}", BehaviorNames.SquadHold);
            for (int i = 0; i < 80 && !c.S.Finished(out _); i++) c.Tick();
            c.Ticks(2); c.S.Pause(4); c.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.NoProgress, c.SquadProgress);
            Assert.Equal(0, c.Composer.SentCount);
            Assert.Null(Fdp.Toolkit.Squad.Command.ReportInjection.Mute(c.S.Repo, c.S.Commander, 0f));
            c.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.Set, c.SquadProgress);
        }

        // ── CE-2301 ① (R-2058) — the report log on every node (Command Chain §8b) ──────────────────────────────────────────────

        /// <summary>A brainless node's world: the report event (the shared ingress registers it), one SPOT from a squad to its commander,
        /// readable this frame; <paramref name="withPicture"/> = the picture's type is here too (a replica's, once CE-2301 ② lands).</summary>
        private static (EntityRepository World, Entity To) BrainlessNodeWithOneReport(bool withPicture)
        {
            var world = new EntityRepository();
            world.Bus.RegisterManaged<Fdp.Toolkit.Squad.Command.SquadReportNotification>();
            if (withPicture) world.RegisterComponent<Fdp.Toolkit.Squad.Command.CommandPicture>();
            Entity from = world.CreateEntity(), to = world.CreateEntity();
            world.Bus.PublishManaged(new Fdp.Toolkit.Squad.Command.SquadReportNotification
            {
                FromUnit = from, ToUnit = to,
                Report = new Fdp.Toolkit.Squad.Command.CommandReport { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = new Vector3(0f, 300f, 0f), Count = 2 },
            });
            world.Bus.SwapBuffers();
            return (world, to);
        }

        /// <summary>⭐⭐ <c>CE-2301</c> ① (R-2058; 🔒 user, 2026-10-19: <i>"Have the report inbox fill the log on every node."</i>) — a node with
        /// no brain (SimHost, IG) LOGS every report it sees, though it has no <c>CommandPicture</c>; and where the picture's type IS
        /// present it still never folds one (the commander's brain is not here), while the brain pack's inbox would — so a replicated
        /// picture keeps its one writer. ✅ Red-proof: the old picture guard first ⇒ no log; the owned-brain gate removed ⇒ a picture
        /// appears on the brainless node.</summary>
        [Fact]
        public void CE2301_ANodeWithNoBrain_LogsEveryReport_AndNeverFoldsAPicture()
        {
            var (bare, _) = BrainlessNodeWithOneReport(withPicture: false);
            using (bare)
            {
                var inbox = Fdp.Toolkit.Squad.Command.StaffInboxSystem.ForNodeWithoutBrain();
                inbox.Execute(bare, 0.016f);
                var logged = Fdp.Toolkit.Squad.Command.SquadReportLog.Peek(bare);
                Assert.NotNull(logged);
                var entry = Assert.Single(logged!.Recent(10));
                Assert.Equal((Fdp.Toolkit.Squad.Command.ReportKind.Spot, "not-owned-here"), (entry.Report.Kind, entry.Verdict));
                Assert.Equal(0, inbox.FoldedCount);
            }

            var (replica, to) = BrainlessNodeWithOneReport(withPicture: true);
            using (replica)
            {
                Fdp.Toolkit.Squad.Command.StaffInboxSystem.ForNodeWithoutBrain().Execute(replica, 0.016f);
                Assert.False(replica.HasComponent<Fdp.Toolkit.Squad.Command.CommandPicture>(to));
                Assert.Equal("not-owned-here", Assert.Single(Fdp.Toolkit.Squad.Command.SquadReportLog.Peek(replica)!.Recent(10)).Verdict);
            }

            var (brainPack, to2) = BrainlessNodeWithOneReport(withPicture: true);   // the contrast: the brain pack's inbox folds it
            using (brainPack)
            {
                new Fdp.Toolkit.Squad.Command.StaffInboxSystem(gateOnAuthority: true).Execute(brainPack, 0.016f);
                Assert.True(brainPack.HasComponent<Fdp.Toolkit.Squad.Command.CommandPicture>(to2));
            }
        }

        /// <summary>⭐ <c>CE-2301</c> ① — ONE inbox per node: the report-inbox capability is declared by the plans with no brain (SimHost,
        /// IG) and by no brain plan (CGF, the editor's two arms, Stride — whose plan is fused into the editor's in mode 1), which keep
        /// <c>CgfLogicPack</c>'s own, placed before the brain tick. A source rail, like the other plan rails (the plans are built inline).</summary>
        [Fact]
        public void CE2301_TheReportInbox_IsDeclaredOnlyByThePlansWithNoBrain()
        {
            string root = TestRepo.Root;
            int Declarations(string rel) => Regex.Matches(File.ReadAllText(Path.Combine(root!, rel)), @"CoreInfrastructureCapabilities\.ReportInbox\s*\(").Count;

            // ⭐ CE-4270 B10 — SimHost's row lives in the ONE role table, which declares the inbox once, only for a node with no brain.
            Assert.Equal(1, Declarations("Hrot/Subsystems/Hrot.SimHost/RoleCapabilityTable.cs"));
            Assert.Contains("if (inputs.Brain is null) plan = plan.Capability(live, new CoreInfrastructureCapabilities.ReportInbox())",
                            File.ReadAllText(Path.Combine(root!, "Hrot/Subsystems/Hrot.SimHost/RoleCapabilityTable.cs")));
            Assert.Equal(1, Declarations("Hrot/Subsystems/Hrot.Player/PlayerNodeBootstrapper.cs"));
            foreach (string brainPlan in new[] { "Hrot/Subsystems/Hrot.CGF/CgfSubsystem.cs", "Hrot/Subsystems/Hrot.CGF/CgfNodeBootstrapper.cs",
                                                 "Hrot/Subsystems/Hrot.SimHost/SimHostNodeBootstrapper.cs", "Hrot/Subsystems/Hrot.Editor/EditorNodeBootstrapper.cs" })
                Assert.Equal(0, Declarations(brainPlan));
            Assert.Contains("StaffInboxSystem(", File.ReadAllText(Path.Combine(root!, "Hrot/Subsystems/Hrot.CGF/CgfLogicPack.cs")));
        }

        // ── CE-2275 D-1 — SquadDefend: posts, arcs, PROGRESS, displace (Defend & Attack §8c) ────────────────────────────────────

        /// <summary>⭐ <c>CE-2275</c> D-1 (DA-34) — the picker spaces posts in 3-D, so the same window on two storeys is two posts; a point
        /// within 2.5 m of a held post is skipped; a man's alternate is the nearest free point that keeps the spacing from every OTHER post.
        /// ✅ Red-proof: a 2-D spacing ⇒ the upper storey's post is merged away and a man is left without one.</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13358</c> (TrenchDefend) — a trench is one man wide: five men in a straight trench's bays (x = 10 … 18), the plan's posts reaching west to
        /// the bend (x = 0 … 16, ranked nearest-the-position first so the greedy pick CROSSES them, 📐 front-trench-defend: three men behind four squad-mates
        /// answered "blocked" for 180 s). Untangled, the men keep their ORDER along the trench (the westmost man takes the westmost post — nobody passes
        /// anybody) and the total walk does not grow; the same picks as building posts (not holes) are left exactly as picked.
        /// 🔴 Red-proof: no untangle ⇒ crossed.
        /// </summary>
        [Fact]
        public void CE13358_DefencePostPicker_InATrench_NobodyIsSentPastASquadMate()
        {
            var men = new[] { new Vector3(10, 0, 0), new Vector3(12, 0, 0), new Vector3(14, 0, 0), new Vector3(16, 0, 0), new Vector3(18, 0, 0) };
            var candidates = new[] { new Vector3(16, 0, 0), new Vector3(12, 0, 0), new Vector3(8, 0, 0), new Vector3(4, 0, 0), new Vector3(0, 0, 0) };
            var live = new[] { true, true, true, true, true };
            var picked = new[] { -1, -1, -1, -1, -1 };
            DefencePostPicker.Pick(candidates, men, live, picked, default, 3f);
            static float Walk(Vector3[] c, Vector3[] m, int[] po) { float w = 0; for (int i = 0; i < m.Length; i++) w += Vector3.Distance(m[i], c[po[i]]); return w; }
            static bool Crossed(Vector3[] c, Vector3[] m, int[] po)
            {
                for (int i = 0; i < m.Length; i++) for (int j = 0; j < m.Length; j++) if (m[i].X < m[j].X && c[po[i]].X > c[po[j]].X) return true;
                return false;
            }
            Assert.True(Crossed(candidates, men, picked), "the greedy pick crosses men (the measured case)");

            var holes = picked.ToArray();
            DefencePostPicker.Untangle(candidates, men, live, holes, new[] { true, true, true, true, true });
            Assert.False(Crossed(candidates, men, holes), "untangled: the men keep their order along the trench");
            Assert.True(Walk(candidates, men, holes) <= Walk(candidates, men, picked) + 0.01f, "the total walk does not grow");

            var rooms = picked.ToArray();
            DefencePostPicker.Untangle(candidates, men, live, rooms, new[] { false, false, false, false, false });
            Assert.Equal(picked, rooms);   // ⭐ not holes ⇒ untouched (a building's posts)
        }

        [Fact]
        public void CE2275_DefencePostPicker_SpacesPostsIn3D_AndGivesTheNearestFreeAlternate()
        {
            var candidates = new[] { new Vector3(0, 0, 0), new Vector3(0, 0, 3), new Vector3(1, 0, 0), new Vector3(10, 0, 0) };
            var men = new[] { new Vector3(0, 0, 0), new Vector3(0, 0, 3), new Vector3(10, 0, 0) };
            var live = new[] { true, true, true };
            var postOf = new[] { -1, -1, -1 };
            DefencePostPicker.Pick(candidates, men, live, postOf);
            Assert.Equal(new[] { 0, 1, 3 }, postOf);   // the 1 m neighbour of post 0 is skipped
            Assert.Equal(2, DefencePostPicker.Alternate(candidates, postOf, 0));
            Assert.Equal(-1, DefencePostPicker.Alternate(candidates, new[] { 0, 2, 3, 1 }, 0));   // every point is held
        }

        /// <summary>⭐⭐ <c>CE-2345</c> (R-2066 B) — COVER posts along a berm are spread: 8 m apart while the cover is long enough, then
        /// 5 m for the men left over — never closer; window posts keep 2.5 m (a room's windows). 📌 Live on <c>pc-defend-house</c> the
        /// support squad stood in a 0.9 m clump. ✅ Red-proofs: the cover spacing ignored ⇒ posts 2.5 m apart · the 5 m pass dropped ⇒ the
        /// fourth man has no post.</summary>
        [Fact]
        public void CE2345_CoverPosts_AreSpread8mApart_Then5m_WindowsKeep2point5m()
        {
            var candidates = Enumerable.Range(0, 9).Select(k => new Vector3(k * 2.5f, 0, 0)).ToArray();   // a berm face, a point per 2.5 m
            var men = Enumerable.Repeat(Vector3.Zero, 4).ToArray();
            var live = new[] { true, true, true, true };
            var cover = Enumerable.Repeat(true, 9).ToArray();

            var postOf = new[] { -1, -1, -1, -1 };
            DefencePostPicker.Pick(candidates, men, live, postOf, cover, DefencePostPicker.CoverSpacingMetres);
            Assert.Equal(new[] { 0f, 10f, 20f }, postOf.Where(k => k >= 0).Select(k => candidates[k].X).OrderBy(x => x).ToArray());
            DefencePostPicker.Pick(candidates, men, live, postOf, cover, DefencePostPicker.CoverSpacingShortMetres);
            Assert.All(postOf, k => Assert.True(k >= 0, "every man has a post"));
            for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    Assert.True(Vector3.Distance(candidates[postOf[i]], candidates[postOf[j]]) >= DefencePostPicker.CoverSpacingShortMetres - 1e-3f);

            var windows = new[] { -1, -1, -1, -1 };
            DefencePostPicker.Pick(candidates, men, live, windows, new bool[9], DefencePostPicker.CoverSpacingMetres);
            Assert.Equal(new[] { 0f, 2.5f, 5f, 7.5f }, windows.Select(k => candidates[k].X).OrderBy(x => x).ToArray());
        }

        private static Entity DefendQuery(Squad s, int site) => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, site);

        /// <summary>⭐ <c>CE-2555</c> (DA-104) — the window ask repeated at the sector's two edges (men still short of windows) is answered with
        /// nothing, each in turn.</summary>
        private static void NoEdgeWindows(Squad s)
        {
            for (int k = 0; k < 2; k++)
            {
                var q = DefendQuery(s, SquadDefendPlay.WindowSite);
                if (q.IsNull || s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(q).IsReady) return;
                AnswerAll(s, q);
                s.Tick(); s.Tick();
            }
        }

        /// <summary>
        /// ⭐ D-13 (on the move in) — a squad of four with TWO men down moves to its position: the two survivors' points are spaced by their rank
        /// among the LIVE men (more than 4 m apart, so never within 2 m of their centre), not by their roster slots. ✅ Red-proof: by roster slot
        /// (slots 1 and 2 of 4) ⇒ 3.3 m ⇒ red.
        /// </summary>
        private static void Kill(Squad s, Entity m)
        {
            var hp = new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f };
            if (s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(m)) s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(m) = hp;
            else s.Repo.AddComponent(m, hp);
        }

        private static bool EndsWithin(Squad s, int ticks, out Fbt.NodeStatus result)
        {
            result = default;
            for (int i = 0; i < ticks; i++) { s.Tick(); if (s.Finished(out result)) return true; }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-3464</c> (user <c>2026-12-13</c>: "yes, build the end of manoeuvre when not combat-effective") — a four-man squad bounding
        /// forward with three men down is no longer combat-effective (1 &lt; MinEffective(4) = 2): its bound ENDS (Failure — the SOP and the man's
        /// own reflexes take over). With two of four still fighting it bounds on. ⛔ The guard is only for the plays that move forward: a defending
        /// squad down to its last man keeps defending, and a ONE-man squad bounds on while he lives (MinEffective(1) = 1 — 🔒 user: the duel's
        /// lone man guards his house). 📐 rf-pinned-in-open. ✅ Red-proof: the guard removed ⇒ the 1-of-4 bound runs on.
        /// </summary>
        [Fact]
        public void CE3464_ASquadNoLongerEffective_EndsItsBound_ButKeepsDefending_AndAOneManSquadBoundsOn()
        {
            var spent = new Squad(members: 4);
            spent.Order("{\"Objective\":[10,100,0],\"BoundMetres\":20}");
            for (int i = 0; i < 5; i++) spent.Tick();
            Assert.Equal(BehaviorNames.BoundingOverwatch, spent.TaskName);
            Kill(spent, spent.Members[1]); Kill(spent, spent.Members[2]);
            Assert.False(EndsWithin(spent, 30, out _), "two of four fight: the bound goes on");
            Kill(spent, spent.Members[3]);
            Assert.True(EndsWithin(spent, 30, out var result), "one of four: the bound ends");
            Assert.Equal(Fbt.NodeStatus.Failure, result);

            var lone = new Squad(members: 1);
            lone.Order("{\"Objective\":[10,100,0],\"BoundMetres\":20}");
            Assert.False(EndsWithin(lone, 30, out _), "a one-man squad bounds on while he lives");

            var defend = new Squad(members: 4);
            defend.Order("{\"Position\":[6,60,0],\"SearchRadius\":15}", BehaviorNames.SquadDefend);
            for (int i = 0; i < 5; i++) defend.Tick();
            Kill(defend, defend.Members[1]); Kill(defend, defend.Members[2]); Kill(defend, defend.Members[3]);
            Assert.False(EndsWithin(defend, 30, out _), "the last man defends on");
            Assert.Equal(BehaviorNames.SquadDefend, defend.TaskName);
        }

        [Fact]
        public void D13_TwoSurvivorsOfFour_MoveInMoreThanFourMetresApart()
        {
            var s = new Squad(members: 4);
            foreach (int down in new[] { 0, 3 })
            {
                var hp = new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f };
                if (s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(s.Members[down])) s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(s.Members[down]) = hp;
                else s.Repo.AddComponent(s.Members[down], hp);
            }
            s.Order("{\"Position\":[6,60,0],\"SearchRadius\":15}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            var a = s.LastOrders()[s.Members[1]].Objective;
            var b = s.LastOrders()[s.Members[2]].Objective;
            Assert.True(Vector3.Distance(a, b) > 4f, $"the survivors move to {a} and {b}");
        }

        /// <summary>
        /// ⭐⭐ D-13 (CE-4666, user-approved 2026-11-19; Defend &amp; Attack §8c D-2n) — the asks find cover for ONE man only: the other three are not
        /// left standing where they are (side by side) but get DISPERSAL spots — every man ordered to his own post, no two posts within
        /// <see cref="DefencePlan.DispersalMetres"/>. ✅ Red-proof: the dispersal step removed ⇒ three men keep no post (no CombatPosture with a
        /// distinct objective) ⇒ red.
        /// </summary>
        [Fact]
        public void D13_TooFewCoverPosts_TheMenWithoutOneDisperse_FiveMetresApart()
        {
            var s = new Squad(members: 4);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":15}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + 1.5f * i, 20f, 0f));   // side by side, 1.5 m apart
            s.Tick(); s.Tick(); s.Tick();
            for (int k = 0; k < 40; k++)
            {
                foreach (int site in new[] { SquadDefendPlay.WindowSite, SquadDefendPlay.RoofSite })
                {
                    var a = DefendQuery(s, site);
                    if (!a.IsNull && !s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(a).IsReady) AnswerAll(s, a);
                }
                var c = DefendQuery(s, SquadDefendPlay.CoverSite);
                if (!c.IsNull && !s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(c).IsReady) AnswerAll(s, c, new Vector3(6f, 26f, 0f));
                s.Pause(0.25);
                s.Tick();
            }
            var posts = s.Members.Select(m => PostureObjective(s, m)).ToArray();
            for (int i = 0; i < posts.Length; i++)
                for (int j = i + 1; j < posts.Length; j++)
                    Assert.True(Vector2.Distance(new Vector2(posts[i].X, posts[i].Y), new Vector2(posts[j].X, posts[j].Y)) >= DefencePlan.DispersalMetres - 0.01f,
                                $"men {i} and {j} posted {posts[i]} and {posts[j]}");
            // ⭐ D-13 (the prone half) — the three dispersal spots are OPEN posts (he lies prone there); the one cover post is not
            var open = s.Members.Select(m => System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(
                s.Orders.Last(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)!.Post.Open).ToArray();
            Assert.Equal(3, open.Count(o => o));
            Assert.False(open[Array.FindIndex(posts, p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(6f, 26f)) < 0.1f)], "the cover post is not open");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8322</c> — DEFILADE first: the dispersal spots the sector's point (the enemy's expected place, (0, 120)) cannot see are taken before
        /// the ones it can. A 3 m wall at y 24 from x 8 to 30 hides the line's east spots (x 11, 16, 21) from it; the three men without cover take
        /// exactly those, never the open ones west (x 6, 1, −4 …) that lie nearer. 📐 live village-street-mg-flank: the line ran over the open street
        /// and a man waited prone IN it 75 s in the gun's field of fire. 🔴 Red-proof: defilade ignored ⇒ the nearest (open) spots ⇒ red.
        /// </summary>
        [Fact]
        public void CE8322_TheDispersalSpots_OutOfTheEnemysView_AreTakenFirst()
        {
            var s = new Squad(members: 4);
            s.Repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [-100, -100, 300, 300], "groundZ": 0 },
                  "features": [ { "type": "Feature", "properties": { "kind": "wall", "height": 3.0, "material": "concrete", "thickness": 0.3 },
                                  "geometry": { "type": "LineString", "coordinates": [[8, 24], [30, 24]] } } ] }
                """, "defilade"));
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":15}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + 1.5f * i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            for (int k = 0; k < 40; k++)
            {
                foreach (int site in new[] { SquadDefendPlay.WindowSite, SquadDefendPlay.RoofSite })
                {
                    var a = DefendQuery(s, site);
                    if (!a.IsNull && !s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(a).IsReady) AnswerAll(s, a);
                }
                var c = DefendQuery(s, SquadDefendPlay.CoverSite);
                if (!c.IsNull && !s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(c).IsReady) AnswerAll(s, c, new Vector3(6f, 26f, 0f));
                s.Pause(0.25);
                s.Tick();
            }
            var orders = s.Members.Select(m => System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(
                s.Orders.Last(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)!).ToArray();
            var open = orders.Where(o => o.Post.Open).Select(o => (Vector3)o.Advance.Objective).ToArray();
            Assert.Equal(3, open.Length);
            Assert.All(open, p => Assert.True(p.X >= 10f, $"an open spot at {p}: in the enemy's view, while hidden ones were free"));
        }

        /// <summary>A squad of four at the position (6, 20) whose own sector looks north (an arc from (0, 20), 330°–30°, out to 200 m ⇒ its
        /// point is (0, 120)), ordered to defend it; the window ask answered with three posts (two storeys of one window, one more), the roof
        /// ask (D-2g) with none, the cover ask with the fourth.</summary>
        private static Squad Defending(out Vector3[] posts)
        {
            var s = new Squad(members: 4);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            posts = new[] { new Vector3(2, 25, 0), new Vector3(2, 25, 3), new Vector3(10, 25, 0), new Vector3(14, 24, 0) };
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), posts[0], posts[1], posts[2]);
            s.Tick(); s.Tick();
            NoEdgeWindows(s);   // ⭐ CE-2555 (DA-104) — three windows for four men: the ask is repeated at the sector's edges, which find none
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.RoofSite));
            s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.CoverSite), posts[3]);
            s.Orders.Clear();
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the members' ingress (Input) takes the posted order one frame after it leaves the brain
            return s;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-1 (DA-34…DA-37) — the squad moves to the position, then asks for WINDOW posts aimed at its sector's point and,
        /// for the man left over, COVER; each man gets a post (both storeys of one window are two posts) with an arc toward the sector, and
        /// PROGRESS Set goes up once every man is at his. ✅ Red-proofs: no cover ask ⇒ the fourth man has no post; the arc dropped ⇒ no
        /// sector on the men; the manned check skipped ⇒ no Set.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_MovesThenMansWindowAndCoverPosts_WithArcsTowardItsSector_AndReportsSet()
        {
            var s = new Squad(members: 4);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(SquadDefendManeuver.ManeuverKind, s.Kind);
            Assert.Equal(SquadDefendManeuver.PhaseMoving, s.Phase);
            // first, to the position — ⭐ D-13: as a MARCH — the lead to the position, every other man to his own wedge slot, never all to one point
            var moving = s.Members.Select(m => s.LastOrders()[m].Objective).ToArray();
            Assert.Contains(new Vector3(6, 20, 0), moving);                                  // the lead
            for (int i = 0; i < moving.Length; i++)
                for (int j = i + 1; j < moving.Length; j++)
                    Assert.True(Vector3.Distance(moving[i], moving[j]) > 4f, $"men {i} and {j} move to {moving[i]} / {moving[j]}");
            Assert.True(DefendQuery(s, SquadDefendPlay.WindowSite).IsNull, "no post is asked for before the squad is there");

            s = Defending(out var posts);
            Assert.Equal(SquadDefendManeuver.PhasePosting, s.Phase);
            var given = s.LastOrders();
            Assert.Equal(4, given.Count);
            Assert.Equal(posts.OrderBy(p => p.X).ThenBy(p => p.Z), given.Values.Select(v => v.Objective).OrderBy(p => p.X).ThenBy(p => p.Z));
            foreach (var m in s.Members)
            {
                Assert.Equal(BehaviorNames.CombatPosture, given[m].Intent);
                ref readonly var arc = ref s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(m);
                Assert.Equal((byte)1, arc.ArcSet);
                Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(given[m].Objective, arc.LeftBearing, arc.RightBearing, 0f, 0f,
                    new Vector3(0, 120, 0)), "his arc faces the squad's sector point");
                Assert.InRange(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(given[m].Objective, arc.LeftBearing, arc.RightBearing, 0f, 0f,
                    given[m].Objective - new Vector3(0, 50, 0)) ? 1 : 0, 0, 0);   // not behind him
            }

            Assert.False(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Set), "not yet at the posts");
            // ⭐ D-2d (DA-44) — "at his post" is within its radius (his room): 3 m off the point, fighting between its points, he mans it
            foreach (var m in s.Members) s.Teleport(m, given[m].Objective + new Vector3(3f, 0f, 0f));
            s.Tick(); s.Tick();
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Set), "every man at his post ⇒ PROGRESS Set");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8327</c> — a SquadDefend RE-SENT to the point the squad already holds (<c>"InPlace":true</c>; a platoon's flank turn re-plans the
        /// posts) with every man inside the area takes posts from where he stands: it leaves Moving at once, no march to the centre. The same order
        /// WITHOUT it marches (CE-2275's case). 📐 live village-street-fight: the restart marched Red Squad 1's posted men out of cover into the street.
        /// 🔴 Red-proof: the <c>InPlace</c> gate always false ⇒ the squad stays Moving ⇒ red.
        /// </summary>
        [Fact]
        public void CE8327_AnInPlaceSquadDefend_WithEveryManInTheArea_TakesPostsAtOnce_NoMarchToTheCentre()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(SquadDefendManeuver.PhaseMoving, s.Phase);   // without InPlace: the march, as ever

            var t = new Squad(members: 4);
            t.Order("{\"Position\":[6,20,0],\"SearchRadius\":25,\"InPlace\":true}", BehaviorNames.SquadDefend);
            t.Tick(); t.Tick(); t.Tick();
            Assert.Equal(SquadDefendManeuver.ManeuverKind, t.Kind);
            Assert.Equal(SquadDefendManeuver.PhasePosting, t.Phase);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2359</c> (AQ102 H, R-2072) — a known enemy under the wall, seen by nobody for 2 s, is hunted by ONE man: the posted man
        /// nearest him gets his post widened to the squad's window search (any opening of the building, the window way) with his arc on the
        /// enemy; the others keep theirs. After 20 s he is sent back to his own post, and the same contact is not hunted twice. ✅ Red-proofs:
        /// the unseen test dropped ⇒ a hunt at once ⇒ red; every man hunting ⇒ not single ⇒ red; the end dropped ⇒ no return ⇒ red.
        /// </summary>
        [Fact]
        public void CE2359_SquadDefend_AKnownEnemyNobodySees_IsHuntedByOneMan_FromAnyOpening_ThenHeGoesBack()
        {
            var s = Defending(out _);
            const float search = 25f;   // Defending's SearchRadius
            var under = new Vector3(2f, 26.5f, 0f);   // under the wall by the first window, seen by none of them
            s.Pool(Enemy(s, under), under, reporters: 0b0001);
            ref var pooled = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
            System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref pooled.Contacts.Contacts), 16)[0].LastSeenTick =
                Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo);   // seen just now
            s.Orders.Clear();
            for (int i = 0; i < 60; i++) s.Tick();
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.CombatPosture && PostureOf(s, o.Entity).Post.Radius == search);   // seen within 2 s

            for (int i = 0; i < 90; i++) s.Tick();
            var hunters = s.Members.Where(m => s.Orders.Any(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture)
                                               && PostureOf(s, m).Post.Radius == search).ToList();
            var hunter = Assert.Single(hunters);
            Assert.Equal(s.Members.OrderBy(m => Vector2.Distance(new Vector2(s.At(m).X, s.At(m).Y), new Vector2(under.X, under.Y))).First(), hunter);
            var dto = PostureOf(s, hunter);
            Assert.True(dto.Post.Window, "he fights an opening the window way");
            ref readonly var arc = ref s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(hunter);
            Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(dto.Advance.Objective, arc.LeftBearing, arc.RightBearing, 0f, 0f, under),
                "his arc faces the hunted man");
            foreach (var m in s.Members.Where(m => !m.Equals(hunter))) Assert.Equal(SquadDefendPlay.PostRadius, PostureOf(s, m).Post.Radius);

            for (int i = 0; i < (int)(SquadDefendPlay.HuntSeconds / 0.016f) + 10; i++) s.Tick();
            Assert.Equal(SquadDefendPlay.PostRadius, PostureOf(s, hunter).Post.Radius);   // back to his own post
            s.Orders.Clear();
            for (int i = 0; i < 120; i++) s.Tick();
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.CombatPosture && PostureOf(s, o.Entity).Post.Radius == search);   // once per contact
        }

        /// <summary>
        /// ⭐ <c>CE-2376</c> (AQ104 C, Temperament §7.6 DS-2) — the hunter is picked only among men who do not HOLD: with every man cautious
        /// (risk acceptance 0.2 ⇒ not Willing) nobody goes out for the hidden enemy — they wait at their posts; with one bold man among them he
        /// is the hunter even when another is nearer. 🔴 Red-proof: the disposition filter dropped ⇒ the nearest cautious man hunts.
        /// </summary>
        [Fact]
        public void CE2376_SquadDefend_OnlyAManWhoDoesNotHold_IsSentHunting()
        {
            foreach (bool oneBold in new[] { false, true })
            {
                var s = Defending(out _);
                const float search = 25f;
                var under = new Vector3(2f, 26.5f, 0f);
                if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.CombatTemperament>()) s.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
                var nearest = s.Members.OrderBy(m => Vector2.Distance(new Vector2(s.At(m).X, s.At(m).Y), new Vector2(under.X, under.Y))).ToArray();
                for (int i = 0; i < nearest.Length; i++)
                {
                    float risk = oneBold && i == nearest.Length - 1 ? 0.9f : 0.2f;   // the bold one is the FARTHEST
                    s.Repo.AddComponent(nearest[i], new Fdp.Toolkit.Behavior.Components.CombatTemperament
                        { RiskAcceptance = risk, Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.RiskAcceptanceSet });
                }
                s.Pool(Enemy(s, under), under, reporters: 0b0001);
                s.Orders.Clear();
                for (int i = 0; i < 150; i++) s.Tick();
                var hunters = s.Members.Where(m => s.Orders.Any(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.CombatPosture)
                                                   && PostureOf(s, m).Post.Radius == search).ToList();
                if (oneBold) Assert.Equal(nearest[^1], Assert.Single(hunters));
                else Assert.Empty(hunters);
            }
        }

        /// <summary>⭐ <c>CE-2359</c> (DA-55 at the squad level) — a DEFENDING squad's own SOP does not answer a contact with
        /// <c>ReactToContact</c>: its defence does (the posts, displacement, the hunter). ✅ Red-proof: drop the <c>NotDefending</c> guard from
        /// the contact row ⇒ ReactToContact pauses SquadDefend ⇒ red (📐 live, <c>rf-wall-hugger</c>: two defenders sent 50–60 m out).</summary>
        [Fact]
        public void CE2359_BasicSquadSop_ADefendingSquad_KeepsItsDefence_OnAContact()
        {
            var s = Defending(out _);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 6; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadDefend, s.TaskName);

            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men

            Assert.Equal(BehaviorNames.SquadDefend, s.TaskName);                     // the defence answers it, not ReactToContact
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2a (PC-14, DA-40) — each man is sent his POST SET with his post: a window man fights it the window way (the
        /// window column, prone under the sill), a cover man from his cover — both anchored to the post (4 m) — and a man with a free point
        /// near him has it as his alternate. ✅ Red-proofs: the post dropped from the order ⇒ an unanchored posture; every post marked cover
        /// ⇒ the window men get the street column; no alternate passed ⇒ none.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_EachManIsSentHisPostSet_AWindowManFightsItTheWindowWay_AnchoredToIt()
        {
            var s = Defending(out var posts);
            foreach (var m in s.Members)
            {
                var dto = PostureOf(s, m);
                var post = dto.Advance.Objective;
                bool window = (Vector3)post != (Vector3)posts[3];
                Assert.Equal(SquadDefendPlay.PostRadius, dto.Post.Radius);
                Assert.Equal(post, dto.Post.Point);
                Assert.Equal(window, dto.Post.Window);
                Assert.False(dto.Post.HasAlternate, "four men, four points: nothing is left over");

                var block = default(CombatPostureBehavior.CombatPostureBlackboard);
                CombatPostureBehavior.Resolve(in dto, ref block, s.Repo, m);
                Assert.Equal<Vector3>(post, block.Peek.Anchor);
                Assert.Equal(SquadDefendPlay.PostRadius, block.Peek.AnchorRadius);
                // ⭐ D-2l (DA-77) — no proficiency ⇒ Regular ⇒ the frame lean, not the set-back; the survey found no window ⇒ the sill (DA-84)
                Assert.False(dto.Post.SetBack);
                Assert.False(dto.Post.Frame);
                Assert.Equal(window ? Fdp.Toolkit.Spatial.Eqs.FindWindowFiringPosition.BlueprintId : 0u, block.Peek.HideTemplate);
                Assert.Equal(window ? (byte)(Fdp.Toolkit.Tkb.Domain.StanceId.Prone + 1) : (byte)0, block.Peek.HideStanceOverride);
            }

            // three men, four windows: the point left over is each man's alternate
            var t = new Squad(members: 3);
            t.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            t.Tick(); t.Tick(); t.Tick(); t.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(t, DefendQuery(t, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0));
            t.Orders.Clear();
            t.Tick(); t.Tick(); t.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            var first = t.Members.Single(m => (Vector3)PostureOf(t, m).Advance.Objective == new Vector3(0, 5, 0));
            var spare = PostureOf(t, first).Post;
            Assert.True(spare.HasAlternate);
            Assert.Equal<Vector3>(new Vector3(0, 9, 0), spare.Alternate);
            Assert.True(spare.Window);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2b (DA-6, DA-16, DA-42) — the squad's MEDIAN man decides where its windows are held: a Veteran squad asks for
        /// SET-BACK window posts and each window man hides set back; a Militia squad asks for the sill and its men hide there; one Elite
        /// among two militia does not move the median. ⭐ D-2l (DA-77, R-2059) — a REGULAR squad no longer sets back (it stands at the frame,
        /// asked from the survey; none here) and only a Regular-or-better squad asks that survey. ✅ Red-proofs: the tier read from the
        /// commander (no component ⇒ Regular) ⇒ the militia ask the survey; the set-back flag not passed to the man ⇒ he hides at the sill.
        /// </summary>
        [Theory]
        [InlineData(ProficiencyOf.Veteran, ProficiencyOf.Veteran, true, true)]
        [InlineData(ProficiencyOf.Regular, ProficiencyOf.Regular, false, true)]
        [InlineData(ProficiencyOf.Militia, ProficiencyOf.Militia, false, false)]
        [InlineData(ProficiencyOf.Militia, ProficiencyOf.Elite, false, false)]   // two militia and one elite: the median is militia
        public void CE2275_SquadDefend_TheMedianManDecides_AVeteranSquadSetsBack_AMilitiaSquadHoldsTheSill(float most, float first, bool setBack, bool frames)
        {
            var s = new Squad(members: 3);
            if (!s.Repo.IsComponentTypeRegistered<CombatProficiency>()) s.Repo.RegisterComponent<CombatProficiency>();
            for (int i = 0; i < 3; i++)
                s.Repo.AddComponent(s.Members[i], new CombatProficiency { Authored = i == 0 ? first : most, Set = CombatProficiency.AuthoredSet });
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            var ask = DefendQuery(s, SquadDefendPlay.WindowSite);
            Assert.False(ask.IsNull);
            s.FrameSurvey = null;   // the survey stays where the play made it
            Assert.False(DefendQuery(s, SquadDefendPlay.FrameSite).IsNull, "every squad asks the survey: its house (CE-2555, DA-105); `frames` decides only the frame pass");
            _ = frames;
            s.FrameSurvey = new();
            Assert.Equal(setBack ? Fdp.Toolkit.Spatial.Eqs.FindWindowSetBackPostsAllRound.BlueprintId : Fdp.Toolkit.Spatial.Eqs.FindWindowPostsAllRound.BlueprintId,
                s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(ask).BlueprintId);

            AnswerAll(s, ask, new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(12, 5, 0));
            s.Orders.Clear();
            s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            foreach (var m in s.Members)
            {
                var dto = PostureOf(s, m);
                Assert.True(dto.Post.Window);
                Assert.Equal(setBack, dto.Post.SetBack);
                var block = default(CombatPostureBehavior.CombatPostureBlackboard);
                CombatPostureBehavior.Resolve(in dto, ref block, s.Repo, m);
                Assert.Equal(setBack ? Fdp.Toolkit.Spatial.Eqs.FindWindowSetBackPosition.BlueprintId : Fdp.Toolkit.Spatial.Eqs.FindWindowFiringPosition.BlueprintId,
                    block.Peek.HideTemplate);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2g (DA-5, DA-22, DA-47) — the ROOF is the second ask: only after the windows, only for the men they left, aimed
        /// at the sector's point; a man given a roof post fights it prone behind the parapet (<c>FindRoofPosts</c> as his hide ask, a stance
        /// peek up to the point's crouch), never the window way; with every man posted the cover ask is not made. ✅ Red-proofs: the roof
        /// stage skipped ⇒ two men without a post and the cover ask runs; the roof flag not passed ⇒ his hide ask is cover.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_TheRoofIsAskedAfterTheWindows_ForTheMenLeft_AndARoofManHidesBehindTheParapet()
        {
            var s = new Squad(members: 4);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            Assert.True(DefendQuery(s, SquadDefendPlay.RoofSite).IsNull, "the windows are asked first");
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), new Vector3(2, 25, 0), new Vector3(10, 25, 3));
            s.Tick(); s.Tick();
            NoEdgeWindows(s);   // ⭐ CE-2555 (DA-104) — the edges are asked too, and find none
            var roofAsk = DefendQuery(s, SquadDefendPlay.RoofSite);
            Assert.False(roofAsk.IsNull, "two men are left: the roof is asked");
            ref readonly var sensor = ref s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(roofAsk);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindRoofPosts.BlueprintId, sensor.BlueprintId);
            var roof = new[] { new Vector3(3, 23, 6), new Vector3(9, 23, 6) };
            AnswerAll(s, roofAsk, roof);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.True(DefendQuery(s, SquadDefendPlay.CoverSite).IsNull, "every man holds a post: no cover ask");
            var given = s.LastOrders();
            Assert.Equal(4, given.Count);
            int onRoof = 0;
            foreach (var m in s.Members)
            {
                var dto = PostureOf(s, m);
                bool isRoof = roof.Contains(dto.Post.Point);
                Assert.Equal(isRoof, dto.Post.Roof);
                Assert.Equal(!isRoof, dto.Post.Window);
                var block = default(CombatPostureBehavior.CombatPostureBlackboard);
                CombatPostureBehavior.Resolve(in dto, ref block, s.Repo, m);
                if (!isRoof) continue;
                onRoof++;
                Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindRoofPosts.BlueprintId, block.Peek.HideTemplate);
                Assert.Equal(PeekMode.Stance, block.Peek.Mode);
                Assert.Equal((byte)(Fdp.Toolkit.Tkb.Domain.StanceId.Prone + 1), block.Peek.HideStanceOverride);
                Assert.Equal<Vector3>(dto.Post.Point, block.Peek.Anchor);
            }
            Assert.Equal(2, onRoof);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2h (DA-19, DA-25, DA-48) — the squad's MACHINE GUNNER gets the post with the longest view down the sector:
        /// once the posts are picked, ONE visibility fan is asked (an origin per held post, each looking at the sector's point), and the
        /// gun swaps posts with the holder of the longest mean view; then the posts are given. A squad with no automatic weapon asks
        /// no fan. ✅ Red-proofs: the swap skipped ⇒ the gun keeps the nearest post; the role read skipped ⇒ no fan.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_TheMachineGunnerTakesThePostWithTheLongestView()
        {
            var s = new Squad(members: 4);
            s.Repo.GetComponentRW<UnitSubordinate>(s.Members[1]).Designation = TacticalDesignation.MachineGunner;
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var posts = new[] { new Vector3(2, 25, 0), new Vector3(5, 25, 0), new Vector3(8, 25, 0), new Vector3(11, 25, 0) };
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), posts);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Empty(s.Orders);   // the fan comes before the posts are given

            var fan = DefendQuery(s, SquadDefendPlay.FanSite);
            Assert.False(fan.IsNull, "the squad has a gun: the fan is asked");
            var request = ((Fdp.ModuleHost.Abstractions.ISimulationView)s.Repo).GetManagedComponentRO<Fdp.Toolkit.Perception.Survey.WorldSurveyRequest>(fan);
            Assert.Equal(Fdp.Toolkit.Perception.Survey.WorldSurveyKind.VisibilityFan, request.Kind);
            Assert.Equal(4, request.Origins.Count);
            var far = new Vector3(11, 25, 0);
            var payload = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.VisibilityFan };
            for (int o = 0; o < request.Origins.Count; o++)
            {
                var origin = request.Origins[o];
                Assert.InRange(origin.Bearing, MathF.PI / 2f - 0.3f, MathF.PI / 2f + 0.3f);   // toward the sector's point, north (+Y)
                bool longest = new Vector3(origin.X, origin.Y, origin.Z) == far;
                for (int r = 0; r < request.Rays; r++)
                    payload.Rays.Add(new Fdp.Toolkit.Perception.Survey.SurveyRay { Origin = o, Free = longest ? 120f : 20f });
            }
            var now = s.Repo.GetSingleton<GlobalTime>().TotalTime;
            s.Repo.SetComponent(fan, new Fdp.Toolkit.Perception.Survey.WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)now, Version = 1 });
            s.Repo.SetManagedComponent(fan, new Fdp.Toolkit.Perception.Survey.WorldSurveyAnswer { Payload = payload });
            s.Tick(); s.Tick();
            var given = s.LastOrders();
            Assert.Equal(4, given.Count);
            Assert.Equal(far, given[s.Members[1]].Objective);   // the gun on the longest view
            Assert.Equal(posts.OrderBy(p => p.X), given.Values.Select(v => v.Objective).OrderBy(p => p.X));   // the same posts, one each

            var plain = Defending(out _);
            Assert.True(DefendQuery(plain, SquadDefendPlay.FanSite).IsNull, "no automatic weapon: no fan");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2j (DA-16 "Veteran: set-back posts everywhere", DA-50) — a VETERAN squad keeps only the window points its
        /// set-back pass really moved back (§4.2 bit 8 <c>IsSetBack</c>): a window whose room was too shallow is no post, and the man left
        /// without one takes a cover post; a Regular squad keeps both kinds. ✅ Red-proofs: the filter dropped ⇒ the Veteran squad mans the
        /// shallow windows; the tier read as Regular+ instead of Veteran+ ⇒ the Regular squad drops them too.
        /// </summary>
        [Theory]
        [InlineData(ProficiencyOf.Veteran, 2)]
        [InlineData(ProficiencyOf.Regular, 4)]
        public void CE2275_D2j_AVeteranSquad_TakesOnlyRealSetBackWindows(float tier, int windowPosts)
        {
            var s = new Squad(members: 4);
            if (!s.Repo.IsComponentTypeRegistered<CombatProficiency>()) s.Repo.RegisterComponent<CombatProficiency>();
            foreach (var m in s.Members) s.Repo.AddComponent(m, new CombatProficiency { Authored = tier, Set = CombatProficiency.AuthoredSet });
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick();
            var ask = DefendQuery(s, SquadDefendPlay.WindowSite);
            Assert.Equal(tier >= ProficiencyOf.Veteran ? Fdp.Toolkit.Spatial.Eqs.FindDefensiveWindowSetBackPosts.BlueprintId   // ⭐ D-2l — Regular: the sill ask
                                                       : Fdp.Toolkit.Spatial.Eqs.FindDefensiveWindowPosts.BlueprintId,
                s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(ask).BlueprintId);
            const short bit = Fdp.Toolkit.Spatial.Eqs.CoverPointsGenerator.FlagSetBack;
            var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = 4, LastUpdateTick = 7 };
            var span = buf.GetSpanRW();
            span[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 2, PositionY = 25, Score = 1.0f, Flags = bit, FlagsMeaningful = bit };
            span[1] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 6, PositionY = 25, Score = 0.9f, Flags = 0, FlagsMeaningful = bit };    // shallow: at the sill
            span[2] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 10, PositionY = 25, Score = 0.8f, Flags = bit, FlagsMeaningful = bit };
            span[3] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 14, PositionY = 25, Score = 0.7f, Flags = 0, FlagsMeaningful = bit };   // shallow
            s.Orders.Clear();   // with every man on a window the posts go out on the next ticks
            s.Repo.SetComponent(ask, buf);
            s.Tick(); s.Tick();
            if (windowPosts < 4) { AnswerAll(s, DefendQuery(s, SquadDefendPlay.RoofSite)); s.Tick(); s.Tick(); }   // men are left: the roof is asked (empty)
            var cover = DefendQuery(s, SquadDefendPlay.CoverSite);
            if (windowPosts < 4) AnswerAll(s, cover, new Vector3(4, 30, 0), new Vector3(12, 30, 0));
            else Assert.True(cover.IsNull, "every man holds a window post: no cover ask");
            s.Tick(); s.Tick();
            var windows = s.Members.Select(m => PostureOf(s, m)).Where(d => d.Post.Window).Select(d => d.Post.Point.Local.X).OrderBy(x => x).ToArray();
            Assert.Equal(windowPosts, windows.Length);
            if (windowPosts == 2) Assert.Equal(new[] { 2f, 10f }, windows);   // only the windows really set back
        }

        /// <summary>The squad defending at (6, 20) with its sector north, ordered with <paramref name="postsJson"/> (an authored Posts array).</summary>
        private static Squad DefendingWithPosts(string postsJson)
        {
            var s = new Squad(members: 4);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25,\"Posts\":" + postsJson + "}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the posted order reaches the members' ingress (Input) one frame after it leaves the brain
            return s;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2f (DA-5, DA-46) — AUTHORED fighting positions come first: four for four men ⇒ every man holds one and the
        /// terrain is never asked; the authored window post is fought the window way and NOT set back (the author placed him); an authored
        /// <c>watchTowards</c> turns that man's arc to it (here west, against a north sector). Two for four men ⇒ two men take them and the
        /// window ask still runs for the other two.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_AuthoredPostsComeFirst_TheTerrainIsAskedOnlyForTheMenLeft_AndAWatchPointTurnsTheArc()
        {
            var s = DefendingWithPosts("[{\"point\":[2,24,0],\"window\":true},{\"point\":[5,24,3]},{\"point\":[9,24,0]},"
                                     + "{\"point\":[12,22,0],\"watchTowards\":[-60,22,0]}]");
            Assert.Equal(SquadDefendManeuver.PhasePosting, s.Phase);
            Assert.True(DefendQuery(s, SquadDefendPlay.WindowSite).IsNull, "every man holds an authored post: no window ask");
            Assert.True(DefendQuery(s, SquadDefendPlay.CoverSite).IsNull, "… and no cover ask");
            var given = s.LastOrders();
            var authored = new[] { new Vector3(2, 24, 0), new Vector3(5, 24, 3), new Vector3(9, 24, 0), new Vector3(12, 22, 0) };
            Assert.Equal(authored.OrderBy(p => p.X), given.Values.Select(v => v.Objective).OrderBy(p => p.X));
            foreach (var m in s.Members)
            {
                var dto = PostureOf(s, m);
                bool window = (Vector3)dto.Post.Point == (Vector3)authored[0];
                Assert.Equal(window, dto.Post.Window);
                Assert.False(dto.Post.SetBack, "an authored post is where the author put him");
                ref readonly var arc = ref s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(m);
                bool west = Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(dto.Post.Point, arc.LeftBearing, arc.RightBearing, 0f, 0f, dto.Post.Point + new Vector3(-50, 0, 0));
                bool north = Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(dto.Post.Point, arc.LeftBearing, arc.RightBearing, 0f, 0f, dto.Post.Point + new Vector3(0, 50, 0));
                if ((Vector3)dto.Post.Point == (Vector3)authored[3]) Assert.True(west && !north, "his watch point turned his arc west");
                else Assert.True(north && !west, "the others face the sector");
            }

            var s2 = DefendingWithPosts("[{\"point\":[2,24,0],\"window\":true},{\"point\":[12,22,0]}]");
            Assert.False(DefendQuery(s2, SquadDefendPlay.WindowSite).IsNull, "two men are left: the window ask runs");
            AnswerAll(s2, DefendQuery(s2, SquadDefendPlay.WindowSite), new Vector3(6, 25, 0), new Vector3(8, 25, 3));
            s2.Orders.Clear();
            s2.Tick(); s2.Tick();
            var points = s2.LastOrders().Values.Select(v => v.Objective).ToList();
            Assert.Contains(new Vector3(2, 24, 0), points);
            Assert.Contains(new Vector3(12, 22, 0), points);
            Assert.Contains(new Vector3(6, 25, 0), points);
            Assert.Contains(new Vector3(8, 25, 3), points);
            foreach (var m in s2.Members)   // a Veteran squad sets its window posts back — but not the one the author placed (D-2b, D-2f)
            {
                var dto = PostureOf(s2, m);
                if ((Vector3)dto.Post.Point == new Vector3(2, 24, 0)) Assert.True(dto.Post.Window && !dto.Post.SetBack && !dto.Post.Frame, "the authored window: where he was put");
                if ((Vector3)dto.Post.Point == new Vector3(6, 25, 0)) Assert.True(dto.Post.Window && !dto.Post.SetBack, "the terrain's window: a Regular squad's sill (no frame found)");
            }
        }

        // ── ⭐ CE-2275 D-2l — the frame lean (DA-77…DA-84, R-2059; 📄 DESIGN_Defend_And_Attack_Position.md §8c D-2l) ─────────────────

        /// <summary>One building whose north face runs along y = 25 (outward +Y) with windows at <paramref name="windows"/> (x, width).</summary>
        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload NorthFace(params (float X, float Width)[] windows)
        {
            var a = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            a.Faces.Add(new Fdp.Toolkit.Perception.Survey.SurveyFace { Building = 3, AX = -5, AY = 25, BX = 20, BY = 25, OutX = 0, OutY = 1 });
            foreach (var w in windows)
                a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 3, Kind = 1, X = w.X, Y = 25, Z = 1f, Width = w.Width, SillZ = 0.9f, HeadZ = 2f, Face = 0 });
            return a;
        }

        /// <summary>
        /// ⭐⭐ <c>WindowFrame</c> (pure, D-2l DA-78/DA-79/DA-82) — a window's frame from the survey: two points 0.25 m past each edge along the
        /// wall and 0.5 m inside it, the opening at the post's height; the frame point AWAY from the target; the side a man there leans to
        /// reach the opening, by his facing and by the frame alone; no window within 2.5 m ⇒ no frame. ✅ Red-proofs: the face's outward
        /// ignored (post→portal) — same here, so the inside offset is checked on a post off the centre line; Facing returning the nearer point
        /// ⇒ the target side.
        /// </summary>
        [Fact]
        public void CE2275_D2l_WindowFrame_FromTheSurvey_TheSideAwayFromTheTarget_AndTheLeanSide()
        {
            var answer = NorthFace((2f, 1f));
            Assert.True(WindowFrame.FromSurvey(answer, new Vector3(2.4f, 23.8f, 3f), out var a, out var b, out var opening));
            Assert.Equal(new Vector3(2f, 25f, 3f), opening);
            Assert.InRange(Vector3.Distance(a, new Vector3(1.25f, 24.5f, 3f)), 0f, 1e-4f);   // left of a man looking out (north) is west
            Assert.InRange(Vector3.Distance(b, new Vector3(2.75f, 24.5f, 3f)), 0f, 1e-4f);
            Assert.False(WindowFrame.FromSurvey(answer, new Vector3(6f, 24f, 0f), out _, out _, out _), "no window within 2.5 m");
            Assert.False(WindowFrame.FromSurvey(null, new Vector3(2f, 24f, 0f), out _, out _, out _));

            // a target to the north-west ⇒ the EAST frame point (he sees west through the opening from beside its east edge)
            Assert.Equal(b, WindowFrame.Facing(a, b, opening, new Vector3(-40f, 120f, 0f)));
            Assert.Equal(a, WindowFrame.Facing(a, b, opening, new Vector3(40f, 120f, 0f)));
            Assert.Equal(a, WindowFrame.Other(a, b, b));

            // looking north from the east point the opening is on his LEFT; from the west point on his right
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanLeft, WindowFrame.SideToward(b, 0f, opening));
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanRight, WindowFrame.SideToward(a, 0f, opening));
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanLeft, WindowFrame.SideFromFrame(a, b, opening, b));
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanRight, WindowFrame.SideFromFrame(a, b, opening, a));
            // facing north-east from the west point, the opening (east-north-east of him) is still to his right
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanRight, WindowFrame.SideToward(a, 30f, opening));
        }

        /// <summary>The squad of three Regulars at (6, 20), sector north (its point (0, 120)), at the position; window ask still open.</summary>
        private static Squad DefendingThree(float tier = ProficiencyOf.Regular)
        {
            var s = new Squad(members: 3);
            if (!s.Repo.IsComponentTypeRegistered<CombatProficiency>()) s.Repo.RegisterComponent<CombatProficiency>();
            foreach (var m in s.Members) s.Repo.AddComponent(m, new CombatProficiency { Authored = tier, Set = CombatProficiency.AuthoredSet });
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(0, 20, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Order("{\"Position\":[6,20,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            for (int i = 0; i < 3; i++) s.Teleport(s.Members[i], new Vector3(4f + i, 20f, 0f));
            return s;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2l (DA-77, DA-78, DA-79, R-2059) — a REGULAR squad asks ONE building survey of its position with its window ask;
        /// each window point with a window in the survey becomes a FRAME post at the frame point away from the sector, its order carrying both
        /// frame points and the opening, and his posture flies the frame mode (the sill shape as the fallback); a window the survey does not
        /// know stays a sill post (DA-84). ✅ Red-proofs: the frame pass skipped ⇒ every post at the sill point; <c>Frame</c> not passed to the
        /// posture ⇒ <c>Peek.Frame</c> 0; Facing toward the target ⇒ the west frame points.
        /// </summary>
        [Fact]
        public void CE2275_D2l_ARegularSquad_FightsItsWindowsFromBesideTheFrame_AwayFromTheSector()
        {
            var s = DefendingThree();
            s.FrameSurvey = NorthFace((2f, 1f), (10f, 1.2f));
            s.Tick(); s.Tick(); s.Tick();
            var survey = DefendQuery(s, SquadDefendPlay.FrameSite);
            Assert.Equal(Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey,
                ((Fdp.ModuleHost.Abstractions.ISimulationView)s.Repo).GetManagedComponentRO<Fdp.Toolkit.Perception.Survey.WorldSurveyRequest>(survey).Kind);
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), new Vector3(2, 24.5f, 0), new Vector3(10, 24.5f, 0), new Vector3(14, 24.5f, 0));
            s.Orders.Clear();
            s.Tick(); s.Tick();
            var given = s.Members.Select(m => PostureOf(s, m)).ToList();
            Assert.Equal(3, given.Count);
            var east1 = new Vector3(2.75f, 24.5f, 0f);    // the sector's point is north-west of both windows ⇒ their EAST frame points
            var east2 = new Vector3(10.85f, 24.5f, 0f);
            var first = given.Single(d => Vector3.Distance(d.Post.Point, east1) < 1e-3f);
            var second = given.Single(d => Vector3.Distance(d.Post.Point, east2) < 1e-3f);
            var sill = given.Single(d => (Vector3)d.Post.Point == new Vector3(14, 24.5f, 0));
            Assert.True(first.Post.Frame && second.Post.Frame && first.Post.Window && !first.Post.SetBack);
            Assert.Equal<Vector3>(new Vector3(2f, 25f, 0f), first.Post.Opening);
            Assert.InRange(Vector3.Distance(first.Post.FrameA, new Vector3(1.25f, 24.5f, 0f)), 0f, 1e-3f);
            Assert.InRange(Vector3.Distance(first.Post.FrameB, east1), 0f, 1e-3f);
            Assert.True(sill.Post.Window && !sill.Post.Frame, "a window the survey does not know: the sill (DA-84)");
            Assert.True(DefendQuery(s, SquadDefendPlay.FrameSite).IsNull, "the survey goes once its answer is read");

            var m0 = s.Members.First(m => PostureOf(s, m).Post.Frame);
            var dto = PostureOf(s, m0);
            var block = default(CombatPostureBehavior.CombatPostureBlackboard);
            CombatPostureBehavior.Resolve(in dto, ref block, s.Repo, m0);
            Assert.Equal((byte)1, block.Peek.Frame);
            Assert.Equal<Vector3>(dto.Post.FrameA, block.Peek.FrameA);
            Assert.Equal<Vector3>(dto.Post.FrameB, block.Peek.FrameB);
            Assert.Equal<Vector3>(dto.Post.Opening, block.Peek.Opening);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindWindowFiringPosition.BlueprintId, block.Peek.HideTemplate);   // the fallback: the sill
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2l (DA-77, DA-84 + D-2j) — a VETERAN squad keeps its set-back post where the room is deep enough (never a frame
        /// there, though a window lies within reach), stands at the frame of a shallow window that has one, and drops a shallow window with
        /// none — the man left takes a cover post. ✅ Red-proofs: shallow windows dropped before the frame pass ⇒ two men on cover; the frame
        /// pass over set-back points ⇒ the deep post moves to the frame.
        /// </summary>
        [Fact]
        public void CE2275_D2l_AVeteranSquad_KeepsItsSetBackPost_StandsAtAShallowWindowsFrame_AndDropsOneWithoutAFrame()
        {
            var s = DefendingThree(ProficiencyOf.Veteran);
            s.FrameSurvey = NorthFace((2f, 1f), (10f, 1.2f));
            s.Tick(); s.Tick(); s.Tick();
            var ask = DefendQuery(s, SquadDefendPlay.WindowSite);
            const short bit = Fdp.Toolkit.Spatial.Eqs.CoverPointsGenerator.FlagSetBack;
            var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = 3, LastUpdateTick = 7 };
            var span = buf.GetSpanRW();
            span[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 2, PositionY = 23, Score = 1.0f, Flags = bit, FlagsMeaningful = bit };      // deep: set back 2 m
            span[1] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 10, PositionY = 24.5f, Score = 0.9f, Flags = 0, FlagsMeaningful = bit };   // shallow, a frame
            span[2] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 14, PositionY = 24.5f, Score = 0.8f, Flags = 0, FlagsMeaningful = bit };   // shallow, no frame
            s.Repo.SetComponent(ask, buf);
            s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.RoofSite));
            s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.CoverSite), new Vector3(16, 30, 0));
            s.Orders.Clear();
            s.Tick(); s.Tick();
            var given = s.Members.Select(m => PostureOf(s, m)).ToList();
            var deep = given.Single(d => (Vector3)d.Post.Point == new Vector3(2, 23, 0));
            Assert.True(deep.Post.SetBack && !deep.Post.Frame, "deep enough: the set-back post");
            var framed = given.Single(d => d.Post.Frame);
            Assert.InRange(Vector3.Distance(framed.Post.Point, new Vector3(10.85f, 24.5f, 0f)), 0f, 1e-3f);
            Assert.False(framed.Post.SetBack);
            Assert.Contains(given, d => (Vector3)d.Post.Point == new Vector3(16, 30, 0) && !d.Post.Window);
            Assert.DoesNotContain(given, d => d.Post.Point.Local.X == 14f);
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-2l (DA-84) — the survey never answers: after <see cref="SquadDefendPlay.AskTimeoutSeconds"/> the posts go out as
        /// sill posts (a squad never waits forever for a frame). ✅ Red-proof: no timeout ⇒ no orders.
        /// </summary>
        [Fact]
        public void CE2275_D2l_TheSurveyNeverAnswers_ThePostsGoOutAtTheSill()
        {
            var s = DefendingThree();
            s.FrameSurvey = null;
            s.Tick(); s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), new Vector3(2, 24.5f, 0), new Vector3(10, 24.5f, 0), new Vector3(14, 24.5f, 0));
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Empty(s.Orders);   // waiting for the frames
            for (int i = 0; i < (int)(SquadDefendPlay.AskTimeoutSeconds / 0.016f) + 5; i++) s.Tick();
            var given = s.Members.Select(m => PostureOf(s, m)).ToList();
            Assert.Equal(3, given.Count);
            Assert.All(given, d => Assert.True(d.Post.Window && !d.Post.Frame));
        }

        /// <summary>⭐ <c>CE-2373</c> D-2m — a fan answer: candidate o sees far (100 m) along the bearings <paramref name="open"/>[o] accepts,
        /// 1 m elsewhere; the rays spread as the solver spreads them.</summary>
        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload Fan(params Func<float, bool>[] open)
        {
            var payload = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.VisibilityFan };
            float half = CoveragePosts.HalfArc;
            for (int o = 0; o < open.Length; o++)
                for (int r = 0; r < CoveragePosts.Rays; r++)
                {
                    float b = -half + 2f * half * r / (CoveragePosts.Rays - 1);
                    payload.Rays.Add(new Fdp.Toolkit.Perception.Survey.SurveyRay { Origin = o, Bearing = b, Free = open[o](b) ? 100f : 1f });
                }
            return payload;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2373</c> (AQ104 L, D-2m DL-2…DL-4) — a LONE all-round defender is posted for COVERAGE, not nearness, and guards on a round:
        /// three window posts — the nearest sees only north, one sees the east half, one the west half. He is posted at the east one (the most
        /// it sees), after RoundDwellSeconds there he goes to the west one (the half not yet watched), never to the north one (it adds nothing); and with
        /// an enemy known in the area he stays where he is. ✅ Red-proofs: the picker fed the ask's order ⇒ the nearest (north) post; no round
        /// ⇒ he stays east; the round ignoring a known enemy ⇒ he moves.
        /// </summary>
        [Fact]
        public void CE2373_ALoneDefender_IsPostedForCoverage_AndGuardsOnARound_UntilAnEnemyIsKnown()
        {
            var s = new Squad(members: 1);
            var north = new Vector3(0, 2, 3); var east = new Vector3(6, 0, 3); var west = new Vector3(-6, 0, 3);
            s.CoverageSurvey = Fan(b => b > 1.2f && b < 1.9f, b => MathF.Abs(b) < MathF.PI / 2f + 0.1f, b => MathF.Abs(b) > MathF.PI / 2f - 0.1f);
            s.Order("{\"Position\":[0,0,0],\"SearchRadius\":10}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), north, east, west);
            s.Orders.Clear();
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal<Vector3>(east, PostureOf(s, s.Members[0]).Post.Point);

            s.Teleport(s.Members[0], east);
            s.Tick();
            s.Orders.Clear();
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Empty(s.Orders);   // not yet: RoundDwellSeconds on each post
            s.Pause(SquadDefendPlay.RoundDwellSeconds + 1);
            s.Tick(); s.Tick();
            Assert.Equal<Vector3>(west, PostureOf(s, s.Members[0]).Post.Point);

            s.Teleport(s.Members[0], west);
            s.Tick();
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(20, 0, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(20, 0, 0), reporters: 1);
            s.Orders.Clear();
            s.Pause(SquadDefendPlay.RoundDwellSeconds + 1);
            s.Tick(); s.Tick();
            Assert.True(s.Orders.Count == 0 || PostureOf(s, s.Members[0]).Post.Point.Local.Equals((Fdp.Core.WorldPoint)west), "an enemy in the area: no round");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8312</c> (📐 <c>ia-area-defend</c>) — the all-round defence's COVERAGE fan looks from where each post WATCHES: a Regular's two window
        /// posts are frame posts (0.5 m inside the wall, beside the opening), and the fan's origins are their OPENINGS on the wall (y 25), not the frame
        /// points. ✅ Red-proof: the fan from the post point ⇒ origins at y 24.5 ⇒ red.
        /// </summary>
        [Fact]
        public void CE8312_TheCoverageFan_LooksFromAFramePostsOpening_NotFromBehindTheWall()
        {
            var s = new Squad(members: 1);
            if (!s.Repo.IsComponentTypeRegistered<CombatProficiency>()) s.Repo.RegisterComponent<CombatProficiency>();
            s.Repo.AddComponent(s.Members[0], new CombatProficiency { Authored = ProficiencyOf.Regular, Set = CombatProficiency.AuthoredSet });
            s.FrameSurvey = NorthFace((2f, 1f), (12f, 1f));
            s.CoverageSurvey = null;   // never answered: the request stays up to be read
            s.Teleport(s.Members[0], new Vector3(7, 30, 0));
            s.Order("{\"Position\":[7,32,0],\"SearchRadius\":10}", BehaviorNames.SquadDefend);   // all-round: no engagement area
            s.Tick(); s.Tick(); s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), new Vector3(2, 24.5f, 0), new Vector3(12, 24.5f, 0));
            for (int i = 0; i < 6; i++) s.Tick();
            var fan = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, SquadDefendPlay.CoverageSite);
            Assert.False(fan.IsNull, "the coverage fan was asked");
            var origins = s.Repo.GetComponent<Fdp.Toolkit.Perception.Survey.WorldSurveyRequest>(fan).Origins;
            Assert.Equal(2, origins.Count);
            Assert.All(origins, o => Assert.Equal(25f, o.Y, 2));   // on the wall, in the opening
            Assert.Contains(origins, o => MathF.Abs(o.X - 2f) < 0.01f);
            Assert.Contains(origins, o => MathF.Abs(o.X - 12f) < 0.01f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3463</c> (📐 <c>ia-area-defend</c>) — an ALL-ROUND frame post faces OUT THROUGH ITS WINDOW (DA-79): the defended centre lies
        /// in the open NORTH of a north-facing window, so "outward from the centre" would aim him SOUTH into his own house; his arc (where he
        /// looks and may fire) covers the north. ✅ Red-proof: the outward arc ⇒ the north point is outside it.
        /// </summary>
        [Fact]
        public void CE3463_AnAllRoundFramePost_FacesOutThroughItsWindow_NotOutwardFromTheCentre()
        {
            var s = new Squad(members: 1);
            if (!s.Repo.IsComponentTypeRegistered<CombatProficiency>()) s.Repo.RegisterComponent<CombatProficiency>();
            s.Repo.AddComponent(s.Members[0], new CombatProficiency { Authored = ProficiencyOf.Regular, Set = CombatProficiency.AuthoredSet });
            s.FrameSurvey = NorthFace((2f, 1f));
            s.Teleport(s.Members[0], new Vector3(2, 30, 0));
            s.Order("{\"Position\":[2,32,0],\"SearchRadius\":10}", BehaviorNames.SquadDefend);   // all-round: no engagement area
            s.Tick(); s.Tick(); s.Tick(); s.Tick();
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite), new Vector3(2, 24.5f, 0));
            s.Orders.Clear();
            for (int i = 0; i < 4; i++) s.Tick();
            var dto = PostureOf(s, s.Members[0]);
            Assert.True(dto.Post.Frame, "a frame post");
            ref readonly var arc = ref s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(s.Members[0]);
            Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(dto.Post.Point, arc.LeftBearing, arc.RightBearing, 0f, 0f, new Vector3(2, 60, 0)),
                $"his arc faces out of the window, north (arc {arc.LeftBearing}..{arc.RightBearing})");
            Assert.False(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(dto.Post.Point, arc.LeftBearing, arc.RightBearing, 0f, 0f, new Vector3(2, 0, 0)),
                "not south, into his own house");
        }

        /// <summary>⭐ <c>CE-2373</c> D-2m — the pure greedy union and the round's next post: the post seeing most first, a post adding fewer than
        /// <see cref="CoveragePosts.MinRoundGain"/> is no round post; the next round post is the one whose probes were watched longest ago.</summary>
        [Fact]
        public void CE2373_Coverage_GreedyUnion_AndTheRoundGoesWhereItWatchedLeast()
        {
            Span<uint> sees = stackalloc uint[] { 0b11u, 0xFF00u, 0x00FFu, 0x0100u };
            Span<int> order = stackalloc int[4];
            int round = CoveragePosts.Greedy(sees, order);
            Assert.Equal(new[] { 1, 2, 0, 3 }, order.ToArray());
            Assert.Equal(2, round);   // 0 adds nothing after 1 and 2; 3 is inside 1

            Span<double> watched = stackalloc double[CoveragePosts.ProbeCount];
            for (int q = 0; q < 8; q++) watched[q] = 50;    // the low byte watched at 50 s
            for (int q = 8; q < 16; q++) watched[q] = 90;   // the high byte at 90 s
            Span<uint> roundSees = stackalloc uint[] { 0xFF00u, 0x00FFu, 0x0F0Fu };
            Assert.Equal(1, CoveragePosts.NextRound(roundSees, current: 0, watched, now: 100, since: 0));
        }

        /// <summary>⭐ CE-2334 — where <paramref name="m"/>'s latest <c>AdvanceTo</c> order sends him.</summary>
        private static Vector3 AdvanceOf(Squad s, Entity m)
        {
            var o = s.Orders.Last(x => x.Entity.Equals(m) && (x.IntentId == BehaviorNames.AdvanceTo || x.IntentId == BehaviorNames.CombatPosture));
            Assert.Equal(BehaviorNames.AdvanceTo, o.IntentId);
            return System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).Objective;
        }

        private static CombatPostureParamsJsonDto PostureOf(Squad s, Entity m)
        {
            var o = s.Orders.Last(x => x.Entity.Equals(m) && x.IntentId == BehaviorNames.CombatPosture);
            return System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> D-1 (DA-38) — three rounds at one man within 10 s move him to his alternate post (the nearest free point the
        /// terrain gave) with PROGRESS Displacing; two do not. ✅ Red-proof: the count never reaching three (a hit counted once per window)
        /// ⇒ he stays.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_AManUnderFire_MovesToHisAlternatePost_AndReportsDisplacing()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0));
            s.Orders.Clear();
            s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            var given = s.LastOrders();
            var first = s.Members.Single(m => given[m].Objective == new Vector3(0, 5, 0));
            foreach (var m in s.Members) s.Teleport(m, given[m].Objective);
            s.Tick();

            void RoundAt(Entity m) { s.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = m, What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss }); s.Tick(); s.Tick(); s.Tick(); s.Tick(); }   // ⭐ CE-2283 — the count is the sensor's: one frame more. E-3 (CE-4509) ① — production frame order: +1, RecentSenses (Input) holds the edge one frame later
            s.Orders.Clear();
            RoundAt(first); RoundAt(first);
            Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(first));
            RoundAt(first);
            Assert.Equal(new Vector3(0, 9, 0), s.LastOrders()[first].Objective);
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Displacing));
        }

        /// <summary>A squad of three defending at (4, 0) whose window ask gave (0,5) (4,5) (8,5) and a spare behind each — (0,9), and the
        /// nearer (4,8) and (8,8), so one man's move changes nobody else's alternate; every man on his post and running his order (as
        /// SimHost would have him). Returns the man on (0,5).</summary>
        private static Entity PostedAndRunning(Squad s)
        {
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0), new Vector3(4, 8, 0), new Vector3(8, 8, 0));
            s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            var given = s.LastOrders();
            foreach (var m in s.Members)
            {
                s.Teleport(m, given[m].Objective);
                s.Repo.AddComponent(m, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.CombatPosture), Origin = BehaviorOrigin.Superior });
                RunsHisOrder(s, m);
            }
            s.Tick();
            return s.Members.Single(m => given[m].Objective == new Vector3(0, 5, 0));
        }

        /// <summary>⭐ <c>CE-4612</c> — what the ingress records when a member starts his order (as this fixture fakes the start): the start record
        /// with the request id his commander sent, so <c>CommandOrders.StillRunning</c> recognises HIS order by id.</summary>
        private static void RunsHisOrder(Squad s, Entity m)
        {
            var entry = SubordinateOrders.Of(s.Repo, s.Commander)!.Orders.Single(e => e.Member.Equals(m));
            if (!s.Repo.TryGetTable(typeof(BehaviorStartRecord), out _)) s.Repo.RegisterManagedComponent<BehaviorStartRecord>();
            s.Repo.SetManagedComponent(m, new BehaviorStartRecord
            {
                BehaviorName = entry.Behavior, JsonParams = entry.Json, InstanceId = s.Repo.GetComponentRO<BehaviorState>(m).InstanceId, RequestId = entry.RequestId,
            });
        }

        private static void RoundAt(Squad s, Entity m)
        {
            s.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = m, What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2283 — the round → PositionUntenable (the sensor) → the play: one frame more than the play's own count. E-3 (CE-4509) ① — production frame order: +1, RecentSenses (Input) holds the edge one frame later
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2304</c> — a re-issue re-sends only the orders that CHANGED: one man displaced gets his new post, the two still running
        /// theirs get nothing (an unchanged re-send stopped each of them and started him again — measured live, every posted man's move
        /// restarting in step). A man no longer running his order (a reaction took him) gets it again on the next re-issue.
        /// ✅ Red-proof: <c>Keep</c> publishing regardless ⇒ all three get an order.
        /// </summary>
        [Fact]
        public void CE2304_AReissue_ResendsOnlyTheMenWhoseOrderChanged_AndAManWhoStoppedRunningHisGetsItAgain()
        {
            var s = new Squad(members: 3);
            var first = PostedAndRunning(s);
            s.Orders.Clear();
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.Equal(new Vector3(0, 9, 0), s.LastOrders()[first].Objective);
            Assert.Equal(new[] { first }, s.Orders.Select(o => o.Entity).Distinct().ToArray());
            RunsHisOrder(s, first);   // ⭐ CE-4612 — he started the new order (the ingress would record its request id)

            var other = s.Members.First(m => !m.Equals(first));
            ref var reacting = ref s.Repo.GetComponentRW<BehaviorState>(other);
            reacting.ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.Suppress);   // his own reaction
            reacting.Origin = BehaviorOrigin.Reaction;                                     // ⭐ CE-4612 — as the ingress marks one (it was left Superior)
            s.Repo.GetComponentRW<BehaviorState>(first).ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.CombatPosture);
            s.Orders.Clear();
            s.Pause(1.0);   // back from a pause: the runner re-issues every order (S1-G)
            s.Tick(); s.Tick();
            Assert.Equal(new[] { other }, s.Orders.Select(o => o.Entity).Distinct().ToArray());
        }

        /// <summary>
        /// ⭐ <c>CE-4877</c> ③ (the order flip-flop heard on the IG radio) — an UNCHANGED suppress order is not re-sent: the man runs the suppress the play
        /// gave him, the same target and spot again sends nothing; a moved spot goes out. 📐 uf-car-shootout: the same Suppress to every man every ~5 s.
        /// 🔴 Red-proof: Suppress through Publish ⇒ the repeat is sent ⇒ red.
        /// </summary>
        [Fact]
        public void CE4877_AnUnchangedSuppress_IsNotResent_AMovedSpotIs()
        {
            var s = new Squad(members: 3);
            var m = PostedAndRunning(s);
            var enemy = s.Repo.CreateEntity();
            int Sent() => s.Orders.Count(o => o.Entity.Equals(m) && o.IntentId == BehaviorNames.Suppress);   // (the orders reach the log on the next tick)
            s.Orders.Clear();
            SquadManeuverRunner.Suppress(s.Repo, s.Commander, m, enemy, new Vector3(4f, 120f, 0f), new Vector3(0f, 5f, 0f), 2f);
            s.Tick();
            Assert.Equal(1, Sent());
            RunsHisOrder(s, m);
            ref var runs = ref s.Repo.GetComponentRW<BehaviorState>(m);
            runs.ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.Suppress);
            runs.Origin = BehaviorOrigin.Superior;
            SquadManeuverRunner.Suppress(s.Repo, s.Commander, m, enemy, new Vector3(4f, 120f, 0f), new Vector3(0f, 5f, 0f), 2f);
            s.Tick();
            Assert.Equal(1, Sent());   // the same suppress: nothing sent
            SquadManeuverRunner.Suppress(s.Repo, s.Commander, m, enemy, new Vector3(9f, 120f, 0f), new Vector3(0f, 5f, 0f), 2f);
            s.Tick();
            Assert.Equal(2, Sent());   // the spot moved: sent
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2304</c> (DA-58) — PROGRESS Set once every man has REACHED his post, not once all stand on them in one frame: the
        /// first man gets there and then fights 6 m out (a hide point, a peek); the others arrive later ⇒ Set. Not before the last arrives.
        /// 📌 Live, without it: every man at his post, and no frame in 4½ minutes with all seven within 4 m. ✅ Red-proof: "within
        /// <see cref="SquadDefendPlay.PostRadius"/> now" instead of the latch ⇒ no Set.
        /// </summary>
        [Fact]
        public void CE2304_Set_CountsAManWhoReachedHisPost_EvenWhenHeFightsFromBesideIt()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0));
            s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            var given = s.LastOrders();
            var first = s.Members.Single(m => given[m].Objective == new Vector3(0, 5, 0));
            s.Teleport(first, given[first].Objective);
            s.Tick();
            s.Teleport(first, given[first].Objective + new Vector3(-6, 0, 0));   // he fights from beside his post
            s.Tick(); s.Tick();
            Assert.False(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Set), "the others are not there yet");
            foreach (var m in s.Members.Where(m => !m.Equals(first))) s.Teleport(m, given[m].Objective);
            s.Tick(); s.Tick();
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Set));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2304</c> (DA-56) — a displaced man is not sent straight back by the rounds of the fire he moves through: for
        /// <see cref="SquadDefendPlay.DisplacedGraceSeconds"/> after the move his rounds do not count; after it, three more move him again.
        /// 📌 Live, without it: 43 displacements in 14 s, every man ping-ponging between two posts. ✅ Red-proof: the grace check dropped ⇒
        /// three rounds right after the move send him back.
        /// </summary>
        [Fact]
        public void CE2304_ADisplacedMan_IsNotSentStraightBack_TheRoundsWhileHeMovesDoNotCount()
        {
            var s = new Squad(members: 3);
            var first = PostedAndRunning(s);
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.Equal(new Vector3(0, 9, 0), s.LastOrders()[first].Objective);
            s.Teleport(first, new Vector3(0, 9, 0));

            s.Orders.Clear();
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(first));   // still inside the grace: he stays

            for (int i = 0; i < (int)(SquadDefendPlay.DisplacedGraceSeconds / 0.016f) + 5; i++) s.Tick();
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.Equal(new Vector3(0, 5, 0), s.LastOrders()[first].Objective);   // untenable again: the free point is his old post
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2604</c> (DA-56) — a man still CROSSING to his post is not moved on by the fire he crosses: past the grace, three rounds at him
        /// 11 m short of it send nothing; once he has reached it, three more move him to his alternate. 📐 <c>tut-m1-ground</c>: a wounded man's
        /// approach under fire took longer than the grace and he was given four posts in 80 s. ✅ Red-proof: the reached check dropped ⇒ the
        /// rounds on the way send him on.
        /// </summary>
        [Fact]
        public void CE2604_AManStillCrossingToHisPost_IsNotMovedOnByTheFireHeCrosses_OnlyOnceHeHoldsIt()
        {
            var s = new Squad(members: 3);
            var first = PostedAndRunning(s);
            RoundAt(s, first); RoundAt(s, first);
            s.Teleport(first, new Vector3(0, 20, 0));   // ⚠ off his post first: the fixture's alternate (0,9) is 4 m from (0,5) — within PostRadius, so he would count as there at once
            RoundAt(s, first);
            Assert.Equal(new Vector3(0, 9, 0), s.LastOrders()[first].Objective);   // DA-38: displaced to (0,9) — he is 11 m short of it

            for (int i = 0; i < (int)(SquadDefendPlay.DisplacedGraceSeconds / 0.016f) + 5; i++) s.Tick();
            s.Orders.Clear();
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.False(s.LastOrders().TryGetValue(first, out var sent) && sent.Objective != new Vector3(0, 9, 0), "past the grace, still crossing: he keeps his post");   // ★

            s.Teleport(first, new Vector3(0, 9, 0));
            s.Tick();
            RoundAt(s, first); RoundAt(s, first); RoundAt(s, first);
            Assert.Equal(new Vector3(0, 5, 0), s.LastOrders()[first].Objective);   // holding it now: untenable ⇒ the alternate
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2275</c> D-2c (DA-21, DA-43) — a seen enemy 25 m behind the posts, outside every man's arc, FLANKS them: the man with the
        /// free point takes it as his alternate and his arc now faces the enemy; PROGRESS Displacing; the same enemy never turns him twice;
        /// an enemy out beyond 50 m flanks nobody. ✅ Red-proofs: the arc test dropped ⇒ a man turns at a contact in front; the once-per-
        /// contact guard dropped ⇒ a second order; the arc not turned ⇒ he still cannot shoot the flanker.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_AFlankedManTakesHisAlternate_FacingTheFlanker_OncePerContact()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input one frame later, so the play's query exists one frame later
            AnswerAll(s, DefendQuery(s, SquadDefendPlay.WindowSite),
                new Vector3(0, 5, 0), new Vector3(4, 5, 0), new Vector3(8, 5, 0), new Vector3(0, 9, 0));
            s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2373 — the coverage fan's round trip
            var given = s.LastOrders();
            var first = s.Members.Single(m => given[m].Objective == new Vector3(0, 5, 0));
            foreach (var m in s.Members) s.Teleport(m, given[m].Objective);
            s.Tick();

            s.Orders.Clear();
            s.Pool(s.Repo.CreateEntity(), new Vector3(4, -80, 0), reporters: 1);   // 85 m behind: too far to flank
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            s.Pool(s.Repo.CreateEntity(), new Vector3(4, 30, 0), reporters: 1);    // 25 m in front: inside every arc
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.Empty(s.Orders);

            var flanker = new Vector3(20, -10, 0);   // 25 m behind and beside the posts, outside every arc
            var enemy = s.Repo.CreateEntity();
            s.Pool(enemy, flanker, reporters: 1);
            s.Tick(); s.Tick(); s.Tick(); s.Tick(); s.Tick();   // ⭐ CE-2283 — the pool → ContactOutsideSector → the play . E-3 (CE-4509) ① — production frame order: +2: RecentSenses (Input) holds the edge a frame later, and the member's ingress takes the posted order a frame after it leaves the brain
            Assert.Equal(new Vector3(0, 9, 0), s.LastOrders()[first].Objective);
            ref readonly var arc = ref s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(first);
            Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(new Vector3(0, 9, 0), arc.LeftBearing, arc.RightBearing, 0f, 0f, flanker),
                "his arc faces the flanker");
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.Displacing));

            s.Orders.Clear();
            s.Pool(enemy, new Vector3(-20, -5, 0), reporters: 1);   // the same man works round behind him again
            s.Tick(); s.Tick(); s.Tick();
            Assert.Empty(s.Orders);   // the same flanker turns nobody twice (no dithering)
        }

        /// <summary>A squad of three at (4, 0) whose own sector looks north (arc from (4, 0), 330°–30°, to 200 m), HOLDING FIRE by an order
        /// of <paramref name="holdBy"/>, ordered to defend where it stands.</summary>
        private static Squad HoldingFire(BehaviorOrigin holdBy)
        {
            var s = new Squad(members: 3);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(4, 0, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.Roe { Fire = Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, SetBy = holdBy });
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            return s;
        }

        private static Fdp.Toolkit.Behavior.Components.RoeFire SquadFire(Squad s) => s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.Roe>(s.Commander).Fire;

        /// <summary>
        /// ⭐⭐ <c>CE-2306</c> (DA-96, Defend &amp; Attack §8e) — an AMBUSH: the same squad under an operator's hold, its order naming the
        /// charge that initiates it, keeps holding while the enemy is INSIDE its sector (the convoy driving into the kill zone) and lifts to
        /// FireAtWill only once the charge is gone (set off). ✅ Red-proofs: <c>InitiatedBy</c> not read ⇒ the contact in the sector lifts it ·
        /// the charge's life not read ⇒ it never lifts.
        /// </summary>
        [Fact]
        public void CE2306_AnAmbush_HoldsThroughTheEnemyInItsSector_AndOpensFireWhenTheChargeGoesOff()
        {
            var s = new Squad(members: 3);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>())
                s.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.WeaponSystemParams>())
                s.Repo.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Mountable>()) s.Repo.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            var ied = s.Repo.CreateEntity();
            s.Repo.AddComponent(ied, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7701 });
            s.Repo.AddComponent(ied, new Fdp.Toolkit.Combat.WeaponSystemParams { Charge = 1 }); s.Repo.AddComponent(ied, new Fdp.Toolkit.Combat.Mountable());
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = new Vector3(4, 0, 0), LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f, SetBy = BehaviorOrigin.Operator,
            });
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Behavior.Components.Roe { Fire = Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, SetBy = BehaviorOrigin.Operator });
            s.Order("{\"Position\":[4,0,0],\"SearchRadius\":25,\"InitiatedBy\":7701}", BehaviorNames.SquadDefend);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            s.Pool(s.Repo.CreateEntity(), new Vector3(4, 120, 0), reporters: 1);   // the convoy, in the kill zone
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, SquadFire(s));
            s.Repo.DestroyEntity(ied);                                               // set off: the charge is torn down
            s.Tick(); s.Tick(); s.Tick();
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, SquadFire(s));
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> DA-35 (corrected; Platoon §6a "alone, it lifts its own hold-fire", DA-7) — a squad defending ALONE under an
        /// operator's hold keeps holding while the only contact is outside its sector, and lifts to FireAtWill the moment one is inside it;
        /// the lift keeps the operator's rank. ✅ Red-proof: the sector test dropped (any contact lifts) ⇒ the outside contact lifts it.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefendAlone_LiftsAnOperatorsHoldFire_OnAContactInsideItsSector_NotOutside()
        {
            var s = HoldingFire(BehaviorOrigin.Operator);
            s.Pool(s.Repo.CreateEntity(), new Vector3(4, -120, 0), reporters: 1);   // behind the squad
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, SquadFire(s));
            s.Pool(s.Repo.CreateEntity(), new Vector3(4, 120, 0), reporters: 1);    // inside the sector
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, SquadFire(s));
            Assert.Equal(BehaviorOrigin.Operator, s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.Roe>(s.Commander).SetBy);
        }

        /// <summary>
        /// ⭐ <c>CE-2275</c> DA-35 — a round at one of its men lifts an alone squad's hold too (DA-7: "a post is fired upon"), and a hold a
        /// SUPERIOR set (a platoon play's) is never lifted by the squad — the platoon lifts it (Platoon §5 Engage). ✅ Red-proofs: the round
        /// trigger dropped ⇒ the first squad keeps holding; the Superior guard dropped ⇒ the second squad lifts.
        /// </summary>
        [Fact]
        public void CE2275_SquadDefend_ARoundAtAManLiftsItsOwnHold_ButNeverAPlatoonsHold()
        {
            var alone = HoldingFire(BehaviorOrigin.Operator);
            alone.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = alone.Members[1], What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
            alone.Tick(); alone.Tick(); alone.Tick(); alone.Tick();   // E-3 (CE-4509) ① — production frame order: +1, RecentSenses (Input) holds the edge one frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, SquadFire(alone));

            var underPlatoon = HoldingFire(BehaviorOrigin.Superior);
            underPlatoon.Pool(underPlatoon.Repo.CreateEntity(), new Vector3(4, 120, 0), reporters: 1);
            underPlatoon.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = underPlatoon.Members[1], What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
            underPlatoon.Tick(); underPlatoon.Tick(); underPlatoon.Tick(); underPlatoon.Tick();   // E-3 (CE-4509) ① — production frame order: +1, RecentSenses (Input) holds the edge one frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, SquadFire(underPlatoon));
        }

        private static bool HasProgress(Squad s, Fdp.Toolkit.Squad.Command.ProgressKind kind)
        {
            if (!s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander)) return false;
            var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
            for (int i = 0; i < q.Count; i++)
                if (q.Items[i].Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Progress && q.Items[i].Report.Subtype == (byte)kind) return true;
            return false;
        }

        // ── CE-2294 CC-D — the first chain: a platoon's task and SOP over its squads' reports (Command Chain §1, §6, §8) ─────────

        /// <summary>A body-less PLATOON (the fixture's commander) over two squads (its members: Alpha in slot 0, Bravo in slot 1); the
        /// squads are stand-ins whose reports the test publishes, folded by the platoon's inbox each frame.</summary>
        private sealed class Platoon
        {
            public readonly Squad S;
            public readonly Fdp.Toolkit.Squad.Command.StaffInboxSystem Inbox = new();
            public Entity Alpha => S.Members[0];
            public Entity Bravo => S.Members[1];
            public Entity Charlie => S.Members[2];

            public Platoon(int squads = 2) => S = new Squad(members: squads);

            /// <summary>⭐ CE-2276 E-2 (DA-63) — the SITREP the platoon asks for lands.</summary>
            public readonly Fdp.Toolkit.Squad.Command.ReportingRequirementsSystem Reporting = new();

            public void Tick() { S.Tick(); Inbox.Execute(S.Repo, 0.016f); Reporting.Execute(S.Repo, 0.016f); }
            public void Ticks(int n) { for (int i = 0; i < n; i++) Tick(); }

            public void Report(Entity from, Fdp.Toolkit.Squad.Command.CommandReport r, float observedAgo = 0f, Entity subject = default)
            {
                Fdp.Core.SimInstant now = Fdp.Toolkit.Squad.Command.CommandPictureOps.Now(S.Repo);
                r.ObservedAt = now - observedAgo;
                S.Repo.Bus.PublishManaged(new Fdp.Toolkit.Squad.Command.SquadReportNotification
                {
                    FromUnit = from, ToUnit = S.Commander, Subject = subject, Report = r, SentAt = now,
                });
            }

            public void ReportSet(Entity from, float observedAgo = 0f)
                => Report(from, new Fdp.Toolkit.Squad.Command.CommandReport
                {
                    Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.Set,
                }, observedAgo);

            public void ReportSpot(Entity from, Vector3 at, byte count)
                => Report(from, new Fdp.Toolkit.Squad.Command.CommandReport
                {
                    Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = at, Count = count,
                    Size = Fdp.Toolkit.Squad.Command.StaffComposerSystem.SizeOf(count),
                });

            public int OrdersTo(Entity squad, string intent) => S.Orders.Count(o => o.Entity.Equals(squad) && o.IntentId == intent);

            public void Bound(float sitrep = 0f)
                => S.Order("{\"SupportPoint\":[0,100,0],\"Objective\":[50,200,0],\"SitrepEverySeconds\":" + sitrep.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}",
                           BehaviorNames.PlatoonBound);
        }

        /// <summary>⭐⭐ <c>CE-2294</c> CC-D (cc-platoon-bound ①②) — <c>PlatoonBound</c> orders the SUPPORT squad (Bravo) once and keeps that
        /// order (no re-send while it stands); the ASSAULT squad (Alpha) is ordered ONLY after Bravo's SET is in the picture; a Set observed
        /// before Alpha's order (the last order's, still on its way) does not finish the task; Alpha's own Set does. ✅ Red-proofs: the
        /// support guard always true ⇒ Alpha ordered at once; the fold ignoring <c>OrderedAt</c> ⇒ the stale Set finishes the task.</summary>
        [Fact]
        public void CE2294_PlatoonBound_OrdersTheSupportSquad_ThenTheAssaultOnlyOnItsSet()
        {
            var p = new Platoon();
            p.Bound(sitrep: 15f);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(BehaviorNames.PlatoonBound, p.S.TaskName);
            Assert.Equal(1, p.OrdersTo(p.Bravo, "Order.Move"));
            Assert.Equal(0, p.OrdersTo(p.Alpha, "Order.Move"));
            p.Ticks(60);
            Assert.Equal(1, p.OrdersTo(p.Bravo, "Order.Move"));          // the order stands: not re-sent
            Assert.Equal(0, p.OrdersTo(p.Alpha, "Order.Move"));

            p.ReportSet(p.Bravo);
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(p.Alpha, "Order.Move"));
            var move = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.MoveOrder>(
                p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var back = move.Location.Local;
            Assert.InRange(Vector2.Distance(new Vector2(back.X, back.Y), new Vector2(50f, 200f)), 0f, 0.1f);

            p.ReportSet(p.Alpha, observedAgo: 5f);                       // observed before Alpha's order: the last order's
            p.Ticks(3);
            Assert.False(p.S.Finished(out _));
            Assert.Equal(BehaviorNames.PlatoonBound, p.S.TaskName);

            p.ReportSet(p.Alpha);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 6 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐⭐ <c>CE-2294</c> CC-D (cc-platoon-bound ③④) — the platoon's SOP (<c>BasicPlatoonSop</c>) takes a reported enemy team as
        /// the edge <c>ReportReceived</c> + <c>ElementReported</c> and REACTS with <c>PlatoonHold</c>: the task pauses, BOTH squads are
        /// ordered to hold (once — the order stands); the lost SPOT ends the hold, its orders are released, and the task RESUMES in its state
        /// and orders its leg's squad (Alpha) again — Bravo, whose leg is behind it, is not re-ordered. ✅ Red-proof: <c>MoveLeg</c> never
        /// re-ordering (orders given once per state) ⇒ Alpha left un-ordered after the hold.</summary>
        /// <summary>⭐⭐ <c>CE-4032</c> — the platoon's hold leaves a squad that is fighting its OWN reaction (here Bravo's ReactToContact)
        /// alone, holds the other at once, and holds Bravo once its reaction ends. 📌 Live on <c>uc-urban-battle</c> the hold replaced Squad
        /// B's contact drill at ~126 s (a reaction yields to any new order). ✅ Red-proof: <c>Fighting</c> dropped ⇒ Bravo held at once.</summary>
        [Fact]
        public void CE4032_ThePlatoonHold_LeavesASquadFightingItsOwnReaction_AndHoldsItWhenThatEnds()
        {
            var p = new Platoon();
            p.S.StartSop("BasicPlatoonSop");
            p.Bound();
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            p.S.Repo.AddComponent(p.Bravo, new BehaviorState
            {
                ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.ReactToContact), Origin = BehaviorOrigin.Reaction,
            });
            p.ReportSpot(p.Alpha, new Vector3(0f, 250f, 0f), 3);
            p.Ticks(SopReactionFrames + 1);   // E-3 (CE-4509) — the report edge to the platoon SOP, then its hold orders to the squads (one frame more) catches it (see SopReactionFrames), +3 for the hold orders to leave and reach the squads
            Assert.Equal(BehaviorNames.PlatoonHold, p.S.TaskName);
            Assert.Equal((1, 0), (p.OrdersTo(p.Alpha, "Order.Hold"), p.OrdersTo(p.Bravo, "Order.Hold")));

            p.S.Repo.GetComponentRW<BehaviorState>(p.Bravo).Origin = BehaviorOrigin.Superior;   // its reaction ended, its task resumed
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(p.Bravo, "Order.Hold"));
        }

        [Fact]
        public void CE2294_ASpotPausesTheTask_BothSquadsHold_ThenTheTaskResumesAndReordersItsLeg()
        {
            var p = new Platoon();
            p.S.StartSop("BasicPlatoonSop");
            p.Bound();
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            p.ReportSet(p.Bravo);
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(p.Alpha, "Order.Move"));

            p.ReportSpot(p.Alpha, new Vector3(0f, 250f, 0f), 3);
            p.Ticks(5);
            Assert.Equal(BehaviorNames.PlatoonHold, p.S.TaskName);
            Assert.True(p.S.Repo.HasComponent<PausedTask>(p.S.Commander));
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, "Order.Hold"), p.OrdersTo(p.Bravo, "Order.Hold")));
            p.Ticks(60);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, "Order.Hold"), p.OrdersTo(p.Bravo, "Order.Hold")));   // the hold stands

            p.ReportSpot(p.Alpha, new Vector3(0f, 250f, 0f), 0);         // lost: the element is gone
            p.Ticks(6);
            Assert.Equal(BehaviorNames.PlatoonBound, p.S.TaskName);
            Assert.Contains(p.S.Clears, c => c.Entity.Equals(p.Alpha));
            Assert.Contains(p.S.Clears, c => c.Entity.Equals(p.Bravo));
            Assert.Equal(2, p.OrdersTo(p.Alpha, "Order.Move"));          // the leg re-ordered on resume
            Assert.Equal(1, p.OrdersTo(p.Bravo, "Order.Move"));          // the support leg is behind the task

            p.ReportSet(p.Alpha);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 6 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐⭐ <c>CE-2288</c> (CC-16, R-2050) — every slot of a commander, named: the running task's params DECODED (PlatoonBound's
        /// legs), the SOP's slots, and — once a reaction pauses the task — the paused task's slots under their own owner, the reaction's as
        /// the task's. ✅ Red-proof: the catalog naming no candidates ⇒ every slot Unknown.</summary>
        [Fact]
        public void CE2288_EverySlotOfACommander_NamedByOwnerAndRole_TheParamsDecoded()
        {
            var p = new Platoon();
            p.S.StartSop("BasicPlatoonSop");
            p.Bound();
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            var slots = Fdp.Toolkit.Behavior.OccurrenceSlotCatalog.Read(p.S.Repo, p.S.Commander, p.S.Registry);
            Assert.NotEmpty(slots);
            var task = Assert.Single(slots, x => x.Owner == Fdp.Toolkit.Behavior.SlotOwnerKind.Task && x.Role == Fdp.Toolkit.Behavior.SlotRole.Params);
            Assert.Equal(BehaviorNames.PlatoonBound, task.Behaviour);
            var bb = Assert.IsType<Dictionary<string, object?>>(task.Value);              // the diagnostic mapper's shape
            var support = Assert.IsType<Dictionary<string, object?>>(bb["Support"]);
            Assert.Equal(1, support["Slot"]);                                            // Bravo supports
            Assert.Contains(slots, x => x.Owner == Fdp.Toolkit.Behavior.SlotOwnerKind.Sop && x.Behaviour == "BasicPlatoonSop");

            p.ReportSet(p.Bravo);
            p.Ticks(3);
            p.ReportSpot(p.Alpha, new Vector3(0f, 250f, 0f), 3);
            p.Ticks(5);
            Assert.Equal(BehaviorNames.PlatoonHold, p.S.TaskName);
            slots = Fdp.Toolkit.Behavior.OccurrenceSlotCatalog.Read(p.S.Repo, p.S.Commander, p.S.Registry);
            Assert.Contains(slots, x => x.Owner == Fdp.Toolkit.Behavior.SlotOwnerKind.PausedTask && x.Behaviour == BehaviorNames.PlatoonBound);
            Assert.Contains(slots, x => x.Owner == Fdp.Toolkit.Behavior.SlotOwnerKind.Task && x.Behaviour == BehaviorNames.PlatoonHold);
        }

        /// <summary>⭐ <c>CE-2294</c> (R-214, CV-8) — only contacts still IN THE FIGHT make the element: dead men stay in memory by design
        /// and a neutral is no enemy, so neither is SPOTted; when the last enemy dies the squad sends the lost SPOT and the platoon's
        /// picture empties. 📌 Found live in cc-platoon-bound (three dead enemies, a count-3 SPOT every 15 s, the hold never ending).
        /// ✅ Red-proof: the in-the-fight filter removed ⇒ the dead are still an element.</summary>
        [Fact]
        public void CE2294_DeadOrNeutralContacts_AreNoElement_TheLastDeathClearsThePicture()
        {
            var c = new Chain(members: 3);
            var enemies = c.S.PoolMany(3, new Vector3(0f, 200f, 0f));
            foreach (var e in enemies) c.S.Repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            c.S.Repo.AddComponent(enemies[2], new EntityInfo { ForceId = ForceId.Neutral });
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(1, c.Picture.Elements.Count);
            Assert.Equal((byte)2, c.Picture.Elements.Items[0].Count);                    // the neutral is not counted

            foreach (var e in enemies) c.S.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(e).Current = 0f;
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(0, c.Picture.Elements.Count);                                   // the lost SPOT, at once (not at the refresh)
        }

        /// <summary>⭐⭐ <c>CE-4666</c> (D-8, user-approved) — a contact the squad heard only THROUGH AN OPENING is where to look, not where the enemy is:
        /// it makes no element (no SPOT, the platoon's picture stays empty); once a member hears it straight it is a source estimate and is SPOTted.
        /// 📌 Live pc-defend-house: a shot 125 m off, heard through the reserve's window, was SPOTted at its own post and turned the line away.
        /// ✅ Red-proof: the HeardThroughFlag skip removed from <c>ComposeSpot</c> ⇒ an element at once ⇒ red.</summary>
        [Fact]
        public void CE4666_AContactHeardOnlyThroughAnOpening_IsNoElement_HeardStraightItIs()
        {
            var c = new Chain(members: 3);
            ref var squad = ref c.S.Repo.GetComponentRW<SquadCognitiveState>(c.S.Commander);
            var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
            span[0] = new SquadContact { EntityId = -1, PositionX = 0f, PositionY = 200f, ThreatScore = 1f, SourceMembersMask = 1,
                                         Flags = (ushort)(SquadContact.AnonymousFlag | SquadContact.HeardThroughFlag) };
            squad.Contacts.Count = 1;
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(0, c.Picture.Elements.Count);                                   // through his window: no enemy there

            c.S.Repo.GetComponentRW<SquadCognitiveState>(c.S.Commander).Contacts.Contacts[0].Flags = SquadContact.AnonymousFlag;
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(1, c.Picture.Elements.Count);                                   // heard straight: SPOTted
        }

        /// <summary>⭐ <c>CE-2294</c> (CB-33, CB-34) — a squad re-SPOTs an element it still holds every 15 s, so the platoon's copy stays
        /// fresh while it is there (a stale one then means it is gone). ✅ Red-proof: the refresh check removed ⇒ no second SPOT.</summary>
        [Fact]
        public void CE2294_AHeldElement_IsReSpotted_Every15Seconds()
        {
            var c = new Chain(members: 3);
            c.S.PoolMany(3, new Vector3(0f, 200f, 0f));
            c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            int sent = c.Composer.SentCount;
            double first = c.Picture.Elements.Items[0].ObservedAt;
            c.S.Pause(8); c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(sent, c.Composer.SentCount);                    // ~11 s: not yet
            c.S.Pause(5); c.Ticks(2); c.S.Pause(3.1); c.Ticks(2);
            Assert.Equal(sent + 1, c.Composer.SentCount);
            Assert.Equal(1, c.Picture.Elements.Count);
            Assert.True(c.Picture.Elements.Items[0].ObservedAt > first + 14f);
        }

        /// <summary>Four squads of <paramref name="men"/> men each under the platoon (the reserve too); returns every squad's men.</summary>
        private static Entity[][] FourSquadsOf(Platoon p, int men)
            => new[] { MakeSquad(p.S, 0, men, 100f), MakeSquad(p.S, 1, men, 100f), MakeSquad(p.S, 2, men, 100f), MakeSquad(p.S, 3, men, 100f) };

        private static void Down(Platoon p, Entity[] men, int count)
        {
            for (int i = 0; i < count; i++) p.S.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(men[i]).Current = 0f;
        }

        /// <summary>⭐⭐ <c>CE-3361</c> ② (DA-67) — the fall-back judges what the DEFENCE has cost: two line squads that took the position with two of eight men
        /// already down (their SITREP was Red from the assault — measured live, Bridgehead) do NOT trip it, whatever colour they report; losing 30 % or more of the
        /// strength they HAD when the defence began on half the line DOES (one squad of three is not half; the second is); one man more (83 %) is not enough.
        /// ✅ Red-proofs: the colour rule back in <c>SlotFailing</c> (absolute) ⇒ the depleted platoon falls back at once · the baseline not recorded ⇒ the same ·
        /// <c>AmberFraction</c> read as 0.5 ⇒ the 50 % loss no longer trips it.</summary>
        [Fact]
        public void CE3361_PlatoonDefend_TheFallBackJudgesWhatTheDefenceCost_NotTheStrengthTheyCameIn()
        {
            var p = new Platoon(squads: 4);
            var men = FourSquadsOf(p, 8);                                     // 8 men: a squad stays combat effective down to 4 (so no Black muddies the 70 % rule)
            Down(p, men[0], 2); Down(p, men[1], 2);                           // the assault's casualties (6 of 8 left): BEFORE the defence is ordered
            EngagedThreeLines(p);
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Red);   // what they report — and what the old rule read
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            p.Ticks(12);
            Assert.Equal((0, 0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));

            Down(p, men[2], 1);                                               // Charlie: 7 of 8 ⇒ fine
            Down(p, men[0], 3);                                               // Alpha: 5 of the 6 it had (83 %) ⇒ fine
            p.Ticks(12);
            Assert.Equal((0, 0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));

            Down(p, men[0], 4);                                               // Alpha: 4 of 6 = 67 % ⇒ failing — but one line squad of three is not half
            p.Ticks(12);
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.BreakContact));
            Down(p, men[1], 4);                                               // Bravo too ⇒ 2 of 3 ⇒ FALL BACK
            p.Ticks(12);
            Assert.Equal((1, 1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));
        }

        private static void Break(Platoon p, Entity[] men, int count)
        {
            if (!p.S.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.Stress>()) p.S.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.Stress>();
            for (int i = 0; i < count; i++) p.S.Repo.AddComponent(men[i], new Fdp.Toolkit.Behavior.Components.Stress { Level = 1f, Broken = 1 });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-7015</c> (AQ101 §R E, R-4227 — the rout) — a defending platoon whose line squads are all ALIVE but half their men BROKEN falls back as if
        /// they were casualties: Alpha and Bravo each keep 4 of 8 standing (50 % of what they had — below the 70 % line), so half the line fails ⇒
        /// <c>HalfTheLineFailing</c> ⇒ <c>FallBackOrders</c>. The same men unbroken ⇒ nothing. ⛔ The shared fighting count the SITREP colour reads
        /// (<c>CombatEffective.FightingMembers</c>, CB-37) is unchanged: 8 of 8. 🔴 Red-proof: <c>SlotFailing</c> back on the fighting count ⇒ no fall-back.
        /// </summary>
        [Fact]
        public void CE7015_PlatoonDefend_HalfTheLineBroken_FallsBack_TheSitrepCountUnchanged()
        {
            var p = new Platoon(squads: 4);
            var men = FourSquadsOf(p, 8);
            EngagedThreeLines(p);
            p.Ticks(12);
            Assert.Equal((0, 0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));

            Break(p, men[0], 4);                                              // Alpha: 4 of 8 broken — alive, out of the fight in spirit
            Break(p, men[1], 4);                                              // Bravo too ⇒ 2 of 3 line squads failing
            Assert.Equal(8, Fdp.Toolkit.Squad.CombatEffective.FightingMembers(p.S.Repo, p.Alpha));   // ⛔ the SITREP's count: unchanged
            Assert.True(Fdp.Toolkit.Squad.CombatEffective.IsInTheFight(p.S.Repo, p.Alpha));
            Assert.Equal(4, Fdp.Toolkit.Squad.CombatEffective.StandingMembers(p.S.Repo, p.Alpha));
            p.Ticks(12);
            Assert.Equal((1, 1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2567</c> (R-2170, user 2026-12-14: <i>"let's do it like the real platoon leader would do it"</i>) — THE RESERVE GOES IN FIRST: two line
        /// squads and a reserve, engaged. Alpha down to 2 of 4 is half the line failing — the platoon does NOT withdraw: the reserve (Charlie) is
        /// committed behind Alpha and joins the line. Bravo down to 2 of 4 as well ⇒ two of three failing ⇒ now it falls back. 📐 pc-defend-house:
        /// Squad 2 (full strength) walked out of H1 at 31 s because the other house had lost two men — its reserve out fetching a casualty, so
        /// here the reserve is on a casevac when Alpha fails, and is RECALLED (fire superiority first, the casualty after). 🔴 Red-proofs: the
        /// reserve guard in <c>HalfTheLineFailing</c> dropped ⇒ Alpha's loss alone sends the platoon back · <c>FailingSquad</c> on the free
        /// reserve only ⇒ the reserve on its casevac is never recalled ⇒ the platoon falls back.
        /// </summary>
        [Fact]
        public void CE2567_PlatoonDefend_HalfTheLineFailing_CommitsTheReserveFirst_FallsBackOnlyWhenTheLineStillFails()
        {
            var p = new Platoon(squads: 3);
            var men = new[] { MakeSquad(p.S, 0, 4, 100f), MakeSquad(p.S, 1, 4, 100f), MakeSquad(p.S, 2, 4, 100f) };
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.ReportSpot(p.Bravo, new Vector3(30f, 100f, 0f), 3);   // inside the area: Engage
            p.Ticks(8);
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            AskCasevac(p, p.Alpha, men[0][0]);                        // Alpha's first man is hit: the reserve goes to fetch him (CE-2305)
            p.Ticks(6);
            Assert.Equal(1, RecoverOrders(p, p.Charlie));

            Down(p, men[0], 2);                                       // Alpha: 2 of 4 standing (50 % — below the 70 % line)
            p.Ticks(12);
            Assert.Equal((0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
            Assert.Equal(2, DefendOrders(p, p.Charlie));               // the reserve is committed…
            Assert.InRange(Vector3.Distance(DefendOrderTo(p, p.Charlie).Position, Vector3.Zero), 14.9f, 15.1f);   // …15 m behind the line (DA-61)

            Down(p, men[1], 2);                                       // Bravo too: two of three line squads failing
            p.Ticks(12);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
        }

        /// <summary>CE-3361 ② — a line squad that LOSES ITS COMBAT EFFECTIVENESS (Black: fewer than min(4, ⌈n/2⌉) men fight) fails whatever its baseline; and a slot with no
        /// baseline (a squad with no roster of men — the older rails' fixture) keeps today's colour rule: <c>CE2276_E3a_HalfTheLineRed_…</c> above.</summary>
        [Fact]
        public void CE3361_PlatoonDefend_ASquadThatIsNoLongerCombatEffective_Fails()
        {
            var p = new Platoon(squads: 4);
            var men = FourSquadsOf(p, 4);
            EngagedThreeLines(p);
            Down(p, men[0], 3); Down(p, men[1], 3);                           // each: 1 of 4 left — below the 2 a squad of 4 needs ⇒ Black
            p.Ticks(12);
            Assert.Equal((1, 1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact), p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));
        }

        // ── CE-2276 E-1 — PlatoonDefend: the platoon holds a position over its squads (Defend & Attack §8d) ─────────────────────

        /// <summary>The order: defend the origin, the engagement area north (330°…30°, out to 150 m), no squads named (DA-51 defaults).</summary>
        private static void Defend(Platoon p)
            => p.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":150}", BehaviorNames.PlatoonDefend);

        /// <summary>⭐ CE-4988 — a WIDE front (180°), still shared out among the line squads (a narrow one is given whole to each — DA-52).</summary>
        private static void DefendWide(Platoon p)
            => p.S.Order("{\"Position\":[0,0,0],\"Left\":270,\"Right\":90,\"MaxRange\":150}", BehaviorNames.PlatoonDefend);

        private static Fdp.Toolkit.Behavior.Components.RoeFire FireOf(Platoon p, Entity squad)
            => p.S.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.Roe>(squad)
                ? p.S.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.Roe>(squad).Fire : Fdp.Toolkit.Behavior.Components.RoeFire.FireUnset;

        private static Fdp.Toolkit.Behavior.Components.EngagementArea SectorOf(Platoon p, Entity squad)
            => p.S.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.EngagementArea>(squad)
                ? p.S.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(squad) : default;

        /// <summary>⭐ CE-2436 AU-1 — the last <c>SupportByFire</c> order to <paramref name="squad"/>.</summary>
        private static SupportByFireParamsJsonDto SupportOrderTo(Platoon p, Entity squad)
            => System.Text.Json.JsonSerializer.Deserialize<SupportByFireParamsJsonDto>(
                   p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == BehaviorNames.SupportByFire).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static SquadDefendParamsJsonDto DefendOrderTo(Platoon p, Entity squad)
            => System.Text.Json.JsonSerializer.Deserialize<SquadDefendParamsJsonDto>(
                   p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == BehaviorNames.SquadDefend).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        /// <summary>⭐⭐ <c>CE-2276</c> E-1 (DA-51, DA-52, DA-54) — three squads, none named: the first two hold the line at the position and
        /// each gets one half of a WIDE area (⭐ CE-4988 — 180°: 90° each, 10 % wider: 265.5°…4.5° and 355.5°…94.5°), the third is the reserve 40 m behind with no
        /// sector; the line holds fire, the reserve returns fire; each order is given once and kept. ✅ Red-proofs: no overlap ⇒ the slices
        /// meet edge to edge · every squad on the line ⇒ the reserve gets a sector · the order re-sent every tick ⇒ more than one order.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_OrdersEverySquad_SplitsTheAreaAmongTheLine_AndHoldsItsFire()
        {
            var p = new Platoon(squads: 3);
            // ⭐ CE-4988 — a WIDE front (180°): a narrow one is no longer split (CE4988_ANarrowSector_*)
            p.S.Order("{\"Position\":[0,0,0],\"Left\":270,\"Right\":90,\"MaxRange\":150}", BehaviorNames.PlatoonDefend);
            p.Ticks(6);
            Assert.Equal((1, 1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend), p.OrdersTo(p.Bravo, BehaviorNames.SquadDefend),
                                     p.OrdersTo(p.Charlie, BehaviorNames.SquadDefend)));
            var a = SectorOf(p, p.Alpha);
            var b = SectorOf(p, p.Bravo);
            Assert.Equal((1, 265.5f, 4.5f, 150f), (a.ArcSet, MathF.Round(a.LeftBearing, 2), MathF.Round(a.RightBearing, 2), a.MaxRange));
            Assert.Equal((1, 355.5f, 94.5f), (b.ArcSet, MathF.Round(b.LeftBearing, 2), MathF.Round(b.RightBearing, 2)));
            Assert.Equal(0, SectorOf(p, p.Charlie).ArcSet);
            var reserve = DefendOrderTo(p, p.Charlie).Position;
            Assert.True(Vector3.Distance(reserve, new Vector3(0f, -40f, 0f)) < 0.01f, $"the reserve's point {reserve}");
            Assert.Equal<Vector3>(Vector3.Zero, DefendOrderTo(p, p.Alpha).Position);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire,
                          Fdp.Toolkit.Behavior.Components.RoeFire.ReturnFire), (FireOf(p, p.Alpha), FireOf(p, p.Bravo), FireOf(p, p.Charlie)));
            p.Ticks(10);
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend));
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-1 (DA-53) — once the line is set, a SPOT OUTSIDE the area changes nothing; one INSIDE opens the line's
        /// fire (the reserve keeps returning fire only); 120 s with nothing inside and the line holds again. ✅ Red-proofs: the area ignored
        /// ⇒ the outside SPOT opens fire · the quiet guard never true ⇒ the line keeps firing at will.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_AnEnemyInsideTheArea_OpensTheLinesFire_OutsideItDoesNot_AndQuietClosesItAgain()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the platoon play reads RecentSenses (Input), which holds the report/spot edge one frame later
            p.ReportSpot(p.Alpha, new Vector3(0f, -100f, 0f), 2);   // south: behind the position
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the platoon play reads RecentSenses (Input), which holds the report/spot edge one frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, FireOf(p, p.Alpha));
            p.ReportSpot(p.Bravo, new Vector3(20f, 100f, 0f), 2);   // ~11°, 102 m: inside
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the platoon play reads RecentSenses (Input), which holds the report/spot edge one frame later
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill,
                          Fdp.Toolkit.Behavior.Components.RoeFire.ReturnFire), (FireOf(p, p.Alpha), FireOf(p, p.Bravo), FireOf(p, p.Charlie)));
            p.S.Pause(PlatoonDefendBehavior.QuietSeconds + 1f);
            p.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, FireOf(p, p.Alpha));
        }

        /// <summary>⭐ <c>CE-2276</c> E-1 (DA-53, Platoon §5 Occupy) — the line opens fire only once EVERY line squad is set: an enemy inside
        /// while one is still moving changes nothing; that squad's Set then opens it at once (the SPOT is still fresh). ✅ Red-proof: the
        /// Set guard always true ⇒ fire opens while Bravo is still moving.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_TheLineOpensFireOnlyOnceEveryLineSquadIsSet()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha);
            p.ReportSpot(p.Charlie, new Vector3(0f, 120f, 0f), 3);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the platoon play reads RecentSenses (Input), which holds the report/spot edge one frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, FireOf(p, p.Alpha));
            p.ReportSet(p.Bravo);
            p.Ticks(5);   // E-3 (CE-4509) ① — production frame order: the platoon play reads RecentSenses (Input), which holds the report/spot edge one frame later
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Alpha));
        }

        /// <summary>⭐ <c>CE-2276</c> DA-98 — an enemy inside the area while the line is still occupying holds the fire (above) — until a line
        /// squad is HURT: its SITREP Amber opens every line squad's fire although Bravo never reported Set (measured live first,
        /// <c>pc-defend-house</c>). ✅ Red-proofs: the guard dropped ⇒ the line holds to the last man · the area test dropped ⇒ a hurt squad
        /// with no enemy inside opens fire.</summary>
        [Fact]
        public void CE2276_DA98_AnEnemyInsideThatHurtsTheLineBeforeItIsSet_OpensItsFire()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha);
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Amber);
            p.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, FireOf(p, p.Alpha));   // hurt, but nobody inside
            p.ReportSpot(p.Charlie, new Vector3(0f, 120f, 0f), 3);
            p.Ticks(4);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill),
                         (FireOf(p, p.Alpha), FireOf(p, p.Bravo)));
        }

        /// <summary>⭐⭐ <c>CE-5068</c> C (user 2026-12-20) — the line holds its fire; Alpha reports a CONTACT "firing" (it is fired on, 300 m out,
        /// outside the area): Alpha alone goes to ReturnFire, Bravo keeps holding — and a later hold of the line (Ready re-entered) leaves Alpha
        /// returning fire. 🔴 Red-proof: the guard always false ⇒ Alpha holds while it is shot at.</summary>
        [Fact]
        public void CE5068_ALineSquadFiredOn_ReturnsFire_TheRestOfTheLineHolds()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.Ticks(3);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire, Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire), (FireOf(p, p.Alpha), FireOf(p, p.Bravo)));
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Contact, At = new Vector3(0f, 300f, 0f), Count = 1,
                Size = Fdp.Toolkit.Squad.Command.ElementSize.Individual, Activity = Fdp.Toolkit.Squad.Command.ElementActivity.Firing,
            });
            p.Ticks(4);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.ReturnFire, Fdp.Toolkit.Behavior.Components.RoeFire.HoldFire), (FireOf(p, p.Alpha), FireOf(p, p.Bravo)));
        }

        /// <summary>⭐ <c>CE-2276</c> E-1 (DA-54, Platoon §5 "below Regular") — a Militia platoon never holds its fire: every squad fires at
        /// will from the start, the reserve too. ✅ Red-proof: the tier ignored ⇒ the militia line holds fire.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_AMilitiaPlatoon_FiresAtWillFromTheStart()
        {
            var p = new Platoon(squads: 3);
            if (!p.S.Repo.IsComponentTypeRegistered<CombatProficiency>()) p.S.Repo.RegisterComponent<CombatProficiency>();
            p.S.Repo.AddComponent(p.S.Commander, new CombatProficiency { Authored = ProficiencyOf.Militia, Set = CombatProficiency.AuthoredSet });
            Defend(p);
            p.Ticks(6);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill),
                         (FireOf(p, p.Alpha), FireOf(p, p.Charlie)));
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-1 (DA-55) — a defending platoon WITH its SOP (<c>BasicPlatoonSop</c>): an enemy reported inside the
        /// area does not pause the defence for <c>PlatoonHold</c> (no squad is ordered off its post to hold) — the task stays on and opens
        /// the line's fire. ✅ Red-proof: the guard always true ⇒ the hold reaction pauses the defence and orders every squad Hold.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_WithItsSop_AReportedEnemy_DoesNotPauseTheDefence()
        {
            var p = new Platoon(squads: 3);
            p.S.StartSop("BasicPlatoonSop");
            Defend(p);
            p.Ticks(6);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.Ticks(3);
            p.ReportSpot(p.Bravo, new Vector3(20f, 100f, 0f), 3);
            p.Ticks(6);
            Assert.Equal(BehaviorNames.PlatoonDefend, p.S.TaskName);
            Assert.False(p.S.Repo.HasComponent<PausedTask>(p.S.Commander));
            Assert.Equal(0, p.OrdersTo(p.Alpha, "Order.Hold"));
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Alpha));
        }

        // ── CE-2276 E-2 — the control region (Defend & Attack §8d E-2, DA-59…DA-65) ─────────────────────────────────────────────

        private static void Sitrep(Platoon p, Entity from, Fdp.Toolkit.Squad.Command.StatusColour strength)
            => p.Report(from, new Fdp.Toolkit.Squad.Command.CommandReport { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Sitrep, Strength = strength });

        private static int DefendOrders(Platoon p, Entity squad) => p.OrdersTo(squad, BehaviorNames.SquadDefend);

        // ── CE-2277 DA-F — PlatoonAttack: the platoon attacks an AREA (Defend & Attack §8f, AT-1…AT-12) ───────────────────────

        private static void Attack(Platoon p, Vector3 at, float radius = 60f, PlatoonAttackPreset preset = PlatoonAttackPreset.AttackPosition)
            => p.S.Order("{\"Position\":[" + at.X.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + at.Y.ToString(System.Globalization.CultureInfo.InvariantCulture)
                         + ",0],\"SearchRadius\":" + radius.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"Preset\":\"" + preset + "\"}", BehaviorNames.PlatoonAttack);

        /// <summary>The attack's area survey, answered: <paramref name="buildings"/> (id, centre) each one 10 m square room at floor 0.</summary>
        private static void AnswerArea(Platoon p, params (int Id, Vector2 At)[] buildings)
        {
            var survey = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonAttackBehavior.AreaSite);
            Assert.False(survey.IsNull, "the platoon surveys the area");
            var answer = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            foreach (var (id, at) in buildings)
            {
                answer.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = id, CentreX = at.X, CentreY = at.Y });
                answer.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
                {
                    Building = id, FloorZ = 0f, Indoors = true,
                    Corners = new[] { at.X - 5f, at.Y - 5f, at.X + 5f, at.Y - 5f, at.X + 5f, at.Y + 5f, at.X - 5f, at.Y + 5f },
                });
            }
            var now = p.S.Repo.GetSingleton<GlobalTime>().TotalTime;
            p.S.Repo.SetComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)now, Version = 1 });
            p.S.Repo.SetManagedComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyAnswer { Payload = answer });
        }

        private static T OrderTo<T>(Platoon p, Entity squad, string behaviour)
            => System.Text.Json.JsonSerializer.Deserialize<T>(
                   p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == behaviour).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static Vector3 Start(Platoon p) => Fdp.Toolkit.Squad.Command.StaffComposerSystem.CentreOf(p.S.Repo, p.S.Commander);

        /// <summary>The support / assault / reserve points AT-4/AT-5 give for objective <paramref name="o"/> (ties to the left).</summary>
        private static (Vector3 Support, Vector3 Assault, Vector3 Reserve) PointsFor(Platoon p, Vector3 o, float side = 1f)
        {
            var start = Start(p);
            var dir = Vector2.Normalize(new Vector2(start.X - o.X, start.Y - o.Y));
            float a = side * PlatoonAttackBehavior.FlankDegrees * MathF.PI / 180f;
            var flank = new Vector2(dir.X * MathF.Cos(a) - dir.Y * MathF.Sin(a), dir.X * MathF.Sin(a) + dir.Y * MathF.Cos(a));
            return (o + new Vector3(dir * PlatoonAttackBehavior.SupportStandOffMetres, 0f), o + new Vector3(flank * PlatoonAttackBehavior.AssaultStandOffMetres, 0f),
                    o + new Vector3(flank * PlatoonAttackBehavior.ReserveStandOffMetres, 0f));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2277</c> (AT-2…AT-8) — one enemy in the open at the area's middle: the SUPPORT (Bravo) puts the base of fire up 120 m off
        /// (its sector on the objective, FireAtWill) while the assault waits; its Set ⇒ the ASSAULT (Alpha) bounds to the flank point 40 m off
        /// and the reserve (Charlie) behind it; Alpha's Set ⇒ the support only returns fire and Alpha assaults THROUGH (fire and movement);
        /// its Set ⇒ every squad consolidates round the objective; all Set ⇒ the run succeeds. ✅ Red-proofs: the assault ordered in the
        /// support phase ⇒ Alpha moves before the base of fire · the lift dropped ⇒ the support keeps FireAtWill · the support's Set
        /// guard dropped ⇒ the approach at once · the consolidation dropped ⇒ the run ends at the last assault.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-8323</c> — a base of fire ALREADY within <see cref="PlatoonAttackBehavior.SupportFromHereMetres"/> of the objective supports
        /// from WHERE IT STANDS (its own centre is the support point): it keeps the cover it holds instead of walking into the open to a point
        /// 120 m off. Farther off (the 200 m case of CE-2277) it still moves to the point. 📐 live village-street-mg-flank: the point lay across the
        /// street. 🔴 Red-proof: the distance rule dropped ⇒ the support point is the 120 m one ⇒ red.
        /// </summary>
        [Fact]
        public void CE8323_ABaseOfFireAlreadyInRange_SupportsFromWhereItStands()
        {
            var p = new Platoon(squads: 3);
            var stands = Fdp.Toolkit.Squad.Command.StaffComposerSystem.CentreOf(p.S.Repo, p.Bravo);
            var o = new Vector3(stands.X, stands.Y + PlatoonAttackBehavior.SupportStandOffMetres + 40f, 0f);   // 160 m off: inside the 170 m
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
            var at = SupportOrderTo(p, p.Bravo).Position;
            Assert.True(Vector2.Distance(new Vector2(at.Local.X, at.Local.Y), new Vector2(stands.X, stands.Y)) < 0.5f, $"support at {at}, the squad stands at {stands}");
        }

        [Fact]
        public void CE2277_AnOpenObjective_BaseOfFire_ThenApproach_ThenAssaultThrough_ThenConsolidate()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);   // no survey answer: the elements alone
            p.Ticks(4);
            var (support, assault, reserve) = PointsFor(p, o);
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));   // ⭐ CE-2436 AU-1 (A-1) — the base of fire FIRES on the posts
            Assert.True(Vector3.Distance(SupportOrderTo(p, p.Bravo).Position, support) < 0.5f, $"support at {SupportOrderTo(p, p.Bravo).Position}");
            Assert.True(Vector3.Distance(SupportOrderTo(p, p.Bravo).Post1, o) < 0.5f, $"the reported post {SupportOrderTo(p, p.Bravo).Post1}");
            Assert.Equal(1, SectorOf(p, p.Bravo).ArcSet);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Bravo));
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.BoundingOverwatch));        // waits for the base of fire

            p.ReportSet(p.Bravo);
            p.Ticks(4);
            // ⭐ CE-2436 AU-2 (A-7) — in contact (o is a REPORTED post) the assault closes by fire and movement, not by bounding
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.BoundingOverwatch));
            Assert.True(Vector3.Distance(OrderTo<FireAndMovementParamsJsonDto>(p, p.Alpha, BehaviorNames.FireAndMovement).Objective, assault) < 0.5f);
            Assert.True(Vector3.Distance(OrderTo<BoundingOverwatchParamsJsonDto>(p, p.Charlie, BehaviorNames.BoundingOverwatch).Objective, reserve) < 0.5f);

            int supportOrders = p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire);
            p.ReportSet(p.Alpha);
            p.Ticks(4);
            // ⭐⭐ CE-2436 AU-1 (A-3, replacing AT-6's lift) — the assault goes in and the base of fire SHIFTS to the depth, still firing at will
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Bravo));
            Assert.Equal(supportOrders + 1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
            var away = Vector2.Normalize(new Vector2(o.X - Start(p).X, o.Y - Start(p).Y));
            var depth = o + new Vector3(away * PlatoonAttackBehavior.ShiftDepthMetres, 0f);
            Assert.True(Vector3.Distance(SupportOrderTo(p, p.Bravo).Post1, depth) < 0.5f, $"shifted to {SupportOrderTo(p, p.Bravo).Post1}, depth {depth}");
            Assert.True(Vector3.Distance(OrderTo<FireAndMovementParamsJsonDto>(p, p.Alpha, BehaviorNames.FireAndMovement).Objective, o) < 0.5f);

            p.ReportSet(p.Alpha);
            p.Ticks(4);
            foreach (var squad in new[] { p.Alpha, p.Bravo, p.Charlie })
                Assert.True(Vector3.Distance(DefendOrderTo(p, squad).Position, o) < 0.5f, "consolidates on the objective");
            Assert.False(p.S.Finished(out _));
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo); p.ReportSet(p.Charlie);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 8 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2346</c> (R-2066 D) — the support squad still RUNNING its <c>SquadDefend</c> is not sent it again when the phase
        /// changes (its Set ⇒ Approach re-dirties every slot, and the order is the same): 📌 live on <c>pc-defend-house</c> the re-send
        /// restarted the squad from "move to the point" and the men walked back round the berm. A squad no longer running it (a reaction
        /// took it) still gets it. ✅ Red-proof: the <c>StillRunning</c> skip dropped ⇒ a second order.
        /// </summary>
        [Fact]
        public void CE2346_ThePhaseChange_DoesNotResendTheSupportItsUnchangedOrder_WhileItStillRunsIt()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
            p.S.Repo.AddComponent(p.Bravo, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.SupportByFire), Origin = BehaviorOrigin.Superior });
            RunsHisOrder(p.S, p.Bravo);   // ⭐ CE-4612 — as the ingress records his start

            p.ReportSet(p.Bravo);
            p.Ticks(4);
            Assert.True(p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement) > 0, "the approach began");   // AU-2 (A-7): in contact
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));

            ref var reacting = ref p.S.Repo.GetComponentRW<BehaviorState>(p.Bravo);
            reacting.ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.ReactToContact);
            reacting.Origin = BehaviorOrigin.Reaction;   // ⭐ CE-4612 — a reaction, as the ingress marks one (it was left Superior)
            p.ReportSet(p.Alpha);   // the assault phase re-dirties again
            p.Ticks(4);
            Assert.Equal(2, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4666</c> (Orders §15; 📐 live pc-defend-house: broken defenders cycled Break ⇄ CombatPosture every second) — an order a
        /// REACTION paused (same request id, in the member's paused task) is still his: the phase change does not re-send it, so the reaction
        /// runs its course and the order resumes after. 🔴 Red-proof: "not paused" back in <c>StillRunning</c> ⇒ a second order.
        /// </summary>
        [Fact]
        public void CE4666_AnOrderAReactionPaused_IsNotSentAgain_TheReactionRunsItsCourse()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
            p.S.Repo.AddComponent(p.Bravo, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.SupportByFire), Origin = BehaviorOrigin.Superior });
            RunsHisOrder(p.S, p.Bravo);

            var entry = SubordinateOrders.Of(p.S.Repo, p.S.Commander)!.Orders.Single(e => e.Member.Equals(p.Bravo));
            if (!p.S.Repo.TryGetTable(typeof(PausedTask), out _)) p.S.Repo.RegisterManagedComponent<PausedTask>();
            p.S.Repo.SetManagedComponent(p.Bravo, new PausedTask
            {
                BehaviorName = entry.Behavior, JsonParams = entry.Json, Origin = BehaviorOrigin.Superior,
                Hash = BehaviorHash.FromName(BehaviorNames.SupportByFire), RequestId = entry.RequestId,
            });
            ref var reacting = ref p.S.Repo.GetComponentRW<BehaviorState>(p.Bravo);
            reacting.ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.ReactToContact);
            reacting.Origin = BehaviorOrigin.Reaction;   // the reaction PAUSED his order (as the ingress records it)

            p.ReportSet(p.Bravo);   // the phase changes and re-dirties every slot
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2277</c> (AT-2, AT-7, R-2060's area rule) — the AREA holds an enemy inside building 7 and another in the open 50 m
        /// beyond it: two objectives, nearest first — building 7 is CLEARED (`ClearBuilding` on its centre), its BuildingClear takes the
        /// platoon to the open one, whose base of fire goes up again. ✅ Red-proofs: the building match dropped ⇒ the first is assaulted
        /// through · the nearest-first sort dropped ⇒ the open one first · the next-objective loop dropped ⇒ it consolidates after one.
        /// </summary>
        /// <summary>
        /// ⭐⭐ D-12 (CE-4666, user-approved 2026-11-19; Defend &amp; Attack §8f AT-14) — while the base of fire gets SET, the assault (Alpha) and the
        /// reserve (Charlie) WAIT IN COVER where they stand: each a <c>SquadDefend</c> at its own place (radius <see cref="PlatoonAttackBehavior.WaitRadius"/>),
        /// its sector from there on the objective (so the post plan's cover ask runs); the support's Set replaces it with the approach.
        /// ✅ Red-proof: the support phase back to "no order" ⇒ no SquadDefend to Alpha ⇒ red.
        /// </summary>
        [Fact]
        public void D12_WhileTheBaseOfFireSets_TheAssaultAndTheReserveWaitInCover_FacingTheObjective()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 140f, 0f);   // ⭐ CE-5051 — within the support line + margin of every squad: the near case (far out: the next rail)
            // ⭐ Alpha as a squad WITH a man: its entity's own transform stays where it was authored, its one man stands elsewhere
            var stale = new Vector3(500f, -400f, 0f);
            var manAt = new Vector3(30f, 40f, 0f);
            if (p.S.Repo.HasComponent<SimTransform>(p.Alpha)) p.S.Repo.GetComponentRW<SimTransform>(p.Alpha).Position = stale;
            else p.S.Repo.AddComponent(p.Alpha, new SimTransform { Position = stale, Rotation = Quaternion.Identity });
            var man = p.S.Repo.CreateEntity();
            p.S.Repo.AddComponent(man, new SimTransform { Position = manAt, Rotation = Quaternion.Identity });
            p.S.Repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            var roster = new UnitRoster { Count = 1 };
            roster.SubordinateEntities[0] = man;
            if (p.S.Repo.HasComponent<UnitRoster>(p.Alpha)) p.S.Repo.GetComponentRW<UnitRoster>(p.Alpha) = roster; else p.S.Repo.AddComponent(p.Alpha, roster);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            foreach (var waiting in new[] { p.Alpha, p.Charlie })
            {
                if (waiting == p.Alpha)
                    Assert.True(Vector3.Distance(OrderTo<Hrot.AI.Behaviors.Orders.DefendOrder>(p, waiting, BehaviorNames.SquadDefend).Position, manAt) < 0.5f,
                                "it waits where its MEN stand, never at the squad entity's authored transform");
                Assert.Equal(1, p.OrdersTo(waiting, BehaviorNames.SquadDefend));
                var d = OrderTo<Hrot.AI.Behaviors.Orders.DefendOrder>(p, waiting, BehaviorNames.SquadDefend);
                Assert.Equal(PlatoonAttackBehavior.WaitRadius, d.SearchRadius);
                var ea = SectorOf(p, waiting);
                Assert.Equal(1, ea.ArcSet);
                Assert.True(Vector3.Distance(ea.ArcOrigin, d.Position) < 0.01f, "the sector is drawn from where it waits");
                Vector3 at = d.Position;
                float bearing = MathF.Atan2(o.X - at.X, o.Y - at.Y) * 180f / MathF.PI;
                bearing = (bearing + 360f) % 360f;
                Assert.True(Hrot.AI.Behaviors.Brains.SectorSplit.Norm(bearing - ea.LeftBearing) <= 2f * PlatoonAttackBehavior.SupportArcHalfDegrees + 0.1f, "it faces the objective");
            }
            p.ReportSet(p.Charlie);   // the reserve's WAIT is posted (its SquadDefend's Set) …
            p.Ticks(2);
            int defends = p.OrdersTo(p.Charlie, BehaviorNames.SquadDefend);
            p.ReportSet(p.Bravo);     // … then the base of fire is up ⇒ the approach
            p.Ticks(4);
            Assert.True(p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement) > 0, "the approach replaces the wait");
            // ⭐ the wait's Set is not "the reserve's bound arrived": it BOUNDS to its point, it is not sent to walk there and defend it
            Assert.Equal(defends, p.OrdersTo(p.Charlie, BehaviorNames.SquadDefend));
            Assert.Equal(BehaviorNames.BoundingOverwatch, p.S.Orders.Last(x => x.Entity.Equals(p.Charlie)).IntentId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5051</c> (D-12 extended, user `2026-11-26`; ATP 3-21.8: the platoon moves to its attack position, then splits) — squads that start
        /// BEYOND the support line (+ <see cref="PlatoonAttackBehavior.AttackPositionMarginMetres"/>) do not wait at the start line: each waits in cover at
        /// its ATTACK POSITION — on its own axis, at the support line's distance from the objective — its sector drawn from there. 📐 stechovice-battle:
        /// the assault and the reserve waited 83 s at the start line 550 m out. 🔴 Red-proof: Forward never set ⇒ they wait where they stand.
        /// </summary>
        [Fact]
        public void CE5051_D12_FarOut_TheWaitingSquadsMoveUpToTheirAttackPositions()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 450f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            var at = new Dictionary<Entity, Vector3>();
            foreach (var waiting in new[] { p.Alpha, p.Charlie })
            {
                // ① far out: a squad MOVE to the attack position (never a SquadDefend on a far point: its post plan searches round where the men stand)
                Assert.Equal(0, p.OrdersTo(waiting, BehaviorNames.SquadDefend));
                Assert.True(p.OrdersTo(waiting, BehaviorNames.InfantrySquadMove) > 0, "it moves to its attack position first");
                var m = OrderTo<Hrot.AI.Behaviors.Orders.MoveOrder>(p, waiting, BehaviorNames.InfantrySquadMove);
                Vector3 to = m.Location;
                float fromObjective = Vector2.Distance(new Vector2(to.X, to.Y), new Vector2(o.X, o.Y));
                Assert.True(MathF.Abs(fromObjective - PlatoonAttackBehavior.SupportStandOffMetres) < 1f,
                            $"its attack position is on the support line ({fromObjective:0.0} m from the objective)");
                at[waiting] = to;
            }
            // ② arrived: it waits there in cover, its sector drawn from there
            foreach (var w in new[] { p.Alpha, p.Charlie }) p.S.Teleport(w, at[w]);
            p.Ticks(4);
            foreach (var waiting in new[] { p.Alpha, p.Charlie })
            {
                var d = OrderTo<Hrot.AI.Behaviors.Orders.DefendOrder>(p, waiting, BehaviorNames.SquadDefend);
                Vector3 dp = d.Position;
                Assert.True(Vector3.Distance(dp, at[waiting]) < 0.5f, "it waits at its attack position");
                var ea = SectorOf(p, waiting);
                Assert.True(Vector3.Distance(ea.ArcOrigin, dp) < 0.01f, "the sector is drawn from the attack position");
            }
        }

        /// <summary>⭐ <c>CE-5051</c> — a waiting squad with NO WAY to its attack position (its move FAILED: the march's no-way-there end) waits where it
        /// stands, as D-12 before the extension. 📐 stechovice-battle: the point lay on ground no path reaches. 🔴 Red-proof: the TaskFailed arm off ⇒
        /// no SquadDefend.</summary>
        [Fact]
        public void CE5051_D12_FarOut_ASquadWithNoWayToItsAttackPosition_WaitsWhereItStands()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 450f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            Assert.True(p.OrdersTo(p.Alpha, BehaviorNames.InfantrySquadMove) > 0, "it moves to its attack position first");
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend));
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.TaskFailed,
            });
            p.Ticks(4);
            Assert.True(p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend) > 0, "no way there: it waits");
            var d = OrderTo<Hrot.AI.Behaviors.Orders.DefendOrder>(p, p.Alpha, BehaviorNames.SquadDefend);
            Vector3 dp = d.Position;
            float fromObjective = Vector2.Distance(new Vector2(dp.X, dp.Y), new Vector2(o.X, o.Y));
            Assert.True(fromObjective > PlatoonAttackBehavior.SupportStandOffMetres + 50f, $"where it stands, not at the attack position ({fromObjective:0} m out)");
        }

        [Fact]
        public void CE2277_AnAreaWithABuildingAndAnOpenPost_ClearsTheBuildingFirst_ThenAttacksTheOpenPost()
        {
            var p = new Platoon(squads: 3);
            var house = new Vector3(0f, 150f, 0f);
            var post = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, post, 2);
            p.ReportSpot(p.Alpha, house + new Vector3(2f, 1f, 0f), 2);
            p.Ticks(2);
            Attack(p, new Vector3(0f, 175f, 0f), radius: 80f);
            p.Ticks(3);
            AnswerArea(p, (7, new Vector2(house.X, house.Y)));
            p.Ticks(4);
            // ⭐ CE-8323 — the house is 150 m off, inside SupportFromHereMetres: the base of fire supports from where it stands
            var bravoStands = Fdp.Toolkit.Squad.Command.StaffComposerSystem.CentreOf(p.S.Repo, p.Bravo);
            var firstAt = SupportOrderTo(p, p.Bravo).Position;
            Assert.True(Vector2.Distance(new Vector2(firstAt.Local.X, firstAt.Local.Y), new Vector2(bravoStands.X, bravoStands.Y)) < 0.5f, "the base of fire on the house first, from where it stands");
            p.ReportSet(p.Bravo); p.Ticks(4);
            p.ReportSet(p.Alpha); p.Ticks(4);
            Assert.Equal<Vector3>(new Vector3(house.X, house.Y, 0f), OrderTo<ClearBuildingParamsJsonDto>(p, p.Alpha, BehaviorNames.ClearBuilding).Building);
            // ⭐ CE-2436 AU-1 (DA-11) — the base of fire keeps firing (shifted) while the assault clears; the LIFT comes only with its FOOTHOLD
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Bravo));
            int defends = p.OrdersTo(p.Bravo, BehaviorNames.SquadDefend);
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.Foothold,
            });
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.ReturnFire, FireOf(p, p.Bravo));
            Assert.Equal(defends + 1, p.OrdersTo(p.Bravo, BehaviorNames.SquadDefend));
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear,
            });
            p.Ticks(4);
            var second = PointsFor(p, post);
            Assert.True(Vector3.Distance(SupportOrderTo(p, p.Bravo).Position, second.Support) < 0.5f, "then the base of fire on the open post");
            int bounds = p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement);   // ⭐ AU-2 (A-7) — in contact the approach is fire and movement
            p.Ticks(4);
            Assert.Equal(bounds, p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement));   // the house's Set is not this base of fire's
            p.ReportSet(p.Bravo); p.Ticks(4);
            Assert.Equal(bounds + 1, p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement));
        }

        /// <summary>⭐ <c>CE-2277</c> (AT-9) — the assault reports BLACK during the approach: the reserve (Charlie) takes over as the assault
        /// and bounds to the assault point; the spent squad gets no assault order. ✅ Red-proof: the relief dropped ⇒ nobody new bounds.</summary>
        [Fact]
        public void CE2277_ABlackAssault_IsRelievedByTheReserve()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(4);
            int charlie = p.OrdersTo(p.Charlie, BehaviorNames.FireAndMovement);   // ⭐ CE-2436 AU-2 (A-7) — the new assault closes by fire and movement
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.Ticks(6);
            Assert.Equal(charlie + 1, p.OrdersTo(p.Charlie, BehaviorNames.FireAndMovement));
            Assert.True(Vector3.Distance(OrderTo<FireAndMovementParamsJsonDto>(p, p.Charlie, BehaviorNames.FireAndMovement).Objective, PointsFor(p, o).Assault) < 0.5f);
        }

        /// <summary>⭐ <c>CE-2277</c> (AT-10) — two squads, the assault BLACK and — ⭐ <c>CE-2436</c> R-2112 — the base of fire Black too: nobody to
        /// relieve it, so the platoon BREAKS OFF — both squads `BreakContact` back to the start, and once both are back the run FAILS.
        /// ✅ Red-proof: the abort dropped ⇒ no break contact.</summary>
        [Fact]
        public void CE2277_ABlackAssaultWithNoReserve_BreaksTheAttackOff_AndTheRunFails()
        {
            var p = new Platoon(squads: 2);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(4);
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.Ticks(6);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
            Assert.True(Vector3.Distance(OrderTo<BreakContactParamsJsonDto>(p, p.Alpha, BehaviorNames.BreakContact).To, Start(p)) < 0.5f);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 8 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Failure, result);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2436</c> AU-6 (R-2112) — two squads, the assault BLACK, no reserve, but the BASE OF FIRE fit: it takes the assault over (fire
        /// and movement onto the assault point) and the spent assault holds as the reserve — the platoon does NOT break off. 📌 Live: cc-battalion
        /// run #5 aborted beside an intact base of fire. ✅ Red-proof: the base of fire not considered (FreeRelief = FreeReserve) ⇒ break contact ⇒ red.
        /// </summary>
        [Fact]
        public void CE2436_ABlackAssaultWithNoReserve_TheBaseOfFireTakesItOver()
        {
            var p = new Platoon(squads: 2);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(4);
            int bravo = p.OrdersTo(p.Bravo, BehaviorNames.FireAndMovement) + p.OrdersTo(p.Bravo, BehaviorNames.BoundingOverwatch);
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.Ticks(6);
            Assert.Equal((0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
            Assert.True(p.OrdersTo(p.Bravo, BehaviorNames.FireAndMovement) + p.OrdersTo(p.Bravo, BehaviorNames.BoundingOverwatch) > bravo,
                        "the base of fire is ordered forward as the assault");
        }

        /// <summary>⭐ <c>CE-2436</c> AU-6 (the handoff's gate: 0 B per steady frame, R-2084) — a platoon attack in its STEADY approach (orders
        /// standing, the relief / abort / re-order guards read every frame — R-2112, R-2114) allocates nothing per frame beyond the harness's own.</summary>
        [Fact]
        public void CE2436_ThePlatoonAttack_InItsSteadyApproach_AllocatesNothingPerFrame()
        {
            var p = new Platoon(squads: 3);
            MakeSquad(p.S, 0, 4, 100f);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo);
            p.Ticks(20);   // warm: every order given, every buffer grown
            long before = GC.GetAllocatedBytesForCurrentThread();
            p.Ticks(10);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            // the harness itself allocates per tick (📐 measured: 256 B a frame with no attack at all) ⇒ the attack must add NOTHING to it.
            //   📌 it added 96 B a frame: CommandOrders.Stands / Busy / Gave / StillRunning foreach'd the IReadOnlyList (a boxed enumerator per
            //   call, every slot, every frame). 🔴 Red-proof: FindOrder back to a foreach ⇒ attack > idle.
            var idle = new Platoon(squads: 3);
            idle.Ticks(30);
            long b0 = GC.GetAllocatedBytesForCurrentThread();
            idle.Ticks(10);
            long idleBytes = GC.GetAllocatedBytesForCurrentThread() - b0;
            Assert.Equal(idleBytes, bytes);
        }

        /// <summary>⭐⭐ <c>CE-2436</c> AU-6 (R-2114) — the assault's APPROACH FAILS (its fire and movement lost a half: TaskFailed) while the squad
        /// still stands: it is ordered forward again — all four standing, and two (the least that stands, <c>ApproachMinMen</c>). Fewer and it is
        /// LOST: R-2112's relief takes it (<c>CE2436_ABlackAssaultWithNoReserve…</c>). 📌 Live cc-battalion run #9: each assault squad stopped
        /// short with no task. 🔴 Red-proof: the re-order guard off ⇒ no second order.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void CE2436_AFailedApproach_WhileTheSquadStands_IsOrderedAgain(int broken)
        {
            var p = new Platoon(squads: 2);
            var alpha = MakeSquad(p.S, 0, 4, 100f);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(4);
            int before = p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement) + p.OrdersTo(p.Alpha, BehaviorNames.BoundingOverwatch);
            Assert.True(before > 0, "the assault was ordered forward");
            Break(p, alpha, broken);
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.TaskFailed,
            });
            p.Ticks(4);
            int after = p.OrdersTo(p.Alpha, BehaviorNames.FireAndMovement) + p.OrdersTo(p.Alpha, BehaviorNames.BoundingOverwatch);
            Assert.True(after > before, "the failed assault is ordered forward again");
        }

        /// <summary>⭐⭐ <c>CE-4669</c> — the RESERVE that has reached its point (its bound reports Set) is ordered to DEFEND there, once; before it
        /// arrives it only bounds. 📌 Live pc-defend-house: Blue Squad 3's BoundingOverwatch ended Success at 160 s and the squad sat with no task
        /// (`doing = nothing`) to the end. 🔴 Red-proof: the arrival guard off ⇒ no SquadDefend to the reserve.</summary>
        [Fact]
        public void CE4669_AReserveAtItsPoint_DefendsThere_NotIdleOnAFinishedBound()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 140f, 0f);   // ⭐ CE-5051 — the near case: within the support line + margin, so the wait is where it stands (D-12)
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(4);   // the base of fire is up ⇒ the approach
            Assert.True(p.OrdersTo(p.Charlie, BehaviorNames.BoundingOverwatch) > 0, "the reserve bounds behind the assault");
            // ⭐ D-12 — it waited in cover (one SquadDefend where it stood) before the base of fire was up; bounding now, no new defend
            int waited = p.OrdersTo(p.Charlie, BehaviorNames.SquadDefend);
            Assert.Equal(1, waited);
            Assert.Equal(BehaviorNames.BoundingOverwatch, p.S.Orders.Last(o2 => o2.Entity.Equals(p.Charlie)).IntentId);
            p.ReportSet(p.Charlie); p.Ticks(4);   // its bound arrived
            Assert.Equal(waited + 1, p.OrdersTo(p.Charlie, BehaviorNames.SquadDefend));
        }

        /// <summary>⭐⭐ <c>CE-7015</c> (AQ101 §R E — the rout; AT-9 / AT-10) — the assault squad's men BREAK (3 of 4: fewer than the 2 a squad of 4 needs
        /// still stand) while its SITREP is never Black: with no reserve the platoon breaks the attack off, as for a Black assault. Unbroken, it does
        /// not. 🔴 Red-proof: <c>AssaultBlack</c> back on the colour alone ⇒ no break contact.</summary>
        [Fact]
        public void CE7015_ABrokenAssaultWithNoReserve_BreaksTheAttackOff()
        {
            var p = new Platoon(squads: 2);
            var alpha = MakeSquad(p.S, 0, 4, 100f);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            p.ReportSet(p.Bravo); p.Ticks(6);
            Assert.Equal((0, 0), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));   // all standing: attack on
            Break(p, alpha, 3);
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Black);   // ⭐ CE-2436 R-2112 — no base of fire fit to take over either
            p.Ticks(6);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
        }

        /// <summary>⭐⭐ <c>CE-2277</c> AT-13 (as DA-55) — an attacking platoon WITH its SOP (<c>BasicPlatoonSop</c>): an enemy reported in
        /// the area does not pause the attack for <c>PlatoonHold</c> — the task stays on and its base of fire stays up. Measured live first
        /// (<c>pc-defend-house</c>: the attack became PlatoonHold at the first SPOT). ✅ Red-proof: the guard always true ⇒ the hold reaction
        /// pauses the attack and orders every squad Hold.</summary>
        [Fact]
        public void CE2277_WithItsSop_AReportedEnemy_DoesNotPauseTheAttack()
        {
            var p = new Platoon(squads: 3);
            p.S.StartSop("BasicPlatoonSop");
            var o = new Vector3(0f, 200f, 0f);
            Attack(p, o);
            p.Ticks(3);
            p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5);
            p.Ticks(4);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(6);
            Assert.Equal(BehaviorNames.PlatoonAttack, p.S.TaskName);
            Assert.False(p.S.Repo.HasComponent<PausedTask>(p.S.Commander));
            Assert.Equal(0, p.OrdersTo(p.Alpha, "Order.Hold"));
            Assert.Equal(1, p.OrdersTo(p.Bravo, BehaviorNames.SupportByFire));   // ⭐ CE-2436 AU-1
        }

        /// <summary>⭐ <c>CE-2277</c> (AT-11, RQ-6) — a Casevac during the attack is answered by the free reserve (`SquadRecover`), as in the
        /// defence (one helper, `CasevacAnswers`). ✅ Red-proof: the answer state dropped ⇒ nobody fetches him.</summary>
        [Fact]
        public void CE2277_ACasevacDuringTheAttack_IsAnsweredByTheReserve()
        {
            var p = new Platoon(squads: 3);
            var o = new Vector3(0f, 200f, 0f);
            p.ReportSpot(p.Bravo, o, 3);
            p.Ticks(2);
            Attack(p, o);
            p.Ticks(3); p.S.Pause(PlatoonAttackBehavior.SurveyTimeoutSeconds + 0.5); p.Ticks(4);
            AskCasevac(p, p.Alpha, p.S.Repo.CreateEntity());
            p.Ticks(6);
            Assert.Equal(1, RecoverOrders(p, p.Charlie));
            Assert.Equal(0, Requests(p));
        }

        // ── CE-2312 — the headquarters: FireSupport and Reinforce answered with support assets (Command Chain §8d HQ-6…HQ-8) ──

        private const long HqHeliType = 9781, HqPlaneType = 9782;

        /// <summary>An HQ (the fixture's commander) over: slot 0 a platoon that asks (a unit), 1 an attack helicopter, 2 an artillery battery
        /// (a unit), 3 a squad held back (a unit), 4 a strike plane; the HQ runs <c>SupportCommand</c>.</summary>
        private static Platoon Headquarters(Action<Platoon>? beforeOrder = null, List<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>? assigned = null)
        {
            var p = new Platoon(squads: 5);
            var repo = p.S.Repo;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            foreach (var (type, name) in new[] { (HqHeliType, "test attack helicopter"), (HqPlaneType, "test strike plane") })
            {
                var t = new Fdp.Interfaces.TkbTemplate(name, type);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, Range = 4000f, InitialAmmunition = 19, DamagePerHit = 400 } } });
                db.Register(t);
            }
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            void Unit(Entity e, long type = 0)
            {
                repo.AddComponent(e, new UnitEntity());
                var roster = new UnitRoster();
                UnitRoster.Add(ref roster, repo.CreateEntity());
                repo.AddComponent(e, roster);
                if (type != 0) repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            }
            void Aircraft(Entity e, long type, Fdp.Toolkit.Tkb.Domain.LocomotionClass loco)
            {
                repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
                repo.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = loco });
            }
            Unit(p.S.Members[0]);
            Aircraft(p.S.Members[1], HqHeliType, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            Unit(p.S.Members[2], Hrot.Map.Common.TkbEntityTypes.Unit_ArtilleryBattery);
            Unit(p.S.Members[3]);
            Aircraft(p.S.Members[4], HqPlaneType, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing);
            beforeOrder?.Invoke(p);
            p.S.Order("{}", BehaviorNames.SupportCommand);
            for (int i = 0; i < 4; i++)   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            {
                p.Tick();
                if (assigned != null) assigned.AddRange(repo.Bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
            }
            return p;
        }

        /// <summary>⭐⭐ <c>CE-2314</c> (as AT-13 / DA-55) — a headquarters WITH the platoon SOP: a subordinate's SPOT does not pause
        /// <c>SupportCommand</c> for <c>PlatoonHold</c> — its aircraft are not ordered to hold (measured live first, the flagship
        /// <c>uc-urban-battle</c>). ✅ Red-proof: the guard always true ⇒ the hold reaction pauses the HQ and orders every asset Hold.</summary>
        [Fact]
        public void CE2314_AHeadquartersWithItsSop_AReportedEnemy_DoesNotPauseIt()
        {
            var p = Headquarters();
            p.S.StartSop("BasicPlatoonSop");
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            p.ReportSpot(p.S.Members[0], new Vector3(0f, 300f, 0f), 6);
            p.Ticks(6);
            Assert.Equal(BehaviorNames.SupportCommand, p.S.TaskName);
            Assert.False(p.S.Repo.HasComponent<PausedTask>(p.S.Commander));
            Assert.Equal(0, p.OrdersTo(p.S.Members[1], "Order.Hold"));
        }

        private static void Ask(Platoon p, Fdp.Toolkit.Squad.Command.RequestKind kind, Vector3 at)
            => p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)kind, At = at, Count = 1,
            });

        /// <summary>A civilian's call: this many lie hurt at the blast.</summary>
        private static void AskHurt(Platoon p, byte hurt)
            => p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)Fdp.Toolkit.Squad.Command.RequestKind.Casevac, At = Blast, Count = 1, Wia = hurt,
            });

        /// <summary>The asset runs the HQ's order now (its brain took it): busy.</summary>
        private static void Running(Platoon p, Entity asset, string behaviour)
        {
            var bs = new BehaviorState { Origin = BehaviorOrigin.Superior, ActiveBehaviorHash = BehaviorHash.FromName(behaviour) };
            if (p.S.Repo.HasComponent<BehaviorState>(asset)) p.S.Repo.SetComponent(asset, bs);
            else p.S.Repo.AddComponent(asset, bs);
        }

        private static string StrikeIntent => Hrot.Map.Definitions.Behavior.Orders.OrderAttribute.IntentFor("Strike");

        private static Vector3 StrikePointOf(Platoon p, Entity asset)
        {
            var order = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.StrikeOrder>(
                p.S.Orders.Last(o => o.Entity.Equals(asset) && o.IntentId == StrikeIntent).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var at = (System.Numerics.Vector3)order.Location;
            return new Vector3(at.X, at.Y, 0f);
        }

        /// <summary>⭐⭐ <c>CE-2312</c> (HQ-6, HQ-7) — a FireSupport request at a mortar: the free attack helicopter is sent to SEARCH the point
        /// and the request is answered; a second one while the helicopter is busy goes to the BATTERY (fire for effect on the point); a third
        /// with them and the strike plane busy (CE-13143) waits in the picture. ✅ Red-proofs: the busy test dropped ⇒ the helicopter twice · the battery fall-back dropped ⇒
        /// the second waits · the answer dropped ⇒ the request stays.</summary>
        [Fact]
        public void CE2312_FireSupport_GoesToTheFreeHelicopter_ThenTheBattery_ThenWaits()
        {
            var p = Headquarters();
            Entity heli = p.S.Members[1], battery = p.S.Members[2];
            var mortar = new Vector3(0f, 1200f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, mortar);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(heli, BehaviorNames.AirArmedSearch));
            var search = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.AirArmedSearchOrder>(
                p.S.Orders.Last(o => o.Entity.Equals(heli)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var at = (System.Numerics.Vector3)search.Location;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(mortar.X, mortar.Y)) < 1f, $"searches {at}");
            Assert.Equal(0, Requests(PictureOf(p, p.S.Commander)).Length);
            Running(p, heli, BehaviorNames.AirArmedSearch);

            p.S.Pause(3.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, mortar + new Vector3(300f, 0f, 0f));
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(heli, BehaviorNames.AirArmedSearch));            // busy: not twice
            Assert.Equal(1, p.OrdersTo(battery, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, battery), mortar + new Vector3(300f, 0f, 0f)) < 1f);
            Running(p, battery, BehaviorNames.ArtilleryUnitStrike);
            Running(p, p.S.Members[4], BehaviorNames.AirPlatformStrike);                // ⭐ CE-13143 — the strike plane answers too now: busy as well

            p.S.Pause(3.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, mortar);
            p.Ticks(4);
            Assert.Single(Requests(PictureOf(p, p.S.Commander)));                       // nothing free: it waits
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13023</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §7, §14.10a; DW-26) — the KILL CHAIN: the helicopter busy, a FireSupport
        /// is ACCEPTED by the drone team (a unit whose roster holds a drone — before the battery) and struck only after the kill chain's delay (D-5,
        /// default 45 s): nothing before it, then the team's <c>DroneTeam</c> play on the point AS REPORTED; the battery is never ordered. A second request
        /// while one drone strike is pending goes to the battery. 🔴 Red-proofs: the drone-team class dropped ⇒ the battery takes the first; the delay
        /// dropped ⇒ the team is ordered at once.
        /// </summary>
        [Fact]
        public void CE13023_FireSupport_ADroneTeamStrikes_AfterTheKillChainsDelay_BeforeTheBattery()
        {
            var p = Headquarters();
            Entity heli = p.S.Members[1], battery = p.S.Members[2], team = p.S.Members[3];
            var repo = p.S.Repo;
            var drone = repo.CreateEntity();   // the team's drone: an aircraft member
            repo.AddComponent(drone, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var roster = repo.GetComponentRO<UnitRoster>(team);
            UnitRoster.Add(ref roster, drone);
            repo.SetComponent(team, roster);
            Assert.Equal(SupportAsset.DroneHq, SupportCommandBehavior.KindOf(repo, team));
            // ⭐ CE-13294 — a hospital's station carries the launch offsets (Gen.DroneHq) for its ambulances: never a drone HQ; a drone post still is
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            const long stationType = 990_660, postType = 990_600;
            var st = new Fdp.Interfaces.TkbTemplate("test hospital station", stationType);
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto()); st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Service = Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance });
            db.Register(st);
            var pt = new Fdp.Interfaces.TkbTemplate("test drone post", postType);
            pt.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto());
            db.Register(pt);
            var station = repo.CreateEntity();
            repo.AddComponent(station, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)stationType });
            var dronePost = repo.CreateEntity();
            repo.AddComponent(dronePost, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)postType });
            Assert.Equal(SupportAsset.EmergencyStation, SupportCommandBehavior.KindOf(repo, station));   // ⭐ CE-13315 — a station post is its own kind
            Assert.Equal(SupportAsset.DroneHq, SupportCommandBehavior.KindOf(repo, dronePost));
            Running(p, heli, BehaviorNames.AirArmedSearch);   // the helicopter is out

            var post = new Vector3(400f, 1500f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, post);
            p.Ticks(4);
            Assert.Equal(0, Requests(PictureOf(p, p.S.Commander)).Length);       // accepted
            Assert.Equal(0, p.OrdersTo(team, BehaviorNames.DroneTeam));          // …but not yet struck
            Assert.Equal(0, p.OrdersTo(battery, StrikeIntent));

            p.S.Pause(3.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, post + new Vector3(500f, 0f, 0f));
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(battery, StrikeIntent));                  // one drone strike pending: the next goes to the guns
            Running(p, battery, BehaviorNames.ArtilleryUnitStrike);

            p.S.Pause(SupportCommandBehavior.DefaultDroneStrikeDelaySeconds - 10.0);
            p.Ticks(4);
            Assert.Equal(0, p.OrdersTo(team, BehaviorNames.DroneTeam));          // the kill chain still running

            p.S.Pause(10.0);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(team, BehaviorNames.DroneTeam));
            var order = System.Text.Json.JsonSerializer.Deserialize<DroneTeamParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(team)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(Vector3.Distance(order.Strike, post) < 1f, $"strikes {order.Strike}");
            Assert.Equal(1, p.OrdersTo(battery, StrikeIntent));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13120</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-7) — a GUNBOAT is a support asset: a boat whose gun stands on one of its STATIONS (a Swift's
        /// crewed guns, not a mount of its own). The helicopter busy, a FireSupport goes to the free gunboat — <c>BoatSupportByFire</c> on the point as reported — before the battery.
        /// 🔴 Red-proofs: the station test dropped ⇒ the boat is no asset ⇒ the battery takes it; the gunboat placed after the battery ⇒ the battery takes it.
        /// </summary>
        [Fact]
        public void CE13120_FireSupport_AFreeGunboat_SupportsByFireFromTheWater_BeforeTheBattery()
        {
            var p = Headquarters();
            Entity heli = p.S.Members[1], battery = p.S.Members[2], boat = p.S.Members[3];
            var repo = p.S.Repo;
            repo.RemoveComponent<UnitEntity>(boat);
            repo.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            if (!repo.IsComponentTypeRegistered<CarrierStations>()) repo.RegisterComponent<CarrierStations>();
            var gun = repo.CreateEntity();
            var held = new PassengerBuffer();
            held.Passengers[0] = gun;
            repo.AddComponent(boat, held);
            repo.AddComponent(boat, new CarrierStations { StationMask = 1 });
            Assert.Equal(SupportAsset.Gunboat, SupportCommandBehavior.KindOf(repo, boat));
            Running(p, heli, BehaviorNames.AirArmedSearch);   // the helicopter is out

            var post = new Vector3(400f, 1500f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, post);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(boat, BehaviorNames.BoatSupportByFire));           // ★ the gunboat
            Assert.Equal(0, p.OrdersTo(battery, StrikeIntent));                          // ★ before the guns
            var order = System.Text.Json.JsonSerializer.Deserialize<BoatSupportByFireParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(boat)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(Vector3.Distance(order.Target, post) < 1f, $"supports {order.Target}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2615</c> (📄 docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md §6.2 F-4, §6.7) — the FIRE CALLOUT: a ground vehicle whose first mount throws water is a
        /// <c>FireService</c> asset, and a FireService request sends the free one <c>Firefight</c> at the request's point — answered once. A man with a hose (on foot) is no fire
        /// engine. 🔴 Red-proof: the water-mount test dropped from <c>IsFireEngine</c> ⇒ the vehicle is no asset ⇒ no order.
        /// </summary>
        [Fact]
        public void CE2615_AFireServiceRequest_SendsTheFreeFireEngine_Firefight()
        {
            var p = Headquarters();
            var repo = p.S.Repo;
            Entity engine = p.S.Members[3];
            const long engineType = 990_170, hoseManType = 990_117;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            foreach (var (type, name) in new[] { (engineType, "test fire engine"), (hoseManType, "test firefighter") })
            {
                var t = new Fdp.Interfaces.TkbTemplate(name, type);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.WaterCannon, Range = 40f, InitialAmmunition = 6000 } } });
                db.Register(t);
            }
            repo.RemoveComponent<UnitEntity>(engine);
            repo.AddComponent(engine, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)engineType });
            repo.AddComponent(engine, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            Assert.Equal(SupportAsset.FireService, SupportCommandBehavior.KindOf(repo, engine));
            var man = repo.CreateEntity();
            repo.AddComponent(man, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)hoseManType });
            repo.AddComponent(man, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian });
            Assert.False(SupportCommandBehavior.IsFireEngine(repo, man), "a man with a hose is no fire engine");

            var house = new Vector3(300f, 900f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireService, house);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(engine, BehaviorNames.Firefight));   // ★ sent, once
            var order = System.Text.Json.JsonSerializer.Deserialize<FirefightParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(engine)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(Vector3.Distance(order.Target, house) < 1f, $"to the house: {(Vector3)order.Target}");
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(engine, BehaviorNames.Firefight));   // ★ answered: not sent again
        }

        // ── ⭐ CE-13315 (Urban Incident §21.4) — the dispatch HQ answers a call from its stations ──────────────────────────────

        private const long CallAmbulance = 990_176, CallPoliceCar = 990_166, CallHospital = 990_660, CallPoliceStation = 990_662;
        private const long CallFireEngine = 990_170, CallFireStation = 990_661;   // ⭐ CE-13356
        private const long CallArmed = 990_179;   // ⭐ CE-13391
        private const long CallMarksman = 990_430;   // ⭐ CE-13465
        private const long CallPoliceHeli = 990_428, CallNewsHeli = 990_429, CallNewsStation = 990_663;   // ⭐ CE-13357

        /// <summary>The emergency types in the HQ world's TKB: two vehicles and two stations.</summary>
        private static void EmergencyTypes(Platoon p)
        {
            var repo = p.S.Repo;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            foreach (var (type, service, vehicle) in new[]
                     {
                         (CallAmbulance, Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, true), (CallPoliceCar, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, true),
                         (CallHospital, Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, false), (CallPoliceStation, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, false),
                         (CallFireEngine, Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire, true), (CallFireStation, Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire, false),
                         (CallPoliceHeli, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, true), (CallNewsHeli, Fdp.Toolkit.Tkb.Domain.EmergencyService.News, true),
                         (CallNewsStation, Fdp.Toolkit.Tkb.Domain.EmergencyService.News, false), (CallArmed, Fdp.Toolkit.Tkb.Domain.EmergencyService.ArmedResponse, true),
                         (CallMarksman, Fdp.Toolkit.Tkb.Domain.EmergencyService.Marksman, true),
                     })
            {
                var t = new Fdp.Interfaces.TkbTemplate($"test emergency {type}", type);
                if (type is CallPoliceHeli or CallNewsHeli or CallMarksman) t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
                if (vehicle) t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.EmergencyServiceDto { Service = service });
                else t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Service = service });
                db.Register(t);
            }
        }

        private static Entity Fifth(Platoon p) { var r = p.S.Repo.GetComponent<UnitRoster>(p.S.Commander); return r.SubordinateEntities[5]; }

        /// <summary>A roster member of the HQ (after its five).</summary>
        private static void Join(Platoon p, Entity e)
        {
            var roster = p.S.Repo.GetComponent<UnitRoster>(p.S.Commander);
            UnitRoster.Add(ref roster, e);
            p.S.Repo.SetComponent(p.S.Commander, roster);
        }

        /// <summary>A group (a unit) whose first member is a vehicle of <paramref name="type"/>, in the HQ's roster; returns the vehicle.</summary>
        private static Entity EmergencyGroup(Platoon p, long type)
        {
            var repo = p.S.Repo;
            var vehicle = repo.CreateEntity();
            repo.AddComponent(vehicle, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            var group = repo.CreateEntity();
            repo.AddComponent(group, new UnitEntity());
            var members = new UnitRoster();
            UnitRoster.Add(ref members, vehicle);
            repo.AddComponent(group, members);
            Join(p, group);
            return vehicle;
        }

        /// <summary>A station post of <paramref name="type"/> at <paramref name="at"/> holding two of <paramref name="vehicle"/>.</summary>
        private static Entity Station(Platoon p, long type, long vehicle, Vector3 at, Fdp.Core.ForceId force = Fdp.Core.ForceId.Neutral, bool join = true)
        {
            var repo = p.S.Repo;
            var s = repo.CreateEntity();
            repo.AddComponent(s, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            repo.AddComponent(s, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            repo.AddComponent(s, new Fdp.Core.EntityInfo { ForceId = force });
            repo.AddComponent(s, Fdp.Toolkit.Motion.DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = vehicle, Count = 2 } } }));
            if (join) Join(p, s);
            return s;
        }

        private static StationLaunchParams LaunchOrderTo(Platoon p, Entity station)
            => System.Text.Json.JsonSerializer.Deserialize<StationLaunchParams>(
                   p.S.Orders.Last(o => o.Entity.Equals(station) && o.IntentId == BehaviorNames.StationLaunch).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — a Casevac with a free ambulance group in the roster sends its VEHICLE on an emergency run to the point, once; a second
        /// call while that vehicle runs the order is not given to it again (it is the vehicle that is busy, not the group). 🔴 Red-proof (compiles):
        /// <c>FreeVehicle</c> without its <c>Busy</c> test ⇒ a second order.
        /// </summary>
        [Fact]
        public void CE13315_ACasevac_SendsTheFreeAmbulancesVehicle_InTrafficPriority_NotAgainWhileItDrives()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var vehicle = EmergencyGroup(p, CallAmbulance);
            Assert.Equal(SupportAsset.Ambulance, SupportCommandBehavior.KindOf(p.S.Repo, Fifth(p)));

            var blast = new Vector3(300f, 900f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, blast);
            p.Ticks(4);
            p.S.Pause(SupportCommandBehavior.DefaultSceneWaitSeconds);   // the scene plan gives no answer: the incident point stands in (slice C)
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(vehicle, BehaviorNames.EmergencyRun));   // ★ the vehicle, once
            Near(blast, RunTo(p, vehicle).Stand, "to the blast");

            Running(p, vehicle, BehaviorNames.EmergencyRun);
            p.S.Pause(SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, new Vector3(500f, 900f, 0f));
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(vehicle, BehaviorNames.EmergencyRun));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — no free ambulance ⇒ the NEAREST ambulance station with one in stock is ordered to launch one (a police station nearer still is not
        /// asked), and not again within <c>LaunchRetrySeconds</c>. 🔴 Red-proof (compiles): the retry test dropped ⇒ a second order at once.
        /// </summary>
        [Fact]
        public void CE13315_NoneFree_TheNearestAmbulanceStationLaunchesOne_OncePerRetry()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var blast = new Vector3(0f, 1000f, 0f);
            var far = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 200f, 0f));
            var near = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 700f, 0f));
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 990f, 0f));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, blast);
            p.Ticks(8);
            Assert.Equal((1, 0, 0), (p.OrdersTo(near, BehaviorNames.StationLaunch), p.OrdersTo(far, BehaviorNames.StationLaunch), p.OrdersTo(police, BehaviorNames.StationLaunch)));
            var launch = LaunchOrderTo(p, near);
            Assert.Equal((CallAmbulance, 1), (launch.Type, launch.Count));

            p.S.Pause(SupportCommandBehavior.LaunchRetrySeconds - 5.0);
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(near, BehaviorNames.StationLaunch));
            p.S.Pause(6.0);
            p.Ticks(8);
            Assert.Equal(2, p.OrdersTo(near, BehaviorNames.StationLaunch));   // still nothing came: asked again
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13356</c> (§21.4 "then a Fire station", §16b) — a FireService call with no engine free ⇒ the nearest FIRE station launches one (a police
        /// station nearer still is not asked); when its group joins, the GROUP is the fire service and is ordered <c>FireResponse</c> naming its engine — ⛔ no
        /// <c>Firefight</c> straight at the engine. 🔴 Red-proofs (compiling): the station fallback dropped ⇒ no launch · <c>KindOf</c> without the Fire service
        /// ⇒ the group is a ground unit and nothing answers the call · the group branch dropped ⇒ a Firefight to the group.
        /// </summary>
        [Fact]
        public void CE13356_AFireCall_NoEngineFree_TheFireStationLaunchesOne_AndItsGroupGetsFireResponse()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var house = new Vector3(0f, 1000f, 0f);
            var fire = Station(p, CallFireStation, CallFireEngine, new Vector3(0f, 600f, 0f));
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 990f, 0f));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireService, house);
            p.Ticks(8);
            Assert.Equal((1, 0), (p.OrdersTo(fire, BehaviorNames.StationLaunch), p.OrdersTo(police, BehaviorNames.StationLaunch)));
            Assert.Equal((CallFireEngine, 1), (LaunchOrderTo(p, fire).Type, LaunchOrderTo(p, fire).Count));

            var engine = EmergencyGroup(p, CallFireEngine);   // the launched engine's group joins the HQ
            var roster = p.S.Repo.GetComponent<UnitRoster>(p.S.Commander);
            var group = roster.SubordinateEntities[roster.Count - 1];
            Assert.Equal(SupportAsset.FireService, SupportCommandBehavior.KindOf(p.S.Repo, group));
            p.Ticks(8);
            Assert.Equal((1, 0, 0), (p.OrdersTo(group, BehaviorNames.FireResponse), p.OrdersTo(group, BehaviorNames.Firefight), p.OrdersTo(engine, BehaviorNames.Firefight)));
            var order = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.FireResponseOrder>(
                p.S.Orders.Last(o => o.Entity.Equals(group) && o.IntentId == BehaviorNames.FireResponse).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(NetId(p, engine), order.Engine.Ref.NetworkId);
            Near(house, order.Scene, "the fire");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13357</c> (§23.3, PD-1 / PD-2) — once the incident opens, the police station holding a HELICOPTER launches it (⛔ never the car for this),
        /// and so does a news station; each, when its group joins, is ordered <c>WatchOrbit</c> over the incident point ONCE — the police on PD-1's ring (the
        /// play's defaults), the news machine wider, higher and stood off. A road call never takes the helicopter. 🔴 Red-proofs (compiling): the air filter in
        /// <c>NearestStation</c> dropped ⇒ the car is launched to watch · <c>IsAircraft</c> out of <c>FreeVehicle</c> ⇒ the helicopter gets the road run ·
        /// the once-flag dropped ⇒ a second orbit order.
        /// </summary>
        [Fact]
        public void CE13357_AnIncident_ThePoliceAndNewsHelicoptersLaunch_AndWatchIt_TheRoadRunTakesTheCar()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 700f, 0f));
            repo.SetComponent(police, Fdp.Toolkit.Motion.DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            { Entries = new() { new() { Type = CallPoliceCar, Count = 2 }, new() { Type = CallPoliceHeli, Count = 1 } } }));   // its cars FIRST, then its helicopter
            var news = Station(p, CallNewsStation, CallNewsHeli, new Vector3(0f, 500f, 0f));
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 900f, 0f));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(police, BehaviorNames.StationLaunch), p.OrdersTo(news, BehaviorNames.StationLaunch)));
            Assert.Equal((CallPoliceHeli, CallNewsHeli), (LaunchOrderTo(p, police).Type, LaunchOrderTo(p, news).Type));

            var heliGroups = new System.Collections.Generic.List<Entity>();
            Entity Heli(long type)
            {
                var v = EmergencyGroup(p, type);
                var r = repo.GetComponent<UnitRoster>(p.S.Commander);
                heliGroups.Add(r.SubordinateEntities[r.Count - 1]);
                repo.AddComponent(v, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
                repo.AddComponent(v, new SimTransform { Position = Blast + new Vector3(0f, -30f, 10f), Rotation = System.Numerics.Quaternion.Identity });   // nearer the blast than the car
                return v;
            }
            var policeHeli = Heli(CallPoliceHeli);
            var newsHeli = Heli(CallNewsHeli);
            SceneTimesOut(p);
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(policeHeli, BehaviorNames.WatchOrbit), p.OrdersTo(newsHeli, BehaviorNames.WatchOrbit)));
            Assert.Equal(0, p.OrdersTo(policeHeli, BehaviorNames.EmergencyRun));   // ⭐ the road run is the car's
            Assert.True(p.OrdersTo(car, BehaviorNames.EmergencyRun) >= 1, "the car takes the road run");
            WatchOrbitOrder Orbit(Entity h) => System.Text.Json.JsonSerializer.Deserialize<WatchOrbitOrder>(
                p.S.Orders.Last(o => o.Entity.Equals(h) && o.IntentId == BehaviorNames.WatchOrbit).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            var (po, no) = (Orbit(policeHeli), Orbit(newsHeli));
            Near(Blast, po.Scene, "the police watch the incident");
            Assert.Equal((0f, 0f, 0f), (po.RadiusM, po.HeightAgl, po.StandoffM));   // PD-1's police ring = the play's defaults
            Assert.Equal((SupportCommandBehavior.NewsOrbitRadiusM, SupportCommandBehavior.NewsOrbitHeightAgl, SupportCommandBehavior.NewsOrbitStandoffM), (no.RadiusM, no.HeightAgl, no.StandoffM));
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(policeHeli, BehaviorNames.WatchOrbit), p.OrdersTo(newsHeli, BehaviorNames.WatchOrbit)));   // once

            Drive(p, policeHeli, Blast);   // ⭐ overhead the scene: it watches, it never becomes the police lead
            p.Ticks(4);
            Assert.NotEqual(NetId(p, heliGroups[0]), Incident(p).PoliceLeadNetId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13357</c> — ONE station, two launches wanted at once (the road call's car and the watching helicopter): the car's goes first and the
        /// helicopter's only once the station is off that order — ⛔ never both in one breath, where the second REPLACES the first (📐 the car came 25 s late
        /// and stood in the jam). 🔴 Red-proof (compiling): the busy / just-ordered test out of <c>Launch</c> ⇒ both orders at once.
        /// </summary>
        [Fact]
        public void CE13357_OneStation_TheCarLaunchesFirst_TheHelicopterAfter_NeverOverwritingIt()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 700f, 0f));
            repo.SetComponent(police, Fdp.Toolkit.Motion.DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            { Entries = new() { new() { Type = CallPoliceCar, Count = 2 }, new() { Type = CallPoliceHeli, Count = 1 } } }));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(police, BehaviorNames.StationLaunch));
            Assert.Equal(CallPoliceCar, LaunchOrderTo(p, police).Type);   // the road call first
            p.S.Pause(SupportCommandBehavior.OrderGraceSeconds + 0.5);
            p.Ticks(4);
            Assert.Equal(2, p.OrdersTo(police, BehaviorNames.StationLaunch));
            Assert.Equal(CallPoliceHeli, LaunchOrderTo(p, police).Type);   // then the helicopter
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15042</c> (IR-26, SD-13) — a police call NEAR A PATROLLING CAR sends THAT car: a patrol car on its beat (a bare police car the HQ adopted,
        /// running <c>CityPatrol</c> from above) is free for the HQ — a beat is a move, the CE-5047 ruling's own example — so it gets the run and the station's
        /// stock is not touched. 🔴 Red-proofs (compiling): <c>CityPatrol</c> out of the move list ⇒ the car is busy and the station launches · the bare-car
        /// branch of <c>KindOf</c> dropped ⇒ no police car is found.
        /// </summary>
        [Fact]
        public void CE15042_ACallNearAPatrollingCar_SendsThatCar_NotTheStationsStock()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            var station = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 200f, 0f));
            var car = repo.CreateEntity();
            repo.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)CallPoliceCar });
            repo.AddComponent(car, new SimTransform { Position = Blast + new Vector3(0f, -150f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            if (!repo.IsComponentTypeRegistered<BehaviorState>()) repo.RegisterComponent<BehaviorState>();
            repo.AddComponent(car, new BehaviorState { Origin = BehaviorOrigin.Superior, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.CityPatrol) });   // on its beat
            Join(p, car);
            Assert.Equal(SupportAsset.Police, SupportCommandBehavior.KindOf(repo, car));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            SceneTimesOut(p);
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(car, BehaviorNames.EmergencyRun));          // ★ THAT car leaves its beat
            Assert.Equal(0, p.OrdersTo(station, BehaviorNames.StationLaunch));      // the stock is not touched
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13387</c> — the ADOPTED car is the police on scene like a launched one: it leads, at a blast it is ordered the cordon, at a held suspect its officer (not its
        /// driver) is ordered to arrest him. 🔴 Red-proofs (compiling): <c>CarOf</c> answering <c>VehicleOf</c> alone ⇒ no lead, no cordon, no arrest.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Police)]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.SuspectHeld)]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.ManDown)]   // ⭐ CE-16046 (R-4466) — its officer gets out and treats him; the driver stays
        public void CE13387_AnAdoptedPatrolCar_GetsTheCordon_AndItsOfficerTheArrest(Fdp.Toolkit.Squad.Command.RequestKind call)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<BehaviorState>()) repo.RegisterComponent<BehaviorState>();
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            if (!repo.IsComponentTypeRegistered<CarrierSeats>()) repo.RegisterComponent<CarrierSeats>();
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>()) repo.RegisterComponent<IsEmbarkedTag>();
            var car = repo.CreateEntity();
            repo.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)CallPoliceCar });
            repo.AddComponent(car, new SimTransform { Position = Blast + new Vector3(0f, -150f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            repo.AddComponent(car, new BehaviorState { Origin = BehaviorOrigin.Superior, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.CityPatrol) });
            Entity officer = repo.CreateEntity(), driver = repo.CreateEntity();
            var seats = new CarrierSeats { SeatCount = 2 };
            seats.Roles[0] = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger;
            seats.Roles[1] = Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
            var crew = new PassengerBuffer { Count = 2 };
            crew.Passengers[0] = officer;
            crew.Passengers[1] = driver;
            repo.AddComponent(officer, new IsEmbarkedTag { VehicleEntity = car, Seat = 0 });
            repo.AddComponent(driver, new IsEmbarkedTag { VehicleEntity = car, Seat = 1 });
            repo.AddComponent(car, seats);
            repo.AddComponent(car, crew);
            Join(p, car);

            Ask(p, call, Blast);
            SceneTimesOut(p);
            p.Ticks(8);
            var run = RunTo(p, car);
            Running(p, car, BehaviorNames.EmergencyRun);
            Drive(p, car, run.Stand);
            p.Ticks(12);
            if (call == Fdp.Toolkit.Squad.Command.RequestKind.ManDown)
                Assert.Equal((0, 1, 0), (p.OrdersTo(car, BehaviorNames.SecureScene), p.OrdersTo(officer, BehaviorNames.MedicalResponse), p.OrdersTo(driver, BehaviorNames.MedicalResponse)));
            else if (call == Fdp.Toolkit.Squad.Command.RequestKind.Police)
                Assert.Equal((1, 0), (p.OrdersTo(car, BehaviorNames.SecureScene), p.OrdersTo(officer, BehaviorNames.Arrest)));
            else
                Assert.Equal((0, 1, 0), (p.OrdersTo(car, BehaviorNames.SecureScene), p.OrdersTo(officer, BehaviorNames.Arrest), p.OrdersTo(driver, BehaviorNames.Arrest)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16046</c> (Everyday Calls, CE-13372) — "a man is lying here": a SMALL incident of its own kind. The ambulance goes straight to him (called in at once, no rendezvous), nobody sends the
        /// police, and a second caller about the same man adds nothing. 🔴 Red-proofs: ManDown out of <c>IsSmall</c> ⇒ the ambulance waits at the rendezvous · the station launched for it ⇒ a police car
        /// leaves its station · the blast call not raising it ⇒ it stays small · <c>SendAgain</c> not run ⇒ the ambulance drives on into it · the kind not mapped ⇒ Major, a bomb's response.
        /// </summary>
        [Fact]
        public void CE16046_AManDown_IsASmallIncident_TheAmbulanceGoesStraightToHim()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var ambulance = EmergencyGroup(p, CallAmbulance);
            var hospital = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 990f, 0f));
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 200f, 0f));
            void Caller() => p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)Fdp.Toolkit.Squad.Command.RequestKind.ManDown, At = Blast, Count = 1, Wia = 1,
            });
            Caller();
            SceneTimesOut(p);
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.ManDown, Incident(p).Kind);
            Assert.Equal(1, p.OrdersTo(ambulance, BehaviorNames.EmergencyRun));
            Assert.Equal(1, RunTo(p, ambulance).CalledIn);                                        // ★ straight to him
            Caller();
            p.Ticks(8);
            Assert.Equal((0, 0), (p.OrdersTo(police, BehaviorNames.StationLaunch), p.OrdersTo(hospital, BehaviorNames.StationLaunch)));   // ★ nobody else

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);   // "there has been an explosion" — he lies at a blast
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.Major, Incident(p).Kind);                                              // ★ a major incident after all
            Assert.True(Incident(p).State < Fdp.Toolkit.Squad.Command.IncidentState.Working && Incident(p).Secure == 0, "nobody works there until it is secured");
            SceneTimesOut(p);   // planned again, round the blast
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(police, BehaviorNames.StationLaunch));
            Assert.Equal((2, 0), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), RunTo(p, ambulance).CalledIn));   // ★ the ambulance already on its way waits outside now
            p.Ticks(8);
            Assert.Equal(2, p.OrdersTo(ambulance, BehaviorNames.EmergencyRun));                                       // once
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16044</c> (IR-2) — ONE man hurt and three people phoning: one ambulance. The first call takes the free ambulance; the next calls about the same scene, reporting the same hurt man,
        /// are answered and send nothing, though another ambulance stands free and the hospital has more. A caller who reports more hurt than the ambulance on the way can take brings the second.
        /// 🔴 Red-proofs: the count test dropped ⇒ the second caller brings the second ambulance · the hurt count ignored ⇒ five hurt get one.
        /// </summary>
        [Fact]
        public void CE16044_ThreeCallersOneHurtMan_IsOneAmbulance_FiveHurtIsAnother()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var first = EmergencyGroup(p, CallAmbulance);
            var second = EmergencyGroup(p, CallAmbulance);
            var hospital = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 990f, 0f));
            int Sent() => p.OrdersTo(first, BehaviorNames.EmergencyRun) + p.OrdersTo(second, BehaviorNames.EmergencyRun);

            p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)Fdp.Toolkit.Squad.Command.RequestKind.ManDown, At = Blast, Count = 1, Wia = 1,
            });
            SceneTimesOut(p);
            p.Ticks(8);
            Assert.Equal(1, Sent());
            Running(p, p.OrdersTo(first, BehaviorNames.EmergencyRun) == 1 ? first : second, BehaviorNames.EmergencyRun);   // on its way
            AskHurt(p, 1);
            p.Ticks(8);
            AskHurt(p, 1);
            p.Ticks(8);
            Assert.Equal((1, 0), (Sent(), p.OrdersTo(hospital, BehaviorNames.StationLaunch)));   // ★ the same man: nobody else goes
            Assert.True(Fdp.Toolkit.Squad.Command.CommandPictureOps.FirstRequest(p.S.Repo, p.S.Commander, Fdp.Toolkit.Squad.Command.RequestKind.Casevac) < 0, "the later calls are answered, not left waiting");
            AskHurt(p, 5);
            p.Ticks(8);
            Assert.Equal(2, Sent());                                                             // ★ five hurt: one ambulance is not enough
        }

        /// <summary>⭐ <c>CE-16044</c> — at a BLAST nobody who calls can count the hurt: the next caller about hurt people brings the next ambulance though the one on its way would do for those he saw.
        /// 🔴 Red-proof (compiles): the small-incident test dropped ⇒ the second ambulance stays.</summary>
        [Fact]
        public void CE16044_AtABlast_EveryCallAboutHurtPeopleBringsAnAmbulance()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var first = EmergencyGroup(p, CallAmbulance);
            var second = EmergencyGroup(p, CallAmbulance);
            int Sent() => p.OrdersTo(first, BehaviorNames.EmergencyRun) + p.OrdersTo(second, BehaviorNames.EmergencyRun);
            AskHurt(p, 1);
            SceneTimesOut(p);
            p.Ticks(8);
            Assert.Equal(1, Sent());
            Running(p, p.OrdersTo(first, BehaviorNames.EmergencyRun) == 1 ? first : second, BehaviorNames.EmergencyRun);
            AskHurt(p, 1);
            p.Ticks(8);
            Assert.Equal(2, Sent());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — a Police call takes a police car and a police station, never an ambulance. 🔴 Red-proof (compiles): <c>KindOf</c> answering
        /// Ambulance for every emergency vehicle ⇒ no police car is found (and no order).
        /// </summary>
        [Fact]
        public void CE13315_APoliceCall_TakesThePolice_NeverAnAmbulance()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var ambulance = EmergencyGroup(p, CallAmbulance);
            var hospital = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 990f, 0f));
            var police = Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 200f, 0f));
            var blast = new Vector3(0f, 1000f, 0f);

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, blast);
            p.Ticks(8);
            Assert.Equal((0, 0), (p.OrdersTo(ambulance, BehaviorNames.MoveToLocation), p.OrdersTo(ambulance, BehaviorNames.EmergencyRun)));
            Assert.Equal((1, 0), (p.OrdersTo(police, BehaviorNames.StationLaunch), p.OrdersTo(hospital, BehaviorNames.StationLaunch)));
            Assert.Equal(CallPoliceCar, LaunchOrderTo(p, police).Type);

            var car = EmergencyGroup(p, CallPoliceCar);   // the launched group joins the HQ
            p.S.Pause(SupportCommandBehavior.DefaultSceneWaitSeconds);   // no scene plan answer: the point stands in (slice C)
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(car, BehaviorNames.EmergencyRun));
            Assert.Equal((0, 0), (p.OrdersTo(ambulance, BehaviorNames.MoveToLocation), p.OrdersTo(ambulance, BehaviorNames.EmergencyRun)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — on its first tick the HQ takes its force's station posts within its service area that have no commander: not one outside the
        /// area, not another force's, not one already under someone. 🔴 Red-proof (compiles): <c>AdoptStations</c> without its force test ⇒ the enemy's station
        /// is taken too.
        /// </summary>
        [Fact]
        public void CE13315_OnItsFirstTick_TheHqTakesItsForcesStations_InItsServiceArea()
        {
            var assigned = new List<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>();
            Entity mine = default, far = default, theirs = default, taken = default;
            var p = Headquarters(hq =>
            {
                var repo = hq.S.Repo;
                if (!repo.Bus.IsRegistered<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>()) repo.Bus.Register<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>();
                EmergencyTypes(hq);
                repo.AddComponent(hq.S.Commander, new SimTransform { Position = Vector3.Zero, Rotation = System.Numerics.Quaternion.Identity });
                repo.AddComponent(hq.S.Commander, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Neutral });
                mine = Station(hq, CallHospital, CallAmbulance, new Vector3(100f, 2900f, 0f), join: false);
                far = Station(hq, CallPoliceStation, CallPoliceCar, new Vector3(0f, 3100f, 0f), join: false);
                theirs = Station(hq, CallPoliceStation, CallPoliceCar, new Vector3(50f, 0f, 0f), Fdp.Core.ForceId.Hostile, join: false);
                taken = Station(hq, CallHospital, CallAmbulance, new Vector3(60f, 0f, 0f), join: false);
                repo.AddComponent(taken, new UnitSubordinate { Commander = hq.S.Members[0] });
            }, assigned);
            p.Ticks(8);
            assigned.AddRange(p.S.Repo.Bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());

            var one = Assert.Single(assigned);
            Assert.Equal((mine, p.S.Commander, Fdp.Core.CommandHierarchy.TacticalDesignation.Support), (one.Subordinate, one.Commander, one.Designation));
            Assert.DoesNotContain(assigned, a => a.Subordinate == far || a.Subordinate == theirs || a.Subordinate == taken);
        }

        // ── ⭐ CE-13315 slice B (§21.5) — the incident machine ──────────────────────────────────────────────────

        private static readonly Vector3 Blast = new(0f, 1000f, 0f);

        private static Fdp.Toolkit.Squad.Command.IncidentPicture Incident(Platoon p)
            => p.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.IncidentBook>(p.S.Commander).Slots[0];

        /// <summary>A group of the HQ's with a vehicle of <paramref name="type"/> standing at <paramref name="at"/>: (group, vehicle).</summary>
        private static (Entity Group, Entity Vehicle) Responder(Platoon p, long type, Vector3 at)
        {
            var vehicle = EmergencyGroup(p, type);
            p.S.Repo.AddComponent(vehicle, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            var roster = p.S.Repo.GetComponent<UnitRoster>(p.S.Commander);
            return (roster.SubordinateEntities[roster.Count - 1], vehicle);
        }

        private static void Drive(Platoon p, Entity vehicle, Vector3 to)
            => p.S.Repo.SetComponent(vehicle, new SimTransform { Position = to, Rotation = System.Numerics.Quaternion.Identity });

        /// <summary>No EQS answer: <c>SceneWaitSeconds</c> passes and the incident point stands in.</summary>
        private static void SceneTimesOut(Platoon p)
        {
            p.Ticks(3);
            p.S.Pause(SupportCommandBehavior.DefaultSceneWaitSeconds);
            p.Ticks(4);
        }

        private static int NetId(Platoon p, Entity e) => Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(p.S.Repo, e);

        /// <summary>⭐ <c>CE-13487</c> — a police car that only drives past the scene never becomes its police lead (no cordon waits for it); standing there, it is on scene. 🔴 Red-proof: the passing test out of <c>Leads</c> ⇒ it leads.</summary>
        [Theory]
        [InlineData(10f, false)]
        [InlineData(0f, true)]
        public void CE13487_APoliceCarDrivingPast_IsNotTheScenesLead(float speed, bool leads)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            if (!p.S.Repo.IsComponentTypeRegistered<Fdp.Core.SimVelocity>()) p.S.Repo.RegisterComponent<Fdp.Core.SimVelocity>();
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            SceneTimesOut(p);
            Responder(p, CallAmbulance, new Vector3(0f, 500f, 0f));
            p.Ticks(4);
            var (police, car) = Responder(p, CallPoliceCar, Blast + new Vector3(0f, 10f, 0f));
            p.S.Repo.AddComponent(car, new Fdp.Core.SimVelocity { Linear = new Vector3(speed, 0f, 0f) });
            p.Ticks(4);
            if (!leads) Assert.False(Incident(p).Holds(NetId(p, car)));   // nobody sent it
            Assert.Equal(leads ? NetId(p, police) : 0, Incident(p).PoliceLeadNetId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> §21.5 — Called (nothing to send yet) → Dispatched → Assessing when a responder is on scene (it leads) → Securing when police are
        /// (the lead passes to them) → Working with Secure when their group reports ObjectiveSecure; never back when the police car is destroyed and the ambulance leaves.
        /// 🔴 Red-proofs (compiling): the police priority in <c>Leads</c> dropped ⇒ the ambulance keeps the lead · <c>PoliceReportedSecure</c> false ⇒ no Secure ·
        /// a "back to Assessing when the police leave" line ⇒ the last assertion.
        /// </summary>
        [Fact]
        public void CE13315_TheIncident_GoesFromCalledToWorking_TheLeadPassesToThePolice_AndItNeverGoesBack()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            SceneTimesOut(p);   // slice C: a run is ordered once the scene plan answers (or gives up)
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Called, Incident(p).State);   // nothing to order: still only called

            var (ambulance, ambulanceCar) = Responder(p, CallAmbulance, new Vector3(0f, 500f, 0f));
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Dispatched, Incident(p).State);
            Assert.Equal(0, (int)Incident(p).HasLead);

            Drive(p, ambulanceCar, Blast + new Vector3(0f, -SupportCommandBehavior.DefaultOnSceneMetres + 5f, 0f));
            p.Ticks(4);
            var i = Incident(p);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Assessing, i.State);
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, NetId(p, ambulance), NetId(p, ambulance), 0), (i.LeadService, i.LeadNetId, i.AmbulanceLeadNetId, i.PoliceLeadNetId));

            var (police, policeCar) = Responder(p, CallPoliceCar, new Vector3(0f, 1010f, 0f));
            p.Ticks(4);
            i = Incident(p);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, i.State);
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, NetId(p, police), NetId(p, police), NetId(p, ambulance)), (i.LeadService, i.LeadNetId, i.PoliceLeadNetId, i.AmbulanceLeadNetId));
            Assert.Equal(0, (int)i.Secure);

            p.Report(police, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
            });
            p.Ticks(4);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Working, 1), (Incident(p).State, (int)Incident(p).Secure));

            p.S.Repo.DestroyEntity(policeCar);   // no police any more
            Drive(p, ambulanceCar, new Vector3(0f, 0f, 0f));
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — a scene commander stays while his vehicle is there; when it is destroyed the next one of that service on scene takes over, the
        /// lead with it. 🔴 Red-proof (compiles): the held lead kept without looking whether it is still there ⇒ the dead group leads on.
        /// </summary>
        [Fact]
        public void CE13315_ADestroyedLead_IsReplacedByTheNextOnSceneOfItsService()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (first, firstCar) = Responder(p, CallAmbulance, Blast);
            var (second, _) = Responder(p, CallAmbulance, Blast + new Vector3(10f, 0f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            SceneTimesOut(p);   // slice C: a run is ordered once the scene plan answers (or gives up)
            p.Ticks(8);
            Assert.Equal((NetId(p, first), NetId(p, first)), (Incident(p).LeadNetId, Incident(p).AmbulanceLeadNetId));

            p.S.Repo.DestroyEntity(firstCar);
            p.Ticks(4);
            Assert.Equal((NetId(p, second), NetId(p, second), 1), (Incident(p).LeadNetId, Incident(p).AmbulanceLeadNetId, (int)Incident(p).HasLead));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — with no police, work starts after <c>NoPoliceSeconds</c> (not at the shorter standoff). 🔴 Red-proof (compiles): the
        /// standoff alone used ⇒ Working too early.
        /// </summary>
        [Fact]
        public void CE13315_WithNoPolice_WorkStartsAfterTheNoPoliceTime()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Responder(p, CallAmbulance, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            SceneTimesOut(p);   // slice C: a run is ordered once the scene plan answers (or gives up)
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Assessing, Incident(p).State);
            p.S.Pause(SupportCommandBehavior.DefaultNoPoliceSeconds - 10.0);
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Assessing, Incident(p).State);
            p.S.Pause(11.0);
            p.Ticks(4);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Working, 0), (Incident(p).State, (int)Incident(p).Secure));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — police on scene that never report the cordon: work starts after <c>StandoffSeconds</c> of securing, without Secure.
        /// 🔴 Red-proof (compiles): the Securing timeout dropped ⇒ still Securing.
        /// </summary>
        [Fact]
        public void CE13315_PoliceThatNeverReport_WorkStartsAfterTheStandoff_Unsecured()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Responder(p, CallPoliceCar, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            SceneTimesOut(p);   // slice C: a run is ordered once the scene plan answers (or gives up)
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, Incident(p).State);
            p.S.Pause(SupportCommandBehavior.DefaultStandoffSeconds - 10.0);
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, Incident(p).State);
            p.S.Pause(11.0);
            p.Ticks(4);
            Assert.True(Incident(p).State >= Fdp.Toolkit.Squad.Command.IncidentState.Working, "work started");   // ⭐ CE-13432 S3 — with nothing else to do it closes at once
            Assert.Equal(0, (int)Incident(p).Secure);
        }

        // ── ⭐ CE-13315 slice C (§21.6) — the run: rendezvous and stand from the scene plan ────────────────────────

        /// <summary>The HQ's asked scene sensor at <paramref name="site"/> answers with these places (the stand-in for the SimHost's solve).</summary>
        private static void AnswerScene(Platoon p, int site, params Vector3[] places)
        {
            var repo = p.S.Repo;
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(repo, p.S.Commander, site);
            Assert.False(child.IsNull, $"no sensor asked at {site:x}");
            var b = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = places.Length, LastUpdateTick = 7 };
            for (int i = 0; i < places.Length; i++)
                b.GetSpanRW()[i] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = places[i].X, PositionY = places[i].Y, PositionZ = places[i].Z, Score = 1f };
            repo.SetComponent(child, b);
        }

        private static Hrot.AI.Behaviors.Orders.EmergencyRunOrder RunTo(Platoon p, Entity vehicle)
            => System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.EmergencyRunOrder>(
                   p.S.Orders.Last(o => o.Entity.Equals(vehicle) && o.IntentId == BehaviorNames.EmergencyRun).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static void Near(Vector3 expected, Fdp.Toolkit.Replication.PointLink actual, string what)
            => Assert.True(Vector3.Distance(expected, actual) < 1f, $"{what}: {(Vector3)actual}, expected {expected}");

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> §21.6 — no run is ordered until the scene plan answers; then the police get <c>EmergencyRun</c> called in at once, with the
        /// rendezvous and their stand, the ambulance the same run NOT called in, with its own stand clear of the police's and home its station; when the
        /// incident turns Working the ambulance is ordered again with CalledIn 1, once. 🔴 Red-proofs (compiling): the wait for the scene dropped ⇒ an order
        /// at once · CalledIn always 1 ⇒ the ambulance goes straight in · <c>CallIn</c> not called ⇒ one order only · the stand separation dropped ⇒ both
        /// stands the same place.
        /// </summary>
        [Fact]
        public void CE13315_TheRun_WaitsForTheScenePlan_PoliceGoIn_TheAmbulanceWaitsForWorking()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var hospital = Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (_, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var (policeGroup, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            Assert.Equal((0, 0, 0, 0), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), p.OrdersTo(police, BehaviorNames.EmergencyRun),
                p.OrdersTo(ambulance, BehaviorNames.MoveToLocation), p.OrdersTo(police, BehaviorNames.MoveToLocation)));

            var rvp = new Vector3(0f, 750f, 0f);
            var policeStand = new Vector3(5f, 990f, 0f);
            var ambulanceStand = new Vector3(25f, 990f, 0f);
            AnswerScene(p, IncidentScene.RendezvousSite, rvp);
            AnswerScene(p, IncidentScene.PoliceStandSite, new Vector3(0f, 950f, 0f), policeStand);   // the nearest the point
            p.Ticks(3);
            AnswerScene(p, IncidentScene.AmbulanceStandSite, policeStand, ambulanceStand);           // not where the police stand
            p.Ticks(4);

            var toPolice = RunTo(p, police);
            var toAmbulance = RunTo(p, ambulance);
            Assert.Equal((1, 0), (toPolice.CalledIn, toAmbulance.CalledIn));
            Assert.Equal((0, 1), (toPolice.WaitsForCasualty, toAmbulance.WaitsForCasualty));   // ⭐ CE-13355 — only the ambulance holds its stand for a casualty
            Near(rvp, toPolice.Rvp, "police rvp"); Near(rvp, toAmbulance.Rvp, "ambulance rvp");
            Near(rvp, toAmbulance.ExitRoad, "exit");
            Near(policeStand, toPolice.Stand, "police stand");
            Near(ambulanceStand, toAmbulance.Stand, "ambulance stand");
            Near(new Vector3(0f, 100f, 0f), toAmbulance.Home, "ambulance home (its station)");

            Running(p, ambulance, BehaviorNames.EmergencyRun);
            Running(p, police, BehaviorNames.EmergencyRun);
            Drive(p, police, Blast);
            p.Ticks(4);
            p.Report(policeGroup, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
            });
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            Assert.Equal((2, 1), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), p.OrdersTo(police, BehaviorNames.EmergencyRun)));
            var again = RunTo(p, ambulance);
            Assert.Equal(1, again.CalledIn);
            Near(ambulanceStand, again.Stand, "the same stand");
            p.S.Pause(5.0);
            p.Ticks(8);
            Assert.Equal(2, p.OrdersTo(ambulance, BehaviorNames.EmergencyRun));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13370</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6g) — two ambulances and two police cars: every one its own stand and its own waiting place, at least
        /// 12 m apart, the first of each service on the stand it always had; called in, an ambulance gets the SAME places again; an answer too near another is nobody's place.
        /// 🔴 Red-proofs (compiling): Take answers the first place of the service whoever holds it ⇒ two share one · the held place not looked up ⇒ a second trip takes another one.
        /// </summary>
        [Fact]
        public void CE13370_EveryVehicle_HasItsOwnStand_AndItsOwnWaitingPlace()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (_, ambulance1) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var (_, ambulance2) = Responder(p, CallAmbulance, new Vector3(0f, 220f, 0f));
            var (policeGroup, police1) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var (_, police2) = Responder(p, CallPoliceCar, new Vector3(0f, 320f, 0f));
            var all = new[] { ambulance1, ambulance2, police1, police2 };
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            var rvp = new Vector3(0f, 750f, 0f);
            AnswerScene(p, IncidentScene.RendezvousSite, rvp, rvp + new Vector3(3f, 0f, 0f), rvp + new Vector3(0f, -13f, 0f), rvp + new Vector3(0f, -26f, 0f), rvp + new Vector3(0f, -39f, 0f));
            var policeStand = Blast + new Vector3(5f, -10f, 0f);
            var ambulanceStand = Blast + new Vector3(25f, -10f, 0f);
            var third = Blast + new Vector3(40f, -10f, 0f);
            var fourth = Blast + new Vector3(55f, -10f, 0f);
            AnswerScene(p, IncidentScene.PoliceStandSite, policeStand);
            p.Ticks(3);
            AnswerScene(p, IncidentScene.AmbulanceStandSite, fourth, policeStand, ambulanceStand, ambulanceStand + new Vector3(4f, 0f, 0f), third);
            p.Ticks(3);
            for (int n = 0; n < 2; n++)   // the second car of each service answers a second call
            {
                foreach (var v in all) if (p.OrdersTo(v, BehaviorNames.EmergencyRun) > 0) Running(p, v, BehaviorNames.EmergencyRun);
                if (n == 0) { Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast); Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast); }
                p.Ticks(4);
            }
            var runs = all.Select(v => RunTo(p, v)).ToArray();
            for (int i = 0; i < runs.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    Assert.True(Vector3.Distance((Vector3)runs[i].Stand, (Vector3)runs[j].Stand) >= IncidentScene.PlaceApartM, $"stands {i} and {j}: {(Vector3)runs[i].Stand} {(Vector3)runs[j].Stand}");
                    Assert.True(Vector3.Distance((Vector3)runs[i].Rvp, (Vector3)runs[j].Rvp) >= IncidentScene.PlaceApartM, $"waiting {i} and {j}: {(Vector3)runs[i].Rvp} {(Vector3)runs[j].Rvp}");
                }
            Assert.Contains(runs.Take(2), r => Vector3.Distance((Vector3)r.Stand, ambulanceStand) < 0.1f);
            Assert.Contains(runs.Skip(2), r => Vector3.Distance((Vector3)r.Stand, policeStand) < 0.1f);

            Assert.Equal((0, 0), (runs[0].CalledIn, runs[1].CalledIn));   // both wait
            Assert.Equal((1, 1), (p.OrdersTo(ambulance1, BehaviorNames.EmergencyRun), p.OrdersTo(ambulance2, BehaviorNames.EmergencyRun)));
            // the scene is secure: both ambulances are called in, each to the places it had
            foreach (var v in all) Running(p, v, BehaviorNames.EmergencyRun);
            Drive(p, police1, (Vector3)runs[2].Stand); Drive(p, police2, (Vector3)runs[3].Stand);
            p.Ticks(4);
            foreach (var g in new[] { policeGroup })
                p.Report(g, new Fdp.Toolkit.Squad.Command.CommandReport
                {
                    Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
                });
            p.Ticks(6);
            for (int i = 0; i < 2; i++)
            {
                var again = RunTo(p, all[i]);
                Assert.Equal((2, 1), (p.OrdersTo(all[i], BehaviorNames.EmergencyRun), again.CalledIn));
                Near((Vector3)runs[i].Stand, again.Stand, "the same stand");
                Near((Vector3)runs[i].Rvp, again.Rvp, "the same waiting place");
            }

            // a vehicle sent a second time (an ambulance back from the hospital) takes the place it had, not another one; a full table gives none
            var table = new Fdp.Toolkit.Squad.Command.IncidentPlaces();
            table.Add(Vector3.Zero, Fdp.Toolkit.Squad.Command.IncidentPlaces.Any, 0f);
            table.Add(new Vector3(20f, 0f, 0f), Fdp.Toolkit.Squad.Command.IncidentPlaces.Any, 12f);
            Assert.False(table.Add(new Vector3(25f, 0f, 0f), Fdp.Toolkit.Squad.Command.IncidentPlaces.Any, 12f));
            var service = Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance;
            Assert.Equal((0, 0, 1, -1), (table.Take(7, service), table.Take(7, service), table.Take(8, service), table.Take(9, service)));
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> (Urban Incident Response §21.6i) — more vehicles than stands: nobody is sent to a stand another holds. The second police car goes to its own waiting place; the second ambulance waits there, not called
        /// in, until the first has left with its casualty (or is gone), and takes the stand that is free then. 📐 The user's run of lc-showcase-square: one stand for two ambulances, one for two police cars, and they jammed.
        /// 🔴 Red-proofs: the shared first stand given again ⇒ red · the places never freed ⇒ red at the end · <c>CarriesCasualty</c> not asked ⇒ the <c>casualty</c> row red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13434_NoStandLeft_ItWaitsForOne_AndNeverSharesIt(bool casualty)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (_, ambulance1) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var (_, ambulance2) = Responder(p, CallAmbulance, new Vector3(0f, 220f, 0f));
            var (policeGroup, police1) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var (policeGroup2, police2) = Responder(p, CallPoliceCar, new Vector3(0f, 320f, 0f));
            var all = new[] { ambulance1, ambulance2, police1, police2 };
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            var rvp = new Vector3(0f, 750f, 0f);
            AnswerScene(p, IncidentScene.RendezvousSite, rvp, rvp + new Vector3(0f, -13f, 0f), rvp + new Vector3(0f, -26f, 0f), rvp + new Vector3(0f, -39f, 0f));
            var policeStand = Blast + new Vector3(5f, -10f, 0f);
            var ambulanceStand = Blast + new Vector3(25f, -10f, 0f);
            AnswerScene(p, IncidentScene.PoliceStandSite, policeStand);
            p.Ticks(3);
            AnswerScene(p, IncidentScene.AmbulanceStandSite, policeStand, ambulanceStand);
            p.Ticks(3);
            for (int n = 0; n < 2; n++)   // the second car of each service answers a second call
            {
                foreach (var v in all) if (p.OrdersTo(v, BehaviorNames.EmergencyRun) > 0) Running(p, v, BehaviorNames.EmergencyRun);
                if (n == 0) { Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast); Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast); }
                p.Ticks(4);
            }
            var runs = all.Select(v => RunTo(p, v)).ToArray();
            for (int i = 0; i < runs.Length; i++)
                for (int j = 0; j < i; j++)
                    Assert.True(Vector3.Distance((Vector3)runs[i].Stand, (Vector3)runs[j].Stand) >= IncidentScene.PlaceApartM, $"stands {i} and {j}: {(Vector3)runs[i].Stand} {(Vector3)runs[j].Stand}");
            int first = Vector3.Distance((Vector3)runs[0].Stand, ambulanceStand) < 0.1f ? 0 : 1, late = 1 - first;
            Near(ambulanceStand, runs[first].Stand, "the one stand");
            Near((Vector3)runs[late].Rvp, runs[late].Stand, "the other waits");

            // the scene is secure: the one with a stand goes in, the other stays
            foreach (var v in all) Running(p, v, BehaviorNames.EmergencyRun);
            Drive(p, police1, (Vector3)runs[2].Stand); Drive(p, police2, (Vector3)runs[3].Stand);
            p.Ticks(4);
            foreach (var g in new[] { policeGroup, policeGroup2 })
                p.Report(g, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
            });
            p.Ticks(6);
            Assert.Equal((2, 1), (p.OrdersTo(all[first], BehaviorNames.EmergencyRun), p.OrdersTo(all[late], BehaviorNames.EmergencyRun)));

            // the first leaves: far off but empty it keeps its stand; with its casualty aboard, or gone for good, the stand is the other's
            Drive(p, all[first], new Vector3(0f, 100f, 0f));
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(all[late], BehaviorNames.EmergencyRun));
            var repo = p.S.Repo;
            if (casualty)
            {
                var man = repo.CreateEntity();
                repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 20, Max = 100 });
                repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
                if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
                var aboard = new PassengerBuffer(); aboard.Passengers[0] = man; aboard.Count = 1;
                if (repo.HasComponent<PassengerBuffer>(all[first])) repo.SetComponent(all[first], aboard); else repo.AddComponent(all[first], aboard);
            }
            else repo.DestroyEntity(all[first]);
            p.Ticks(4);
            var again = RunTo(p, all[late]);
            Assert.Equal((2, 1), (p.OrdersTo(all[late], BehaviorNames.EmergencyRun), again.CalledIn));
            Near(ambulanceStand, again.Stand, "the stand that came free");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — ONE "traffic accident, one hurt" call: the police AND the ambulance go, both called
        /// in at once, their stands before and past the wrecks in the wrecks' lane; the police group closes that lane once its car is near; work starts with the first on
        /// scene; no helicopter is launched; a second caller brings nobody more. 🔴 Red-proofs (compiling): Split asks again on a known accident ⇒ a second request ·
        /// the Helicopters gate dropped ⇒ the station launches one · CalledIn without the accident term ⇒ the ambulance waits · AccidentStands not called ⇒ no run.
        /// </summary>
        [Fact]
        public void CE13364_ATrafficAccident_IsASmallIncident()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (_, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var (policeGroup, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var news = Station(p, CallNewsStation, CallNewsHeli, new Vector3(0f, 500f, 0f));
            if (!repo.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) repo.RegisterComponent<CarKinem.Core.VehicleParams>();
            // two cars facing +X, the rear one 5 m behind the front one, both damaged and standing
            foreach (float x in new[] { 0f, -5f })
            {
                var car = repo.CreateEntity();
                repo.AddComponent(car, new SimTransform { Position = Blast + new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                repo.AddComponent(car, new CarKinem.Core.VehicleParams { Length = 4f, Width = 2f, Class = CarKinem.Core.VehicleClass.PersonalCar });
                repo.AddComponent(car, new Fdp.Toolkit.Combat.Components.Health { Current = 180f, Max = 300f });
            }
            void Call() => p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)Fdp.Toolkit.Squad.Command.RequestKind.TrafficAccident, At = Blast, Wia = 1,
            });
            Call();
            p.Ticks(3);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.TrafficAccident, Incident(p).Kind);
            p.Ticks(6);   // nothing is asked of the scene plan: the wrecks say where to stand

            var toPolice = RunTo(p, police);
            var toAmbulance = RunTo(p, ambulance);
            Near(toAmbulance.Stand, toAmbulance.Rvp, "no rendezvous outside");
            Assert.Equal((1, 1), (toPolice.CalledIn, toAmbulance.CalledIn));
            Near(Blast + new Vector3(-7f - IncidentScene.AccidentStandM, 0f, 0f), toPolice.Stand, "police: before the rear car");
            Near(Blast + new Vector3(2f + IncidentScene.AccidentStandM, 0f, 0f), toAmbulance.Stand, "ambulance: past the front car");
            Assert.Equal(0, p.OrdersTo(policeGroup, BehaviorNames.CloseLane));   // still far away

            Running(p, ambulance, BehaviorNames.EmergencyRun);
            Running(p, police, BehaviorNames.EmergencyRun);
            Drive(p, police, toPolice.Stand);
            p.Ticks(6);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            // ⭐ the ambulance's crew get out where it first STANDS beside the wrecks, 10 m to their side and 19 m short of its stand (📐 driving on to the stand cost the hurt man his life)
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            var medic = repo.CreateEntity();
            var crew = new PassengerBuffer { Count = 1 };
            crew.Passengers[0] = medic;
            repo.AddComponent(ambulance, crew);
            Drive(p, ambulance, Blast + new Vector3(0f, 25f, 0f));
            p.Ticks(3);
            Assert.Equal(0, p.OrdersTo(medic, BehaviorNames.MedicalResponse));   // still in the queue
            Drive(p, ambulance, Blast + new Vector3(0f, 10f, 0f));
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(medic, BehaviorNames.MedicalResponse));
            Assert.Equal((1, 0), (p.OrdersTo(policeGroup, BehaviorNames.CloseLane), p.OrdersTo(policeGroup, BehaviorNames.SecureScene)));
            Assert.Equal(0, Requests());
            Call();
            p.Ticks(4);
            Assert.Equal(0, Requests());   // the same accident: nobody more is asked for
            Assert.Equal((1, 1), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), p.OrdersTo(police, BehaviorNames.EmergencyRun)));
            Assert.Equal(0, p.OrdersTo(news, BehaviorNames.StationLaunch));   // nobody watches it from the air
            int Requests() => repo.GetComponentRO<Fdp.Toolkit.Squad.Command.CommandPicture>(p.S.Commander).Requests.Count;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13375</c> (D6) — "I am holding a man": ONE police car, straight to its stand; no ambulance, no cordon, no helicopter; work starts with the car on scene.
        /// A plain Police call stays a Major incident; no call, no incident and no orders. 🔴 Red-proofs (compiling): <c>KindOf</c> answering Major ⇒ a helicopter is
        /// launched / the police secure the scene · SuspectHeld not split ⇒ no police request.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.SuspectHeld, Fdp.Toolkit.Squad.Command.IncidentKind.Arrest, BehaviorNames.Arrest, false)]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.ArmedMan, Fdp.Toolkit.Squad.Command.IncidentKind.ArmedMan, BehaviorNames.Arrest, false)]   // ⭐ CE-13381 — a man with a gun: the same small call, and the officer hunts for him
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Theft, Fdp.Toolkit.Squad.Command.IncidentKind.Theft, BehaviorNames.Arrest, false)]   // ⭐ CE-13396 — a theft: they look for him
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, Fdp.Toolkit.Squad.Command.IncidentKind.Disturbance, BehaviorNames.BreakUpFight, false)]   // ⭐ CE-13378 — two men fighting
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, Fdp.Toolkit.Squad.Command.IncidentKind.Disturbance, BehaviorNames.BreakUpFight, true)]   // ⭐ CE-13378 — the PATROL car alone, no group round it: it works the job by itself. 🔴 Red-proof: IncidentMachine asking VehicleOf
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.DangerousAnimal, Fdp.Toolkit.Squad.Command.IncidentKind.DangerousAnimal, BehaviorNames.AnimalControl, false)]   // ⭐ CE-13379 — an animal attacks people
        public void CE13375_AHeldSuspect_IsASmallIncident_ForThePoliceAlone(Fdp.Toolkit.Squad.Command.RequestKind call, Fdp.Toolkit.Squad.Command.IncidentKind kind, string job, bool alone)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (ambulanceGroup, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var repo = p.S.Repo;
            Entity policeGroup, police;
            if (!alone) (policeGroup, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            else
            {
                police = policeGroup = repo.CreateEntity();
                repo.AddComponent(police, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)CallPoliceCar });
                repo.AddComponent(police, new SimTransform { Position = new Vector3(0f, 300f, 0f), Rotation = System.Numerics.Quaternion.Identity });
                if (!repo.IsComponentTypeRegistered<BehaviorState>()) repo.RegisterComponent<BehaviorState>();
                repo.AddComponent(police, new BehaviorState { Origin = BehaviorOrigin.Superior, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.CityPatrol) });
                Join(p, police);
            }
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var news = Station(p, CallNewsStation, CallNewsHeli, new Vector3(0f, 500f, 0f));
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            if (!repo.IsComponentTypeRegistered<CarrierSeats>()) repo.RegisterComponent<CarrierSeats>();
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>()) repo.RegisterComponent<IsEmbarkedTag>();
            Entity officer = repo.CreateEntity(), driver = repo.CreateEntity();
            var seats = new CarrierSeats { SeatCount = 2 };
            seats.Roles[0] = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger;
            seats.Roles[1] = Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
            var crew = new PassengerBuffer { Count = 2 };
            crew.Passengers[0] = officer;
            crew.Passengers[1] = driver;
            repo.AddComponent(officer, new IsEmbarkedTag { VehicleEntity = police, Seat = 0 });
            repo.AddComponent(driver, new IsEmbarkedTag { VehicleEntity = police, Seat = 1 });
            repo.AddComponent(police, seats);
            repo.AddComponent(police, crew);
            p.Ticks(8);
            Assert.False(repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.Command.IncidentBook>() && repo.HasComponent<Fdp.Toolkit.Squad.Command.IncidentBook>(p.S.Commander));
            Assert.Equal((0, 0), (p.OrdersTo(police, BehaviorNames.EmergencyRun), p.OrdersTo(ambulance, BehaviorNames.EmergencyRun)));

            Ask(p, call, Blast);
            p.Ticks(12);
            Assert.Equal(kind, Incident(p).Kind);
            p.S.Pause(60.0);
            p.Ticks(8);
            var toPolice = RunTo(p, police);
            Near(toPolice.Stand, toPolice.Rvp, "no rendezvous outside");
            Assert.Equal((1, 0), (toPolice.WaitsForCrew, toPolice.HoldsStand));   // step 6: it leaves with its officer and the prisoner
            Running(p, police, BehaviorNames.EmergencyRun);
            Assert.Equal(0, p.OrdersTo(officer, job));   // still driving
            Drive(p, police, toPolice.Stand + new Vector3(0f, 30f, 0f));
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            Assert.Equal(0, p.OrdersTo(officer, job));   // on scene, 30 m short of its stand
            Drive(p, police, toPolice.Stand);
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            p.Ticks(4);
            Assert.Equal((1, 0), (p.OrdersTo(officer, job), p.OrdersTo(driver, job)));   // step 8: once, not the driver
            foreach (var o in p.S.Orders) if (o.Entity.Equals(officer) && o.IntentId == BehaviorNames.Arrest) Assert.Equal(kind is Fdp.Toolkit.Squad.Command.IncidentKind.ArmedMan or Fdp.Toolkit.Squad.Command.IncidentKind.Theft, o.JsonParams.Contains("\"hunt\":true"));
            Assert.Equal((0, 0), (p.OrdersTo(policeGroup, BehaviorNames.SecureScene), p.OrdersTo(policeGroup, BehaviorNames.CloseLane)));
            Assert.Equal((0, 0, 0), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), p.OrdersTo(ambulanceGroup, BehaviorNames.MedicalResponse), p.OrdersTo(news, BehaviorNames.StationLaunch)));

            var other = Headquarters();
            EmergencyTypes(other);
            Responder(other, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(other, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            other.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.Major, Incident(other).Kind);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13465</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — the officer reports a LARGE animal: his car is told to follow it, once; the police station holding a marksman's helicopter launches
        /// IT (⛔ not the police helicopter), and it is sent to hunt, once, to where the animal is now; nobody watches the incident from the air. Over: the car goes home from wherever it followed it to, and the shots phoned in two
        /// minutes later are nobody's new incident. A small dog brings none of it. 🔴 Red-proofs: the service taken for the police's ⇒ the police helicopter flies · the following car sent home only from a stand ⇒ it stays ·
        /// the animal's incident kept 60 s ⇒ a major incident.
        /// </summary>
        [Fact]
        public void CE13465_ALargeAnimal_TheCarFollowsIt_TheMarksmansHelicopterIsSent_AndEverybodyGoesHome()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            if (!repo.IsComponentTypeRegistered<IsEmbarkedTag>()) repo.RegisterComponent<IsEmbarkedTag>();
            var station = Station(p, CallPoliceStation, CallPoliceHeli, new Vector3(0f, 700f, 0f));
            repo.SetComponent(station, Fdp.Toolkit.Motion.DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            { Entries = new() { new() { Type = CallPoliceHeli, Count = 1 }, new() { Type = CallMarksman, Count = 1 } } }));
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var officer = repo.CreateEntity();
            repo.AddComponent(officer, new IsEmbarkedTag { VehicleEntity = car });
            var crew = new PassengerBuffer { Count = 1 };
            crew.Passengers[0] = officer;
            repo.AddComponent(car, crew);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.DangerousAnimal, Blast);
            SceneTimesOut(p);
            Running(p, car, BehaviorNames.EmergencyRun);
            Drive(p, car, RunTo(p, car).Stand);
            p.Ticks(8);
            Assert.Equal((1, 0, 0), (p.OrdersTo(officer, BehaviorNames.AnimalControl), p.OrdersTo(car, BehaviorNames.FollowAnimal), p.OrdersTo(station, BehaviorNames.StationLaunch)));
            Running(p, officer, BehaviorNames.AnimalControl);

            var now = Blast + new Vector3(80f, 0f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.LargeAnimal, now);
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(car, BehaviorNames.FollowAnimal), p.OrdersTo(station, BehaviorNames.StationLaunch)));
            Assert.Equal(CallMarksman, LaunchOrderTo(p, station).Type);
            Running(p, car, BehaviorNames.FollowAnimal);
            var heli = EmergencyGroup(p, CallMarksman);
            repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            repo.AddComponent(heli, new SimTransform { Position = new Vector3(0f, 700f, 10f), Rotation = System.Numerics.Quaternion.Identity });
            p.Ticks(4);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.LargeAnimal, now + new Vector3(5f, 0f, 0f));   // he says it again and again
            p.Ticks(8);
            Assert.Equal((1, 1, 0), (p.OrdersTo(heli, BehaviorNames.AnimalHuntFromAir), p.OrdersTo(car, BehaviorNames.FollowAnimal), p.OrdersTo(heli, BehaviorNames.WatchOrbit)));
            var hunt = System.Text.Json.JsonSerializer.Deserialize<AnimalHuntFromAirParamsJsonDto>(p.S.Orders.Last(o => o.Entity.Equals(heli)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Near(now, hunt.Scene, "to where it is now");
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.DangerousAnimal, Incident(p).Kind);

            var followedTo = Blast + new Vector3(260f, 40f, 0f);
            Drive(p, car, followedTo);
            repo.SetComponent(officer, new BehaviorState { Origin = BehaviorOrigin.Superior });   // it is down
            repo.SetComponent(car, new BehaviorState { Origin = BehaviorOrigin.Superior });
            int runs = p.OrdersTo(car, BehaviorNames.EmergencyRun);
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(runs + 1, p.OrdersTo(car, BehaviorNames.EmergencyRun));
            Near(followedTo, RunTo(p, car).Stand, "home from where it is");
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closed, Incident(p).State);

            After(p, 120.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ShotsFired, now);
            p.Ticks(8);
            for (int i = 0; i < Fdp.Toolkit.Squad.Command.IncidentBook.Capacity; i++) Assert.NotEqual(Fdp.Toolkit.Squad.Command.IncidentKind.Major, Book(p).Slots[i].State == Fdp.Toolkit.Squad.Command.IncidentState.None ? Fdp.Toolkit.Squad.Command.IncidentKind.DangerousAnimal : Book(p).Slots[i].Kind);
        }

        /// <summary>⭐⭐ <c>CE-13379</c> — shots heard where the HQ's own officer deals with a dangerous animal are HIS: no armed team, no major incident; heard far away they are somebody else's.
        /// 🔴 Red-proof: <c>AreItsOwnShots</c> false ⇒ Major, and a second launch (📐 s6-buffalo: his car left without him).</summary>
        [Theory]
        [InlineData(0f, false)]
        [InlineData(900f, true)]
        public void CE13379_ShotsAtADangerousAnimal_AreThePolicesOwn(float away, bool major)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var station = Station(p, CallPoliceStation, CallArmed, new Vector3(0f, 1300f, 0f));
            var (_, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.DangerousAnimal, Blast);
            SceneTimesOut(p);
            Drive(p, police, RunTo(p, police).Stand);
            p.Ticks(8);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentKind.DangerousAnimal, Fdp.Toolkit.Squad.Command.IncidentState.Working), (Incident(p).Kind, Incident(p).State));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ShotsFired, Blast + new Vector3(away, 0f, 0f));
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.DangerousAnimal, Incident(p).Kind);
            // ⭐ CE-13432 — somebody else's shots, far away, are ANOTHER incident (a major one); the animal's stays small
            var other = Book(p).Slots[1];
            Assert.Equal(major, other.State != Fdp.Toolkit.Squad.Command.IncidentState.None);
            if (major) Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentKind.Major, other.Kind);
            Assert.Equal(major ? 1 : 0, p.OrdersTo(station, BehaviorNames.StationLaunch));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13391</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — "a man with a gun", then "they are shooting": the small call grows into a major one that has to be secured AGAIN; the police
        /// station launches its armed vehicle for it once, never its patrol car's way; the team's group is ordered <c>ArmedResponse</c> once its car stands; the ambulance waits outside until the TEAM (⛔ not the
        /// patrol) reports the scene secure. 🔴 Red-proofs (compiling): <c>FirstShots</c> always true ⇒ a second team · the state not taken back ⇒ Working while they shoot · the armed branch of the machine gone
        /// ⇒ the patrol's report lets the ambulance in.
        /// </summary>
        [Fact]
        public void CE13391_ShotsFired_BringTheArmedTeam_AndNobodyWorksBeforeItHasTheScene()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var station = Station(p, CallPoliceStation, CallArmed, new Vector3(0f, 1300f, 0f));
            var (policeGroup, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ArmedMan, Blast);
            SceneTimesOut(p);
            Drive(p, police, RunTo(p, police).Stand);
            p.Ticks(8);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentKind.ArmedMan, Fdp.Toolkit.Squad.Command.IncidentState.Working), (Incident(p).Kind, Incident(p).State));
            Assert.Equal(0, p.OrdersTo(station, BehaviorNames.StationLaunch));   // a man with a gun is the patrol's

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ShotsFired, Blast);
            p.Ticks(8);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentKind.Major, 1), (Incident(p).Kind, (int)Incident(p).ShotsFired));
            Assert.True(Incident(p).State < Fdp.Toolkit.Squad.Command.IncidentState.Working, $"{Incident(p).State}");
            Assert.Equal(CallArmed, LaunchOrderTo(p, station).Type);

            var (team, car) = Responder(p, CallArmed, new Vector3(0f, 1290f, 0f));
            Assert.Equal(SupportAsset.ArmedResponse, SupportCommandBehavior.KindOf(p.S.Repo, team));
            p.S.Pause(60.0);
            p.Ticks(8);
            var run = RunTo(p, car);
            Assert.Equal((1, 1, 0), (run.CalledIn, run.WaitsForCrew, run.HoldsStand));
            Running(p, car, BehaviorNames.EmergencyRun);
            Assert.Equal(0, p.OrdersTo(team, BehaviorNames.ArmedResponse));   // still driving
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ShotsFired, Blast);   // everybody calls
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(station, BehaviorNames.StationLaunch));
            Drive(p, car, run.Stand);
            p.Ticks(12);
            Assert.Equal((1, 0), (p.OrdersTo(team, BehaviorNames.ArmedResponse), p.OrdersTo(policeGroup, BehaviorNames.ArmedResponse)));

            void Secure(Entity who)
            {
                p.Report(who, new Fdp.Toolkit.Squad.Command.CommandReport { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure });
                p.Ticks(4);
            }
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, Incident(p).State);
            Secure(policeGroup);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, Incident(p).State);   // a cordon is no end to the shooting
            Secure(team);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Working, 1), (Incident(p).State, (int)Incident(p).Secure));
        }

        /// <summary>⭐ <c>CE-13391</c> — where the armed team leaves its car: at the free place nearest to where it comes from, on that side of the danger and not too near it; else nowhere (it stays at a waiting place).
        /// 🔴 Red-proofs (compiling): the side not asked ⇒ it drives past the gang to the far place · the distance not asked ⇒ 10 m from them.</summary>
        [Fact]
        public void CE13391_TheTeamsCar_StopsOnItsOwnSide_AndNotTooNear()
        {
            var places = new Fdp.Toolkit.Squad.Command.IncidentPlaces();
            foreach (float x in new[] { 10f, -50f, 48f }) Assert.True(places.Add(new Vector3(x, 0f, 0f), Fdp.Toolkit.Squad.Command.IncidentPlaces.Any, 0f));
            var home = new Vector3(200f, 0f, 0f);
            Assert.Equal(0, places.Take(7, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police));   // it held the place 10 m off
            Assert.Equal(2, places.TakeThisSide(7, Vector3.Zero, 35f, home));
            Assert.Equal((2, 0), (places.HeldBy(7), places.Holder[0]));
            Assert.Equal(2, places.TakeThisSide(7, Vector3.Zero, 35f, home));   // and keeps it
            Assert.Equal(-1, places.TakeThisSide(8, Vector3.Zero, 35f, home));   // the far side is never taken
            places.Release(7);
            Assert.Equal(-1, places.HeldBy(7));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13391</c> — the team at the scene: while an armed man is remembered near it they hold and report nothing; one remembered further on is gone after, to where he was LAST SEEN; after the quiet time the scene
        /// is reported secure, once. 🔴 Red-proofs (compiling): the quiet time not asked ⇒ reported while they fight · the follow dropped ⇒ they stay where they are.
        /// </summary>
        [Fact]
        public void CE13391_TheTeam_HoldsTheScene_GoesAfterWhoIsLeft_AndReportsItWhenItIsQuiet()
        {
            var s = new Squad(members: 4);
            var p = new ArmedResponseBehavior.ArmedResponseParams { Scene = Vector3.Zero, QuietSeconds = 25f };
            var st = new ArmedResponseBehavior.ArmedResponseState { Phase = (byte)ArmedResponseBehavior.Phase.Hold };
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(0f, 5f, 0f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(0f, 5f, 0f), reporters: 1);
            double now = 100.0;
            void Tick(double seconds) { now += seconds; s.Repo.SetSingletonUnmanaged(new GlobalTime { TotalTime = now, DeltaTime = 0.1f, TimeScale = 1f }); Assert.Equal(Fbt.NodeStatus.Running, ArmedResponseBehavior.Tick(ref p, ref st, s.Commander, s.Repo)); }
            Tick(0.1); Tick(40.0);
            Assert.Equal((ArmedResponseBehavior.Phase.Hold, 0), ((ArmedResponseBehavior.Phase)st.Phase, (int)st.Reported));   // beside them: fought from here

            s.ClearPool();
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 1);
            Tick(0.1);
            Assert.Equal((ArmedResponseBehavior.Phase.Close, 1), ((ArmedResponseBehavior.Phase)st.Phase, (int)st.Followed));
            Assert.Equal(new Vector3(0f, 60f, 0f), st.Play.Order.Objective);

            st.Phase = (byte)ArmedResponseBehavior.Phase.Hold;
            s.ClearPool();
            Tick(10.0);
            Assert.Equal(0, (int)st.Reported);
            Tick(20.0);
            Assert.Equal(1, (int)st.Reported);
        }

        /// <summary>⭐ <c>CE-13391</c> — a squad's target pick never takes a NEUTRAL: the pool holds everybody its men see. 🔴 Red-proof: drop the skip ⇒ the passer-by is picked.</summary>
        [Fact]
        public void CE13391_ASquadsTargetPick_NeverTakesANeutral()
        {
            var s = new Squad(members: 2);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Core.EntityInfo>()) s.Repo.RegisterComponent<Fdp.Core.EntityInfo>();
            var es = s.PoolMany(2, new Vector3(0f, 60f, 0f));   // es[0] scores higher
            void Side(Entity e, Fdp.Core.ForceId f) { if (s.Repo.HasComponent<Fdp.Core.EntityInfo>(e)) s.Repo.SetComponent(e, new Fdp.Core.EntityInfo { ForceId = f }); else s.Repo.AddComponent(e, new Fdp.Core.EntityInfo { ForceId = f }); }
            Side(es[0], Fdp.Core.ForceId.Neutral);
            Side(es[1], Fdp.Core.ForceId.Hostile);
            var roster = s.Repo.GetComponentRO<Fdp.Core.CommandHierarchy.UnitRoster>(s.Commander);
            var ctx = new SquadPlayContext(s.Repo, s.Commander, 0d, in roster);
            Assert.True(SquadManeuverRunner.TopContact(in ctx, 0, out var top));
            Assert.Equal((long)es[1].PackedValue, top.EntityId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13355</c> (§3 <i>HQ -&gt;&gt; Amb: MedicalResponse</i>, §21.8) — once the incident is Working and the ambulance stands at its stand, EVERY
        /// live rider of it (seat 0 and the driver's seat 4 — a slot is a seat, never compacted) is ordered <c>MedicalResponse</c> round the incident
        /// point with HIS OWN ambulance as the vehicle, ONCE; nobody before it is on its stand. 🔴 Red-proofs (compiling): <c>OrderMedics</c> not called ⇒
        /// no order · the rider loop to <c>Count</c> ⇒ the seat-4 man gets none · the once-check dropped ⇒ an order every tick.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]   // ⭐ CE-13371 — its run ended 20 m short, held for good. 🔴 Red-proofs: the stopped half dropped ⇒ no order; StoppedSeconds 0 ⇒ ordered while its move is only between two tries
        public void CE13355_AtItsStand_TheAmbulancesCrew_AreOrderedToWorkTheScene_WithTheirOwnAmbulance_Once(bool heldShort)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Station(p, CallHospital, CallAmbulance, new Vector3(0f, 100f, 0f));
            var (_, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            var (policeGroup, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            Entity medic = repo.CreateEntity(), driver = repo.CreateEntity();
            var crew = new PassengerBuffer { Count = 2 };
            crew.Passengers[0] = medic;
            crew.Passengers[4] = driver;   // ⭐ the driver's seat, after the passenger seats
            repo.AddComponent(ambulance, crew);

            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(3);
            var ambulanceStand = Blast + new Vector3(-20f, 0f, 0f);
            AnswerScene(p, IncidentScene.RendezvousSite, new Vector3(0f, 750f, 0f));
            AnswerScene(p, IncidentScene.PoliceStandSite, Blast + new Vector3(10f, 0f, 0f));
            p.Ticks(3);
            AnswerScene(p, IncidentScene.AmbulanceStandSite, ambulanceStand);
            p.Ticks(4);
            Drive(p, police, Blast);
            p.Ticks(4);
            p.Report(policeGroup, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
            });
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            Assert.Equal((0, 0), (p.OrdersTo(medic, BehaviorNames.MedicalResponse), p.OrdersTo(driver, BehaviorNames.MedicalResponse)));   // not on its stand yet
            // ⭐ CE-15046 — the police car STAYS on its stand (📐 it drove home the tick it arrived, its officers aboard); an ambulance waits for its casualty instead
            var runs = p.S.Orders.Where(o => o.IntentId == BehaviorNames.EmergencyRun)
                .Select(o => (o.Entity, Run: System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.EmergencyRunOrder>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed))).ToList();
            Assert.Equal(1, (int)runs.Last(r => r.Entity.Equals(police)).Run.HoldsStand);
            Assert.Equal(0, (int)runs.Last(r => r.Entity.Equals(ambulance)).Run.HoldsStand);

            Running(p, ambulance, BehaviorNames.EmergencyRun);   // ⭐ CE-13432 S3 — on its run still: an ambulance nothing is ordered of closes the incident
            Drive(p, ambulance, heldShort ? ambulanceStand + new Vector3(-20f, 0f, 0f) : ambulanceStand);
            if (heldShort)
            {
                if (!repo.IsComponentTypeRegistered<NavigationIntent>()) repo.RegisterComponent<NavigationIntent>();
                repo.AddComponent(ambulance, new NavigationIntent { Mode = NavigationMode.DirectPoint });
                p.S.Pause(2f * IncidentScene.StoppedSeconds); p.Ticks(4);
                Assert.Equal(0, p.OrdersTo(medic, BehaviorNames.MedicalResponse));   // still driving
                repo.SetComponent(ambulance, new NavigationIntent { Mode = NavigationMode.None });
                p.Ticks(4);
                Assert.Equal(0, p.OrdersTo(medic, BehaviorNames.MedicalResponse));   // only between two tries, for all the HQ knows
                p.S.Pause(IncidentScene.StoppedSeconds);
            }
            p.Ticks(4);
            Assert.Equal((1, 1), (p.OrdersTo(medic, BehaviorNames.MedicalResponse), p.OrdersTo(driver, BehaviorNames.MedicalResponse)));
            var order = System.Text.Json.JsonSerializer.Deserialize<MedicalResponseParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(driver) && o.IntentId == BehaviorNames.MedicalResponse).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(NetId(p, ambulance), order.Vehicle.Ref.NetworkId);   // ⭐ his OWN ambulance
            Near(Blast, order.Scene, "the incident point");
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(medic, BehaviorNames.MedicalResponse), p.OrdersTo(driver, BehaviorNames.MedicalResponse)));   // once
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> §21.6 — the scene plan never answers: after <c>SceneWaitSeconds</c> the rendezvous and the stand are the incident point and the
        /// run goes. 🔴 Red-proof (compiles): the give-up dropped ⇒ no run at all.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> §21.6 — an EMPTY rendezvous answer (no road in the band) is asked again with a smaller ring, and the next answer is the
        /// rendezvous — never the blast point. 🔴 Red-proof (compiles): the re-ask dropped ⇒ the empty answer makes the incident point the rendezvous
        /// (📌 ir-command-handover: ring 150 on living-town answered nothing and the ambulance staged 30 m from the bomb).
        /// </summary>
        [Fact]
        public void CE13315_AnEmptyRendezvousAnswer_IsAskedAgainWithASmallerRing()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            var repo = p.S.Repo;
            var first = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(repo, p.S.Commander, IncidentScene.RendezvousSite);
            float ring0 = repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(first).SearchRadius;
            AnswerScene(p, IncidentScene.RendezvousSite);                                   // answered, nothing in it
            p.Ticks(3);
            var again = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(repo, p.S.Commander, IncidentScene.RendezvousSite);
            Assert.False(again.IsNull, "asked again");
            Assert.True(repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(again).SearchRadius < ring0 - 1f, "with a smaller ring");
            var rvp = Blast + new Vector3(0f, -90f, 0f);
            AnswerScene(p, IncidentScene.RendezvousSite, rvp);
            AnswerScene(p, IncidentScene.PoliceStandSite, Blast + new Vector3(10f, 0f, 0f));
            p.Ticks(3);
            AnswerScene(p, IncidentScene.AmbulanceStandSite, Blast + new Vector3(-20f, 0f, 0f));
            p.Ticks(4);
            Near(rvp, RunTo(p, police).Rvp, "rvp");
        }

        [Fact]
        public void CE13315_NoScenePlanAnswer_TheIncidentPointStandsIn()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            p.S.Pause(SupportCommandBehavior.DefaultSceneWaitSeconds - 2.0);
            p.Ticks(3);
            Assert.Equal(0, p.OrdersTo(police, BehaviorNames.EmergencyRun));
            p.S.Pause(2.5);
            p.Ticks(4);
            var order = RunTo(p, police);
            Near(Blast, order.Rvp, "rvp");
            Near(Blast, order.Stand, "stand");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> — an incident with only an ambulance (staged at the rendezvous, never on scene) still reaches Working after the no-police time,
        /// and the ambulance is called in; with police in the roster, or a police station just ordered to launch, it keeps waiting.
        /// 🔴 Red-proof (compiles): the Dispatched → Working edge dropped ⇒ Dispatched for ever.
        /// </summary>
        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void CE13315_WithNoPoliceAtAll_TheStagedAmbulanceIsCalledIn(bool policeInRoster, bool policeLaunching)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, ambulance) = Responder(p, CallAmbulance, new Vector3(0f, 200f, 0f));
            if (policeInRoster) Responder(p, CallPoliceCar, new Vector3(0f, 100f, 0f));   // never ordered, never on scene
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            p.Ticks(3);
            p.S.Pause(SupportCommandBehavior.DefaultSceneWaitSeconds);
            p.Ticks(4);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Dispatched, 0), (Incident(p).State, RunTo(p, ambulance).CalledIn));
            Running(p, ambulance, BehaviorNames.EmergencyRun);

            p.S.Pause(SupportCommandBehavior.DefaultNoPoliceSeconds - 10.0);
            p.Ticks(4);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Dispatched, Incident(p).State);
            if (policeLaunching)   // a police call late in the wait: its station is ordered to launch, so police are on their way
            {
                Station(p, CallPoliceStation, CallPoliceCar, new Vector3(0f, 50f, 0f));
                Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
                p.Ticks(4);
            }
            p.S.Pause(11.0);
            p.Ticks(4);
            if (policeInRoster || policeLaunching)
            {
                Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Dispatched, Incident(p).State);
                return;
            }
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            Assert.Equal((2, 1), (p.OrdersTo(ambulance, BehaviorNames.EmergencyRun), RunTo(p, ambulance).CalledIn));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> §21.6 / <c>CE-13432</c> §21.5a D-2 — a call far from the incident is not this incident's: it is an incident of its own, with its own
        /// scene plan and run. 🔴 Red-proof (compiles): <c>SlotFor</c> takes any open slot ⇒ no run (the vehicle drives there on a plain move).
        /// </summary>
        [Fact]
        public void CE13315_ACallElsewhere_IsNotTheIncidents_ItGetsItsOwnRun()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Blast);
            p.Ticks(4);
            var (_, police) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var far = Blast + new Vector3(900f, 0f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, far);
            SceneTimesOut(p);
            Assert.Equal((0, 1), (p.OrdersTo(police, BehaviorNames.MoveToLocation), p.OrdersTo(police, BehaviorNames.EmergencyRun)));
            Near(far, RunTo(p, police).Stand, "to the far call");
            Assert.Equal(far, Book(p).Slots[1].Point);
        }

        // ── ⭐ CE-13432 S3 (§21.5a D-5) — an incident closes and its slot is reused ─────────────────────────────

        /// <summary>A police car on its stand at a called incident, securing it (no police report comes).</summary>
        private static (Platoon P, Entity Car) PoliceSecuring()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            SceneTimesOut(p);
            Running(p, car, BehaviorNames.EmergencyRun);
            Drive(p, car, RunTo(p, car).Stand);
            p.Ticks(8);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Securing, Incident(p).State);
            return (p, car);
        }

        private static void After(Platoon p, double seconds)
        {
            p.S.Pause(seconds);
            p.Ticks(4);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S3 — with nothing left to do it goes Closing, then Closed, and its slot is free 60 s later. 🔴 Red-proof (compiles): <c>Reuse</c> never
        /// frees ⇒ still Closed.
        /// </summary>
        [Fact]
        public void CE13432_S3_AnIncidentWhoseUnitsAreDone_Closes_AndItsSlotIsFreed()
        {
            var (p, _) = PoliceSecuring();
            After(p, SupportCommandBehavior.DefaultStandoffSeconds + 1.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closing, Incident(p).State);
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            var closed = Incident(p);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closed, closed.State);
            After(p, Fdp.Toolkit.Squad.Command.IncidentPicture.HoldSeconds - 10.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closed, Incident(p).State);   // kept for a review
            After(p, 11.0);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.None, 0), (Incident(p).State, (int)Incident(p).Id));
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S3 — a car holding its stand is sent home by its own run when the incident closes. 🔴 Red-proof (compiles): <c>DriveHome</c> never
        /// called ⇒ one run only.</summary>
        [Fact]
        public void CE13432_S3_AStandHolder_IsSentHomeOnClosing()
        {
            var (p, car) = PoliceSecuring();
            var stand = RunTo(p, car).Stand;
            Assert.Equal(1, (int)RunTo(p, car).HoldsStand);
            After(p, SupportCommandBehavior.DefaultStandoffSeconds + 1.0);
            var home = RunTo(p, car);
            Assert.Equal((2, 0, 1), (p.OrdersTo(car, BehaviorNames.EmergencyRun), (int)home.HoldsStand, (int)home.CalledIn));
            Near(stand, home.Stand, "it leaves from where it stands");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S3 — an officer still at his job keeps the incident Working, however long; once he is done it closes, and he is told to get back in.
        /// 🔴 Red-proof (compiles): the men's jobs not asked ⇒ it closes under him.
        /// </summary>
        [Fact]
        public void CE13432_S3_AUnitStillWorking_KeepsItWorking()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            Entity officer = repo.CreateEntity();
            var crew = new PassengerBuffer { Count = 1 };
            crew.Passengers[0] = officer;
            repo.AddComponent(car, crew);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, Blast);
            SceneTimesOut(p);
            Running(p, car, BehaviorNames.EmergencyRun);
            Drive(p, car, RunTo(p, car).Stand);
            p.Ticks(8);
            Assert.Equal(1, p.OrdersTo(officer, BehaviorNames.BreakUpFight));
            Running(p, officer, BehaviorNames.BreakUpFight);
            After(p, 600.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);

            repo.SetComponent(officer, new BehaviorState { Origin = BehaviorOrigin.Superior });   // his job is done
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closing, Incident(p).State);
            Assert.Equal(1, p.OrdersTo(officer, BehaviorNames.Embark));
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S3 — a car with a man in custody is still delivering him: the incident stays Working. 🔴 Red-proof (compiles): the custody test
        /// dropped ⇒ it closes and the car is ordered anew.</summary>
        [Fact]
        public void CE13432_S3_ACarWithAPrisoner_IsStillWorking()
        {
            var (p, car) = PoliceSecuring();
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<PassengerBuffer>()) repo.RegisterComponent<PassengerBuffer>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Custody>()) repo.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();
            Entity prisoner = repo.CreateEntity();
            repo.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Restrained = 1 });
            var aboard = new PassengerBuffer { Count = 1 };
            aboard.Passengers[0] = prisoner;
            repo.AddComponent(car, aboard);
            After(p, SupportCommandBehavior.DefaultStandoffSeconds + 1.0);
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Working, Incident(p).State);
            Assert.Equal(1, p.OrdersTo(car, BehaviorNames.EmergencyRun));
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S3 — a call where a closed incident was is a new incident with a new number. 🔴 Red-proof (compiles): <c>SlotFor</c> joins a closed
        /// slot ⇒ nothing opens.</summary>
        [Fact]
        public void CE13432_S3_ACallAtTheSamePlaceAfterClosed_OpensANewIncident()
        {
            var (p, _) = PoliceSecuring();
            After(p, SupportCommandBehavior.DefaultStandoffSeconds + 1.0);
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(Fdp.Toolkit.Squad.Command.IncidentState.Closed, Incident(p).State);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            p.Ticks(4);
            var book = Book(p);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Closed, 2), (book.Slots[0].State, (int)book.Slots[1].Id));
            Assert.NotEqual(Fdp.Toolkit.Squad.Command.IncidentState.None, book.Slots[1].State);
        }

        /// <summary>⭐⭐ <c>CE-13432</c> S3 — a closed incident's car is free for the next call while it is still on its way home. 🔴 Red-proof (compiles):
        /// <c>GoingHome</c> always false ⇒ it is busy and not sent.</summary>
        [Fact]
        public void CE13432_S3_AClosedIncidentsCar_IsPickedForTheNext()
        {
            var (p, car) = PoliceSecuring();
            After(p, SupportCommandBehavior.DefaultStandoffSeconds + 1.0);
            After(p, SupportCommandBehavior.OrderGraceSeconds + 1.0);
            Assert.Equal(2, p.OrdersTo(car, BehaviorNames.EmergencyRun));   // sent home, and still on that run
            var next = Blast + new Vector3(500f, 0f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, next);
            SceneTimesOut(p);
            Assert.Equal(3, p.OrdersTo(car, BehaviorNames.EmergencyRun));
            Near(next, RunTo(p, car).Stand, "to the next one");
        }

        // ── ⭐ CE-13432 S2 (§21.5a) — several incidents ─────────────────────────────────────────────────────────

        private static Fdp.Toolkit.Squad.Command.IncidentBook Book(Platoon p)
            => p.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.IncidentBook>(p.S.Commander);

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S2 (D-3) — the car one incident was sent is not picked for the next, though it is nearer and no longer busy. 🔴 Red-proof (compiles):
        /// <c>IncidentBook.HeldElsewhere</c> always false ⇒ the first car is ordered again and the second never.
        /// </summary>
        [Fact]
        public void CE13432_S2_AUnitOnOneIncident_IsNotPickedForTheOther()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, near) = Responder(p, CallPoliceCar, new Vector3(0f, 900f, 0f));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, Blast);
            SceneTimesOut(p);
            Assert.Equal(1, p.OrdersTo(near, BehaviorNames.EmergencyRun));

            var (_, farther) = Responder(p, CallPoliceCar, new Vector3(0f, 300f, 0f));
            p.S.Pause(SupportCommandBehavior.OrderGraceSeconds + 1.0);   // the first car is idle again
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.TrafficAccident, Blast + new Vector3(500f, 0f, 0f));
            SceneTimesOut(p);
            Assert.Equal((1, 1), (p.OrdersTo(near, BehaviorNames.EmergencyRun), p.OrdersTo(farther, BehaviorNames.EmergencyRun)));
            var book = Book(p);
            Assert.True(book.Slots[0].Holds(NetId(p, near)) && book.Slots[1].Holds(NetId(p, farther)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S2 (D-6) — one free car and two calls: the MAJOR incident's is served, though it came second. 🔴 Red-proof (compiles): the two passes
        /// of <c>Emergency</c> made one in call order ⇒ the fight takes the car.
        /// </summary>
        [Fact]
        public void CE13432_S2_AMajorIncidentIsServedFirst()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var bomb = Blast + new Vector3(500f, 0f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, Blast);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.ShotsFired, bomb);
            p.Ticks(4);
            var (_, car) = Responder(p, CallPoliceCar, new Vector3(0f, 900f, 0f));
            SceneTimesOut(p);
            var book = Book(p);
            Assert.True(book.Slots[1].Holds(NetId(p, car)), "the shooting has the car");
            Assert.False(book.Slots[0].Holds(NetId(p, car)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13432</c> S2 — an ObjectiveSecure a group reported BEFORE the call secures nothing of it. 🔴 Red-proof (compiles): <c>SecureSinceTheCall</c> asks the
        /// progress only ⇒ the new incident is secure and Working at once.
        /// </summary>
        [Fact]
        public void CE13432_S2_AnOldSecureReport_DoesNotSecureANewIncident()
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (group, _) = Responder(p, CallPoliceCar, Blast + new Vector3(30f, 0f, 0f));   // on scene, never at its stand: no cordon is ordered
            p.Report(group, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.ObjectiveSecure,
            });
            p.Ticks(4);
            p.S.Pause(5.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
            SceneTimesOut(p);
            p.Ticks(8);
            var incident = Incident(p);
            Assert.Equal((Fdp.Toolkit.Squad.Command.IncidentState.Securing, 0), (incident.State, (int)incident.Secure));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13451</c> — three witnesses of one small incident: one police car and one ambulance; a major incident keeps a car per call. 🔴 Red-proof
        /// (compiles): <c>PoliceOnTheWay</c> false ⇒ a second car at the fight.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Disturbance, 1)]
        [InlineData(Fdp.Toolkit.Squad.Command.RequestKind.Police, 2)]
        public void CE13451_ThreeWitnessesOfASmallIncident_BringOnePoliceCar(Fdp.Toolkit.Squad.Command.RequestKind first, int cars)
        {
            var p = Headquarters();
            EmergencyTypes(p);
            var (_, car1) = Responder(p, CallPoliceCar, new Vector3(0f, 900f, 0f));
            var (_, car2) = Responder(p, CallPoliceCar, new Vector3(0f, 800f, 0f));
            var (_, amb1) = Responder(p, CallAmbulance, new Vector3(0f, 900f, 0f));
            var (_, amb2) = Responder(p, CallAmbulance, new Vector3(0f, 800f, 0f));
            int Sent(Entity v) => p.OrdersTo(v, BehaviorNames.EmergencyRun);

            Ask(p, first, Blast);
            AskHurt(p, 1);
            SceneTimesOut(p);
            foreach (var v in new[] { car1, car2, amb1, amb2 }) if (Sent(v) > 0) Running(p, v, BehaviorNames.EmergencyRun);
            for (int witness = 2; witness <= 3; witness++)
            {
                Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Police, Blast);
                AskHurt(p, 1);
                p.Ticks(8);
                foreach (var v in new[] { car1, car2, amb1, amb2 }) if (Sent(v) > 0) Running(p, v, BehaviorNames.EmergencyRun);
            }
            Assert.Equal(cars, Sent(car1) + Sent(car2));
            if (first == Fdp.Toolkit.Squad.Command.RequestKind.Disturbance) Assert.Equal(1, Sent(amb1) + Sent(amb2));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5047</c> (Command Chain §8d, the Free/Busy gap; found on the Stechovice showcase) — an asset already on a FIRE MISSION it did
        /// not get from this HQ (the scenario's author gave the helicopter an attack) is not taken off it: the request goes to the battery. An asset
        /// on an authored PATROL (the plane's FollowRoute — uc-a10-zu23-dry, uc-urban-battle) is still the HQ's: the air-defence strike takes it.
        /// A ground unit on an authored ATTACK is not sent to reinforce (the request waits); on an authored CONVOY (a move) it is.
        /// ✅ Red-proof: <c>OnFireMission</c> always false ⇒ the helicopter is sent ⇒ red; true for any Superior task ⇒ the plane never strikes ⇒ red.
        /// </summary>
        [Fact]
        public void CE5047_AnAuthoredMission_KeepsItsAsset_AnAuthoredMove_DoesNot()
        {
            var p = Headquarters();
            Entity heli = p.S.Members[1], battery = p.S.Members[2], plane = p.S.Members[4];
            Running(p, heli, BehaviorNames.AirPlatformAttack);   // the author's attack, never ordered by this HQ
            Running(p, plane, BehaviorNames.FollowRoute);        // the author's patrol
            var mortar = new Vector3(0f, 1200f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, mortar);
            p.Ticks(4);
            Assert.Equal(0, p.OrdersTo(heli, BehaviorNames.AirArmedSearch));
            Assert.Equal(1, p.OrdersTo(battery, StrikeIntent));

            var sam = new Vector3(800f, 2000f, 0f);
            p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = sam, Count = 1, Size = Fdp.Toolkit.Squad.Command.ElementSize.Team,
                Equipment = Fdp.Toolkit.Squad.Command.ElementEquipment.AirDefence | Fdp.Toolkit.Squad.Command.ElementEquipment.Vehicle,
            });
            p.S.Pause(Hrot.AI.Behaviors.Brains.SupportCommandBehavior.SeadIntervalSeconds + 1.0);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, plane), sam) < 1f);

            // the ground unit (member 3): on an authored attack it is not taken to reinforce; on an authored convoy (a move) it is
            Entity ground = p.S.Members[3];
            Running(p, ground, BehaviorNames.PlatoonAttack);
            var at = new Vector3(50f, 400f, 0f);
            p.S.Pause(3.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Reinforce, at);
            p.Ticks(4);
            Assert.Equal(0, p.OrdersTo(ground, BehaviorNames.SquadDefend));
            Running(p, ground, BehaviorNames.PlatoonConvoy);
            p.S.Pause(3.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Reinforce, at);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(ground, BehaviorNames.SquadDefend));
        }

        /// <summary>⭐⭐ <c>CE-2312</c> (HQ-7) — Urban Battle beat 6: a ZU-23 reported 600 m from the mortar ⇒ the strike PLANE strikes the ZU-23
        /// first and the request WAITS (no helicopter into the air defence); once the ZU-23's report is old, the helicopter goes. ✅ Red-proofs:
        /// the air-defence test dropped ⇒ the helicopter at once · the wait dropped ⇒ the helicopter with the plane.</summary>
        [Fact]
        public void CE2312_AnAirDefenceNearThePoint_TheStrikePlaneHitsItFirst_AndTheHelicopterWaits()
        {
            var p = Headquarters();
            Entity heli = p.S.Members[1], plane = p.S.Members[4];
            var mortar = new Vector3(0f, 1200f, 0f);
            var zu = new Vector3(600f, 1200f, 0f);
            p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = zu, Count = 1, Size = Fdp.Toolkit.Squad.Command.ElementSize.Individual,
                Equipment = Fdp.Toolkit.Squad.Command.ElementEquipment.AirDefence | Fdp.Toolkit.Squad.Command.ElementEquipment.Vehicle,
            });
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, mortar);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, plane), zu) < 1f);
            Assert.Equal(0, p.OrdersTo(heli, BehaviorNames.AirArmedSearch));
            Assert.Single(Requests(PictureOf(p, p.S.Commander)));                       // waits
            Running(p, plane, BehaviorNames.AirPlatformStrike);
            p.S.Pause(Hrot.AI.Behaviors.Brains.SupportCommandBehavior.DefaultAirDefenceFreshSeconds + 1.0);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(heli, BehaviorNames.AirArmedSearch));
            Assert.Empty(Requests(PictureOf(p, p.S.Commander)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13143</c> (Airfields §12b R-4, S8) — a FireSupport with the helicopter and the battery busy ⇒ the strike plane bombs the point; while the plane goes home or is turned round, while it taxies, or with nothing left to drop the
        /// next request WAITS, and it is answered once the plane is ready. The helicopter still comes first. 🔴 Red-proof: <c>PlaneReady ⇒ true</c> ⇒ it is ordered off its turnaround ⇒ red.
        /// </summary>
        [Fact]
        public void CE13143_AStrikePlane_AnswersWhenNothingNearerIsFree_AndNeverFromItsTurnaround()
        {
            var p = Headquarters();
            var repo = p.S.Repo;
            Entity heli = p.S.Members[1], battery = p.S.Members[2], plane = p.S.Members[4];
            Running(p, heli, BehaviorNames.AirArmedSearch); Running(p, battery, BehaviorNames.AirPlatformStrike);
            var first = new Vector3(0f, 1200f, 0f); var second = new Vector3(900f, 1500f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, first);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, plane), first) < 1f);
            Assert.Equal(0, p.OrdersTo(battery, StrikeIntent));

            Running(p, plane, BehaviorNames.ReturnToBase);
            repo.GetComponentRW<BehaviorState>(plane).Origin = BehaviorOrigin.Sop;      // its own standing orders sent it home: nobody's order keeps it busy
            p.S.Pause(5.0);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, second);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));
            Assert.Single(Requests(PictureOf(p, p.S.Commander)));                       // it waits

            repo.GetComponentRW<BehaviorState>(plane).ActiveBehaviorHash = BehaviorIds.None;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationStatus>()) repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            if (!repo.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(plane)) repo.AddComponent(plane, new Fdp.Toolkit.Navigation.NavigationStatus());
            repo.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(plane).Phase = Fdp.Toolkit.Navigation.NavigationPhase.Taxiing;
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));

            repo.GetComponentRW<Fdp.Toolkit.Navigation.NavigationStatus>(plane).Phase = Fdp.Toolkit.Navigation.NavigationPhase.Landed;
            p.Ticks(4);
            Assert.Equal(2, p.OrdersTo(plane, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, plane), second) < 1f);
            Assert.Empty(Requests(PictureOf(p, p.S.Commander)));
        }

        /// <summary>⭐⭐ <c>CE-4617</c> (B-5, RS-7) — SEAD FIRST: a fresh air-defence SPOT with NO fire-support request ⇒ the free strike plane strikes it;
        /// with the plane busy the battery fires for effect on it. ✅ Red-proof: the SEAD rule dropped ⇒ no strike without a request.</summary>
        [Fact]
        public void CE4617_AFreshAirDefence_IsStruckFirst_WithoutARequest_ThePlaneThenTheBattery()
        {
            var p = Headquarters();
            Entity plane = p.S.Members[4], battery = p.S.Members[2];
            var sam = new Vector3(800f, 2000f, 0f);
            p.Report(p.S.Members[0], new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = sam, Count = 1, Size = Fdp.Toolkit.Squad.Command.ElementSize.Team,
                Equipment = Fdp.Toolkit.Squad.Command.ElementEquipment.AirDefence | Fdp.Toolkit.Squad.Command.ElementEquipment.Vehicle,
            });
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, plane), sam) < 1f);
            Running(p, plane, BehaviorNames.AirPlatformStrike);
            p.S.Pause(Hrot.AI.Behaviors.Brains.SupportCommandBehavior.SeadIntervalSeconds + 1.0);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(plane, StrikeIntent));   // busy: not twice
            Assert.Equal(1, p.OrdersTo(battery, StrikeIntent));
            Assert.True(Vector3.Distance(StrikePointOf(p, battery), sam) < 1f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-5, RS-7) — the side's direction finding end to end: an enemy radar radiating is NOT located before 30 s of
        /// continuous emission; then a SPOT (AirDefence, error ≤ 200 m) reaches the TOP commander's picture within 200 m of the radar, refining
        /// to 50 m, and <c>SupportCommand</c> strikes it with the plane; a radar that keeps switching off before 30 s is never located.
        /// ✅ Red-proofs (mutants): no 30 s clock ⇒ located at once ⇒ red; the side not compared ⇒ the HQ's own radar reported ⇒ red.
        /// ⭐ <c>CE-13044</c> (Trench_Fighting §11 R-1 / U-2) — the SAME direction finding locates an enemy JAMMER transmitting (<c>RadarMode.Jam</c>) after the same 30 s, as a
        /// CONTACT at its place (no equipment named — never air defence). 🔴 Red-proof: the jammer reported as air defence ⇒ two AirDefence elements ⇒ red.
        /// </summary>
        [Fact]
        public void CE4617_ARadarRadiating30s_IsLocated_ToTheTopCommander_AndStruck_ABurstingOneNever()
        {
            var p = Headquarters();
            var repo = p.S.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Radar.RadarEmission>()) repo.RegisterComponent<Fdp.Toolkit.Perception.Radar.RadarEmission>();
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            if (repo.HasComponent<EntityInfo>(p.S.Commander)) repo.GetComponentRW<EntityInfo>(p.S.Commander).ForceId = ForceId.Friend;
            else repo.AddComponent(p.S.Commander, new EntityInfo { ForceId = ForceId.Friend });
            Entity Radar(Vector3 at, ForceId side)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                repo.AddComponent(e, new EntityInfo { ForceId = side });
                return e;
            }
            var sam = new Vector3(1500f, 2500f, 0f);
            var enemy = Radar(sam, ForceId.Hostile);
            var bursting = Radar(new Vector3(-2000f, 2500f, 0f), ForceId.Hostile);
            var own = Radar(new Vector3(0f, -500f, 0f), ForceId.Friend);
            var locator = new Fdp.Toolkit.Squad.Command.EmitterLocatingSystem();
            double start = Fdp.Toolkit.Squad.Command.CommandPictureOps.Now(repo);
            Fdp.Toolkit.Perception.Radar.RadarEmissions.Set(repo, enemy, Fdp.Toolkit.Perception.Radar.RadarMode.Search, Entity.Null,
                Fdp.Toolkit.Perception.Radar.RadarEmitterClass.AirDefence, 8000f, start);
            Fdp.Toolkit.Perception.Radar.RadarEmissions.Set(repo, own, Fdp.Toolkit.Perception.Radar.RadarMode.Search, Entity.Null,
                Fdp.Toolkit.Perception.Radar.RadarEmitterClass.AirDefence, 8000f, start);
            var jammerAt = new Vector3(-600f, 1800f, 0f);   // ⭐ CE-13044 — an enemy hand jammer transmitting from the start
            var jammer = Radar(jammerAt, ForceId.Hostile);
            Fdp.Toolkit.Perception.Radar.RadarEmissions.Set(repo, jammer, Fdp.Toolkit.Perception.Radar.RadarMode.Jam, Entity.Null,
                Fdp.Toolkit.Perception.Radar.RadarEmitterClass.Jammer, 150f, start);

            Fdp.Toolkit.Squad.Command.ReportedElement[] AirDefence()
            {
                var picture = PictureOf(p, p.S.Commander);
                var list = new System.Collections.Generic.List<Fdp.Toolkit.Squad.Command.ReportedElement>();
                for (int i = 0; i < picture.Elements.Count; i++)
                    if ((picture.Elements.Items[i].Equipment & Fdp.Toolkit.Squad.Command.ElementEquipment.AirDefence) != 0) list.Add(picture.Elements.Items[i]);
                return list.ToArray();
            }
            double locatedAt = -1;
            for (int s = 1; s <= 100; s++)
            {
                p.S.Pause(1.0);
                double now = Fdp.Toolkit.Squad.Command.CommandPictureOps.Now(repo);
                // the bursting radar: 20 s on, 5 s off — never 30 s without a break
                var mode = (s % 25) < 20 ? Fdp.Toolkit.Perception.Radar.RadarMode.Search : Fdp.Toolkit.Perception.Radar.RadarMode.Off;
                Fdp.Toolkit.Perception.Radar.RadarEmissions.Set(repo, bursting, mode, Entity.Null, Fdp.Toolkit.Perception.Radar.RadarEmitterClass.AirDefence, 8000f, now);
                locator.Execute(repo, 1f);
                p.Ticks(1);
                if (locatedAt < 0 && AirDefence().Length > 0) locatedAt = now - start;
            }
            Assert.InRange(locatedAt, 29.5, 33.0);   // 30 s of continuous emission
            var elements = AirDefence();
            var located = Assert.Single(elements);   // the enemy SAM only: not the bursting one, not the HQ's own
            Assert.True(Vector2.Distance(new Vector2(located.At.X, located.At.Y), new Vector2(sam.X, sam.Y)) <= 100f, $"located {located.At}");
            Assert.Equal(Fdp.Toolkit.Squad.Command.EmitterLocatingSystem.BestRadiusM, located.Radius);   // refined after 90 s
            // ⭐ CE-13044 — the jammer: located by the same rule, as a contact at its place (no equipment)
            var picture = PictureOf(p, p.S.Commander);
            int contacts = 0;
            for (int i = 0; i < picture.Elements.Count; i++)
            {
                var el = picture.Elements.Items[i];
                if (Vector2.Distance(new Vector2(el.At.X, el.At.Y), new Vector2(jammerAt.X, jammerAt.Y)) > 100f) continue;
                contacts++;
                Assert.Equal(Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment, el.Equipment);
            }
            Assert.Equal(1, contacts);
            Assert.True(p.OrdersTo(p.S.Members[4], StrikeIntent) >= 1, "SEAD: the plane is sent on it");
            Assert.True(Vector3.Distance(StrikePointOf(p, p.S.Members[4]), new Vector3(sam.X, sam.Y, 0f)) <= 200f);
        }

        /// <summary>⭐ <c>CE-2312</c> (HQ-8) — a Reinforce request from the platoon: the squad held back is ordered to <c>SquadDefend</c> at the
        /// requester's point; never the requester itself. ✅ Red-proof: the requester not excluded ⇒ it is ordered to reinforce itself.</summary>
        [Fact]
        public void CE2312_Reinforce_SendsTheFreeGroundUnit_NotTheRequester_ToDefendThere()
        {
            var p = Headquarters();
            var at = new Vector3(50f, 400f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Reinforce, at);
            p.Ticks(4);
            Assert.Equal(0, p.OrdersTo(p.S.Members[0], BehaviorNames.SquadDefend));
            Assert.Equal(1, p.OrdersTo(p.S.Members[3], BehaviorNames.SquadDefend));
            Assert.Equal<Vector3>(at, DefendOrderTo(p, p.S.Members[3]).Position);
            Assert.Empty(Requests(PictureOf(p, p.S.Commander)));
        }

        // ── ⭐ CE-2442 D-2 — the HQ answers ENGINEERS (Minefields §13) ──────────────────────────────────────────────────────────

        /// <summary>The HQ's member 3 becomes an ENGINEER unit: its man on foot and a TKB 116 clearer (a tracked vehicle). A 40 × 40 m field at the
        /// origin; the requester (member 0) stands 50 m west of it.</summary>
        private static (Platoon P, Entity Clearer, Entity Man, Entity Field) EngineersHq()
        {
            var p = Headquarters();
            var repo = p.S.Repo;
            Entity engineers = p.S.Members[3];
            var clearer = repo.CreateEntity();
            repo.AddComponent(clearer, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Engineer_MineClearer });
            repo.AddComponent(clearer, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked });
            ref var roster = ref repo.GetComponentRW<UnitRoster>(engineers);
            var man = roster.SubordinateEntities[0];   // the unit's man on foot (Headquarters() gave it one)
            UnitRoster.Add(ref roster, clearer);
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Minefield>()) repo.RegisterComponent<Fdp.Toolkit.Terrain.Minefield>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            if (!repo.TryGetTable(typeof(Hrot.Map.Common.Components.EditablePolyline), out _)) repo.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
            var field = repo.CreateEntity();
            repo.AddComponent(field, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            repo.AddComponent(field, new Fdp.Toolkit.Terrain.Minefield { Type = Fdp.Toolkit.Terrain.MineType.AntiPersonnel, SpacingM = 4f });
            repo.AddComponent(field, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7442 });
            repo.SetManagedComponent(field, new Hrot.Map.Common.Components.EditablePolyline
            {
                Points = new[] { new Vector2(0f, 0f), new Vector2(40f, 0f), new Vector2(40f, 40f), new Vector2(0f, 40f) },
            });
            var requester = p.S.Members[0];
            var at = new SimTransform { Position = new Vector3(-50f, 20f, 0f), Rotation = Quaternion.Identity };
            if (repo.HasComponent<SimTransform>(requester)) repo.SetComponent(requester, at); else repo.AddComponent(requester, at);
            return (p, clearer, man, field);
        }

        /// <summary>⭐⭐ <c>CE-2442</c> D-2 (Minefields §13) — an Engineers request at a field's near side: the engineer unit (a clearer in its roster)
        /// is the asset — ⭐ its MAN recons the field the side does not know (ReconMinefield at the point, Mark), the request is answered; when his
        /// walk ends the UNIT breaches from the point to the far side along the requester's line (+5 m). Never a reinforcement, never the
        /// requester. ✅ Red-proof: the Engineers branch removed from <c>Command</c> ⇒ no recon, the request stays.</summary>
        [Fact]
        public void CE2442_Engineers_ReconTheUnknownField_ThenTheUnitBreachesAlongTheRequestersLine()
        {
            var (p, _, man, _) = EngineersHq();
            Entity engineers = p.S.Members[3];
            var near = new Vector3(-5f, 20f, 0f);
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Engineers, near);
            p.Ticks(4);
            Assert.Equal(1, p.OrdersTo(man, BehaviorNames.ReconMinefield));
            var recon = OrderTo<ReconMinefieldParamsJsonDto>(p, man, BehaviorNames.ReconMinefield);
            Assert.Equal(7442, recon.Field.Ref.NetworkId);
            Assert.Equal<Vector3>(near, recon.At);
            Assert.True(recon.Mark);
            Assert.Equal(0, p.OrdersTo(engineers, BehaviorNames.Breach));
            Assert.Equal(0, p.OrdersTo(engineers, BehaviorNames.SquadDefend));
            Assert.Empty(Requests(PictureOf(p, p.S.Commander)));

            p.S.Pause(3.0);   // his walk is over (his brain never took it here): the breach follows
            p.Ticks(2);
            Assert.Equal(1, p.OrdersTo(engineers, BehaviorNames.Breach));
            var breach = OrderTo<BreachParamsJsonDto>(p, engineers, BehaviorNames.Breach);
            Assert.Equal(7442, breach.Field.Ref.NetworkId);
            Assert.Equal<Vector3>(near, breach.Start.Local);
            Assert.InRange(breach.End.Local.X, 44.9f, 45.1f);   // the far edge (x 40) + 5 m along the requester's line (west → east)
            Assert.InRange(breach.End.Local.Y, 19.9f, 20.1f);
        }

        /// <summary>⭐ <c>CE-2442</c> D-2 — an engineer unit is not a ground unit: a Reinforce never takes it. ✅ Red-proof: <c>KindOf</c>'s engineer
        /// test removed ⇒ the engineers are sent to defend.</summary>
        [Fact]
        public void CE2442_AnEngineerUnit_IsNeverSentToReinforce()
        {
            var (p, _, _, _) = EngineersHq();
            Assert.Equal(SupportAsset.Engineers, SupportCommandBehavior.KindOf(p.S.Repo, p.S.Members[3]));
            Ask(p, Fdp.Toolkit.Squad.Command.RequestKind.Reinforce, new Vector3(50f, 400f, 0f));
            p.Ticks(4);
            Assert.Equal(0, p.OrdersTo(p.S.Members[3], BehaviorNames.SquadDefend));
        }

        // ── CE-2310 — what a platoon sends up for SUPPORT (Command Chain §8d HQ-3…HQ-5) ──────────────────────────────────────

        /// <summary>The platoon under a body-less HQ; its staff's composer runs each frame with the harness.</summary>
        private static (Platoon P, Entity Hq, Fdp.Toolkit.Squad.Command.StaffComposerSystem Composer) UnderHq(int squads = 2)
        {
            var p = new Platoon(squads);
            var hq = p.S.Repo.CreateEntity();
            p.S.Repo.AddComponent(hq, new UnitEntity());
            var roster = new UnitRoster();
            UnitRoster.Add(ref roster, p.S.Commander);
            p.S.Repo.AddComponent(hq, roster);
            if (p.S.Repo.HasComponent<UnitSubordinate>(p.S.Commander)) p.S.Repo.GetComponentRW<UnitSubordinate>(p.S.Commander).Commander = hq;
            else p.S.Repo.AddComponent(p.S.Commander, new UnitSubordinate { Commander = hq });
            return (p, hq, new Fdp.Toolkit.Squad.Command.StaffComposerSystem());
        }

        private static void Run(Platoon p, Fdp.Toolkit.Squad.Command.StaffComposerSystem composer, int ticks)
        {
            for (int i = 0; i < ticks; i++) { p.Tick(); composer.Execute(p.S.Repo, 0.016f); }
        }

        private static Fdp.Toolkit.Squad.Command.CommandPicture PictureOf(Platoon p, Entity unit)
            => p.S.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandPicture>(unit) ? p.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.CommandPicture>(unit) : default;

        private static void ReportFlagged(Platoon p, Entity from, Vector3 at, Fdp.Toolkit.Squad.Command.ElementEquipment flags)
            => p.Report(from, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Spot, At = at, Count = 1, Size = Fdp.Toolkit.Squad.Command.ElementSize.Individual, Equipment = flags,
            });

        /// <summary>⭐⭐ <c>CE-2310</c> (HQ-3, HQ-4) — a squad reports a mortar (IndirectFire) 1.2 km off: the platoon relays it up and asks its
        /// HQ for FIRE SUPPORT on it — once, however often the squad re-reports it; an AirDefence element is relayed too. ⭐ CE-4686 ① (HQ-3b, the
        /// user-authorised amendment): the rifle team is relayed now too, as a GROUND element (the platoon commands units, it has no eyes) — and
        /// fire support is still asked only on the mortar. ✅ Red-proofs: the ask's memory dropped ⇒ a second request · the IndirectFire test
        /// dropped from the ask ⇒ the ZU-23 is asked fire on too.</summary>
        [Fact]
        public void CE2310_APlatoonRelaysTheMortarAndTheAirDefence_AndAsksFireSupportOnTheMortar_Once()
        {
            var (p, hq, composer) = UnitsUnderHq();   // ⭐ CE-4686 — its members are squads (a platoon commands units)
            var mortar = new Vector3(0f, 1200f, 0f);
            ReportFlagged(p, p.Bravo, new Vector3(-300f, 200f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment);   // first in the picture
            ReportFlagged(p, p.Bravo, new Vector3(400f, 1300f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.AirDefence | Fdp.Toolkit.Squad.Command.ElementEquipment.Vehicle);
            ReportFlagged(p, p.Alpha, mortar, Fdp.Toolkit.Squad.Command.ElementEquipment.IndirectFire);
            Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            var pic = PictureOf(p, hq);
            Assert.Equal(3, pic.Elements.Count);                                       // the mortar, the ZU-23 — and (CE-4686 ①) the rifles as a ground element
            var request = Assert.Single(Requests(pic));
            Assert.Equal(Fdp.Toolkit.Squad.Command.RequestKind.FireSupport, request.Kind);
            Assert.True(Vector3.Distance(request.At, mortar) < 0.01f);
            for (int i = 0; i < 3; i++)
            {
                p.S.Pause(10.0);
                ReportFlagged(p, p.Alpha, mortar + new Vector3(20f, 0f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.IndirectFire);
                Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            }
            Assert.Single(Requests(PictureOf(p, hq)));                                 // once
            Assert.Equal(3, PictureOf(p, hq).Elements.Count);
        }

        private static Fdp.Toolkit.Squad.Command.PendingRequest[] Requests(in Fdp.Toolkit.Squad.Command.CommandPicture pic)
        {
            var list = new Fdp.Toolkit.Squad.Command.PendingRequest[pic.Requests.Count];
            for (int i = 0; i < list.Length; i++) list[i] = pic.Requests.Items[i];
            return list;
        }

        /// <summary>⭐ <c>CE-2310</c> (HQ-5) — a platoon down to one squad of three asks its HQ to be REINFORCED — only with an enemy element
        /// near, and once. ✅ Red-proofs: the strength test dropped ⇒ a full platoon asks · the contact test dropped ⇒ it asks with nothing near
        /// · the memory dropped ⇒ two requests.</summary>
        [Fact]
        public void CE2310_APlatoonDownToOneSquad_WithTheEnemyNear_AsksToBeReinforced_Once()
        {
            var (p, hq, composer) = UnderHq(squads: 3);
            ReportFlagged(p, p.Alpha, p.S.Repo.GetComponentRO<SimTransform>(p.Alpha).Position + new Vector3(0f, 150f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment);
            Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            Assert.Empty(Requests(PictureOf(p, hq)));                                  // at full strength: no ask
            p.S.Repo.DestroyEntity(p.Bravo);
            p.S.Repo.DestroyEntity(p.Charlie);
            p.S.Pause(40.0);                                                          // that element is old now: nothing near
            ReportFlagged(p, p.Alpha, p.S.Repo.GetComponentRO<SimTransform>(p.Alpha).Position + new Vector3(0f, 900f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment);
            Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            Assert.Empty(Requests(PictureOf(p, hq)));                                  // down, but the enemy 900 m off: no ask
            ReportFlagged(p, p.Alpha, p.S.Repo.GetComponentRO<SimTransform>(p.Alpha).Position + new Vector3(0f, 150f, 0f), Fdp.Toolkit.Squad.Command.ElementEquipment.NoEquipment);
            Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            var request = Assert.Single(Requests(PictureOf(p, hq)));
            Assert.Equal(Fdp.Toolkit.Squad.Command.RequestKind.Reinforce, request.Kind);
            p.S.Pause(20.0); Run(p, composer, 3); p.S.Pause(3.1); Run(p, composer, 3);
            Assert.Single(Requests(PictureOf(p, hq)));                                 // once
        }

        // ── CE-2305 — the request round trip, Casevac first (Command Chain §8c) ──────────────────────────────────────────────

        private static void Down(Squad s, Entity man, float health)
        {
            if (!s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>(man))
                s.Repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            if (s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(man))
                s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(man).Current = health;
            else s.Repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
        }

        /// <summary>A Casevac REQUEST from <paramref name="from"/> about <paramref name="man"/>.</summary>
        private static void AskCasevac(Platoon p, Entity from, Entity man)
            => p.Report(from, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Request, Subtype = (byte)Fdp.Toolkit.Squad.Command.RequestKind.Casevac, Count = 1,
            }, subject: man);

        private static int RecoverOrders(Platoon p, Entity squad) => p.OrdersTo(squad, BehaviorNames.SquadRecover);

        private static SquadRecoverParamsJsonDto RecoverOrderTo(Platoon p, Entity squad)
            => System.Text.Json.JsonSerializer.Deserialize<SquadRecoverParamsJsonDto>(
                   p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == BehaviorNames.SquadRecover).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static int Requests(Platoon p)
            => p.S.Repo.HasComponent<Fdp.Toolkit.Squad.Command.CommandPicture>(p.S.Commander)
                ? p.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.CommandPicture>(p.S.Commander).Requests.Count : 0;

        /// <summary>⭐⭐ <c>CE-2305</c> RQ-1, RQ-2, RQ-5 — a man DOWN and alive is asked for ONCE: after the report delay the platoon's picture
        /// holds one Casevac from the squad, naming him (his network id) at where he lies; a DEAD man is never asked for; frames later there is
        /// still one; the man back in the fight and down again is asked for again. ✅ Red-proofs: the asked bit ignored ⇒ a request every
        /// frame · the dead not excluded ⇒ two requests · the flush dropping the subject ⇒ SubjectNetId 0.</summary>
        [Fact]
        public void CE2305_RQ1_AManDown_IsAskedForOnce_NamingHim_TheDeadAreNot()
        {
            var c = new Chain(members: 4);
            var man = c.S.Members[1];
            Down(c.S, man, 25f);
            Down(c.S, c.S.Members[2], 0f);   // dead
            c.Ticks(3);
            Assert.Equal(0, c.Picture.Requests.Count);                                   // held for the delay
            c.S.Pause(3.1); c.Ticks(3);
            Assert.Equal(1, c.Picture.Requests.Count);
            var r = c.Picture.Requests.Items[0];
            Assert.Equal(Fdp.Toolkit.Squad.Command.RequestKind.Casevac, r.Kind);
            Assert.Equal(Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(c.S.Repo, man), r.SubjectNetId);
            Assert.Equal(Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(c.S.Repo, c.S.Commander), r.FromNetId);
            Assert.Equal<System.Numerics.Vector3>(c.S.Repo.GetComponentRO<SimTransform>(man).Position, r.At);
            c.Ticks(20); c.S.Pause(3.1); c.Ticks(3);
            Assert.Equal(1, c.Picture.Requests.Count);                                   // once
            Down(c.S, man, 90f); c.Ticks(2);                                             // back in the fight
            Down(c.S, man, 20f); c.Ticks(2); c.S.Pause(3.1); c.Ticks(3);
            Assert.Equal(2, c.Picture.Requests.Count);                                   // down again: asked again
        }

        /// <summary>⭐⭐ <c>CE-2305</c> RQ-3, RQ-4 — a Casevac reaches a defending platoon: the free reserve (Charlie) is ordered
        /// <c>SquadRecover</c> — the named man, to its own point, put down — and the request leaves the picture; while Charlie is out
        /// <c>KeepDefence</c> leaves it alone; its PROGRESS Set brings it back to its post. ✅ Red-proofs: the casevac mark not checked ⇒
        /// <c>KeepDefence</c> re-orders Charlie to defend at once · the progress test dropped ⇒ Charlie never comes back · Answered not
        /// called ⇒ the request stays.</summary>
        [Fact]
        public void CE2305_RQ3_PlatoonDefend_AnswersACasevacWithTheReserve_ThenBringsItBackOnItsSet()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            var man = p.S.Repo.CreateEntity();
            AskCasevac(p, p.Alpha, man);
            p.Ticks(4);
            Assert.Equal((1, 0, 0), (RecoverOrders(p, p.Charlie), RecoverOrders(p, p.Alpha), RecoverOrders(p, p.Bravo)));
            var order = RecoverOrderTo(p, p.Charlie);
            Assert.Equal(Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(p.S.Repo, man), order.Casualty.Ref.NetworkId);
            Assert.True(Vector3.Distance(order.To, new Vector3(0f, -40f, 0f)) < 0.01f, $"to {order.To}");
            Assert.True(order.PutDown);
            Assert.Equal(0, Requests(p));
            p.Ticks(10);
            Assert.Equal((1, 1), (DefendOrders(p, p.Charlie), RecoverOrders(p, p.Charlie)));   // left alone while out
            p.ReportSet(p.Charlie);
            p.Ticks(4);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
            Assert.True(Vector3.Distance(DefendOrderTo(p, p.Charlie).Position, new Vector3(0f, -40f, 0f)) < 0.01f);
            p.Ticks(10);
            Assert.Equal((2, 1), (DefendOrders(p, p.Charlie), RecoverOrders(p, p.Charlie)));
        }

        /// <summary>⭐ <c>CE-2305</c> RQ-3 — a second Casevac while the reserve is out WAITS in the picture, and is answered once it is back;
        /// with two reserves, one committed to the line by <c>Reinforce</c>, the OTHER answers; a reserve spent on the stair answers nothing.
        /// ✅ Red-proofs: the casevac mark not excluded from the free reserve ⇒ the second request is answered at once · a platoon-wide
        /// "committed" test ⇒ the second reserve never answers · the stair's Spent mark dropped ⇒ the stair reserve leaves the stair.</summary>
        [Fact]
        public void CE2305_RQ3_ASecondCasevacWaits_WhileTheReserveIsOut_AndOnlyAFreeReserveAnswers()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            AskCasevac(p, p.Alpha, p.S.Repo.CreateEntity());
            AskCasevac(p, p.Bravo, p.S.Repo.CreateEntity());
            p.Ticks(6);
            Assert.Equal((1, 1), (RecoverOrders(p, p.Charlie), Requests(p)));
            p.ReportSet(p.Charlie);
            p.Ticks(6);
            Assert.Equal((2, 0), (RecoverOrders(p, p.Charlie), Requests(p)));

            var q = new Platoon(squads: 4);   // two reserves; Reinforce commits Charlie (the first) behind Bravo
            q.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":150,\"Squads\":[{\"Squad\":1},{\"Squad\":2},"
                    + "{\"Squad\":3,\"Reserve\":true,\"Point\":[0,-50,0]},{\"Squad\":4,\"Reserve\":true,\"Point\":[10,-50,0]}]}",
                      BehaviorNames.PlatoonDefend);
            q.Ticks(6);
            var delta = q.S.Members[3];
            q.ReportSpot(q.Alpha, new Vector3(30f, 100f, 0f), 2);   // Bravo's slice
            Sitrep(q, q.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            q.Ticks(6);
            Assert.Equal(2, DefendOrders(q, q.Charlie));            // committed behind Bravo
            AskCasevac(q, q.Alpha, q.S.Repo.CreateEntity());
            q.Ticks(6);
            Assert.Equal((0, 1, 0), (RecoverOrders(q, q.Charlie), RecoverOrders(q, delta), Requests(q)));
            Assert.True(Vector3.Distance(RecoverOrderTo(q, delta).To, new Vector3(10f, -50f, 0f)) < 0.01f);

            var r = new Platoon(squads: 3);   // the only reserve blocks the stair
            Defend(r);
            r.Ticks(6);
            AnswerBuilding(r);
            r.ReportSpot(r.Bravo, new Vector3(2f, 2f, 0.5f), 2);    // inside: Charlie to the stair
            r.Ticks(12);
            Assert.Equal(2, DefendOrders(r, r.Charlie));
            AskCasevac(r, r.Alpha, r.S.Repo.CreateEntity());
            r.Ticks(6);
            Assert.Equal((0, 1), (RecoverOrders(r, r.Charlie), Requests(r)));
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-2 (DA-59) — an OP forward at (0, 250): a SPOT 350 m from it changes nothing; one 250 m from it brings
        /// it back to its <c>Back</c> point (0, −30) — ⭐ <c>CE-7032</c> under BreakContact first, then, once back (Set), as a reserve there
        /// (no sector), each ordered once. ✅ <c>CE-7032</c> red-proof: the withdrawal dropped ⇒ a SquadDefend at once, no BreakContact. ✅ Red-proof: the OP's 300 m
        /// ignored ⇒ the far SPOT brings it back.</summary>
        [Fact]
        public void CE2276_E2_AnEnemyNearTheOp_BringsItBack_AsAReserve()
        {
            var p = new Platoon(squads: 3);
            p.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":400,\"Squads\":[{\"Squad\":1},{\"Squad\":2},"
                    + "{\"Squad\":3,\"Op\":true,\"Point\":[0,250,0],\"Back\":[0,-30,0]}]}", BehaviorNames.PlatoonDefend);
            p.Ticks(6);
            Assert.Equal<Vector3>(new Vector3(0, 250, 0), DefendOrderTo(p, p.Charlie).Position);
            p.ReportSpot(p.Alpha, new Vector3(0f, 600f, 0f), 2);
            p.Ticks(4);
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            p.ReportSpot(p.Alpha, new Vector3(0f, 500f, 0f), 2);
            p.Ticks(4);
            // ⭐ CE-7032 — it WITHDRAWS first (BreakContact to its Back point: covered bounds), not a walk back under a SquadDefend
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            Assert.Equal(1, p.OrdersTo(p.Charlie, BehaviorNames.BreakContact));
            Assert.Equal<Vector3>(new Vector3(0, -30, 0), OrderTo<BreakContactParamsJsonDto>(p, p.Charlie, BehaviorNames.BreakContact).To);
            p.Ticks(10);
            Assert.Equal(1, p.OrdersTo(p.Charlie, BehaviorNames.BreakContact));   // once
            p.ReportSet(p.Charlie);                                                // back
            p.Ticks(4);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
            Assert.Equal<Vector3>(new Vector3(0, -30, 0), DefendOrderTo(p, p.Charlie).Position);
            Assert.Equal(0, SectorOf(p, p.Charlie).ArcSet);
            p.Ticks(10);
            Assert.Equal(2, DefendOrders(p, p.Charlie));   // once
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-2 (DA-60) — a SPOT 100 m east of a north-facing position is a flank: the nearest line squad (Alpha)
        /// is ordered again with a slice centred on it; a second one west turns Bravo; a third turns nobody (both turned), and an enemy in
        /// front turns nobody. ✅ Red-proofs: the area's bearings ignored ⇒ the front SPOT turns a squad · the once-per-squad mark dropped ⇒
        /// Alpha turned twice · the faced test dropped ⇒ the east SPOT turns Bravo too.</summary>
        [Fact]
        public void CE2276_E2_AFlankEnemy_TurnsTheNearestLineSquadToFaceIt_OncePerSquad()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            p.ReportSpot(p.Alpha, new Vector3(10f, 100f, 0f), 2);   // in front: inside the area's bearings
            p.Ticks(4);
            Assert.Equal((1, 1), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo)));
            p.ReportSpot(p.Bravo, new Vector3(100f, 0f, 0f), 2);    // east, 100 m
            p.Ticks(12);
            Assert.Equal((2, 1), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo)));   // Alpha faces it; Bravo is not turned too
            Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(Vector3.Zero, SectorOf(p, p.Alpha).LeftBearing,
                SectorOf(p, p.Alpha).RightBearing, 0f, 0f, new Vector3(100f, 0f, 0f)), "Alpha's slice faces the flank");
            p.ReportSpot(p.Alpha, new Vector3(-100f, 0f, 0f), 2);   // west
            p.Ticks(12);
            Assert.Equal((2, 2), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo)));
            p.ReportSpot(p.Bravo, new Vector3(0f, -100f, 0f), 2);   // south: nobody left to turn
            p.Ticks(12);
            Assert.Equal((2, 2, 1), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo), DefendOrders(p, p.Charlie)));
        }

        /// <summary>⭐⭐ <c>CE-4666</c> (D-8, user-approved) — a squad turned to a flank turns BACK to its home slice once the flank element goes
        /// stale (no fresh SPOT in the turned slice for <see cref="PlatoonDefendBehavior.TriggerFreshSeconds"/>): ordered again, facing its own
        /// share of the area. 📌 pc-defend-house: a phantom flank kept the line facing away from the attack all fight.
        /// ✅ Red-proof: the turn-back loop skipped ⇒ Alpha stays turned (no third order) ⇒ red.</summary>
        [Fact]
        public void CE4666_ATurnedSquad_TurnsBack_WhenItsFlankGoesStale()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            var home = SectorOf(p, p.Alpha);
            p.ReportSpot(p.Bravo, new Vector3(100f, 0f, 0f), 2);    // east, 100 m: Alpha turns to it
            p.Ticks(12);
            Assert.Equal(2, DefendOrders(p, p.Alpha));
            // ⭐ CE-8327 — the first send marches in; the turn's re-send to the same point is IN PLACE (posts from where the squad stands)
            var sends = p.S.Orders.Where(o => o.Entity.Equals(p.Alpha) && o.IntentId == BehaviorNames.SquadDefend)
                .Select(o => System.Text.Json.JsonSerializer.Deserialize<SquadDefendParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)).ToArray();
            Assert.False(sends[0].InPlace, "the first send marches in");
            Assert.True(sends[1].InPlace, "the turn's re-send to the same point is in place");
            Assert.True(Fdp.Toolkit.Behavior.Components.EngagementAreas.InArc(Vector3.Zero, SectorOf(p, p.Alpha).LeftBearing,
                SectorOf(p, p.Alpha).RightBearing, 0f, 0f, new Vector3(100f, 0f, 0f)), "turned to the flank");
            p.S.Pause(PlatoonDefendBehavior.TriggerFreshSeconds + 1f);   // no fresh SPOT there any more
            p.Ticks(12);
            Assert.Equal(3, DefendOrders(p, p.Alpha));                 // ordered again…
            Assert.Equal((home.LeftBearing, home.RightBearing), (SectorOf(p, p.Alpha).LeftBearing, SectorOf(p, p.Alpha).RightBearing));   // …to its own slice
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-2 (DA-61, DA-63) — every squad is asked for a 15 s SITREP; Bravo reports RED but the enemy is not in its
        /// slice ⇒ nothing; an enemy in its slice ⇒ the reserve (Charlie) goes 15 m behind Bravo with Bravo's slice and fires at will; once.
        /// ✅ Red-proofs: the colour ignored ⇒ the reserve commits on the first SPOT · the slice test dropped ⇒ it commits at once.</summary>
        [Fact]
        public void CE2276_E2_ALineSquadReportingRed_WithTheEnemyInItsSlice_GetsTheReserveBehindIt()
        {
            var p = new Platoon(squads: 3);
            DefendWide(p);   // ⭐ CE-4988 — slices exist on a wide front only
            p.Ticks(6);
            Assert.Equal(PlatoonDefendBehavior.SitrepSeconds,
                (float)(p.S.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportingRequirements>(p.Bravo).SitrepEverySeconds));
            p.ReportSpot(p.Alpha, new Vector3(30f, 100f, 0f), 2);   // ~17°: inside Bravo's slice (355.5°…94.5°), not Alpha's
            p.Ticks(4);
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Red);   // Alpha is red, but nothing in ITS slice
            p.Ticks(4);
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            p.Ticks(4);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
            var at = DefendOrderTo(p, p.Charlie).Position;
            Assert.InRange(Vector3.Distance(at, Vector3.Zero), 14.9f, 15.1f);
            Assert.True(at.Local.Y < 0f, "behind the squad, away from its slice");
            Assert.Equal((SectorOf(p, p.Bravo).LeftBearing, SectorOf(p, p.Bravo).RightBearing),
                         (SectorOf(p, p.Charlie).LeftBearing, SectorOf(p, p.Charlie).RightBearing));
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Charlie));
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.ReportSpot(p.Alpha, new Vector3(-20f, 100f, 0f), 2);   // Alpha's slice too: no second reserve
            p.Ticks(4);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
        }

        /// <summary>⭐ <c>CE-2276</c> E-2 (DA-61 "once") — with TWO reserves, a second failing line squad gets no second reserve: the
        /// platoon commits its reserve once. ✅ Red-proof: the <c>Committed</c> latch dropped ⇒ the second reserve goes behind Alpha.</summary>
        [Fact]
        public void CE2276_E2_TwoReserves_TheReserveIsCommittedOnce()
        {
            var p = new Platoon(squads: 4);
            p.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":150,\"Squads\":[{\"Squad\":1},{\"Squad\":2},"
                    + "{\"Squad\":3,\"Reserve\":true,\"Point\":[0,-50,0]},{\"Squad\":4,\"Reserve\":true,\"Point\":[10,-50,0]}]}",
                      BehaviorNames.PlatoonDefend);
            p.Ticks(6);
            var delta = p.S.Members[3];
            p.ReportSpot(p.Alpha, new Vector3(30f, 100f, 0f), 2);    // Bravo's slice
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            p.Ticks(12);
            Assert.Equal(3, DefendOrders(p, p.Charlie) + DefendOrders(p, delta));   // one reserve re-ordered
            p.ReportSpot(p.Bravo, new Vector3(-20f, 100f, 0f), 2);   // Alpha's slice
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.Ticks(12);
            Assert.Equal(3, DefendOrders(p, p.Charlie) + DefendOrders(p, delta));   // and no second
        }

        /// <summary>⭐ <c>CE-2276</c> E-2 (DA-65) — a Militia platoon's control region does nothing: a flank SPOT turns nobody, a red squad
        /// with the enemy in its slice gets no reserve. ✅ Red-proof: the tier ignored ⇒ the flank turns Alpha.</summary>
        [Fact]
        public void CE2276_E2_AMilitiaPlatoon_NeverSupplementsOrReinforces()
        {
            var p = new Platoon(squads: 3);
            if (!p.S.Repo.IsComponentTypeRegistered<CombatProficiency>()) p.S.Repo.RegisterComponent<CombatProficiency>();
            p.S.Repo.AddComponent(p.S.Commander, new CombatProficiency { Authored = ProficiencyOf.Militia, Set = CombatProficiency.AuthoredSet });
            Defend(p);
            p.Ticks(6);
            p.ReportSpot(p.Alpha, new Vector3(100f, 0f, 0f), 2);
            p.ReportSpot(p.Bravo, new Vector3(30f, 100f, 0f), 2);
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            p.Ticks(6);
            Assert.Equal((1, 1, 1), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo), DefendOrders(p, p.Charlie)));
        }

        // ── CE-2276 E-3a — FallBack (Defend & Attack §8d E-3a, DA-66…DA-71) ───────────────────────────────────────────────────

        private static Hrot.Map.Definitions.Behavior.BreakContactParamsJsonDto BreakOrderTo(Platoon p, Entity squad)
            => System.Text.Json.JsonSerializer.Deserialize<Hrot.Map.Definitions.Behavior.BreakContactParamsJsonDto>(
                   p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == BehaviorNames.BreakContact).JsonParams,
                   Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static void EngagedThreeLines(Platoon p)
        {
            DefendWide(p);   // ⭐ CE-4988 — slices exist on a wide front only
            p.Ticks(6);
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo); p.ReportSet(p.Charlie);
            p.ReportSpot(p.Charlie, new Vector3(87f, 50f, 0f), 3);   // ~60°: inside the area, Charlie's slice only
            p.Ticks(8);
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-3a (DA-66…DA-70) — three line squads and a reserve, engaged: one line squad Red is not half ⇒ nothing;
        /// a second ⇒ FALL BACK: every line squad <c>BreakContact</c>s to the default point 100 m behind (0, −100), the reserve
        /// <c>SquadDefend</c>s there and fires at will — and answers no casevac (CE-2305); every line squad's Set on that order ends the run in
        /// Success. ✅ Red-proofs: "half" read as "any" ⇒ the first Red falls back · the end guard dropped ⇒ the run never finishes · the
        /// casevac's falling-back gate dropped ⇒ the reserve leaves to fetch.</summary>
        [Fact]
        public void CE2276_E3a_HalfTheLineRed_FallsBack_BehindTheReserve_AndEndsWhenTheLineIsBack()
        {
            var p = new Platoon(squads: 4);
            var delta = p.S.Members[3];
            EngagedThreeLines(p);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Alpha));   // engaged
            Sitrep(p, p.Alpha, Fdp.Toolkit.Squad.Command.StatusColour.Red);
            p.Ticks(8);
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.BreakContact));
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Black);
            p.Ticks(8);
            Assert.Equal((1, 1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact),
                                     p.OrdersTo(p.Charlie, BehaviorNames.BreakContact)));
            Assert.InRange(Vector3.Distance(new Vector3(0f, -100f, 0f), BreakOrderTo(p, p.Alpha).To), 0f, 0.01f);
            Assert.InRange(Vector3.Distance(new Vector3(0f, -100f, 0f), DefendOrderTo(p, delta).Position), 0f, 0.01f);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, delta));
            Assert.Equal(0, SectorOf(p, p.Alpha).ArcSet);   // no slice while falling back
            AskCasevac(p, p.Alpha, p.S.Repo.CreateEntity());   // ⭐ CE-2305 — falling back, the reserve covers: no casevac
            p.Ticks(20);
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.BreakContact));   // kept, not re-sent
            Assert.Equal(0, RecoverOrders(p, delta));
            Assert.False(p.S.Finished(out _));
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.Ticks(4);
            Assert.Equal(BehaviorNames.PlatoonDefend, p.S.TaskName);   // Charlie is not back yet
            p.ReportSet(p.Charlie);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 8 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-2276</c> E-3a (DA-66, DA-71) — an authored <c>FallBackTo</c> is where the line goes; while falling back the
        /// control region rests: a flank SPOT turns nobody. ✅ Red-proof: the <c>Falling</c> test dropped from <c>Flanked</c> ⇒ a line squad
        /// is ordered to <c>SquadDefend</c> again mid-withdrawal.</summary>
        [Fact]
        public void CE2276_E3a_AnAuthoredFallBackPoint_AndTheControlRegionRestsWhileFallingBack()
        {
            var p = new Platoon(squads: 2);
            p.S.Order("{\"Position\":[0,0,0],\"Left\":330,\"Right\":30,\"MaxRange\":150,\"FallBackTo\":[50,-80,0]}", BehaviorNames.PlatoonDefend);
            p.Ticks(7);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            p.ReportSet(p.Alpha); p.ReportSet(p.Bravo);
            p.ReportSpot(p.Alpha, new Vector3(0f, 100f, 0f), 3);
            p.Ticks(8);
            Sitrep(p, p.Bravo, Fdp.Toolkit.Squad.Command.StatusColour.Red);   // one of two is half
            p.Ticks(8);
            Assert.Equal<Vector3>(new Vector3(50f, -80f, 0f), BreakOrderTo(p, p.Bravo).To);
            p.ReportSpot(p.Bravo, new Vector3(100f, 0f, 0f), 2);   // a flank
            p.Ticks(12);
            Assert.Equal((1, 1), (DefendOrders(p, p.Alpha), DefendOrders(p, p.Bravo)));
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.BreakContact), p.OrdersTo(p.Bravo, BehaviorNames.BreakContact)));
        }

        // ── ⭐ CE-2276 E-4 — battle positions over an AREA (Defend & Attack §8d E-4, DA-85…DA-92, R-2060) ─────────────────────────

        private static void DefendArea(Platoon p, float radius = 80f)
            => p.S.Order("{\"Position\":[0,0,0],\"SearchRadius\":" + radius.ToString(System.Globalization.CultureInfo.InvariantCulture)
                         + ",\"Left\":330,\"Right\":30,\"MaxRange\":150}", BehaviorNames.PlatoonDefend);

        /// <summary>A building of the area: enterable or solid, its footprint a square of <paramref name="side"/> round (x, y), and windows on
        /// its north face (outward +Y) and its south face (outward −Y).</summary>
        private static void AddBuilding(Fdp.Toolkit.Perception.Survey.WorldSurveyPayload a, int id, float x, float y, bool solid = false,
                                        int northWindows = 0, int southWindows = 0, float side = 14f)
        {
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = id, Solid = solid, CentreX = x, CentreY = y, Levels = { 0f, 3f } });
            if (solid) return;   // a solid building's layout has no faces (BuildingLayout.Derive)
            float h = side * 0.5f;
            a.Faces.Add(new Fdp.Toolkit.Perception.Survey.SurveyFace { Building = id, AX = x - h, AY = y + h, BX = x + h, BY = y + h, OutX = 0, OutY = 1 });
            a.Faces.Add(new Fdp.Toolkit.Perception.Survey.SurveyFace { Building = id, AX = x + h, AY = y - h, BX = x - h, BY = y - h, OutX = 0, OutY = -1 });
            for (int i = 0; i < northWindows; i++)
                a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = id, Kind = 1, X = x - h + 2f + 3f * i, Y = y + h, Width = 1f, Face = 0 });
            for (int i = 0; i < southWindows; i++)
                a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = id, Kind = 1, X = x - h + 2f + 3f * i, Y = y - h, Width = 1f, Face = 1 });
        }

        private static void AnswerPositions(Platoon p, Fdp.Toolkit.Perception.Survey.WorldSurveyPayload answer)
        {
            var survey = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonDefendBehavior.PositionsSite);
            Assert.False(survey.IsNull, "the platoon surveys its area");
            var request = ((Fdp.ModuleHost.Abstractions.ISimulationView)p.S.Repo).GetManagedComponentRO<Fdp.Toolkit.Perception.Survey.WorldSurveyRequest>(survey);
            Assert.Equal((Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey, 80f), (request.Kind, request.AreaRadius));
            var now = p.S.Repo.GetSingleton<GlobalTime>().TotalTime;
            p.S.Repo.SetComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)now, Version = 1 });
            p.S.Repo.SetManagedComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyAnswer { Payload = answer });
        }

        private static void Near(Vector3 expected, Vector3 actual, string what)
            => Assert.True(Vector3.Distance(expected, actual) < 0.05f, $"{what}: expected {expected}, was {actual}");

        /// <summary>
        /// ⭐⭐ <c>CE-2276</c> E-4 (DA-85, DA-86, DA-87) — a platoon given an AREA (80 m) surveys it and sends each line squad to its own house:
        /// the house whose windows look at the area first (2 north windows beat 3 facing away), each squad's radius its house's size (half
        /// its 14 m face + 3 = 10 m), the solid shed nobody's house; the reserve 40 m behind with an open-ground radius; nothing is ordered
        /// before the answer. ✅ Red-proofs: the facing count ignored ⇒ the house with more windows first; the survey not read ⇒ both at
        /// the centre; the solid filter dropped ⇒ the shed (nearest) taken.
        /// </summary>
        [Fact]
        public void CE2276_E4_AnArea_EachLineSquadHoldsItsOwnHouse_TheOneFacingTheAreaFirst()
        {
            var p = new Platoon(squads: 3);
            DefendArea(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend));   // waiting for the survey
            var answer = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            AddBuilding(answer, 1, -30f, 10f, southWindows: 3);    // its windows look away from the area (north)
            AddBuilding(answer, 2, 30f, 20f, northWindows: 2);
            AddBuilding(answer, 3, 0f, 5f, solid: true);           // a shed — nearest, but no house
            AnswerPositions(p, answer);
            p.Ticks(4);
            var alpha = DefendOrderTo(p, p.Alpha);
            var bravo = DefendOrderTo(p, p.Bravo);
            Near(new Vector3(30f, 20f, 0f), alpha.Position, "Alpha holds the house facing the area");
            Near(new Vector3(-30f, 10f, 0f), bravo.Position, "Bravo the other house");
            Assert.Equal((10f, 10f), (alpha.SearchRadius, bravo.SearchRadius));
            var reserve = DefendOrderTo(p, p.Charlie);
            Near(new Vector3(0f, -40f, 0f), reserve.Position, "the reserve behind");
            Assert.Equal(BattlePositions.OpenRadius, reserve.SearchRadius);
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonDefendBehavior.PositionsSite).IsNull,
                "the survey goes once read");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2276</c> E-4 (DA-88, 🔒 "the area … can contain various obstacles and buildings") — three line squads, one house, one
        /// solid obstacle: the first squad takes the house, the second the obstacle's LEE (away from the area: 4 + 2 m south of the shed,
        /// which carries no faces), the third open ground 40 m to the right of the centre across the area's bearing — the open-ground
        /// squads with radius 25 m for their own cover asks. ✅ Red-proofs: the obstacle pass skipped ⇒ Bravo on the open line; the lee
        /// toward the area ⇒ Bravo north of the shed.
        /// </summary>
        [Fact]
        public void CE2276_E4_SquadsLeftOver_TakeTheObstaclesLee_ThenOpenGroundAcrossTheArea()
        {
            var p = new Platoon(squads: 4);
            DefendArea(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            var answer = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            AddBuilding(answer, 1, -30f, 10f, northWindows: 1);
            AddBuilding(answer, 3, 0f, 30f, solid: true);
            AnswerPositions(p, answer);
            p.Ticks(4);
            var delta = p.S.Members[3];
            Near(new Vector3(-30f, 10f, 0f), DefendOrderTo(p, p.Alpha).Position, "Alpha in the house");
            Near(new Vector3(0f, 24f, 0f), DefendOrderTo(p, p.Bravo).Position, "Bravo in the shed's lee");
            Near(new Vector3(40f, 0f, 0f), DefendOrderTo(p, p.Charlie).Position, "Charlie on open ground, right of the centre");
            Assert.Equal((BattlePositions.OpenRadius, BattlePositions.OpenRadius), (DefendOrderTo(p, p.Bravo).SearchRadius, DefendOrderTo(p, p.Charlie).SearchRadius));
            Near(new Vector3(0f, -40f, 0f), DefendOrderTo(p, delta).Position, "Delta the reserve");
        }

        /// <summary>
        /// ⭐ <c>CE-2276</c> E-4 (DA-90, DA-85) — the survey never answers: after 5 s the line spreads across the area (the centre, then 40 m
        /// right) rather than crowding one spot; an order narrower than 40 m is one position and asks nothing (E-1). ✅ Red-proofs: no timeout
        /// ⇒ no orders; the area threshold dropped ⇒ the narrow order asks the survey.
        /// </summary>
        [Fact]
        public void CE2276_E4_NoAnswer_TheLineSpreadsAcrossTheArea_ANarrowOrderIsOnePosition()
        {
            var p = new Platoon(squads: 2);
            DefendArea(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            p.S.Pause(PlatoonDefendBehavior.PositionsTimeoutSeconds + 0.5);
            p.Ticks(4);
            Near(Vector3.Zero, DefendOrderTo(p, p.Alpha).Position, "Alpha at the centre");
            Near(new Vector3(40f, 0f, 0f), DefendOrderTo(p, p.Bravo).Position, "Bravo 40 m to the right");

            var q = new Platoon(squads: 2);
            DefendArea(q, radius: 15f);
            q.Ticks(5);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(q.S.Repo, q.S.Commander, PlatoonDefendBehavior.PositionsSite).IsNull,
                "15 m is one position (one building): no survey");
            Assert.Equal((Vector3.Zero, Vector3.Zero), ((Vector3)DefendOrderTo(q, q.Alpha).Position, (Vector3)DefendOrderTo(q, q.Bravo).Position));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4988</c> (DA-52 revised) — a NARROW platoon sector (60°: one street) is given WHOLE to every line squad — overlapping fields of
        /// fire — and the reserve still none. 📐 Tutorial T4b: halving a street sector left the squad that saw the street holding fire while the
        /// enemy came round in the other half. 🔴 Red-proof: <c>NarrowSectorDegrees</c> 0 ⇒ the halves (328.5° / 358.5°).
        /// </summary>
        [Fact]
        public void CE4988_ANarrowSector_IsGivenWholeToEveryLineSquad()
        {
            var p = new Platoon(squads: 3);
            Defend(p);   // 330° → 30°
            p.Ticks(6);
            var a = SectorOf(p, p.Alpha);
            var b = SectorOf(p, p.Bravo);
            Assert.Equal((1, 330f, 30f), (a.ArcSet, MathF.Round(a.LeftBearing, 2), MathF.Round(a.RightBearing, 2)));
            Assert.Equal((1, 330f, 30f), (b.ArcSet, MathF.Round(b.LeftBearing, 2), MathF.Round(b.RightBearing, 2)));
            Assert.Equal(0, SectorOf(p, p.Charlie).ArcSet);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4988</c> (R-4399) — an order of 30 m (the Orders tab's default: a crossroads, a place) is an AREA: the platoon asks its survey and,
        /// with no answer, spreads its two line squads across it (the centre, then right) — never both on the one point. 📐 Tutorial T4b crowded both
        /// line squads 15–28 m south of the crossroads. 🔴 Red-proof: <c>AreaMetres</c> back at 40 ⇒ no survey, both orders at the centre.
        /// </summary>
        [Fact]
        public void CE4988_AThirtyMetreOrder_IsAnArea_TheLineSquadsSpread()
        {
            var p = new Platoon(squads: 2);
            DefendArea(p, radius: 30f);
            p.Ticks(4);
            Assert.False(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonDefendBehavior.PositionsSite).IsNull,
                "30 m is an area: the survey is asked");
            p.S.Pause(PlatoonDefendBehavior.PositionsTimeoutSeconds + 0.5);
            p.Ticks(4);
            var alpha = (Vector3)DefendOrderTo(p, p.Alpha).Position;
            var bravo = (Vector3)DefendOrderTo(p, p.Bravo).Position;
            Assert.True(Vector3.Distance(alpha, bravo) > 10f, $"the line squads spread: {alpha} / {bravo}");
            Assert.True(Vector3.Distance(Vector3.Zero, bravo) <= 30f, $"inside the area: {bravo}");
        }

        // ── ⭐ CE-2257 BC-1 — clear ONE room (Building Clearing §7.1, CB-48…CB-56) ──────────────────────────────────────────────

        /// <summary>A 6 × 6 m room (x 0…6, y 10…16, floor 0) of building 4, entered by a door on its south wall at (1.5, 10) — 1 m wide, key
        /// "t/H/front" — with a window on the same wall NEARER the squad (no way in) and a gap in the far wall; or a 3 × 3 m room entered by a
        /// gap only.</summary>
        // ── ⭐ CE-2260 / CE-2261 (BC-4, BC-5 — Building Clearing §7.3) — the grenade before the entry, contact at the way in ───────────

        /// <summary>A 6 × 12 m room entered by a gap at (1.5, 10) — deep enough that a stun grenade at its far third spares the stack.</summary>
        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload DeepRoomAnswer(float depth = 12f, float width = 6f)
        {
            var a = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 4, CentreX = width / 2f, CentreY = 10f + depth / 2f });
            a.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
                { Building = 4, Index = 1, Indoors = true, FloorZ = 0f, Corners = new[] { 0f, 10f, width, 10f, width, 10f + depth, 0f, 10f + depth } });
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 4, Kind = 2, RoomA = 1, RoomB = -1, X = 1.5f, Y = 10f, Width = 1f });
            return a;
        }

        /// <summary>The squad's men become AssaultRiflemen (2009): their TKB type and weapon mounts (rifle, stun grenades, M67, pistol).</summary>
        private static void AssaultRiflemen(Squad s)
        {
            var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            s.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) s.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponMountInfo>()) s.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.PartMetadata>()) s.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) s.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            db.TryGetByType(TkbEntityTypes.Urban_AssaultRifleman, out var t);
            foreach (var m in s.Members)
            {
                s.Repo.AddComponent(m, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Urban_AssaultRifleman) });
                new Fdp.Toolkit.Combat.Translators.CombatTkbTranslator().Inject(s.Repo, m, t!);
            }
            s.Tick();
        }

        private static FireAtPointParamsJsonDto FireOf(Squad s, Entity m)
        {
            var o = s.Orders.Last(x => x.Entity.Equals(m) && x.IntentId == BehaviorNames.FireAtPoint);
            return System.Text.Json.JsonSerializer.Deserialize<FireAtPointParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
        }

        /// <summary>A world query whose every line crosses one closed barrier (a building's wall) — the stack behind the wall.</summary>
        private sealed class WalledQuery : Fdp.Toolkit.World.IWorldQuery
        {
            public float GroundHeightAt(float x, float y) => 0f;
            public float SurfaceZ(float x, float y, float zHint) => 0f;
            public IReadOnlyList<float> SurfacesAt(float x, float y, out int groundIndex) { groundIndex = 0; return new[] { 0f }; }
            public float ResolveLevel(float x, float y, int level) => 0f;
            public bool TryStandAt(float x, float y, float zHint, out float z) { z = 0f; return true; }
            public bool SightBlocked(Vector3 from, Vector3 to) => true;
            public void Trace(Vector3 from, Vector3 to, Fdp.Toolkit.World.TracePurpose purpose, List<Fdp.Toolkit.World.TraceCrossing> into)
            {
                into.Clear();
                into.Add(new Fdp.Toolkit.World.TraceCrossing(0.5f, 0.3f, 10000f, 3f, true, "panel", null, null, "H", 0));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2260</c> BC-4 (CB-67, CB-70) — pure: the choice (not suspected ⇒ none · Precision ⇒ stun · HighIntensity ⇒ fragmentation, a
        /// stun with civilians known) and the friend check by the area effect's own laws: the stun grenade (8 m, 8 s) stuns a man 2 m off in the
        /// open for more than 0.5 s, not one 7.6 m off, and not one 2 m off behind a closed barrier; an M67 is lethal to a man 1 m off in the
        /// open. ✅ Red-proofs: the civilians row dropped ⇒ fragmentation with civilians known; the barrier left out ⇒ the walled man "hurt".
        /// </summary>
        [Fact]
        public void CE2260_BC4_TheGrenadeChoice_AndTheFriendCheck()
        {
            var none = new RoomKnowledge(false, false, false);
            var held = new RoomKnowledge(true, false, false);
            var withCivilians = new RoomKnowledge(true, true, false);
            Assert.Equal(RoomGrenadeKind.None, GrenadeCheck.Choose(ClearIntensity.HighIntensity, in none));
            Assert.Equal(RoomGrenadeKind.Stun, GrenadeCheck.Choose(ClearIntensity.Precision, in held));
            Assert.Equal(RoomGrenadeKind.Fragmentation, GrenadeCheck.Choose(ClearIntensity.HighIntensity, in held));
            Assert.Equal(RoomGrenadeKind.Stun, GrenadeCheck.Choose(ClearIntensity.HighIntensity, in withCivilians));
            Assert.Equal(RoomGrenadeKind.Stun, GrenadeCheck.Choose(ClearIntensity.Precision, in withCivilians));

            var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var stun = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(db, TkbEntityTypes.Munition_StunGrenade).Warhead!;
            var m67 = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(db, TkbEntityTypes.Munition_M67Grenade).Warhead!;
            Assert.Equal(RoomGrenadeKind.Stun, GrenadeCheck.KindOf(stun));
            Assert.Equal(RoomGrenadeKind.Fragmentation, GrenadeCheck.KindOf(m67));
            var scratch = new List<Fdp.Toolkit.World.TraceCrossing>();
            var burst = new Vector3(0f, 0f, GrenadeCheck.ChestHeight);
            Assert.True(GrenadeCheck.Hurts(null, stun, burst, new Vector3(2f, 0f, 0f), scratch), "2 m off in the open: stunned");
            Assert.False(GrenadeCheck.Hurts(null, stun, burst, new Vector3(7.6f, 0f, 0f), scratch), "7.6 m off: under 0.5 s");
            Assert.False(GrenadeCheck.Hurts(new WalledQuery(), stun, burst, new Vector3(2f, 0f, 0f), scratch), "behind the wall: spared");
            Assert.True(GrenadeCheck.Hurts(null, m67, burst, new Vector3(1f, 0f, 0f), scratch), "an M67 1 m off: lethal");
            Assert.False(GrenadeCheck.Hurts(new WalledQuery(), m67, burst, new Vector3(1f, 0f, 0f), scratch), "behind the wall: spared");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2260</c> BC-4 (CB-68, CB-69) — "bang out": four AssaultRiflemen at a SUSPECTED room (the order says so); the way in reached,
        /// #2 steps to the JAMB on his side (a shoulder in the opening — never the door front: 📐 live, the defenders aimed at the doorway shot
        /// him there) and throws a STUN grenade from his stun mount through the opening, as near straight in as spares the stack (the near
        /// point would stun it — no wall in this world); he is back on his stack point for the bang; #1 is not released until after it. ✅ Red-proofs: the entry released on the throw ⇒ #1 into his own grenade; the friend check
        /// dropped ⇒ the 3 m point.
        /// </summary>
        [Fact]
        public void CE2260_BC4_ASuspectedRoom_GetsAStunFromNumberTwo_FromTheJamb_AndTheEntryGoesAfterTheBang()
        {
            var s = new Squad(members: 4);
            AssaultRiflemen(s);
            Assert.True(GrenadeCheck.Carried(s.Repo, s.Members[1], RoomGrenadeKind.Stun, out int stunMount, out _, out _), "#2 carries stun grenades");
            Assert.Equal(1, stunMount);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer(width: 12f);   // the far diagonal clear of the stack (no wall in this world)
            s.Order("{\"Room\":[6,16,0],\"Suspected\":true}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 12f, 10f, 12f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);
            Near(plan.Stack(0), PostureOf(s, s.Members[0]).Post.Point, "#1 is not released");
            var jamb = new Vector3(plan.Door + plan.Along * (plan.Half - RoomDrill.JambInsetMetres) - plan.Into * RoomDrill.JambBackMetres, 0f);
            Near(jamb, AdvanceOf(s, s.Members[1]), "#2 to the jamb on his side — a shoulder in the opening, not the door front");
            s.Teleport(s.Members[1], jamb);
            TickFor(s, 0.1);
            var fire = FireOf(s, s.Members[1]);
            Assert.Equal(1, fire.Mount);                                                  // his stun grenades
            Assert.Equal(1, fire.Rounds);
            var at = new Vector2(fire.X, fire.Y);
            Assert.True(RoomEntryPlan.Inside(new[] { 0f, 10f, 12f, 10f, 12f, 22f, 0f, 22f }, at), "the aim is inside the room");
            // the throw passes the wall's plane inside the opening
            var from = new Vector2(jamb.X, jamb.Y);
            float a = Vector2.Dot(plan.Door - from, plan.Into), b = Vector2.Dot(at - from, plan.Into);
            var cross = from + (at - from) * (a / b);
            Assert.InRange(Vector2.Dot(cross - plan.Door, plan.Along), -plan.Half + RoomDrill.JambClearMetres - 0.01f, plan.Half - RoomDrill.JambClearMetres + 0.01f);
            Assert.True(Vector2.Distance(at, new Vector2(plan.Stack(0).X, plan.Stack(0).Y)) > 7.5f, "far from the stack (the near point would stun it — no wall here)");
            var mount = Fdp.Toolkit.Combat.PersonHands.MountEntity(s.Repo, s.Members[1], 1);
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(mount).Ammo--;   // the throw
            TickFor(s, 0.1);
            Near(plan.Stack(1), PostureOf(s, s.Members[1]).Post.Point, "#2 back on his stack point, behind the wall");
            TickFor(s, 1.5);
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);   // nothing newer than his stack order
            Near(plan.Stack(0), PostureOf(s, s.Members[0]).Post.Point, "#1 waits for the bang");
            TickFor(s, 1.0);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "after the bang #1 goes first");
        }

        /// <summary>
        /// ⭐ <c>CE-2260</c> BC-4 (CB-66, CB-70) — no grenade: into a room nobody suspects (Precision), and into a suspected room so small that
        /// every aim point would stun the stack (no wall here) — either way #1 goes in at once. ✅ Red-proofs: suspicion ignored ⇒ a throw into
        /// the clean room; the friend check dropped ⇒ a throw into the small one.
        /// </summary>
        [Fact]
        public void CE2260_BC4_NoGrenade_IntoAnUnsuspectedRoom_OrWhereItWouldStunTheStack()
        {
            foreach (var (json, depth) in new[] { ("{\"Room\":[3,16,0]}", 12f), ("{\"Room\":[3,12,0],\"Suspected\":true}", 4f) })
            {
                var s = new Squad(members: 4);
                AssaultRiflemen(s);
                s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer(depth);
                s.Order(json, BehaviorNames.ClearRoom);
                for (int i = 0; i < 4; i++) s.Tick();
                var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 10f + depth, 0f, 10f + depth }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
                for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
                TickFor(s, 0.5);
                Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
                Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), $"{json}: #1 goes at once");
                Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.FireAtPoint);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2261</c> BC-5 (CB-72, CB-12 + CB-22) — contact at the way in: #1 released, then a hostile is SEEN in the room before anybody
        /// is through ⇒ #1 is recalled and the first two fight from PIE POINTS beside the doorway (frame posts leaning toward it, on the stack's
        /// side, out of its line); the hostile gone, 3 s of quiet ⇒ the entry resumes. ✅ Red-proofs: the hold dropped ⇒ #1 keeps walking into
        /// the fire; the quiet wait dropped ⇒ resumed at once.
        /// </summary>
        [Fact]
        public void CE2261_BC5_ContactAtTheWayIn_HoldsTheEntry_TheFirstTwoPie_QuietResumesIt()
        {
            var s = new Squad(members: 4);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "#1 goes");

            var enemy = s.PoolMany(1, new Vector3(3f, 18f, 0f))[0];   // seen in the room, before anybody is through
            s.Repo.AddComponent(enemy, new EntityInfo { ForceId = ForceId.Hostile });
            TickFor(s, 0.2);
            for (int k = 0; k < 2; k++)
            {
                var post = PostureOf(s, s.Members[k]).Post;
                Assert.True(post.Frame, $"#{k + 1} fights from a frame post");
                Assert.True(post.Point.Local.Y < 10f, $"#{k + 1} outside the room");
                Assert.InRange(Vector2.Distance(new Vector2(post.Point.Local.X, post.Point.Local.Y), plan.Door), RoomDrill.PieMetres - 0.05f, RoomDrill.PieMetres + 0.05f);
                Assert.True(Vector2.Dot(new Vector2(post.Point.Local.X, post.Point.Local.Y) - plan.Door, plan.Along) > 0.3f, $"#{k + 1} on the stack's side, out of the doorway's line");
                Near(new Vector3(plan.Door, 0f), post.Opening, "he leans toward the doorway");
            }
            Near(plan.Stack(2), PostureOf(s, s.Members[2]).Post.Point, "#3 holds the stack");

            // ⭐ slice the pie: each slice (2 s) nearer the doorway's line — the leaning man comes to see down it
            float Off(Entity m) => Vector2.Dot(new Vector2(PostureOf(s, m).Post.Point.Local.X, PostureOf(s, m).Post.Point.Local.Y) - plan.Door, plan.Along);
            float first = Off(s.Members[0]);
            TickFor(s, RoomDrill.PieStepSeconds + 0.1);
            Assert.True(Off(s.Members[0]) < first - 0.2f, $"#1's next slice is nearer the doorway's line ({first:F2} → {Off(s.Members[0]):F2})");
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);   // still held

            s.ClearPool();
            TickFor(s, RoomDrill.QuietSeconds - 0.5);
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);   // not released again yet
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "not quiet long enough yet");
            TickFor(s, 1.0);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "quiet: #1 goes again");
        }

        /// <summary>
        /// ⭐ <c>CE-2261</c> BC-5 (CB-72, as built) — a hostile the squad still holds in the room, no longer seen: the entry stays held while
        /// the pie is sliced (📐 bc-house-defended: the "quiet" came while he waited down the doorway's axis), and no longer — then 3 s quiet
        /// and #1 goes (📐 bc-room-clear: held for as long as he was known, the stack waited at the door for ever). ✅ Red-proofs: the known
        /// hostile ignored ⇒ released 3 s after he was last seen; held while known ⇒ never released.
        /// </summary>
        [Fact]
        public void CE2261_BC5_AKnownHostile_HoldsTheEntryWhileThePieIsSliced_NotForEver()
        {
            var s = new Squad(members: 4);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "#1 goes");

            var enemy = s.PoolMany(1, new Vector3(3f, 18f, 0f))[0];   // seen once, then only known: the pool keeps him, nobody sees him again
            s.Repo.AddComponent(enemy, new EntityInfo { ForceId = ForceId.Hostile });
            TickFor(s, 0.2);
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "contact: #1 pies");
            for (uint t = 0; t <= RoomSuspicion.SeenTicks; t++) s.Repo.Tick();   // the frame clock moves on: no longer "seen now", still held
            double sliced = RoomDrill.PieSlices * RoomDrill.PieStepSeconds;
            TickFor(s, sliced - 1.0);   // long past "3 s after he was last seen"
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "known, the pie not sliced yet: still held");
            TickFor(s, 1.0 + RoomDrill.QuietSeconds + 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "sliced, then quiet: #1 goes although he is still known");
        }

        /// <summary>
        /// ⭐ <c>CE-2261</c> BC-5 (CB-72, as built) — a stack kept under fire: the entry is held, but no longer than
        /// <see cref="RoomDrill.HoldLimitSeconds"/>; then #1 goes in under fire (📐 live bc-house-clear: a defender firing at the stack renewed
        /// the hold for ever and the house was never cleared). ✅ Red-proofs: the limit dropped ⇒ still held at 25 s; the limit not latched ⇒
        /// the next round holds it again.
        /// </summary>
        [Fact]
        public void CE2261_BC5_AStackKeptUnderFire_IsHeldNoLongerThanTheHoldLimit()
        {
            var s = new Squad(members: 4);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "#1 goes");
            void UnderFireFor(double seconds)
            {
                for (double t = 0; t < seconds; t += 1.0)
                {
                    s.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = s.Members[2], What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
                    TickFor(s, 1.0);
                }
            }
            UnderFireFor(RoomDrill.HoldLimitSeconds - 5);
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "under fire: #1 pies, the entry is held");
            UnderFireFor(7);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "the hold ran out: #1 goes in under fire");
            UnderFireFor(3);
            Assert.Equal(BehaviorNames.AdvanceTo, s.Orders.Last(o => o.Entity.Equals(s.Members[0])).IntentId);   // not held again
        }

        /// <summary>
        /// ⭐ <c>CE-2545</c> — the hold limit is the ROOM's: a hold that closes, opens on the quiet and closes again counts all its closes
        /// (📐 live ia-area-clear: a defender upstairs seen from the stair each time the entry flowed — the clock restarted on every close and
        /// the stack went up and down the stair for 3 min). ✅ Red-proof: the banked seconds dropped (each close from zero) ⇒ still held at the
        /// second burst's 8 s.
        /// </summary>
        [Fact]
        public void CE2545_AHoldThatClosesAgain_CountsTheRoomsWholeHold()
        {
            var s = new Squad(members: 4);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            void UnderFireFor(double seconds)
            {
                for (double t = 0; t < seconds; t += 1.0)
                {
                    s.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = s.Members[2], What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
                    TickFor(s, 1.0);
                }
            }
            UnderFireFor(10);
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "the first burst: held");
            TickFor(s, RoomDrill.FiredOnSeconds + RoomDrill.QuietSeconds + 1.0);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "quiet: #1 goes");
            UnderFireFor(2);
            Assert.True(PostureOf(s, s.Members[0]).Post.Frame, "the second burst closes it again");
            UnderFireFor(6);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "the room's hold ran out over both closes: #1 goes in under fire");
        }

        private static bool Sensed(Squad s, Entity unit, Fdp.Toolkit.Perception.Events.SensorChange kind, out double at)
        {
            at = double.NegativeInfinity;
            return s.Repo.HasComponent<RecentSenses>(unit) && s.Repo.GetComponentRO<RecentSenses>(unit).TryGetLast(kind, out at);
        }

        /// <summary>E-3 (CE-4509) — frames for a sense edge to become a reaction in the production order: the edge is recorded (Input, the
        /// frame after it becomes readable) and wakes the SOP (R-195); the reaction crosses the swap to the ingress and the men's brains.
        /// ⛔ SUPERSEDED: 17 (the 0.2 s SOP cadence + 3) — the SOP used to wake one frame before the record and so waited for its cadence.</summary>
        private const int SopReactionFrames = 6;

        private static void Shot(Squad s, Entity m)
        {
            s.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = m, What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the Sensing edge (Simulation) lands one frame later in RecentSenses (Input runs before the swap)
        }

        /// <summary>
        /// ⭐ <c>CE-2283</c> (SC-4) — <c>PositionUntenable</c>: three rounds at a man within 10 s raise it, two do not, three spread over more
        /// than 10 s do not; and a squad friend going down within 3 m raises it for him (not for a man farther off). ✅ Red-proofs: the window
        /// dropped ⇒ the spread rounds raise it; the friend-down half dropped ⇒ the man beside him never hears it.
        /// </summary>
        [Fact]
        public void CE2283_PositionUntenable_ThreeRoundsInTenSeconds_OrAFriendDownBesideHim()
        {
            var s = new Squad(members: 3);
            var m = s.Members[0];
            Shot(s, m); Shot(s, m);
            Assert.False(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "two rounds: still tenable");
            TickFor(s, Fdp.Toolkit.Squad.Systems.SquadSenseChanges.UntenableSeconds + 0.5);
            Shot(s, m);
            Assert.False(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "three rounds over more than 10 s");
            Shot(s, m); Shot(s, m);
            Assert.True(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "three rounds within 10 s");

            s.Teleport(s.Members[1], new Vector3(20f, 0f, 0f));
            s.Teleport(s.Members[2], new Vector3(22f, 0f, 0f));   // 2 m from #2
            Down(s, s.Members[1], 10f);
            s.Tick(); s.Tick(); s.Tick();
            Assert.True(Sensed(s, s.Members[2], Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "his friend went down beside him");
            Assert.False(Sensed(s, s.Members[1], Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "not on the man who fell");
        }

        /// <summary>
        /// ⭐ <c>R-3039</c> S1 (docs/DESIGN_System_State_Inventory.md §6 #13) — the squad sense's memory survives a checkpoint restored into a
        /// fresh process: two rounds at a man before it, the third after it, in a FRESH <c>SquadSenseChanges</c> ⇒ untenable (the window and
        /// its count are on the man). 🔴 Red-proof: as fields of the sense (its <c>_members</c>), the fresh one started the window again at one
        /// round and the man stayed "tenable" under three rounds in a second.
        /// </summary>
        [Fact]
        public void R3039_TheUntenableWindow_SurvivesACheckpointRestoredIntoAFreshSense()
        {
            var s = new Squad(members: 1);
            var m = s.Members[0];
            Shot(s, m); Shot(s, m);
            Assert.False(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable, out _), "two rounds: still tenable");
            Assert.Equal(2, s.Repo.GetComponentRO<Fdp.Toolkit.Squad.SquadMemberSense>(m).Rounds);

            var kf = Fdp.Toolkit.Replay.WorldKeyframes.Capture(s.Repo, Fdp.Toolkit.Replay.CaptureOptions.Recording);
            using var fresh = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(fresh);
            CognitiveComponentRegistry.RegisterAll(fresh);
            BlueprintTierTable.RegisterAll(fresh);
            if (!fresh.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SensorChangedEvent>())
                fresh.Bus.Register<Fdp.Toolkit.Perception.Events.SensorChangedEvent>();
            Fdp.Toolkit.Replay.WorldKeyframes.Apply(fresh, kf);
            double now = s.Repo.GetSingleton<GlobalTime>().TotalTime + 0.1;

            var sense = new Fdp.Toolkit.Squad.Systems.SquadSenseChanges();
            fresh.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = m, What = Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
            fresh.Bus.SwapBuffers();
            sense.Rounds(fresh, gateOnAuthority: false, now);
            fresh.Bus.SwapBuffers();
            Assert.Contains(fresh.ReadEvents<Fdp.Toolkit.Perception.Events.SensorChangedEvent>().ToArray(),
                            e => e.Unit == m && e.What == Fdp.Toolkit.Perception.Events.SensorChange.PositionUntenable);
        }

        /// <summary>
        /// ⭐ <c>CE-2283</c> (SC-2) — <c>ContactInEngagementArea</c> on the commander, once per contact: a contact entering the squad's arc
        /// raises it (with the contact as Target), staying there does not raise it again, a second contact does, one outside never does; a
        /// squad with no Allow never raises it. ✅ Red-proofs: the once-per-contact memory dropped ⇒ a change every tick; the Allow test
        /// dropped ⇒ the contact outside raises it.
        /// </summary>
        [Fact]
        public void CE2283_ContactInEngagementArea_OncePerContact_OnTheCommander()
        {
            var s = new Squad(members: 2);
            s.Pool(s.Repo.CreateEntity(), new Vector3(0f, 50f, 0f), reporters: 1);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.False(Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.ContactInEngagementArea, out _), "no Allow, no change");

            s.Repo.Bus.Publish(new SetEngagementAreaEvent { Entity = s.Commander, Origin = BehaviorOrigin.Operator, ArcSet = 1, ArcOrigin = Vector3.Zero,
                                                            LeftBearing = 330f, RightBearing = 30f, MaxRange = 200f });   // north, ±30°
            s.ClearPool();
            s.Tick(); s.Tick();
            s.Pool(s.Repo.CreateEntity(), new Vector3(100f, 0f, 0f), reporters: 1);   // east: outside
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.False(Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.ContactInEngagementArea, out _), "outside the arc");
            s.Pool(s.Repo.CreateEntity(), new Vector3(0f, 100f, 0f), reporters: 1);   // north: inside
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.True(Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.ContactInEngagementArea, out double first));
            TickFor(s, 0.5);
            Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.ContactInEngagementArea, out double still);
            Assert.Equal(first, still);   // he stays inside: no second change
            s.Pool(s.Repo.CreateEntity(), new Vector3(10f, 120f, 0f), reporters: 1);   // another man inside
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.ContactInEngagementArea, out double second);
            Assert.True(second > first, "a new contact inside raises it again");
        }

        /// <summary>
        /// ⭐ <c>CE-2283</c> (SC-3) — <c>ContactOutsideSector</c> on the man: a SEEN hostile within 50 m of his arc's origin and outside his
        /// arc; not a civilian, not a heard contact, not one in his arc, not one beyond 50 m. ✅ Red-proofs: the neutral test dropped ⇒ the
        /// civilian flanks him; the arc test dropped ⇒ the man in front does.
        /// </summary>
        [Fact]
        public void CE2283_ContactOutsideSector_ASeenHostileBesideHim_NotACivilianNorOneInHisArc()
        {
            var s = new Squad(members: 1);
            var m = s.Members[0];
            s.Repo.Bus.Publish(new SetEngagementAreaEvent { Entity = m, Origin = BehaviorOrigin.Superior, ArcSet = 1, ArcOrigin = Vector3.Zero,
                                                            LeftBearing = 315f, RightBearing = 45f });   // he watches north
            s.Tick(); s.Tick();
            Entity Contact(Vector3 at, ForceId force)
            {
                var e = s.Repo.CreateEntity();
                s.Repo.AddComponent(e, new EntityInfo { ForceId = force });
                s.Pool(e, at, reporters: 1);
                s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
                return e;
            }
            Contact(new Vector3(0f, 30f, 0f), ForceId.Hostile);      // in front, in his arc
            Contact(new Vector3(30f, -5f, 0f), ForceId.Neutral);     // beside him, a civilian
            Contact(new Vector3(-70f, 0f, 0f), ForceId.Hostile);     // beside him, 70 m off
            Assert.False(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.ContactOutsideSector, out _));
            Contact(new Vector3(30f, -5f, 0f), ForceId.Hostile);     // beside him, a hostile
            Assert.True(Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.ContactOutsideSector, out _), "flanked");
        }

        /// <summary>
        /// ⭐ <c>CE-2283</c> M-2 (SC-8) — <c>FiredOnFromStructure</c>: a round at a man who HEARD the shot 50 m off — its circle asked as one
        /// point survey on the commander's WorldSurvey sensor; 6 of the 9 points in one building ⇒ the change on the commander and a CONTACT
        /// report queued up (the source, firing); 4 of 9 ⇒ nothing. ✅ Red-proofs: the vote threshold at 1 ⇒ the 4-of-9 squad raises it; the
        /// report dropped ⇒ nothing queued.
        /// </summary>
        [Fact]
        public unsafe void CE2283_FiredOnFromStructure_TheHeardShotsCircleInOneBuilding_RaisesItAndReportsUp()
        {
            foreach (int inside in new[] { 6, 4 })
            {
                var s = new Squad(members: 1);
                var m = s.Members[0];
                var mem = new Fdp.Toolkit.Perception.Components.TargetMemory { Count = 1 };
                mem.EntityIds[0] = -1;
                mem.PositionsX[0] = 50f;
                mem.Anonymous[0] = 1;
                mem.SourceClass[0] = 4;   // SmallArms: a shot
                mem.Radius[0] = 5f;
                s.Repo.AddComponent(m, mem);
                if (!s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander))
                    s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Squad.Command.ReportOutbox());
                var answer = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.PointSurvey };
                for (int k = 0; k < 9; k++) answer.Points.Add(new Fdp.Toolkit.Perception.Survey.SurveyPoint { Building = k < inside ? 3 : -1 });
                s.Surveys[Fdp.Toolkit.Squad.Systems.SquadSenseChanges.StructureSite] = answer;
                Shot(s, m);
                s.Tick(); s.Tick();
                bool raised = Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.FiredOnFromStructure, out _);
                var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
                bool reported = false;
                for (int i = 0; i < q.Count; i++)
                    if (q.Items[i].Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Contact && q.Items[i].Report.At == new Vector3(50f, 0f, 0f)
                        && q.Items[i].Report.Activity == Fdp.Toolkit.Squad.Command.ElementActivity.Firing) reported = true;
                Assert.Equal((inside >= 5, inside >= 5), (raised, reported));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2283</c> (SC-5) — <c>SniperFire</c>: a round at a man who sees nothing within 250 m and heard no SHOT centred within it
        /// raises it on him and his commander; a seen contact 100 m off, or a heard shot there, does not; heard FOOTSTEPS there do not count
        /// as the shot. ✅ Red-proofs: the heard-shot test dropped ⇒ fire from a heard rifle at 100 m reads as a sniper; the class test
        /// dropped ⇒ footsteps hide the sniper.
        /// </summary>
        [Fact]
        public unsafe void CE2283_SniperFire_ARoundFromBeyondWhatHeCanPlace()
        {
            foreach (var (what, sniper) in new[] { ("nothing", true), ("seen", false), ("heard shot", false), ("heard steps", true) })
            {
                var s = new Squad(members: 1);
                var m = s.Members[0];
                var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
                if (what != "nothing")
                {
                    mem.Count = 1;
                    mem.EntityIds[0] = what == "seen" ? (long)s.Repo.CreateEntity().PackedValue : -1;
                    mem.PositionsX[0] = 100f;
                    mem.Anonymous[0] = (byte)(what == "seen" ? 0 : 1);
                    mem.SourceClass[0] = (byte)(what == "heard shot" ? 4 : what == "heard steps" ? 1 : 0);
                }
                s.Repo.AddComponent(m, mem);
                Shot(s, m);
                Assert.Equal(sniper, Sensed(s, m, Fdp.Toolkit.Perception.Events.SensorChange.SniperFire, out _));
                Assert.Equal(sniper, Sensed(s, s.Commander, Fdp.Toolkit.Perception.Events.SensorChange.SniperFire, out _));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2261</c> BC-5 (CB-73, §6a) — #1 is shot down before anybody is through: the stack is placed again over the live men — the
        /// next man takes #1's place and goes; nobody stands waiting in the doorway for the dead man. ✅ Red-proof: no re-stack ⇒ the dead #1 is
        /// still the one the flow waits on, and #2 never goes.
        /// </summary>
        [Fact]
        public void CE2261_BC5_AManDownBeforeTheEntry_TheNextTakesHisPlace()
        {
            var s = new Squad(members: 4);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            TickFor(s, 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "#1 goes");
            Down(s, s.Members[0], 0f);
            TickFor(s, 0.2);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[1]), "the next takes his place and goes");
            Near(plan.Stack(1), PostureOf(s, s.Members[2]).Post.Point, "the rest move up one");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13413</c> — the stack CLOSES UP over the men down: six men, the leader last (he stays out: more men than go in); two of the entry
        /// are shot down before anybody is through ⇒ the next man IN THE STACK takes the point and goes, the leader stays last — ⛔ never the leader sent
        /// from the tail to the door because the live men are now no more than the entry. 📐 <c>bc-room-clear</c> (traced): he walked from the tail to the
        /// door (7 s) past the man who stood beside it. 🔴 Red-proof: the stack placed again from the roster ⇒ the leader goes to the door.
        /// </summary>
        [Fact]
        public void CE13413_TwoOfTheStackDown_TheNextInTheStackTakesThePoint_TheLeaderStaysLast()
        {
            var s = new Squad(members: 6);
            s.Surveys[ClearRoomPlay.RoomSite] = DeepRoomAnswer();
            s.Order("{\"Room\":[3,16,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 6f, 10f, 6f, 22f, 0f, 22f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 6);
            for (int k = 0; k < 5; k++) s.Teleport(s.Members[k + 1], plan.Stack(k));   // men 1..5 the stack, in order
            s.Teleport(s.Members[0], plan.Stack(5));                                     // the leader last
            TickFor(s, 0.5);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[1]), "#1 (man 1) goes");
            Down(s, s.Members[1], 0f);
            Down(s, s.Members[3], 0f);   // ⭐ two of the stack down: four left — no more than the entry
            TickFor(s, 0.2);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[2]), "the next IN THE STACK (man 2) takes the point and goes");
            Assert.DoesNotContain(s.Orders, o => o.Entity.Equals(s.Members[0]) && o.IntentId == BehaviorNames.AdvanceTo
                && Vector3.Distance((Vector3)System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)!.Objective, plan.DoorFront) < 1f);
            Near(plan.Stack(3), PostureOf(s, s.Members[0]).Post.Point, "the leader stays LAST, one place up");
        }

        /// <summary>
        /// ⭐ <c>CE-2451</c> (the clearance stall after D-9) — an entry man BREAKS after #1 is through (he flees: he stays where he is, deaf to his
        /// orders); the other three go in to their points ⇒ the room still CLEARS. A broken man is no more able to take his place than a man down
        /// (CB-73's rule, as for `CE2261_BC5_AManDownBeforeTheEntry`): the drill counts him out. 📐 `ts-house-defenders` (stepped): a broken entry man
        /// kept the entry "not placed" for good. ✅ Red-proof: the drill counting a broken man in (`IsInTheFight` alone) ⇒ never cleared.
        /// </summary>
        [Fact]
        public void CE2451_AnEntryManWhoBreaks_AfterTheFirstIsThrough_DoesNotHoldTheRoomForEver()
        {
            var s = new Squad(members: 4);
            var door = RoomDoor(s, Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            s.Surveys[ClearRoomPlay.RoomSite] = RoomAnswer();
            ClearRoom(s);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            for (int i = 0; i < 4; i++) s.Tick();
            s.Repo.SetComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            s.Teleport(s.Members[0], plan.Threshold + new Vector3(0f, 0.2f, 0f));   // #1 across
            TickFor(s, 0.1);

            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.Stress>()) s.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.Stress>();
            s.Repo.AddComponent(s.Members[2], new Fdp.Toolkit.Behavior.Components.Stress { Level = 1f, Broken = 1 });   // #3 breaks in the stack

            for (int round = 0; round < 6; round++)
            {
                for (int k = 0; k < 4; k++)
                {
                    if (k == 2) continue;                                                    // the broken man obeys nothing
                    var adv = s.Orders.LastOrDefault(o => o.Entity.Equals(s.Members[k]) && o.IntentId == BehaviorNames.AdvanceTo);
                    if (adv != null) s.Teleport(s.Members[k], plan.Threshold + new Vector3(0f, 0.2f, 0f));
                }
                TickFor(s, RoomDrill.FlowSeconds + 0.1);
            }
            for (int k = 0; k < 4; k++) if (k != 2) s.Teleport(s.Members[k], plan.Point(k));
            TickFor(s, RoomDrill.EnterTimeoutSeconds + RoomDrill.ClearSeconds + 1.0);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseCleared, s.Phase);
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear));
        }

        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload RoomAnswer(bool small = false)
        {
            var a = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 4, CentreX = 3f, CentreY = 13f });
            a.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom { Building = 4, Index = 0, Indoors = true, Corners = new[] { 20f, 10f, 26f, 10f, 26f, 16f, 20f, 16f } });   // another room
            a.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
            {
                Building = 4, Index = 1, Indoors = true, FloorZ = 0f,
                Corners = small ? new[] { 0f, 10f, 3f, 10f, 3f, 13f, 0f, 13f } : new[] { 0f, 10f, 6f, 10f, 6f, 16f, 0f, 16f },
            });
            if (small)
            {
                a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 4, Kind = 2, RoomA = 1, RoomB = -1, X = 1.5f, Y = 10f, Width = 1f });
                return a;
            }
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 4, Kind = 1, RoomA = 1, RoomB = -1, X = 5f, Y = 10f, Width = 1f });   // a window
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 4, Kind = 0, RoomA = 1, RoomB = -1, X = 1.5f, Y = 10f, Width = 1f, IsDoor = true, DoorKey = "t/H/front" });
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 4, Kind = 2, RoomA = 1, RoomB = 0, X = 3f, Y = 16f, Width = 1f });
            return a;
        }

        private static readonly float[] BigRoom = { 0f, 10f, 6f, 10f, 6f, 16f, 0f, 16f };

        /// <summary>The terrain door "t/H/front" in <paramref name="state"/>, as SimHost's terrain-object entities carry it.</summary>
        private static Entity RoomDoor(Squad s, Fdp.Toolkit.Terrain.TerrainDoorState state)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            s.Repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            var door = s.Repo.CreateEntity();
            s.Repo.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = state });
            s.Repo.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = "t/H/front" });
            return door;
        }

        private static void ClearRoom(Squad s) => s.Order("{\"Room\":[3,13,0]}", BehaviorNames.ClearRoom);

        /// <summary>Time passes: <paramref name="seconds"/> of 16 ms frames (⚠ not <c>Ticks(s, n)</c>, which counts FRAMES).</summary>
        private static void TickFor(Squad s, double seconds) { for (int i = 0; i < (int)(seconds / 0.016) + 1; i++) s.Tick(); }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> / <c>CE-13018</c> (Trench Fighting §4a, stage A) — four AssaultRiflemen 30 m short of an enemy in a trench (three bays,
        /// 1.5 m deep, the bay ask answered at the enemy): #2 goes to a point 8 m back from the ENTRY bay (the bay nearest the squad) and throws an
        /// M67 (his frag mount) at its floor; the file holds until the bang; then each man gets a HOLE post at a bay (the climb in, CE-13040), #1 the
        /// entry bay; #1 in it ⇒ the squad is in the trench. First the whole file closes up to a line 8 m short of the entry bay (Approach). ✅ Red-proofs:
        /// the bang wait dropped ⇒ the posts before the bang; Hole left off ⇒ no climb; the approach skipped ⇒ #2 walks up alone.
        /// </summary>
        [Fact]
        public void CE13049_TrenchClear_AGrenadeAtTheEntryBay_ThenTheFileJumpsIn_EachOnAHolePost()
        {
            var s = new Squad(members: 4);
            AssaultRiflemen(s);
            var bays = new[] { new Vector3(30f, 0f, -1.5f), new Vector3(32.5f, 0f, -1.5f), new Vector3(35f, 0f, -1.5f) };
            s.HolesNear = _ => bays;
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(32f, 0f, -1.5f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(32f, 0f, -1.5f), reporters: 1);
            Assert.True(GrenadeCheck.Carried(s.Repo, s.Members[1], RoomGrenadeKind.Fragmentation, out int frag, out _, out _), "#2 carries M67s");
            s.Order("{}", BehaviorNames.TrenchClear);
            TickFor(s, 0.5);
            Assert.Equal(TrenchClearManeuver.PhaseGrenade, s.Phase);
            // ⭐ APPROACH — the whole file closes up to a line 8 m short of the entry bay, square to it, before anyone throws
            for (int k = 0; k < 4; k++)
            {
                var to = AdvanceOf(s, s.Members[k]);
                Assert.InRange(to.X, 21f, 23f);
                Assert.Equal(-(k - 1.5f) * TrenchClearPlay.ApproachSpacingMetres, to.Y, 1);   // a line square to the bay, #1 to #4 spaced 2.5 m
                s.Teleport(s.Members[k], new Vector3(to.X, to.Y, 0f));
            }
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.FireAtPoint);
            TickFor(s, 0.2);
            var throwFrom = AdvanceOf(s, s.Members[1]);
            Assert.InRange(Vector3.Distance(new Vector3(throwFrom.X, throwFrom.Y, 0f), new Vector3(30f, 0f, 0f)), 7.5f, 8.5f);
            Assert.True(throwFrom.X < 30f, "thrown from the squad's side of the entry bay");
            s.Teleport(s.Members[1], new Vector3(throwFrom.X, throwFrom.Y, 0f));
            TickFor(s, 0.1);
            var fire = FireOf(s, s.Members[1]);
            Assert.Equal(frag, fire.Mount);
            Assert.Equal(1, fire.Rounds);
            Assert.InRange(fire.X, 29.9f, 30.1f);
            var mount = Fdp.Toolkit.Combat.PersonHands.MountEntity(s.Repo, s.Members[1], frag);
            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(mount).Ammo--;   // the throw
            var m67 = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(s.Repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(), TkbEntityTypes.Munition_M67Grenade).Warhead!;
            double bang = (m67.FuzeDelayS > 0f ? m67.FuzeDelayS : 1.5f) + 8.0 / TrenchClearPlay.ThrowSpeed + TrenchClearPlay.AfterBangSeconds;
            TickFor(s, bang - 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseGrenade, s.Phase);   // the file holds for the bang (the fuze + the flight)
            TickFor(s, 0.6);
            Assert.Equal(TrenchClearManeuver.PhaseEntering, s.Phase);
            var lead = PostureOf(s, s.Members[0]);
            Assert.True(lead.Post.Hole, "#1's post is a hole: his move may climb in");
            Near(bays[0], lead.Post.Point, "#1 to the entry bay");
            for (int k = 1; k < 4; k++) Assert.True(PostureOf(s, s.Members[k]).Post.Hole, $"man {k} jumps in too");
            Near(bays[1], PostureOf(s, s.Members[1]).Post.Point, "#2 the next bay");
            TickFor(s, 0.1);
            Assert.Equal(TrenchClearManeuver.PhaseEntering, s.Phase);   // on the ground beside it is not IN it
            s.Teleport(s.Members[0], bays[0]);
            InAFightingPosition(s, s.Members[0], bays[0]);
            TickFor(s, 0.1);
            Assert.Equal(TrenchClearManeuver.PhaseInTrench, s.Phase);
        }

        private static Fdp.Toolkit.Spatial.Eqs.EqsResult TrenchVertex(Vector3 at, Fdp.Toolkit.Spatial.Eqs.CoverKind kind, Vector2 leg, float score) => new()
        {
            PositionX = at.X, PositionY = at.Y, PositionZ = at.Z, Score = score, EntityId = 0,
            Kind = Fdp.Toolkit.Spatial.Eqs.EqsResult.EncodeKind(kind), SignatureToken = Fdp.Toolkit.Terrain.TrenchSections.EncodeHeading(leg),
        };

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> stage B (Trench Fighting §4; CE-13043's <c>TrenchAhead</c>) — in the trench, the file walks it corner by corner: #1 asks the
        /// corner ahead, holds 9 m short of it (the rest where he asked from, all kept to the works), no enemy known near it ⇒ straight round it onto the
        /// leg AWAY from him (never back along his own), asks again; the next answer is the trench's END ⇒ he goes there and the trench is cleared
        /// (Success). ✅ Red-proofs: the back-leg filter dropped ⇒ he turns back; KeepToWorks off ⇒ the file climbs out.
        /// </summary>
        [Fact]
        public void CE13049_StageB_TheFileWalksTheTrench_CornerByCorner_ToItsEnd()
        {
            var s = new Squad(members: 4);
            var bays = new[] { new Vector3(30f, 0f, -1.5f), new Vector3(32.5f, 0f, -1.5f), new Vector3(35f, 0f, -1.5f), new Vector3(37.5f, 0f, -1.5f) };
            s.HolesNear = _ => bays;
            var corner = new Vector3(42f, 0f, -1.5f);
            var end = new Vector3(42f, 15f, -1.5f);
            // ⭐ as CE-13043 answers: TrenchAhead NEVER the leg he came by (an end's only leg excepted); TrenchCornersNear every leg, both ways
            s.TrenchAheadOf = (from, toward) => from.Y < 2f
                ? new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) }     // the leg round it
                : new[] { TrenchVertex(end, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchEnd, new Vector2(0f, -1f), 25f) };
            s.TrenchNearOf = from => from.Y < 2f
                ? new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(-1f, 0f), 30f),     // back along his leg
                          TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) }
                : new[] { TrenchVertex(end, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchEnd, new Vector2(0f, -1f), 25f),
                          TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 27f) };
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(32f, 0f, -1.5f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(32f, 0f, -1.5f), reporters: 1);
            s.Order("{}", BehaviorNames.TrenchClear);
            TickFor(s, 0.5);
            for (int k = 0; k < 4; k++) { var to = AdvanceOf(s, s.Members[k]); s.Teleport(s.Members[k], new Vector3(to.X, to.Y, 0f)); }   // the approach
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseEntering, s.Phase);   // none carries a grenade here: straight in
            for (int k = 0; k < 4; k++) { s.Teleport(s.Members[k], bays[k]); InAFightingPosition(s, s.Members[k], bays[k]); }
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseInTrench, s.Phase);
            var hold = AdvanceToOf(s, s.Members[0]);
            Near(new Vector3(33f, 0f, -1.5f), hold.Objective, "#1 holds 9 m short of the corner (past an M67's 7.6 m lethal radius)");
            Assert.Equal(1, hold.KeepToWorks);
            Near(new Vector3(30.5f, 0f, -1.5f), AdvanceToOf(s, s.Members[2]).Objective, "the file stacks behind #1 ON the leg it came by (2.5 m behind the hold)");
            Assert.Equal(1, AdvanceToOf(s, s.Members[2]).KeepToWorks);
            s.Teleport(s.Members[0], new Vector3(33f, 0f, -1.5f));
            TickFor(s, 0.3);
            Near(new Vector3(42f, 3f, -1.5f), AdvanceToOf(s, s.Members[0]).Objective, "round the corner onto the leg away from him");
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.FireAtPoint);   // nobody here carries a grenade: straight round
            s.Teleport(s.Members[0], new Vector3(42f, 3f, -1.5f));
            TickFor(s, 0.3);
            Near(new Vector3(42f, 6f, -1.5f), AdvanceToOf(s, s.Members[0]).Objective, "on toward the trench's end: holds 9 m short of it too");
            s.Teleport(s.Members[0], new Vector3(42f, 6f, -1.5f));
            TickFor(s, 0.3);
            Near(end, AdvanceToOf(s, s.Members[0]).Objective, "then into the end bay itself — its last 6 m are cleared, not assumed");
            s.Teleport(s.Members[0], end);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 30 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "the trench's end reached: cleared");
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — the corner grenade WAITS while a squad mate is in its burst now, even though his place in the file is safe: 📐 front-trench-clear
        /// (traced) — a man who climbed in late at the entry bay walked the boards past the corner toward the file and stood 2.9 m from the aim at the throw
        /// (R3), judged only at his stack point. Here man 3 stands 1 m from the aim: no throw, #1 still holds; he walks back to the file ⇒ the throw.
        /// 🔴 Red-proof: the check at where the men ARE removed ⇒ the throw with him in the burst.
        /// </summary>
        [Fact]
        public void CE13049_ACornerGrenade_Waits_WhileASquadMateIsInItsBurst()
        {
            var s = new Squad(members: 4);
            var bays = new[] { new Vector3(30f, 0f, -1.5f), new Vector3(32.5f, 0f, -1.5f), new Vector3(35f, 0f, -1.5f), new Vector3(37.5f, 0f, -1.5f) };
            s.HolesNear = _ => bays;
            var corner = new Vector3(42f, 0f, -1.5f);
            s.TrenchAheadOf = (from, toward) => new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) };
            s.TrenchNearOf = from => new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(-1f, 0f), 30f),
                                             TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) };
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(32f, 0f, -1.5f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(32f, 0f, -1.5f), reporters: 1);
            s.Order("{}", BehaviorNames.TrenchClear);
            TickFor(s, 0.5);
            for (int k = 0; k < 4; k++) { var to = AdvanceOf(s, s.Members[k]); s.Teleport(s.Members[k], new Vector3(to.X, to.Y, 0f)); }   // the approach
            TickFor(s, 0.3);
            for (int k = 0; k < 4; k++) { s.Teleport(s.Members[k], bays[k]); InAFightingPosition(s, s.Members[k], bays[k]); }
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseInTrench, s.Phase);
            AssaultRiflemen(s);   // ⭐ armed only now: the entry went straight in, the corner is grenaded
            var hold = AdvanceToOf(s, s.Members[0]).Objective;
            s.Teleport(s.Members[0], (Vector3)hold);
            s.Teleport(s.Members[3], new Vector3(42f, 2f, -1.5f));   // ⭐ man 3 round the corner, 1 m from the aim (3 m down the leg)
            TickFor(s, 0.5);
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.FireAtPoint);
            Near((Vector3)hold, AdvanceToOf(s, s.Members[0]).Objective, "#1 still holds short of the corner — never round it while the grenade waits");
            s.Teleport(s.Members[3], bays[1]);   // back behind, in the file
            TickFor(s, 0.5);
            s.Teleport(s.Members[1], (Vector3)AdvanceToOf(s, s.Members[1]).Objective);   // the thrower at his own stack point
            TickFor(s, 0.5);
            Assert.Contains(s.Orders, o => o.IntentId == BehaviorNames.FireAtPoint && o.Entity.Equals(s.Members[1]));   // ⭐ he is clear: the grenade goes
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — a man still on the SURFACE when #1 is in climbs in first, on a hole post at a bay, before he takes his place in the file; once in
        /// he walks the boards with it, and stays counted IN while he walks between bays (the occupant drops then). 📐 front-trench-junction (traced): the B team
        /// (the Grenadier with the squad's last grenade among them) stood on the surface 8 m off the trench for the whole clear, because a walk along the
        /// boards never climbs in, and the junction went ungrenaded (J1). 🔴 Red-proof: no climb-in order ⇒ man 3's order is a walk to his stack point.
        /// </summary>
        [Fact]
        public void CE13049_AManStillOnTheSurface_ClimbsInFirst_ThenTakesHisPlaceInTheFile()
        {
            var s = new Squad(members: 4);
            var bays = new[] { new Vector3(30f, 0f, -1.5f), new Vector3(32.5f, 0f, -1.5f), new Vector3(35f, 0f, -1.5f), new Vector3(37.5f, 0f, -1.5f) };
            s.HolesNear = _ => bays;
            var corner = new Vector3(42f, 0f, -1.5f);
            s.TrenchAheadOf = (from, toward) => new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) };
            s.TrenchNearOf = from => new[] { TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(-1f, 0f), 30f),
                                             TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, new Vector2(0f, 1f), 30f) };
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(32f, 0f, -1.5f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(32f, 0f, -1.5f), reporters: 1);
            s.Order("{}", BehaviorNames.TrenchClear);
            TickFor(s, 0.5);
            for (int k = 0; k < 4; k++) { var to = AdvanceOf(s, s.Members[k]); s.Teleport(s.Members[k], new Vector3(to.X, to.Y, 0f)); }   // the approach
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseEntering, s.Phase);
            for (int k = 0; k < 3; k++) { s.Teleport(s.Members[k], bays[k]); InAFightingPosition(s, s.Members[k], bays[k]); }
            s.Teleport(s.Members[3], new Vector3(36f, -8f, 0f));   // ⭐ man 3 still up on the surface, 8 m off the trench
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseInTrench, s.Phase);
            Assert.Equal(1, AdvanceToOf(s, s.Members[2]).KeepToWorks);   // the men in it file along the boards
            var up = PostureOf(s, s.Members[3]);
            Assert.True(up.Post.Hole, "the man on the surface gets a hole post: his move climbs in over the edge");
            Assert.Contains(bays, b => Vector3.Distance(b, (Vector3)up.Post.Point) < 0.1f);   // at one of the bays
            InAFightingPosition(s, s.Members[3], bays[3]);
            s.Teleport(s.Members[3], bays[3]);
            TickFor(s, 0.3);
            Assert.Equal(1, AdvanceToOf(s, s.Members[3]).KeepToWorks);   // in: his place in the file, along the boards
            s.Repo.RemoveComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>(s.Members[3]);   // walking the boards between bays
            s.Teleport(s.Members[0], AdvanceToOf(s, s.Members[0]).Objective);   // #1 reaches his hold: the orders are issued again
            TickFor(s, 0.3);
            Assert.Equal(1, AdvanceToOf(s, s.Members[3]).KeepToWorks);   // ⭐ still counted IN — never sent back to climb in again
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — the file's hold and stack lie ALONG THE TRENCH, round the corner it last rounded: the trench came from the west to a bend at (0,0)
        /// and runs north from it to the next corner (0,9). 4 m back from (0,9) is (0,5) on this leg; 12 m back passes the bend and lies 3 m along the leg before
        /// it, (−3,0) — ⛔ never (0,−3), straight on over the top (📐 front-trench-junction R2: a 9 m leg into the junction, the Automatic Rifleman's stack point
        /// past the bend, on the surface; he climbed out to it). Before any corner is rounded the leg is straight. 🔴 Red-proof: the straight line ⇒ (0,−3).
        /// </summary>
        [Fact]
        public void CE13049_TheStack_RunsRoundTheCornerTheFileRounded_NeverStraightOverTheTop()
        {
            var p = new TrenchClearParams { Corner = new Vector3(0f, 9f, 0.5f), Back = new Vector3(0f, -1f, 0f), PrevCorner = new Vector3(0f, 0f, 0.5f), PrevBack = new Vector3(-1f, 0f, 0f) };
            Near(new Vector3(0f, 5f, 0.5f), TrenchClearPlay.AlongBack(ref p, 4f), "on this leg, short of the bend");
            Near(new Vector3(-3f, 0f, 0.5f), TrenchClearPlay.AlongBack(ref p, 12f), "past the bend: on round it, along the leg before");
            p.HoldAt = TrenchClearPlay.AlongBack(ref p, TrenchClearPlay.HoldShort(ref p));
            Near(new Vector3(-(6.5f + 1f + 1.5f * 3f - 9f), 0f, 0.5f), TrenchClearPlay.StackPoint(ref p, 4), "the stack man of rank 4 (5.5 m behind the 6.5 m hold, 12 m from the corner): round the bend too");
            Near(new Vector3(0f, 9f - 7.5f, 0.5f), TrenchClearPlay.StackPoint(ref p, 1), "the foremost bomber (rank 1): ON the leg, 1 m behind #1");
            // ⭐ a leg too short for the hold AND the foremost bomber (9 m < 9 + 2.5): #1 holds 2.5 m short of the bend, so the bomber's stack point (1 m behind) is ON the leg
            Assert.Equal(9f - 2.5f, TrenchClearPlay.HoldShort(ref p), 3);
            var longLeg = new TrenchClearParams { Corner = new Vector3(0f, 18f, 0.5f), Back = new Vector3(0f, -1f, 0f), PrevCorner = new Vector3(0f, 0f, 0.5f), PrevBack = new Vector3(-1f, 0f, 0f) };
            Assert.Equal(TrenchClearPlay.HoldShortMetres, TrenchClearPlay.HoldShort(ref longLeg), 3);   // a long leg: the full 9 m
            var first = new TrenchClearParams { Corner = new Vector3(0f, 9f, 0.5f), Back = new Vector3(0f, -1f, 0f) };
            Near(new Vector3(0f, -3f, 0.5f), TrenchClearPlay.AlongBack(ref first, 12f), "no corner rounded yet: the straight leg the file entered on");
        }

        /// <summary>⭐ CE-13049 — the man holds the fighting position at <paramref name="at"/> (what the fighting-position system marks on him there).</summary>
        private static void InAFightingPosition(Squad s, Entity m, Vector3 at)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FightingPositionOccupant>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            s.Repo.AddComponent(m, new Fdp.Toolkit.Terrain.FightingPositionOccupant { At = at, LipFacing = new Vector2(1f, 0f), Depth = 1.5f });
        }

        /// <summary>
        /// ⭐ <c>CE-13049</c> — the hold lies ON the leg he came by even when he stands off its centre line: 📐 logged on front-trench-clear, #1 at (603.94, 109.58)
        /// beside corner 1 (605,110) is 1.2 m off the leg (590,100) → (605,110), and "back toward him" points 13° off it — 9 m along that put the hold and the
        /// throwing point 2.5 m off the trench, on the surface. The leg's own heading comes from the TrenchCornersNear answer at the corner. 🔴 Red-proof:
        /// BackLeg skipped ⇒ the heading toward him.
        /// </summary>
        [Fact]
        public void CE13049_TheHold_LiesOnTheLegHeCameBy_EvenWhenHeStandsOffItsLine()
        {
            var corner = new Vector3(605f, 110f, 0.5f);
            var p = new TrenchClearParams { Corner = corner };
            var lead = new Vector3(603.94214f, 109.58477f, 0.92f);
            var along = Vector2.Normalize(new Vector2(-15f, -10f));      // the leg (605,110) → (590,100)
            var next = Vector2.Normalize(new Vector2(15f, -10f));        // the leg on, (605,110) → (620,100)
            var answers = new[]
            {
                TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, along, 30f),
                TrenchVertex(corner, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchCorner, next, 30f),
            };
            p.Back = Vector3.Normalize(new Vector3(lead.X - corner.X, lead.Y - corner.Y, 0f));   // what PickCorner leaves: toward him
            TrenchClearPlay.BackLeg(ref p, answers, lead);
            Assert.InRange(Vector2.Dot(new Vector2(p.Back.X, p.Back.Y), along), 0.999f, 1.001f);
            var hold = corner + p.Back * TrenchClearPlay.HoldShortMetres;
            // ON the leg's line (590,100) → (605,110): the distance from the line is ~0
            var a0 = new Vector2(590f, 100f); var ab = new Vector2(15f, 10f);
            var h2 = new Vector2(hold.X, hold.Y) - a0;
            float off = MathF.Abs(h2.X * ab.Y - h2.Y * ab.X) / ab.Length();
            Assert.True(off < 0.05f, $"the hold is {off:0.00} m off the trench line");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13049</c> — the JUNCTION drill (Trench Fighting §4; the realism steer row 4): coming along a trench from the west to a junction at (42,0) whose
        /// trench goes on east (toward the enemy) and whose branch runs south, the play takes the leg east and marks the branch; past the junction the file's LAST
        /// man stays ON it as the rear guard (a watch post there) while #1 goes on east. 🔴 Red-proofs: the branch not recorded ⇒ no rear guard; the rear guard not
        /// ordered ⇒ the last man follows the file.
        /// </summary>
        [Fact]
        public void CE13049_AtAJunction_TheBranchIsMarked_AndTheLastManStaysAsItsRearGuard()
        {
            var junction = new Vector3(42f, 0f, -1.5f);
            // the leg choice itself: east is taken, south is the branch
            var p = new TrenchClearParams { Toward = new Vector3(70f, 0f, -1.5f) };
            Assert.True(TrenchClearPlay.PickCorner(ref p, new[]
            {
                TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(1f, 0f), 30f),
                TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(0f, -1f), 30f),
            }, new Vector3(30f, 0f, -1.5f)));
            Assert.Equal(1f, p.Leg.X, 3);
            Assert.Equal(-1f, p.Branch.Y, 3);

            var s = new Squad(members: 4);
            var bays = new[] { new Vector3(30f, 0f, -1.5f), new Vector3(32.5f, 0f, -1.5f), new Vector3(35f, 0f, -1.5f), new Vector3(37.5f, 0f, -1.5f) };
            s.HolesNear = _ => bays;
            var end = new Vector3(60f, 0f, -1.5f);
            s.TrenchAheadOf = (from, toward) => from.X < 41f
                ? new[] { TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(1f, 0f), 30f),
                          TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(0f, -1f), 30f) }
                : new[] { TrenchVertex(end, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchEnd, new Vector2(-1f, 0f), 25f) };
            s.TrenchNearOf = from => from.X < 41f
                ? new[] { TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(-1f, 0f), 30f),
                          TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(1f, 0f), 30f),
                          TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(0f, -1f), 30f) }
                : new[] { TrenchVertex(end, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchEnd, new Vector2(-1f, 0f), 25f),
                          TrenchVertex(junction, Fdp.Toolkit.Spatial.Eqs.CoverKind.TrenchJunction, new Vector2(1f, 0f), 27f) };
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(55f, 0f, -1.5f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(55f, 0f, -1.5f), reporters: 1);
            s.Order("{}", BehaviorNames.TrenchClear);
            TickFor(s, 0.5);
            for (int k = 0; k < 4; k++) { var to = AdvanceOf(s, s.Members[k]); s.Teleport(s.Members[k], new Vector3(to.X, to.Y, 0f)); }
            TickFor(s, 0.3);
            for (int k = 0; k < 4; k++) { s.Teleport(s.Members[k], bays[k]); InAFightingPosition(s, s.Members[k], bays[k]); }
            TickFor(s, 0.3);
            Assert.Equal(TrenchClearManeuver.PhaseInTrench, s.Phase);
            s.Teleport(s.Members[0], AdvanceToOf(s, s.Members[0]).Objective);   // to the hold point
            TickFor(s, 0.3);
            s.Teleport(s.Members[0], AdvanceToOf(s, s.Members[0]).Objective);   // round the junction, east
            TickFor(s, 0.3);
            Near(junction, PostureOf(s, s.Members[3]).Post.Point, "the file's last man stays ON the junction: its rear guard");
            Assert.True(PostureOf(s, s.Members[3]).Post.Hole, "a fighting-position post: he holds the boards (📐 a cover search from the junction sent him out of the trench)");
            Assert.True(((Vector3)AdvanceToOf(s, s.Members[0]).Objective).X > 42f, "#1 goes on east, past the junction");
        }

        private static AdvanceToParamsJsonDto AdvanceToOf(Squad s, Entity m)
        {
            var o = s.Orders.Last(x => x.Entity.Equals(m) && (x.IntentId == BehaviorNames.AdvanceTo || x.IntentId == BehaviorNames.CombatPosture));
            Assert.Equal(BehaviorNames.AdvanceTo, o.IntentId);
            return System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
        }

        /// <summary>⭐ <c>CE-13049</c> — the enemy holds no trench (the bay ask answers nothing): the trench assault ends at once, Success — the attack
        /// ends as before it existed. ✅ Red-proof: an empty answer left as "still finding" ⇒ the play runs on.</summary>
        [Fact]
        public void CE13049_TrenchClear_NoTrenchAtTheEnemy_EndsAtOnce()
        {
            var s = new Squad(members: 4);
            s.HolesNear = _ => Array.Empty<Vector3>();
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(30f, 0f, 0f), reporters: 1);
            s.Order("{}", BehaviorNames.TrenchClear);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 30 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done, "no trench there: nothing to clear");
            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.DoesNotContain(s.Orders, o => o.IntentId == BehaviorNames.AdvanceTo || o.IntentId == BehaviorNames.FireAtPoint);
        }

        /// <summary>
        /// ⭐ <c>CE-2257</c> BC-1 (CB-50, CB-51, CB-52) — the plan, pure: the stack stands outside the wall on the side with LESS room (the
        /// door is 1.5 m from the west wall, 4.5 m from the east), #1 nearest the door; #1 goes to the open (east) side, #2 to the stack's side,
        /// #3 / #4 half as far, all inside the room; each sector looks into the room; a small room — or a squad of two — is a two-man entry.
        /// ✅ Red-proofs: the stack side flipped ⇒ the stack east of the door; the two-man rule dropped ⇒ four into the 9 m² room.
        /// </summary>
        [Fact]
        public void CE2257_BC1_RoomEntryPlan_StacksOnTheShortSide_EachManToHisPoint_TwoManForASmallRoom()
        {
            var plan = RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            Assert.Equal(4, plan.Entry);
            for (int k = 0; k < 4; k++)
            {
                var st = plan.Stack(k);
                Assert.True(st.Y < 10f && st.X < 1.5f - 0.5f, $"stack {k} outside, west of the door: {st}");
                Assert.True(RoomEntryPlan.Inside(BigRoom, new Vector2(plan.Point(k).X, plan.Point(k).Y)), $"point {k} inside: {plan.Point(k)}");
                float b = plan.Facing(k) * MathF.PI / 180f;
                Assert.True(MathF.Cos(b) > 0f, $"sector {k} looks into the room (north): {plan.Facing(k)}");
            }
            Near(new Vector3(0.4f, 9.2f, 0f), plan.Stack(0), "#1 0.6 m past the jamb, 0.8 m off the wall (CE-2334: on the mesh, not its edge)");
            Assert.Equal(0.8f, plan.Stack(0).X - plan.Stack(1).X, 3);
            Assert.True(plan.Point0.X > 1.5f && plan.Point1.X < 1.5f, "#1 to the open side, #2 to the stack's side");
            Assert.Equal(12f, plan.Point0.Y, 3);   // a third in
            Assert.Equal(13f, plan.Point2.Y, 3);   // halfway
            Assert.Equal((50f, 45f), (RoomEntryPlan.Result.HalfWidth(0), RoomEntryPlan.Result.HalfWidth(2)));

            Assert.Equal(2, RoomEntryPlan.Plan(new[] { 0f, 10f, 3f, 10f, 3f, 13f, 0f, 13f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4).Entry);
            Assert.Equal(2, RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 2).Entry);
            Assert.Equal(3, RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 3).Entry);
        }

        /// <summary>
        /// ⭐ <c>CE-2334</c> CB-64 — the stack stands INSIDE the room it stands in. Room A (x 0…7, y 6…10) entered from the hallway by its
        /// door at (3.5, 6): CB-50 puts the stack west, but 3.15 m of hallway (0.35 m clear of its wall) cannot hold four men, so it stands
        /// east — all six there in a 14 m hallway; in a 7 m hallway neither side holds them all, so the stack SPLITS: three west, three
        /// east of the door. Every stack point stays clear of the hallway's walls; from outside nothing changes. 📐 Measured on
        /// <c>bc-house-clear</c>: the unbounded stack put two men outside the house's front wall, one in its doorway, blocking the next
        /// entry man for good. ✅ Red-proof: the bound dropped ⇒ stack points past the hallway's end.
        /// </summary>
        [Fact]
        public void CE2334_CB64_TheStackStandsInTheRoomItStandsIn_AndSplitsWhenOneSideCannotHoldIt()
        {
            float[] roomA = { 0f, 6f, 7f, 6f, 7f, 10f, 0f, 10f };
            float[] longHall = { 0f, 4f, 14f, 4f, 14f, 6f, 0f, 6f }, shortHall = { 0f, 4f, 7f, 4f, 7f, 6f, 0f, 6f };
            var door = new Vector2(3.5f, 6f);
            bool Clear(float[] hall, Vector3 at) => at.X >= hall[0] + RoomEntryPlan.StackWallClearMetres - 1e-3f
                && at.X <= hall[2] - RoomEntryPlan.StackWallClearMetres + 1e-3f && at.Y >= 4f + RoomEntryPlan.StackWallClearMetres - 1e-3f
                && at.Y <= 6f - RoomEntryPlan.StackWallClearMetres + 1e-3f;

            var outside = RoomEntryPlan.Plan(roomA, 0f, door, 1f, inFight: 6);
            Assert.Equal(0, outside.Fit);
            Assert.True(outside.Stack(5).X < 0f, $"from outside the stack is unbounded: {outside.Stack(5)}");

            var east = RoomEntryPlan.Plan(roomA, 0f, door, 1f, inFight: 6, longHall);
            for (int k = 0; k < 6; k++)
            {
                Assert.True(east.Stack(k).X > door.X, $"man {k} east of the door (the west side cannot hold the entry): {east.Stack(k)}");
                Assert.True(Clear(longHall, east.Stack(k)), $"man {k} inside the hallway: {east.Stack(k)}");
            }

            var split = RoomEntryPlan.Plan(roomA, 0f, door, 1f, inFight: 6, shortHall);
            Assert.Equal(3, split.Fit);
            for (int k = 0; k < 6; k++)
            {
                Assert.True(Clear(shortHall, split.Stack(k)), $"man {k} inside the short hallway: {split.Stack(k)}");
                Assert.True((split.Stack(k).X < door.X) == (split.Stack(0).X < door.X) == (k < 3), $"man {k} on {(k < 3 ? "the stack's" : "the far")} side: {split.Stack(k)}");
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2257</c> BC-1 (CB-48…CB-55) — the drill through the real brain: one survey of the room's point; the squad stacks on the
        /// DOOR (not the nearer window); stacked, #1 is sent to open it (<c>BreachDoor</c> with its key) while the rest hold the stack; the door
        /// open, the entry men go one after another 0.6 s apart, each to his point with his sector; with every man there and a hostile in the
        /// room it is not clear; with none for 3 s PROGRESS RoomClear — and the squad HOLDS the room (the play stays running, CB-55). ✅
        /// Red-proofs: the portal-kind filter dropped ⇒ the stack on the window; the flow released at once ⇒ #2 in with #1; the hostile check
        /// dropped ⇒ RoomClear with an enemy in the room.
        /// </summary>
        /// <summary>⭐ CE-2436 (R-2116) — stamp pooled contact <paramref name="slot"/> as seen at <paramref name="tick"/> (the perception clock).</summary>
        private static void SeenAt(Squad s, int slot, uint tick)
        {
            ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
            System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16)[slot].LastSeenTick = tick;
        }

        private static void SeenNow(Squad s, int slot) => SeenAt(s, slot, Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo));

        [Fact]
        public void CE2257_BC1_ClearRoom_StacksOnTheDoor_OpensIt_FlowsInOneByOne_AndReportsTheRoomClear()
        {
            var s = new Squad(members: 4);
            var door = RoomDoor(s, Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            s.Surveys[ClearRoomPlay.RoomSite] = RoomAnswer();
            ClearRoom(s);
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(StackAndRoomEntryManeuver.ManeuverKind, s.Kind);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseStacking, s.Phase);
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, ClearRoomPlay.RoomSite).IsNull, "the survey goes once read");
            var plan = RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) Near(plan.Stack(k), PostureOf(s, s.Members[k]).Post.Point, $"man {k} on the door's stack");

            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Stack(k));
            s.Orders.Clear();
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(StackAndRoomEntryManeuver.PhaseBreaching, s.Phase);
            var breach = s.Orders.Last(o => o.Entity.Equals(s.Members[0]));
            Assert.Equal(BehaviorNames.BreachDoor, breach.IntentId);
            var dto = System.Text.Json.JsonSerializer.Deserialize<BreachDoorParamsJsonDto>(breach.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal("t/H/front", dto.Door.ToString());
            Near(plan.Stack(1), PostureOf(s, s.Members[1]).Post.Point, "#2 holds the stack");

            s.Repo.SetComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            Near(plan.DoorFront, AdvanceOf(s, s.Members[0]), "#1 goes first — square to the door (CE-2334)");
            Near(new Vector3(1.5f, 9f, 0f), plan.DoorFront, "the door front: 1 m outside");
            Near(new Vector3(1.5f, 11f, 0f), plan.Threshold, "the threshold: 1 m in through the door");
            Near(plan.Stack(1), PostureOf(s, s.Members[1]).Post.Point, "#2 not yet");
            s.Teleport(s.Members[0], plan.DoorFront);
            TickFor(s, 0.1);
            Near(plan.Threshold, AdvanceOf(s, s.Members[0]), "#1 at the door: straight through");
            TickFor(s, 1.0);
            Assert.Equal(BehaviorNames.CombatPosture, s.Orders.Last(o => o.Entity.Equals(s.Members[1])).IntentId);   // still his stack order
            Near(plan.Stack(1), PostureOf(s, s.Members[1]).Post.Point, "#2 waits while #1 is in the doorway (CE-2334: one man in it at a time)");
            s.Teleport(s.Members[0], plan.Threshold + new Vector3(0f, 0.2f, 0f));   // #1 across
            TickFor(s, 0.1);
            Near(plan.Point(0), PostureOf(s, s.Members[0]).Post.Point, "#1 across: to his point");
            Near(plan.DoorFront, AdvanceOf(s, s.Members[1]), "#2 goes once #1 is through");
            Near(plan.Stack(2), PostureOf(s, s.Members[2]).Post.Point, "#3 not yet");
            for (int k = 1; k < 4; k++)
            {
                Near(plan.DoorFront, AdvanceOf(s, s.Members[k]), $"man {k} to the door in his turn");
                s.Teleport(s.Members[k], plan.Threshold + new Vector3(0f, 0.2f, 0f));   // across
                TickFor(s, RoomDrill.FlowSeconds + 0.1);                                 // and CB-54's 0.6 s still holds
            }
            for (int k = 0; k < 4; k++)
            {
                Near(plan.Point(k), PostureOf(s, s.Members[k]).Post.Point, $"man {k} at his point");
                var arc = Sector(s, s.Members[k]);
                Assert.Equal(1, arc.ArcSet);
                float half = RoomEntryPlan.Result.HalfWidth(k);
                Assert.Equal(2f * half, (arc.RightBearing - arc.LeftBearing + 360f) % 360f, 2);
                Assert.Equal(plan.Facing(k), (arc.LeftBearing + half) % 360f, 2);
            }

            for (int k = 0; k < 4; k++) s.Teleport(s.Members[k], plan.Point(k));
            s.PoolMany(1, new Vector3(4f, 15f, 0f));   // an enemy still in the far corner — SEEN (CB-55: fresh)
            for (int i = 0; i < 8; i++) { SeenNow(s, 0); TickFor(s, 0.5); }
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            Assert.False(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear));
            s.ClearPool();
            // ⭐ CB-55 — a CIVILIAN cowering in the corner is not a hostile: the room clears with him in it (BC-2 controls him).
            //   📌 bc-house-clear: an occupant who stays (CE-2337) held room C uncleared for good. 🔴 Red-proof: the neutral skip dropped.
            // ⭐⭐ CE-2436 R-2116 — and a hostile LAST SEEN in the room long ago (he fell back) does not hold it either: the men are in it looking.
            //   📌 pc-assault (editor): the entry men stood 290 s in an empty room. 🔴 Red-proof: the freshness skip dropped ⇒ never clear.
            var two = s.PoolMany(2, new Vector3(4f, 15f, 0f));
            var civilian = two[1];
            s.Repo.AddComponent(civilian, new EntityInfo { ForceId = ForceId.Neutral });
            uint nowTick = Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo);
            Assert.True(nowTick > RoomDrill.ClearFreshTicks + 10, "the clock has run long enough to hold a stale sighting");
            SeenAt(s, 0, nowTick - RoomDrill.ClearFreshTicks - 10);   // the hostile: seen > 3 s ago
            SeenNow(s, 1);                                             // the civilian: seen now
            TickFor(s, RoomDrill.ClearSeconds + 0.5);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseCleared, s.Phase);
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear));
            Assert.False(s.Finished(out _), "the squad holds the cleared room");
            Assert.Equal(BehaviorNames.ClearRoom, s.TaskName);
            for (int k = 0; k < 4; k++) Near(plan.Point(k), PostureOf(s, s.Members[k]).Post.Point, $"man {k} holds his point");
        }

        /// <summary>
        /// ⭐ <c>CE-2257</c> BC-1 (CB-51, CB-50) — six men at a 3 × 3 m room entered by a gap: a two-man entry; the leader stays out (last in the
        /// stack, directing), so the first two after him go in; a gap needs no breach. ✅ Red-proof: the leader not moved last ⇒ he is #1.
        /// </summary>
        [Fact]
        public void CE2257_BC1_ASmallRoom_TwoGoIn_TheLeaderStaysOutside()
        {
            var s = new Squad(members: 6);
            s.Surveys[ClearRoomPlay.RoomSite] = RoomAnswer(small: true);
            s.Order("{\"Room\":[1.5,11.5,0]}", BehaviorNames.ClearRoom);
            for (int i = 0; i < 4; i++) s.Tick();
            var plan = RoomEntryPlan.Plan(new[] { 0f, 10f, 3f, 10f, 3f, 13f, 0f, 13f }, 0f, new Vector2(1.5f, 10f), 1f, inFight: 6);
            Assert.Equal(2, plan.Entry);
            Near(plan.Stack(0), PostureOf(s, s.Members[1]).Post.Point, "the first after the leader is #1");
            Near(plan.Stack(5), PostureOf(s, s.Members[0]).Post.Point, "the leader last");
            for (int k = 1; k < 3; k++) s.Teleport(s.Members[k], plan.Stack(k - 1));   // ⭐ CE-2334 — only the entry men need be stacked
            TickFor(s, 1.5);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            for (int k = 1; k < 3; k++)
            {
                Near(plan.DoorFront, AdvanceOf(s, s.Members[k]), $"man {k} square to the gap, in his turn");
                s.Teleport(s.Members[k], plan.Threshold + new Vector3(0f, 0.2f, 0f));
                TickFor(s, RoomDrill.FlowSeconds + 0.1);
            }
            Near(plan.Point(0), PostureOf(s, s.Members[1]).Post.Point, "#1 in");
            Near(plan.Point(1), PostureOf(s, s.Members[2]).Post.Point, "#2 in");
            for (int m = 3; m < 6; m++) Near(plan.Stack(m - 1), PostureOf(s, s.Members[m]).Post.Point, $"man {m} stays on the stack");
            Near(plan.Stack(5), PostureOf(s, s.Members[0]).Post.Point, "the leader stays out");

            // ⭐⭐ CE-2436 AU-6 (R-2117) — #2 cannot reach his point (another storey, furniture): within the 3 s he holds the room uncleared, but
            //   once the entry has run EnterTimeoutSeconds he covers from where he stands and the room clears. 📌 pc-assault (editor): a leader
            //   5.6 m from a point upstairs held the squad in Entering for good. 🔴 Red-proof: the timeout dropped ⇒ never clear.
            s.Teleport(s.Members[1], plan.Point(0));
            s.Teleport(s.Members[2], plan.Point(1) + new Vector3(3f, 0f, 0f));   // 3 m short, and he stays there
            TickFor(s, RoomDrill.ClearSeconds + 0.5);
            Assert.Equal(StackAndRoomEntryManeuver.PhaseEntering, s.Phase);
            Assert.False(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear), "a man short of his point holds it — for now");
            for (int i = 0; i < 50 && s.Phase == StackAndRoomEntryManeuver.PhaseEntering; i++)
            {
                s.Teleport(s.Members[2], plan.Point(1) + new Vector3(3f, 0f, 0f));   // still short: his move cannot get him there
                TickFor(s, 0.5);
            }
            Assert.Equal(StackAndRoomEntryManeuver.PhaseCleared, s.Phase);
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear));
        }

        /// <summary>
        /// ⭐ <c>CE-2257</c> BC-1 (CB-49, CB-53) — the room cannot be cleared: the survey never answers (5 s), or the door stays shut (12 s after
        /// the breach began) — either way PROGRESS RoomBlocked and the drill fails. ✅ Red-proofs: no survey timeout ⇒ it waits for ever; no
        /// breach timeout ⇒ it waits at the door for ever.
        /// </summary>
        [Fact]
        public void CE2257_BC1_NoAnswer_OrADoorThatWillNotOpen_ReportsTheRoomBlocked_AndFails()
        {
            var s = new Squad(members: 4);
            ClearRoom(s);
            for (int i = 0; i < 3; i++) s.Tick();
            s.Pause(ClearRoomPlay.AskTimeoutSeconds + 0.5);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done && result == Fbt.NodeStatus.Failure, "no answer ⇒ the drill fails");
            Assert.True(HasProgress(s, Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked));

            var q = new Squad(members: 4);
            RoomDoor(q, Fdp.Toolkit.Terrain.TerrainDoorState.Locked);
            q.Surveys[ClearRoomPlay.RoomSite] = RoomAnswer();
            ClearRoom(q);
            for (int i = 0; i < 4; i++) q.Tick();
            var plan = RoomEntryPlan.Plan(BigRoom, 0f, new Vector2(1.5f, 10f), 1f, inFight: 4);
            for (int k = 0; k < 4; k++) q.Teleport(q.Members[k], plan.Stack(k));
            for (int i = 0; i < 4; i++) q.Tick();
            Assert.Equal(StackAndRoomEntryManeuver.PhaseBreaching, q.Phase);
            Assert.False(HasProgress(q, Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked));
            q.Pause(RoomDrill.BreachTimeoutSeconds + 0.5);
            done = false;
            for (int i = 0; i < 6 && !done; i++) { q.Tick(); done = q.Finished(out result); }
            Assert.True(done && result == Fbt.NodeStatus.Failure, "the door stays shut ⇒ the drill fails");
            Assert.True(HasProgress(q, Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked));
        }

        // ── ⭐ CE-2259 BC-3 — clear the building, room by room (Building Clearing §7.2, CB-57…CB-63) ─────────────────────────────

        /// <summary>A house (building 5): a hall (room 0, x 0…6, y 10…14) by the front door "t/H/front" at (3, 10) from outside; a back room
        /// (1, y 14…18) by a gap at (3, 14); a side room (2, x 6…10, y 10…14) by the door "t/H/side" at (6, 12); upstairs one room (3, floor
        /// 3, over rooms 0 and 1) by a stair from the back room at (5, 16); the roof (outdoors) and a window that is no way in.</summary>
        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload HouseAnswer()
        {
            var a = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 5, CentreX = 5f, CentreY = 14f, Levels = { 0f, 3f } });
            void Room(int i, int level, float z, float x0, float y0, float x1, float y1, bool indoors = true)
                => a.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
                {
                    Building = 5, Index = i, Level = level, FloorZ = z, Indoors = indoors, CentreX = (x0 + x1) / 2f, CentreY = (y0 + y1) / 2f,
                    Corners = new[] { x0, y0, x1, y0, x1, y1, x0, y1 },
                });
            Room(0, 0, 0f, 0f, 10f, 6f, 14f);
            Room(1, 0, 0f, 0f, 14f, 6f, 18f);
            Room(2, 0, 0f, 6f, 10f, 10f, 14f);
            Room(3, 1, 3f, 0f, 10f, 6f, 18f);
            Room(4, 2, 6f, 0f, 10f, 10f, 18f, indoors: false);
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 5, Kind = 1, RoomA = 2, RoomB = -1, X = 8f, Y = 10f, Width = 1f });   // a window
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 5, Kind = 0, RoomA = 0, RoomB = -1, X = 3f, Y = 10f, Width = 1f, IsDoor = true, DoorKey = "t/H/front" });
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 5, Kind = 2, RoomA = 0, RoomB = 1, X = 3f, Y = 14f, Width = 1f });
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 5, Kind = 0, RoomA = 0, RoomB = 2, X = 6f, Y = 12f, Width = 1f, IsDoor = true, DoorKey = "t/H/side" });
            a.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 5, Kind = 3, RoomA = 1, RoomB = 3, X = 5f, Y = 16f, Z = 1.5f, Width = 1f, SillZ = 0f, HeadZ = 3f });
            return a;
        }

        private static Entity HouseDoor(Squad s, string key, Fdp.Toolkit.Terrain.TerrainDoorState state)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            s.Repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            var door = s.Repo.CreateEntity();
            s.Repo.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = state });
            s.Repo.SetManagedComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = key });
            return door;
        }

        /// <summary>Every report the commander has queued, in order: (PROGRESS subtype, where).</summary>
        private static List<(Fdp.Toolkit.Squad.Command.ProgressKind Kind, Vector3 At)> Progress(Squad s)
        {
            var list = new List<(Fdp.Toolkit.Squad.Command.ProgressKind, Vector3)>();
            if (!s.Repo.HasComponent<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander)) return list;
            var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
            for (int i = 0; i < q.Count; i++)
                if (q.Items[i].Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Progress)
                    list.Add(((Fdp.Toolkit.Squad.Command.ProgressKind)q.Items[i].Report.Subtype, q.Items[i].Report.At));
            return list;
        }

        /// <summary>The men do as they are told: each goes to his latest post; a man sent to a door opens it unless it is in
        /// <paramref name="stuck"/>. Runs until the commander's run ends or <paramref name="seconds"/> pass; every door order is recorded
        /// as (key, who).</summary>
        private static (bool Done, Fbt.NodeStatus Result) Obey(Squad s, double seconds, List<(string Door, Entity By)> breaches, params string[] stuck)
            => Obey(s, seconds, breaches, new List<Vector3>(), stuck);

        private static (bool Done, Fbt.NodeStatus Result) Obey(Squad s, double seconds, List<(string Door, Entity By)> breaches, List<Vector3> posts, params string[] stuck)
        {
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            int handled = 0;
            for (int t = 0; t < (int)(seconds / 0.016); t++)
            {
                s.Tick();
                if (s.Finished(out var result)) return (true, result);
                for (; handled < s.Orders.Count; handled++)
                {
                    var o = s.Orders[handled];
                    if (o.IntentId == BehaviorNames.BreachDoor)
                    {
                        var key = System.Text.Json.JsonSerializer.Deserialize<BreachDoorParamsJsonDto>(o.JsonParams, opts).Door.ToString();
                        breaches.Add((key, o.Entity));
                        if (Array.IndexOf(stuck, key) < 0)
                        {
                            var door = Fdp.Toolkit.Terrain.TerrainObjects.Find(s.Repo, key);
                            s.Repo.SetComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
                        }
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture)
                    {
                        var post = System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, opts).Post.Point;
                        posts.Add(post);
                        s.Teleport(o.Entity, post);
                    }
                    else if (o.IntentId == BehaviorNames.AdvanceTo)   // ⭐ CE-2334 — the threshold leg
                        s.Teleport(o.Entity, System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, opts).Objective);
                }
            }
            return (false, default);
        }

        private static Squad HouseSquad(params string[] lockedDoors)
        {
            var s = new Squad(members: 6);
            HouseDoor(s, "t/H/front", Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            HouseDoor(s, "t/H/side", lockedDoors.Contains("t/H/side") ? Fdp.Toolkit.Terrain.TerrainDoorState.Locked : Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            s.Surveys[ClearBuildingPlay.BuildingSite] = HouseAnswer();
            s.Order("{\"Building\":[3,9,0]}", BehaviorNames.ClearBuilding);
            return s;
        }

        /// <summary>
        /// ⭐ <c>CE-2259</c> BC-3 (CB-59) — the room order, pure: first the room a door leads into from outside; then, on the same storey, the
        /// room whose way in is nearest the squad, reached from a cleared room; the stair's room only once the ground floor is done; a
        /// window is no way in, the roof is not a room to clear, a room behind a blocked one is not reached; nothing cleared and the only door
        /// blocked ⇒ nothing. ✅ Red-proofs: the storey order dropped ⇒ the upstairs room before the side room; the reach rule dropped ⇒ the
        /// side room first (nearer by the window).
        /// </summary>
        [Fact]
        public void CE2259_BC3_RoomOrder_FromOutside_ThenNearestFromACleared_GroundFloorFirst()
        {
            var a = HouseAnswer();
            var states = new byte[ClearBuildingParams.MaxRooms];
            int Next(Vector3 squad) => RoomOrder.Next(a, 5, states, squad, out var r, out _) ? r.Index : -1;
            Assert.True(RoomOrder.Next(a, 5, states, new Vector3(8f, 6f, 0f), out var first, out var way));
            Assert.Equal((0, "t/H/front"), (first.Index, way.DoorKey));   // the side room is nearer, but only by its window
            states[0] = RoomOrder.Cleared;
            Assert.Equal(1, Next(new Vector3(3f, 12f, 0f)));                // the gap (2 m) before the side door (3 m)
            Assert.Equal(2, Next(new Vector3(5.5f, 12f, 0f)));              // the side door nearer now
            states[1] = RoomOrder.Cleared;
            Assert.Equal(2, Next(new Vector3(5f, 16f, 0f)));                // the ground floor first, though the stair is at hand
            states[2] = RoomOrder.Cleared;
            Assert.Equal(3, Next(new Vector3(5f, 16f, 0f)));
            states[3] = RoomOrder.Cleared;
            Assert.Equal(-1, Next(Vector3.Zero));                          // the roof is outdoors

            Array.Clear(states);
            states[0] = RoomOrder.Blocked;
            Assert.Equal(-1, Next(new Vector3(3f, 6f, 0f)));                // the only way in is blocked
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2259</c> BC-3 (CB-57…CB-62) — six men clear the house through the real brain: hall, back room, side room, upstairs —
        /// each RoomClear at its room's centre, the hall's with the Foothold, then BuildingClear and the run SUCCEEDS; the teams swap: the
        /// front door is breached by the first man after the leader, the side door (the third room) by the man the turn brings round; the
        /// upstairs room is entered by the stair, its stack on the floor below. ✅ Red-proofs: no loop back from Cleared ⇒ one room only; the
        /// turn dropped ⇒ the same man breaches both doors; no Foothold ⇒ none in the list; the stair's stack on the room's own floor ⇒ no post below.
        /// </summary>
        [Fact]
        public void CE2259_BC3_ClearBuilding_RoomByRoom_TheTeamsSwap_UpTheStair_ThenBuildingClear()
        {
            var s = HouseSquad();
            var breaches = new List<(string Door, Entity By)>();
            var posts = new List<Vector3>();
            var (done, result) = Obey(s, 90, breaches, posts);
            Assert.True(done, "the building is cleared");
            Assert.Equal(Fbt.NodeStatus.Success, result);
            var progress = Progress(s);
            var cleared = progress.Where(r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear).Select(r => r.At).ToList();
            Assert.Equal(new[] { new Vector3(3f, 12f, 0f), new Vector3(3f, 16f, 0f), new Vector3(8f, 12f, 0f), new Vector3(3f, 14f, 3f) }, cleared);
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.Foothold && r.At == new Vector3(3f, 12f, 0f));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear, progress[^1].Kind);
            Assert.DoesNotContain(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked);
            Assert.Equal(s.Members[1], breaches.First(b => b.Door == "t/H/front").By);   // the leader stays out; the first after him
            Assert.Equal(s.Members[4], breaches.First(b => b.Door == "t/H/side").By);    // the third room: turned by 2 × 4 of 5
            var upstairs = RoomEntryPlan.PlanFrom(new[] { 0f, 10f, 6f, 10f, 6f, 18f, 0f, 18f }, 3f, new Vector2(5f, 16f), 0f, inFight: 6);
            Assert.Equal(0f, upstairs.Stack(0).Z);
            Assert.Contains(posts, q => Vector3.Distance(q, upstairs.Stack(0)) < 0.05f);   // the stair's stack, on the floor below
            Assert.Contains(posts, q => Vector3.Distance(q, upstairs.Point(0)) < 0.05f);   // then up, to the points upstairs
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13079</c> (📄 Drone War §13.5, DW-18 — drone first, then the squad) — a squad that has a drone among its members sends it into the
        /// house first (<c>DroneClearBuilding</c>, look only, at the building's point) and holds OUTSIDE while the drone is busy with it — no door is
        /// breached; once the drone's order is done the squad clears the house as before, and the drone is never given another order (it Stays).
        /// ✅ Red-proof (mutant): the wait dropped (<c>DroneLooks</c> false) ⇒ the front door is breached while the drone still looks ⇒ red.
        /// </summary>
        [Fact]
        public void CE13079_ASquadWithADrone_SendsItInFirst_AndHoldsOutsideUntilItIsDone()
        {
            var s = HouseSquad();
            var drone = s.Members[5];
            s.Repo.AddComponent(drone, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            AssignTacticalIntentEvent? look = null;
            for (int t = 0; t < 60 && look == null; t++)
            {
                s.Tick();
                look = s.Orders.FirstOrDefault(o => o.Entity.Equals(drone) && o.IntentId == BehaviorNames.DroneClearBuilding);
            }
            Assert.NotNull(look);
            var order = System.Text.Json.JsonSerializer.Deserialize<DroneClearBuildingOrder>(look!.JsonParams, opts);
            Assert.True(order.LookOnly);
            Assert.Equal(new Vector3(3f, 9f, 0f), (Vector3)order.Location);

            // the drone is busy with the look: 30 s, and nobody goes in
            s.Repo.AddComponent(drone, new BehaviorState { ActiveBehaviorHash = 1, Origin = BehaviorOrigin.Superior });
            int before = s.Orders.Count;
            for (int t = 0; t < (int)(30 / 0.016); t++) s.Tick();
            Assert.DoesNotContain(s.Orders.Skip(before), o => o.IntentId == BehaviorNames.BreachDoor);
            Assert.DoesNotContain(Progress(s), r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear);

            // done: the squad goes in and clears the house; the drone is left to its own order
            s.Repo.SetComponent(drone, new BehaviorState());
            int droneOrders = s.Orders.Count(o => o.Entity.Equals(drone));
            var (done, result) = Obey(s, 90, new List<(string, Entity)>());
            Assert.True(done && result == Fbt.NodeStatus.Success, $"the building ends: done {done}, {result}");
            Assert.Equal(droneOrders, s.Orders.Count(o => o.Entity.Equals(drone)));
        }

        /// <summary>The squad's members become FPV drones (403, the real catalogue) over a Hostile tank 300 m north that every drone's camera sees.</summary>
        private static unsafe (Squad S, Entity Tank) DroneGroup(int drones)
        {
            var s = new Squad(members: drones);
            var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            s.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) s.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var tank = s.Repo.CreateEntity();
            s.Repo.AddComponent(tank, new SimTransform { Position = new Vector3(0f, 300f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(tank, new SimVelocity { Linear = new Vector3(6f, 0f, 0f) });
            s.Repo.AddComponent(tank, new Fdp.Toolkit.Combat.Components.Health { Current = 1000f, Max = 1000f });
            s.Repo.AddComponent(tank, new EntityInfo { ForceId = ForceId.Hostile });
            s.Repo.AddComponent(tank, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Tank });
            foreach (var m in s.Members)
            {
                s.Repo.AddComponent(m, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Drone_Fpv });
                s.Repo.AddComponent(m, new EntityInfo { ForceId = ForceId.Friend });
                s.Repo.AddComponent(m, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
                s.Repo.GetComponentRW<SimTransform>(m).Position += new Vector3(0f, 0f, 60f);
                var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
                mem.EntityIds[0] = (long)tank.PackedValue; mem.PositionsX[0] = 0f; mem.PositionsY[0] = 300f; mem.Freshness[0] = 1f; mem.Count = 1;
                if (s.Repo.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(m)) s.Repo.SetComponent(m, mem); else s.Repo.AddComponent(m, mem);
            }
            return (s, tank);
        }

        private static List<AssignTacticalIntentEvent> StrikesIn(Squad s, int from)
            => s.Orders.Skip(from).Where(o => o.IntentId == BehaviorNames.AirPlatformAttack).ToList();

        /// <summary>
        /// ⭐⭐ <c>CE-13085</c> (Drone_War §14.6, DW-20) — <c>DroneStrike</c> in SEQUENCE: three FPVs ASSEMBLE on standoff points 250 m out on their own
        /// bearings, ≥ 60° apart, the first on the stop's approach (the tank's rear quarter); assembled ⇒ ONE drone strikes (AirPlatformAttack on the tank),
        /// the others wait; that drone spent and the tank stopped ⇒ the NEXT drone strikes (the finisher); the tank destroyed ⇒ Success.
        /// ✅ Red-proofs (compiling mutants): every unsent drone sent at once in Stop ⇒ red; Assess never waits for the spent drone ⇒ red.
        /// </summary>
        [Fact]
        public void CE13085_ADroneStrike_AssemblesOnItsBearings_StopsTheTank_ThenFinishesIt()
        {
            var (s, tank) = DroneGroup(3);
            s.Order("{\"Location\":[0,300,0]}", BehaviorNames.DroneStrike);
            s.Tick(); s.Tick(); s.Tick();
            var points = s.LastObjectives();
            Assert.Equal(3, points.Count);
            Assert.All(s.LastOrders().Values, o => Assert.Equal(BehaviorNames.AirPlatformMove, o.Intent));   // the aircraft's own move
            var bearings = s.Members.Select(m => MathF.Atan2(points[m].Y - 300f, points[m].X)).ToArray();
            foreach (var m in s.Members) Assert.Equal(250f, new Vector2(points[m].X, points[m].Y - 300f).Length(), 1);
            for (int a = 0; a < 3; a++)
                for (int b = a + 1; b < 3; b++)
                {
                    float d = MathF.Abs(bearings[a] - bearings[b]); if (d > MathF.PI) d = 2f * MathF.PI - d;
                    Assert.True(d >= MathF.PI / 3f - 1e-3f, $"bearings {a},{b} {d * 180f / MathF.PI:F0}° apart");
                }
            Assert.Empty(StrikesIn(s, 0));
            foreach (var m in s.Members) s.Teleport(m, points[m]);
            int before = s.Orders.Count;
            for (int t = 0; t < 3; t++) s.Tick();
            var first = StrikesIn(s, before);
            Assert.Single(first);                                                        // one stopper, the rest wait
            var stopper = first[0].Entity;
            s.Repo.DestroyEntity(stopper);                                               // it burst on the tank
            s.Repo.SetComponent(tank, new SimVelocity());                                // and stopped it
            before = s.Orders.Count;
            for (int t = 0; t < 4; t++) s.Tick();
            var second = StrikesIn(s, before);
            Assert.Single(second);                                                       // the finisher
            Assert.NotEqual(stopper, second[0].Entity);
            s.Repo.SetComponent(tank, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 1000f });
            bool done = false; Fbt.NodeStatus result = default;
            for (int t = 0; t < 4 && !done; t++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done && result == Fbt.NodeStatus.Success, $"the tank destroyed ends the strike: {done} {result}");
        }

        /// <summary>
        /// ⭐ <c>CE-13085</c> — CONVERGE: assembled, ALL three strike at once from their bearings (it splits the defenders' fire, R-4420).
        /// ✅ Red-proof (compiling mutant): converge read as sequence ⇒ one strike ⇒ red.
        /// </summary>
        [Fact]
        public void CE13085_AConvergingDroneStrike_SendsEveryDroneAtOnce()
        {
            var (s, _) = DroneGroup(3);
            s.Order("{\"Location\":[0,300,0],\"Converge\":true}", BehaviorNames.DroneStrike);
            s.Tick(); s.Tick(); s.Tick();
            var points = s.LastObjectives();
            foreach (var m in s.Members) s.Teleport(m, points[m]);
            int before = s.Orders.Count;
            for (int t = 0; t < 3; t++) s.Tick();
            Assert.Equal(3, StrikesIn(s, before).Select(o => o.Entity).Distinct().Count());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13089</c> (Drone_War §14.11 DW-30) — <c>SwarmDefendArea</c>: three autonomous FPVs LOITER on a ring over the area (half its radius,
        /// spread 120° apart, at the loiter height); a hostile tank their cameras see inside it ⇒ ONE drone strikes (the strike play's own step), the rest
        /// stay over the area; the tank destroyed ⇒ all back to the ring; a second tank ⇒ another drone strikes it. A tank OUTSIDE the area is ignored.
        /// ✅ Red-proofs (compiling mutants): the area test dropped (a tank outside is struck) ⇒ red; never back to Loiter ⇒ red.
        /// </summary>
        [Fact]
        public void CE13089_ASwarm_LoitersOverItsArea_StrikesAHostileInside_ThenLoitersAgain()
        {
            var (s, tank) = DroneGroup(3);
            s.Repo.GetComponentRW<SimTransform>(tank).Position = new Vector3(0f, 1000f, 0f);   // OUTSIDE the 300 m area at (0, 300)
            foreach (var m in s.Members)
            {
                var mem = s.Repo.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(m);
                unsafe { mem.PositionsY[0] = 1000f; }
                s.Repo.SetComponent(m, mem);
            }
            s.Order("{\"Location\":[0,300,0],\"RadiusM\":300,\"HeightAgl\":80}", BehaviorNames.SwarmDefendArea);
            s.Tick(); s.Tick(); s.Tick();
            var ring = s.LastObjectives();
            Assert.Equal(3, ring.Count);
            foreach (var m in s.Members)
            {
                Assert.Equal(150f, new Vector2(ring[m].X, ring[m].Y - 300f).Length(), 1);
                Assert.Equal(80f, ring[m].Z, 1);
            }
            for (int t = 0; t < 10; t++) s.Tick();
            Assert.Empty(StrikesIn(s, 0));                                                   // the tank outside the area: ignored
            // it drives in
            s.Repo.GetComponentRW<SimTransform>(tank).Position = new Vector3(0f, 320f, 0f);
            foreach (var m in s.Members)
            {
                var mem = s.Repo.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(m);
                unsafe { mem.PositionsY[0] = 320f; }
                s.Repo.SetComponent(m, mem);
            }
            int before = s.Orders.Count;
            for (int t = 0; t < 3; t++) s.Tick();
            var first = StrikesIn(s, before);
            Assert.Single(first);
            s.Repo.DestroyEntity(first[0].Entity);                                           // it burst on the tank
            s.Repo.SetComponent(tank, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 1000f });
            before = s.Orders.Count;
            for (int t = 0; t < 3; t++) s.Tick();
            Assert.Empty(StrikesIn(s, before));
            var back = s.Orders.Skip(before).Where(o => o.IntentId == BehaviorNames.AirPlatformMove).Select(o => o.Entity).Distinct().ToList();
            Assert.Equal(2, back.Count);                                                     // the two left fly back over the area
            // a second tank in the area
            var tank2 = s.Repo.CreateEntity();
            s.Repo.AddComponent(tank2, new SimTransform { Position = new Vector3(50f, 300f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(tank2, new SimVelocity());
            s.Repo.AddComponent(tank2, new Fdp.Toolkit.Combat.Components.Health { Current = 1000f, Max = 1000f });
            s.Repo.AddComponent(tank2, new EntityInfo { ForceId = ForceId.Hostile });
            s.Repo.AddComponent(tank2, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Tank });
            foreach (var m in s.Members)
            {
                if (!s.Repo.IsAlive(m)) continue;
                var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
                unsafe { mem.EntityIds[0] = (long)tank2.PackedValue; mem.PositionsX[0] = 50f; mem.PositionsY[0] = 300f; mem.Freshness[0] = 1f; }
                mem.Count = 1;
                s.Repo.SetComponent(m, mem);
            }
            before = s.Orders.Count;
            for (int t = 0; t < 3; t++) s.Tick();
            var second = StrikesIn(s, before);
            Assert.Single(second);
            Assert.NotEqual(first[0].Entity, second[0].Entity);
        }

        /// <summary>
        /// ⭐ <c>CE-2259</c> BC-3 (CB-58) — the side door stays locked: after 12 s PROGRESS RoomBlocked for the side room, and the squad goes on
        /// — the upstairs room is still cleared, then BuildingClear and success; the side room is never reported clear. ✅ Red-proof: the
        /// blocked branch failing the play (BC-1's single-room rule) ⇒ the run fails.
        /// </summary>
        [Fact]
        public void CE2259_BC3_ALockedDoor_ItsRoomIsBlocked_TheSquadGoesOn()
        {
            var s = HouseSquad("t/H/side");
            var (done, result) = Obey(s, 120, new List<(string, Entity)>(), "t/H/side");
            Assert.True(done && result == Fbt.NodeStatus.Success, $"the building ends: done {done}, {result}");
            var progress = Progress(s);
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked && r.At == new Vector3(8f, 12f, 0f));
            Assert.DoesNotContain(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(8f, 12f, 0f));
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(3f, 14f, 3f));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear, progress[^1].Kind);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8324</c> — the side door OPENS but there is no way through it (the bake: no path — 📐 village-street, 283 of 628 doors):
        /// the released entry man never gets nearer his door front or threshold ⇒ after <see cref="RoomDrill.NoWayInSeconds"/> PROGRESS
        /// RoomBlocked for the side room and the squad goes on — upstairs is still cleared, then BuildingClear and success. 📐 live
        /// village-street-mg-flank: the stack stood at the gun house's door for good. 🔴 Red-proof: the no-way-in rule dropped ⇒ the run never ends.
        /// </summary>
        [Fact]
        public void CE8324_ADoorWithNoWayThrough_ItsRoomIsBlocked_TheSquadGoesOn()
        {
            var s = HouseSquad();
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            var side = new Vector2(6f, 12f);
            int handled = 0;
            bool done = false; Fbt.NodeStatus result = default;
            for (int t = 0; t < (int)(150 / 0.016) && !done; t++)
            {
                s.Tick();
                done = s.Finished(out result);
                for (; handled < s.Orders.Count; handled++)
                {
                    var o = s.Orders[handled];
                    if (o.IntentId == BehaviorNames.BreachDoor)
                    {
                        var key = System.Text.Json.JsonSerializer.Deserialize<BreachDoorParamsJsonDto>(o.JsonParams, opts).Door.ToString();
                        s.Repo.SetComponent(Fdp.Toolkit.Terrain.TerrainObjects.Find(s.Repo, key),
                                            new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture)
                        s.Teleport(o.Entity, System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, opts).Post.Point);
                    else if (o.IntentId == BehaviorNames.AdvanceTo)
                    {
                        var to = System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, opts).Objective;
                        if (Vector2.Distance(new Vector2(to.Local.X, to.Local.Y), side) > 1.5f) s.Teleport(o.Entity, to);   // through the side door: no route
                    }
                }
            }
            Assert.True(done && result == Fbt.NodeStatus.Success, $"the building ends: done {done}, {result}");
            var progress = Progress(s);
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked && r.At == new Vector3(8f, 12f, 0f));
            Assert.DoesNotContain(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(8f, 12f, 0f));
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(3f, 14f, 3f));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear, progress[^1].Kind);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2569</c> — the side door opens and the POINT MAN gets in, but the next released man has no way through (📐 bc-house-clear:
        /// room 0's second man stood 0.6 m from the door front for 230 s): after <see cref="RoomDrill.NoWayInSeconds"/> he is passed, the rest
        /// of the entry team is released, the room is placed by R-2117's entry timeout and reported clear, and the squad goes on — upstairs
        /// cleared, then BuildingClear and success. 🔴 Red-proof: the pass dropped ⇒ the run never ends.
        /// </summary>
        [Fact]
        public void CE2569_OneEntryManStuckAtTheWayIn_IsPassed_TheRoomIsCleared_TheSquadGoesOn()
        {
            var s = HouseSquad();
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            var side = new Vector2(6f, 12f);
            Entity? first = null;
            int handled = 0;
            bool done = false; Fbt.NodeStatus result = default;
            for (int t = 0; t < (int)(240 / 0.016) && !done; t++)
            {
                s.Tick();
                done = s.Finished(out result);
                for (; handled < s.Orders.Count; handled++)
                {
                    var o = s.Orders[handled];
                    if (o.IntentId == BehaviorNames.BreachDoor)
                    {
                        var key = System.Text.Json.JsonSerializer.Deserialize<BreachDoorParamsJsonDto>(o.JsonParams, opts).Door.ToString();
                        s.Repo.SetComponent(Fdp.Toolkit.Terrain.TerrainObjects.Find(s.Repo, key),
                                            new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture)
                        s.Teleport(o.Entity, System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, opts).Post.Point);
                    else if (o.IntentId == BehaviorNames.AdvanceTo)
                    {
                        var to = System.Text.Json.JsonSerializer.Deserialize<AdvanceToParamsJsonDto>(o.JsonParams, opts).Objective;
                        bool atSide = Vector2.Distance(new Vector2(to.Local.X, to.Local.Y), side) <= 1.5f;
                        if (atSide) first ??= o.Entity;
                        if (!atSide || o.Entity == first) s.Teleport(o.Entity, to);   // only the point man has a way through the side door
                    }
                }
            }
            Assert.True(done && result == Fbt.NodeStatus.Success, $"the building ends: done {done}, {result}");
            var progress = Progress(s);
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(8f, 12f, 0f));
            Assert.Contains(progress, r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomClear && r.At == new Vector3(3f, 14f, 3f));
            Assert.Equal(Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear, progress[^1].Kind);
        }

        /// <summary>⭐ <c>CE-2374</c> — <see cref="HouseAnswer"/> twice: building 5 and its copy 20 m east as building 6 (doors "t/G/…"),
        /// plus a SOLID building 9 between them that no squad can clear.</summary>
        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload TwoHousesAnswer()
        {
            var a = HouseAnswer();
            var b = HouseAnswer();
            foreach (var x in b.Buildings) { x.Building = 6; x.CentreX += 20f; }
            foreach (var r in b.Rooms)
            {
                r.Building = 6; r.CentreX += 20f;
                for (int c = 0; c < r.Corners.Length; c += 2) r.Corners[c] += 20f;
            }
            foreach (var p in b.Portals) { p.Building = 6; p.X += 20f; if (p.DoorKey != null) p.DoorKey = p.DoorKey.Replace("t/H/", "t/G/"); }
            a.Buildings.AddRange(b.Buildings); a.Rooms.AddRange(b.Rooms); a.Portals.AddRange(b.Portals);
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 9, CentreX = 15f, CentreY = 14f, Solid = true });
            return a;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2374</c> (AQ104 B, Building Clearing §7.4 CA-1…CA-3) — a squad ordered to CLEAR AN AREA clears every building in it, one
        /// after the other, the one nearest it first: two BuildingClear reports (house 5, then house 6 20 m east), the solid building
        /// skipped, then the run succeeds. ✅ Red-proofs: the sequencer stopping after the first building ⇒ one BuildingClear; the solid filter
        /// dropped ⇒ the run fails on building 9 (no rooms: blocked, then CA-3 still succeeds — so asserted by its missing BuildingClear).
        /// </summary>
        [Fact]
        public void CE2374_ClearArea_ClearsEveryBuilding_NearestFirst_ThenSucceeds()
        {
            var s = new Squad(members: 6);
            foreach (var h in new[] { "H", "G" })
            {
                HouseDoor(s, $"t/{h}/front", Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
                HouseDoor(s, $"t/{h}/side", Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            }
            var both = TwoHousesAnswer();
            s.Surveys[ClearAreaBehavior.AreaSite] = both;
            s.Surveys[ClearBuildingPlay.BuildingSite] = both;
            s.Order("{\"Centre\":[15,14,0],\"Radius\":20}", BehaviorNames.ClearArea);
            var (done, result) = Obey(s, 240, new List<(string, Entity)>());
            Assert.True(done, "the area is cleared");
            Assert.Equal(Fbt.NodeStatus.Success, result);
            var clear = Progress(s).Where(r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear).Select(r => r.At).ToList();
            Assert.Equal(new[] { new Vector3(5f, 14f, 0f), new Vector3(25f, 14f, 0f) }, clear);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2375</c> (AQ104 A-1, R-2081) — a LONE man's area order asks for a real squad and waits for it: one creation request (the
        /// squad type, his name + " (command)", his force, NOT transient, nobody to ACK), one only however often it is asked; nothing is
        /// assigned while no such squad exists here; once it appears he is assigned under it (squad leader) and it gets its SOP and the play,
        /// and the wait is over. A squad of the same name but another force is not his. ✅ Red-proofs: the system assigning on the first tick
        /// (no wait) ⇒ an assignment with no squad; the force check dropped ⇒ the enemy's squad taken.
        /// </summary>
        [Fact]
        public void CE2375_ALoneMansAreaOrder_AsksForASquad_AndOnlyAssignsHimOnceItExists()
        {
            var s = new Squad(members: 1);
            var repo = s.Repo;
            if (!repo.Bus.IsRegisteredManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>()) repo.Bus.RegisterManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            if (!repo.Bus.IsRegistered<CmdAssignSubordinate>()) repo.Bus.Register<CmdAssignSubordinate>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(5, 5, 0), Rotation = Quaternion.Identity });
            repo.AddComponent(man, new EntityInfo { Name = "Guard", ForceId = ForceId.Hostile });
            Assert.True(OneManCommand.IsLone(repo, man));
            Assert.True(OneManCommand.Request(repo, man, BehaviorNames.SquadDefend, "{\"Position\":[5,5,0],\"SearchRadius\":25}"));
            Assert.False(OneManCommand.Request(repo, man, BehaviorNames.SquadDefend, "{}"));   // already waiting: never a second squad
            repo.Bus.SwapBuffers();
            var asked = repo.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToList();
            Assert.Single(asked);
            Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, asked[0].TkbType);
            Assert.False(asked[0].IsTransient);
            Assert.Equal(Fdp.Toolkit.Replication.ReliableInitType.None, asked[0].InitType);
            var born = (EntityInfo)asked[0].InitialComponents!.Single(c => c is EntityInfo);
            Assert.Equal("Guard (command)", (string)born.Name);

            var system = new OneManCommandSystem();
            system.Execute(repo, 0.016f);
            Assert.Equal(0, system.Assigned);   // the squad is not there yet
            Assert.True(repo.HasManagedComponent<Fdp.Toolkit.Behavior.Components.PendingUnitCommand>(man));

            Entity Squad(ForceId force)
            {
                var q = repo.CreateEntity();
                repo.AddComponent(q, new EntityInfo { Name = "Guard (command)", ForceId = force });
                repo.AddComponent(q, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad) });
                return q;
            }
            Squad(ForceId.Friend);   // the other side's of that name: not his
            system.Execute(repo, 0.016f);
            Assert.Equal(0, system.Assigned);
            var his = Squad(ForceId.Hostile);
            repo.Bus.SwapBuffers();
            system.Execute(repo, 0.016f);
            Assert.Equal(1, system.Assigned);
            repo.Bus.SwapBuffers();
            var assign = repo.Bus.Read<CmdAssignSubordinate>().ToArray();
            Assert.Single(assign);
            Assert.Equal((man, his, TacticalDesignation.SquadLeader), (assign[0].Subordinate, assign[0].Commander, assign[0].Designation));
            var play = repo.Bus.ReadManaged<AssignBehaviorEvent>().Single(e => e.Entity.Equals(his));
            Assert.Equal((BehaviorNames.SquadDefend, BehaviorOrigin.Superior), (play.BehaviorName, play.Origin));
            Assert.Contains(repo.Bus.ReadManaged<AssignSopEvent>(), e => e.Entity.Equals(his));
            Assert.False(repo.HasManagedComponent<Fdp.Toolkit.Behavior.Components.PendingUnitCommand>(man));
        }

        /// <summary>⭐ <c>CE-2259</c> BC-3 (CB-57) — the survey never answers: after 5 s the drill fails with RoomBlocked at the order's point.
        /// ✅ Red-proof: no timeout ⇒ it waits for ever.</summary>
        [Fact]
        public void CE2259_BC3_NoAnswer_TheDrillFails()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Building\":[3,9,0]}", BehaviorNames.ClearBuilding);
            for (int i = 0; i < 3; i++) s.Tick();
            s.Pause(ClearBuildingPlay.AskTimeoutSeconds + 0.5);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 6 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done && result == Fbt.NodeStatus.Failure);
            Assert.Contains(Progress(s), r => r.Kind == Fdp.Toolkit.Squad.Command.ProgressKind.RoomBlocked && r.At == new Vector3(3f, 9f, 0f));
        }

        // ── CE-2276 E-3b — block the stair (Defend & Attack §8d E-3b, DA-72…DA-76) ────────────────────────────────────────────

        /// <summary>The defended building as a survey answer: building 7 round the position, two storeys of one 10 m room (floors 0 and 3),
        /// a stair from the ground floor at (4, 4, 1.5) and one higher at (4, −4, 4.5) — or no stair at all.</summary>
        private static void AnswerBuilding(Platoon p, bool stairs = true)
        {
            var survey = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonDefendBehavior.BuildingSite);
            Assert.False(survey.IsNull, "the platoon surveys its building");
            var answer = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            answer.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 7, CentreX = 0f, CentreY = 0f });
            foreach (float floor in new[] { 0f, 3f })
                answer.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
                {
                    Building = 7, FloorZ = floor, Indoors = true, Corners = new[] { -5f, -5f, 5f, -5f, 5f, 5f, -5f, 5f },
                });
            if (stairs)
            {
                answer.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 7, Kind = 3, X = 4f, Y = -4f, Z = 4.5f });
                answer.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 7, Kind = 3, X = 4f, Y = 4f, Z = 1.5f });
            }
            answer.Portals.Add(new Fdp.Toolkit.Perception.Survey.SurveyPortal { Building = 7, Kind = 0, X = 0f, Y = -5f, Z = 1f });   // a door
            var now = p.S.Repo.GetSingleton<GlobalTime>().TotalTime;
            p.S.Repo.SetComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)now, Version = 1 });
            p.S.Repo.SetManagedComponent(survey, new Fdp.Toolkit.Perception.Survey.WorldSurveyAnswer { Payload = answer });
        }

        /// <summary>⭐⭐ <c>CE-2276</c> E-3b (DA-72…DA-74) — the platoon surveys the building round its position (an area ask, 5 m); an enemy
        /// outside it changes nothing; one reported INSIDE (a room, at its storey) sends the reserve to <c>SquadDefend</c> the LOWEST stair,
        /// radius 6 m, firing at will; a second one inside changes nothing (once). ✅ Red-proofs: the inside test dropped ⇒ the outside SPOT
        /// blocks · the lowest-stair choice dropped ⇒ the upper stair · the Committed test dropped ⇒ a second order.</summary>
        [Fact]
        public void CE2276_E3b_AnEnemyInsideTheBuilding_SendsTheReserveToBlockTheLowestStair_Once()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            var survey = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(p.S.Repo, p.S.Commander, PlatoonDefendBehavior.BuildingSite);
            var request = ((Fdp.ModuleHost.Abstractions.ISimulationView)p.S.Repo).GetManagedComponentRO<Fdp.Toolkit.Perception.Survey.WorldSurveyRequest>(survey);
            Assert.Equal((Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey, 5f), (request.Kind, request.AreaRadius));
            AnswerBuilding(p);
            p.ReportSpot(p.Alpha, new Vector3(0f, 100f, 0f), 3);    // in the area, outside the building
            p.Ticks(12);
            Assert.Equal(1, DefendOrders(p, p.Charlie));
            p.ReportSpot(p.Bravo, new Vector3(2f, 2f, 0.5f), 2);    // inside, the ground floor
            p.Ticks(12);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
            var order = DefendOrderTo(p, p.Charlie);
            Assert.Equal((new Vector3(4f, 4f, 1.5f), PlatoonDefendBehavior.StairRadius), ((Vector3)order.Position, order.SearchRadius));
            Assert.Equal(Fdp.Toolkit.Behavior.Components.RoeFire.FireAtWill, FireOf(p, p.Charlie));
            p.ReportSpot(p.Alpha, new Vector3(-2f, 2f, 3.5f), 2);   // inside, upstairs
            p.Ticks(12);
            Assert.Equal(2, DefendOrders(p, p.Charlie));
        }

        /// <summary>⭐ <c>CE-2276</c> E-3b (DA-76) — a building with no stair: an enemy inside sends nobody; and a Militia platoon never asks
        /// for the survey at all. ✅ Red-proofs: the stair required no more ⇒ the reserve is sent somewhere · the tier gate dropped from the
        /// survey ⇒ the militia asks.</summary>
        [Fact]
        public void CE2276_E3b_NoStair_SendsNobody_AndAMilitiaPlatoonNeverSurveys()
        {
            var p = new Platoon(squads: 3);
            Defend(p);
            p.Ticks(6);
            AnswerBuilding(p, stairs: false);
            p.ReportSpot(p.Bravo, new Vector3(2f, 2f, 0.5f), 2);
            p.Ticks(12);
            Assert.Equal(1, DefendOrders(p, p.Charlie));

            var militia = new Platoon(squads: 3);
            if (!militia.S.Repo.IsComponentTypeRegistered<CombatProficiency>()) militia.S.Repo.RegisterComponent<CombatProficiency>();
            militia.S.Repo.AddComponent(militia.S.Commander, new CombatProficiency { Authored = ProficiencyOf.Militia, Set = CombatProficiency.AuthoredSet });
            Defend(militia);
            militia.Ticks(6);
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(militia.S.Repo, militia.S.Commander, PlatoonDefendBehavior.BuildingSite).IsNull);
        }

        /// <summary>⭐ <c>CE-2276</c> E-1 (DA-51, DA-52) — the order NAMES the squads: Bravo on the line west, Alpha on the line east, Charlie
        /// the reserve; the slices follow the squads' bearings from the position, not their roster order (Bravo, further left, gets the
        /// left half). ✅ Red-proof: slices in roster order ⇒ Alpha gets the left half.</summary>
        [Fact]
        public void CE2276_PlatoonDefend_NamedSquads_TakeTheirPoints_AndTheSlicesFollowTheirBearings()
        {
            var p = new Platoon(squads: 3);
            p.S.Order("{\"Position\":[0,0,0],\"Left\":270,\"Right\":90,\"MaxRange\":150,\"Squads\":["
                    + "{\"Squad\":1,\"Point\":[30,10,0]},{\"Squad\":2,\"Point\":[-30,10,0]},{\"Squad\":3,\"Reserve\":true,\"Point\":[0,-50,0]}]}",
                      BehaviorNames.PlatoonDefend);   // ⭐ CE-4988 — a WIDE front: a narrow one is no longer split
            p.Ticks(6);
            Assert.Equal<Vector3>(new Vector3(30f, 10f, 0f), DefendOrderTo(p, p.Alpha).Position);
            Assert.Equal<Vector3>(new Vector3(0f, -50f, 0f), DefendOrderTo(p, p.Charlie).Position);
            Assert.Equal(265.5f, MathF.Round(SectorOf(p, p.Bravo).LeftBearing, 2));
            Assert.Equal(355.5f, MathF.Round(SectorOf(p, p.Alpha).LeftBearing, 2));
            Assert.Equal(0, SectorOf(p, p.Charlie).ArcSet);
        }

        // ── CE-1056 I-2d — the squad Dismount drill (Squad Tactics §5a) ──────────────────────────────────────────────────────

        private static Entity Carrier(Squad s, Vector3 at, params int[] aboard)
        {
            var v = s.Repo.CreateEntity();
            s.Repo.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(v, new PassengerBuffer());
            foreach (int i in aboard) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[i], v));
            return v;
        }

        private static Fbt.NodeStatus? RunUntilFinished(Squad s, int ticks)
        {
            for (int i = 0; i < ticks; i++) { s.Tick(); if (s.Finished(out var r)) return r; }
            return null;
        }

        [Fact]
        public void CE1056_SquadDismount_EveryMemberAboardIsToldToDisembark_TheRestHold_DoneWhenNobodyIsAboard()
        {
            var s = new Squad(members: 4);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2);
            s.Order("{}", BehaviorNames.SquadDismount);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later

            Assert.Equal(SquadDismountManeuver.ManeuverKind, s.Kind);
            var last = s.Orders.GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            for (int i = 0; i < 3; i++) Assert.Equal(BehaviorNames.Disembark, last[s.Members[i]].IntentId);
            Assert.Equal(BehaviorNames.CombatPosture, last[s.Members[3]].IntentId);                  // already out: holds
            Assert.All(last.Values, o => Assert.Equal(BehaviorOrigin.Superior, o.Origin));

            Embarkation.Disembark(s.Repo, s.Members[0]);
            Embarkation.Disembark(s.Repo, s.Members[1]);
            Assert.Null(RunUntilFinished(s, 5));                                                     // one still aboard
            Embarkation.Disembark(s.Repo, s.Members[2]);
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
            Assert.Equal(0, s.Repo.GetComponentRO<PassengerBuffer>(apc).Count);
            Ticks(s, 2);
            Assert.Contains(s.Clears, c => c.Entity == s.Members[0]);                                // its orders released (A5)
        }

        [Fact]
        public void CE1056_SquadDismount_SomebodyStuckAboard_FailsAfterItsTimeout()
        {
            var s = new Squad(members: 3);
            Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2);
            s.Order("{\"timeoutSeconds\":1}", BehaviorNames.SquadDismount);
            Assert.Equal(Fbt.NodeStatus.Failure, RunUntilFinished(s, 120));                          // 1 s at 16 ms a tick
        }

        /// <summary>⭐ <c>CE-1056</c> — under fire while mounted the squad gets out, then reacts to contact. ⭐ <c>CE-2307</c> (CH-3, Squad Tactics
        /// §5b): only once its carrier STANDS — a carrier that drives on carries it out of the kill zone. ✅ Red-proof (CE-2307): the standing
        /// test dropped ⇒ the squad bails out of the moving carrier. ⭐ <c>CE-2313</c>: nor while it PUSHES THROUGH, even in the moment it
        /// slows near a stop. ✅ Red-proof: the push-through test dropped ⇒ the squad gets out of the pushing carrier.</summary>
        [Fact]
        public void CE1056_BasicSquadSop_UnderFireWhileMounted_Dismounts_ThenReactsToContactOnceOut()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2, 3);

            s.Repo.AddComponent(apc, new SimVelocity { Linear = new Vector3(8f, 0f, 0f) });          // ⭐ CE-2307 (CH-3) — it drives on
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, SopReactionFrames);   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // nobody gets out of a moving carrier: it rides
            s.Repo.GetComponentRW<SimVelocity>(apc).Linear = Vector3.Zero;                           // it nearly stops…
            if (!s.Repo.HasComponent<BehaviorState>(apc)) s.Repo.AddComponent(apc, new BehaviorState());
            s.Repo.GetComponentRW<BehaviorState>(apc).ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.PushThrough);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, SopReactionFrames);   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // ⭐ CE-2313 — …but it is pushing through: ride on
            s.Repo.GetComponentRW<BehaviorState>(apc).ActiveBehaviorHash = 0;                         // it stops for good

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, SopReactionFrames);   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.SquadDismount, s.TaskName);                                   // row 1: mounted ⇒ get out
            Assert.Equal(BehaviorOrigin.Reaction, s.Repo.GetComponent<BehaviorState>(s.Commander).Origin);

            foreach (var m in s.Members) Embarkation.Disembark(s.Repo, m);
            Ticks(s, 10);
            Assert.NotEqual(BehaviorNames.SquadDismount, s.TaskName);                                // done once nobody is aboard

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, SopReactionFrames);   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);                                  // out: the battle drill
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐⭐ <c>CE-4032</c> — a squad in a carrier that has STOPPED gets out when an enemy is known within 300 m (here by the
        /// carrier's crew — the cabin hides its passengers' eyes), though nobody fired at it; while the carrier drives, or with the enemy
        /// farther, it rides. 📌 Live on <c>uc-urban-battle</c>: Squad A sat in a wedged APC for ten minutes 50 m from the fight. ✅ Red-proof:
        /// the row's condition false ⇒ it rides on.</summary>
        [Fact]
        public void CE4032_BasicSquadSop_AnEnemyNearAHaltedCarrier_TheSquadGetsOut()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2, 3);
            s.Repo.AddComponent(apc, new SimVelocity { Linear = new Vector3(8f, 0f, 0f) });
            if (!s.Repo.HasComponent<Fdp.Core.EntityInfo>(apc)) s.Repo.AddComponent(apc, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
            s.Repo.AddComponent(apc, new Fdp.Toolkit.Perception.Components.TargetMemory());
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(400f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(enemy, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            void Seen(float x)
            {
                ref var mem = ref s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(apc);
                Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)enemy.PackedValue, x, 0f, 1f, Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo));
            }

            Seen(50f);
            Ticks(s, 20);   // the SOP re-evaluates every 0.2 s (nothing wakes it: no fire)
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // it drives: ride on
            s.Repo.GetComponentRW<SimVelocity>(apc).Linear = Vector3.Zero;                           // it stops
            Seen(400f);
            Ticks(s, 20);
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // the enemy 400 m off: ride on
            Seen(50f);
            Ticks(s, 20);   // the SOP re-evaluates every 0.2 s (nothing wakes it: no fire)
            Assert.Equal(BehaviorNames.SquadDismount, s.TaskName);                                   // 50 m off and stopped: get out
            Assert.Equal(ReactionUrgency.Contact, s.Repo.GetComponent<BehaviorState>(s.Commander).Urgency);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐ <c>CE-2347</c> — the dead left in a halted carrier do not keep the squad "aboard": with an enemy near, the SOP does
        /// not start a dismount for them, and a dismount ends once every man who can act is out. 📌 Live on <c>uc-urban-battle</c>: Squad B's
        /// dead, still seated in the wrecked IFV, started a dismount every ~9 s for 25 minutes. ✅ Red-proof: <c>OutOfTheFight</c> always
        /// false ⇒ the dismount never ends.</summary>
        [Fact]
        public void CE2347_TheDeadLeftInAHaltedCarrier_DoNotKeepTheSquadAboard()
        {
            var s = new Squad(members: 3);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2);
            s.Repo.AddComponent(apc, new SimVelocity { Linear = Vector3.Zero });
            Down(s, s.Members[0], 0f);                                                                               // dead in his seat
            s.Order("{}", BehaviorNames.SquadDismount);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Embarkation.Disembark(s.Repo, s.Members[1]);
            Assert.Null(RunUntilFinished(s, 5));                                                                     // one who can act is aboard
            Embarkation.Disembark(s.Repo, s.Members[2]);
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));                                            // only the dead remain: done
            Assert.False(SquadDismountBehavior.AnyMemberAboard(s.Repo, s.Commander));
        }

        /// <summary>⭐ <c>CE-2347</c> — the enemy near a halted carrier must be NEAR NOW: a contact last perceived more than
        /// <see cref="SquadSopConditions.HaltedContactFreshTicks"/> ago does not put the squad out (📌 live: a squad remounting after 30 s of
        /// quiet was put out again by contacts minutes old). ✅ Red-proof: the freshness test dropped ⇒ it gets out.</summary>
        [Fact]
        public void CE2347_BasicSquadSop_AnOldContactNearAHaltedCarrier_DoesNotPutTheSquadOut()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2, 3);
            s.Repo.AddComponent(apc, new SimVelocity { Linear = Vector3.Zero });                                     // it stands
            if (!s.Repo.HasComponent<Fdp.Core.EntityInfo>(apc)) s.Repo.AddComponent(apc, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
            s.Repo.AddComponent(apc, new Fdp.Toolkit.Perception.Components.TargetMemory());
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(50f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(enemy, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            uint seen = Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo);                                          // as perception stamps it (CE-3292)
            for (uint i = 0; i < SquadSopConditions.HaltedContactFreshTicks + 60; i++) s.Tick();                    // 11 s pass
            ref var mem = ref s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(apc);
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)enemy.PackedValue, 50f, 0f, 1f, seen);
            Ticks(s, 20);
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                                       // old news: ride on
        }

        /// <summary>⭐ <c>CE-2347</c> — a carrier that cannot move (destroyed, or a mobility kill) STANDS for its squad, whatever velocity it
        /// still shows: 📌 live on <c>uc-urban-battle</c> the APC was destroyed at ~31 s, its replicated velocity froze at 0.33 m/s for 140 s,
        /// and Squad A sat in the wreck 55 m from the enemy. ✅ Red-proof: the <c>CanMove</c> term dropped ⇒ it rides on.</summary>
        [Fact]
        public void CE2347_BasicSquadSop_ACarrierThatCannotMove_StandsForItsSquad_WhateverItsVelocity()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2, 3);
            s.Repo.AddComponent(apc, new SimVelocity { Linear = new Vector3(8f, 0f, 0f) });                       // it still "drives"
            if (!s.Repo.HasComponent<Fdp.Core.EntityInfo>(apc)) s.Repo.AddComponent(apc, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
            s.Repo.AddComponent(apc, new Fdp.Toolkit.Perception.Components.TargetMemory());
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(50f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(enemy, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            ref var mem = ref s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(apc);
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)enemy.PackedValue, 50f, 0f, 1f, Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo));
            Ticks(s, 20);
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                                       // it drives: ride on
            s.Repo.AddComponent(apc, new ActorCapabilityState { Capabilities = ActorCapabilities.None });           // dead in the water
            Ticks(s, 20);
            Assert.Equal(BehaviorNames.SquadDismount, s.TaskName);                                                   // the wreck stands: get out
        }

        /// <summary>⭐ <c>CE-2353</c> — a NEUTRAL in the squad's pool near a halted carrier is no enemy: the squad rides on (the same test
        /// the platoon's SPOT uses, <c>StaffSystems.ComposeSpot</c>). 📌 Live on <c>uc-urban-battle</c>: two civilians 30 m off put every
        /// remounting squad out again, so the convoy secured and remounted for ten minutes and never moved on. The same man Hostile puts
        /// it out (the pool half is live). ✅ Red-proof: the neutral test dropped ⇒ it gets out for the civilian.</summary>
        [Fact]
        public void CE2353_BasicSquadSop_ANeutralNearAHaltedCarrier_DoesNotPutTheSquadOut()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var apc = Carrier(s, new Vector3(0f, 0f, 0f), 0, 1, 2, 3);
            s.Repo.AddComponent(apc, new SimVelocity { Linear = Vector3.Zero });                                     // it stands
            if (!s.Repo.HasComponent<Fdp.Core.EntityInfo>(apc)) s.Repo.AddComponent(apc, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
            var man = s.Repo.CreateEntity();
            s.Repo.AddComponent(man, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(man, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Neutral });
            void SeenNow()
            {
                ref var squad = ref s.Repo.GetComponentRW<SquadCognitiveState>(s.Commander);
                var span = System.Runtime.InteropServices.MemoryMarshal.CreateSpan(
                    ref System.Runtime.CompilerServices.Unsafe.As<SquadContactPoolSlots, SquadContact>(ref squad.Contacts.Contacts), 16);
                span[0] = new SquadContact { EntityId = (long)man.PackedValue, PositionX = 30f, ThreatScore = 1f, SourceMembersMask = 1,
                                             LastSeenTick = Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo) };   // seen NOW (CE-3292)
                squad.Contacts.Count = 1;
            }
            for (int i = 0; i < 20; i++) { SeenNow(); s.Tick(); }
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                                       // a civilian: ride on
            s.Repo.SetComponent(man, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            for (int i = 0; i < 20; i++) { SeenNow(); s.Tick(); }
            Assert.Equal(BehaviorNames.SquadDismount, s.TaskName);                                                   // an enemy: get out
        }

        // ── CE-2173 slice 3 (B10; docs/designs/air-attack/DESIGN_Air_Operations.md §9) — the squad Embark drill, the mirror of Dismount ──

        private static Entity Helicopter(Squad s, Vector3 at, int networkId)
        {
            var v = Carrier(s, at);
            s.Repo.AddComponent(v, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
            return v;
        }

        /// <summary>⭐ <c>CE-2173</c> — SquadEmbark tells every member to board the named vehicle (the library <c>Embark</c>, at Superior),
        /// keeps running while anybody is out, and succeeds when all are aboard IT; the members' orders are released. ✅ Red-proofs:
        /// counting "aboard ANY vehicle" (a member left in another carrier) ⇒ Success too early ⇒ red; ordering only the members still
        /// out ⇒ a member aboard the wrong vehicle stays there ⇒ red.</summary>
        [Fact]
        public void CE2173_SquadEmbark_EveryMemberIsToldToBoard_DoneWhenAllAreAboardThatVehicle()
        {
            var s = new Squad(members: 3);
            var heli = Helicopter(s, new Vector3(0f, 20f, 0f), 2173);
            var other = Carrier(s, new Vector3(50f, 0f, 0f), 2);                                    // member 2 sits in ANOTHER vehicle
            s.Order("{\"vehicle\":2173}", BehaviorNames.SquadEmbark);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later

            Assert.Equal(SquadEmbarkManeuver.ManeuverKind, s.Kind);
            var last = s.Orders.GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            Assert.All(s.Members, m => Assert.Equal(BehaviorNames.Embark, last[m].IntentId));
            Assert.All(last.Values, o => Assert.Contains("2173", o.JsonParams));
            Assert.All(last.Values, o => Assert.Equal(BehaviorOrigin.Superior, o.Origin));

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[0], heli));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[1], heli));
            Assert.Null(RunUntilFinished(s, 5));                                                     // member 2 is in the other one
            Embarkation.Disembark(s.Repo, s.Members[2], other);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[2], heli));
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
            Assert.Equal(3, s.Repo.GetComponentRO<PassengerBuffer>(heli).Count);
            Ticks(s, 2);
            Assert.Contains(s.Clears, c => c.Entity == s.Members[0]);                                // its orders released (A5)
        }

        /// <summary>⭐ <c>CE-2173</c> — a member carrying a casualty is told <c>LoadCasualty</c> (seat him, then board), and the drill is not
        /// done while he still carries him; somebody who never gets in fails the drill on its timeout; a vehicle that is gone fails it at
        /// once. ✅ Red-proof: giving the carrier plain <c>Embark</c> ⇒ he would board carrying the man (nested) ⇒ red.</summary>
        [Fact]
        public void CE2173_SquadEmbark_ACarrierLoadsHisCasualtyFirst_AStragglerTimesOut_AGoneVehicleFails()
        {
            var s = new Squad(members: 2);
            var heli = Helicopter(s, new Vector3(0f, 20f, 0f), 2174);
            var down = s.Repo.CreateEntity();
            s.Repo.AddComponent(down, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(s.Members[0], new PassengerBuffer());                                  // member 0 carries him
            s.Repo.GetComponentRW<PassengerBuffer>(s.Members[0]).Passengers[0] = down;
            s.Repo.GetComponentRW<PassengerBuffer>(s.Members[0]).Count = 1;
            s.Order("{\"vehicle\":2174,\"timeoutSeconds\":1}", BehaviorNames.SquadEmbark);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            var last = s.Orders.GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            Assert.Equal(BehaviorNames.LoadCasualty, last[s.Members[0]].IntentId);
            Assert.Equal(BehaviorNames.Embark, last[s.Members[1]].IntentId);
            Assert.Equal(Fbt.NodeStatus.Failure, RunUntilFinished(s, 120));                          // nobody got in within 1 s

            var t = new Squad(members: 2);
            var gone = Helicopter(t, Vector3.Zero, 2175);
            t.Order("{\"vehicle\":2175}", BehaviorNames.SquadEmbark);
            Ticks(t, 3);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            t.Repo.DestroyEntity(gone);
            Assert.Equal(Fbt.NodeStatus.Failure, RunUntilFinished(t, 5));
        }

        /// <summary>⭐ <c>CE-9023</c> — a KILLED man (his body stays, Health 0) does not hold the squad back: the drill is done once every LIVING
        /// member is aboard. 📐 Live <c>uc-urban-battle</c>: Squad A's four riflemen died at the IED; its leader boarded the IFV at 79 s, but
        /// <c>SquadEmbark</c> ran to its 60 s timeout and failed, and the platoon waited out its 120 s remount timeout — the convoy moved on
        /// at 195 s, after the row's 200 s window in the regression run. ✅ Red-proof: <c>AboardIt</c> judging the entity only ⇒ Failure.</summary>
        [Fact]
        public void CE9023_SquadEmbark_TheDeadDoNotHoldTheSquadBack_DoneWhenTheLivingAreAboard()
        {
            var s = new Squad(members: 3);
            var heli = Helicopter(s, new Vector3(0f, 20f, 0f), 9023);
            foreach (var m in new[] { s.Members[1], s.Members[2] })   // killed: the body stays
            {
                if (s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(m)) s.Repo.SetComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
                else s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            }
            s.Order("{\"vehicle\":9023,\"timeoutSeconds\":30}", BehaviorNames.SquadEmbark);
            Ticks(s, 4);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[0], heli));
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
            Assert.True(SquadEmbarkBehavior.AllAboard(s.Repo, s.Commander, heli));
        }

        // ── CE-2173 slice 3 (B8, B10; Air Operations §9b) — riding, unloading, and the helicopter brain's hold release ──────────────

        /// <summary>A helicopter (Rotorcraft, a route phase) at <paramref name="at"/> with <paramref name="aboard"/> seated.</summary>
        private static Entity AirCarrier(Squad s, Vector3 at, NavigationPhase phase, int networkId, params int[] aboard)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!s.Repo.IsComponentTypeRegistered<NavigationStatus>()) s.Repo.RegisterComponent<NavigationStatus>();
            var v = Carrier(s, at, aboard);
            s.Repo.AddComponent(v, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            s.Repo.AddComponent(v, new NavigationStatus { Phase = phase });
            s.Repo.AddComponent(v, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
            return v;
        }

        private static void SetPhase(Squad s, Entity v, NavigationPhase phase) => s.Repo.GetComponentRW<NavigationStatus>(v).Phase = phase;

        /// <summary>⭐ <c>CE-2173</c> — a squad all aboard a FLYING helicopter rides (<c>SquadRide</c>, a reaction: its task waits); shot at in
        /// the air it rides on — nobody gets out of a flying aircraft; when the helicopter holds at an Unload stop the squad dismounts, and
        /// once everyone is out its task resumes. ✅ Red-proofs: the under-fire dismount row without the on-the-ground gate ⇒ SquadDismount in
        /// the air ⇒ red; no Unloading row ⇒ the squad rides on at the LZ ⇒ red.</summary>
        [Fact]
        public void CE2173_BasicSquadSop_ASquadInAFlyingHelicopter_RidesThroughFire_AndDismountsWhenItUnloads()
        {
            var s = new Squad(members: 3);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 80f), NavigationPhase.Following, 2176, 0, 1, 2);
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // all aboard ⇒ ride
            Assert.Equal(BehaviorOrigin.Reaction, s.Repo.GetComponent<BehaviorState>(s.Commander).Origin);

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // shot at in the air: ride on

            s.Teleport(heli, Vector3.Zero);
            SetPhase(s, heli, NavigationPhase.Unloading);
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadDismount, s.TaskName);                                   // the LZ: get out

            foreach (var m in s.Members) Embarkation.Disembark(s.Repo, m);
            Ticks(s, 10);
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);                               // out: the task resumes
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        /// <summary>⭐ <c>CE-2173</c> — boarding is not paused by the first man in (the Ride row needs EVERY live member aboard); once the last
        /// one is in, the squad rides; under fire at the Pickup stop (<c>Loading</c>, on the ground) it stays aboard — the aircraft is its
        /// way out, and the Unloading row does not fire at a pickup. ✅ Red-proofs: Riding as "any member aboard" ⇒ the boarding is paused
        /// by a Ride ⇒ red; the dismount row accepting a Loading carrier ⇒ SquadDismount ⇒ red.</summary>
        [Fact]
        public void CE2173_BasicSquadSop_BoardingIsNotPausedByTheFirstManIn_AndAtAPickupTheSquadStaysAboard()
        {
            var s = new Squad(members: 3);
            var heli = AirCarrier(s, Vector3.Zero, NavigationPhase.Loading, 2177);
            s.Order("{\"vehicle\":2177}", BehaviorNames.SquadEmbark);
            s.StartSop("BasicSquadSop");
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[0], heli));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[1], heli));
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadEmbark, s.TaskName);                                     // two of three: still boarding

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[2], heli));
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // all in: ride

            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
            Ticks(s, 20);   // the SOP decides every 0.2 s (BrainTickSystem.SopTickPeriod)
            Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                       // under fire at the pickup: stay in
            Assert.Equal(3, s.Repo.GetComponentRO<PassengerBuffer>(heli).Count);
        }

        /// <summary>⭐ <c>CE-2173</c> — the helicopter's BRAIN ends its holds (the FollowRoute node fills <c>ReleaseHold</c>): an Unload stop when
        /// nobody alive is aboard; a Pickup stop when every live member of the waypoint's unit is aboard THIS helicopter; never while it is
        /// just flying. ✅ Red-proofs: releasing a Pickup on "anybody aboard" ⇒ released with one man ⇒ red; releasing an Unload while a man
        /// is aboard ⇒ red.</summary>
        [Fact]
        public void CE2173_TheHelicoptersBrain_ReleasesAnUnloadWhenEmpty_AndAPickupWhenItsUnitIsAboard()
        {
            var s = new Squad(members: 2);
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 2180 });
            var heli = AirCarrier(s, new Vector3(5f, 0f, 0f), NavigationPhase.Unloading, 2178, 0);
            var route = s.Repo.CreateEntity();
            s.Repo.AddComponent(route, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 2179 });
            var plan = new Hrot.Map.Common.Components.RoutePlan();
            plan = plan.WithWaypoints(w =>
            {
                w.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(500f, 0f, 0f), Kind = RouteWaypointKind.Ground, Hold = RouteHold.Unload });
                w.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = Vector3.Zero, Kind = RouteWaypointKind.Ground, Hold = RouteHold.Pickup, HoldUnit = new Fdp.Toolkit.Replication.EntityRef(2180) });
            });
            s.Repo.SetManagedComponent(route, plan);                                                  // RoutePlan: SimHostComponentRegistry

            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                // a man still aboard at the Unload stop
            Embarkation.Disembark(s.Repo, s.Members[0], heli);
            Assert.True(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                 // empty: release

            SetPhase(s, heli, NavigationPhase.Loading);
            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                // nobody of the unit aboard
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[0], heli));
            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                // one of two
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[1], heli));
            Assert.True(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                 // the whole unit: release

            SetPhase(s, heli, NavigationPhase.Following);
            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 2179));                                // flying: nothing to release
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14007</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R4) — A HELICOPTER DOWN ON A CARRIER'S FLIGHT DECK IS ON
        /// THE GROUND, so its Unload hold releases and its passengers get out. 📐 The defect: the height fallback asked
        /// <c>GroundHeightAt</c> — the BARE TERRAIN — so an airframe on a deck 19.54 m up read as flying and the hold never released; its squad
        /// stayed aboard for ever. That is <c>CE-2207</c>'s shape ("a helicopter's stop waited for its crew"), one deck higher.
        /// ⚠ The phase arms above answer first, so one its own model LANDED was already fine — this is the PLACED / phase-less case, as CE-3819.
        /// 🔴 Red-proof: <c>SurfaceZ</c> put back to <c>GroundHeightAt</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE14007_AHelicopterOnACarriersDeck_IsOnTheGround_SoItsHoldCanRelease()
        {
            var s = new Squad(members: 1);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!s.Repo.IsComponentTypeRegistered<NavigationStatus>()) s.Repo.RegisterComponent<NavigationStatus>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.DoorState>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FramedBuilding>()) s.Repo.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            s.Repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();

            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "ce14007", assets);
            s.Repo.SetSingletonManaged(terrain);

            const float DeckZ = 19.54f;   // cvn65-flight-deck's floor (CE-3818)
            var ship = s.Repo.CreateEntity();
            s.Repo.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            s.Repo.AddComponent(ship, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });

            var heli = s.Repo.CreateEntity();
            s.Repo.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            s.Repo.AddComponent(heli, new NavigationStatus { Phase = NavigationPhase.Idle });   // no phase to answer for it: the height decides
            s.Repo.AddComponent(heli, new SimTransform { Position = new Vector3(40f, 10f, DeckZ), Rotation = Quaternion.Identity });
            Assert.True(AirHolds.OnTheGround(s.Repo, heli), "down on the carrier's deck");

            s.Repo.GetComponentRW<SimTransform>(heli).Position = new Vector3(40f, 10f, DeckZ + 50f);
            Assert.False(AirHolds.OnTheGround(s.Repo, heli), "50 m over her deck it is flying");

            // and off the ship's side it is over the sea, not over a deck
            s.Repo.GetComponentRW<SimTransform>(heli).Position = new Vector3(40f, 300f, DeckZ);
            Assert.False(AirHolds.OnTheGround(s.Repo, heli), "beside the ship there is no deck under it");
        }

        /// <summary>⭐ <c>CE-13115</c> (Water &amp; Boats §10.9 A1) — a BOAT afloat is not "on the ground", so the SOP's under-fire dismount keeps its squad
        /// aboard (a stopped boat in deep water is no place to get out); aground (bow on the bed) it is. A ground vehicle still always is.
        /// 🔴 Red-proof: the naval branch dropped ⇒ a boat afloat counts as on the ground ⇒ red.</summary>
        [Fact]
        public void CE13115_ABoatAfloat_IsNotOnTheGround_AgroundItIs()
        {
            var s = new Squad(members: 1);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!s.Repo.IsComponentTypeRegistered<NavigationStatus>()) s.Repo.RegisterComponent<NavigationStatus>();
            var boat = s.Repo.CreateEntity();
            s.Repo.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
            s.Repo.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            s.Repo.AddComponent(boat, new NavigationStatus { Phase = NavigationPhase.Following });
            Assert.False(AirHolds.OnTheGround(s.Repo, boat));                                      // afloat, under way
            s.Repo.GetComponentRW<NavigationStatus>(boat).Phase = NavigationPhase.Idle;
            Assert.False(AirHolds.OnTheGround(s.Repo, boat));                                      // afloat, stopped: still deep water
            s.Repo.GetComponentRW<NavigationStatus>(boat).Phase = NavigationPhase.Aground;
            Assert.True(AirHolds.OnTheGround(s.Repo, boat));                                       // the bow on the bed

            var truck = s.Repo.CreateEntity();
            s.Repo.AddComponent(truck, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(truck, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            Assert.True(AirHolds.OnTheGround(s.Repo, truck));                                      // a ground vehicle, as ever
        }

        /// <summary>⭐ Airborne insertion B-3 (docs/designs/airborne/DESIGN_Airborne_Insertion.md D-7) — a ROPE hold ends only when nobody is
        /// aboard AND nobody hangs on its ropes (a fast-rope Descent anchored to it, short of Landed): the men leave the passenger list at
        /// the door, so Unload's rule alone would fly off with them on the ropes. A DROP leg ends when nobody is aboard. Neither is "on the
        /// ground". ✅ Red-proof: Roping released on "nobody aboard" alone ⇒ released with a man mid-rope ⇒ red.</summary>
        [Fact]
        public void B3_TheHelicoptersBrain_ReleasesARopeHold_OnlyWhenNobodyIsOnItsRopes_AndADropWhenEmpty()
        {
            var s = new Squad(members: 1);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 24f), NavigationPhase.Roping, 2190, 0);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Descent>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Descent>();

            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 0));                                   // a man still aboard
            Assert.False(AirHolds.OnTheGround(s.Repo, heli));                                         // a hover is not the ground
            Embarkation.Disembark(s.Repo, s.Members[0], heli);
            s.Repo.AddComponent(s.Members[0], new Fdp.Toolkit.Motion.Descent
                { Kind = Fdp.Toolkit.Motion.DescentKind.FastRope, Phase = Fdp.Toolkit.Motion.DescentPhase.Slide, Anchor = heli });
            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 0));                                   // out, but on the rope
            s.Repo.GetComponentRW<Fdp.Toolkit.Motion.Descent>(s.Members[0]).Phase = Fdp.Toolkit.Motion.DescentPhase.Landed;
            Assert.True(AirHolds.ShouldRelease(s.Repo, heli, 0));                                    // down: release

            SetPhase(s, heli, NavigationPhase.Dropping);
            Assert.True(AirHolds.ShouldRelease(s.Repo, heli, 0));                                    // the stick is out
            Assert.False(AirHolds.OnTheGround(s.Repo, heli));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[0], heli));
            Assert.False(AirHolds.ShouldRelease(s.Repo, heli, 0));                                   // a jumper still aboard

            // ⭐ CE-1118 — the CREW stays aboard and holds nothing: a door gunner in a Gunner seat (the doors-off UH-60's seats 8–11)
            //   ✅ Red-proof: every live passenger counted ⇒ the gunner holds the Drop for ever ⇒ red.
            Embarkation.Disembark(s.Repo, s.Members[0], heli);
            var gunner = s.Repo.CreateEntity();
            var crew = new CarrierSeats { SeatCount = 2 };
            crew.Roles[0] = SeatRole.Passenger; crew.Roles[1] = SeatRole.Gunner;
            s.Repo.AddComponent(heli, crew);
            ref var buf = ref s.Repo.GetComponentRW<PassengerBuffer>(heli);
            buf.Passengers[1] = gunner; buf.Count = 1;
            Assert.True(AirHolds.ShouldRelease(s.Repo, heli, 0));                                    // only the crew: release
        }

        // ── CE-1118 H-1 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §6) — the airborne drills ────────────────────────────────

        private static void Descents(Squad s)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Descent>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            if (!s.Repo.IsComponentTypeRegistered<SimVelocity>()) s.Repo.RegisterComponent<SimVelocity>();
        }

        /// <summary>⭐ CE-18073 — how a man leaves is a named choice; the scenario files that say it as a number still read. 🔴 Red-proof: the field a byte again ⇒ the name does not read.</summary>
        [Theory]
        [InlineData("{\"exit\":2}", Fdp.Toolkit.Motion.ExitKind.JumpOut)]
        [InlineData("{\"exit\":\"JumpOut\"}", Fdp.Toolkit.Motion.ExitKind.JumpOut)]
        [InlineData("{\"exit\":\"RopeDown\"}", Fdp.Toolkit.Motion.ExitKind.RopeDown)]
        [InlineData("{}", Fdp.Toolkit.Motion.ExitKind.StepOut)]
        public void CE18073_ADisembarksExit_ReadsAsANameOrAsTheOldNumber(string json, Fdp.Toolkit.Motion.ExitKind exit)
            => Assert.Equal(exit, System.Text.Json.JsonSerializer.Deserialize<DisembarkParamsJsonDto>(json, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).Exit);

        private static DisembarkParamsJsonDto ExitOf(AssignTacticalIntentEvent o)
            => System.Text.Json.JsonSerializer.Deserialize<DisembarkParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static Vector3 ObjectiveOf(AssignTacticalIntentEvent o)
            => System.Text.Json.JsonSerializer.Deserialize<CombatPostureParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).Advance.Objective;

        /// <summary>A flat 10 × 10 m roof 12 m up at [−5, 5]², the ground at 0 elsewhere.</summary>
        private sealed class RoofWorld : Fdp.Toolkit.World.IWorldQuery
        {
            private static bool OnRoof(float x, float y) => x >= -5f && x <= 5f && y >= -5f && y <= 5f;
            public float GroundHeightAt(float x, float y) => 0f;
            public float SurfaceZ(float x, float y, float zHint) => OnRoof(x, y) && zHint >= 6f ? 12f : 0f;
            public IReadOnlyList<float> SurfacesAt(float x, float y, out int groundIndex) { groundIndex = 0; return OnRoof(x, y) ? new[] { 0f, 12f } : new[] { 0f }; }
            public float ResolveLevel(float x, float y, int level) => level > 0 && OnRoof(x, y) ? 12f : 0f;
            public bool TryStandAt(float x, float y, float zHint, out float z) { z = SurfaceZ(x, y, zHint); return true; }
            public bool SightBlocked(Vector3 from, Vector3 to) => false;
            public void Trace(Vector3 from, Vector3 to, Fdp.Toolkit.World.TracePurpose purpose, List<Fdp.Toolkit.World.TraceCrossing> into) { }
        }

        /// <summary>⭐ D-20 — the ring keeps every spot ON the roof it is centred on (shrunk to fit a 10 × 10 m roof), never over the ledge;
        /// on open ground it is the full ring. ✅ Red-proof: without the surface test the 5 m ring's corners-free spots at 5 m on the axes sit
        /// on the edge and the diagonal ones (3.5 m) fit, but the 3 m-offset centre's far spots fall off ⇒ red.</summary>
        [Fact]
        public void CE1118_TheRing_StaysOnTheRoof_AndIsWholeOnOpenGround()
        {
            var roof = new RoofWorld();
            var centre = new Vector3(2f, 0f, 12f);   // the rope point, off the roof's middle
            for (int k = 0; k < 8; k++)
            {
                var spot = AirborneDrill.RingSpot(roof, centre, k, 8, 5f);
                Assert.InRange(spot.X, -5f, 5f);
                Assert.InRange(spot.Y, -5f, 5f);
                Assert.Equal(12f, spot.Z);
            }
            var open = AirborneDrill.RingSpot(roof, new Vector3(50f, 0f, 0f), 2, 8, 5f);
            Assert.Equal(5f, Vector2.Distance(new Vector2(open.X, open.Y), new Vector2(50f, 0f)), 3);
        }

        /// <summary>
        /// ⭐ CE-1118 H-1 ★ — eight men down two ropes: never two men on one rope closer than 3 m (the next leaves when the one below is 3 m
        /// down), the ropes alternate, all eight down within 15 s of the first, then each takes a DISTINCT spot in the ring round the rope
        /// point, and the drill ends in Success. The test plays the carrier's owner and the rope: an exit applies 1.2 s after its order (the
        /// interaction crossing nodes), a man slides at a slow 2 m/s, lands at the ground and is off the rope 1 s later. ⚠ The two are
        /// chosen so the mutants SHOW: the one below slides on while the next man's exit is in flight, so a shorter gap is only caught while
        /// 0.5 m + 2 m/s × 1.2 s stays under 3 m — and eight men still come down in ≈ 14 s.
        /// ✅ Red-proofs (mutants, both red): <c>RopeClear</c> true while the last man is still aboard ⇒ two exits queued on one rope ⇒ red;
        /// the 3 m gap cut to 0.5 m ⇒ the next man out with the one below 2 m down ⇒ red.
        /// </summary>
        [Fact]
        public void CE1118_SquadFastRope_OneManPerRopeAtATime_AllDownIn15s_ThenARing()
        {
            var s = new Squad(members: 8);
            Descents(s);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 12f), NavigationPhase.Roping, 11180, 0, 1, 2, 3, 4, 5, 6, 7);
            s.Order("{}", BehaviorNames.SquadFastRope);
            var landedAt = new Dictionary<Entity, double>();
            var pending = new Dictionary<Entity, (double At, byte Rope)>();   // exits ordered, not yet applied by the carrier's owner
            var ropes = new List<byte>();
            double t = 0, first = -1, lastLanded = 0;
            int seen = 0;
            Fbt.NodeStatus? result = null;
            for (int tick = 0; tick < 2500 && result == null; tick++)
            {
                s.Tick(); t += 0.016;
                for (; seen < s.Orders.Count; seen++)
                {
                    var o = s.Orders[seen];
                    if (o.IntentId == BehaviorNames.Disembark)
                    {
                        var exit = ExitOf(o);
                        Assert.Equal(Fdp.Toolkit.Motion.ExitKind.RopeDown, exit.Exit);
                        if (!pending.ContainsKey(o.Entity) && Embarkation.IsAboard(s.Repo, o.Entity, heli)) pending[o.Entity] = (t + 1.2, exit.AnchorIndex);
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture) s.Teleport(o.Entity, ObjectiveOf(o));   // he walks to his spot
                }
                foreach (var (man, (at, rope)) in pending.ToList())   // the carrier's owner applies the exit, 1.2 s on
                {
                    if (t < at) continue;
                    pending.Remove(man);
                    Assert.True(Fdp.Toolkit.Motion.DescentRules.DoorPoint(s.Repo, heli, rope, out var door));
                    foreach (var m in s.Members)
                        if (s.Repo.HasComponent<Fdp.Toolkit.Motion.Descent>(m) && s.Repo.GetComponentRO<Fdp.Toolkit.Motion.Descent>(m).AnchorIndex == rope
                            && s.Repo.GetComponentRO<Fdp.Toolkit.Motion.Descent>(m).Phase != Fdp.Toolkit.Motion.DescentPhase.Landed)
                            Assert.True(door.Z - s.At(m).Z >= 2.99f, $"a man left rope {rope} with the one below only {door.Z - s.At(m).Z:0.00} m down");
                    Assert.True(Embarkation.Disembark(s.Repo, man, heli, Fdp.Toolkit.Motion.ExitKind.RopeDown, rope));
                    ropes.Add(rope);
                    if (first < 0) first = t;
                }
                foreach (var m in s.Members)   // the rope: a slow 2 m/s, landed on the ground, off it 1 s later
                {
                    if (!s.Repo.HasComponent<Fdp.Toolkit.Motion.Descent>(m)) continue;
                    ref var d = ref s.Repo.GetComponentRW<Fdp.Toolkit.Motion.Descent>(m);
                    ref var tf = ref s.Repo.GetComponentRW<SimTransform>(m);
                    if (d.Phase != Fdp.Toolkit.Motion.DescentPhase.Landed)
                    {
                        tf.Position.Z -= 2f * 0.016f;
                        if (tf.Position.Z <= 0f) { tf.Position.Z = 0f; d.Phase = Fdp.Toolkit.Motion.DescentPhase.Landed; landedAt[m] = t; lastLanded = t; }
                    }
                    else if (t - landedAt[m] >= 1.0) s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(m);
                }
                if (s.Finished(out var r)) result = r;
            }

            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.Equal(8, ropes.Count);
            Assert.Equal(4, ropes.Count(r => r == 0));                                                  // both ropes, four each
            Assert.Equal(4, ropes.Count(r => r == 1));
            Assert.InRange(lastLanded - first, 0.0, 15.0);                                             // ★ eight down in ≤ 15 s
            Assert.Equal(0, s.Repo.GetComponentRO<PassengerBuffer>(heli).Count);
            var spots = s.Members.Select(m => new Vector2(s.At(m).X, s.At(m).Y)).ToList();
            for (int i = 0; i < 8; i++)
                for (int j = i + 1; j < 8; j++) Assert.True(Vector2.Distance(spots[i], spots[j]) > 1f, "two men on one spot");   // ★ a ring
            Assert.All(spots, p => Assert.InRange(p.Length(), 4f, 6f));                                // round the rope point
        }

        /// <summary>
        /// ⭐ CE-1118 H-1 ★ — the jumpmaster: a stick of eight from a helicopter flying its Drop leg at 400 m, 35 m/s — one man a second,
        /// alternating doors, each at his release point, each carrying his landing point into his Descent (D-18); the landing points lie
        /// along the leg one second of flight apart; once down they assemble round the stick's middle and the drill ends in Success.
        /// ✅ Red-proof: the jump not waiting for the release point ⇒ the first man out at the leg's start, 47 m short ⇒ red.
        /// </summary>
        [Fact]
        public void CE1118_SquadAirborneExit_TheStickJumpsAtItsReleasePoints_OneASecond_IntoItsLandingPoints_ThenAssembles()
        {
            var s = new Squad(members: 8);
            Descents(s);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 400f), NavigationPhase.Dropping, 11181, 0, 1, 2, 3, 4, 5, 6, 7);
            s.Repo.AddComponent(heli, new SimVelocity { Linear = new Vector3(35f, 0f, 0f) });
            s.Order("{}", BehaviorNames.SquadAirborneExit);
            var jumps = new List<(double T, byte Door, Vector3 Land, float HeliX)>();
            var outAt = new Dictionary<Entity, (double T, Vector3 Land)>();
            double t = 0;
            int seen = 0;
            Fbt.NodeStatus? result = null;
            for (int tick = 0; tick < 4000 && result == null; tick++)
            {
                s.Repo.GetComponentRW<SimTransform>(heli).Position.X += 35f * 0.016f;
                s.Tick(); t += 0.016;
                for (; seen < s.Orders.Count; seen++)
                {
                    var o = s.Orders[seen];
                    if (o.IntentId == BehaviorNames.Disembark)
                    {
                        if (!Embarkation.IsAboard(s.Repo, o.Entity, heli)) continue;
                        var exit = ExitOf(o);
                        Assert.Equal(Fdp.Toolkit.Motion.ExitKind.JumpOut, exit.Exit);
                        Assert.True(Embarkation.Disembark(s.Repo, o.Entity, heli, Fdp.Toolkit.Motion.ExitKind.JumpOut, exit.AnchorIndex, exit.Landing));
                        Assert.Equal<Vector3>(exit.Landing, s.Repo.GetComponentRO<Fdp.Toolkit.Motion.Descent>(o.Entity).Target);   // D-18
                        jumps.Add((t, exit.AnchorIndex, exit.Landing, s.At(heli).X));
                        outAt[o.Entity] = (t, exit.Landing);
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture) s.Teleport(o.Entity, ObjectiveOf(o));
                }
                foreach (var (m, (when, land)) in outAt.ToList())   // under the canopy for 5 s, then down at his point
                    if (s.Repo.HasComponent<Fdp.Toolkit.Motion.Descent>(m) && t - when >= 5.0)
                    {
                        s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(m);
                        s.Teleport(m, land);
                    }
                if (s.Finished(out var r)) result = r;
            }

            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.Equal(8, jumps.Count);
            for (int i = 1; i < 8; i++)
            {
                Assert.True(jumps[i].T - jumps[i - 1].T >= 0.98, $"jump {i} only {jumps[i].T - jumps[i - 1].T:0.00} s after the last");
                Assert.NotEqual(jumps[i].Door, jumps[i - 1].Door);                                     // alternating doors
                Assert.Equal(35f, jumps[i].Land.X - jumps[i - 1].Land.X, 0);                          // one second of flight apart
            }
            float throw_ = 35f * 4f / 3f;                                                              // a round canopy's door throw (B-5)
            Assert.All(jumps, j => Assert.InRange(j.HeliX - (j.Land.X - throw_), -0.01f, 1.2f));      // ★ each at his release point (the bus delivers an order a tick late: ≤ 2 ticks × 0.56 m)
            Assert.All(jumps, j => Assert.Equal(0f, j.Land.Y, 1));                                     // along the leg
            Assert.True(jumps[0].Land.X - throw_ >= 0f);                                               // the first release on the leg
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13157</c> (Airborne §10.10, AB-5 / AB-8) — <c>CanopyTeamFlight</c>: the stick play in ROUTE mode — four men leave one a second where their canopies reach the
        /// route's FIRST waypoint (no Drop leg needed), each is told to FLY THE ROUTE once he is out, and they assemble round its LAST waypoint (Success).
        /// 🔴 Red-proof: no FollowRoute for a man out (state 2 keeps Stay) ⇒ nobody flies the route ⇒ red.
        /// </summary>
        [Fact]
        public void CE13157_ATeamFlight_JumpsForTheFirstWaypoint_FliesTheRoute_ThenAssemblesAtItsLandingPoint()
        {
            var s = new Squad(members: 4);
            Descents(s);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 3000f), NavigationPhase.Following, 11571, 0, 1, 2, 3);
            s.Repo.AddComponent(heli, new SimVelocity { Linear = new Vector3(35f, 0f, 0f) });
            try { s.Repo.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>(); } catch (System.InvalidOperationException) { }
            var route = s.Repo.CreateEntity();
            s.Repo.AddComponent(route, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 11572 });
            var first = new Vector3(900f, 0f, 0f); var last = new Vector3(4500f, 0f, 0f);
            s.Repo.SetManagedComponent(route, new Hrot.Map.Common.Components.RoutePlan
            {
                Waypoints = new[] { new Hrot.Map.Common.Components.RouteWaypoint { Position = first }, new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(2400f, 300f, 0f) },
                                    new Hrot.Map.Common.Components.RouteWaypoint { Position = last } },
            });
            s.Order("{\"routeEntityId\":11572}", BehaviorNames.CanopyTeamFlight);
            var jumps = new List<double>();
            var outAt = new Dictionary<Entity, double>();
            var flies = new HashSet<Entity>();
            var lands = new List<Vector3>();
            float Lateral(Vector3 at) => at.Y - first.Y;
            double t = 0;
            int seen = 0;
            Fbt.NodeStatus? result = null;
            for (int tick = 0; tick < 6000 && result == null; tick++)
            {
                s.Repo.GetComponentRW<SimTransform>(heli).Position.X += 35f * 0.016f;
                s.Tick(); t += 0.016;
                for (; seen < s.Orders.Count; seen++)
                {
                    var o = s.Orders[seen];
                    if (o.IntentId == BehaviorNames.Disembark)
                    {
                        if (!Embarkation.IsAboard(s.Repo, o.Entity, heli)) continue;
                        var exit = ExitOf(o);
                        Assert.True(Embarkation.Disembark(s.Repo, o.Entity, heli, Fdp.Toolkit.Motion.ExitKind.JumpOut, exit.AnchorIndex, exit.Landing));
                        jumps.Add(t);
                        lands.Add(exit.Landing);
                        outAt[o.Entity] = t;
                    }
                    else if (o.IntentId == BehaviorNames.FollowRoute)
                    {
                        Assert.Contains("11572", o.JsonParams);
                        flies.Add(o.Entity);
                    }
                    else if (o.IntentId == BehaviorNames.CombatPosture) s.Teleport(o.Entity, ObjectiveOf(o));
                }
                foreach (var (m, when) in outAt.ToList())   // flies the route for 5 s, then down at its landing point
                    if (s.Repo.HasComponent<Fdp.Toolkit.Motion.Descent>(m) && t - when >= 5.0)
                    {
                        s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(m);
                        s.Teleport(m, last);
                    }
                if (s.Finished(out var r)) result = r;
            }

            Assert.Equal(Fbt.NodeStatus.Success, result);
            Assert.Equal(4, jumps.Count);
            for (int i = 1; i < 4; i++) Assert.True(jumps[i] - jumps[i - 1] >= 0.75, $"jump {i} only {jumps[i] - jumps[i - 1]:0.00} s after the last");
            for (int i = 0; i < 4; i++) Assert.Equal((i - 1.5f) * 30f, Lateral(lands[i]), 1);             // ★ each beside the first waypoint, 30 m from the next man
            Assert.Equal(4, flies.Count);                                                               // ★ every man told to fly the route
            Assert.All(s.Members, m => Assert.InRange(Vector2.Distance(new Vector2(s.At(m).X, s.At(m).Y), new Vector2(last.X, last.Y)), 0f, 12f));   // ★ assembled at the landing point
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13164</c> (Airborne §11.14, §11.8 B2) — <c>AirborneJump</c> orders nobody and WAITS: Running while a man is still aboard or coming down,
        /// Success once every living man under the unit is down. 🔴 Red-proof: counting a man still aboard as down ⇒ Success at once ⇒ red.
        /// </summary>
        [Fact]
        public void CE13164_AirborneJump_OrdersNobody_WaitsUntilEveryManIsDown()
        {
            var s = new Squad(members: 3);
            Descents(s);
            var plane = Carrier(s, new Vector3(0f, 0f, 400f), 0, 1);
            s.Repo.AddComponent(s.Members[2], new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.StaticLine, Phase = Fdp.Toolkit.Motion.DescentPhase.Canopy });
            s.Order("{}", BehaviorNames.AirborneJump);
            Assert.Null(RunUntilFinished(s, 10));
            Assert.Empty(s.Orders.Where(o => s.Members.Contains(o.Entity)));                          // ★ nobody is ordered: the manifest jumps them
            Embarkation.Disembark(s.Repo, s.Members[0], plane);
            Embarkation.Disembark(s.Repo, s.Members[1], plane);
            Assert.Null(RunUntilFinished(s, 5));                                                     // ★ one still under his canopy
            s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(s.Members[2]);
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
        }

        private static Entity DroppedVehicle(Squad s, Vector3 at, int networkId, bool comingDown)
        {
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.CargoRig>()) s.Repo.RegisterComponent<Fdp.Toolkit.Motion.CargoRig>();
            var v = s.Repo.CreateEntity();
            s.Repo.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(v, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
            s.Repo.AddComponent(v, new Fdp.Toolkit.Motion.CargoRig { DeRigSeconds = 30f });
            if (comingDown) s.Repo.AddComponent(v, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.CargoDrop, Phase = Fdp.Toolkit.Motion.DescentPhase.Canopy });
            return v;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13164</c> (Airborne §11.14, §11.8 B6) — <c>AssembleAfterDrop</c> with <c>vehicles</c>: man i rallies round vehicle i mod n, within the de-rig's reach,
        /// once that vehicle is down (a man of a vehicle still coming down waits); everyone at his spot is NOT done while a vehicle is still rigged — done when both are free.
        /// 🔴 Red-proofs: ① the rig not waited for ⇒ Success with both still lashed ⇒ red; ② every man to the first vehicle ⇒ nobody beside the second ⇒ red.
        /// </summary>
        [Fact]
        public void CE13164_AssembleAfterDrop_RalliesRoundEachVehicle_AndWaitsForTheDeRig()
        {
            var s = new Squad(members: 4);
            Descents(s);
            var v1 = DroppedVehicle(s, new Vector3(100f, 0f, 0f), 13164, comingDown: false);
            var v2 = DroppedVehicle(s, new Vector3(160f, 0f, 0f), 13165, comingDown: true);
            s.Order("{\"vehicles\":[13164,13165],\"timeoutSeconds\":600}", BehaviorNames.AssembleAfterDrop);
            Ticks(s, 4);
            var last = s.Orders.Where(o => o.IntentId == BehaviorNames.CombatPosture).GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            foreach (int i in new[] { 0, 2 })
                Assert.InRange(Vector2.Distance(Flat2(ObjectiveOf(last[s.Members[i]])), new Vector2(100f, 0f)), 0f, Fdp.Toolkit.Motion.CargoRigSystem.ReachM);   // ★ round vehicle 1
            Assert.False(last.ContainsKey(s.Members[1]) || last.ContainsKey(s.Members[3]));                                                                     // ★ vehicle 2 still coming down
            s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(v2);
            Ticks(s, 3);
            last = s.Orders.Where(o => o.IntentId == BehaviorNames.CombatPosture).GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            foreach (int i in new[] { 1, 3 })
                Assert.InRange(Vector2.Distance(Flat2(ObjectiveOf(last[s.Members[i]])), new Vector2(160f, 0f)), 0f, Fdp.Toolkit.Motion.CargoRigSystem.ReachM);   // ★ round vehicle 2
            foreach (var m in s.Members) s.Teleport(m, ObjectiveOf(last[m]));
            Assert.Null(RunUntilFinished(s, 10));                                                                                                                // ★ both still rigged
            s.Repo.GetComponentRW<Fdp.Toolkit.Motion.CargoRig>(v1).DeRigged01 = 1f;
            s.Repo.GetComponentRW<Fdp.Toolkit.Motion.CargoRig>(v2).DeRigged01 = 1f;
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 10));
        }

        /// <summary>
        /// ⭐ <c>CE-13164</c> / <c>CE-13165</c> — the scenario load's reference walk REACHES the named vehicles (a remap of their ids changes them). 📌 Live on
        /// ab-c130-heavy-drop-raid: a <c>[JsonIgnore]</c> on <c>vehicles</c> hid them from the walk (it skips ignored members), the GUIDs stayed unresolved, the squad found no
        /// vehicle — it rallied at its own centre and the boarding failed at once. 🔴 Red-proof: the <c>[JsonIgnore]</c> back ⇒ the ids unchanged ⇒ red.
        /// </summary>
        [Fact]
        public void CE13165_TheNamedVehicles_AreReachedByTheScenarioLoadsReferenceWalk()
        {
            var map = new Dictionary<int, int> { [13171] = 5001, [13172] = 5002 };
            foreach (var dto in new[] { typeof(Hrot.Map.Definitions.Behavior.AssembleAfterDropParamsJsonDto), typeof(Hrot.Map.Definitions.Behavior.SquadEmbarkParamsJsonDto) })
            {
                var json = Fdp.Toolkit.Replication.EntityRefRemap.CompileJson(dto)("{\"vehicles\":[13171,13172]}", map)!;
                Assert.Contains("5001", json);
                Assert.Contains("5002", json);
            }
        }

        private static Vector2 Flat2(Vector3 v) => new(v.X, v.Y);

        private static Entity CrewedVehicle(Squad s, Vector3 at, int networkId)
        {
            var v = ConvoyVehicle(s, at, networkId, 0);
            var seats = new CarrierSeats { SeatCount = 5 };
            seats.Roles[0] = SeatRole.Driver; seats.Roles[1] = SeatRole.Gunner;
            for (int i = 2; i < 5; i++) seats.Roles[i] = SeatRole.Passenger;
            s.Repo.AddComponent(v, seats);
            return v;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13165</c> (Airborne §11.14, §11.8 A3) — <c>SquadEmbark</c> with <c>vehicles</c>: the squad splits in roster order, one group per vehicle (leader and the
        /// first team → the first, the rest → the second); in each group the first man who is not the leader DRIVES and the next mans the GUN; done when every man is aboard
        /// his own. 🔴 Red-proofs: ① every man to the first vehicle ⇒ red; ② no seat role ⇒ nobody drives ⇒ red.
        /// </summary>
        [Fact]
        public void CE13165_SquadEmbark_SeveralVehicles_SplitsByFireTeam_ADriverAndAGunnerInEach()
        {
            var s = new Squad(members: 5);
            s.Repo.GetComponentRW<UnitRoster>(s.Commander).TacticalDesignations[0] = (ushort)TacticalDesignation.SquadLeader;
            var h1 = CrewedVehicle(s, new Vector3(20f, 0f, 0f), 13171);
            var h2 = CrewedVehicle(s, new Vector3(30f, 0f, 0f), 13172);
            s.Order("{\"vehicles\":[13171,13172],\"timeoutSeconds\":180}", BehaviorNames.SquadEmbark);
            Ticks(s, 4);
            var last = s.Orders.Where(o => o.IntentId == BehaviorNames.Embark).GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            Assert.Equal(5, last.Count);
            for (int i = 0; i < 3; i++) Assert.Contains("13171", last[s.Members[i]].JsonParams);   // ★ leader + the first team → HMMWV 1
            for (int i = 3; i < 5; i++) Assert.Contains("13172", last[s.Members[i]].JsonParams);   // ★ the rest → HMMWV 2
            Assert.DoesNotContain("role", last[s.Members[0]].JsonParams);                          // ★ the leader never drives
            Assert.Contains("\"role\":\"Driver\"", last[s.Members[1]].JsonParams);                  // ★ a driver …
            Assert.Contains("\"role\":\"Gunner\"", last[s.Members[2]].JsonParams);                  //   … and a gunner in each
            Assert.Contains("\"role\":\"Driver\"", last[s.Members[3]].JsonParams);
            Assert.Contains("\"role\":\"Gunner\"", last[s.Members[4]].JsonParams);
            for (int i = 0; i < 3; i++) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[i], h1));
            Assert.Null(RunUntilFinished(s, 5));                                                     // ★ two still out
            for (int i = 3; i < 5; i++) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[i], h2));
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18062</c> — ONE empty vehicle of five seats (a driver's, a gunner's, three passengers') takes a squad of five: the first man who is not the leader is
        /// asked to drive, the next to man the gun, and all five find a seat. One that has a crew of its own takes passengers only.
        /// 🔴 Red-proofs: ① every man asked a passenger seat ⇒ two find none ⇒ red; ② the crew seats handed out without looking who sits there ⇒ the crewed vehicle's
        /// boarders are asked to drive ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE18062_SquadEmbark_OneVehicle_ItsFreeCrewSeatsAreTaken_ACrewedOnesAreNot(bool crewed)
        {
            var s = new Squad(members: 5);
            s.Repo.GetComponentRW<UnitRoster>(s.Commander).TacticalDesignations[0] = (ushort)TacticalDesignation.SquadLeader;
            var v = CrewedVehicle(s, new Vector3(20f, 0f, 0f), 18062);
            if (crewed)
            {
                var gunner = s.Repo.CreateEntity();
                s.Repo.AddComponent(gunner, new SimTransform { Position = new Vector3(20f, 0f, 0f), Rotation = Quaternion.Identity });
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, gunner, v, SeatRole.Gunner));
            }
            s.Order("{\"vehicle\":18062,\"timeoutSeconds\":180}", BehaviorNames.SquadEmbark);
            Ticks(s, 4);
            var last = s.Orders.Where(o => o.IntentId == BehaviorNames.Embark).GroupBy(o => o.Entity).ToDictionary(g => g.Key, g => g.Last());
            Assert.Equal(5, last.Count);
            string RoleOf(int i) => last[s.Members[i]].JsonParams is var json && json.Contains("\"role\":\"Driver\"") ? "Driver" : json.Contains("\"role\":\"Gunner\"") ? "Gunner" : "Passenger";
            if (crewed) { for (int i = 0; i < 5; i++) Assert.Equal("Passenger", RoleOf(i)); return; }
            Assert.Equal(new[] { "Passenger", "Driver", "Gunner", "Passenger", "Passenger" }, Enumerable.Range(0, 5).Select(RoleOf));
            // ★ all five sit, each in the seat he was asked for — the passengers first, as nearer men may be
            foreach (int i in new[] { 0, 3, 4, 2, 1 }) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, s.Members[i], v, Enum.Parse<SeatRole>(RoleOf(i))));
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 5));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13165</c> (Airborne §11.14) — a squad play given to a unit over UNITS (a platoon HQ carrying the plan, §11.8 R-1) is PASSED DOWN: the same play, by
        /// name, with the same params, to every squad (the one relay, CE-8307). 🔴 Red-proof: <c>TickOrPassDown</c> → <c>Tick</c> ⇒ the HQ boards its squads as men ⇒ red.
        /// </summary>
        [Fact]
        public void CE13165_ASquadPlayOnAPlatoonHq_IsPassedDownToEverySquad_SameParams()
        {
            var p = new Platoon(squads: 2);
            foreach (var m in p.S.Members) p.S.Repo.AddComponent(m, new UnitEntity());
            ConvoyVehicle(p.S, new Vector3(20f, 0f, 0f), 13173, 4);
            const string json = "{\"vehicle\":13173,\"timeoutSeconds\":180}";
            p.S.Order(json, BehaviorNames.SquadEmbark);
            p.Ticks(6);
            var held = SubordinateOrders.Of(p.S.Repo, p.S.Commander);
            Assert.NotNull(held);
            Assert.Equal(2, held!.Orders.Count);
            foreach (var e in held.Orders)
            {
                Assert.Contains(e.Member, p.S.Members);
                Assert.Equal(BehaviorNames.SquadEmbark, e.Behavior);                                 // ★ the play itself, by name
                Assert.Equal(json, e.Json);                                                          // ★ the same params
            }
        }

        /// <summary>
        /// ⭐ <c>CE-13157</c> (aero) — the order as a SCENARIO gives it: the squad has its SOP, and its men are seated and its route arrives after the order's first tick. It waits for them, the SOP's "all aboard ⇒ ride" does not hold it back, and the first man leaves.
        /// 🔴 Red-proofs: no wait ⇒ the task fails at once · Riding ignoring the task ⇒ SquadRide for the whole flight (measured: <c>ab-haho-team</c>).
        /// </summary>
        [Fact]
        public void CE13157_ATeamFlight_GivenWithItsScenario_IsNotHeldBackByTheRide()
        {
            var s = new Squad(members: 4);
            Descents(s);
            s.Order("{\"routeEntityId\":11582}", BehaviorNames.CanopyTeamFlight);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(BehaviorNames.CanopyTeamFlight, s.TaskName);
            var heli = AirCarrier(s, new Vector3(0f, 0f, 3000f), NavigationPhase.Following, 11581, 0, 1, 2, 3);
            s.Repo.AddComponent(heli, new SimVelocity { Linear = new Vector3(35f, 0f, 0f) });
            try { s.Repo.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>(); } catch (System.InvalidOperationException) { }
            var route = s.Repo.CreateEntity();
            s.Repo.AddComponent(route, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 11582 });
            s.Repo.SetManagedComponent(route, new Hrot.Map.Common.Components.RoutePlan
            {
                Waypoints = new[] { new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(200f, 0f, 0f) }, new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(2000f, 0f, 0f) } },
            });
            bool left = false;
            for (int i = 0; i < 700 && !left; i++)
            {
                s.Repo.GetComponentRW<SimTransform>(heli).Position.X += 35f * 0.016f;
                s.Tick();
                Assert.NotEqual(BehaviorNames.SquadRide, s.TaskName);
                left = s.Orders.Any(o => o.IntentId == BehaviorNames.Disembark);
            }
            Assert.True(left);
        }

        /// <summary>⭐ CE-1118 H-1 (D-22) — AssembleAfterDrop: a man still coming down gets nothing; every man down takes his spot round the
        /// rally point; Success when all hold them.</summary>
        [Fact]
        public void CE1118_AssembleAfterDrop_TheMenDownTakeTheirSpots_AManStillComingDownWaits()
        {
            var s = new Squad(members: 3);
            Descents(s);
            s.Repo.AddComponent(s.Members[2], new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.StaticLine, Phase = Fdp.Toolkit.Motion.DescentPhase.Canopy });
            s.Order("{\"point\":[100,0,0]}", BehaviorNames.AssembleAfterDrop);
            Ticks(s, 4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.DoesNotContain(s.Orders, o => o.Entity == s.Members[2]);
            foreach (var o in s.Orders.Where(o => o.IntentId == BehaviorNames.CombatPosture).ToList()) s.Teleport(o.Entity, ObjectiveOf(o));
            Assert.Null(RunUntilFinished(s, 5));                                                     // one still under his canopy
            s.Repo.RemoveComponent<Fdp.Toolkit.Motion.Descent>(s.Members[2]);
            Ticks(s, 2);
            var his = s.Orders.Last(o => o.Entity == s.Members[2]);
            Assert.Equal(BehaviorNames.CombatPosture, his.IntentId);
            s.Teleport(s.Members[2], ObjectiveOf(his));
            Assert.Equal(Fbt.NodeStatus.Success, RunUntilFinished(s, 10));
        }

        /// <summary>⭐ CE-1118 H-1 — the squad's SOP: a helicopter holding at a Rope stop puts the squad down its ropes; one flying a Drop leg
        /// starts the jumpmaster. ✅ Red-proof: either row missing ⇒ the squad rides on (SquadRide) ⇒ red.</summary>
        [Fact]
        public void CE1118_BasicSquadSop_ARopeHoldFastRopes_ADropLegJumps()
        {
            foreach (var (phase, drill) in new[] { (NavigationPhase.Roping, BehaviorNames.SquadFastRope), (NavigationPhase.Dropping, BehaviorNames.SquadAirborneExit) })
            {
                var s = new Squad(members: 3);
                Descents(s);
                s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30}");
                s.StartSop("BasicSquadSop");
                Ticks(s, 20);
                var heli = AirCarrier(s, new Vector3(0f, 0f, 80f), NavigationPhase.Following, 11182, 0, 1, 2);
                Ticks(s, 20);
                Assert.Equal(BehaviorNames.SquadRide, s.TaskName);                                     // flying: it rides
                SetPhase(s, heli, phase);
                Ticks(s, 20);
                Assert.Equal(drill, s.TaskName);
                Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
            }
        }

        // ── CE-2158 F-c — bounding overwatch: suppress on contact, cover-point bounds ───────────────────────────────────────────────

        private static Entity BoQuery(Squad s) => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, BoundingOverwatchPlay.CoverSite);

        /// <summary>⭐ <c>CE-2158</c> F-c (§7.6) — before contact the covering element WATCHES (holds); once the squad's pool holds a contact it
        /// SUPPRESSES it. 🔴 Red before: the coverers only ever held, contact or not.</summary>
        [Fact]
        public void CE2158_BoundingOverwatch_TheWatchersSuppressOnContact()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":60}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(BehaviorNames.CombatPosture, LastIntent(s, s.Members[2]));     // watching
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(0, 90, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(0, 90, 0), reporters: 1);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the pool edge (Sensing, Simulation) reaches RecentSenses (Input) a frame later
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[2]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[3]));
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, s.Members[0]));         // the bound goes on
        }

        /// <summary>⭐ <c>CE-2158</c> F-c — while Alpha bounds, the commander asks for cover for BRAVO's next bound (before contact aimed at the
        /// objective, where the enemy is expected); when Alpha is set (DefiladeReached), Bravo bounds to the cover points ahead.
        /// 🔴 Red before: the bound point was the formation shifted 30 m, cover or not.</summary>
        [Fact]
        public void CE2158_BoundingOverwatch_TheNextBoundGoesToCoverAhead()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":60}");
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            var query = BoQuery(s);
            Assert.False(query.IsNull);
            var sensor = s.Repo.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(query);
            Assert.Equal(s.Members[2], sensor.ContextSlot0);                             // around Bravo's lead
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.EqsSensor.Point1Bit, sensor.ContextPointMask & Fdp.Toolkit.Spatial.Eqs.EqsSensor.Point1Bit);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(0, 100, 0), sensor.ContextPoint1);                   // hidden from where the enemy is expected
            var b0 = new Vector3(9, 26, 0); var b1 = new Vector3(13, 25, 0);
            AnswerAll(s, query, new Vector3(8, -10, 0), b0, b1);
            s.Tick();

            var first = s.LastObjectives();
            foreach (var m in s.Members.Take(2)) s.Teleport(m, first[m]);                // Alpha is set
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            var t = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, t.History[^1].Event);
            Assert.Equal(b0, t.Orders[2].Point);
            Assert.Equal(b1, t.Orders[3].Point);
            Assert.True(t.Orders[2].Cover && t.Orders[3].Cover);

            // ⭐ a man sent to COVER is set in it (1.5 m), not 3 m short of it — measured live: the swap came 2.6–3.9 m short
            s.Teleport(s.Members[2], b0 - new Vector3(0f, 2.5f, 0f));
            s.Teleport(s.Members[3], b1);
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            s.Teleport(s.Members[2], b0);
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
        }

        private static void Nav(Squad s, Entity m, Fdp.Toolkit.Navigation.NavigationResult result)
        {
            if (!s.Repo.IsComponentTypeRegistered<NavigationStatus>()) s.Repo.RegisterComponent<NavigationStatus>();
            if (s.Repo.HasComponent<NavigationStatus>(m)) s.Repo.GetComponentRW<NavigationStatus>(m).Result = result;
            else s.Repo.AddComponent(m, new NavigationStatus { Result = result });
        }

        /// <summary>⭐⭐ <c>CE-2461</c> (Urban Fight Suite U2) — a bound whose movers all STOPPED short (blocked, the point unreachable) is over
        /// once they stopped (<see cref="SquadGates.MoverSettleSeconds"/> after the order), not at its timeout; a mover still under way keeps it
        /// open. 📐 Live before: <c>uf-corner-fight</c>, a bound waited its whole 40 s for a man whose move had ended 6 m short.
        /// ✅ Red-proof: <c>MoversStopped</c> ignored ⇒ the bound waits out its 60 s ⇒ red.</summary>
        [Fact]
        public void CE2461_BoundingOverwatch_MoversThatStoppedShort_EndTheBound_BeforeItsTimeout()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":20,\"BoundTimeoutSeconds\":60}");
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
            Nav(s, s.Members[0], Fdp.Toolkit.Navigation.NavigationResult.FailedUnreachable);
            Nav(s, s.Members[1], Fdp.Toolkit.Navigation.NavigationResult.InProgress);
            for (int i = 0; i < 250; i++) s.Tick();   // ~4 s of ticks (⛔ not Pause: a gap re-issues every order, which restarts the settle)
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);   // one mover still under way: the bound goes on
            Nav(s, s.Members[1], Fdp.Toolkit.Navigation.NavigationResult.Arrived);
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);   // both stopped short: the other element bounds now
        }

        /// <summary>⭐⭐ <c>CE-2537</c> (user `2026-12-12`: "promenading in the middle of the street … I would expect them to seek cover … and shoot
        /// from those") — IN CONTACT, a mover whose move ended (arrived) while his element's bound goes on is told to HOLD there — a CombatPosture
        /// post at his point — once; the mover still under way keeps his move. Out of contact nothing changes (he just waits). 📐 uf-car-shootout:
        /// a man arrived at 65.4 s and had no task for 25 s with five enemies in memory. 🔴 Red-proof: no HoldTheArrived ⇒ no CombatPosture.</summary>
        [Fact]
        public void CE2537_InContact_AMoverWhoArrived_HoldsThere_WhileHisElementStillMoves()
        {
            foreach (bool contact in new[] { true, false })
            {
                var s = new Squad(members: 4);
                if (contact)
                {
                    var enemy = s.Repo.CreateEntity();
                    s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(0f, 250f, 0f), Rotation = Quaternion.Identity });
                    s.Pool(enemy, new Vector3(0f, 250f, 0f), reporters: 0);
                }
                s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":20,\"BoundTimeoutSeconds\":60}");
                for (int i = 0; i < 4; i++) s.Tick();
                Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);
                Nav(s, s.Members[0], Fdp.Toolkit.Navigation.NavigationResult.Arrived);
                Nav(s, s.Members[1], Fdp.Toolkit.Navigation.NavigationResult.InProgress);
                s.Orders.Clear();
                for (int i = 0; i < 250; i++) s.Tick();   // past MoverSettleSeconds
                Assert.Equal(BoundingOverwatchManeuver.PhaseElement0Moving, s.Phase);   // the bound goes on (member 1 still moving)
                var last = s.LastOrders();
                if (contact)
                {
                    Assert.Equal(BehaviorNames.CombatPosture, last[s.Members[0]].Intent);   // he holds where he arrived
                    Assert.False(last.ContainsKey(s.Members[1]), "the mover still under way keeps his move");
                    int n = 0; foreach (var o in s.Orders) if (o.Entity.Equals(s.Members[0])) n++;
                    Assert.Equal(1, n);   // once
                }
                else Assert.False(last.ContainsKey(s.Members[0]), "out of contact he just waits");
            }
        }

        /// <summary>⭐ <c>CE-2461</c> — BREAK CONTACT's bound ends the same way: its movers all stopped short ⇒ the other element goes, not at the
        /// bound's timeout. 📐 Live before: <c>uf-corner-fight</c> (deterministic), Blue's element stood 60 s with no task after its bound.
        /// ✅ Red-proof: the stopped test removed from <c>BreakContactPlay.PhaseComplete</c> ⇒ red.</summary>
        [Fact]
        public void CE2461_BreakContact_MoversThatStoppedShort_EndTheBound_BeforeItsTimeout()
        {
            var s = new Squad(members: 2);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            s.Answer(s.RetreatQuery(), new Vector3(-40f, -30f, 0f));
            s.Tick(); s.Tick();
            s.Answer(s.BreakCoverQuery(), null);
            s.Orders.Clear();
            s.Tick(); s.Tick();
            Assert.Equal(BehaviorNames.AdvanceTo, s.LastOrders()[s.Members[0]].Intent);   // element 0 bounds
            Nav(s, s.Members[0], Fdp.Toolkit.Navigation.NavigationResult.FailedBlocked);
            s.Orders.Clear();
            for (int i = 0; i < 250; i++) s.Tick();   // ~4 s, far short of the 60 s timeout
            s.Answer(s.BreakCoverQuery(), null);
            s.Tick(); s.Tick();
            Assert.Equal(BehaviorNames.AdvanceTo, s.LastOrders()[s.Members[1]].Intent);   // he stopped short: element 1 goes now
        }

        /// <summary>⭐⭐ <c>CE-2465</c> (Urban Fight Suite U2-4) — BREAK CONTACT ENDS WHEN THE CONTACT IS BROKEN: each element has bounded once and
        /// the squad is in a lull (no fire at it, no new contact for <see cref="SquadSopConditions.LullSeconds"/>) ⇒ Success, though nobody reached
        /// the point; while it is still under fire it goes on. 📐 Live before: <c>uf-corner-fight</c>, a mover whose cover picks never moved him kept
        /// the play running 280 s, the squad standing upright and still. ✅ Red-proof: the lull end removed ⇒ never finishes ⇒ red.
        /// ⭐⭐ <c>CE-2472</c> — and NOT while a man still sees an enemy (his own perception: he is in that enemy's sight). 📐 U2: a man whose pick did not
        /// move him sat 30 m in front of the corner and the drill called the contact broken. 🔴 Red-proof: the sight clause dropped ⇒ done ⇒ red.</summary>
        [Fact]
        public unsafe void CE2465_BreakContact_EndsInALull_WithAnElementShortOfThePoint_AndNotUnderFire()
        {
            foreach (var (underFire, inSight) in new[] { (false, false), (true, false), (false, true) })
            {
                var s = new Squad(members: 2);
                var enemies = s.PoolMany(6, new Vector3(0f, 60f, 0f));
                s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
                for (int i = 0; i < 12; i++) s.Tick();
                Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
                s.Answer(s.RetreatQuery(), new Vector3(-40f, -30f, 0f));
                bool done = false; Fbt.NodeStatus result = default;
                for (int k = 0; k < 120 && !done; k++)   // ~120 s: every bound's movers stop where they stand (nobody gets nearer); ⭐ CE-2466 R2 — then the rally (≤ 30 s move + 30 s hold)
                {
                    var q = s.BreakCoverQuery();
                    if (!q.IsNull) s.Answer(q, null);
                    foreach (var m in s.Members) Nav(s, m, Fdp.Toolkit.Navigation.NavigationResult.Arrived);
                    if (underFire) s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadUnderFire);
                    for (int i = 0; i < 60 && !done; i++)
                    {
                        if (inSight) Sees(s, s.Members[0], enemies[0]);   // the eye re-stamps him every tick
                        s.Tick(); done = s.Finished(out result);
                    }
                }
                if (underFire) Assert.False(done, "under fire the break contact goes on");
                else if (inSight) Assert.False(done, "a man still in an enemy's sight: the contact is not broken");
                else { Assert.True(done, "in a lull the contact is broken: done"); Assert.Equal(Fbt.NodeStatus.Success, result); }
            }
        }

        /// <summary>⭐⭐ <c>CE-2496</c> (R-2145; 📐 of-squad-outmatched — the ditch war) — a break contact NEVER ends in an enemy's sight: ① the terrain finds no
        /// hidden point (open ground) ⇒ the play does not fail into a hold; the movers bound AWAY from the enemy (the way the squad came); ② at the point with a
        /// man still in an enemy's sight the drill goes on (the point moves further away); out of sight it ends. 🔴 Red-proof: drop the extension ⇒ ② done
        /// in sight; drop the no-answer fallback ⇒ ① falls back to a hold.</summary>
        [Fact]
        public unsafe void CE2496_BreakContact_NeverEndsInAnEnemysSight_AndWithNoHiddenPointGoesTheWayItCame()
        {
            var s = new Squad(members: 2);
            var enemies = s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            s.Answer(s.RetreatQuery(), null);   // ① nothing hidden behind the squad
            for (int i = 0; i < 6; i++) { var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null); s.Tick(); }
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);   // not a hold
            var o = s.LastOrders();
            Assert.Contains(s.Members, m => o.TryGetValue(m, out var x) && x.Intent == BehaviorNames.AdvanceTo && x.Objective.Y < -5f);   // away from y 60

            // ② the squad reaches the point (60 m straight back — no hidden ground anywhere: each new ask answers nothing, so each point is the
            //   way it came, a search radius further) with a man still in an enemy's sight: the play goes on (not the CE-2466 rally hold).
            //   ⚠ the members' own orders are the 15 m cover-to-cover bounds (CE-2460), not the point — so the men are put AT the point.
            void Step(bool seen, int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    if (seen) Sees(s, s.Members[0], enemies[0]);
                    var r = s.RetreatQuery(); if (!r.IsNull) s.Answer(r, null);
                    var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null);
                    s.Tick();
                    if (s.Kind != BreakContactManeuver.ManeuverKind) return;
                }
            }
            for (int k = 1; k <= 2; k++)
            {
                foreach (var m in s.Members) s.Teleport(m, new Vector3(0f, -60f * k, 0f));
                Step(seen: true, ticks: 8);
                Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);   // a man in sight at the point: not done
            }
            // ③ at the next point out of sight: done (the reaction goes on to its rally)
            foreach (var m in s.Members) s.Teleport(m, new Vector3(0f, -180f, 0f));
            s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(s.Members[0]).Count = 0;   // he lost sight of him (no perception clock runs here)
            // ③a nobody sees an enemy — but a man is SHOT AT (near misses): someone sees him ⇒ not done (📐 OF5: a man withdrawing with his back to the MG)
            var shot = s.Members[1];
            if (!s.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.RecentSenses>(shot)) s.Repo.AddComponent(shot, new Fdp.Toolkit.Behavior.Components.RecentSenses());
            for (int i = 0; i < 20; i++)
            {
                s.Repo.GetComponentRW<Fdp.Toolkit.Behavior.Components.RecentSenses>(shot).Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, s.Repo.GetSingleton<GlobalTime>().TotalTime);
                Step(seen: false, ticks: 1);
            }
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            // ③b the shots pushed the point on (-240); the firing stops — past UnderFireSeconds (the men are short of the point meanwhile, so the play
            //   only waits) — and at the point nobody is seen or shot at: done, before the cap (3 of 4)
            Step(seen: false, ticks: 300);
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            foreach (var m in s.Members) s.Teleport(m, new Vector3(0f, -240f, 0f));
            // ④ nobody seen or shot at — but the point is still the way it came (no hidden ground): the play asks again (📐 OF5: a lull in the open is
            //   no broken contact) and the terrain now finds a hidden point; the squad reaches it ⇒ done
            var hiddenAt = new Vector3(0f, -255f, 0f);
            for (int i = 0; i < 20 && s.RetreatQuery().IsNull; i++) { var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null); s.Tick(); }
            Assert.False(s.RetreatQuery().IsNull, "at the way-it-came point the play asks the terrain again");
            s.Answer(s.RetreatQuery(), hiddenAt);
            for (int i = 0; i < 6; i++) { var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null); s.Tick(); }
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            foreach (var m in s.Members) s.Teleport(m, hiddenAt);
            for (int i = 0; i < 40 && s.Kind == BreakContactManeuver.ManeuverKind; i++) { var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null); s.Tick(); }
            Assert.NotEqual(BreakContactManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐ <c>CE-2496</c> (📐 of-squad-outmatched) — the retreat query's top point is only the LEAST exposed one (CE-2164) and a known threat still sees
        /// it (ThreatExposureTest's exposed bit): no hidden ground ⇒ the way it came, not a rally in sight 7 m back. Control: the same point unseen is taken.
        /// 🔴 Red-proof: the exposed check removed ⇒ the squad goes to the seen point.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE2496_BreakContact_ARetreatPointAThreatSees_IsNoHiddenPoint(bool seen)
        {
            var s = new Squad(members: 2);
            s.PoolMany(6, new Vector3(0f, 60f, 0f));
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 12; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            const short exposed = BreakContactPlay.ExposedBit;
            s.Answer(s.RetreatQuery(), new Vector3(0f, -8f, 0f), seen ? exposed : (short)0, exposed);
            for (int i = 0; i < 8; i++) { var q = s.BreakCoverQuery(); if (!q.IsNull) s.Answer(q, null); s.Tick(); }
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);
            var o = s.LastOrders();
            float y = 0f;
            foreach (var m in s.Members) if (o.TryGetValue(m, out var x) && x.Intent == BehaviorNames.AdvanceTo) y = MathF.Min(y, x.Objective.Y);
            if (seen) Assert.True(y < -12f, $"a seen point is no hidden point: the bound goes on back the way it came (got {y})");
            else Assert.True(y > -12f && y < 0f, $"an unseen point is the answer (got {y})");
        }

        /// <summary>⭐⭐ <c>CE-2495</c> (R-2146; 📐 of-squad-outmatched — 6 men assaulted on ONE man seen and kept on into twelve and two machine guns) —
        /// the choice is scored on what was known; when the known enemy grows to twice that, it is scored again: an assault on one becomes a break
        /// contact from twelve. 🔴 Red-proof: drop the growth trigger ⇒ the squad keeps assaulting.</summary>
        [Fact]
        public void CE2495_ReactToContact_TheEnemyGrows_TheChoiceIsMadeAgain()
        {
            var s = new Squad(members: 4);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 13; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);   // 4 v 1: assault

            s.PoolMany(12, new Vector3(0f, 60f, 0f));                         // the force behind him shows
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(BreakContactManeuver.ManeuverKind, s.Kind);          // 4 v 12: break contact
        }

        /// <summary>⭐ <c>CE-2495</c> — the enemy grows but the squad is still past 1.5 : 1 (<see cref="AfterContact.PressShare"/>): the assault goes on.
        /// 📐 OF1 (6 v 1 seen, then the 3-man fire team): re-deciding there broke off a fight the squad was winning. 🔴 Red-proof: drop the line ⇒ re-decided.</summary>
        [Fact]
        public void CE2495_ReactToContact_TheEnemyGrowsButStaysWeaker_TheAssaultGoesOn()
        {
            var s = new Squad(members: 6);
            var enemy = Enemy(s, new Vector3(0f, 60f, 0f));
            s.Pool(enemy, new Vector3(0f, 60f, 0f), reporters: 0b0011);
            s.Order("{\"DecideAfterSeconds\":0.1}", BehaviorNames.ReactToContact);
            for (int i = 0; i < 13; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);   // 6 v 1: assault
            s.PoolMany(3, new Vector3(0f, 60f, 0f));                          // the fire team shows: 6 v 3
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(SuppressAndManeuverManeuver.ManeuverKind, s.Kind);   // still the assault
        }

        /// <summary>⭐ <c>CE-2472</c> — <paramref name="man"/> SEES <paramref name="enemy"/> now (as perception stamps it: the Visual bit, this tick).</summary>
        private static unsafe void Sees(Squad s, Entity man, Entity enemy)
        {
            if (!s.Repo.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(man))
                s.Repo.AddComponent(man, new Fdp.Toolkit.Perception.Components.TargetMemory());
            ref var mem = ref s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(man);
            mem.EntityIds[0] = (long)enemy.PackedValue;
            mem.Freshness[0] = 10f;
            mem.LastSeenTick[0] = Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo);
            mem.Modalities[0] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual;
            if (mem.Count < 1) mem.Count = 1;
        }

        /// <summary>⭐ <c>CE-2461</c> — a cover point on another storey or a ledge (more than <see cref="SquadCover.MaxClimbMetres"/> above the mover)
        /// is never a bound's pick. 📐 Live before: <c>uf-corner-fight</c>, picks at Z = 3 beside a house left the movers standing under them.
        /// ✅ Red-proof: the height test removed ⇒ the raised point is picked ⇒ red.</summary>
        [Fact]
        public void CE2461_BoundingOverwatch_ACoverPointUpOnABuilding_IsNoPick()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundMetres\":30,\"ArrivalRadius\":15,\"BoundTimeoutSeconds\":60}");
            s.Tick(); s.Tick(); s.Tick();
            var query = BoQuery(s);
            Assert.False(query.IsNull);
            var raised = new Vector3(9, 26, 3); var ground = new Vector3(13, 25, 0);
            AnswerAll(s, query, raised, ground);
            s.Tick();
            foreach (var m in s.Members.Take(2)) s.Teleport(m, s.LastObjectives()[m]);   // Alpha is set
            s.Tick(); s.Tick();
            Assert.Equal(BoundingOverwatchManeuver.PhaseElement1Moving, s.Phase);
            var t = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.NotEqual(raised, t.Orders[2].Point);
            Assert.NotEqual(raised, t.Orders[3].Point);
            Assert.True((t.Orders[2].Cover && t.Orders[2].Point == ground) || (t.Orders[3].Cover && t.Orders[3].Point == ground), "the ground point is still picked");
        }

        // ── CE-2158 F-b — fire and movement (Squad Tactics §7.6.1) ──────────────────────────────────────────────────────────────

        private const string FmOrder = "{\"Objective\":[6,80,0],\"RushMetres\":15}";
        private static readonly Vector3 AheadA = new(1f, 12f, 0f), AheadB = new(5f, 11f, 0f);

        /// <summary>A squad of 4 in a row at y 0, everyone armed, one enemy pooled ~80 m north. Half 0 = members 0 and 1, half 1 = 2 and 3.</summary>
        private static Squad FmSquad()
        {
            var s = new Squad(members: 4);
            foreach (var m in s.Members)
                s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 100, MaxAmmo = 100, MagazineSize = 30, MagazineRounds = 30 });
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(6, 80, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(6, 80, 0), reporters: 1);
            return s;
        }

        private static Entity FmQuery(Squad s) => Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, FireAndMovementPlay.CoverSite);

        /// <summary>SimHost's answer to a cover query: these points, best first.</summary>
        private static void AnswerAll(Squad s, Entity sensor, params Vector3[] points)
        {
            var buf = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = points.Length, LastUpdateTick = 7 };
            for (int i = 0; i < points.Length; i++)
                buf.GetSpanRW()[i] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = points[i].X, PositionY = points[i].Y, PositionZ = points[i].Z, Score = 1f - i * 0.1f };
            s.Repo.SetComponent(sensor, buf);
        }

        /// <summary>Order, answer the first bound's cover query (one point behind, one out of reach, two ahead), both coverers fire.</summary>
        private static Squad FmRushing()
        {
            var s = FmSquad();
            s.Order(FmOrder, BehaviorNames.FireAndMovement);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            AnswerAll(s, FmQuery(s), new Vector3(0, -5, 0), new Vector3(0, 40, 0), AheadA, AheadB);
            s.Tick();
            Fire(s, s.Members[2]); Fire(s, s.Members[3]); s.Tick(); s.Tick();
            return s;
        }

        /// <summary>
        /// ⭐ <c>CE-2158</c> F-b (§7.6.1) — in contact, half 1 SUPPRESSES while half 0 holds; half 0 rushes only once every base-of-fire man
        /// has fired ("covering"), each mover to the cover point that brings him furthest toward the objective within one rush (never the
        /// point behind him, never the one 40 m off, never two men on one point). 🔴 Red before: no fire-and-movement play.
        /// </summary>
        [Fact]
        public void CE2158_FireAndMovement_TheBaseOfFireSuppresses_TheMoversGoOnlyWhenCovered_ToCoverAhead()
        {
            var s = FmSquad();
            s.Order(FmOrder, BehaviorNames.FireAndMovement);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later

            Assert.Equal(FireAndMovementManeuver.ManeuverKind, s.Kind);
            Assert.Equal(FireAndMovementManeuver.PhaseCover0, s.Phase);
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[2]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[3]));
            Assert.Equal(BehaviorNames.CombatPosture, LastIntent(s, s.Members[0]));   // the movers wait down
            Assert.Equal(BehaviorNames.CombatPosture, LastIntent(s, s.Members[1]));
            var query = FmQuery(s);
            Assert.False(query.IsNull);
            AnswerAll(s, query, new Vector3(0, -5, 0), new Vector3(0, 40, 0), AheadA, AheadB);
            for (int i = 0; i < 20; i++) s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseCover0, s.Phase);              // nobody fired: nobody moves

            Fire(s, s.Members[2]); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseCover0, s.Phase);              // one is not "covering"
            Fire(s, s.Members[3]); s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, s.Members[0]));
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, s.Members[1]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[2]));       // still firing while they run
            var trace = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal(AheadA, trace.Orders[0].Point);
            Assert.Equal(AheadB, trace.Orders[1].Point);
            Assert.True(trace.Orders[0].Cover);
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.ShotFired, trace.History[^1].Event);
        }

        /// <summary>⭐ F-b — "set": the halves swap only when EVERY mover is at his point; then the movers are the base of fire and the
        /// other half waits for its own cover. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2158_FireAndMovement_SetSwapsTheHalves_TheMoversBecomeTheBaseOfFire()
        {
            var s = FmRushing();
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);
            s.Teleport(s.Members[0], AheadA);
            s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);               // one man is still up
            s.Teleport(s.Members[1], AheadB + new Vector3(0.5f, 0, 0));
            s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseCover1, s.Phase);
            Assert.Equal((byte)Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, SquadDrillTrace.Of(s.Repo, s.Commander).History[^1].Event);
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[0]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[1]));
            Assert.Equal(BehaviorNames.CombatPosture, LastIntent(s, s.Members[2]));
            Assert.False(FmQuery(s).IsNull);                                         // cover for the next half
        }

        /// <summary>⭐ <c>CE-2535</c> (R-2155: "a rush ends when MOST of the element is down") — with THREE movers the halves swap once two are set:
        /// the slowest man does not hold the other half (📐 of-platoon-attack: rush phases of 5–13 s for a 4 s rush). Two movers still both
        /// (<c>CE2158_FireAndMovement_SetSwapsTheHalves…</c>). 🔴 Red-proof: every mover ⇒ still rushing.</summary>
        [Fact]
        public void CE2535_FireAndMovement_ThreeMovers_TwoSet_TheHalvesSwap()
        {
            var s = new Squad(members: 6);
            foreach (var m in s.Members)
                s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 100, MaxAmmo = 100, MagazineSize = 30, MagazineRounds = 30 });
            var enemy = s.Repo.CreateEntity();
            s.Repo.AddComponent(enemy, new SimTransform { Position = new Vector3(6, 80, 0), Rotation = Quaternion.Identity });
            s.Pool(enemy, new Vector3(6, 80, 0), reporters: 1);
            s.Order(FmOrder, BehaviorNames.FireAndMovement);
            s.Tick(); s.Tick(); s.Tick();
            AnswerAll(s, FmQuery(s), AheadA, AheadB, new Vector3(9f, 12f, 0f));
            Seconds(s, 4);   // > CoveringSeconds: they go
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);
            var trace = SquadDrillTrace.Of(s.Repo, s.Commander);
            int moved = 0;
            for (int i = 0; i < 6 && moved < 2; i++)
                if (LastIntent(s, s.Members[i]) == BehaviorNames.AdvanceTo) { s.Teleport(s.Members[i], trace.Orders[i].Point); moved++; }
            Assert.Equal(2, moved);
            s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseCover1, s.Phase);   // two of three are down: the other half goes next
        }

        /// <summary>⭐ <c>CE-2535</c> (R-2155: "the covering half fires at the REPORTED position") — a squad that pools NO contact of its own
        /// but was given a <c>SuppressAt</c> (a platoon's assault on a reported line) suppresses that point with its covering half; without it,
        /// the covering half holds as before. 📐 of-platoon-attack: the covering half held and fired 0 rounds. 🔴 Red-proof: no SuppressAt
        /// branch ⇒ CombatPosture.</summary>
        [Fact]
        public void CE2535_FireAndMovement_NoContactOfItsOwn_TheCoveringHalfSuppressesTheReportedPosition()
        {
            foreach (bool given in new[] { true, false })
            {
                var s = new Squad(members: 4);
                foreach (var m in s.Members)
                    s.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 100, MaxAmmo = 100, MagazineSize = 30, MagazineRounds = 30 });
                s.Order(given ? "{\"Objective\":[6,80,0],\"RushMetres\":15,\"SuppressAt\":[6,90,0]}" : FmOrder, BehaviorNames.FireAndMovement);
                s.Tick(); s.Tick(); s.Tick();
                Assert.Equal(given ? BehaviorNames.Suppress : BehaviorNames.CombatPosture, LastIntent(s, s.Members[2]));
                Assert.Equal(given ? BehaviorNames.Suppress : BehaviorNames.CombatPosture, LastIntent(s, s.Members[3]));
            }
        }

        /// <summary>⭐ <c>CE-2158</c> F-d (§7.6.4) — in PAIRS the moving half rushes one buddy at a time: the A man (member 0) goes while
        /// his buddy B (member 1) fires with the other half; A set ⇒ B goes (still the same phase); B set ⇒ the halves swap.
        /// 🔴 Red before: the whole half went at once.</summary>
        [Fact]
        public void CE2158_FireAndMovement_InPairs_OneBuddyUpWhileTheOtherFires_ThenTheOther()
        {
            var s = FmSquad();
            s.Order("{\"Objective\":[6,80,0],\"RushMetres\":15,\"Pairs\":true}", BehaviorNames.FireAndMovement);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            AnswerAll(s, FmQuery(s), new Vector3(0, -5, 0), new Vector3(0, 40, 0), AheadA, AheadB);
            s.Tick();
            Fire(s, s.Members[2]); Fire(s, s.Members[3]); s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, s.Members[0]));     // A is up …
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[1]));      // … his buddy fires
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[2]));

            s.Teleport(s.Members[0], AheadA);
            s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);               // the same phase: B's turn
            Assert.Equal(BehaviorNames.AdvanceTo, LastIntent(s, s.Members[1]));
            Assert.Equal(BehaviorNames.Suppress, LastIntent(s, s.Members[0]));      // A, down, now covers B

            s.Teleport(s.Members[1], SquadDrillTrace.Of(s.Repo, s.Commander).Orders[1].Point);
            s.Tick(); s.Tick();
            Assert.Equal(FireAndMovementManeuver.PhaseCover1, s.Phase);              // both set: the halves swap
        }

        /// <summary>⭐ F-b — no cover ahead and no covering fire: after <c>CoveringSeconds</c> the movers go anyway (traced Timeout), each
        /// one rush (≤ RushMetres) straight toward the objective, and the trace says that point is NOT cover. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2158_FireAndMovement_NoCoverAhead_NoFire_AShortRushTowardTheObjective_NotCover()
        {
            var s = FmSquad();
            s.Order(FmOrder, BehaviorNames.FireAndMovement);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            AnswerAll(s, FmQuery(s), new Vector3(0, -5, 0));                          // only cover behind
            Seconds(s, 4);                                                            // > CoveringSeconds (3 s)
            Assert.Equal(FireAndMovementManeuver.PhaseRush0, s.Phase);
            var trace = SquadDrillTrace.Of(s.Repo, s.Commander);
            Assert.Equal(SquadDrillTrace.EventTimeout, trace.History[^1].Event);
            var rush = trace.Orders[0].Point;
            Assert.False(trace.Orders[0].Cover);
            Assert.InRange(rush.Length(), 14.9f, 15.01f);                             // from (0,0): one rush
            Assert.True(rush.Y > 14f);                                                // toward the objective
        }

        /// <summary>⭐ F-b — both halves within <c>ArrivalRadius</c> of the objective ⇒ Success. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2158_FireAndMovement_BothHalvesNearTheObjective_Success()
        {
            var s = FmRushing();
            for (int i = 0; i < 4; i++) s.Teleport(s.Members[i], new Vector3(i * 3f, 65f, 0f));
            s.Tick(); s.Tick();
            Assert.True(s.Finished(out var result));
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        // ── CE-2159 X-a…X-c — the squad danger crossing (Squad Tactics §7.7.6) ──────────────────────────────────────────────────

        private static readonly Vector3 NearSide = new(10f, 20f, 0f), FarSide = new(10f, 40f, 0f);

        /// <summary>The commander's danger-area sensor (what the march owns live), holding one area: a 20 m strip crossed northward.</summary>
        private static Entity AreaAhead(Squad s, float distanceAlongRoute = 10f, Vector3? near = null, Vector3? far = null,
                                        Fdp.Toolkit.Squad.DangerArea.DangerAreaKind kind = Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.StreetCrossing,
                                        float threat = 0f)
        {
            var r = s.Repo;
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.SensorTag>()) r.RegisterComponent<Fdp.Toolkit.Perception.Components.SensorTag>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>()) r.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>();
            if (!r.IsComponentTypeRegistered<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>()) r.RegisterComponent<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>();
            // the unit's sensor of the kind, whoever holds it (live: the paused march's run) — here held by the unit itself, so the
            // order that starts the drill does not end it with the previous run
            var child = Fdp.Toolkit.Perception.Sensors.UnitSensors.Of(r, s.Commander, Fdp.Toolkit.Perception.Components.SensorModality.DangerArea);
            if (child.IsNull)
            {
                child = Fdp.Toolkit.Squad.DangerArea.DangerAreaChildSensor.Ensure(r, s.Commander, SquadMarchPlay.DangerSensorSite,
                    Fdp.Toolkit.Squad.DangerArea.DangerAreaSettings.ToPoint(new Vector3(10f, 100f, 0f)));
                r.FlushCommandBuffers();
                if (r.HasComponent<BehaviorOwnedPart>(child)) r.RemoveComponent<BehaviorOwnedPart>(child);
            }
            ref var buffer = ref r.GetComponentRW<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>(child);
            buffer.Count = 1;
            buffer.LastUpdateTick = 1;
            buffer.GetSpanRW()[0] = new Fdp.Toolkit.Squad.DangerArea.DangerAreaDescriptor
            {
                FeatureId = 7, Kind = kind, ThreatRating = threat, Center = new Vector3(10f, 30f, 0f),
                ExtentsXY = new Vector2(30f, 10f), NearSideHandle = near ?? NearSide, FarSideHandle = far ?? FarSide,
                DistanceAlongRoute = distanceAlongRoute,
            };
            return child;
        }

        private static Squad Crossing(int members = 6)
        {
            var s = new Squad(members);
            AreaAhead(s);
            s.Orders.Clear();
            s.Order("{}", BehaviorNames.SquadDangerCrossing);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            return s;
        }

        /// <summary>⭐⭐ <c>CE-2159</c> D3 (§7.7.7) — the leader decides HOW to cross: a street is crossed by the drill (above); OPEN
        /// GROUND by bounding overwatch to beyond the far side. 🔴 Red before: every area ran the crossing drill (no choice).</summary>
        [Fact]
        public void CE2159_D3_OpenGround_IsCrossedByBoundingOverwatch_ToBeyondTheFarSide()
        {
            var s = new Squad(6);
            AreaAhead(s, kind: Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.OpenGround);
            s.Order("{}", BehaviorNames.SquadDangerCrossing);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(BoundingOverwatchManeuver.ManeuverKind, s.Kind);
            Assert.Equal((uint)7, s.Repo.GetComponentRO<SquadCognitiveState>(s.Commander).ActiveFeatureId);   // the area it decided on
            var movers = s.LastOrders().Where(o => o.Value.Intent == BehaviorNames.AdvanceTo).ToList();
            Assert.NotEmpty(movers);
            foreach (var m in movers) Assert.True(m.Value.Objective.Y > s.At(m.Key).Y, "the bound goes toward the far side");
        }

        /// <summary>⭐ <c>CE-2159</c> D3 — a threatened area with the squad low on ammunition: HOLD, then decide again once it has
        /// quietened; a street then gets the crossing drill. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2159_D3_AThreatenedArea_LowOnAmmo_Holds_ThenDecidesAgain()
        {
            var s = new Squad(6);
            var sensor = AreaAhead(s, threat: 1f);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) s.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            foreach (var m in s.Members)
            {
                var low = new Fdp.Toolkit.Combat.Components.WeaponState { MaxAmmo = 30, Ammo = 3 };
                if (s.Repo.HasComponent<Fdp.Toolkit.Combat.Components.WeaponState>(m)) s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(m) = low;
                else s.Repo.AddComponent(m, low);
            }
            s.Order("{}", BehaviorNames.SquadDangerCrossing);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.Equal(SquadHoldManeuver.ManeuverKind, s.Kind);

            s.Repo.GetComponentRW<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>(sensor).GetSpanRW()[0].ThreatRating = 0f;
            Seconds(s, SquadDangerCrossingBehavior.HoldSeconds + 1);
            Assert.Equal(DangerAreaCrossingManeuver.ManeuverKind, s.Kind);
        }

        private static void Arrive(Squad s, params int[] members)
        {
            var at = s.LastObjectives();
            foreach (int i in members) s.Teleport(s.Members[i], at[s.Members[i]]);
            s.Tick(); s.Tick(); s.Tick();   // the phase moves · the next pair is picked · its orders are read off the bus
        }

        /// <summary>⭐ X-b — the drill starts on the commander's area: security (the back half) WATCHES beside the near side, the
        /// crossers watch short of it; nobody crosses before security is set. 🔴 Red before: no play ran the crossing table.</summary>
        [Fact]
        public void CE2159_DangerCrossing_SecurityWatchesTheNearSide_BeforeAnyoneCrosses()
        {
            var s = Crossing();
            Assert.Equal(DangerAreaCrossingManeuver.ManeuverKind, s.Kind);
            Assert.Equal(DangerAreaCrossingManeuver.PhaseSetSecurity, s.Phase);
            var orders = s.LastOrders();
            foreach (var m in s.Members) Assert.Equal(BehaviorNames.CombatPosture, orders[m].Intent);     // Watch = hold at a point
            foreach (var m in s.Members.Skip(3))
            {
                Assert.True(orders[m].Objective.Y < NearSide.Y, "security stands short of the near side");
                Assert.True(MathF.Abs(orders[m].Objective.X - NearSide.X) >= 4f, "beside the crossing point, watching along the area");
            }
            foreach (var m in s.Members.Take(3)) Assert.True(orders[m].Objective.Y < NearSide.Y);
            Assert.Equal(BehaviorNames.SquadDangerCrossing, s.TaskName);
        }

        /// <summary>⭐ X-b (D1) — once security is set the crossers go ONE PAIR AT A TIME, each pair on the next lane (≥ 4 m apart), and
        /// a pair is across when it is past the far handle. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2159_DangerCrossing_PairsCrossOneAtATime_OnNewLanes()
        {
            var s = Crossing();
            Arrive(s, 3, 4, 5);                                                        // security set
            Assert.Equal(DangerAreaCrossingManeuver.PhaseCrossElement, s.Phase);
            var orders = s.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, orders[s.Members[0]].Intent);
            Assert.Equal(BehaviorNames.AdvanceTo, orders[s.Members[1]].Intent);
            Assert.Equal(BehaviorNames.CombatPosture, orders[s.Members[2]].Intent);   // the third waits
            var lane0 = orders[s.Members[0]].Objective;
            Assert.True(lane0.Y > FarSide.Y, "the pair crosses to beyond the far side");

            Arrive(s, 0, 1);                                                           // the first pair is across
            orders = s.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, orders[s.Members[2]].Intent);
            Assert.True(MathF.Abs(orders[s.Members[2]].Objective.X - lane0.X) >= 4f, "the next pair takes the next lane");
            Assert.Equal(BehaviorNames.CombatPosture, orders[s.Members[0]].Intent);   // across: they watch from the far side
            Assert.Equal(DangerAreaCrossingManeuver.PhaseCrossElement, s.Phase);
        }

        /// <summary>⭐ X-b (D2) — the whole drill: the far side is SET before security leaves, security crosses last by pairs, then the
        /// squad reforms beyond and the drill succeeds; the trace carries each phase's cause. 🔴 Red before: as above.</summary>
        [Fact]
        public void CE2159_DangerCrossing_TheFarSideSetsBeforeSecurityCollapses_ThenTheSquadReforms()
        {
            var s = Crossing();
            Arrive(s, 3, 4, 5);
            Arrive(s, 0, 1);
            Arrive(s, 2);
            Assert.Equal(DangerAreaCrossingManeuver.PhaseFarSideCover, s.Phase);
            var orders = s.LastOrders();
            foreach (var m in s.Members.Skip(3)) Assert.Equal(BehaviorNames.CombatPosture, orders[m].Intent);   // security still watches
            Arrive(s, 0, 1, 2);                                                        // the far side is set
            Assert.Equal(DangerAreaCrossingManeuver.PhaseCollapseSecurity, s.Phase);
            orders = s.LastOrders();
            Assert.Equal(BehaviorNames.AdvanceTo, orders[s.Members[3]].Intent);
            Assert.Equal(BehaviorNames.AdvanceTo, orders[s.Members[4]].Intent);
            Assert.Equal(BehaviorNames.CombatPosture, orders[s.Members[5]].Intent);
            Arrive(s, 3, 4);
            Arrive(s, 5);
            Assert.Equal(DangerAreaCrossingManeuver.PhaseReform, s.Phase);
            var reform = s.LastObjectives();
            foreach (var m in s.Members) s.Teleport(m, reform[m]);                     // reformed beyond the far side
            bool finished = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 3 && !finished; i++) { s.Tick(); finished = s.Finished(out result); }
            Assert.True(finished);
            Assert.Equal(Fbt.NodeStatus.Success, result);
            var t = SquadDrillTrace.Of(s.Repo, s.Commander);
            var events = t.History.Skip(1).Select(h => (Fdp.Toolkit.Squad.Primitives.PhaseEventKind)h.Event).ToArray();
            Assert.Equal(new[]
            {
                Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, Fdp.Toolkit.Squad.Primitives.PhaseEventKind.FarSideReached,
                Fdp.Toolkit.Squad.Primitives.PhaseEventKind.DefiladeReached, Fdp.Toolkit.Squad.Primitives.PhaseEventKind.FarSideReached,
            }, events.Take(4).ToArray());
        }

        /// <summary>⭐ <c>CE-2302</c> (DA-24, DA-33) — each near-side security man gets HIS side of the road as his sector (an arc of
        /// ±45° from his spot, origin Superior — `DangerCrossingPlay`); the queue gets none; a security man ordered across loses his; leaving the play (the
        /// task cleared — the deactivator's <c>Leave</c>) withdraws every one the play gave. 📄 Defend &amp; Attack §13a-1.</summary>
        [Fact]
        public void CE2302_DangerCrossing_EachSecurityManCoversHisSideOfTheRoad_UntilHeCrosses()
        {
            var s = Crossing();
            s.Tick();                                                                   // the issue's sector events land
            var orders = s.LastOrders();
            var security = s.Members.Skip(3).ToArray();
            for (int r = 0; r < security.Length; r++)
            {
                var a = Sector(s, security[r]);
                Assert.Equal(1, a.ArcSet);
                Assert.Equal(BehaviorOrigin.Superior, a.SetBy);
                Assert.Equal<System.Numerics.Vector3>(orders[security[r]].Objective, a.ArcOrigin);              // from his spot
                // the crossing runs north (+Y): rank 0 stands west of it and covers the west, rank 1 the east
                float centre = r % 2 == 0 ? 270f : 90f;
                Assert.Equal(centre - DangerCrossingPlay.SecurityArcHalfWidth, a.LeftBearing, 0.01f);
                Assert.Equal(centre + DangerCrossingPlay.SecurityArcHalfWidth, a.RightBearing, 0.01f);
            }
            foreach (var m in s.Members.Take(3)) Assert.Equal(0, Sector(s, m).ArcSet);   // the queue waits with no sector

            Arrive(s, 3, 4, 5); Arrive(s, 0, 1); Arrive(s, 2); Arrive(s, 0, 1, 2);     // across; security collapses by pairs
            Assert.Equal(DangerAreaCrossingManeuver.PhaseCollapseSecurity, s.Phase);
            s.Tick();
            Assert.Equal(0, Sector(s, s.Members[3]).ArcSet);                           // ordered across: his sector is withdrawn
            Assert.Equal(1, Sector(s, s.Members[5]).ArcSet);                           // the last one still watches

            // the task CLEARED (no squad play follows to re-issue): only the deactivator's Leave can withdraw the last man's sector
            s.Repo.Bus.Publish(new ClearBehaviorEvent { Entity = s.Commander, Origin = BehaviorOrigin.Superior });
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.NotEqual(BehaviorNames.SquadDangerCrossing, s.TaskName);
            foreach (var m in s.Members) Assert.Equal(0, Sector(s, m).ArcSet);
        }

        private static Fdp.Toolkit.Behavior.Components.EngagementArea Sector(Squad s, Entity m)
            => s.Repo.HasComponent<Fdp.Toolkit.Behavior.Components.EngagementArea>(m)
                ? s.Repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.EngagementArea>(m) : default;

        /// <summary>⭐ X-b — no area on the commander's sensor ⇒ nothing to cross: the drill fails at once (the SOP row never asks then).</summary>
        [Fact]
        public void CE2159_DangerCrossing_WithNoAreaAhead_Fails()
        {
            var s = new Squad(4);
            s.Order("{}", BehaviorNames.SquadDangerCrossing);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.True(s.Finished(out var result));
            Assert.Equal(Fbt.NodeStatus.Failure, result);
        }

        /// <summary>⭐ X-c — the SOP row's condition reads STATE: an area within <c>WithinMetres</c> along the route, and the squad not yet
        /// past its far side (a buffer not refreshed after a crossing must not start it again). 🔴 Red before: no such condition.</summary>
        [Fact]
        public void CE2159_DangerAreaAhead_IsNearAndNotYetCrossed()
        {
            var s = new Squad(4);
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            var p = new SopAreaParams { WithinMetres = 30f };
            Assert.False(SquadSopConditions.DangerAreaAhead(ref p, s.Commander, s.Repo));             // no sensor
            AreaAhead(s, distanceAlongRoute: 50f);
            Assert.False(SquadSopConditions.DangerAreaAhead(ref p, s.Commander, s.Repo));             // too far along the route
            AreaAhead(s, distanceAlongRoute: 15f);
            Assert.True(SquadDangerAhead(s, ref p));
            s.Repo.GetComponentRW<SimTransform>(s.Commander).Position = new Vector3(10f, 45f, 0f);    // past the far side
            Assert.False(SquadSopConditions.DangerAreaAhead(ref p, s.Commander, s.Repo));
        }

        private static bool SquadDangerAhead(Squad s, ref SopAreaParams p) => SquadSopConditions.DangerAreaAhead(ref p, s.Commander, s.Repo);

        /// <summary>⭐ X-a — a march told to watch for danger areas owns the commander's route sensor (to its objective); one not told
        /// does not. 🔴 Red before: no squad behaviour spawned a danger-area sensor.</summary>
        [Fact]
        public void CE2159_TheMarch_OwnsTheCommandersRouteSensor_WhenAsked()
        {
            var s = new Squad(4);
            s.Order("{\"Objective\":[0,100,0]}", BehaviorNames.SquadMarch);
            s.Tick(); s.Tick(); s.Tick();   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later, its member orders leave one frame later
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, SquadMarchPlay.DangerSensorSite).IsNull);

            var w = new Squad(4);
            w.Order("{\"Objective\":[0,100,0],\"DangerAreas\":true}", BehaviorNames.SquadMarch);
            w.Tick(); w.Tick(); w.Repo.FlushCommandBuffers();
            var sensor = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(w.Repo, w.Commander, SquadMarchPlay.DangerSensorSite);
            Assert.False(sensor.IsNull);
            var settings = w.Repo.GetComponentRO<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>(sensor).Settings;
            Assert.Equal(Fdp.Toolkit.Squad.DangerArea.DangerRouteSource.ToPoint, settings.RouteSource);
            Assert.Equal(new Fdp.Core.WorldPoint(0f, 100f, 0f), settings.RoutePoint);
        }

        /// <summary>⭐ <c>CE-2161</c> — the march asks its route sensor for OPEN GROUND only when the order says <c>OpenGround</c>
        /// (CE-3081 A5); otherwise the crossings alone, as every existing march. 🔴 Red before: no way to ask, so D3's Bound scored 0 live.</summary>
        [Fact]
        public void CE2161_TheMarch_AsksForOpenGround_OnlyWhenTheOrderSaysSo()
        {
            Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds KindsOf(string order)
            {
                var w = new Squad(4);
                w.Order(order, BehaviorNames.SquadMarch);
                w.Tick(); w.Tick(); w.Repo.FlushCommandBuffers();
                var sensor = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(w.Repo, w.Commander, SquadMarchPlay.DangerSensorSite);
                Assert.False(sensor.IsNull);
                return w.Repo.GetComponentRO<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>(sensor).Settings.Kinds;
            }
            // ⭐ CE-4583 — without OpenGround the march asks for the crossings (named, not the zero default) AND a shelled area; never open ground
            var plain = KindsOf("{\"Objective\":[0,100,0],\"DangerAreas\":true}");
            Assert.Equal(Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.StreetCrossing | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Intersection
                         | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Shelled | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.Minefield
                         | Fdp.Toolkit.Squad.DangerArea.DangerAreaKinds.CoveredByFire, plain);   // ⭐ CE-4624 MS-B4 — and a minefield; ⭐ CE-2466 R6 — and ground a known enemy covers
            Assert.False(Fdp.Toolkit.Squad.DangerArea.DangerAreaKindsOf.Wants(plain, Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.OpenGround));
            var open = KindsOf("{\"Objective\":[0,100,0],\"DangerAreas\":true,\"OpenGround\":true}");
            Assert.True(Fdp.Toolkit.Squad.DangerArea.DangerAreaKindsOf.Wants(open, Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.OpenGround));
            Assert.True(Fdp.Toolkit.Squad.DangerArea.DangerAreaKindsOf.Wants(open, Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.StreetCrossing));
        }

        /// <summary>⭐ X-c (D4, D6) — the shipped squad SOP: a danger area ahead of a marching squad starts the crossing as a reaction
        /// (<c>Alert</c>) that PAUSES the march; a contact during it is more urgent and replaces it with <c>ReactToContact</c>.
        /// 🔴 Red before: the SOP had no danger-area row.</summary>
        [Fact]
        public void CE2159_BasicSquadSop_ADangerAreaAhead_CrossesIt_AndAContactReplacesTheCrossing()
        {
            var s = new Squad(members: 6);
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            s.Order("{\"Objective\":[10,100,0]}", BehaviorNames.SquadMarch);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadMarch, s.TaskName);

            AreaAhead(s, distanceAlongRoute: 12f);
            for (int i = 0; i < SopReactionFrames + 1; i++) s.Tick();   // E-3 (CE-4509) — the squad merge raises the area edge from the buffer one frame after it is written (📐 7 frames measured)
            Assert.Equal(BehaviorNames.SquadDangerCrossing, s.TaskName);
            var task = s.Repo.GetComponent<BehaviorState>(s.Commander);
            Assert.Equal(BehaviorOrigin.Reaction, task.Origin);
            Assert.Equal(ReactionUrgency.Alert, task.Urgency);
            Assert.Equal(BehaviorNames.SquadMarch, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            Assert.Equal(DangerAreaCrossingManeuver.ManeuverKind, s.Kind);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);

            var enemy = Enemy(s, new Vector3(10f, 60f, 0f));
            s.Pool(enemy, new Vector3(10f, 60f, 0f), reporters: 0b0011);
            s.Sense(Fdp.Toolkit.Perception.Events.SensorChange.SquadContact);
            for (int i = 0; i < SopReactionFrames; i++) s.Tick();   // E-3 (CE-4509) — production frame order: the edge recorded, the SOP woken on it (R-195), the reaction to the men
            Assert.Equal(BehaviorNames.ReactToContact, s.TaskName);
        }
        /// <summary>⭐⭐ <c>CE-2462</c> (Urban Fight Suite U2, user `2026-11-20`) — BOUNDING OVERWATCH watches its route as the march does: it owns the
        /// commander's route sensor (to its objective, the crossings and a shelled area — no open ground) while it runs, and the sensor goes when
        /// the bound ENDS. ✅ Red-proof: the watch removed from <c>BoundingOverwatchPlay.Update</c> ⇒ no sensor ⇒ red.</summary>
        [Fact]
        public void CE2462_BoundingOverwatch_WatchesItsRoute_AndDropsTheSensorWhenDone()
        {
            var s = new Squad(members: 4);
            s.Order("{\"Objective\":[0,100,0],\"BoundTimeoutSeconds\":0.1}");
            s.Tick(); s.Tick(); s.Repo.FlushCommandBuffers();
            var sensor = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, DangerRouteWatch.Site);
            Assert.False(sensor.IsNull, "the bound watches its route");
            var settings = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.DangerArea.DangerAreaSensor>(sensor).Settings;
            Assert.Equal(Fdp.Toolkit.Squad.DangerArea.DangerRouteSource.ToPoint, settings.RouteSource);
            Assert.Equal(new Fdp.Core.WorldPoint(0f, 100f, 0f), settings.RoutePoint);
            Assert.True(Fdp.Toolkit.Squad.DangerArea.DangerAreaKindsOf.Wants(settings.Kinds, Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.Intersection));
            Assert.False(Fdp.Toolkit.Squad.DangerArea.DangerAreaKindsOf.Wants(settings.Kinds, Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.OpenGround));
            bool done = false;
            for (int i = 0; i < 60 && !done; i++) { s.Tick(); done = s.Finished(out _); }   // nobody moves: two stalls ⇒ set where it stands (CE-2284)
            Assert.True(done);
            s.Repo.FlushCommandBuffers();
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(s.Repo, s.Commander, DangerRouteWatch.Site).IsNull, "the bound ended: its route sensor is gone");
        }

        /// <summary>⭐⭐ <c>CE-2462</c> — the shipped squad SOP: a danger area ahead of a BOUNDING squad starts the crossing drill, which PAUSES the
        /// bound (the march's own row, X-c — no new row). 📐 Before: <c>uf-corner-fight</c>, the front element bounded into the junction's field
        /// of fire 26 m out with no halt.</summary>
        [Fact]
        public void CE2462_BasicSquadSop_ADangerAreaAheadOfABoundingSquad_CrossesIt()
        {
            var s = new Squad(members: 6);
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            s.Order("{\"Objective\":[10,100,0],\"BoundMetres\":20}");
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(BehaviorNames.BoundingOverwatch, s.TaskName);
            AreaAhead(s, distanceAlongRoute: 12f);
            for (int i = 0; i < SopReactionFrames + 1; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadDangerCrossing, s.TaskName);
            Assert.Equal(BehaviorNames.BoundingOverwatch, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            Assert.Equal(DangerAreaCrossingManeuver.ManeuverKind, s.Kind);
        }

        /// <summary>⭐⭐ <c>CE-4624</c> MS-B4 (Minefields KG-7) — a MINEFIELD area ahead is never a crossing: <c>DangerAreaAhead</c> is false for it,
        /// <c>MinefieldAhead</c> true within 30 m along the route (false beyond). ✅ Red-proof: the exclusion dropped ⇒ DangerAreaAhead true ⇒ red.</summary>
        [Fact]
        public void CE4624_MS_B4_AMinefieldAhead_IsNotACrossing_ButItsOwnCondition()
        {
            var s = new Squad(4);
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            var p = new SopAreaParams { WithinMetres = 30f };
            AreaAhead(s, distanceAlongRoute: 50f, kind: Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.Minefield);
            Assert.False(SquadSopConditions.MinefieldAhead(ref p, s.Commander, s.Repo));              // too far along the route
            AreaAhead(s, distanceAlongRoute: 15f, kind: Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.Minefield);
            Assert.True(SquadSopConditions.MinefieldAhead(ref p, s.Commander, s.Repo));
            Assert.False(SquadSopConditions.DangerAreaAhead(ref p, s.Commander, s.Repo));             // never crossed as a drill
            AreaAhead(s, distanceAlongRoute: 15f);                                                     // a street crossing is not a minefield
            Assert.False(SquadSopConditions.MinefieldAhead(ref p, s.Commander, s.Repo));
        }

        /// <summary>⭐⭐ <c>CE-4624</c> MS-B4 (Minefields KG-7, MR-9) — the shipped squad SOP: a minefield ahead of a marching squad starts
        /// <c>MinefieldAhead</c> as a reaction (<c>Alert</c>) that PAUSES the march — every man holds, and the squad's outbox carries a request for
        /// ENGINEERS at the field's near side; once the area is gone the reaction ends and the march resumes. ✅ Red-proofs: the SOP row dropped ⇒
        /// no reaction ⇒ red; the hold dropped ⇒ red; the request dropped ⇒ red.</summary>
        /// <summary>⭐⭐ <c>CE-5040</c> (terrain, mf-clear-lane-and-cross) — the SAME minefield ahead stops a squad under a LIVE platoon / HQ: the halt and the
        /// Engineers request are the squad's own (MS-B5 sends the request UP the chain, so the asking squad always has a commander), like the carrier rows —
        /// ⛔ the <c>UnderCommand</c> row (CE-2358, "the platoon reacts for the squad") stood above it, so a commanded squad never reached it and walked into
        /// the field. ✅ Red-proof: the minefield row back below <c>UnderCommand</c> ⇒ the march runs on ⇒ red.</summary>
        [Fact]
        public void CE5040_BasicSquadSop_UnderALivePlatoon_AMinefieldAhead_StillHalts_AndCallsTheEngineers()
        {
            var s = new Squad(members: 4);
            var platoon = s.Repo.CreateEntity();
            s.Repo.AddComponent(platoon, new UnitEntity());
            s.Repo.AddComponent(s.Commander, new UnitSubordinate { Commander = platoon });
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            s.Order("{\"Objective\":[10,100,0]}", BehaviorNames.SquadMarch);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadMarch, s.TaskName);
            Assert.True(SopConditions.UnderCommand(s.Commander, s.Repo));                                // the platoon is live: the contact rows stand aside

            var near = new Vector3(10f, 20f, 0f);
            AreaAhead(s, distanceAlongRoute: 12f, near: near, kind: Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.Minefield);
            s.Orders.Clear();
            for (int i = 0; i < SopReactionFrames + 1; i++) s.Tick();
            Assert.Equal(BehaviorNames.MinefieldAhead, s.TaskName);                                        // ⭐ the squad halts all the same
            Assert.Equal(BehaviorNames.SquadMarch, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            s.Tick(); s.Tick();
            var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
            int engineers = 0;
            for (int i = 0; i < q.Count; i++)
                if (q.Items[i].Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Request
                    && q.Items[i].Report.Subtype == (byte)Fdp.Toolkit.Squad.Command.RequestKind.Engineers) engineers++;
            Assert.Equal(1, engineers);                                                                    // ⭐ and asks up the chain
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);
        }

        [Fact]
        public void CE4624_MS_B4_BasicSquadSop_AMinefieldAhead_Halts_AndCallsTheEngineers()
        {
            var s = new Squad(members: 6);
            s.Repo.AddComponent(s.Commander, new SimTransform { Position = new Vector3(10f, 5f, 0f), Rotation = Quaternion.Identity });
            s.Order("{\"Objective\":[10,100,0]}", BehaviorNames.SquadMarch);
            s.StartSop("BasicSquadSop");
            for (int i = 0; i < 10; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadMarch, s.TaskName);

            var near = new Vector3(10f, 20f, 0f);
            var sensor = AreaAhead(s, distanceAlongRoute: 12f, near: near, kind: Fdp.Toolkit.Squad.DangerArea.DangerAreaKind.Minefield);
            s.Orders.Clear();
            for (int i = 0; i < SopReactionFrames + 1; i++) s.Tick();
            Assert.Equal(BehaviorNames.MinefieldAhead, s.TaskName);
            var task = s.Repo.GetComponent<BehaviorState>(s.Commander);
            Assert.Equal(BehaviorOrigin.Reaction, task.Origin);
            Assert.Equal(ReactionUrgency.Alert, task.Urgency);
            Assert.Equal(BehaviorNames.SquadMarch, BehaviorIngressSystem.PausedTaskOf(s.Repo, s.Commander)!.BehaviorName);
            s.Tick(); s.Tick();                                                                        // the orders leave one frame later
            var held = new HashSet<Entity>();
            foreach (var o in s.Orders) if (o.IntentId == BehaviorNames.PersonHold) held.Add(o.Entity);
            Assert.True(held.Count == s.Members.Length, "holds: " + held.Count + " orders: " + string.Join(",", s.Orders.Select(o => o.IntentId)));                                    // every man halts
            var q = s.Repo.GetComponentRO<Fdp.Toolkit.Squad.Command.ReportOutbox>(s.Commander).Queued;
            int engineers = 0;
            for (int i = 0; i < q.Count; i++)
                if (q.Items[i].Report.Kind == Fdp.Toolkit.Squad.Command.ReportKind.Request
                    && q.Items[i].Report.Subtype == (byte)Fdp.Toolkit.Squad.Command.RequestKind.Engineers)
                {
                    engineers++;
                    Assert.Equal(near, q.Items[i].Report.At);                                          // at the field's near side
                }
            Assert.Equal(1, engineers);
            Assert.Equal(0, s.Repo.GetComponent<SopState>(s.Commander).SopFaulted);

            s.Repo.GetComponentRW<Fdp.Toolkit.Squad.DangerArea.DangerAreaCognitiveBuffer>(sensor).Count = 0;   // the lane is cleared and marked: the area is gone
            for (int i = 0; i < SopReactionFrames + 1; i++) s.Tick();
            Assert.Equal(BehaviorNames.SquadMarch, s.TaskName);                                       // the march resumes
        }

        // ── CE-2176 IF-2 — the battery fire mission (docs/designs/indirect-fire/DESIGN_Indirect_Fire.md §3.4, FM-1…FM-8) ─────────────

        private const long IfGunType = 9961;
        private static readonly Fdp.Toolkit.Tkb.Domain.WeaponMountDto IfMount = new()
        {
            Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Howitzer, Arc = Fdp.Toolkit.Tkb.Domain.IndirectArc.Both,
            MinElevationDeg = -3f, MaxElevationDeg = 75f, MuzzleVelocity = 300f, InitialAmmunition = 20,
        };

        /// <summary>A battery of <paramref name="guns"/> stand-in howitzers (one indirect mount, 300 m/s, 20 rounds) at
        /// <paramref name="at"/>; the commander is force 1.</summary>
        private static Squad Battery(params Vector3[] at)
        {
            var s = new Squad(at.Length);
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("gun", IfGunType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { IfMount } });
            db.Register(t);
            s.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            for (int i = 0; i < at.Length; i++)
            {
                s.Teleport(s.Members[i], at[i]);
                s.Repo.AddComponent(s.Members[i], new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(IfGunType) });
                s.Repo.AddComponent(s.Members[i], new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 20, MuzzleVelocity = 300f });
            }
            s.Repo.AddComponent(s.Commander, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
            return s;
        }

        private static void Strike(Squad s, Vector3 point, Hrot.AI.Behaviors.Orders.FireMissionControl control,
                                   Hrot.AI.Behaviors.Orders.FireMissionSheaf sheaf = Hrot.AI.Behaviors.Orders.FireMissionSheaf.Converged,
                                   float width = 0f, bool dangerClose = false)
            => s.Order(System.Text.Json.JsonSerializer.Serialize(new Hrot.AI.Behaviors.Orders.StrikeOrder
            {
                Location = point, Control = control, Sheaf = sheaf, SheafWidthM = width,
                DangerClose = dangerClose,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), BehaviorNames.ArtilleryUnitStrike);

        /// <summary>Each gun's last FireAtPoint order.</summary>
        private static Dictionary<Entity, FireAtPointParamsJsonDto> FireOrders(Squad s)
        {
            var d = new Dictionary<Entity, FireAtPointParamsJsonDto>();
            foreach (var o in s.Orders)
                if (o.IntentId == BehaviorNames.FireAtPoint)
                    d[o.Entity] = System.Text.Json.JsonSerializer.Deserialize<FireAtPointParamsJsonDto>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            return d;
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-2 (FM-4) — TIME ON TARGET: three guns at different ranges each get the point, 3 rounds and a fire time
        /// <c>T − tof</c> from their own fire solution, so every first round lands at the same T (≥ now + the longest flight + the lay
        /// time); the farthest gun fires first. 🔴 Red-proof: fire times 0 (when ready) ⇒ the impacts spread by the flight difference ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_ABattery_TimeOnTarget_EveryFirstRoundLandsTogether()
        {
            var point = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(-1500f, 40f, 0f), new Vector3(-3000f, 80f, 0f));
            double t0 = s.Repo.GetSingleton<GlobalTime>().TotalTime;
            Strike(s, point, Hrot.AI.Behaviors.Orders.FireMissionControl.TimeOnTarget);
            for (int i = 0; i < 4; i++) s.Tick();

            var orders = FireOrders(s);
            Assert.Equal(3, orders.Count);
            var impacts = new List<double>();
            var fireAt = new List<double>();
            foreach (var g in s.Members)
            {
                var o = orders[g];
                Assert.Equal(3, o.Rounds);
                Assert.InRange(Vector2.Distance(new Vector2(o.X, o.Y), new Vector2(point.X, point.Y)), 0f, 2f);   // converged
                var sol = Fdp.Toolkit.Combat.FireSolution.For(null, s.At(g), new Vector3(o.X, o.Y, o.Z), IfMount, null);
                Assert.True(sol.Ok);
                impacts.Add(o.FireAt + sol.TimeOfFlight);
                fireAt.Add(o.FireAt);
            }
            Assert.True(impacts.Max() - impacts.Min() < 1e-3, $"impacts {string.Join(", ", impacts)}");
            Assert.True(impacts[0] >= t0 + IndirectFireNodes.LayMarginSeconds);
            Assert.True(fireAt[2] < fireAt[1] && fireAt[1] < fireAt[0], "the farthest gun fires first");
        }

        /// <summary>
        /// ⭐ <c>CE-1109</c> (FM-4) — TIME ON TARGET WITH REAL TURRETS: three M109-rate guns (10 °/s traverse, 5 °/s elevation), the
        /// FARTHEST one (it fires first, so it has no flight-time slack) facing AWAY from the target. Every gun's fire time leaves its own
        /// turret the seconds it needs to be laid from where it points now (the far-facing gun's 180° ≈ 18 s), and every first round still
        /// lands together. 🔴 Red-proof: the old fixed 10 s lay ⇒ that gun's fire time comes ~8 s before its turret can be on ⇒ red.
        /// </summary>
        [Fact]
        public void CE1109_TimeOnTarget_LeavesEachTurretItsOwnLayTime_AGunFacingAwayIsLaidBeforeItFires()
        {
            var point = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(-1500f, 40f, 0f), new Vector3(-3000f, 80f, 0f));
            var turret = new Fdp.Toolkit.Tkb.Domain.TurretDto
            {
                TraverseRateDegPerSec = 10f, ElevationRateDegPerSec = 5f, ElevationMinDeg = -3f, ElevationMaxDeg = 75f,
            };
            var mount = new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
            {
                Category = IfMount.Category, Arc = IfMount.Arc, MinElevationDeg = IfMount.MinElevationDeg, MaxElevationDeg = IfMount.MaxElevationDeg,
                MuzzleVelocity = IfMount.MuzzleVelocity, InitialAmmunition = IfMount.InitialAmmunition, TurretIndex = 0,
            };
            var t = new Fdp.Interfaces.TkbTemplate("m109", IfGunType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { mount } });
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.TurretSuiteDto { Turrets = { turret } });
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            db.Register(t);
            s.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.PartMetadata>()) s.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            if (!s.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.TurretPose>()) s.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.TurretPose>();
            var parts = s.Members.Select(g => Fdp.Toolkit.Combat.TurretParts.Ensure(s.Repo, g, 0)).ToArray();
            Assert.All(parts, p => Assert.False(p.IsNull));
            s.Repo.SetComponent(parts[2], new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(MathF.PI) });   // the farthest gun (it fires first) faces away

            double t0 = s.Repo.GetSingleton<GlobalTime>().TotalTime;
            Strike(s, point, Hrot.AI.Behaviors.Orders.FireMissionControl.TimeOnTarget);
            for (int i = 0; i < 4; i++) s.Tick();

            var orders = FireOrders(s);
            Assert.Equal(3, orders.Count);
            var impacts = new List<double>();
            for (int i = 0; i < 3; i++)
            {
                var g = s.Members[i];
                var o = orders[g];
                var aim = new Vector3(o.X, o.Y, o.Z);
                var sol = Fdp.Toolkit.Combat.FireSolution.For(null, s.At(g), aim, mount, null);
                Assert.True(sol.Ok);
                impacts.Add(o.FireAt + sol.TimeOfFlight);
                float lay = IndirectFireNodes.LaySecondsFor(s.Repo, g, mount, aim, in sol);
                Assert.True(o.FireAt >= t0 + lay, $"gun {i} fires at +{o.FireAt - t0:F1} s, its turret needs {lay:F1} s");
            }
            Assert.InRange(IndirectFireNodes.LaySecondsFor(s.Repo, s.Members[2], mount, new Vector3(orders[s.Members[2]].X, orders[s.Members[2]].Y, 0f),
                                                           Fdp.Toolkit.Combat.FireSolution.For(null, s.At(s.Members[2]), point, mount, null)), 17.5f, 18.5f);
            Assert.True(impacts.Max() - impacts.Min() < 1e-3, $"impacts {string.Join(", ", impacts)}");
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-2 (FM-3) — the SHEAF: three guns abreast across the line of fire. Parallel ⇒ each aims at its own lateral place
        /// (−50 / 0 / +50); Open over 300 m ⇒ −100 / 0 / +100; when ready ⇒ fire times 0. 🔴 Red-proof: every aim on the point ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_ABattery_ParallelAndOpenSheafs_SpreadTheAimPoints()
        {
            var point = new Vector3(5000f, 0f, 0f);
            foreach (var (sheaf, width, want) in new[]
            {
                (Hrot.AI.Behaviors.Orders.FireMissionSheaf.Parallel, 0f, new[] { -50f, 0f, 50f }),
                (Hrot.AI.Behaviors.Orders.FireMissionSheaf.Open, 300f, new[] { -100f, 0f, 100f }),
            })
            {
                var s = Battery(new Vector3(0f, -50f, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, 50f, 0f));
                Strike(s, point, Hrot.AI.Behaviors.Orders.FireMissionControl.WhenReady, sheaf, width);
                for (int i = 0; i < 4; i++) s.Tick();
                var orders = FireOrders(s);
                Assert.Equal(3, orders.Count);
                for (int i = 0; i < 3; i++)
                {
                    var o = orders[s.Members[i]];
                    Assert.InRange(o.X, point.X - 1f, point.X + 1f);
                    Assert.InRange(o.Y, want[i] - 1f, want[i] + 1f);
                    Assert.Equal(0d, o.FireAt);
                }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-2 (FM-1) — a gun that cannot reach is left out (it holds); the others fire. ⭐ (FM-5) a friend 300 m from the
        /// point refuses the mission — no gun fires, the behaviour fails — unless the order says danger close.
        /// </summary>
        [Fact]
        public void CE2176_ABattery_LeavesOutAGunOutOfRange_AndRefusesDangerClose()
        {
            var point = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(-20000f, 0f, 0f));   // 300 m/s reaches ~9.2 km
            Strike(s, point, Hrot.AI.Behaviors.Orders.FireMissionControl.WhenReady);
            for (int i = 0; i < 4; i++) s.Tick();
            var orders = FireOrders(s);
            Assert.True(orders.ContainsKey(s.Members[0]));
            Assert.False(orders.ContainsKey(s.Members[1]));

            foreach (bool dangerClose in new[] { false, true })
            {
                var b = Battery(new Vector3(0f, 0f, 0f));
                var friend = b.Repo.CreateEntity();
                b.Repo.AddComponent(friend, new SimTransform { Position = point + new Vector3(0f, 300f, 0f), Rotation = Quaternion.Identity });
                b.Repo.AddComponent(friend, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Friend });
                Strike(b, point, Hrot.AI.Behaviors.Orders.FireMissionControl.WhenReady, dangerClose: dangerClose);
                bool done = false; Fbt.NodeStatus result = default;
                for (int i = 0; i < 4; i++) { b.Tick(); done |= b.Finished(out var r) && (result = r) == r; }
                Assert.Equal(dangerClose, FireOrders(b).ContainsKey(b.Members[0]));
                if (!dangerClose) { Assert.True(done); Assert.Equal(Fbt.NodeStatus.Failure, result); }
            }
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-2 — a mission resumed after a pause re-sends each gun only the rounds it has LEFT (one fired ⇒ 2), never the
        /// full count again; once every gun's rounds are gone it ends in Success (rounds complete). 🔴 Red-proof: re-send <c>Rounds</c>
        /// on every issue ⇒ the resumed order asks 3 ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_ABattery_ResumedMission_FiresOnlyTheRoundsLeft_ThenRoundsComplete()
        {
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(0f, 40f, 0f));
            Strike(s, new Vector3(5000f, 0f, 0f), Hrot.AI.Behaviors.Orders.FireMissionControl.WhenReady);
            for (int i = 0; i < 4; i++) s.Tick();
            Assert.Equal(3, FireOrders(s)[s.Members[0]].Rounds);

            s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(s.Members[0]).Ammo -= 1;   // one round left the tube
            s.Orders.Clear();
            s.Pause(1.0);
            for (int i = 0; i < 4; i++) s.Tick();
            var resumed = FireOrders(s);
            Assert.Equal(2, resumed[s.Members[0]].Rounds);
            Assert.Equal(3, resumed[s.Members[1]].Rounds);

            foreach (var g in s.Members) s.Repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(g).Ammo = 17;
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 4 && !done; i++) { s.Tick(); done = s.Finished(out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        // ── CE-2176 IF-3 — adjust fire: the observer and the adjusting round (DESIGN_Indirect_Fire.md §3.5, §3.8, IF-E, FM-6) ─────────

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-3 (FM-6) — an ADJUST Strike fires ONE round from ONE gun — the one nearest the battery's centre — on the point,
        /// whatever sheaf it names. 🔴 Red-proof: ignore <c>Adjust</c> in the plan ⇒ three guns, three rounds each ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_AnAdjustingRound_IsOneRoundFromTheGunNearestTheBatteryCentre()
        {
            var point = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, -60f, 0f), new Vector3(0f, 5f, 0f), new Vector3(0f, 50f, 0f));
            s.Order(System.Text.Json.JsonSerializer.Serialize(new Hrot.AI.Behaviors.Orders.StrikeOrder
            {
                Location = point, Method = Hrot.AI.Behaviors.Orders.FireMissionMethod.Adjust,
                Rounds = 3, Sheaf = Hrot.AI.Behaviors.Orders.FireMissionSheaf.Parallel,
            }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), BehaviorNames.ArtilleryUnitStrike);
            for (int i = 0; i < 4; i++) s.Tick();

            var orders = FireOrders(s);
            var only = Assert.Single(orders);
            Assert.Equal(s.Members[1], only.Key);
            Assert.Equal(1, only.Value.Rounds);
            Assert.InRange(Vector2.Distance(new Vector2(only.Value.X, only.Value.Y), new Vector2(point.X, point.Y)), 0f, 2f);
        }

        /// <summary>An observer at <paramref name="at"/> told to call <paramref name="s"/>'s fire on <paramref name="target"/>.</summary>
        private static Entity Observer(Squad s, Vector3 at, Vector3 target, int rounds = 3)
        {
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
            var o = s.Repo.CreateEntity();
            s.Repo.AddComponent(o, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(o, new BehaviorState());
            s.Repo.Bus.PublishManaged(new AssignBehaviorEvent
            {
                Entity = o, BehaviorName = BehaviorNames.PersonObserveFire, Origin = BehaviorOrigin.Superior,
                JsonParams = System.Text.Json.JsonSerializer.Serialize(new Hrot.AI.Behaviors.Orders.ObserveFireOrder
                {
                    Location = target, Battery = new Fdp.Toolkit.Replication.EntityRef(4242),
                    Rounds = rounds, Sheaf = Hrot.AI.Behaviors.Orders.FireMissionSheaf.Parallel,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed),
            });
            return o;
        }

        /// <summary>The Strikes the battery was sent, in order, with each one's point.</summary>
        private static List<(Hrot.AI.Behaviors.Orders.StrikeOrder Order, Vector3 At)> Calls(Squad s)
        {
            var list = new List<(Hrot.AI.Behaviors.Orders.StrikeOrder, Vector3)>();
            foreach (var o in s.Orders)
                if (o.Entity.Equals(s.Commander) && o.IntentId == Hrot.Map.Definitions.Behavior.Orders.OrderAttribute.IntentFor("Strike"))
                {
                    var order = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.StrikeOrder>(o.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
                    var at = (System.Numerics.Vector3)order.Location;
                    list.Add((order, new Vector3(at.X, at.Y, 0f)));
                }
            return list;
        }

        private static void Burst(Squad s, Vector3 at, Entity shooter)
            => Fdp.Toolkit.Combat.RecentDetonations.Add(s.Repo, at, s.Repo.GetSingleton<GlobalTime>().TotalTime + 0.001, shooter, 0);

        /// <summary>
        /// ⭐⭐ <c>CE-2176</c> IF-3 acceptance (FM-6) — the observer, 1.5 km south of the target, calls an adjusting round; the guns shoot
        /// 720 m over and 120 m right of every call (their error, and his); from what he SEES burst he takes the 120 m out at once and
        /// brackets the range — drop 800, add 400, drop 200, drop 100 — and with the round within 50 m calls FIRE FOR EFFECT with the
        /// mission's rounds and sheaf. The next burst ends his mission. 🔴 Red-proof: never halve the step ⇒ the second correction is
        /// 800 again ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_TheObserver_BracketsTheRoundsOntoTheTarget_ThenCallsFireForEffect()
        {
            var target = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(0f, 40f, 0f));
            var observer = Observer(s, new Vector3(5000f, -1500f, 0f), target);
            for (int i = 0; i < 3; i++) s.Tick();

            var calls = Calls(s);
            var first = Assert.Single(calls);
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionMethod.Adjust, first.Order.Method);
            Assert.Equal(1, first.Order.Rounds);
            Assert.InRange(Vector2.Distance(new Vector2(first.At.X, first.At.Y), new Vector2(target.X, target.Y)), 0f, 151f);   // map-located: ≤ 150 m off
            var bias = target + new Vector3(120f, 720f, 0f) - first.At;   // looking north: +Y is over, +X is right

            var steps = new List<float>();
            for (int round = 0; round < 8; round++)
            {
                var last = Calls(s)[^1];
                if (last.Order.Method == Hrot.AI.Behaviors.Orders.FireMissionMethod.FireForEffect) break;
                Burst(s, last.At + bias, s.Members[1]);
                for (int i = 0; i < 3; i++) s.Tick();
                calls = Calls(s);
                Assert.Equal(round + 2, calls.Count);
                steps.Add(MathF.Abs(calls[^1].At.Y - calls[^2].At.Y));
            }
            // four corrections, then fire for effect on the last adjusted point (the round within 50 m: no move)
            Assert.Equal(new[] { 800f, 400f, 200f, 100f, 0f }, steps.Select(x => MathF.Round(x)).ToArray());
            var effect = Calls(s)[^1].Order;
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionMethod.FireForEffect, effect.Method);
            Assert.Equal(3, effect.Rounds);
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionSheaf.Parallel, effect.Sheaf);
            Assert.InRange(MathF.Abs(Calls(s)[^1].At.X + bias.X - target.X), 0f, 50f);   // the lateral error is gone

            Burst(s, Calls(s)[^1].At + bias, s.Members[0]);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 3 && !done; i++) { s.Tick(); done = ObserverFinished(s, observer, out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        private static bool ObserverFinished(Squad s, Entity observer, out Fbt.NodeStatus result)
        {
            result = default;
            foreach (var evt in s.Repo.Bus.Read<BehaviorFinishedEvent>())
                if (evt.Entity.Equals(observer)) { result = evt.Result; return true; }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> IF-3 (IF-E) — the observer judges only HIS battery's rounds: a stranger's burst brings no correction; and with
        /// none of the battery's rounds seen for 180 s he is LOST — his mission fails and no call follows. 🔴 Red-proof: accept any
        /// shooter ⇒ the stranger's burst brings a second call ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_TheObserver_IgnoresAStrangersBurst_AndIsLostWhenHeSeesNoRound()
        {
            var target = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f));
            var observer = Observer(s, new Vector3(5000f, -1500f, 0f), target);
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Single(Calls(s));

            var stranger = s.Repo.CreateEntity();
            Burst(s, target + new Vector3(0f, 400f, 0f), stranger);
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Single(Calls(s));

            s.Pause(Hrot.AI.Behaviors.Brains.PersonObserveFireBehavior.BurstWaitSeconds + 1.0);
            bool done = false; Fbt.NodeStatus result = default;
            for (int i = 0; i < 3 && !done; i++) { s.Tick(); done = ObserverFinished(s, observer, out result); }
            Assert.True(done);
            Assert.Equal(Fbt.NodeStatus.Failure, result);
            Assert.Single(Calls(s));
        }

        /// <summary>
        /// ⭐ <c>CE-4035</c> G-5 — the observer does not call a battery that cannot fire yet: while none of its guns has an indirect weapon
        /// (the tubes still being manned) he sends nothing and keeps the mission; once one has, his adjusting call goes. 🔴 Red-proof: no
        /// readiness test ⇒ a call goes at once, to a battery that refuses it ⇒ red.
        /// </summary>
        [Fact]
        public void CE4035_TheObserver_WaitsForTheBatteryToBeReady_ThenCalls()
        {
            var target = new Vector3(5000f, 0f, 0f);
            var s = Battery(new Vector3(0f, 0f, 0f), new Vector3(0f, 40f, 0f));
            foreach (var g in s.Members) s.Repo.RemoveComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(g);
            var observer = Observer(s, new Vector3(5000f, -1500f, 0f), target);
            for (int i = 0; i < 5; i++) s.Tick();
            Assert.Empty(Calls(s));
            Assert.False(ObserverFinished(s, observer, out _));

            s.Repo.AddComponent(s.Members[1], new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(IfGunType) });
            for (int i = 0; i < 3; i++) s.Tick();
            var first = Assert.Single(Calls(s));
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionMethod.Adjust, first.Order.Method);
        }

        // ── CE-2308 — the spotter: an observer who picks his own target (Indirect Fire §3.11, SP-1…SP-5) ─────────────────────

        /// <summary>A HOSTILE spotter at <paramref name="at"/> told to <c>SpotForFire</c> for <paramref name="s"/>'s battery.</summary>
        private static Entity Spotter(Squad s, Vector3 at, float maxMetres = 1500f)
        {
            s.Repo.AddComponent(s.Commander, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
            var o = s.Repo.CreateEntity();
            s.Repo.AddComponent(o, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(o, new BehaviorState());
            s.Repo.AddComponent(o, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            s.Repo.AddComponent(o, new Fdp.Toolkit.Perception.Components.TargetMemory());
            s.Repo.Bus.PublishManaged(new AssignBehaviorEvent
            {
                Entity = o, BehaviorName = BehaviorNames.SpotForFire, Origin = BehaviorOrigin.Superior,
                JsonParams = System.Text.Json.JsonSerializer.Serialize(new Hrot.AI.Behaviors.Orders.SpotForFireOrder
                {
                    Battery = new Fdp.Toolkit.Replication.EntityRef(4242), MaxMetres = maxMetres,
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed),
            });
            return o;
        }

        /// <summary>Something the spotter has SEEN at <paramref name="at"/> (identified, in his memory).</summary>
        private static Entity Seen(Squad s, Entity spotter, Vector3 at, bool vehicle = false, Fdp.Core.ForceId force = Fdp.Core.ForceId.Friend)
        {
            if (vehicle && !s.Repo.IsComponentTypeRegistered<global::CarKinem.Core.VehicleState>()) s.Repo.RegisterComponent<global::CarKinem.Core.VehicleState>();
            var e = s.Repo.CreateEntity();
            s.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(e, new Fdp.Core.EntityInfo { ForceId = force });
            if (vehicle) s.Repo.AddComponent(e, new global::CarKinem.Core.VehicleState());
            ref var mem = ref s.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(spotter);
            Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)e.PackedValue, at.X, at.Y, 1f, Fdp.Toolkit.Perception.PerceptionClock.Now(s.Repo));
            return e;
        }

        /// <summary>⭐⭐ <c>CE-2308</c> SP-2 — what the spotter picks, from his memory: three men together beat a lone vehicle, which beats a
        /// lone man; a NEUTRAL crowd, and anyone beyond his 1500 m, are never picked. ✅ Red-proofs: the group score dropped ⇒ the vehicle ·
        /// the vehicle weight dropped ⇒ the lone man ties it (the first wins) · the neutral test dropped ⇒ the crowd · the range dropped ⇒ the
        /// far platoon.</summary>
        [Fact]
        public void CE2308_FireTargets_PickTheBiggestGroupHeSees_AVehicleCountsDouble_NeverANeutralOrBeyondRange()
        {
            var s = Battery(new Vector3(0f, 0f, 0f));
            var spotter = Spotter(s, new Vector3(5000f, -1000f, 0f));
            var man = Seen(s, spotter, new Vector3(4800f, -600f, 0f));
            var truck = Seen(s, spotter, new Vector3(5300f, -600f, 0f), vehicle: true);
            Assert.Equal(truck, Hrot.AI.Behaviors.Brains.FireTargets.Pick(s.Repo, spotter, 1500f, out _));
            for (int i = 0; i < 5; i++) Seen(s, spotter, new Vector3(5000f + i, -400f, 0f), force: Fdp.Core.ForceId.Neutral);   // a crowd
            for (int i = 0; i < 6; i++) Seen(s, spotter, new Vector3(5000f + i, 900f, 0f));                                     // 1.9 km off
            Assert.Equal(truck, Hrot.AI.Behaviors.Brains.FireTargets.Pick(s.Repo, spotter, 1500f, out _));
            var a = Seen(s, spotter, new Vector3(4700f, -300f, 0f));
            Seen(s, spotter, new Vector3(4710f, -305f, 0f));
            Seen(s, spotter, new Vector3(4705f, -290f, 0f));
            var pick = Hrot.AI.Behaviors.Brains.FireTargets.Pick(s.Repo, spotter, 1500f, out var at);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(4705f, -298f)) < 15f, $"the group, picked at {at}");
            Assert.NotEqual(man, pick);
        }

        /// <summary>⭐⭐ <c>CE-2308</c> SP-1, SP-3, SP-4 — the spotter sees a squad and calls an ADJUSTING round on it (the IF-3 mission, within
        /// the map's 150 m); seeing no round he is lost, rests 30 s — no call in that time — and then calls again. ✅ Red-proofs: the rest
        /// dropped ⇒ the second call comes at once · the loop dropped (Success/Failure passed up) ⇒ no second call.</summary>
        [Fact]
        public void CE2308_TheSpotter_CallsFireOnWhatHeSees_RestsAfterTheMission_AndCallsAgain()
        {
            var s = Battery(new Vector3(0f, 0f, 0f));
            var spotter = Spotter(s, new Vector3(5000f, -1500f, 0f));
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Empty(Calls(s));                                                                   // nothing seen: nothing called
            for (int i = 0; i < 3; i++) Seen(s, spotter, new Vector3(5000f + i * 5f, 0f, 0f));
            for (int i = 0; i < 3; i++) s.Tick();
            var first = Assert.Single(Calls(s));
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionMethod.Adjust, first.Order.Method);
            Assert.InRange(Vector2.Distance(new Vector2(first.At.X, first.At.Y), new Vector2(5005f, 0f)), 0f, 151f);

            s.Pause(Hrot.AI.Behaviors.Brains.PersonObserveFireBehavior.BurstWaitSeconds + 1.0);       // no round seen: lost
            for (int i = 0; i < 3; i++) s.Tick();
            s.Pause(10.0);
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Single(Calls(s));                                                                  // resting
            s.Pause(Hrot.AI.Behaviors.Brains.SpotForFireBehavior.DefaultRestSeconds);
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.Equal(2, Calls(s).Count);
            Assert.Equal(Hrot.AI.Behaviors.Orders.FireMissionMethod.Adjust, Calls(s)[^1].Order.Method);
        }

        /// <summary>⭐⭐ <c>CE-4032</c> (SP-5 amended, R-2068) — the spotter SAYS danger close when a man of his own side stands within the
        /// battery's 600 m of his target (an ambush: the fire team 60 m off the convoy), and does not when none does. 📌 Live on
        /// <c>uc-urban-battle</c> every mission was refused "danger close" and no round fell in 589 s. ✅ Red-proof: the declaration dropped
        /// ⇒ the first call carries no danger close.</summary>
        [Fact]
        public void CE4032_TheSpotter_SaysDangerClose_WhenHisOwnSideIsWithin600mOfTheTarget()
        {
            var s = Battery(new Vector3(0f, 0f, 0f));
            var spotter = Spotter(s, new Vector3(5000f, -1500f, 0f));
            for (int i = 0; i < 3; i++) Seen(s, spotter, new Vector3(5000f + i * 5f, 0f, 0f));
            for (int i = 0; i < 3; i++) s.Tick();
            Assert.False(Assert.Single(Calls(s)).Order.DangerClose);   // nobody of his near it

            var t = Battery(new Vector3(0f, 0f, 0f));
            var spotter2 = Spotter(t, new Vector3(5000f, -1500f, 0f));
            var team = t.Repo.CreateEntity();                            // his fire team, 60 m off the target
            t.Repo.AddComponent(team, new SimTransform { Position = new Vector3(5060f, 0f, 0f), Rotation = Quaternion.Identity });
            t.Repo.AddComponent(team, new Fdp.Core.EntityInfo { ForceId = Fdp.Core.ForceId.Hostile });
            for (int i = 0; i < 3; i++) Seen(t, spotter2, new Vector3(5000f + i * 5f, 0f, 0f));
            for (int i = 0; i < 3; i++) t.Tick();
            Assert.True(Assert.Single(Calls(t)).Order.DangerClose);
        }

        /// <summary>⭐ <c>CE-2176</c> IF-3 — <c>DetonationMemorySystem</c> keeps each burst the node sees (where, whose); the bracket reads
        /// them. 🔴 Red-proof: an empty system ⇒ count 0 ⇒ red.</summary>
        [Fact]
        public void CE2176_TheBurstMemory_RecordsEachDetonation()
        {
            var s = Battery(new Vector3(0f, 0f, 0f));
            s.Repo.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { Shooter = s.Members[0], HitX = 10f, HitY = 20f, HitZ = 1f, Ammo = 6029 });
            s.Tick();
            new Fdp.Toolkit.Combat.DetonationMemorySystem().Execute(s.Repo, 0.016f);
            Assert.Equal(1, Fdp.Toolkit.Combat.RecentDetonations.CountOf(s.Repo));
            Span<Fdp.Toolkit.Combat.RecentBurst> got = new Fdp.Toolkit.Combat.RecentBurst[4];
            Assert.Equal(1, Fdp.Toolkit.Combat.RecentDetonations.Since(s.Repo, -1.0, got));
            Assert.Equal(new Vector3(10f, 20f, 1f), got[0].At);
            Assert.Equal(s.Members[0], got[0].Shooter);
        }

        // ── CE-2284 U-1 — UrbanMovement: a platoon on foot along legs, the lead with its crossing drill, the others trailing it (§11b) ──

        private static SquadMarchParamsJsonDto MarchOf(Platoon p, Entity squad)
            => System.Text.Json.JsonSerializer.Deserialize<SquadMarchParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(squad) && o.IntentId == BehaviorNames.SquadMarch).JsonParams,
                Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);

        private static Platoon OnTheMove(string legs = "[[0,100,0],[100,100,0]]")
        {
            var p = new Platoon(squads: 3);
            p.S.Teleport(p.Alpha, Vector3.Zero);
            p.S.Teleport(p.Bravo, new Vector3(0f, -30f, 0f));
            p.S.Teleport(p.Charlie, new Vector3(0f, -60f, 0f));
            p.S.Order("{\"Legs\":" + legs + ",\"Spacing\":30}", BehaviorNames.UrbanMovement);
            p.Ticks(6);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            return p;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2284</c> U-1 (UM-2…UM-5) — the first squad leads to each leg's end WITH its crossing drill; the others march in file
        /// to the route point 30 m × k behind where the lead stands, re-ordered only when that point moved ≥ 10 m; the lead within 8 m of a
        /// leg's end takes the next; after the last leg the task succeeds once every squad stands at its point. ✅ Red-proofs: the followers
        /// ordered to the lead's own point ⇒ Bravo's march is not 30 m behind; the ≥ 10 m guard dropped ⇒ a new order every metre the lead
        /// walks; the leg never advancing ⇒ the lead is never sent down the second leg.
        /// </summary>
        [Fact]
        public void CE2284_UrbanMovement_TheLeadMarchesLegByLeg_TheOthersTrailItOnTheRoute_DoneAtTheEnd()
        {
            var p = OnTheMove();
            Assert.Equal(BehaviorNames.UrbanMovement, p.S.TaskName);
            var lead = MarchOf(p, p.Alpha);
            Assert.Equal((new Vector3(0f, 100f, 0f), true, 0), ((Vector3)lead.Objective, lead.DangerAreas, lead.Shape));
            Assert.False(MarchOf(p, p.Bravo).DangerAreas);
            Assert.Equal<Vector3>(Vector3.Zero, MarchOf(p, p.Bravo).Objective);   // the lead has not moved on yet: the route's start

            p.S.Teleport(p.Alpha, new Vector3(1f, 50f, 0f));
            p.Ticks(3);
            Assert.InRange(Vector3.Distance(MarchOf(p, p.Bravo).Objective, new Vector3(0f, 20f, 0f)), 0f, 0.01f);   // 30 m behind him
            Assert.Equal<Vector3>(Vector3.Zero, MarchOf(p, p.Charlie).Objective);                                           // 60 m behind: the start
            int bravoOrders = p.OrdersTo(p.Bravo, BehaviorNames.SquadMarch);
            p.S.Teleport(p.Alpha, new Vector3(1f, 55f, 0f));
            p.Ticks(3);
            Assert.Equal(bravoOrders, p.OrdersTo(p.Bravo, BehaviorNames.SquadMarch));                                // moved 5 m: kept

            p.S.Teleport(p.Alpha, new Vector3(0f, 95f, 0f));
            p.Ticks(3);
            Assert.Equal<Vector3>(new Vector3(100f, 100f, 0f), MarchOf(p, p.Alpha).Objective);                                // the next leg
            Assert.True(MarchOf(p, p.Alpha).DangerAreas);

            p.S.Teleport(p.Alpha, new Vector3(100f, 100f, 0f));
            p.Ticks(3);
            Assert.False(p.S.Finished(out _), "the others are not at their points yet");
            p.S.Teleport(p.Bravo, new Vector3(70f, 100f, 0f));
            p.S.Teleport(p.Charlie, new Vector3(40f, 100f, 0f));
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 6 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>
        /// ⭐ <c>CE-2284</c> U-1 (UM-6, UM-7) — a squad in its OWN reaction is never ordered and is ordered when it ends; a platoon reaction
        /// (the SOP's hold on a reported enemy) pauses the task, and when it ends the task picks up at its leg and orders every squad again —
        /// the hold dropped their marches. ✅ Red-proof: orders kept on "given once" (not this run's LAST order) ⇒ after the hold nobody is
        /// re-ordered.
        /// </summary>
        [Fact]
        public void CE2284_UrbanMovement_ASquadInItsOwnReactionIsLeftAlone_AndAfterThePlatoonHoldEverySquadIsOrderedAgain()
        {
            var p = OnTheMove();
            p.S.StartSop("BasicPlatoonSop");
            Reacting(p.S, p.Bravo, BehaviorNames.ReactToContact);
            int before = p.OrdersTo(p.Bravo, BehaviorNames.SquadMarch);
            p.S.Teleport(p.Alpha, new Vector3(1f, 60f, 0f));
            p.Ticks(3);
            Assert.Equal(before, p.OrdersTo(p.Bravo, BehaviorNames.SquadMarch));                                     // it fights: left alone
            Reacting(p.S, p.Bravo, null);
            p.Ticks(3);
            Assert.Equal(before + 1, p.OrdersTo(p.Bravo, BehaviorNames.SquadMarch));                                 // its fight ended

            int alpha = p.OrdersTo(p.Alpha, BehaviorNames.SquadMarch), charlie = p.OrdersTo(p.Charlie, BehaviorNames.SquadMarch);
            p.ReportSpot(p.Charlie, new Vector3(30f, 120f, 0f), 3);
            p.Ticks(SopReactionFrames);   // E-3 (CE-4509) ① — production frame order: the report edge wakes the platoon SOP for one frame, before RecentSenses holds it; its 0.2 s cadence catches it (see SopReactionFrames)
            Assert.Equal(BehaviorNames.PlatoonHold, p.S.TaskName);
            p.S.Pause(31);   // the spot goes stale: the hold ends
            p.Ticks(15);
            Assert.Equal(BehaviorNames.UrbanMovement, p.S.TaskName);
            Assert.Equal((alpha + 1, charlie + 1), (p.OrdersTo(p.Alpha, BehaviorNames.SquadMarch), p.OrdersTo(p.Charlie, BehaviorNames.SquadMarch)));
            Assert.Equal<Vector3>(new Vector3(0f, 100f, 0f), MarchOf(p, p.Alpha).Objective);                                  // the same leg
        }

        /// <summary>
        /// ⭐ <c>CE-2284</c> U-1 (UM-4, as built) — a follower whose point lies round a corner of the route marches to the CORNER first, then
        /// on: 📐 live (pc-urban-move) a follower sent straight to its point cut across the block. One whose point is before the corner goes
        /// straight to it. ✅ Red-proof: the corner skipped ⇒ Bravo is sent across the block to (10,100).
        /// </summary>
        [Fact]
        public void CE2284_UrbanMovement_AFollowerWalksTheRouteRoundACorner_NotAcrossTheBlock()
        {
            var p = OnTheMove();
            p.S.Teleport(p.Alpha, new Vector3(0f, 95f, 0f));
            p.Ticks(3);
            p.S.Teleport(p.Alpha, new Vector3(40f, 100f, 0f));   // round the corner, 40 m down the second leg
            p.S.Teleport(p.Bravo, new Vector3(0f, 40f, 0f));
            p.S.Teleport(p.Charlie, new Vector3(0f, -20f, 0f));
            p.Ticks(5);
            Assert.Equal<Vector3>(new Vector3(0f, 100f, 0f), MarchOf(p, p.Bravo).Objective);                                  // its point (10,100): the corner first
            Assert.InRange(Vector3.Distance(MarchOf(p, p.Charlie).Objective, new Vector3(0f, 80f, 0f)), 0f, 0.01f);   // its point is before the corner
            p.S.Teleport(p.Bravo, new Vector3(0f, 99f, 0f));
            p.Ticks(5);
            Assert.InRange(Vector3.Distance(MarchOf(p, p.Bravo).Objective, new Vector3(10f, 100f, 0f)), 0f, 0.01f);   // at the corner: on to it
        }

        /// <summary>
        /// ⭐ <c>CE-2284</c> U-1 (UM-4, as built `2026-10-22`) — a follower's progress is its FRONT man: in file, its point man at the corner
        /// and the rest 18 m back, it has passed the corner and marches on to its point. 📐 Live (pc-urban-move) by the centre the corner stayed
        /// ahead, the order counted as given, and the squad stood there. ✅ Red-proof: measured by the centre ⇒ sent to the corner again.
        /// </summary>
        [Fact]
        public void CE2284_UrbanMovement_AFollowerInFile_IsMeasuredByItsFrontMan()
        {
            var p = OnTheMove();
            p.S.Teleport(p.Alpha, new Vector3(0f, 95f, 0f));
            p.Ticks(3);
            p.S.Teleport(p.Alpha, new Vector3(40f, 100f, 0f));
            var men = MakeSquad(p.S, 1, 4, 100f);
            float[] ys = { 99f, 81f, 80f, 79f };
            for (int k = 0; k < men.Length; k++) p.S.Repo.GetComponentRW<SimTransform>(men[k]).Position = new Vector3(0f, ys[k], 0f);
            p.Ticks(5);
            Assert.InRange(Vector3.Distance(MarchOf(p, p.Bravo).Objective, new Vector3(10f, 100f, 0f)), 0f, 0.01f);
        }

        /// <summary>⭐ <c>CE-2284</c> U-1 (UM-2) — the lead squad wiped out: the next live squad leads, with the crossing drill, to the same
        /// leg's end. ✅ Red-proof: the lead fixed at slot 0 ⇒ nobody leads.</summary>
        [Fact]
        public void CE2284_UrbanMovement_TheLeadWipedOut_TheNextSquadLeads()
        {
            var p = OnTheMove();
            p.S.Teleport(p.Alpha, new Vector3(0f, 40f, 0f));
            p.Ticks(3);
            Down(p.S, p.Alpha, 0f);
            p.S.Repo.DestroyEntity(p.Alpha);
            p.Ticks(3);
            var lead = MarchOf(p, p.Bravo);
            Assert.Equal((new Vector3(0f, 100f, 0f), true), ((Vector3)lead.Objective, lead.DangerAreas));
        }

        // ── CE-2284 U-2 — fired on from a building on the move: clear it (the attack play's preset) or bypass (DA-18, UM-10…UM-13) ──

        private static void FiredOnFromABuilding(Platoon p, Entity squad, Vector3 source)
        {
            p.S.Repo.Bus.Publish(new Fdp.Toolkit.Perception.Events.SensorChangedEvent { Unit = squad, What = Fdp.Toolkit.Perception.Events.SensorChange.FiredOnFromStructure });
            p.Report(squad, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Contact, At = source, Count = 1,
                Size = Fdp.Toolkit.Squad.Command.ElementSize.Individual, Activity = Fdp.Toolkit.Squad.Command.ElementActivity.Firing,
            });
        }

        private static Fdp.Toolkit.Perception.Survey.WorldSurveyPayload HouseAt(Vector3 c)
        {
            var a = new Fdp.Toolkit.Perception.Survey.WorldSurveyPayload { Kind = Fdp.Toolkit.Perception.Survey.WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new Fdp.Toolkit.Perception.Survey.SurveyBuilding { Building = 7, CentreX = c.X, CentreY = c.Y });
            a.Rooms.Add(new Fdp.Toolkit.Perception.Survey.SurveyRoom
                { Building = 7, Index = 0, Indoors = true, Corners = new[] { c.X - 5f, c.Y - 5f, c.X + 5f, c.Y - 5f, c.X + 5f, c.Y + 5f, c.X - 5f, c.Y + 5f } });
            return a;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2284</c> U-2 (UM-10, UM-12, UM-7) — moving, Bravo is fired on from a house 20 m off the route: the platoon SOP reacts with
        /// <c>ReactToFireFromBuilding</c> (the task pauses); Bravo — the squad fired on — supports from where it stands, Alpha bounds to the
        /// flank and on its Set clears the house; the house clear and every squad Set, the reaction ends and the movement resumes, every squad
        /// ordered again. ✅ Red-proofs: the reporter not made the support ⇒ Bravo is sent off to the stand-off point; the row missing ⇒ no
        /// reaction.
        /// </summary>
        [Fact]
        public void CE2284_FiredOnFromABuildingNearTheRoute_ThePlatoonClearsIt_ThenMovesOn()
        {
            var p = OnTheMove();
            p.S.StartSop("BasicPlatoonSop");
            p.S.Teleport(p.Alpha, new Vector3(0f, 40f, 0f));
            p.S.Teleport(p.Bravo, new Vector3(0f, 10f, 0f));
            p.S.Teleport(p.Charlie, new Vector3(0f, -20f, 0f));
            p.Ticks(3);
            var house = new Vector3(20f, 60f, 0f);
            p.S.Surveys[PlatoonAttackBehavior.AreaSite] = HouseAt(house);
            FiredOnFromABuilding(p, p.Bravo, house);
            p.Ticks(SopReactionFrames + 4);   // E-3 (CE-4509) — the fired-on edge raised from the round (+1), the platoon task, its support order (+2), then the flank order (+1) — 📐 10 frames measured
            Assert.Equal(BehaviorNames.ReactToFireFromBuilding, p.S.TaskName);
            var support = System.Text.Json.JsonSerializer.Deserialize<SupportByFireParamsJsonDto>(   // ⭐ CE-2436 AU-1 — the squad fired on SUPPORTS BY FIRE
                p.S.Orders.Last(o => o.Entity.Equals(p.Bravo)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(BehaviorNames.SupportByFire, p.S.Orders.Last(o => o.Entity.Equals(p.Bravo)).IntentId);
            Assert.InRange(Vector3.Distance(support.Position, new Vector3(0f, 10f, 0f)), 0f, 0.5f);                 // where it stands
            Assert.Equal(BehaviorNames.FireAndMovement, p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).IntentId);   // to the flank — AU-2 (A-7): fired on, so in contact

            p.ReportSet(p.Alpha);
            p.Ticks(5);
            Assert.Equal(BehaviorNames.ClearBuilding, p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).IntentId);
            Assert.Contains("20", p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams);

            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
                { Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.BuildingClear });
            int alpha = p.OrdersTo(p.Alpha, BehaviorNames.SquadMarch);
            bool Consolidating() => new[] { p.Alpha, p.Bravo, p.Charlie }.All(sq =>
                p.S.Orders.Last(o => o.Entity.Equals(sq)).IntentId == BehaviorNames.SquadDefend
                && System.Text.Json.JsonSerializer.Deserialize<SquadDefendParamsJsonDto>(p.S.Orders.Last(o => o.Entity.Equals(sq)).JsonParams,
                       Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed).Position.Local.Equals((Fdp.Core.WorldPoint)house));
            for (int i = 0; i < 60 && !Consolidating(); i++) p.Tick();
            Assert.True(Consolidating(), "the house clear: every squad consolidates round it");
            foreach (var sq in new[] { p.Alpha, p.Bravo, p.Charlie }) p.ReportSet(sq);
            for (int i = 0; i < 60 && p.S.TaskName != BehaviorNames.UrbanMovement; i++) p.Tick();
            Assert.Equal(BehaviorNames.UrbanMovement, p.S.TaskName);                                                 // the movement resumes
            p.Ticks(15);
            Assert.True(p.OrdersTo(p.Alpha, BehaviorNames.SquadMarch) > alpha, $"the lead is ordered on again; Alpha's orders: {string.Join(" ", p.S.Orders.Where(o => o.Entity.Equals(p.Alpha)).Select(o => o.IntentId))}; Charlie's: {string.Join(" ", p.S.Orders.Where(o => o.Entity.Equals(p.Charlie)).Select(o => o.IntentId))}");
        }

        /// <summary>
        /// ⭐ <c>CE-2284</c> U-2 (UM-11, UM-13; DA-18) — fire from a house 120 m off the route: a Regular platoon BYPASSES it — no reaction, the
        /// movement goes on; a Militia platoon assaults it all the same. ✅ Red-proof: the route distance ignored ⇒ the Regular platoon reacts.
        /// </summary>
        [Fact]
        public void CE2284_FiredOnFromABuildingFarOffTheRoute_ARegularPlatoonBypassesIt_AMilitiaOneClearsIt()
        {
            foreach (var (militia, reacts) in new[] { (false, false), (true, true) })
            {
                var p = OnTheMove();
                if (militia)
                    p.S.Repo.AddComponent(p.S.Commander, new Fdp.Toolkit.Behavior.Components.CombatProficiency
                        { Authored = Fdp.Toolkit.Behavior.Components.ProficiencyOf.Militia, Set = Fdp.Toolkit.Behavior.Components.CombatProficiency.AuthoredSet });
                p.S.StartSop("BasicPlatoonSop");
                p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
                FiredOnFromABuilding(p, p.Bravo, new Vector3(120f, 30f, 0f));
                p.Ticks(SopReactionFrames);   // E-3 (CE-4509) ① — production frame order: the sense edge wakes the platoon SOP for one frame, before RecentSenses holds it; its 0.2 s cadence catches it (see SopReactionFrames)
                Assert.Equal(reacts ? BehaviorNames.ReactToFireFromBuilding : BehaviorNames.UrbanMovement, p.S.TaskName);
            }
        }

        // ── CE-2347 (R-2069) — PlatoonConvoy: ride, halt on contact, secure when quiet, remount, carry on (Defend & Attack §11a) ─────────

        private static Entity ConvoyVehicle(Squad s, Vector3 at, int networkId, int passengerSeats, params Entity[] aboard)
        {
            var v = s.Repo.CreateEntity();
            s.Repo.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            s.Repo.AddComponent(v, new PassengerBuffer());
            s.Repo.AddComponent(v, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
            if (passengerSeats > 0)
            {
                var seats = new CarrierSeats { SeatCount = (byte)passengerSeats };
                for (int i = 0; i < passengerSeats; i++) seats.Roles[i] = SeatRole.Passenger;
                s.Repo.AddComponent(v, seats);
            }
            foreach (var m in aboard) Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.Repo, m, v));
            return v;
        }

        private static void ConvoyRoute(Squad s, int networkId, params Vector3[] points)
        {
            var route = s.Repo.CreateEntity();
            s.Repo.AddComponent(route, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
            var plan = new Hrot.Map.Common.Components.RoutePlan { IsLoop = false };
            plan = plan.WithWaypoints(w => { foreach (var at in points) w.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = at, TargetSpeed = 8f }); });
            s.Repo.SetManagedComponent(route, plan);
        }

        private static void Convoy(Platoon p) => p.S.Order("{\"Route\":9811,\"Speed\":8}", BehaviorNames.PlatoonConvoy);

        private static void Reacting(Squad s, Entity squad, string behaviour)
        {
            var state = new BehaviorState { ActiveBehaviorHash = behaviour == null ? 0 : BehaviorHash.FromName(behaviour), Origin = behaviour == null ? default : BehaviorOrigin.Reaction };
            if (s.Repo.HasComponent<BehaviorState>(squad)) s.Repo.SetComponent(squad, state); else s.Repo.AddComponent(squad, state);
        }

        /// <summary>⭐⭐ <c>CE-2347</c> (R-2069 DA-99…DA-103) — the whole cycle: the vehicles are put on the route and the riding squads are
        /// not ordered; a reported enemy starts the platoon SOP's hold (the task pauses) and no vehicle is stopped; when the hold ends the
        /// task picks up: the vehicle whose squad got out waits for it, the other drives on; the squad fighting its own drill is never
        /// ordered; quiet ⇒ only the dismounted squad secures at its vehicle and both vehicles wait; its Set ⇒ it boards its own vehicle;
        /// aboard ⇒ both vehicles back on the route; at the route's end the task succeeds. ✅ Red-proof: <c>CarriesDismounted</c> always
        /// true ⇒ the IFV stopped in contact. ⚠ <c>Quiet</c> ignoring <c>Engaged</c> stays GREEN (measured): CSecure's own
        /// <c>ContactAgain</c> sees the fighting squad and sends the task straight back before any order goes — a redundant guard.</summary>
        [Fact]
        public void CE2347_PlatoonConvoy_Rides_HaltsOnContact_SecuresWhenQuiet_RemountsAndCarriesOn()
        {
            var p = new Platoon();
            var apc = ConvoyVehicle(p.S, new Vector3(0f, 40f, 0f), 9001, 0, p.Alpha);
            var ifv = ConvoyVehicle(p.S, new Vector3(0f, 15f, 0f), 9002, 0, p.Bravo);
            ConvoyRoute(p.S, 9811, new Vector3(0f, 30f, 0f), new Vector3(0f, 380f, 0f));
            p.S.StartSop("BasicPlatoonSop");
            Convoy(p);
            p.Ticks(6);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal(BehaviorNames.PlatoonConvoy, p.S.TaskName);
            Assert.Equal((1, 1), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));
            Assert.Contains("9811", p.S.Orders.Last(o => o.Entity.Equals(apc)).JsonParams);
            // ⭐ CE-9012 (R-9008) — ONE road column: the first vehicle leads (rank 0, no lead), the second follows it at rank 1 on its path
            //   (🔴 red-proof: each its own FollowRoute ⇒ no PlatformConvoy orders ⇒ red)
            var leadOrder = p.S.Orders.Last(o => o.Entity.Equals(apc)).JsonParams;
            var followOrder = p.S.Orders.Last(o => o.Entity.Equals(ifv)).JsonParams;
            Assert.Contains("\"Rank\":0", leadOrder);
            Assert.Contains("\"Rank\":1", followOrder);
            Assert.Contains("9001", followOrder);
            p.Ticks(30);
            Assert.Equal((1, 1), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));   // it stands
            Assert.Equal(0, p.S.Orders.Count(o => o.Entity.Equals(p.Alpha) || o.Entity.Equals(p.Bravo)));                     // riders: none

            p.ReportSpot(p.Bravo, new Vector3(30f, 150f, 0f), 3);
            p.Ticks(SopReactionFrames);   // E-3 (CE-4509) ① — production frame order: the report edge wakes the platoon SOP for one frame, before RecentSenses holds it; its 0.2 s cadence catches it (see SopReactionFrames)
            Assert.Equal(BehaviorNames.PlatoonHold, p.S.TaskName);                                                          // the SOP's hold pauses it
            Assert.Equal((0, 0), (p.OrdersTo(apc, "Order.Hold"), p.OrdersTo(ifv, "Order.Hold")));                           // the vehicles drive on

            Embarkation.Disembark(p.S.Repo, p.Alpha);                                                                      // its SOP got it out
            Reacting(p.S, p.Alpha, BehaviorNames.ReactToContact);                                                          // and it fights
            p.Ticks(3);
            p.S.Pause(PlatoonConvoyBehavior.DefaultClearSeconds + 1);
            p.Ticks(15);
            Assert.Equal(BehaviorNames.PlatoonConvoy, p.S.TaskName);                                                        // the hold ended: on
            Assert.Equal((1, 0), (p.OrdersTo(apc, "Order.Hold"), p.OrdersTo(ifv, "Order.Hold")));                           // Alpha's vehicle waits,
                                                                                                                            // and no secure yet
            Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend));                                                // still fighting

            Reacting(p.S, p.Alpha, null);                                                                                  // its fight ended
            p.Ticks(3);
            Assert.Equal((1, 0), (p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend), p.OrdersTo(p.Bravo, BehaviorNames.SquadDefend)));
            Assert.Equal((1, 1), (p.OrdersTo(apc, "Order.Hold"), p.OrdersTo(ifv, "Order.Hold")));                           // secure: all wait
            var defend = System.Text.Json.JsonSerializer.Deserialize<SquadDefendParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal<Vector3>(new Vector3(0f, 40f, 0f), defend.Position);                                                        // at its vehicle

            p.ReportSet(p.Alpha);
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark));
            Assert.Contains("9001", p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams);
            Assert.Equal((1, 1), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));   // not yet

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(p.S.Repo, p.Alpha, apc));
            p.Ticks(3);
            Assert.Equal((2, 2), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));   // carry on

            p.S.Repo.GetComponentRW<SimTransform>(apc).Position = new Vector3(0f, 375f, 0f);
            Fbt.NodeStatus? result = null;
            for (int i = 0; i < 6 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Null(result);                                                                                          // the IFV is not there
            p.S.Repo.GetComponentRW<SimTransform>(ifv).Position = new Vector3(2f, 370f, 0f);
            for (int i = 0; i < 6 && result == null; i++) { p.Tick(); if (p.S.Finished(out var r)) result = r; }
            Assert.Equal(Fbt.NodeStatus.Success, result);
        }

        /// <summary>⭐ <c>CE-7006</c> (R-7010; City Battle §11 C-5) — in contact, the carrier whose squad got out stays for it: an ARMED one
        /// (its known type carries a weapon mount) fights from cover there, an unarmed one holds; quiet ⇒ both hold for the secure.
        /// ✅ Red-proof: the armed check dropped (always Hold) ⇒ the IFV is never ordered to fight.</summary>
        [Fact]
        public void CE7006_PlatoonConvoy_InContact_AnArmedCarrierFightsFromCoverOverItsDismountedSquad_AnUnarmedOneHolds()
        {
            const int Truck = 9701, Ifv = 9702;
            var p = new Platoon();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            db.Register(new Fdp.Interfaces.TkbTemplate("truck", Truck));
            var armed = new Fdp.Interfaces.TkbTemplate("ifv", Ifv);
            armed.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { InitialAmmunition = 100 } } });
            db.Register(armed);
            p.S.Repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!p.S.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) p.S.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var truck = ConvoyVehicle(p.S, new Vector3(0f, 40f, 0f), 9001, 0, p.Alpha);
            var ifv = ConvoyVehicle(p.S, new Vector3(0f, 15f, 0f), 9002, 0, p.Bravo);
            p.S.Repo.AddComponent(truck, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Truck });
            p.S.Repo.AddComponent(ifv, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Ifv });
            ConvoyRoute(p.S, 9811, new Vector3(0f, 30f, 0f), new Vector3(0f, 380f, 0f));
            p.S.StartSop("BasicPlatoonSop");
            Convoy(p);
            p.Ticks(6);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Assert.Equal((1, 1), (p.OrdersTo(truck, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));

            p.ReportSpot(p.Bravo, new Vector3(30f, 150f, 0f), 3);
            p.Ticks(SopReactionFrames);
            Embarkation.Disembark(p.S.Repo, p.Alpha);
            Embarkation.Disembark(p.S.Repo, p.Bravo);
            Reacting(p.S, p.Alpha, BehaviorNames.ReactToContact);
            Reacting(p.S, p.Bravo, BehaviorNames.ReactToContact);
            p.Ticks(3);
            p.S.Pause(PlatoonConvoyBehavior.DefaultClearSeconds + 1);
            p.Ticks(15);
            Assert.Equal(BehaviorNames.PlatoonConvoy, p.S.TaskName);
            Assert.Equal((0, 1), (p.OrdersTo(truck, BehaviorNames.VehicleFightFromCover), p.OrdersTo(ifv, BehaviorNames.VehicleFightFromCover)));
            Assert.Equal((1, 0), (p.OrdersTo(truck, "Order.Hold"), p.OrdersTo(ifv, "Order.Hold")));
            p.Ticks(10);
            Assert.Equal(1, p.OrdersTo(ifv, BehaviorNames.VehicleFightFromCover));                                         // it stands: not re-sent

            Reacting(p.S, p.Alpha, null);
            Reacting(p.S, p.Bravo, null);
            p.Ticks(3);
            Assert.Equal((1, 1), (p.OrdersTo(truck, "Order.Hold"), p.OrdersTo(ifv, "Order.Hold")));                         // secure: both hold
        }

        /// <summary>⭐ <c>CE-2354</c> (DA-102 / DA-103) — nobody aboard after <see cref="PlatoonConvoyBehavior.RemountTimeoutSeconds"/>: the
        /// squads follow on foot AND the vehicles that can move carry on along the route. 📌 Live on <c>uc-urban-battle</c> both squads went
        /// on foot and the APC and IFV stood on Hold for good — a vehicle was ordered only through a slot still riding it. ✅ Red-proof: the
        /// on-foot slot skipped in <c>KeepVehicle</c> again ⇒ no second FollowRoute.</summary>
        [Fact]
        public void CE2354_PlatoonConvoy_NobodyAboardInTime_TheSquadsFollowOnFoot_AndTheVehiclesCarryOn()
        {
            var p = new Platoon();
            var apc = ConvoyVehicle(p.S, new Vector3(0f, 40f, 0f), 9001, 0, p.Alpha);
            var ifv = ConvoyVehicle(p.S, new Vector3(0f, 15f, 0f), 9002, 0, p.Bravo);
            ConvoyRoute(p.S, 9811, new Vector3(0f, 30f, 0f), new Vector3(0f, 380f, 0f));
            Convoy(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later
            Embarkation.Disembark(p.S.Repo, p.Alpha);
            Embarkation.Disembark(p.S.Repo, p.Bravo);
            p.Ticks(3);                                                                                                   // out, quiet: secure
            p.ReportSet(p.Alpha);
            p.ReportSet(p.Bravo);
            p.Ticks(3);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark), p.OrdersTo(p.Bravo, BehaviorNames.SquadEmbark)));
            Assert.Equal((1, 1), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));   // they wait

            p.S.Pause(PlatoonConvoyBehavior.RemountTimeoutSeconds + 1);                                                   // nobody boards
            p.Ticks(6);
            Assert.Equal((1, 1), (p.OrdersTo(p.Alpha, "Order.Move"), p.OrdersTo(p.Bravo, "Order.Move")));                  // on foot
            Assert.Equal((2, 2), (p.OrdersTo(apc, BehaviorNames.PlatformConvoy), p.OrdersTo(ifv, BehaviorNames.PlatformConvoy)));   // carry on
        }

        /// <summary>⭐ <c>CE-2347</c> (DA-102) — a vehicle that cannot move halts the convoy and is left at the remount: its squad boards the
        /// first vehicle that can move with seats for all its men; with none it follows on foot (an abstract Move to the route's end) and
        /// the others drive on. ✅ Red-proof: the seat count ignoring occupants ⇒ Alpha sent to the full IFV.</summary>
        [Theory]
        [InlineData(8, true)]
        [InlineData(1, false)]
        public void CE2347_PlatoonConvoy_AVehicleThatCannotMove_ItsSquadBoardsAnotherWithRoom_ElseFollowsOnFoot(int truckSeats, bool boards)
        {
            var p = new Platoon(squads: 3);
            var apc = ConvoyVehicle(p.S, new Vector3(0f, 40f, 0f), 9001, 0, p.Alpha);
            var ifv = ConvoyVehicle(p.S, new Vector3(0f, 15f, 0f), 9002, 1, p.Bravo);                                      // full
            var truck = ConvoyVehicle(p.S, new Vector3(0f, -10f, 0f), 9003, truckSeats, p.Charlie);
            ConvoyRoute(p.S, 9811, new Vector3(0f, 30f, 0f), new Vector3(0f, 380f, 0f));
            Convoy(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later

            p.S.Repo.AddComponent(apc, new ActorCapabilityState { Capabilities = ActorCapabilities.None });                // a mobility kill
            p.Ticks(8);
            Assert.Equal((1, 1), (p.OrdersTo(ifv, "Order.Hold"), p.OrdersTo(truck, "Order.Hold")));
            Assert.Equal(0, p.OrdersTo(apc, "Order.Hold"));                                                                // a wreck is not ordered
            if (boards)
            {
                Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark));
                Assert.Contains("9003", p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams);
                Embarkation.Disembark(p.S.Repo, p.Alpha);
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(p.S.Repo, p.Alpha, truck));
                p.Ticks(3);
                Assert.Equal(0, p.OrdersTo(p.Alpha, "Order.Move"));
            }
            else
            {
                Assert.Equal(0, p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark));
                Assert.Equal(1, p.OrdersTo(p.Alpha, "Order.Move"));                                                       // on foot
            }
            Assert.Equal((2, 2), (p.OrdersTo(ifv, BehaviorNames.PlatformConvoy), p.OrdersTo(truck, BehaviorNames.PlatformConvoy)));
            Assert.Equal(1, p.OrdersTo(apc, BehaviorNames.PlatformConvoy));
        }

        /// <summary>⭐ <c>CE-2347</c> (DA-102, the user's "carry their wounded") — at the remount a squad with a man down that nobody carries
        /// is first sent to bring him to its vehicle and KEEP him (<c>SquadRecover</c>, PutDown false — the embark drill seats a carried man
        /// first), then to board; a recovery the squad reports FAILED is tried again, one still under way is not re-sent. ✅ Red-proof:
        /// <c>Casualty</c> returning Null ⇒ SquadEmbark at once, the man left lying.</summary>
        [Fact]
        public void CE2347_PlatoonConvoy_AtTheRemount_TheSquadBringsItsWoundedFirst_ThenBoards()
        {
            var p = new Platoon();
            var down = p.S.Repo.CreateEntity();
            var rifleman = p.S.Repo.CreateEntity();
            foreach (var m in new[] { down, rifleman })
            {
                p.S.Repo.AddComponent(m, new SimTransform { Position = new Vector3(0f, 40f, 0f), Rotation = Quaternion.Identity });
                p.S.Repo.AddComponent(m, new UnitSubordinate { Commander = p.Alpha });
            }
            p.S.Repo.AddComponent(down, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 7001 });
            var roster = new UnitRoster();
            UnitRoster.Add(ref roster, down);
            UnitRoster.Add(ref roster, rifleman);
            p.S.Repo.AddComponent(p.Alpha, roster);
            p.S.Repo.AddComponent(p.Alpha, new UnitEntity());
            var apc = ConvoyVehicle(p.S, new Vector3(0f, 40f, 0f), 9001, 0, down, rifleman);
            ConvoyVehicle(p.S, new Vector3(0f, 15f, 0f), 9002, 0, p.Bravo);
            ConvoyRoute(p.S, 9811, new Vector3(0f, 30f, 0f), new Vector3(0f, 380f, 0f));
            Convoy(p);
            p.Ticks(4);   // E-3 (CE-4509) ① — production frame order: the order enters Input (ingress) one frame later

            Embarkation.Disembark(p.S.Repo, down);
            Embarkation.Disembark(p.S.Repo, rifleman);
            Down(p.S, down, 20f);
            p.Ticks(3);                                                                                                   // a man out: halt
            Assert.Equal(1, p.OrdersTo(apc, "Order.Hold"));
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadDefend));                                              // quiet at once: secure
            p.ReportSet(p.Alpha);
            p.Ticks(3);
            Assert.Equal((1, 0), (p.OrdersTo(p.Alpha, BehaviorNames.SquadRecover), p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark)));
            var recover = System.Text.Json.JsonSerializer.Deserialize<SquadRecoverParamsJsonDto>(
                p.S.Orders.Last(o => o.Entity.Equals(p.Alpha)).JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(7001L, recover.Casualty.Ref.NetworkId);
            Assert.False(recover.PutDown);
            Assert.Equal<Vector3>(new Vector3(0f, 40f, 0f), recover.To);
            p.Ticks(5);
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadRecover));                                             // not re-sent
            p.Report(p.Alpha, new Fdp.Toolkit.Squad.Command.CommandReport
            {
                Kind = Fdp.Toolkit.Squad.Command.ReportKind.Progress, Subtype = (byte)Fdp.Toolkit.Squad.Command.ProgressKind.TaskFailed,
            });
            p.Ticks(3);
            Assert.Equal(2, p.OrdersTo(p.Alpha, BehaviorNames.SquadRecover));                                             // it failed: again

            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(p.S.Repo, down, apc));                               // brought in
            p.Ticks(3);
            Assert.Equal(1, p.OrdersTo(p.Alpha, BehaviorNames.SquadEmbark));
            Assert.Equal(2, p.OrdersTo(p.Alpha, BehaviorNames.SquadRecover));
        }
    }
}

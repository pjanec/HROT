using System;
using System.Numerics;
using System.Linq;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Squad.Systems;
using Fdp.Toolkit.Squad.Command;
using Xunit;

namespace Fdp.Toolkits.Tests.Squad.Systems
{
    /// <summary>
    /// ⭐ <c>CE-454</c> W2 — the squad layer's frame driver.
    /// 📄 <c>docs/designs/group-maneuvers/DESIGN_Squad_Wiring.md</c> §3. (The through-the-real-pack proof is
    /// <c>CgfLogicPackTests.CE454_TheSquadLayerRunsThroughTheRealCgfPack</c>.)
    /// </summary>
    [Collection("FdpWorkerPool")]   // ⭐ F-11 — the per-squad rail resizes the pool and flips the system's switch
    public sealed class SquadCoordinationSystemTests : IDisposable
    {
        private readonly EntityRepository _repo = new();

        public SquadCoordinationSystemTests()
        {
            _repo.RegisterComponent<BehaviorState>();
            _repo.RegisterComponent<UnitRoster>();
            _repo.RegisterComponent<UnitSubordinate>();
            _repo.RegisterComponent<SquadCognitiveState>();
            _repo.RegisterComponent<SquadMemberSense>();   // ⭐ R-3039 S1 — the squad sense's memory, as HrotSharedComponentRegistry registers it
            _repo.RegisterComponent<SquadUnitSense>();
            _repo.RegisterComponent<TargetMemory>();
            _repo.RegisterComponent<SquadLeadership>();
            _repo.RegisterComponent<UnitEntity>();
            _repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _repo.RegisterComponent<SimTransform>();
            _repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();   // ⭐ CE-13110 — a stowed squad's ship is named by network id
            _repo.RegisterComponent<Fdp.Toolkit.Squad.Components.StowedAboard>();
        }

        public void Dispose() => _repo.Dispose();

        private Entity Squad(bool owned)
        {
            var commander = _repo.CreateEntity();
            _repo.AddComponent(commander, new BehaviorState());
            _repo.SetAuthority<BehaviorState>(commander, owned);
            _repo.AddComponent(commander, new UnitRoster());
            _repo.AddComponent(commander, default(SquadCognitiveState));
            var member = _repo.CreateEntity();
            _repo.AddComponent(member, new TargetMemory());
            _repo.AddComponent(member, new UnitSubordinate { Commander = commander });
            UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(commander), member);
            TargetMemory.AddOrUpdateTarget(ref _repo.GetComponentRW<TargetMemory>(member), 100L, 1f, 2f, 0.5f, tick: 1);
            return commander;
        }

        private int PoolCount(Entity commander) => _repo.GetComponentRO<SquadCognitiveState>(commander).Contacts.Count;

        /// <summary>⭐ Every commander's pool is merged from its members — the system, not a hand call.</summary>
        [Fact]
        public void Execute_MergesEveryCommandersPool()
        {
            var a = Squad(owned: true);
            var b = Squad(owned: true);

            new SquadCoordinationSystem().Execute(_repo, 0.016f);

            Assert.Equal(1, PoolCount(a));
            Assert.Equal(1, PoolCount(b));
        }

        /// <summary>⭐ The pack's execution gate: a commander this node does not own is left alone.
        /// ✅ Red-proof: build the query with <c>With&lt;BehaviorState&gt;</c> instead of <c>WithOwnedWhen</c> ⇒ red.</summary>
        [Fact]
        public void Execute_WithTheGate_SkipsACommanderThisNodeDoesNotOwn()
        {
            var owned  = Squad(owned: true);
            var remote = Squad(owned: false);

            new SquadCoordinationSystem(gateOnAuthority: true).Execute(_repo, 0.016f);

            Assert.Equal(1, PoolCount(owned));
            Assert.Equal(0, PoolCount(remote));
        }

        private SensorChangedEvent[] EdgesAfter(Action frame)
        {
            frame();
            _repo.Bus.SwapBuffers();
            return _repo.Bus.Read<SensorChangedEvent>().ToArray();
        }

        private Entity MemberOf(Entity commander) => _repo.GetComponentRO<UnitRoster>(commander).SubordinateEntities[0];

        /// <summary>⭐ <c>CE-2123</c> S2 — the merge that takes the pool from empty to a contact raises <c>SquadContact</c> on the
        /// commander, once; the merge that empties it raises <c>SquadAllClear</c>. ✅ Red-proof: drop the <c>PoolEdges</c> call ⇒ red.</summary>
        [Fact]
        public void CE2123_ThePoolCrossingZero_RaisesSquadContactThenSquadAllClear_OnTheCommander()
        {
            var commander = Squad(owned: true);
            var system = new SquadCoordinationSystem();

            var first = EdgesAfter(() => system.Execute(_repo, 0.016f));
            Assert.Equal(new[] { (commander, SensorChange.SquadContact) }, first.Select(e => (e.Unit, e.What)));

            _repo.Tick();
            var steady = EdgesAfter(() => system.Execute(_repo, 0.016f));
            Assert.Empty(steady);

            TargetMemory.Forget(ref _repo.GetComponentRW<TargetMemory>(MemberOf(commander)), 0);
            for (int i = 0; i < 6; i++) _repo.Tick();
            var cleared = EdgesAfter(() => system.Execute(_repo, 0.016f));
            Assert.Equal(new[] { (commander, SensorChange.SquadAllClear) }, cleared.Select(e => (e.Unit, e.What)));
        }

        /// <summary>⭐ <c>CE-2123</c> S2 — a member's Hit or NearMiss edge (last frame) raises <c>SquadUnderFire</c> on its commander;
        /// not the commander's own (CE-2125: it is body-less); a unit in no squad raises nothing.</summary>
        [Fact]
        public void CE2123_AMemberHitOrShotAt_RaisesSquadUnderFire_OnItsCommander()
        {
            var commander = Squad(owned: true);
            var system = new SquadCoordinationSystem();
            EdgesAfter(() => system.Execute(_repo, 0.016f));   // the first merge's SquadContact
            var loner = _repo.CreateEntity();

            _repo.Bus.Publish(new SensorChangedEvent { Unit = MemberOf(commander), What = SensorChange.Hit });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = MemberOf(commander), What = SensorChange.FirstThreat });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = commander, What = SensorChange.NearMiss });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = loner, What = SensorChange.Hit });
            _repo.Bus.SwapBuffers();
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f));

            // ⭐ CE-2125 (R-272) — the commander's OWN near miss is no longer the squad's: it is body-less, the leader is a member.
            Assert.Equal(new[] { (commander, SensorChange.SquadUnderFire) }, edges.Select(e => (e.Unit, e.What)));
        }

        /// <summary>⭐ <c>CE-7029</c> — a member's <c>AirThreat</c> edge is his squad's: re-raised on his commander as <c>AirThreat</c>, ONCE however
        /// many men sensed the drone; a man aboard a vehicle (the vehicle shelters) and a man in no squad raise nothing. ✅ Red-proof: the system not
        /// calling <c>SquadSensing.AirThreat</c> ⇒ no edge on the commander.</summary>
        [Fact]
        public void CE7029_AMemberSensesADrone_ItsSquadDoes_Once()
        {
            var commander = Squad(owned: true);
            var second = _repo.CreateEntity();
            _repo.AddComponent(second, new TargetMemory());
            _repo.AddComponent(second, new UnitSubordinate { Commander = commander });
            UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(commander), second);
            var system = new SquadCoordinationSystem();
            EdgesAfter(() => system.Execute(_repo, 0.016f));   // the first merge's SquadContact
            var loner = _repo.CreateEntity();

            _repo.Bus.Publish(new SensorChangedEvent { Unit = MemberOf(commander), What = SensorChange.AirThreat });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = second, What = SensorChange.AirThreat });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = loner, What = SensorChange.AirThreat });
            _repo.Bus.SwapBuffers();
            Assert.Equal(new[] { (commander, SensorChange.AirThreat) },
                         EdgesAfter(() => system.Execute(_repo, 0.016f)).Where(e => e.Unit == commander || e.Unit == loner).Select(e => (e.Unit, e.What)));

            _repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            _repo.AddComponent(second, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
            _repo.Bus.Publish(new SensorChangedEvent { Unit = second, What = SensorChange.AirThreat });
            _repo.Bus.SwapBuffers();
            Assert.DoesNotContain(EdgesAfter(() => system.Execute(_repo, 0.016f)), e => e.Unit == commander && e.What == SensorChange.AirThreat);
        }

        /// <summary>⭐ <c>CE-1056</c> I-2d (Squad Tactics §5a) — a CARRIER's Hit or NearMiss edge raises <c>SquadUnderFire</c> on the
        /// commander of the members it carries, once per commander (an enclosed passenger is never hit itself, R-271); an empty
        /// carrier raises nothing.</summary>
        [Fact]
        public void CE1056_ACarrierUnderFire_PutsTheSquadItCarries_UnderFire_Once()
        {
            if (!_repo.IsComponentTypeRegistered<PassengerBuffer>()) _repo.RegisterComponent<PassengerBuffer>();
            if (!_repo.IsComponentTypeRegistered<IsEmbarkedTag>()) _repo.RegisterComponent<IsEmbarkedTag>();
            var commander = Squad(owned: true);
            var system = new SquadCoordinationSystem();
            EdgesAfter(() => system.Execute(_repo, 0.016f));   // the first merge's SquadContact
            var second = _repo.CreateEntity();
            _repo.AddComponent(second, new UnitSubordinate { Commander = commander });
            UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(commander), second);
            var roster = _repo.GetComponentRO<UnitRoster>(commander);
            var apc = _repo.CreateEntity();
            _repo.AddComponent(apc, new PassengerBuffer());
            var empty = _repo.CreateEntity();
            _repo.AddComponent(empty, new PassengerBuffer());
            for (int i = 0; i < roster.Count; i++)
                Fdp.Toolkit.Behavior.Embarkation.TryEmbark(_repo, roster.SubordinateEntities[i], apc);
            Assert.Equal(2, _repo.GetComponentRO<PassengerBuffer>(apc).Count);   // two members aboard ⇒ still ONE edge

            _repo.Bus.Publish(new SensorChangedEvent { Unit = apc, What = SensorChange.NearMiss });
            _repo.Bus.Publish(new SensorChangedEvent { Unit = empty, What = SensorChange.Hit });
            _repo.Bus.SwapBuffers();
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f));

            Assert.Equal(new[] { (commander, SensorChange.SquadUnderFire) }, edges.Select(e => (e.Unit, e.What)));
        }

        /// <summary>⭐ <c>CE-2123</c> S2 — with the pack's gate, a commander this node does not own gets no squad edge.</summary>
        [Fact]
        public void CE2123_WithTheGate_ACommanderThisNodeDoesNotOwn_GetsNoSquadEdges()
        {
            var remote = Squad(owned: false);
            var system = new SquadCoordinationSystem(gateOnAuthority: true);

            _repo.Bus.Publish(new SensorChangedEvent { Unit = MemberOf(remote), What = SensorChange.Hit });
            _repo.Bus.SwapBuffers();
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f));

            Assert.Empty(edges);
        }

        // ── CE-2125 — the leader soldier falls ────────────────────────────────

        private (Entity commander, Entity[] members) Designated(params TacticalDesignation[] designations)
        {
            var commander = _repo.CreateEntity();
            _repo.AddComponent(commander, new BehaviorState());
            _repo.AddComponent(commander, new UnitRoster());
            _repo.AddComponent(commander, default(SquadCognitiveState));
            _repo.AddComponent(commander, new UnitEntity { CommandDisruptionSeconds = 4f });
            var members = new Entity[designations.Length];
            for (int i = 0; i < designations.Length; i++)
            {
                var m = _repo.CreateEntity();
                _repo.AddComponent(m, new TargetMemory());
                _repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                _repo.AddComponent(m, new UnitSubordinate { Commander = commander, Designation = designations[i] });
                UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(commander), m);
                members[i] = m;
            }
            return (commander, members);
        }

        private void Kill(Entity m) => _repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(m).Current = 0f;
        private void At(double t) => _repo.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.016f, TimeScale = 1f });

        /// <summary>⭐ §7.2 L1–L3 — the leader falls ⇒ the first live TeamLeader (not the first member) takes over, the commander is silent
        /// for its type's lull, and ONE <c>SquadLeaderDown</c> is published on it. ✅ Red-proof: drop the <c>Succession</c> call ⇒ red.</summary>
        [Fact]
        public void CE2125_TheLeaderFalls_TheTeamLeaderTakesOver_TheCommanderFallsSilent_AndSaysSo()
        {
            var (commander, m) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Wingman, TacticalDesignation.TeamLeader);
            var system = new SquadCoordinationSystem();
            At(10); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Assert.Equal(m[0], _repo.GetComponentRO<SquadLeadership>(commander).Leader);

            Kill(m[0]);
            At(11);
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f));

            Assert.Contains((commander, SensorChange.SquadLeaderDown), edges.Select(e => (e.Unit, e.What)));
            var lead = _repo.GetComponentRO<SquadLeadership>(commander);
            Assert.Equal(m[2], lead.Leader);
            Assert.Equal(15d, lead.SilentUntil, 3);
            Assert.Equal(TacticalDesignation.SquadLeader, _repo.GetComponentRO<UnitSubordinate>(m[2]).Designation);
            Assert.Equal((ushort)TacticalDesignation.SquadLeader, _repo.GetComponentRO<UnitRoster>(commander).TacticalDesignations[2]);
            // ⭐ CE-3263 — the new designation is marked for the wire (his EntityInfo, descriptor 1). ✅ Red-proof: no mark ⇒ red.
            Assert.Contains(1L, ((Fdp.ModuleHost.Abstractions.ISimulationView)_repo)
                .GetManagedComponentRO<Fdp.Toolkit.Replication.Components.EgressPublicationState>(m[2]).DirtyDescriptors);

            At(12);
            Assert.DoesNotContain((commander, SensorChange.SquadLeaderDown), EdgesAfter(() => system.Execute(_repo, 0.016f)).Select(e => (e.Unit, e.What)));
        }

        /// <summary>A man DOWN: alive, under the type's incapacitated band (25 of 100 HP, band 0.3).</summary>
        private void Down(Entity m)
        {
            _repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            _repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(m).Current = 25f;
        }

        /// <summary>⭐ <c>CE-2152</c> C-c (R-2012 K6, Squad Tactics §7.5) — a leader who is DOWN (not dead) hands over exactly like a dead
        /// one, and a down man is never the one picked. ✅ Red-proof: <c>Succession</c> back on <c>CombatLife.IsAlive</c> ⇒ red.</summary>
        [Fact]
        public void CE2152_ADownLeader_HandsOverLikeADeadOne_AndADownManIsNeverPicked()
        {
            var (commander, m) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.TeamLeader, TacticalDesignation.Wingman);
            var system = new SquadCoordinationSystem();
            At(1); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Down(m[1]);                                   // the team leader is down first
            Down(m[0]);                                   // then the leader
            At(2);
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f)).Select(e => (e.Unit, e.What)).ToArray();

            Assert.Contains((commander, SensorChange.SquadLeaderDown), edges);
            Assert.Equal(m[2], _repo.GetComponentRO<SquadLeadership>(commander).Leader);   // not the down team leader
        }

        /// <summary>⭐ <c>CE-2152</c> C-c (R-2012 K1) — a man going down raises ONE <c>SquadMemberDown</c> on the commander, naming him;
        /// never again for him, once for the next man; a dead man is not "down". ✅ Red-proof: drop the <c>MemberDown</c> call ⇒ red.</summary>
        [Fact]
        public void CE2152_AManGoingDown_RaisesSquadMemberDown_OnceForHim_OnTheCommander()
        {
            var (commander, m) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Wingman, TacticalDesignation.Wingman);
            var system = new SquadCoordinationSystem();
            At(1); EdgesAfter(() => system.Execute(_repo, 0.016f));

            Down(m[1]);
            At(2);
            var first = EdgesAfter(() => system.Execute(_repo, 0.016f)).Where(e => e.What == SensorChange.SquadMemberDown).ToArray();
            Assert.Equal(commander, Assert.Single(first).Unit);
            Assert.Equal(m[1], first[0].Target);

            At(3);
            Assert.DoesNotContain(EdgesAfter(() => system.Execute(_repo, 0.016f)), e => e.What == SensorChange.SquadMemberDown);

            Kill(m[2]);                                   // dead is not down
            Down(m[2]);
            Kill(m[2]);
            At(4);
            Assert.DoesNotContain(EdgesAfter(() => system.Execute(_repo, 0.016f)), e => e.What == SensorChange.SquadMemberDown);
        }

        /// <summary>⭐ <c>CE-2152</c> R-e — a man who is DOWN bleeds, and each drop of his health is a <c>Hit</c> edge: his own hits must not
        /// keep the squad "under fire" (📐 measured live: the bleeding casualty kept it so for as long as he lived). A hit on a man still in
        /// the fight does. 🔴 Red before: every Hit raised <c>SquadUnderFire</c>.</summary>
        [Fact]
        public void CE2152_ADownMansBleeding_DoesNotPutTheSquadUnderFire_AHitOnAFightingManDoes()
        {
            var (commander, m) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Wingman, TacticalDesignation.Wingman);
            var system = new SquadCoordinationSystem();
            At(1); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Down(m[1]);
            At(2); EdgesAfter(() => system.Execute(_repo, 0.016f));

            _repo.Bus.Publish(new SensorChangedEvent { Unit = m[1], What = SensorChange.Hit });   // he bleeds
            _repo.Bus.SwapBuffers();
            At(3);
            Assert.DoesNotContain(EdgesAfter(() => system.Execute(_repo, 0.016f)), e => e.What == SensorChange.SquadUnderFire);

            _repo.Bus.Publish(new SensorChangedEvent { Unit = m[2], What = SensorChange.Hit });   // a man still fighting is hit
            _repo.Bus.SwapBuffers();
            At(4);
            Assert.Contains(EdgesAfter(() => system.Execute(_repo, 0.016f)), e => e.What == SensorChange.SquadUnderFire && e.Unit == commander);
        }

        /// <summary>⭐ <c>CE-2152</c> R-e — the leader falls and the next man in the roster is the MEDIC: command passes over him to the next
        /// one (a leader is never the one sent for a casualty); a squad with nobody else left is led by its Medic. 🔴 Red before: the Medic,
        /// first in roster order, took command (measured live, <c>ua-casualty-care-leader</c>).</summary>
        [Fact]
        public void CE2152_SuccessionPassesOverTheMedic_WhileAnyoneElseCanLead()
        {
            var (commander, m) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Medic, TacticalDesignation.Wingman);
            var (pair, n) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Medic);
            var system = new SquadCoordinationSystem();
            At(1); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Kill(m[0]); Kill(n[0]);
            At(2); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Assert.Equal(m[2], _repo.GetComponentRO<SquadLeadership>(commander).Leader);
            Assert.Equal(n[1], _repo.GetComponentRO<SquadLeadership>(pair).Leader);   // nobody else: the Medic leads
        }

        /// <summary>⭐ L1 — no team leader ⇒ the first live member in roster order; a squad that never had a designated leader loses none.</summary>
        [Fact]
        public void CE2125_NoTeamLeader_TheFirstLiveMemberTakesOver_AndALeaderlessSquadHasNoneToLose()
        {
            var (commander, m) = Designated(TacticalDesignation.Wingman, TacticalDesignation.SquadLeader, TacticalDesignation.Wingman);
            var (leaderless, n) = Designated(TacticalDesignation.Wingman, TacticalDesignation.Wingman);
            var system = new SquadCoordinationSystem();
            At(1); EdgesAfter(() => system.Execute(_repo, 0.016f));
            Kill(m[1]); Kill(n[0]);
            At(2);
            var edges = EdgesAfter(() => system.Execute(_repo, 0.016f)).Select(e => (e.Unit, e.What)).ToArray();

            Assert.Equal(m[0], _repo.GetComponentRO<SquadLeadership>(commander).Leader);
            Assert.Contains((commander, SensorChange.SquadLeaderDown), edges);
            Assert.DoesNotContain((leaderless, SensorChange.SquadLeaderDown), edges);
        }

        /// <summary>⭐ C-3 (CE-514) — the owned unit stands at its LIVE members' centre; a dead member does not count; a unit this node
        /// does not own is left where it is. ✅ Red-proof: drop the liveness check ⇒ red.</summary>
        [Fact]
        public void CE2125_AUnitStandsAtItsLiveMembersCentre_OnItsOwner()
        {
            var (owned, a) = Designated(TacticalDesignation.SquadLeader, TacticalDesignation.Wingman, TacticalDesignation.Wingman);
            var (remote, b) = Designated(TacticalDesignation.Wingman);
            foreach (var u in new[] { owned, remote }) _repo.AddComponent(u, new SimTransform { Position = new Vector3(-1, -1, -1) });
            _repo.SetAuthority<SimTransform>(owned, true);
            _repo.SetAuthority<SimTransform>(remote, false);
            _repo.AddComponent(a[0], new SimTransform { Position = new Vector3(0, 0, 0) });
            _repo.AddComponent(a[1], new SimTransform { Position = new Vector3(10, 0, 0) });
            _repo.AddComponent(a[2], new SimTransform { Position = new Vector3(100, 100, 0) });
            _repo.AddComponent(b[0], new SimTransform { Position = new Vector3(7, 7, 0) });
            Kill(a[2]);

            new UnitCentroidSystem().Execute(_repo, 0.016f);

            Assert.Equal<System.Numerics.Vector3>(new Vector3(5, 0, 0), _repo.GetComponentRO<SimTransform>(owned).Position);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(-1, -1, -1), _repo.GetComponentRO<SimTransform>(remote).Position);
        }

        // ── CE-2262 SL-0 (CB-16): a squad under a platoon — combat effective ──────────────────────────────────────────────

        /// <summary>A platoon commander over the given squads (each a body-less unit with a roster).</summary>
        private Entity Platoon(params Entity[] squads)
        {
            var platoon = _repo.CreateEntity();
            _repo.AddComponent(platoon, new UnitRoster());
            _repo.AddComponent(platoon, new UnitEntity());
            foreach (var sq in squads)
            {
                _repo.AddComponent(sq, new UnitSubordinate { Commander = platoon, Designation = TacticalDesignation.Wingman });
                UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(platoon), sq);
            }
            return platoon;
        }

        /// <summary>⭐ <c>CE-2262</c> SL-0 (CB-16) — a squad is in the fight while min(4, half its roster) of its men are; a platoon while
        /// enough of its SQUADS are; a soldier as before. 🔴 Before: a unit had no Health, so it read "in the fight" with every man dead.
        /// ✅ Red-proof: <c>Live(i)</c>'s and the centroid's reads back to <c>Injury.IsInTheFight</c> / <c>CombatLife.IsAlive</c> ⇒ the
        /// runner and centroid rails go red.</summary>
        [Fact]
        public void CE2262_ASquadIsInTheFight_WhileEnoughOfItsMenAre_APlatoonWhileEnoughSquads()
        {
            var w = TacticalDesignation.Wingman;
            var (alpha, a) = Designated(w, w, w, w, w, w);           // 6 men ⇒ needs 3
            var (bravo, b) = Designated(w, w, w, w);                 // 4 men ⇒ needs 2
            var (charlie, c) = Designated(w, w, w, w);
            var platoon = Platoon(alpha, bravo, charlie);            // 3 squads ⇒ needs 2

            Assert.Equal(3, CombatEffective.MinEffective(6));
            Assert.Equal(2, CombatEffective.MinEffective(4));
            Assert.Equal(4, CombatEffective.MinEffective(10));
            Assert.True(CombatEffective.IsInTheFight(_repo, alpha));
            Assert.True(CombatEffective.IsInTheFight(_repo, a[0]));

            Kill(a[0]); Kill(a[1]); Kill(a[2]);                      // 3 of 6 left: still effective
            Assert.True(CombatEffective.IsInTheFight(_repo, alpha));
            Kill(a[3]);                                              // 2 of 6: not
            Assert.False(CombatEffective.IsInTheFight(_repo, alpha));
            Assert.False(CombatEffective.IsInTheFight(_repo, a[0]));
            Assert.True(CombatEffective.IsInTheFight(_repo, platoon));   // bravo + charlie

            foreach (var m in b) Kill(m);
            Assert.False(CombatEffective.IsInTheFight(_repo, bravo));
            Assert.False(CombatEffective.IsInTheFight(_repo, platoon));  // one squad of three
            Assert.Equal(1, CombatEffective.FightingMembers(_repo, platoon));
        }

        /// <summary>⭐⭐ <c>CE-4613</c> (R-D4; Aggregate Squad §18) — <see cref="UnitStrength"/>: a squad's Present / Authorized are its men in the fight / its
        /// roster (its colour exactly the old members-fighting share); a platoon SUMS its squads' men (R-D4 — no longer counts squads); Black once out of
        /// the fight; and a steady read allocates nothing (R-2084). ✅ Red-proofs: the platoon's sum counting squads (members) ⇒ the platoon asserts red ·
        /// a dead man counted present ⇒ the squad asserts red.</summary>
        [Fact]
        public void CE4613_UnitStrength_ASquadIsItsMen_APlatoonTheSumOfItsSquadsMen_AndAReadAllocatesNothing()
        {
            var w = TacticalDesignation.Wingman;
            var (alpha, a) = Designated(w, w, w, w);
            var (bravo, b) = Designated(w, w, w, w);
            var platoon = Platoon(alpha, bravo);
            var full = UnitStrength.Of(_repo, alpha);
            Assert.Equal((4f, 4), (full.Present, full.Authorized));
            Assert.Equal(StatusColour.Green, UnitStrength.ColourOf(_repo, alpha));
            Kill(a[0]);
            var hit = UnitStrength.Of(_repo, alpha);
            Assert.Equal((3f, 4), (hit.Present, hit.Authorized));
            Assert.Equal(StatusColour.Amber, Fdp.Toolkit.Squad.Command.StaffComposerSystem.StrengthOf(_repo, alpha));   // 0.75 — as before
            Kill(b[0]); Kill(b[1]);
            var p = UnitStrength.Of(_repo, platoon);
            Assert.Equal((5f, 8), (p.Present, p.Authorized));
            Assert.Equal(StatusColour.Red, UnitStrength.ColourOf(_repo, platoon));   // 5 / 8 men — counted by squads it read Green (both in the fight)
            Kill(a[1]); Kill(a[2]); Kill(b[2]);
            Assert.Equal(StatusColour.Black, UnitStrength.ColourOf(_repo, platoon));
            _ = UnitStrength.Of(_repo, platoon); _ = UnitStrength.ColourOf(_repo, alpha);   // warm
            // ⭐ CE-2525 — the least of three windows: a test that Clear()s the component registry in parallel landed in the one window (red under HROT_PARALLEL_SIM, green alone)
            Assert.Equal(0L, SteadyStateAllocation(() => { _ = UnitStrength.Of(_repo, platoon); _ = UnitStrength.ColourOf(_repo, alpha); }));
        }

        /// <summary>⭐ <c>CE-2262</c> — a unit with NO roster is taken as in the fight (nothing to judge by — as before); a roster that
        /// EMPTIED (its men destroyed) is out of it.</summary>
        [Fact]
        public void CE2262_NoRosterIsInTheFight_AnEmptiedRosterIsNot()
        {
            var bare = _repo.CreateEntity();
            _repo.AddComponent(bare, new UnitEntity());
            Assert.True(CombatEffective.IsInTheFight(_repo, bare));
            var emptied = _repo.CreateEntity();
            _repo.AddComponent(emptied, new UnitEntity());
            _repo.AddComponent(emptied, new UnitRoster());
            Assert.False(CombatEffective.IsInTheFight(_repo, emptied));
        }

        /// <summary>
        /// ⭐⭐ F-3 (CE-4503) — ONE PASS IS EXACT, so a paused frame computes exactly what the step did: a platoon built BEFORE its squads
        /// (first in query order) stands at their centres of THIS pass, and a second pass changes nothing. 📐 Measured: the stepped 1 000-man
        /// world depended on how many paused frames fell between two steps (the HQs parted first). 🔴 Red-proof: place units in query order
        /// (no sub-unit first) — the platoon reads the squads' old centres.
        /// </summary>
        [Fact]
        public void F3_OnePassIsExact_APlatoonBuiltBeforeItsSquads_StandsAtTheirCentresOfThisPass()
        {
            var platoon = _repo.CreateEntity();                       // a LOWER index than its squads: first in query order
            var w = TacticalDesignation.Wingman;
            var (alpha, a) = Designated(w, w);
            var (bravo, b) = Designated(w, w);
            _repo.AddComponent(platoon, new UnitRoster());
            _repo.AddComponent(platoon, new UnitEntity());
            foreach (var sq in new[] { alpha, bravo })
            {
                _repo.AddComponent(sq, new UnitSubordinate { Commander = platoon, Designation = w });
                UnitRoster.Add(ref _repo.GetComponentRW<UnitRoster>(platoon), sq);
            }
            foreach (var u in new[] { platoon, alpha, bravo })
            {
                _repo.AddComponent(u, new SimTransform { Position = new Vector3(-1, -1, -1) });
                _repo.SetAuthority<SimTransform>(u, true);
            }
            _repo.AddComponent(a[0], new SimTransform { Position = new Vector3(0, 0, 0) });
            _repo.AddComponent(a[1], new SimTransform { Position = new Vector3(10, 0, 0) });
            _repo.AddComponent(b[0], new SimTransform { Position = new Vector3(200, 0, 0) });
            _repo.AddComponent(b[1], new SimTransform { Position = new Vector3(210, 0, 0) });

            var centroid = new UnitCentroidSystem();
            centroid.Execute(_repo, 0.016f);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(105, 0, 0), _repo.GetComponentRO<SimTransform>(platoon).Position);
            centroid.Execute(_repo, 0.016f);                          // a paused frame: the same answer
            Assert.Equal<System.Numerics.Vector3>(new Vector3(105, 0, 0), _repo.GetComponentRO<SimTransform>(platoon).Position);
        }

        /// <summary>⭐ <c>CE-2262</c> SL-0 — a PLATOON stands at its effective SQUADS' centre: a wiped-out squad (its centroid frozen where it
        /// died) no longer pulls it. 🔴 Before: <c>CombatLife.IsAlive</c> on a body-less squad is always true.</summary>
        [Fact]
        public void CE2262_APlatoonStandsAtItsEffectiveSquadsCentre_AWipedOutSquadDoesNotCount()
        {
            var w = TacticalDesignation.Wingman;
            var (alpha, a) = Designated(w, w);
            var (bravo, b) = Designated(w, w);
            var platoon = Platoon(alpha, bravo);
            foreach (var u in new[] { platoon, alpha, bravo })
            {
                _repo.AddComponent(u, new SimTransform { Position = new Vector3(-1, -1, -1) });
                _repo.SetAuthority<SimTransform>(u, true);
            }
            _repo.AddComponent(a[0], new SimTransform { Position = new Vector3(0, 0, 0) });
            _repo.AddComponent(a[1], new SimTransform { Position = new Vector3(10, 0, 0) });
            _repo.AddComponent(b[0], new SimTransform { Position = new Vector3(200, 0, 0) });
            _repo.AddComponent(b[1], new SimTransform { Position = new Vector3(210, 0, 0) });

            var centroid = new UnitCentroidSystem();
            centroid.Execute(_repo, 0.016f);   // ⭐ F-3 (CE-4503) — one pass: the squads are placed first (⛔ was: run twice)
            Assert.Equal<System.Numerics.Vector3>(new Vector3(105, 0, 0), _repo.GetComponentRO<SimTransform>(platoon).Position);

            Kill(b[0]); Kill(b[1]);            // bravo wiped out: its centre stays at (205, 0, 0)
            centroid.Execute(_repo, 0.016f);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(205, 0, 0), _repo.GetComponentRO<SimTransform>(bravo).Position);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(5, 0, 0), _repo.GetComponentRO<SimTransform>(platoon).Position);
        }

        // ── CE-13110 (naval §10.10): a squad whose men are still aboard ─────────────────────────────────────────────────────

        /// <summary>A ship at <paramref name="at"/> with network id 13110 (the world's entity map set, as a node has it).</summary>
        private Entity Ship(Vector3 at)
        {
            var ship = _repo.CreateEntity();
            _repo.AddComponent(ship, new SimTransform { Position = at });
            _repo.AddComponent(ship, new Fdp.Toolkit.Replication.Components.NetworkIdentity(13110));
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            map.Register(13110, ship);
            _repo.SetSingletonManaged(map);
            return ship;
        }

        /// <summary>An authored squad with no men: a unit at (-1,-1,-1), this node's; an EMPTIED roster when asked (an authored one has none).</summary>
        private Entity EmptySquad(bool stowed, bool roster)
        {
            var squad = _repo.CreateEntity();
            _repo.AddComponent(squad, new UnitEntity());
            if (roster) _repo.AddComponent(squad, new UnitRoster());
            _repo.AddComponent(squad, new SimTransform { Position = new Vector3(-1, -1, -1) });
            _repo.SetAuthority<SimTransform>(squad, true);
            if (stowed)
                _repo.AddComponent(squad, new Fdp.Toolkit.Squad.Components.StowedAboard { Ship = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(13110)) });
            return squad;
        }

        /// <summary>⭐ CE-13110 — a STOWED squad with no men reads Green (the SITREP colour and the unit card's), with or without a roster; the same squad not stowed
        /// reads Black (emptied) / unknown (never had one); <see cref="CombatEffective.IsInTheFight(Fdp.ModuleHost.Abstractions.ISimulationView, Entity)"/> is unchanged.
        /// ✅ Red-proof: the stowed line of <c>ColourOf</c> dead ⇒ red.</summary>
        [Fact]
        public void CE13110_AStowedSquadWithNoMen_ReadsGreen_NotDestroyed()
        {
            var emptied = EmptySquad(stowed: true, roster: true);
            var authored = EmptySquad(stowed: true, roster: false);
            foreach (var squad in new[] { emptied, authored })
            {
                Assert.True(CombatEffective.IsStowed(_repo, squad));
                Assert.Equal(StatusColour.Green, UnitStrength.ColourOf(_repo, squad));
                Assert.Equal(StatusColour.Green, StaffComposerSystem.StrengthOf(_repo, squad));
            }
            Assert.False(CombatEffective.IsInTheFight(_repo, emptied));
            var gone = EmptySquad(stowed: false, roster: true);
            Assert.False(CombatEffective.IsStowed(_repo, gone));
            Assert.Equal(StatusColour.Black, UnitStrength.ColourOf(_repo, gone));
            Assert.Equal(StatusColour.ColourUnknown, StaffComposerSystem.StrengthOf(_repo, EmptySquad(stowed: false, roster: false)));
        }

        /// <summary>⭐ CE-13110 — a stowed squad's own position is its ship's (with or without a roster), a platoon over such squads reads it in the SAME pass (F-3), a
        /// squad not stowed stays where it is, and a steady frame allocates nothing (R-2084). ✅ Red-proof: the stowed pass dead ⇒ red.</summary>
        [Fact]
        public void CE13110_AStowedSquadStandsAtItsShip()
        {
            var ship = Ship(new Vector3(500, 40, 3));
            var authored = EmptySquad(stowed: true, roster: false);
            var emptied = EmptySquad(stowed: true, roster: true);
            var ashore = EmptySquad(stowed: false, roster: true);
            var platoon = Platoon(authored);                                   // a platoon of one stowed squad
            _repo.AddComponent(platoon, new SimTransform { Position = new Vector3(-1, -1, -1) });
            _repo.SetAuthority<SimTransform>(platoon, true);

            var centroid = new UnitCentroidSystem();
            centroid.Execute(_repo, 0.016f);
            Vector3 At(Entity e) => (Vector3)_repo.GetComponentRO<SimTransform>(e).Position;
            Assert.Equal(new Vector3(500, 40, 3), At(authored));
            Assert.Equal(new Vector3(500, 40, 3), At(emptied));
            Assert.Equal(new Vector3(500, 40, 3), At(platoon));
            Assert.Equal(new Vector3(-1, -1, -1), At(ashore));

            _repo.GetComponentRW<SimTransform>(ship).Position = new Vector3(600, 50, 3);   // the ship sails on
            centroid.Execute(_repo, 0.016f);
            Assert.Equal(new Vector3(600, 50, 3), At(emptied));
            Assert.Equal(0L, SteadyStateAllocation(() => centroid.Execute(_repo, 0.016f)));
        }

        /// <summary>
        /// ⭐ <c>CE-3208</c> — the bytes this thread allocates over 1000 frames, the LEAST of three windows. 📐 One window alone failed ~1 run in
        /// 20 with a single ~4 KB allocation (once, not per frame — a runtime event such as a tier-up landing in the window); a hot-path
        /// allocation happens every frame, so it shows in EVERY window and still fails here.
        /// </summary>
        internal static long SteadyStateAllocation(Action frame)   // ⭐ CE-2525 — internal: the IsHidden rails (EmbarkedStateSystemTests) measure with it too
        {
            long least = long.MaxValue;
            for (int w = 0; w < 3; w++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 1000; i++) frame();
                least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            return least;
        }

        /// <summary>⭐⭐ User ruling: no allocation on the hot path. The query is built once and cached.</summary>
        [Fact]
        public void Execute_DoesNotAllocate_OnTheSteadyStatePath()
        {
            Squad(owned: true);
            Squad(owned: true);
            var system = new SquadCoordinationSystem();
            for (int i = 0; i < 100; i++) system.Execute(_repo, 0.016f);   // warm up (query build, JIT)

            Assert.Equal(0, SteadyStateAllocation(() => system.Execute(_repo, 0.016f)));
        }

        /// <summary>⭐ <c>CE-3088</c> — the fire distribution it now runs after each merge keeps the hot path allocation-free.</summary>
        [Fact]
        public void CE3088_Execute_WithFireAssignment_DoesNotAllocate()
        {
            Fdp.Toolkit.Utility.UtilityAutoDiscovery.ScanAndRegister();
            Fdp.Toolkit.Utility.UtilityDecisionCatalog.EnsureRegistered();
            Squad(owned: true);
            Squad(owned: true);
            var system = new SquadCoordinationSystem(
                fire: new Fdp.Toolkit.Utility.ThreatMatrixAssignmentSystem(Fdp.Toolkit.Utility.LeaderAssignmentDecision.Id));
            void Frame() { _repo.Tick(); system.Execute(_repo, 0.016f); }
            for (int i = 0; i < 100; i++) Frame();   // warm up

            Assert.Equal(0, SteadyStateAllocation(Frame));   // ≈ 166 merges + assignments a window
        }
    
        // ════ ⭐⭐ F-11 (CE-4474; R-4212 ③, docs/DESIGN_Parallel_Simulation.md §18.5) — SQUADS RUN IN PARALLEL PER SQUAD ════════════════════════
        /// <summary>
        /// ⭐ The per-squad phases give the SAME world (<see cref="EntityRepository.ContentHash"/>) and the SAME squad edges in the same order at
        /// 1 / 2 / 4 / 8 threads, and the same world and the same edges (as a set) as the serial walk. The world: a NESTED hierarchy (a force
        /// commander → 2 platoons → 3 squads each → 6 men), created OUT of command order (a squad before its platoon) so the level order cannot lean
        /// on creation order; men remembering enemies, wounded, downed and killed on a seeded schedule (succession, member down, a friend down,
        /// untenable rounds), Hit / NearMiss edges each step. Run with <c>HROT_READ_CHECK=1</c> the phase also THROWS on any undeclared read of
        /// another squad's unit and any direct write outside the squad; <c>HROT_READ_CHECK=2</c> lists them (a measuring run).
        /// 🔴 Red-proof (run with <c>HROT_READ_CHECK=1</c>): a squad job that does not own its members (no <c>OwnAlso</c>) ⇒ a member's write
        /// (a successor's designation) is a cross-entity write ⇒ throws. ⚠ With the checks off the same mutation stays green — the member
        /// upserts become batch commands that land in the same tick, and the step never reads them back — so the ownership is what makes
        /// the writes LEGAL under the per-entity rule, not what makes this content's answer right.
        /// </summary>
        [Fact]
        public void F11_TheSquadsInParallel_GiveTheSerialWorld_AtAnyThreadCount()
        {
            var serial = RunSquads(threads: 1, parallel: false);
            if (Fdp.Core.ParallelReadCheck.Survey)
            {
                RunSquads(threads: 1, parallel: true);
                var report = new System.Text.StringBuilder();
                foreach (var kv in Fdp.Core.ParallelReadCheck.SurveyReport()) report.Append("SURVEY ").Append(kv.Key).Append('\n').Append(kv.Value).Append('\n');
                Assert.Fail(report.Length == 0 ? "SURVEY clean" : report.ToString());   // a measuring run reports through the failure text
            }
            Assert.True(serial.Edges > 20, $"the fight raised only {serial.Edges} squad edges — the rail would not exercise the squads");
            foreach (int t in new[] { 1, 2, 4, 8 })
            {
                var par = RunSquads(t, parallel: true);
                Assert.Equal(serial.World, par.World);
                Assert.Equal(serial.EdgeSet, par.EdgeSet);
                if (t == 1) continue;
                Assert.Equal(RunSquads(1, parallel: true).EdgeOrder, par.EdgeOrder);
            }
        }

        private readonly record struct SquadRun(ulong World, ulong EdgeOrder, ulong EdgeSet, int Edges);

        private static SquadRun RunSquads(int threads, bool parallel)
        {
            bool was = SquadCoordinationSystem.Parallel;
            SquadCoordinationSystem.Parallel = parallel;
            Fdp.Core.Jobs.FdpWorkerPool.Resize(threads);
            Fdp.Core.Jobs.ParallelEntities.Mode = Fdp.Core.Jobs.SimulationMode.Deterministic;
            try
            {
                using var repo = new EntityRepository();
                repo.RegisterComponent<BehaviorState>();
                repo.RegisterComponent<UnitRoster>();
                repo.RegisterComponent<UnitSubordinate>();
                repo.RegisterComponent<SquadCognitiveState>();
                repo.RegisterComponent<SquadMemberSense>();
                repo.RegisterComponent<SquadUnitSense>();
                repo.RegisterComponent<TargetMemory>();
                repo.RegisterComponent<SquadLeadership>();
                repo.RegisterComponent<UnitEntity>();
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
                repo.RegisterComponent<SimTransform>();
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
                repo.RegisterComponent<GlobalTime>();
                var rng = new Random(4242);

                Entity Commander()
                {
                    var c = repo.CreateEntity();
                    repo.AddComponent(c, new BehaviorState());
                    repo.AddComponent(c, new UnitRoster());
                    return c;
                }
                void Assign(Entity commander, Entity man, TacticalDesignation d)
                {
                    if (repo.HasComponent<UnitSubordinate>(man)) repo.GetComponentRW<UnitSubordinate>(man) = new UnitSubordinate { Commander = commander, Designation = d };
                    else repo.AddComponent(man, new UnitSubordinate { Commander = commander, Designation = d });
                    UnitRoster.Add(ref repo.GetComponentRW<UnitRoster>(commander), man, (ushort)d);
                    SquadStateProvisioning.EnsureForCommander(repo, commander);
                }
                // the enemy: 24 men in no squad, remembered by ours
                var enemies = new Entity[24];
                for (int i = 0; i < enemies.Length; i++)
                {
                    enemies[i] = repo.CreateEntity();
                    repo.AddComponent(enemies[i], new SimTransform { Position = new Vector3(400 + i * 3, 300, 0), Rotation = Quaternion.Identity });
                }
                // created out of command order: the squads first, then the platoons, the force last
                var squads = new Entity[6];
                var men = new System.Collections.Generic.List<Entity>();
                for (int q = 0; q < squads.Length; q++)
                {
                    squads[q] = Commander();
                    for (int m = 0; m < 6; m++)
                    {
                        var man = repo.CreateEntity();
                        repo.AddComponent(man, new SimTransform { Position = new Vector3(q * 40 + m * 2, 0, 0), Rotation = Quaternion.Identity });
                        repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
                        repo.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
                        repo.AddComponent(man, new TargetMemory());
                        Assign(squads[q], man, m == 0 ? TacticalDesignation.SquadLeader : m == 3 ? TacticalDesignation.TeamLeader : TacticalDesignation.Wingman);
                        men.Add(man);
                    }
                }
                var platoons = new[] { Commander(), Commander() };
                for (int q = 0; q < squads.Length; q++) Assign(platoons[q / 3], squads[q], q % 3 == 0 ? TacticalDesignation.SquadLeader : TacticalDesignation.Wingman);
                var force = Commander();
                Assign(force, platoons[0], TacticalDesignation.SquadLeader);
                Assign(force, platoons[1], TacticalDesignation.Wingman);

                var system = new SquadCoordinationSystem();
                ulong order = 14695981039346656037UL, set = 0; int edges = 0;
                double time = 0;
                for (int step = 0; step < 240; step++)
                {
                    time += 0.05;
                    repo.SetSingleton(new GlobalTime { TotalTime = time, DeltaTime = 0.05f, FrameNumber = step + 1 });
                    // the fight, between ticks: memories change, men are hit, wounded, downed, killed; edges for Rounds
                    for (int k = 0; k < 6; k++)
                    {
                        var man = men[rng.Next(men.Count)];
                        if (!repo.IsAlive(man)) continue;
                        ref var mem = ref repo.GetComponentRW<TargetMemory>(man);
                        var enemy = enemies[rng.Next(enemies.Length)];
                        if (rng.Next(4) == 0 && mem.Count > 0) TargetMemory.Forget(ref mem, 0);
                        else TargetMemory.AddOrUpdateTarget(ref mem, (long)enemy.PackedValue, 400 + rng.Next(80), 300, rng.Next(1, 50), tick: (uint)(step + 1));
                    }
                    if (step % 7 == 3)
                    {
                        var man = men[rng.Next(men.Count)];
                        ref var h = ref repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(man);
                        h.Current = MathF.Max(0f, h.Current - 25f - rng.Next(30));
                    }
                    for (int k = 0; k < 3; k++)
                        repo.Bus.Publish(new SensorChangedEvent { Unit = men[rng.Next(men.Count)], What = k == 0 ? SensorChange.Hit : SensorChange.NearMiss });
                    repo.Tick();
                    repo.Bus.SwapBuffers();
                    if (Fdp.Core.ParallelReadCheck.HasDeclarations) repo.CaptureLastTick();   // as the kernel does before the Simulation dispatch
                    system.Execute(repo, 0.05f);
                    // the squads' edges: published this step, readable after the next swap
                    repo.Bus.SwapBuffers();
                    foreach (var e in repo.Bus.Read<SensorChangedEvent>())
                    {
                        if (e.What is SensorChange.Hit or SensorChange.NearMiss) continue;
                        ulong h = ((ulong)(uint)e.Unit.Index << 40) ^ ((ulong)e.What << 24) ^ (ulong)(uint)e.Target.Index ^ ((ulong)step << 48);
                        order = (order ^ h) * 1099511628211UL;
                        set += h * 0x9E3779B97F4A7C15UL;
                        edges++;
                    }
                }
                return new SquadRun(repo.ContentHash(), order, set, edges);
            }
            finally
            {
                SquadCoordinationSystem.Parallel = was;
                Fdp.Core.Jobs.FdpWorkerPool.Resize(Fdp.Core.Jobs.FdpWorkerPool.Budget());
            }
        }
    }
}

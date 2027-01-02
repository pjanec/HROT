using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13378</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — the street fight (<c>StreetFight</c>) and the officer who breaks it up (<c>BreakUpFight</c>),
    /// ticked directly. Walks are resolved by moving the man to where he is going.
    /// </summary>
    // ⭐ CE-2241 ② — with every class that strikes: others read the process-wide Melee.Strikes (📐 a cow "tossed" a man: a blow landed here at the same moment)
    [Collection("MeleeStrikes")]
    public sealed class StreetFightTests
    {
        private sealed class Street
        {
            public readonly EntityRepository W = new();
            public readonly Entity A, B, Car, Officer;
            public StreetFightBehavior.StreetFightParams Pa, Pb;
            public StreetFightBehavior.StreetFightState Sa, Sb;
            public BreakUpFightBehavior.BreakUpFightParams Po;
            public BreakUpFightBehavior.BreakUpFightState So;
            public NodeStatus LastA = NodeStatus.Running, LastB = NodeStatus.Running, LastO = NodeStatus.Running;
            public readonly List<(Entity By, Entity On, float Seconds)> Blows = new();
            public int Warnings;
            public double T;
            private readonly EmbarkationSystem _embark = new();
            private bool _shouting;

            public Street(bool stubbornA = false, bool withOfficer = false)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                W.SetSingleton(new GlobalTime());
                A = Man(0f); B = Man(6f);
                CivilianMind.Ensure(W, A); CivilianMind.Ensure(W, B);
                foreach (var man in new[] { A, B }) W.SetDisType(man, new DISEntityType { Kind = Armament.CivilianKind, Domain = Armament.CivilianDomain, Category = Armament.CivilianCategory });
                Pa = new StreetFightBehavior.StreetFightParams { Opponent = B, Stubborn = stubbornA ? (byte)1 : (byte)0 };
                Pb = new StreetFightBehavior.StreetFightParams { Opponent = A };
                Car = W.CreateEntity();
                W.AddComponent(Car, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(Car, new PassengerBuffer());
                Officer = Man(withOfficer ? 28f : 500f);
                W.SetDisType(Officer, new DISEntityType { Kind = Armament.CivilianKind, Domain = Armament.CivilianDomain, Category = Armament.SecurityForceCategory });
                Po = new BreakUpFightBehavior.BreakUpFightParams { Vehicle = Car, Scene = new Vector3(3f, 0f, 0f) };
            }

            private Entity Man(float x)
            {
                var e = W.CreateEntity();
                W.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                W.AddComponent(e, new Health { Current = 100f, Max = 100f });
                W.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
                W.AddComponent(e, new LocomotionChannel());
                W.AddComponent(e, new InteractionChannel());
                return e;
            }

            public float X(Entity e) => W.GetComponentRO<SimTransform>(e).Position.AsVector3.X;
            public bool Fists(Entity e) => Gestures.Of(W, e) == GestureKind.FistRaised;

            /// <summary>He walks: 0.2 m a tick toward where his move sends him.</summary>
            public bool Walks(Entity e) => W.GetComponentRO<LocomotionChannel>(e).ActiveAction == NavigationConstants.ActionIdMoveTo;

            private unsafe void Step(Entity e)
            {
                ref var ch = ref W.GetComponentRW<LocomotionChannel>(e);
                if (ch.ActiveAction != NavigationConstants.ActionIdMoveTo) return;
                MoveToParams p;
                fixed (byte* b = ch.Params) p = *(MoveToParams*)b;
                ref var t = ref W.GetComponentRW<SimTransform>(e);
                var at = t.Position.AsVector3; var to = p.Destination;
                float d = Vector3.Distance(at, to);
                if (d <= MathfMax(p.ArrivalRadius, 0.2f)) { ch.Status = NodeStatus.Success; return; }
                ch.Status = NodeStatus.Running;
                t.Position = at + (to - at) / d * 0.2f;
            }
            private static float MathfMax(float a, float b) => a > b ? a : b;

            public void Tick(bool officer = false)
            {
                T += 0.1;
                W.SetSingleton(new GlobalTime { TotalTime = T, DeltaTime = 0.1f, TimeScale = 1f });
                W.SetSimulationTime((float)T);
                foreach (ref readonly var hit in W.ReadEvents<DamageAssessedEvent>())
                {
                    Blows.Add((hit.Source, hit.HitEntity, hit.EffectSeconds));
                    W.GetComponentRW<Health>(hit.HitEntity).Current -= hit.TotalDamage;
                }
                if (LastA == NodeStatus.Running) LastA = StreetFightBehavior.Tick(ref Pa, ref Sa, A, W);
                if (LastB == NodeStatus.Running) LastB = StreetFightBehavior.Tick(ref Pb, ref Sb, B, W);
                if (officer && LastO == NodeStatus.Running) LastO = BreakUpFightBehavior.Tick(ref Po, ref So, Officer, W);
                bool shouting = Utterances.HeardWithin(W, A, UtteranceKind.Warning, 100f, T, out _);
                if (shouting && !_shouting) Warnings++;
                _shouting = shouting;
                Step(A); Step(B); Step(Officer);
                W.FlushCommandBuffers();
                W.Bus.SwapBuffers();
                _embark.Execute(W, 0.1f);
            }

            public void Run(double seconds, bool officer = false) { for (int i = 0; i < (int)(seconds * 10); i++) Tick(officer); }
        }

        /// <summary>⭐ <c>CE-13405</c> — with <c>quarrel</c> they argue first: they stop 1.7 m apart, attend to each other, talk, then yell and point as their anger rises, each
        /// yell an insult; no brawl mode and no fists until the quarrel is over, then as before. 🔴 Red-proofs: no anger rise · brawl mode from the meeting · the quarrel skipped.</summary>
        [Fact]
        public void CE13405_AQuarrel_HeatsUp_AndOnlyThenTheFistsGoUp()
        {
            var s = new Street();
            s.Sa.QuarrelSeconds = s.Sb.QuarrelSeconds = 20f;
            var acts = new List<GestureKind>();
            int insults = 0;
            bool attended = false;
            for (int i = 0; i < 600 && !s.Fists(s.A); i++)
            {
                s.Tick();
                var g = Gestures.Of(s.W, s.A);
                if (g != GestureKind.None && (acts.Count == 0 || acts[^1] != g)) acts.Add(g);
                if (s.Sa.Phase != (byte)StreetFightBehavior.Phase.Quarrel) continue;
                Assert.NotEqual(CivilianMode.Brawl, CivilianMind.ModeOf(s.W, s.A));
                attended |= Partners.Of(s.W, s.A) == s.B && Partners.Of(s.W, s.B) == s.A;
                if (Utterances.Of(s.W, s.A, s.T, out var at) == UtteranceKind.Insult && at == s.B) insults++;
                if (s.Sa.Phase == (byte)StreetFightBehavior.Phase.Quarrel) Assert.InRange(s.X(s.B) - s.X(s.A), 1.3f, 2.0f);
            }
            Assert.True(attended && insults > 0);
            Assert.Equal(GestureKind.Talking, acts[0]);
            Assert.Contains(GestureKind.Yelling, acts);
            Assert.Contains(GestureKind.Pointing, acts);
            Assert.True(s.W.GetComponentRO<CivilianState>(s.A).Anger > 0.9f);
            Assert.True(s.Fists(s.A));
            for (int i = 0; i < 1500 && s.Blows.Count == 0; i++) s.Tick();
            Assert.NotEmpty(s.Blows);
            Assert.Equal(CivilianMode.Brawl, CivilianMind.ModeOf(s.W, s.A));
        }

        /// <summary>⭐ <c>CE-13405</c> — with <c>blows</c> off the argument stays words: they part when it is over, nobody is struck, and nobody is left attending to the other.
        /// 🔴 Red-proofs: <c>NoBlows</c> ignored · the partner left set.</summary>
        [Fact]
        public void CE13405_AQuarrelWithoutBlows_EndsInParting()
        {
            var s = new Street();
            s.Sa.QuarrelSeconds = s.Sb.QuarrelSeconds = 12f;
            s.Sa.NoBlows = s.Sb.NoBlows = 1;
            for (int i = 0; i < 900 && (s.LastA == NodeStatus.Running || s.LastB == NodeStatus.Running); i++)
            {
                s.Tick();
                Assert.False(s.Fists(s.A) || s.Fists(s.B));
            }
            Assert.Equal((NodeStatus.Success, NodeStatus.Success), (s.LastA, s.LastB));
            Assert.Empty(s.Blows);
            Assert.Equal((Entity.Null, Entity.Null), (Partners.Of(s.W, s.A), Partners.Of(s.W, s.B)));
            Assert.Equal(GestureKind.None, Gestures.Of(s.W, s.A));
            Assert.True(s.X(s.B) - s.X(s.A) > 12f);
        }

        /// <summary>
        /// ⭐ They walk up to each other, argue at least 10 s with their fists raised before anybody hits, then hit each other, not every blow a knock-down; neither becomes Hostile and both are
        /// seen as brawlers. 🔴 Red-proofs: the Argue phase skipped ⇒ blows at once; every blow heavy ⇒ always down.
        /// </summary>
        [Fact]
        public void CE13378_TwoMen_ArgueFirst_ThenHitEachOther_AndStayNeutral()
        {
            var s = new Street();
            s.Tick();
            Assert.NotEqual(CivilianMode.Brawl, s.W.GetComponentRO<CivilianState>(s.A).Mode);   // 6 m apart: nothing to look at yet
            while (System.MathF.Abs(s.X(s.A) - s.X(s.B)) > 2.8f) s.Tick();
            s.Tick();
            Assert.True(s.Walks(s.A) != s.Walks(s.B), "the last metres only one of them walks: two would steer round each other for good");
            s.Run(7.0);
            Assert.True(System.MathF.Abs(s.X(s.A) - s.X(s.B)) <= 1.6f, "they stand face to face");
            Assert.True(s.Fists(s.A) && s.Fists(s.B));
            Assert.Empty(s.Blows);
            s.Run(40.0);
            Assert.Contains(s.Blows, b => b.By == s.A && b.On == s.B);
            Assert.Contains(s.Blows, b => b.By == s.B && b.On == s.A);
            Assert.InRange(s.Blows.Count, 6, 40);
            Assert.Contains(s.Blows, b => b.Seconds > 0f);
            Assert.True(s.Blows.Count(b => b.Seconds > 0f) * 2 < s.Blows.Count, "most blows knock nobody down");
            Assert.Equal((HostileActKind.None, HostileActKind.None), (HostileActs.Of(s.W, s.A), HostileActs.Of(s.W, s.B)));
            Assert.Equal(CivilianMode.Brawl, s.W.GetComponentRO<CivilianState>(s.A).Mode);
        }

        /// <summary>
        /// ⭐ Nobody comes: each has had enough in the end and they walk away from each other, fists down. 🔴 Red-proof: the health and the time limit dropped ⇒ they fight for ever.
        /// </summary>
        [Fact]
        public void CE13378_LeftAlone_TheFightBlowsOver()
        {
            var s = new Street();
            s.Run(300.0);
            Assert.Equal((NodeStatus.Success, NodeStatus.Success), (s.LastA, s.LastB));
            Assert.False(s.Fists(s.A) || s.Fists(s.B));
            Assert.True(System.MathF.Abs(s.X(s.A) - s.X(s.B)) > 15f, "they walked away from each other");
            Assert.NotEqual(CivilianMode.Brawl, s.W.GetComponentRO<CivilianState>(s.A).Mode);
            Assert.True(s.W.GetComponentRO<Health>(s.A).Current >= 60f && s.W.GetComponentRO<Health>(s.B).Current >= 60f);
        }

        /// <summary>⭐ The gate: no opponent ⇒ no fight, no fists, no brawler. 🔴 Red-proof: the check dropped ⇒ he raises his fists at nobody.</summary>
        [Fact]
        public void CE13378_WithNobodyToQuarrelWith_NothingHappens()
        {
            var s = new Street();
            s.Pa.Opponent = Entity.Null;
            Assert.Equal(NodeStatus.Failure, StreetFightBehavior.Tick(ref s.Pa, ref s.Sa, s.A, s.W));
            Assert.False(s.Fists(s.A));
            Assert.NotEqual(CivilianMode.Brawl, s.W.GetComponentRO<CivilianState>(s.A).Mode);
        }

        /// <summary>
        /// ⭐⭐ The officer: out of the car, up to them, "stop" twice; the one who heard it walks away after the FIRST shout; the stubborn one keeps his fists up and the officer goes over to his
        /// arrest. 🔴 Red-proofs: the stubborn flag ignored ⇒ nobody to arrest; one warning only ⇒ the arrest comes at once.
        /// </summary>
        [Fact]
        public void CE13378_TheOfficer_WarnsTwice_OneWalksAway_TheStubbornOneIsArrested()
        {
            var s = new Street(stubbornA: true, withOfficer: true);
            s.Run(25.0);
            Assert.True(s.Fists(s.A) && s.Fists(s.B));
            int ticks = 0;
            while (s.Warnings == 0 && ticks++ < 400) s.Tick(officer: true);
            Assert.Equal(1, s.Warnings);
            s.Run(2.0, officer: true);
            Assert.False(s.Fists(s.B));   // he heard it
            Assert.True(s.Fists(s.A));
            Assert.NotEqual((byte)BreakUpFightBehavior.Phase.Arrest, s.So.Phase);
            s.Run(10.0, officer: true);
            Assert.Equal(2, s.Warnings);
            Assert.Equal(((byte)BreakUpFightBehavior.Phase.Arrest, s.A), (s.So.Phase, s.So.Suspect));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13472</c> ⑥ (R-4484) — nobody fights any more and a man lies hurt: the officer does not get back into his car, he gives him first aid, then stays by him, standing, until the
        /// ambulance has him. 🔴 Red-proof: <c>Attends</c> returning false ⇒ he boards at once.
        /// </summary>
        [Fact]
        public void CE13472_AManLeftHurt_IsTreated_AndTheOfficerStaysUntilTheAmbulanceHasHim()
        {
            var s = new Street(withOfficer: true);
            s.LastA = s.LastB = NodeStatus.Success;
            s.W.AddComponent(s.B, new BehaviorState());
            s.W.AddComponent(s.B, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            s.W.GetComponentRW<Health>(s.B).Current = 20f;
            for (int i = 0; i < 600 && s.So.Phase != (byte)BreakUpFightBehavior.Phase.Stay; i++) s.Tick(officer: true);
            Assert.Equal(((byte)BreakUpFightBehavior.Phase.Stay, s.B), (s.So.Phase, s.So.Hurt));
            Assert.Equal(1, s.W.GetComponentRO<EffectState>(s.B).Stabilised);
            Assert.Equal(GestureKind.None, Gestures.Of(s.W, s.Officer));
            s.Run(20.0, officer: true);
            Assert.Equal((byte)BreakUpFightBehavior.Phase.Stay, s.So.Phase);   // he waits with him

            var ambulance = s.W.CreateEntity();
            s.W.AddComponent(ambulance, new SimTransform { Position = new Vector3(8f, 0f, 0f), Rotation = Quaternion.Identity });
            s.W.AddComponent(ambulance, new PassengerBuffer());
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(s.W, s.B, ambulance));
            s.Run(1.0, officer: true);
            Assert.Equal((byte)BreakUpFightBehavior.Phase.Board, s.So.Phase);
        }

        /// <summary>⭐ <c>CE-13472</c> ⑥ — wounded in the fight he lowers his fists. 📐 <c>s6-street-fight-hurt</c>: they stayed up for good, and the officer took him for the one who keeps on instead of
        /// helping him. 🔴 Red-proof: the line dropped.</summary>
        [Fact]
        public void CE13472_WoundedInTheFight_HeLowersHisFists()
        {
            var s = new Street();
            s.W.AddComponent(s.B, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            s.W.GetComponentRW<Health>(s.B).Current = 20f;
            Gestures.Set(s.W, s.B, GestureKind.FistRaised);
            var p = default(CivilianBehavior.CivilianParams);
            var ws = default(CivilianBehavior.WoundedState);
            CivilianBehavior.Casualty(ref p, ref ws, s.B, s.W);
            Assert.False(s.Fists(s.B));
        }

        /// <summary>⭐ Both stop ⇒ nobody is arrested, the officer gets back into his car. Nobody there at all ⇒ the same. 🔴 Red-proof: Settle goes on to the arrest.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13378_TheyStop_OrNobodyIsThere_TheOfficerGoesBack(bool fight)
        {
            var s = new Street(withOfficer: true);
            if (fight) s.Run(25.0);
            else { s.LastA = s.LastB = NodeStatus.Success; }
            bool arrested = false;
            for (int i = 0; i < 900 && s.So.Phase != (byte)BreakUpFightBehavior.Phase.Board; i++)
            {
                s.Tick(officer: true);
                arrested |= s.So.Phase == (byte)BreakUpFightBehavior.Phase.Arrest;
            }
            Assert.False(arrested);
            Assert.Equal((byte)BreakUpFightBehavior.Phase.Board, s.So.Phase);
            Assert.Equal(fight ? 1 : 0, s.Warnings);
        }
    }
}

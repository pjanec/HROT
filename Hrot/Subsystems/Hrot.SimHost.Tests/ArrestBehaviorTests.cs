using System.Numerics;
using System.Text.Json;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375) — the officer's <c>Arrest</c>, driven as the node frame drives it: his behaviour,
    /// his interaction executor, then custody and embarkation. Walks are resolved by moving him; the prisoner is kept at his side (what <c>Held</c> does).
    /// </summary>
    public sealed partial class ArrestBehaviorTests
    {
        private sealed class Scene
        {
            public readonly EntityRepository W = new();
            public readonly Entity Car, Driver, Officer, Suspect;
            public ArrestBehavior.ArrestParams P;
            public ArrestBehavior.ArrestState S;
            public NodeStatus Last = NodeStatus.Running;
            private readonly CustodySystem _custody = new();
            private readonly EmbarkationSystem _embark = new();
            private readonly InteractionExecutors _hands = new();
            private readonly Fdp.Toolkit.Combat.Systems.RoundPickUpSystem _things = new();
            private readonly CarryStationSystem _stations = new();
            private double _t;
            public bool Follows = true;

            public Scene(bool held, bool complies = true)
            {
                SimHostComponentRegistry.RegisterAll(W);
                CognitiveComponentRegistry.RegisterAll(W);
                W.SetSingleton(new GlobalTime());
                Car = At(new Vector3(0f, 0f, 0f));
                W.AddComponent(Car, new PassengerBuffer());
                Driver = Man(new Vector3(0f, 0f, 0f));
                Officer = Man(new Vector3(0f, 0f, 0f));
                Suspect = Man(new Vector3(20f, 0f, 0f));
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(W, Driver, Car));
                Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(W, Officer, Car));
                if (complies) Gestures.Set(W, Suspect, GestureKind.HandsUp);
                W.AddComponent(Suspect, new Custody { Detained = held ? (byte)1 : (byte)0 });   // not held: released, the component stays
                P = new ArrestBehavior.ArrestParams { Vehicle = Car, Scene = new Vector3(20f, 0f, 0f), HasScene = 1 };
            }

            private Entity At(Vector3 at)
            {
                var e = W.CreateEntity();
                W.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                return e;
            }

            public Entity Man(Vector3 at)
            {
                var e = At(at);
                W.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
                W.AddComponent(e, new LocomotionChannel());
                W.AddComponent(e, new InteractionChannel());
                return e;
            }

            private Vector3 Pos(Entity e) => W.GetComponentRO<SimTransform>(e).Position.AsVector3;
            public bool Seated(Entity e) => W.HasComponent<IsEmbarkedTag>(e);

            public void Tick()
            {
                _t += 0.1;
                W.SetSingleton(new GlobalTime { TotalTime = _t, DeltaTime = 0.1f, TimeScale = 1f });
                W.SetSimulationTime((float)_t);
                if (Last == NodeStatus.Running) Last = ArrestBehavior.Tick(ref P, ref S, Officer, W);
                _hands.Run(W, Officer);
                var loco = W.GetComponentRO<LocomotionChannel>(Officer);
                if (!Seated(Officer) && loco.ActiveAction == NavigationConstants.ActionIdMoveTo && loco.Status == NodeStatus.Running) Step(loco);
                if (Follows && !Seated(Suspect) && CustodyRules.IsRestrained(W, Suspect) && W.GetComponentRO<Custody>(Suspect).HeldBy == Officer /* as Held does */ && !Seated(Officer))
                    W.GetComponentRW<SimTransform>(Suspect).Position = Pos(Officer) + new Vector3(0.8f, 0f, 0f);
                W.Bus.SwapBuffers();
                _custody.Execute(W, 0.1f);
                _things.Execute(W, 0.1f); _stations.Execute(W, 0.1f);   // ⭐ CE-13395
                _embark.Execute(W, 0.1f);
                W.FlushCommandBuffers();
            }

            private unsafe void Step(LocomotionChannel loco)
            {
                var to = ((MoveToParams*)loco.Params)->Destination;
                var at = Pos(Officer);
                var d = to - at;
                if (d.Length() <= 0.5f) { W.GetComponentRW<LocomotionChannel>(Officer).Status = NodeStatus.Success; return; }
                W.GetComponentRW<SimTransform>(Officer).Position = at + Vector3.Normalize(d) * System.MathF.Min(d.Length(), 0.14f);
            }

            public void Run(double seconds) { for (double t = 0; t < seconds && Last == NodeStatus.Running; t += 0.1) Tick(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13381</c> (§12) — a suspect at large: the officer goes to where he was last seen, then looks round it; seeing him he runs at him, and near enough the arrest goes on as for a held man. He never saw him: he
        /// gives up when every point is looked at, and boards. 🔴 Red-proofs (compiling): the search never moving on ⇒ he stands at the scene for ever · his eyes not asked ⇒ he finds a man he cannot see.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public unsafe void CE13381_ASuspectAtLarge_IsLookedFor_AndArrestedOnceSeen(bool found)
        {
            var s = new Scene(held: false, complies: true);
            s.W.GetComponentRW<SimTransform>(s.Suspect).Position = new Vector3(20f, 40f, 0f);
            if (!s.W.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>()) s.W.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            s.W.AddComponent(s.Officer, new Fdp.Toolkit.Perception.Components.ActiveSensorTracks());
            s.P.Suspect = s.Suspect; s.P.Hunt = 1;
            float farthest = 0f;
            for (int i = 0; i < 6000 && s.Last == NodeStatus.Running; i++)
            {
                s.Tick();
                var at = s.W.GetComponentRO<SimTransform>(s.Officer).Position.AsVector3;
                farthest = System.MathF.Max(farthest, Vector3.Distance(at, new Vector3(20f, 0f, 0f)));
                if (!found || Vector3.Distance(at, new Vector3(20f, 40f, 0f)) > 25f) continue;
                ref var t = ref s.W.GetComponentRW<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(s.Officer);
                t.Count = 1; t.EntityIds[0] = (long)s.Suspect.PackedValue; t.Modalities[0] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual;
            }
            Assert.Equal(found ? NodeStatus.Success : NodeStatus.Failure, s.Last);
            Assert.Equal(found, s.Seated(s.Suspect));
            Assert.True(s.Seated(s.Officer));
            Assert.True(farthest > ArrestBehavior.RingM * 0.7f, $"he looked round the place, not only at it: {farthest:0} m");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13396</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §18) — he looks by a DESCRIPTION: he stops the first man who looks like that, searches him, finds nothing and lets him go; then the next
        /// one, who has the bag, goes to the car. A man who looks different is left alone. 🔴 Red-proofs (compiling): the look not compared ⇒ the first man in sight is stopped · nothing asked of the search ⇒ the wrong
        /// man goes to the car · the cleared man not remembered ⇒ he is stopped again and again.
        /// </summary>
        [Fact]
        public unsafe void CE13396_ByADescription_TheWrongManIsLetGo_TheRightOneIsArrested()
        {
            var s = new Scene(held: false, complies: true);
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(tkb);
            s.W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
            if (!s.W.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>()) s.W.RegisterComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>();
            if (!s.W.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) s.W.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            void Type(Entity e, long type)
            {
                var id = new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type };
                if (s.W.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)) s.W.SetComponent(e, id); else s.W.AddComponent(e, id);
            }
            Entity Passerby(Vector3 at, long type)
            {
                var e = s.Man(at);
                s.W.AddComponent(e, new Custody());
                Gestures.Set(s.W, e, GestureKind.HandsUp);
                Type(e, type);
                return e;
            }
            // two men in the same uniform look the same to anybody; a child does not
            var child = Passerby(new Vector3(18f, 0f, 0f), Hrot.Map.Common.TkbEntityTypes.Civilian_Child);
            var twin = Passerby(new Vector3(22f, 0f, 0f), Hrot.Map.Common.TkbEntityTypes.Security_Patrol);
            Type(s.Suspect, Hrot.Map.Common.TkbEntityTypes.Security_Patrol);
            s.W.GetComponentRW<SimTransform>(s.Suspect).Position = new Vector3(24f, 0f, 0f);
            s.W.AddComponent(s.Suspect, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            HeldItems.Set(s.W, s.Suspect, Fdp.Toolkit.Combat.Components.HeldItemKind.Bag);
            uint look = SuspectLook.Of(s.W, s.Suspect);
            Assert.NotEqual(0u, look);
            Assert.Equal(look, SuspectLook.Of(s.W, twin));
            Assert.NotEqual(look, SuspectLook.Of(s.W, child));

            var tracks = new Fdp.Toolkit.Perception.Components.ActiveSensorTracks { Count = 3 };
            var all = new[] { child, twin, s.Suspect };
            for (int i = 0; i < 3; i++) { tracks.EntityIds[i] = (long)all[i].PackedValue; tracks.Modalities[i] = (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual; }
            s.W.AddComponent(s.Officer, tracks);
            s.P.Hunt = 1; s.P.Look = look;
            bool stopped = false, childTouched = false;
            for (int i = 0; i < 6000 && s.Last == NodeStatus.Running; i++)
            {
                s.Tick();
                stopped |= s.W.GetComponentRO<Custody>(twin).Searched != 0;
                childTouched |= CustodyRules.InCustody(s.W, child);
            }
            Assert.True(stopped, "the first man who looks like that is stopped and searched");
            Assert.False(childTouched);
            Assert.False(CustodyRules.InCustody(s.W, twin), "nothing on him: he is let go");
            Assert.Equal((NodeStatus.Success, true, false), (s.Last, s.Seated(s.Suspect), s.Seated(twin)));
        }

        /// <summary>The search: the place itself, six points round it, six farther out, none twice.</summary>
        [Fact]
        public void CE13381_TheSearch_GoesOutwards()
        {
            var c = new Vector3(100f, 50f, 0f);
            Assert.Equal(c, ArrestBehavior.SearchPoint(c, 0));
            var seen = new System.Collections.Generic.List<Vector3>();
            for (int leg = 1; leg < ArrestBehavior.Legs; leg++)
            {
                var at = ArrestBehavior.SearchPoint(c, leg);
                Assert.Equal(leg <= ArrestBehavior.RingPoints ? ArrestBehavior.RingM : 2f * ArrestBehavior.RingM, Vector3.Distance(at, c), 2);
                foreach (var o in seen) Assert.True(Vector3.Distance(o, at) > 5f);
                seen.Add(at);
            }
        }

        /// <summary>His interaction channel's executors (embark / disembark), dispatched as <c>InteractionDispatcher</c> does.</summary>
        private sealed class InteractionExecutors
        {
            private readonly EmbarkExecutor _in = new();
            private readonly DisembarkExecutor _out = new();
            private readonly PickUpExecutor _take = new();   // ⭐ CE-13395
            private uint _entered;

            public void Run(EntityRepository w, Entity e)
            {
                ref var c = ref w.GetComponentRW<InteractionChannel>(e);
                if (c.Status != NodeStatus.Running) return;
                IActionExecutor<InteractionChannel>? ex = c.ActiveAction == BehaviorConstants.ActionIdEmbark ? _in : c.ActiveAction == BehaviorConstants.ActionIdDisembark ? _out : c.ActiveAction == BehaviorConstants.ActionIdPickUp ? _take : null;
                if (ex == null) return;
                if (_entered != c.ActionInstanceId) { ex.OnEnter(e, ref c, w); _entered = c.ActionInstanceId; }
                ex.Execute(e, ref c, w, 0.1f);
            }
        }

        /// <summary>⭐ <c>CE-13416</c> — a man stepping out of a car is not cuffed in its doorway: the officer waits until he is out, then arrests him. 🔴 Red-proof (compiling): the wait removed ⇒ cuffed on the crossing.</summary>
        [Fact]
        public void CE13416_AManInADoorway_IsCuffedOnceHeIsOut()
        {
            var s = new Scene(held: true, complies: true);
            s.W.AddComponent(s.Suspect, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle, Duration = 60f });
            s.Run(20);
            Assert.False(CustodyRules.IsRestrained(s.W, s.Suspect));
            s.W.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(s.Suspect);
            s.Run(40);
            Assert.True(CustodyRules.IsRestrained(s.W, s.Suspect));
        }

        /// <summary>
        /// ⭐ A held man: the officer gets out, cuffs him, searches him, walks him to the car, seats him in the back and boards — and ends in Success with both aboard.
        /// 🔴 Red-proofs: the restrain ask dropped; the prisoner not seated (<c>SeatIn</c> skipped).
        /// </summary>
        [Fact]
        public void CE13375_AHeldMan_IsCuffed_Searched_SeatedAndDrivenOff()
        {
            var w = new Scene(held: true);
            bool cuffedBeforeSearched = false;
            for (int i = 0; i < 1500 && w.Last == NodeStatus.Running; i++)
            {
                w.Tick();
                if (CustodyRules.IsRestrained(w.W, w.Suspect) && w.W.GetComponentRO<Custody>(w.Suspect).Searched == 0) cuffedBeforeSearched = true;
            }
            Assert.Equal(NodeStatus.Success, w.Last);
            var custody = w.W.GetComponentRO<Custody>(w.Suspect);
            Assert.Equal((1, 1, w.Officer), ((int)custody.Restrained, (int)custody.Searched, custody.HeldBy));
            Assert.True(cuffedBeforeSearched);
            Assert.True(w.Seated(w.Suspect) && w.Seated(w.Officer));
            Assert.Equal(w.Car, w.W.GetComponentRO<IsEmbarkedTag>(w.Suspect).VehicleEntity);
            Assert.True(w.W.GetComponentRO<IsEmbarkedTag>(w.Suspect).Seat > w.W.GetComponentRO<IsEmbarkedTag>(w.Officer).Seat, "he sits behind");
        }

        /// <summary>⭐ <c>CE-13395</c> — the officer is a man with hands and pockets, the world knows a lying bag; answers a maker of pistols lying on the ground.</summary>
        private static System.Func<Vector3, Entity> Evidence(Scene w)
        {
            foreach (var reg in new System.Action[]
            {
                () => { if (!w.W.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>()) w.W.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>(); },
                () => { if (!w.W.IsComponentTypeRegistered<WeaponSystemParams>()) w.W.RegisterComponent<WeaponSystemParams>(); },
                () => { if (!w.W.IsComponentTypeRegistered<Mountable>()) w.W.RegisterComponent<Mountable>(); },
                () => { if (!w.W.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) w.W.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>(); },
            }) reg();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var lying = new Fdp.Interfaces.TkbTemplate("Handbag", Bags.LyingType);
            lying.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HandItemDto { LiesSeconds = 3600f, Laid = true });
            db.Register(lying);
            w.W.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var person = new Fdp.Interfaces.TkbTemplate("Person", 9602); person.AddDescriptor(Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier());
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w.W, w.Officer, person);
            w.W.AddComponent(w.Officer, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            w.W.AddComponent(w.Officer, default(BehaviorState)); w.W.SetAuthority<BehaviorState>(w.Officer, true);   // his brain runs here: the bag comes to his hand
            var gun = new Fdp.Interfaces.TkbTemplate("Gun", 9603);
            gun.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSystemDto { MountKinds = Fdp.Toolkit.Tkb.Domain.MountKinds.Ground | Fdp.Toolkit.Tkb.Domain.MountKinds.Carried,
                                                                           Portable = Fdp.Toolkit.Tkb.Domain.WeaponPortability.OneMan, FireWhileCarried = true });
            return at =>
            {
                var e = w.W.CreateEntity();
                w.W.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                w.W.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 15 });
                new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(w.W, e, gun);
                return e;
            };
        }

        /// <summary>
        /// ⭐ <c>CE-13395</c> with <c>CE-13396</c> — a man stopped for his looks, whose hands and pockets are empty: the pistol he let go of when he gave up lies beside him and he is arrested; with nothing there he is let go.
        /// 🔴 Red-proof (compiling): what lies there not asked ⇒ the gunman walks free.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13395_WhatHeLetGoOf_CountsAsFoundOnHim(bool pistolLies)
        {
            var w = new Scene(held: true);
            var weapon = Evidence(w);
            if (pistolLies) weapon(new Vector3(21f, 1f, 0f));
            w.P.Look = 1;
            for (int i = 0; i < 2000 && w.Last == NodeStatus.Running && !(w.S.Phase == (byte)ArrestBehavior.Phase.Hunt); i++) w.Tick();
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.Equal(pistolLies, w.Seated(w.Suspect));
            Assert.Equal(pistolLies, CustodyRules.IsRestrained(w.W, w.Suspect));
        }

        /// <summary>
        /// ⭐ <c>CE-13479</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §18.4) — looking for a robber, he finds a man with a weapon and no bag: the man stays cuffed, in NOBODY's hands, so he waits
        /// there for the second car instead of walking after the hunting officer. 🔴 Red-proof (compiling): the LeaveHeld ask removed ⇒ the officer still holds him.
        /// </summary>
        [Fact]
        public void CE13479_AnArmedLookalike_IsLeftWhereHeStands_StillCuffed()
        {
            var w = new Scene(held: true);
            var pistol = Evidence(w)(new Vector3(20f, 0f, 0f));
            var person = new Fdp.Interfaces.TkbTemplate("Person", 9604); person.AddDescriptor(Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier());
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w.W, w.Suspect, person);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(w.W, pistol, w.Suspect));
            w.P.Look = 1; w.P.Bag = 1;
            for (int i = 0; i < 2000 && w.Last == NodeStatus.Running && w.S.Phase != (byte)ArrestBehavior.Phase.Hunt; i++) w.Tick();
            Assert.Equal((byte)ArrestBehavior.Phase.Hunt, w.S.Phase);
            for (int i = 0; i < 3; i++) w.Tick();
            Assert.True(CustodyRules.IsRestrained(w.W, w.Suspect));
            Assert.True(w.W.GetComponentRO<Custody>(w.Suspect).HeldBy.IsNull, "nobody holds him: he stands");
        }

        /// <summary>
        /// ⭐ <c>CE-13479</c> — the second car's officer takes the man nobody leads, not the nearer one another officer is walking to his own car, nor one already seated in a car. With only those there, he goes home.
        /// 🔴 Red-proofs (compiling): whose hands he is in not asked · the seated man not passed over · a man cuffed already not taken over ⇒ he follows nobody and is never seated.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13479_TheSecondOfficer_TakesTheManNobodyLeads(bool oneIsFree)
        {
            var w = new Scene(held: true);
            var colleague = w.Man(new Vector3(20f, 1f, 0f));
            w.W.GetComponentRW<SimTransform>(w.Suspect).Position = new Vector3(26f, 0f, 0f);
            w.W.SetComponent(w.Suspect, oneIsFree ? new Custody { Restrained = 1 } : default);
            var led = w.Man(new Vector3(20f, 0f, 0f));
            w.W.AddComponent(led, new Custody { Restrained = 1, HeldBy = colleague });
            var car = w.Man(new Vector3(21f, 3f, 0f));
            w.W.AddComponent(car, new PassengerBuffer());
            var seated = w.Man(new Vector3(21f, 3f, 0f));
            w.W.AddComponent(seated, new Custody { Restrained = 1 });
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(w.W, seated, car));
            w.Run(200);
            Assert.Equal((oneIsFree ? NodeStatus.Success : NodeStatus.Failure, oneIsFree), (w.Last, w.Seated(w.Suspect)));
            Assert.False(w.Seated(led));
            Assert.Equal(colleague, w.W.GetComponentRO<Custody>(led).HeldBy);
            Assert.Equal(car, w.W.GetComponentRO<IsEmbarkedTag>(seated).VehicleEntity);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13395</c> (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c DP-6) — a bag and a pistol lie by the man he arrests: he picks both up after the search, puts the pistol out of his hands, and the
        /// arrest goes on to its end. A rifle lying across the street is not his business. 🔴 Red-proofs (compiling): the Collect phase skipped ⇒ both lie there · its reach not asked ⇒ he walks off for the rifle.
        /// </summary>
        [Fact]
        public void CE13395_WhatLiesByTheArrestedMan_TheOfficerPicksUp()
        {
            var w = new Scene(held: true);
            var Weapon = Evidence(w);
            var pistol = Weapon(new Vector3(22f, 1f, 0f));
            var across = Weapon(new Vector3(20f, 9f, 0f));
            var bag = w.W.CreateEntity();
            w.W.AddComponent(bag, new SimTransform { Position = new Vector3(19f, -2f, 0f), Rotation = Quaternion.Identity });
            w.W.AddComponent(bag, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Ammo = Bags.LyingType, Warhead = Fdp.Toolkit.Combat.Components.WarheadRound.Landed | Fdp.Toolkit.Combat.Components.WarheadRound.Lingers, FuzeRemaining = 3600f, OriginalShooter = w.Driver });

            for (int i = 0; i < 2000 && w.Last == NodeStatus.Running; i++) w.Tick();
            Assert.Equal(NodeStatus.Success, w.Last);
            Assert.True(w.Seated(w.Suspect));
            Assert.False(w.W.IsAlive(bag));
            Assert.Equal(Fdp.Toolkit.Combat.Components.HeldItemKind.Bag, HeldItems.Of(w.W, w.Officer));
            Assert.Equal(w.Driver, Bags.OwnerOf(w.W, w.Officer));                                   // whose it is stays known
            Assert.True(w.Seated(pistol) && w.W.GetComponentRO<IsEmbarkedTag>(pistol).VehicleEntity == w.Officer);
            Assert.True(CarryStations.IsConcealed(w.W, pistol), "out of his hands");
            Assert.False(w.Seated(across));
        }

        /// <summary>
        /// ⭐⭐ The leash: a prisoner who stops is waited for, never walked away from, and the escort walks at a walking pace even when the officer is alarmed.
        /// 🔴 Red-proofs: the wait bound back at 6 m · the escort move asked as a Tactical one (re-paced to a rush under alarm).
        /// </summary>
        [Fact]
        public unsafe void CE13375_TheEscort_WaitsForHisPrisoner_AndWalksEvenWhenAlarmed()
        {
            var w = new Scene(held: true);
            w.W.AddComponent(w.Officer, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            w.W.AddComponent(w.Officer, new Fdp.Toolkit.Behavior.Components.RecentSenses());
            void Alarm()   // shot at all the way
            {
                ref var r = ref w.W.GetComponentRW<Fdp.Toolkit.Behavior.Components.RecentSenses>(w.Officer);
                r.NearMiss = w.W.HasSingleton<GlobalTime>() ? w.W.GetSingleton<GlobalTime>().TotalTime + 0.1 : 0.1;
                r.SeenMask |= 1u << (int)Fdp.Toolkit.Perception.Events.SensorChange.NearMiss;
            }
            for (int i = 0; i < 1500 && w.S.Phase != (byte)ArrestBehavior.Phase.Lead; i++) { Alarm(); w.Tick(); }
            Assert.Equal((byte)ArrestBehavior.Phase.Lead, w.S.Phase);
            Assert.True(TacticalGait.Threatened(w.W, w.Officer), "the alarm is heard");
            w.Follows = false;
            w.W.GetComponentRW<SimTransform>(w.Car).Position = new Vector3(-40f, 0f, 0f);   // a long way still to walk
            float asked = 0f, farthest = 0f;
            for (int i = 0; i < 300; i++)
            {
                Alarm();
                w.Tick();
                var loco = w.W.GetComponentRO<LocomotionChannel>(w.Officer);
                if (loco.ActiveAction == NavigationConstants.ActionIdMoveTo) asked = System.MathF.Max(asked, ((MoveToParams*)loco.Params)->Speed);
                farthest = System.MathF.Max(farthest, Vector3.Distance(w.W.GetComponentRO<SimTransform>(w.Officer).Position.AsVector3, w.W.GetComponentRO<SimTransform>(w.Suspect).Position.AsVector3));
            }
            Assert.InRange(asked, 0.1f, 1.6f);
            Assert.InRange(farthest, 2f, 3.3f);
        }

        /// <summary>
        /// ⭐ A held man walking after his holder asks for a new move no sooner than every <see cref="HeldBehavior.RetargetSeconds"/>: each ask drops the path being planned.
        /// 🔴 Red-proof: the time bound dropped.
        /// </summary>
        [Fact]
        public void CE13375_AHeldMan_DoesNotReplanEveryStepHisHolderTakes()
        {
            var w = new Scene(held: true);
            w.W.GetComponentRW<Custody>(w.Suspect).Restrained = 1;
            w.W.GetComponentRW<Custody>(w.Suspect).HeldBy = w.Officer;
            var p = default(HeldBehavior.HeldParams);
            var st = default(HeldBehavior.HeldState);
            W0(w, 1.0);
            var at = new Vector3(20f, 10f, 0f);
            w.W.GetComponentRW<SimTransform>(w.Officer).Position = at;
            uint first = Ask();
            for (int i = 1; i <= 10; i++)   // 1 s of his holder walking away
            {
                W0(w, 1.0 + 0.1 * i);
                w.W.GetComponentRW<SimTransform>(w.Officer).Position = at + new Vector3(0f, 0.3f * i, 0f);
                Assert.Equal(first, Ask());
            }
            W0(w, 1.0 + HeldBehavior.RetargetSeconds + 0.1);
            Assert.NotEqual(first, Ask());

            uint Ask()
            {
                HeldBehavior.HeldStill(ref p, ref st, w.Suspect, w.W);
                return w.W.GetComponentRO<LocomotionChannel>(w.Suspect).ActionInstanceId;
            }
            static void W0(Scene s, double t)
            {
                s.W.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f });
                s.W.SetSimulationTime((float)t);
            }
        }

        /// <summary>⭐⭐ <c>CE-13472</c> — a man in custody is on his FEET, whatever stance he came in, and in cuffs he walks BESIDE the man who leads him: on the side he is on, 0.7 m off his shoulder and level with
        /// where he will be. 🔴 Before: to 1.5 m behind him, in the stance he hid in.</summary>
        [Fact]
        public unsafe void CE13472_AHeldMan_StandsUp_AndWalksAtHisEscortsSide()
        {
            var w = new Scene(held: true);
            w.W.AddComponent(w.Suspect, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
            var p = default(HeldBehavior.HeldParams);
            var st = default(HeldBehavior.HeldState);
            w.W.SetSingleton(new GlobalTime { TotalTime = 1.0, DeltaTime = 0.1f, TimeScale = 1f }); w.W.SetSimulationTime(1f);
            HeldBehavior.HeldStill(ref p, ref st, w.Suspect, w.W);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, w.W.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(w.Suspect).TargetStance);

            w.W.GetComponentRW<Custody>(w.Suspect).Restrained = 1;
            w.W.GetComponentRW<Custody>(w.Suspect).HeldBy = w.Officer;
            w.W.GetComponentRW<SimTransform>(w.Suspect).Position = new Vector3(8f, 1f, 0f);    // to the officer's left
            w.W.GetComponentRW<SimTransform>(w.Officer).Position = new Vector3(10f, 0f, 0f);   // walking east at 1.4 m/s
            if (w.W.HasComponent<SimVelocity>(w.Officer)) w.W.GetComponentRW<SimVelocity>(w.Officer).Linear = new Vector3(1.4f, 0f, 0f);
            else w.W.AddComponent(w.Officer, new SimVelocity { Linear = new Vector3(1.4f, 0f, 0f) });
            HeldBehavior.HeldStill(ref p, ref st, w.Suspect, w.W);
            var loco = w.W.GetComponentRO<LocomotionChannel>(w.Suspect);
            var to = ((MoveToParams*)loco.Params)->Destination;
            Assert.True(to.X > 12f && System.MathF.Abs(to.Y - HeldBehavior.BesideM) < 0.01f, $"ahead and at his left shoulder: {to}");
        }

        /// <summary>⭐ Nobody in custody (a released man stands there): he gets out, finds nobody, gets back in — Failure, and nobody is cuffed. 🔴 Red-proof: <c>NearestHeld</c> taking any man.</summary>
        [Fact]
        public void CE13375_WithNobodyHeld_TheArrestFails_AndHeBoardsAgain()
        {
            var w = new Scene(held: false);
            w.Run(60);
            Assert.Equal(NodeStatus.Failure, w.Last);
            Assert.True(w.Seated(w.Officer));
            Assert.False(w.Seated(w.Suspect));
            Assert.False(CustodyRules.IsRestrained(w.W, w.Suspect));
        }

        /// <summary>⭐ A held man who does not comply is told to surrender, and after 30 s the job fails: never cuffed, never seated. 🔴 Red-proof: the comply wait dropped.</summary>
        [Fact]
        public void CE13375_AManWhoWillNotComply_IsTold_AndAfter30s_TheArrestFails()
        {
            var w = new Scene(held: true, complies: false);
            bool told = false;
            for (int i = 0; i < 900 && w.Last == NodeStatus.Running; i++)
            {
                w.Tick();
                foreach (var e in w.W.ReadManagedEvents<AssignTacticalIntentEvent>())
                    told |= e.Entity == w.Suspect && e.IntentId == Hrot.Map.Definitions.Behavior.BehaviorNames.Surrender && e.Origin == BehaviorOrigin.Reaction;
                if (i == 250) Assert.Equal(NodeStatus.Running, w.Last);
            }
            Assert.True(told);
            Assert.Equal(NodeStatus.Failure, w.Last);
            Assert.False(CustodyRules.IsRestrained(w.W, w.Suspect));
            Assert.True(w.Seated(w.Officer));
        }
    }
}

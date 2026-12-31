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

            private Entity Man(Vector3 at)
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
                if (Follows && !Seated(Suspect) && CustodyRules.IsRestrained(W, Suspect) && !Seated(Officer))
                    W.GetComponentRW<SimTransform>(Suspect).Position = Pos(Officer) + new Vector3(0.8f, 0f, 0f);
                W.Bus.SwapBuffers();
                _custody.Execute(W, 0.1f);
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
            private uint _entered;

            public void Run(EntityRepository w, Entity e)
            {
                ref var c = ref w.GetComponentRW<InteractionChannel>(e);
                if (c.Status != NodeStatus.Running) return;
                IActionExecutor<InteractionChannel>? ex = c.ActiveAction == BehaviorConstants.ActionIdEmbark ? _in : c.ActiveAction == BehaviorConstants.ActionIdDisembark ? _out : null;
                if (ex == null) return;
                if (_entered != c.ActionInstanceId) { ex.OnEnter(e, ref c, w); _entered = c.ActionInstanceId; }
                ex.Execute(e, ref c, w, 0.1f);
            }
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

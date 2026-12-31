using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Blueprints.Partitioning;
using Hrot.CGF.Configuration;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.Map.Common;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    public sealed partial class ArrestBehaviorTests
    {
        /// <summary>
        /// ⭐ <c>CE-13375</c> — the guard's <c>HoldAndCall</c> and a thief on his <c>Surrender</c> task, in the real brain phase under the same checks: detained, then ONE report.
        /// 🔴 Red-proof: the once-flag dropped.
        /// </summary>
        [Fact]
        public void CE13375_TheGuard_InTheBrainPhase_DetainsAndReportsOnce()
        {
            var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            BlueprintTierTable.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<StanceIntent>()) w.RegisterComponent<StanceIntent>();
            w.SetSingletonManaged<IGeographicTransform>(UtmTransform.AtOrigin(0.0, 0.0, 0.0));
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var brain = new BrainTickSystem(registry);
            var custody = new CustodySystem();

            int net = 700;
            Entity Man(float x)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                w.AddComponent(e, new NetworkIdentity { Value = ++net });
                w.AddComponent(e, new LocomotionChannel());
                w.AddComponent(e, new BehaviorState());
                w.AddComponent(e, new StanceIntent());
                return e;
            }
            var thief = Man(1f);     // 701
            var guard = Man(0f);
            var hq = Man(50f);
            CivilianMind.Ensure(w, thief);
            CivilianMind.Ensure(w, guard);

            int reports = 0;
            double t = 0; long frame = 0;
            void Tick()
            {
                t += 0.1;
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f, FrameNumber = ++frame });
                w.SetSimulationTime((float)t);
                if (ParallelReadCheck.HasDeclarations) w.Tick();
                w.Bus.SwapBuffers();
                if (ParallelReadCheck.HasDeclarations) w.CaptureLastTick();
                foreach (var n in w.ReadManagedEvents<Fdp.Toolkit.Squad.Command.SquadReportNotification>())
                    if (n.Report.Subtype == (byte)Fdp.Toolkit.Squad.Command.RequestKind.SuspectHeld) reports++;
                ingress.Execute(w, 0.1f);
                custody.Execute(w, 0.1f);
                brain.Execute(w, 0.1f);
                w.FlushCommandBuffers();
            }

            // the HQ is recognised by the behaviour it runs
            w.GetComponentRW<BehaviorState>(hq).ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.SupportCommand);
            w.Bus.PublishManaged(new AssignBehaviorEvent { Entity = thief, BehaviorName = BehaviorNames.Surrender, JsonParams = "{}", Origin = BehaviorOrigin.Superior });
            w.Bus.PublishManaged(new AssignBehaviorEvent { Entity = guard, BehaviorName = BehaviorNames.HoldAndCall, JsonParams = "{\"suspect\":701}", Origin = BehaviorOrigin.Superior });
            for (int i = 0; i < 80; i++) Tick();

            Assert.True(CustodyRules.IsDetained(w, thief));
            Assert.Equal(1, reports);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13375</c> — THE PAIR AS THE NODE RUNS IT: the officer's <c>Arrest</c> and the prisoner's <c>Held</c> (from his civilian standing orders) ticked by the real brain
        /// phase, their walks their own. ⭐ The prisoner has NO task: <c>Held</c> starts in an empty task slot. ⭐ Run with <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c>: an undeclared cross-entity read in either brain throws here.
        /// 🔴 Red-proof: <c>Held</c>'s walk not issued ⇒ the officer waits for him for ever.
        /// </summary>
        [Fact]
        public unsafe void CE13375_TheOfficerAndHisPrisoner_InTheBrainPhase_EndInTheCar()
        {
            var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            BlueprintTierTable.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<StanceIntent>()) w.RegisterComponent<StanceIntent>();
            w.SetSingletonManaged<IGeographicTransform>(UtmTransform.AtOrigin(0.0, 0.0, 0.0));
            var registry = new BehaviorRegistry();
            CgfBehaviorSetup.LoadFromAiAssembly(registry);
            var ingress = new BehaviorIngressSystem(registry);
            var brain = new BrainTickSystem(registry);
            var custody = new CustodySystem();
            var embark = new EmbarkationSystem();
            var hands = new InteractionExecutors();

            int net = 500;
            Entity At(Vector3 at)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                w.AddComponent(e, new NetworkIdentity { Value = ++net });
                return e;
            }
            Entity Man(Vector3 at)
            {
                var e = At(at);
                w.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
                w.AddComponent(e, new LocomotionChannel());
                w.AddComponent(e, new InteractionChannel());
                w.AddComponent(e, new BehaviorState());
                w.AddComponent(e, new StanceIntent());
                return e;
            }

            var car = At(Vector3.Zero);
            // (car is network id 501, named in the order below)
            w.AddComponent(car, new PassengerBuffer());
            var driver = Man(Vector3.Zero);
            var officer = Man(Vector3.Zero);
            var thief = Man(new Vector3(20f, 0f, 0f));
            CivilianMind.Ensure(w, thief);
            Gestures.Set(w, thief, GestureKind.HandsUp);
            w.AddComponent(thief, new Custody { Detained = 1 });
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(w, driver, car));
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(w, officer, car));

            double t = 0; long frame = 0;
            bool held = false, cuffed = false;
            void Move(Entity e)
            {
                if (w.HasComponent<IsEmbarkedTag>(e)) return;
                var loco = w.GetComponentRO<LocomotionChannel>(e);
                if (loco.ActiveAction != NavigationConstants.ActionIdMoveTo || loco.Status != NodeStatus.Running) return;
                var move = *(MoveToParams*)loco.Params;
                var from = w.GetComponentRO<SimTransform>(e).Position.AsVector3;
                var d = move.Destination - from;
                if (d.Length() <= System.MathF.Max(0.5f, move.ArrivalRadius)) { w.GetComponentRW<LocomotionChannel>(e).Status = NodeStatus.Success; return; }
                w.GetComponentRW<SimTransform>(e).Position = from + Vector3.Normalize(d) * System.MathF.Min(d.Length(), 0.14f);
            }
            void Tick()
            {
                t += 0.1;
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f, FrameNumber = ++frame });
                w.SetSimulationTime((float)t);
                if (ParallelReadCheck.HasDeclarations) w.Tick();
                w.Bus.SwapBuffers();
                if (ParallelReadCheck.HasDeclarations) w.CaptureLastTick();
                // ⭐ ONE swap a tick, as the node: what the brains publish is read next tick by ingress (the SOP's Held reaction), custody and embarkation
                ingress.Execute(w, 0.1f);
                custody.Execute(w, 0.1f);
                embark.Execute(w, 0.1f);
                brain.Execute(w, 0.1f);
                w.FlushCommandBuffers();
                hands.Run(w, officer);
                Move(officer);
                Move(thief);
                w.FlushCommandBuffers();
                held |= registry.TryGetName(w.GetComponent<BehaviorState>(thief).ActiveBehaviorHash, out var n) && n == BehaviorNames.Held;
                cuffed |= Gestures.Of(w, thief) == GestureKind.Cuffed;
            }

            w.Bus.PublishManaged(new AssignSopEvent { Entity = thief, BehaviorName = "CivilianSop", JsonParams = "{}", Origin = BehaviorOrigin.Superior });
            w.Bus.PublishManaged(new AssignBehaviorEvent { Entity = officer, BehaviorName = BehaviorNames.Arrest,
                JsonParams = "{\"vehicle\":501,\"scene\":[20,0,0]}", Origin = BehaviorOrigin.Superior });
            for (int i = 0; i < 2000 && !(w.HasComponent<IsEmbarkedTag>(thief) && w.HasComponent<IsEmbarkedTag>(officer) && i > 50); i++) Tick();

            Assert.True(held, "his standing orders ran Held");
            Assert.True(cuffed);
            Assert.Equal(car, w.GetComponentRO<IsEmbarkedTag>(thief).VehicleEntity);
            Assert.True(w.HasComponent<IsEmbarkedTag>(officer));
        }
    }
}

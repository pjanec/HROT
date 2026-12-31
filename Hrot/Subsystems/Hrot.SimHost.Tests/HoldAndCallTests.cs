using System.Collections.Generic;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Squad.Command;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-13375</c> (D10) — the guard: he detains a man who has given up and phones it in, once.</summary>
    public sealed class HoldAndCallTests
    {
        private static (EntityRepository W, Entity Guard, Entity Thief, Entity Hq) World(bool complies, bool hq = true)
        {
            var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            Entity At(float x)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                return e;
            }
            var guard = At(0f);
            w.AddComponent(guard, new LocomotionChannel());
            var thief = At(1f);
            if (complies) Gestures.Set(w, thief, GestureKind.HandsUp);
            var dispatch = Entity.Null;
            if (hq)
            {
                dispatch = At(50f);
                w.AddComponent(dispatch, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.SupportCommand) });
            }
            return (w, guard, thief, dispatch);
        }

        private static List<RequestKind> Run(EntityRepository w, Entity guard, Entity thief, int ticks, out NodeStatus last)
        {
            var custody = new CustodySystem();
            var p = new HoldAndCallBehavior.HoldAndCallParams { Suspect = thief };
            var s = new HoldAndCallBehavior.HoldAndCallState();
            var calls = new List<RequestKind>();
            last = NodeStatus.Running;
            for (int i = 0; i < ticks; i++)
            {
                w.SetSingleton(new GlobalTime { TotalTime = (i + 1) * 0.1, DeltaTime = 0.1f, TimeScale = 1f });
                w.SetSimulationTime((i + 1) * 0.1f);
                last = HoldAndCallBehavior.Tick(ref p, ref s, guard, w);
                w.Bus.SwapBuffers();
                foreach (var n in w.ReadManagedEvents<SquadReportNotification>()) calls.Add((RequestKind)n.Report.Subtype);
                custody.Execute(w, 0.1f);
                w.FlushCommandBuffers();
            }
            return calls;
        }

        /// <summary>🔴 Red-proofs: the Detain ask dropped; the once-flag dropped ⇒ a call every tick.</summary>
        [Fact]
        public void CE13375_AManWhoGaveUp_IsDetained_AndReportedOnce()
        {
            var (w, guard, thief, _) = World(complies: true);
            var calls = Run(w, guard, thief, 40, out var last);
            var custody = w.GetComponentRO<Custody>(thief);
            Assert.Equal((1, guard), ((int)custody.Detained, custody.HeldBy));
            Assert.Equal(new[] { RequestKind.SuspectHeld }, calls.ToArray());
            Assert.Equal(NodeStatus.Running, last);   // he holds him until somebody takes over
        }

        /// <summary>⭐ The gate: a man who does not comply is not detained and nobody is called. With no HQ he is still detained, and nothing throws.
        /// 🔴 Red-proof: the comply test dropped and the call made before the hold.</summary>
        [Fact]
        public void CE13375_ANonComplyingMan_IsNeitherHeldNorReported_AndNoHqMeansNoCall()
        {
            var (w, guard, thief, _) = World(complies: false);
            Assert.Empty(Run(w, guard, thief, 40, out _));
            Assert.False(CustodyRules.InCustody(w, thief));

            var (w2, guard2, thief2, _) = World(complies: true, hq: false);
            Assert.Empty(Run(w2, guard2, thief2, 40, out _));
            Assert.True(CustodyRules.IsDetained(w2, thief2));
        }
    }
}

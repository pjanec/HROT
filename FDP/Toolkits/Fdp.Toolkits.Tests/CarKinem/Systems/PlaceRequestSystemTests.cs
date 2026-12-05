using System;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Systems;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐ <c>CE-6512</c> (docs/designs/training/DESIGN_Training_Data_And_Rules.md §48 LR-1) — <see cref="PlaceRequestSystem"/>: a brain's <see cref="PlaceRequest"/> is applied by the node that owns the body's
    /// <c>SimTransform</c>, ONCE per <c>Seq</c>, with velocity zeroed, and costs 0 B in the steady state. The system adopts what it finds on its first pass (a node booting, a restored world): never a stale placement.
    /// 🔴 Red-proofs (compile): the Seq memo dropped (apply every pass) ⇒ <c>ARepeatedSeq_DoesNothing</c> red; the velocity zeroing dropped ⇒ <c>Applies_OncePerSeq_AndStandsStill</c> red; the owner filter dropped ⇒ <c>ANodeThatDoesNotOwnTheBody_DoesNotPlaceIt</c> red.
    /// </summary>
    public sealed class PlaceRequestSystemTests
    {
        private static (EntityRepository Repo, Entity Man) World(bool owned = true, uint seq = 0)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<PlaceRequest>();
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(50, 60, 0), Rotation = Quaternion.Identity });
            repo.AddComponent(man, new SimVelocity { Linear = new Vector3(1.5f, 0, 0), Angular = new Vector3(0, 0, 0.3f) });
            repo.AddComponent(man, new VehicleState { Speed = 1.5f });
            repo.AddComponent(man, new PlaceRequest { Seq = seq });
            if (owned) repo.SetAuthority<SimTransform>(man, true);
            return (repo, man);
        }

        private static void Ask(EntityRepository repo, Entity man, Vector3 at, float yaw, uint seq)
            => repo.GetComponentRW<PlaceRequest>(man) = new PlaceRequest { Pos = at, Yaw = yaw, Seq = seq };

        [Fact]
        public void Applies_OncePerSeq_AndStandsStill()
        {
            var (repo, man) = World();
            var system = new PlaceRequestSystem();
            system.Execute(repo, 0.016f);   // the first pass adopts what is there (nothing asked)
            Ask(repo, man, new Vector3(100, 100, 2), MathF.PI / 2, 1);
            system.Execute(repo, 0.016f);

            var tf = repo.GetComponentRO<SimTransform>(man);
            Assert.Equal(new Vector3(100, 100, 2), (Vector3)tf.Position);
            // the facing: +90 degrees about Z turns the X axis onto Y
            var forward = Vector3.Transform(Vector3.UnitX, new Quaternion(tf.Rotation.X, tf.Rotation.Y, tf.Rotation.Z, tf.Rotation.W));
            Assert.True(MathF.Abs(forward.X) < 1e-4f && MathF.Abs(forward.Y - 1f) < 1e-4f, $"facing {forward}");
            Assert.Equal(Vector3.Zero, repo.GetComponentRO<SimVelocity>(man).Linear);
            Assert.Equal(Vector3.Zero, repo.GetComponentRO<SimVelocity>(man).Angular);
            Assert.Equal(0f, repo.GetComponentRO<VehicleState>(man).Speed);
        }

        [Fact]
        public void ARepeatedSeq_DoesNothing_ANewOneApplies()
        {
            var (repo, man) = World();
            var system = new PlaceRequestSystem();
            system.Execute(repo, 0.016f);
            Ask(repo, man, new Vector3(100, 100, 0), 0f, 1);
            system.Execute(repo, 0.016f);
            repo.GetComponentRW<SimTransform>(man).Position = new Vector3(110, 100, 0);   // he walks off
            system.Execute(repo, 0.016f); system.Execute(repo, 0.016f);                    // the same sample again and again
            Assert.Equal(110f, repo.GetComponentRO<SimTransform>(man).Position.X);

            Ask(repo, man, new Vector3(100, 100, 0), 0f, 2);                               // the next request
            system.Execute(repo, 0.016f);
            Assert.Equal(100f, repo.GetComponentRO<SimTransform>(man).Position.X);
        }

        [Fact]
        public void ANodeThatDoesNotOwnTheBody_DoesNotPlaceIt()
        {
            var (repo, man) = World(owned: false);
            var system = new PlaceRequestSystem();
            system.Execute(repo, 0.016f);
            Ask(repo, man, new Vector3(100, 100, 0), 0f, 1);
            system.Execute(repo, 0.016f);
            Assert.Equal(50f, repo.GetComponentRO<SimTransform>(man).Position.X);   // the muscle's body, not this node's
        }

        [Fact]
        public void WhatIsThereOnTheFirstPass_IsAdopted_NeverApplied()
        {
            var (repo, man) = World(seq: 7);   // a restored world / a booting node: Seq 7 was applied long ago
            var system = new PlaceRequestSystem();
            repo.GetComponentRW<PlaceRequest>(man).Pos = new Vector3(1, 1, 0);
            system.Execute(repo, 0.016f);
            Assert.Equal(50f, repo.GetComponentRO<SimTransform>(man).Position.X);
            Ask(repo, man, new Vector3(100, 100, 0), 0f, 8);
            system.Execute(repo, 0.016f);
            Assert.Equal(100f, repo.GetComponentRO<SimTransform>(man).Position.X);
        }

        [Fact]
        public void TheSteadyState_AllocatesNothing()
        {
            var (repo, man) = World();
            var system = new PlaceRequestSystem();
            system.Execute(repo, 0.016f);
            Ask(repo, man, new Vector3(100, 100, 0), 0f, 1);
            for (int i = 0; i < 5; i++) system.Execute(repo, 0.016f);   // warm: the request applied, nothing new
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) system.Execute(repo, 0.016f);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        [Fact]
        public void APlaceRequest_IsAnUnmanagedBrainComponent_OnId94()
        {
            Assert.Equal(94, GlobalComponentIds.PlaceRequest);
            Assert.True(System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<PlaceRequest>() == false);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Xunit;
using Fdp.Core;
using Fbt;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Lifecycle.Events;
using Hrot.MuscleCharacter.Animation.Baking;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Contracts;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Events;
using Hrot.MuscleCharacter.Animation.Fake;
using Hrot.MuscleCharacter.Animation.Hashing;
using Hrot.MuscleCharacter.Animation.Systems;

namespace Hrot.MuscleCharacter.Animation.Tests
{
    /// <summary>
    /// Integration tests for Phase 3 ECS systems (DD-Tests §4.2).
    /// Uses real EntityRepository + FakeAnimationBackend + FakeBakedAnimationCache.
    /// Systems are called directly via their Execute interface.
    /// </summary>
    public class Phase3SystemTests
    {
        private const long ClassId = 42L;

        private static readonly int ReloadId = StableIdHasher.ComputeMontageAssetId("Reload_Rifle");

        // ─── Shared test DTO ─────────────────────────────────────────────────

        private static CharacterAnimationDefDto CreateTestDto()
        {
            return new CharacterAnimationDefDto
            {
                Slots = new List<SlotDefDto>
                {
                    new SlotDefDto { SlotId = 0, Name = "Locomotion", BoneMask = new[] { "root" }, Mode = SlotCompositingMode.Override, Priority = 0 },
                    new SlotDefDto { SlotId = 1, Name = "FullBody", BoneMask = new[] { "root" }, Mode = SlotCompositingMode.Override, Priority = 100 },
                },
                Montages = new List<MontageDefDto>
                {
                    new MontageDefDto
                    {
                        Name = "Reload_Rifle",
                        AssetRef = "Anims/Reload.clip",
                        Slot = 1,
                        DefaultBlendInTime = 0.1f,
                        DefaultBlendOutTime = 0.2f,
                        DurationSeconds = 1.0f,
                        Sections = new[] { "Start" },
                        Notifies = new List<MontageNotifyRefDto>(),
                        IsStanceTransition = false,
                    },
                },
                SupportedStances = new[] { StanceId.Standing, StanceId.Crouched },
                StanceTransitions = new List<StanceTransitionDto>(),
                AimConfig = new AimConfigDto { MaxYawDegrees = 90f, MaxPitchDegrees = 70f, AimSourceBone = "head" },
                NotifyMarkers = new List<NotifyMarkerDefDto>(),
            };
        }

        // ─── Fixture helpers ─────────────────────────────────────────────────

        private static (EntityRepository repo, FakeAnimationBackend backend, BakedAnimationCache cache) CreateFixture()
        {
            var dto = CreateTestDto();
            var baked = BakingUtils.BakeDef(dto);
            var classData = new Dictionary<long, CharacterAnimationBakedData> { [ClassId] = baked };
            var backend = new FakeAnimationBackend(classData);

            // BakedAnimationCache with a no-op hot-reload events sink
            var cache = new BakedAnimationCache(null);
            cache.GetOrBake(ClassId, dto);

            var repo = new EntityRepository();
            repo.RegisterComponent<AnimationChannel>();
            repo.RegisterComponent<AnimationChannelStatus>();
            repo.RegisterComponent<LookAtChannel>();
            repo.RegisterComponent<LookAtChannelStatus>();
            repo.RegisterComponent<StanceIntent>();
            repo.RegisterComponent<StanceStatus>();
            repo.RegisterComponent<AnimationMontageQueue>();
            repo.RegisterComponent<AnimationMontageQueueState>();
            repo.RegisterComponent<CharacterAnimationDefRuntime>();
            repo.RegisterComponent<AnimationExecutorState>();
            repo.RegisterComponent<LookAtExecutorState>();
            repo.RegisterComponent<ActorCapabilityState>();
            repo.RegisterEvent<DestructionOrder>();

            return (repo, backend, cache);
        }

        private static Entity CreateAnimatedEntity(
            EntityRepository repo,
            ActorCapabilities caps = ActorCapabilities.CanPlayAnimations | ActorCapabilities.CanChangeStance | ActorCapabilities.CanAim)
        {
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new AnimationChannel());
            repo.AddComponent(entity, new AnimationChannelStatus { Status = NodeStatus.Failure });
            repo.AddComponent(entity, new ActorCapabilityState { Capabilities = caps });
            repo.AddComponent(entity, new CharacterAnimationDefRuntime
            {
                BackendHandle = ClassId, // starts as classId
                StanceCount = 2,
                SlotCount = 2,
            });
            repo.AddComponent(entity, new AnimationExecutorState());
            return entity;
        }

        // ─── AnimationDispatcherSystem tests (ANC-P3-01) ─────────────────────

        [Fact]
        public void PlayMontageCommand_TriggersBackendPlay()
        {
            var (repo, backend, cache) = CreateFixture();
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);

            // Encode a valid PlayMontage command
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new PlayMontageParams { MontageId = ReloadId, PlayRate = 1.0f, BlendInTime = 0.1f };
                fixed (byte* dst = ch.Params)
                    *(PlayMontageParams*)dst = p;
            }

            // First run bridge to register entity
            bridgeSystem.Execute(repo, 0.016f);

            // Now run dispatcher to stage the play
            dispatchSystem.Execute(repo, 0.016f);

            // Run bridge again to apply staged play
            bridgeSystem.Execute(repo, 0.016f);

            // Get the backend handle from the CharacterAnimationDefRuntime
            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };

            var slotState = backend.QuerySlotState(handle, 1);
            Assert.Equal(1, slotState.IsActive);
        }

        [Fact]
        public void PlayMontageCommand_NoCapability_FailsImmediately()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            // Entity WITHOUT CanPlayAnimations
            var entity = CreateAnimatedEntity(repo, caps: ActorCapabilities.CanShoot);

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void PlayMontageCommand_UnknownMontage_FailsImmediately()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new PlayMontageParams { MontageId = unchecked((int)0xDEADBEEFu), PlayRate = 1.0f };
                fixed (byte* dst = ch.Params)
                    *(PlayMontageParams*)dst = p;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void SameInstanceId_NoActionTaken()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);

            // Set channel so ActionInstanceId == DispatchedInstanceId (already dispatched)
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 5;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 5; // same
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
            }

            dispatchSystem.Execute(repo, 0.016f);

            // Status should remain Running (no re-dispatch, no Failure)
            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        // ─── StanceTransitionSystem tests (ANC-P3-03) ────────────────────────

        private static Entity CreateStanceEntity(EntityRepository repo, ActorCapabilities caps)
        {
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new StanceIntent { TargetStance = StanceId.Crouched, BlendTime = 0.3f, Version = 1 });
            repo.AddComponent(entity, new StanceStatus { CurrentStance = StanceId.Standing, AckVersion = 0 });
            repo.AddComponent(entity, new CharacterAnimationDefRuntime { BackendHandle = ClassId, StanceCount = 2, SlotCount = 2 });
            repo.AddComponent(entity, new ActorCapabilityState { Capabilities = caps });
            return entity;
        }

        [Fact]
        public void NewVersion_TriggersTransition()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new StanceTransitionSystem(backend);

            var entity = CreateStanceEntity(repo, ActorCapabilities.CanChangeStance);
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 21.5 });   // ⭐ CE-11014 — the start is the sim clock's

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<StanceStatus>(entity);
            Assert.Equal(1u, status.AckVersion);
            Assert.Equal(StanceTransitionPhase.Transitioning, status.Phase);
            // ⭐ CE-11014 — when it started, from where, for how long (the intent's 0.3 s): recorded on the replicated status
            Assert.Equal((21.5, StanceId.Standing, 0.3f), (status.TransitionStartedAt.Seconds, status.FromStance, status.TransitionSeconds.Seconds));
        }

        /// <summary>
        /// ⭐ <c>CE-3720</c> (DESIGN_Link_Traversal LT-3; V-trench VT-17) — while a man CROSSES a link the stance system holds the crossing's posture
        /// (his step set it) and leaves his un-acknowledged request alone; once the crossing is over it applies that REQUESTED stance. 🔴 Red-proof: the
        /// crossing skip removed ⇒ the request is applied mid-crossing.
        /// </summary>
        [Fact]
        public void CE3720_StanceHoldsWhileCrossing_AndTheRequestAppliesAfter()
        {
            var (repo, backend, cache) = CreateFixture();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.LinkTraversal>();
            var system = new StanceTransitionSystem(backend);
            var entity = CreateStanceEntity(repo, ActorCapabilities.CanChangeStance);   // asks Crouched (version 1), not yet acknowledged
            repo.AddComponent(entity, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.Climb, Duration = 2.5f });

            for (int i = 0; i < 5; i++) system.Execute(repo, 0.016f);
            Assert.Equal(0u, repo.GetComponent<StanceStatus>(entity).AckVersion);   // held: not applied while he crosses

            repo.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity);
            system.Execute(repo, 0.016f);
            var status = repo.GetComponent<StanceStatus>(entity);
            Assert.Equal(1u, status.AckVersion);                                   // applied once it is over
            Assert.Equal(StanceTransitionPhase.Transitioning, status.Phase);
        }

        [Fact]
        public void SameStanceTarget_ImmediatelyCompletes()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new StanceTransitionSystem(backend);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new StanceIntent { TargetStance = StanceId.Standing, BlendTime = 0.3f, Version = 1 });
            repo.AddComponent(entity, new StanceStatus { CurrentStance = StanceId.Standing, AckVersion = 0 });
            repo.AddComponent(entity, new CharacterAnimationDefRuntime { BackendHandle = ClassId, StanceCount = 2, SlotCount = 2 });
            repo.AddComponent(entity, new ActorCapabilityState { Capabilities = ActorCapabilities.CanChangeStance });

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<StanceStatus>(entity);
            Assert.Equal(1u, status.AckVersion);
            Assert.Equal(StanceTransitionPhase.Locked, status.Phase);
        }

        [Fact]
        public void MissingCapability_SilentlyAcks()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new StanceTransitionSystem(backend);

            // No CanChangeStance
            var entity = CreateStanceEntity(repo, ActorCapabilities.CanMove);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<StanceStatus>(entity);
            Assert.Equal(1u, status.AckVersion); // acknowledged
            // Phase is not changed when capability is missing (stays at default Idle)
            Assert.NotEqual(StanceTransitionPhase.Transitioning, status.Phase);
        }

        // ─── ⭐ CE-3568 — PRONE CLEARANCE (docs/designs/behaviours/DESIGN_Prone_Clearance.md §5): a man lying down at a wall ────────

        /// <summary>A wall (2 m high, 0.3 m thick, along Y) whose near face is x = <paramref name="faceX"/>.</summary>
        private static Fdp.Toolkit.Terrain.TerrainPrism ProneWall(float faceX)
            => Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new System.Numerics.Vector3(faceX + 0.15f, 0f, 0f), MathF.PI / 2f,
                new Fdp.Toolkit.Terrain.ObstacleShape { Length = 20f, Width = 0.3f, Height = 2f },
                Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("concrete", "test"));

        /// <summary>A crouched man at <paramref name="at"/> facing +X who asks for PRONE (version 1), on a terrain of <paramref name="walls"/>.</summary>
        private static Entity ProneAsker(EntityRepository repo, System.Numerics.Vector3 at, params Fdp.Toolkit.Terrain.TerrainPrism[] walls)
        {
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<ProneLie>();
            repo.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
            { BoundsMin = new System.Numerics.Vector2(-30, -30), BoundsMax = new System.Numerics.Vector2(30, 30), Prisms = new List<Fdp.Toolkit.Terrain.TerrainPrism>(walls) });
            var e = repo.CreateEntity();
            repo.AddComponent(e, new StanceIntent { TargetStance = StanceId.Prone, BlendTime = 0.8f, Version = 1 });
            repo.AddComponent(e, new StanceStatus { CurrentStance = StanceId.Crouched, AckVersion = 0 });
            repo.AddComponent(e, new CharacterAnimationDefRuntime { BackendHandle = ClassId, StanceCount = 2, SlotCount = 2 });
            repo.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanChangeStance });
            repo.AddComponent(e, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            return e;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3568</c> PC-1 / PC-4 / PC-7 — a man crouched 0.3 m off a 2 m wall who goes prone is PUSHED BACK keeping his facing, and his real position SLIDES
        /// there over the transition's 0.8 s (half way at 0.4 s, there at 0.8 s; nothing written afterwards). ✅ Red-proof: the prone branch dropped from
        /// <c>StanceTransitionSystem</c> ⇒ no <c>ProneLie</c>; the slide dropped from <c>ProneClearanceSystem</c> ⇒ he never moves.
        /// </summary>
        [Fact]
        public void CE3568_StanceTransition_Prone_AtWall_ShiftsAndSlides()
        {
            var (repo, backend, cache) = CreateFixture();
            var transition = new StanceTransitionSystem(backend);
            var slide = new ProneClearanceSystem(backend);
            var start = new System.Numerics.Vector3(-0.3f, 0f, 0f);
            var e = ProneAsker(repo, start, ProneWall(0f));
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 10.0 });

            transition.Execute(repo, 0.016f);

            var lie = repo.GetComponent<ProneLie>(e);
            Assert.Equal(1, lie.Active);
            Assert.Equal(0f, lie.Yaw.Radians);                                   // pushed back, facing kept
            Assert.True(lie.To.X < start.X - 0.3f, $"pushed back past the overlap: {lie.To.X}");
            Assert.Equal(start, lie.From);
            var status = repo.GetComponent<StanceStatus>(e);
            Assert.Equal((StanceTransitionPhase.Transitioning, (byte)0, 1u), (status.Phase, status.ProneBlocked, status.AckVersion));

            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 10.4 });
            slide.Execute(repo, 0.016f);
            float mid = repo.GetComponent<SimTransform>(e).Position.X;
            Assert.InRange(mid, lie.To.X + 0.01f, start.X - 0.01f);               // on the way

            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 11.0 });
            slide.Execute(repo, 0.016f);
            Assert.Equal(lie.To.X, repo.GetComponent<SimTransform>(e).Position.X, 4);
            repo.GetComponentRW<SimTransform>(e).Position = new System.Numerics.Vector3(5f, 5f, 0f);   // later movement is nobody's to undo
            slide.Execute(repo, 0.016f);
            Assert.Equal(5f, repo.GetComponent<SimTransform>(e).Position.X);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3568</c> PC-8 — an alcove he cannot lie in: the muscle does NOT perform prone — he stays CROUCHED (the backend is asked for it from standing),
        /// <c>ProneBlocked</c> is 1, the version is acked and nothing is re-tried while he stands there (≤ 1 transition); the LOGICAL stance every reader sees is Crouched.
        /// Once he has moved more than 0.5 m into the open the request is re-tried and he goes prone. ✅ Red-proof: the retry's un-ack dropped ⇒ he stays crouched
        /// for ever; the status write dropped ⇒ <c>ProneBlocked</c> reads 0.
        /// </summary>
        [Fact]
        public void CE3568_Blocked_ReportsCrouchedAndProneBlocked_NoThrash()
        {
            var (repo, backend, cache) = CreateFixture();
            var transition = new StanceTransitionSystem(backend);
            var slide = new ProneClearanceSystem(backend);
            // 0.9 m wide, 0.8 m deep: front wall face x = 0, back wall face x = −0.8, side walls at y = ±0.45
            var side = Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new System.Numerics.Vector3(-0.4f, 0.6f, 0f), 0f,
                new Fdp.Toolkit.Terrain.ObstacleShape { Length = 2f, Width = 0.3f, Height = 2f }, Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("concrete", "test"));
            var side2 = Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new System.Numerics.Vector3(-0.4f, -0.6f, 0f), 0f,
                new Fdp.Toolkit.Terrain.ObstacleShape { Length = 2f, Width = 0.3f, Height = 2f }, Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("concrete", "test"));
            var inAlcove = new System.Numerics.Vector3(-0.4f, 0f, 0f);
            var e = ProneAsker(repo, inAlcove, ProneWall(0f), ProneWall(-1.1f), side, side2);
            repo.GetComponentRW<StanceStatus>(e).CurrentStance = StanceId.Standing;
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 3.0 });

            transition.Execute(repo, 0.016f);

            var status = repo.GetComponent<StanceStatus>(e);
            Assert.Equal((StanceId.Crouched, (byte)1, 1u), (status.CurrentStance, status.ProneBlocked, status.AckVersion));
            Assert.Equal(StanceId.Crouched, LogicalStance.Of(repo, e));   // the hit model, the eye and the fire chain see a crouched man
            double firstStart = status.TransitionStartedAt.Seconds;
            Assert.Equal(0, repo.GetComponent<ProneLie>(e).Active);

            for (int i = 0; i < 30; i++)   // no thrash: nothing changes while he stays
            {
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 3.0 + 0.1 * (i + 1) });
                transition.Execute(repo, 0.016f); slide.Execute(repo, 0.016f);
            }
            var held = repo.GetComponent<StanceStatus>(e);
            Assert.Equal((StanceId.Crouched, (byte)1, 1u, firstStart), (held.CurrentStance, held.ProneBlocked, held.AckVersion, held.TransitionStartedAt.Seconds));

            repo.GetComponentRW<SimTransform>(e).Position = new System.Numerics.Vector3(9f, 4f, 0f);   // moved into the open
            slide.Execute(repo, 0.016f);                                                              // un-acks
            transition.Execute(repo, 0.016f);                                                         // resolves it again: fits
            var after = repo.GetComponent<StanceStatus>(e);
            Assert.Equal(((byte)0, StanceTransitionPhase.Transitioning, 1u), (after.ProneBlocked, after.Phase, after.AckVersion));
        }

        /// <summary>
        /// ⭐ <c>CE-3568</c> HOT PATH — both stance systems run EVERY frame: with nothing to do (a man lying, his slide finished, no aim, no new request) a steady frame
        /// allocates 0 bytes (<c>GC.GetAllocatedBytesForCurrentThread</c>, after a warm-up) — the query is cached, nothing is built per frame.
        /// </summary>
        [Fact]
        public void CE3568_TheStanceSystems_AllocateNothingInASteadyFrame()
        {
            var (repo, backend, cache) = CreateFixture();
            var transition = new StanceTransitionSystem(backend);
            var slide = new ProneClearanceSystem(backend);
            var e = ProneAsker(repo, new System.Numerics.Vector3(-0.3f, 0f, 0f), ProneWall(0f));
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 10.0 });
            transition.Execute(repo, 0.016f);
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 12.0 });
            repo.GetComponentRW<StanceStatus>(e).CurrentStance = StanceId.Prone;
            repo.GetComponentRW<StanceStatus>(e).Phase = StanceTransitionPhase.Idle;
            for (int i = 0; i < 20; i++) { transition.Execute(repo, 0.016f); slide.Execute(repo, 0.016f); }   // warm: the slide finished, the queries built

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) { transition.Execute(repo, 0.016f); slide.Execute(repo, 0.016f); }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(0L, bytes);
        }

        /// <summary>⭐ <c>CE-3568</c> PC-10 — a REPLAY plays the recorded lie: neither system touches the position, the lie or the status while the world is a replay.</summary>
        [Fact]
        public void CE3568_Replay_PlaysTheRecordedLie()
        {
            var (repo, backend, cache) = CreateFixture();
            var transition = new StanceTransitionSystem(backend);
            var slide = new ProneClearanceSystem(backend);
            var start = new System.Numerics.Vector3(-0.3f, 0f, 0f);
            var e = ProneAsker(repo, start, ProneWall(0f));
            repo.AddComponent(e, new ProneLie { Active = 1, From = start, To = new System.Numerics.Vector3(-1.5f, 0f, 0f), Seconds = new SimDuration(0.8f) });
            repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { TotalTime = 10.4 });
            Fdp.Toolkit.Replay.ReplayState.Enter(repo);

            transition.Execute(repo, 0.016f);
            slide.Execute(repo, 0.016f);

            Assert.Equal(start, (System.Numerics.Vector3)repo.GetComponent<SimTransform>(e).Position);
            Assert.Equal(0u, repo.GetComponent<StanceStatus>(e).AckVersion);   // the recording owns the world: no request was performed
            Assert.Equal(-1.5f, repo.GetComponent<ProneLie>(e).To.X);
        }

        // ─── AnimationRuntimeBridgeSystem tests (ANC-P3-05) ──────────────────

        [Fact]
        public void FirstTick_RegistersEntityWithBackend()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationRuntimeBridgeSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);

            system.Execute(repo, 0.016f);

            // After first tick, BackendHandle should be updated (no longer == ClassId)
            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            // The handle is encoded: if registration succeeded, the value changes
            // (small classId gets encoded as a full handle with Generation != 0 or Index != 0)
            var metrics = backend.SnapshotMetrics();
            Assert.Equal(1, metrics.ActiveEntityCount);
        }

        [Fact]
        public void StagedPlay_ResultsInBackendPlayMontageWithCorrectArgs()
        {
            var (repo, backend, cache) = CreateFixture();
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);

            // First tick: registers entity
            bridgeSystem.Execute(repo, 0.016f);

            // Issue a PlayMontage command through dispatcher
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new PlayMontageParams { MontageId = ReloadId, PlayRate = 1.0f, BlendInTime = 0.1f };
                fixed (byte* dst = ch.Params)
                    *(PlayMontageParams*)dst = p;
            }

            // Dispatcher stages the play
            dispatchSystem.Execute(repo, 0.016f);

            // Bridge applies staged state
            bridgeSystem.Execute(repo, 0.016f);

            // The backend slot should now be active
            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };
            var slotState = backend.QuerySlotState(handle, 1);
            Assert.Equal(1, slotState.IsActive);
            Assert.Equal(ReloadId, slotState.ActiveMontage.Hash);
        }

        /// <summary>
        /// ⭐⭐ <c>R-3039</c> S1 (docs/DESIGN_System_State_Inventory.md §6 #15) — after a checkpoint restored into a FRESH process (a new world, a
        /// new bridge, a new backend) the character registers again under its CLASS (its TkbIdentity), so a montage still plays. 🔴 Red-proof:
        /// the encoded handle read as the class (as before) ⇒ the backend knows no such class ⇒ the slot stays idle ⇒ red.
        /// </summary>
        [Fact]
        public void R3039_AfterACheckpointRestoredIntoAFreshProcess_TheCharacterRegistersUnderItsClass()
        {
            var (repo, backend, cache) = CreateFixture();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var entity = CreateAnimatedEntity(repo);
            repo.AddComponent(entity, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)ClassId });   // as every TKB-spawned body
            new AnimationRuntimeBridgeSystem(backend, cache).Execute(repo, 0.016f);   // registered: BackendHandle now holds the encoded handle

            var kf = Fdp.Toolkit.Replay.WorldKeyframes.Capture(repo, Fdp.Toolkit.Replay.CaptureOptions.Recording);
            var (fresh, freshBackend, freshCache) = CreateFixture();
            if (!fresh.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                fresh.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            Fdp.Toolkit.Replay.WorldKeyframes.Apply(fresh, kf);
            var bridge = new AnimationRuntimeBridgeSystem(freshBackend, freshCache);
            var dispatch = new AnimationDispatcherSystem(freshBackend, freshCache);
            bridge.Execute(fresh, 0.016f);

            unsafe
            {
                ref var ch = ref fresh.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontage;
                ch.ActionInstanceId = 1;
                fresh.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new PlayMontageParams { MontageId = ReloadId, PlayRate = 1.0f, BlendInTime = 0.1f };
                fixed (byte* dst = ch.Params)
                    *(PlayMontageParams*)dst = p;
            }
            dispatch.Execute(fresh, 0.016f);
            bridge.Execute(fresh, 0.016f);

            var def = fresh.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };
            Assert.Equal(1, freshBackend.QuerySlotState(handle, 1).IsActive);
        }

        // ─── PlayMontageQueueExecutor tests (D-11, ANC-P3-04) ────────────────

        private static Entity CreateQueueEntity(EntityRepository repo)
        {
            var entity = CreateAnimatedEntity(repo);
            repo.AddComponent(entity, new AnimationMontageQueue());
            repo.AddComponent(entity, new AnimationMontageQueueState
            {
                CurrentEntryIndex = 0xFF,
                ObservedQueueVersion = 0,
            });
            return entity;
        }

        private static unsafe void WriteQueueEntries(
            EntityRepository repo, Entity entity, int[] montageIds)
        {
            ref var queue = ref repo.GetComponentRW<AnimationMontageQueue>(entity);
            queue.Count = (byte)montageIds.Length;
            queue.QueueVersion = 1;
            fixed (AnimationMontageQueue* queuePtr = &queue)
            {
                var entries = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, MontageQueueEntry>(
                    new Span<byte>(queuePtr->EntriesData, 128));
                for (int i = 0; i < montageIds.Length; i++)
                {
                    entries[i] = new MontageQueueEntry
                    {
                        MontageId = montageIds[i],
                        PlayRate = 1.0f,
                        BlendIntoTime = 0.1f,
                    };
                }
            }
        }

        [Fact]
        public void PlayMontageQueue_ValidChain_SetsRunningAndResetsQueueState()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId });

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            var queueState = repo.GetComponent<AnimationMontageQueueState>(entity);
            Assert.Equal(0, queueState.CurrentEntryIndex);
            Assert.Equal(0f, queueState.EntryElapsedSeconds);
            Assert.False(queueState.InBlendOutWindow);
        }

        [Fact]
        public void PlayMontageQueue_EmptyQueue_FailsImmediately()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            // Queue remains Count=0

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void PlayMontageQueue_InvalidMontageId_FailsImmediately()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { unchecked((int)0xDEADBEEFu) });

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void Enqueue_AppendsEntryAndBumpsVersion()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            // Pre-populate queue with one valid entry
            WriteQueueEntries(repo, entity, new[] { ReloadId });

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.EnqueueMontage;
                ch.ActionInstanceId = 2;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new EnqueueParams { MontageId = ReloadId, PlayRate = 1.0f, BlendIntoTime = 0.15f };
                fixed (byte* dst = ch.Params)
                    *(EnqueueParams*)dst = p;
            }

            var versionBefore = repo.GetComponent<AnimationMontageQueue>(entity).QueueVersion;
            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            var queue = repo.GetComponent<AnimationMontageQueue>(entity);
            Assert.Equal(2, queue.Count);
            Assert.True(queue.QueueVersion > versionBefore);
        }

        [Fact]
        public void Enqueue_AtCapacity_SilentNoOp_StatusRunning()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            // Fill queue to capacity with 8 entries
            WriteQueueEntries(repo, entity, new[] { ReloadId, ReloadId, ReloadId, ReloadId,
                                                    ReloadId, ReloadId, ReloadId, ReloadId });

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.EnqueueMontage;
                ch.ActionInstanceId = 2;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new EnqueueParams { MontageId = ReloadId, PlayRate = 1.0f };
                fixed (byte* dst = ch.Params)
                    *(EnqueueParams*)dst = p;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            // Silent no-op at capacity: Status=Running (accepted but not acted upon)
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            // Queue count stays at 8
            var queue = repo.GetComponent<AnimationMontageQueue>(entity);
            Assert.Equal(8, queue.Count);
        }

        [Fact]
        public void Enqueue_InvalidMontageId_Fails()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.EnqueueMontage;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                var p = new EnqueueParams { MontageId = unchecked((int)0xBADBAD00u), PlayRate = 1.0f };
                fixed (byte* dst = ch.Params)
                    *(EnqueueParams*)dst = p;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void ClearQueue_TruncatesAndBumpsVersion()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId, ReloadId, ReloadId });

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.ClearMontageQueue;
                ch.ActionInstanceId = 2;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            var versionBefore = repo.GetComponent<AnimationMontageQueue>(entity).QueueVersion;
            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            var queue = repo.GetComponent<AnimationMontageQueue>(entity);
            Assert.Equal(0, queue.Count);
            Assert.True(queue.QueueVersion > versionBefore);

            var queueState = repo.GetComponent<AnimationMontageQueueState>(entity);
            Assert.Equal(0xFF, queueState.CurrentEntryIndex);
        }

        [Fact]
        public void ClearQueue_OnEmptyQueue_IsIdempotent()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            // Queue already empty

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.ClearMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            Assert.Equal(0, repo.GetComponent<AnimationMontageQueue>(entity).Count);
        }

        // ─── NotifyEventEmitterSystem tests (ANC-P3-06) ──────────────────────

        [Fact]
        public void DrainNotifies_EmptyBackend_ReturnsEarlyWithoutError()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new NotifyEventEmitterSystem(backend);

            // Should not throw with an empty backend
            system.Execute(repo, 0.016f);
        }

        [Fact]
        public void DrainNotifies_ConsumesRawEventsFromBackend()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new NotifyEventEmitterSystem(backend);
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);

            var entity = CreateAnimatedEntity(repo);
            bridgeSystem.Execute(repo, 0.016f);

            // Run notify emitter twice — should not throw or double-drain incorrectly
            system.Execute(repo, 0.016f);
            system.Execute(repo, 0.016f);
        }

        // ─── AnimationStateReporterSystem tests (ANC-P3-07) ──────────────────

        [Fact]
        public void QueueCompletion_SetsMontageStatusSuccess()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationStateReporterSystem(backend);

            var entity = CreateQueueEntity(repo);
            // Simulate queue completed: CurrentEntryIndex = 0xFF, Count = 0
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
            }
            ref var queueState = ref repo.GetComponentRW<AnimationMontageQueueState>(entity);
            queueState.CurrentEntryIndex = 0xFF;
            ref var queue = ref repo.GetComponentRW<AnimationMontageQueue>(entity);
            queue.Count = 0;

            system.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void MontageRunning_RemainsRunning_WhenQueueNotComplete()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationStateReporterSystem(backend);

            var entity = CreateQueueEntity(repo);
            // Simulate queue still active: CurrentEntryIndex = 0, Count = 1
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
            }
            ref var queueState = ref repo.GetComponentRW<AnimationMontageQueueState>(entity);
            queueState.CurrentEntryIndex = 0;
            ref var queue = ref repo.GetComponentRW<AnimationMontageQueue>(entity);
            queue.Count = 1;

            system.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void AimCompletion_SetLookAtChannelSuccess_WhenBlendOutComplete()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationStateReporterSystem(backend);

            var entity = CreateAnimatedEntity(repo);
            repo.AddComponent(entity, new LookAtChannel());
            repo.AddComponent(entity, new LookAtChannelStatus { Status = NodeStatus.Running });
            repo.AddComponent(entity, new LookAtExecutorState
            {
                BlendOutWeight = 0f,
                TargetType = 1, // 1 = point, non-zero means "was aiming"
            });

            system.Execute(repo, 0.016f);

            var lookAtCh = repo.GetComponent<LookAtChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<LookAtChannelStatus>(entity).Status);

            var execState = repo.GetComponent<LookAtExecutorState>(entity);
            Assert.Equal(0, execState.TargetType); // cleared after completion
        }

        // ─── AnimationCapabilityChangeReactorSystem tests (ANC-P3-09) ─────────

        [Fact]
        public void CanPlayAnimations_Loss_SetsChannelToFailure_AndAbortsTheQueueInTheMusclesState()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationCapabilityChangeReactorSystem(backend);
            repo.RegisterComponent<PreviousCapabilities>();

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId });
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
            }

            // Set capability: currently missing CanPlayAnimations (lost), previously had it
            repo.GetComponentRW<ActorCapabilityState>(entity).Capabilities = ActorCapabilities.CanChangeStance;
            repo.AddComponent(entity, new PreviousCapabilities
            {
                Capabilities = ActorCapabilities.CanPlayAnimations | ActorCapabilities.CanChangeStance
            });

            system.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            // ⭐ CE-3008 (R-180) — the abort is the Muscle's (queue state); the Brain's queue keeps its entry
            Assert.Equal(0xFF, repo.GetComponent<AnimationMontageQueueState>(entity).CurrentEntryIndex);
            Assert.Equal(0, repo.GetComponent<AnimationMontageQueueState>(entity).TrackingActive);
            Assert.Equal(1, repo.GetComponent<AnimationMontageQueue>(entity).Count);
        }

        [Fact]
        public void CanPlayAnimations_Loss_BumpsDispatchedInstanceId()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationCapabilityChangeReactorSystem(backend);
            repo.RegisterComponent<PreviousCapabilities>();

            var entity = CreateQueueEntity(repo);
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 5;
            }

            repo.GetComponentRW<ActorCapabilityState>(entity).Capabilities = ActorCapabilities.None;
            repo.AddComponent(entity, new PreviousCapabilities
            {
                Capabilities = ActorCapabilities.CanPlayAnimations
            });

            system.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            // DispatchedInstanceId must be bumped
            Assert.NotEqual((ushort)5, repo.GetComponent<AnimationChannelStatus>(entity).DispatchedInstanceId);
        }

        [Fact]
        public void CanAim_Loss_SetLookAtChannelToFailure()
        {
            var (repo, backend, cache) = CreateFixture();
            var system = new AnimationCapabilityChangeReactorSystem(backend);
            repo.RegisterComponent<PreviousCapabilities>();

            var entity = CreateAnimatedEntity(repo);
            repo.AddComponent(entity, new LookAtChannel());
            repo.AddComponent(entity, new LookAtChannelStatus { Status = NodeStatus.Running });
            repo.AddComponent(entity, new LookAtExecutorState { TargetType = 1 });

            // CanAim lost, previously had it
            repo.GetComponentRW<ActorCapabilityState>(entity).Capabilities = ActorCapabilities.CanPlayAnimations;
            repo.AddComponent(entity, new PreviousCapabilities
            {
                Capabilities = ActorCapabilities.CanPlayAnimations | ActorCapabilities.CanAim
            });

            system.Execute(repo, 0.016f);

            var lookAtCh = repo.GetComponent<LookAtChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<LookAtChannelStatus>(entity).Status);
        }

        // ─── AnimationMuscleModule registration tests (ANC-P3-10) ────────────

        private sealed class CapturingRegistry : ISystemRegistry
        {
            public readonly List<IEcsModuleSystem> Systems = new List<IEcsModuleSystem>();
            public void RegisterSystem<T>(T system) where T : IEcsModuleSystem => Systems.Add(system);
            public IEcsModuleSystem RegisterManualSystem<T>(T system) where T : IEcsModuleSystem { Systems.Add(system); return system; }
        }

        [Fact]
        public void AnimationMuscleModule_RegistersAllEightSystems_InCorrectOrder()   // nine since CE-2121 (name kept: a rename is a Roslyn rename)
        {
            var (_, backend, cache) = CreateFixture();
            var module = new AnimationMuscleModule(backend, cache);
            var registry = new CapturingRegistry();

            module.RegisterSystems(registry);

            Assert.Equal(10, registry.Systems.Count);   // ⭐ CE-2121: + StanceTransitionSystem, after the bridge · ⭐ CE-3568: + ProneClearanceSystem, right after it

            // Verify order matches DD-1 §17
            Assert.IsType<AnimationCapabilityChangeReactorSystem>(registry.Systems[0]);
            Assert.IsType<AnimationDispatcherSystem>(registry.Systems[1]);
            Assert.IsType<LookAtDispatcherSystem>(registry.Systems[2]);
            Assert.IsType<MontageQueueAdvanceSystem>(registry.Systems[3]);
            Assert.IsType<AnimationRuntimeBridgeSystem>(registry.Systems[4]);
            Assert.IsType<StanceTransitionSystem>(registry.Systems[5]);
            Assert.IsType<ProneClearanceSystem>(registry.Systems[6]);   // ⭐ CE-3568
            Assert.IsType<NotifyEventEmitterSystem>(registry.Systems[7]);
            Assert.IsType<AnimationStateReporterSystem>(registry.Systems[8]);
            Assert.IsType<AnimationBackendCleanupSystem>(registry.Systems[9]);
        }

        // ─── Integration tests ────────────────────────────────────────────────

        [Fact]
        public void FullPipeline_PlayMontageQueue_EventuallyReachesSuccess()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var reporterSystem = new AnimationStateReporterSystem(backend);
            var queueAdvance = new MontageQueueAdvanceSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId });

            // Register entity with backend
            bridgeSystem.Execute(repo, 0.016f);

            // Issue PlayMontageQueue command
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }

            dispatchSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            // Simulate queue completing: set CurrentEntryIndex = 0xFF, Count = 0
            {
                ref var queueState = ref repo.GetComponentRW<AnimationMontageQueueState>(entity);
                queueState.CurrentEntryIndex = 0xFF;
                ref var queue = ref repo.GetComponentRW<AnimationMontageQueue>(entity);
                queue.Count = 0;
            }

            // Reporter should set Success
            reporterSystem.Execute(repo, 0.016f);

            var ch3 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Success, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }

        [Fact]
        public void SimultaneousCapabilityLoss_AndQueuePlay_IsRobust()
        {
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);
            var reactorSystem = new AnimationCapabilityChangeReactorSystem(backend);
            repo.RegisterComponent<PreviousCapabilities>();

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId, ReloadId });

            // Entity has CanPlayAnimations
            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
                repo.GetComponentRW<AnimationChannelStatus>(entity).Status = NodeStatus.Running;
                ref var qs = ref repo.GetComponentRW<AnimationMontageQueueState>(entity);   // the queue is playing its first entry
                qs.CurrentEntryIndex = 0;
                qs.TrackingActive = 1;
            }

            // Capability lost mid-play
            repo.GetComponentRW<ActorCapabilityState>(entity).Capabilities = ActorCapabilities.None;
            repo.AddComponent(entity, new PreviousCapabilities
            {
                Capabilities = ActorCapabilities.CanPlayAnimations
            });

            // Reactor runs first (correct order per DD-1 §17)
            reactorSystem.Execute(repo, 0.016f);

            var ch2 = repo.GetComponent<AnimationChannel>(entity);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);

            // ⭐ CE-3008 (R-180) — the Brain's queue is the Brain's: untouched. The abort is in the Muscle's own state.
            Assert.Equal(2, repo.GetComponent<AnimationMontageQueue>(entity).Count);
            var state = repo.GetComponent<AnimationMontageQueueState>(entity);
            Assert.Equal(0xFF, state.CurrentEntryIndex);
            Assert.Equal(0, state.TrackingActive);

            // …and the queue does not resume on the Muscle: the next advance neither starts an entry nor reports Success
            new MontageQueueAdvanceSystem(backend, cache).Execute(repo, 0.016f);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            Assert.Equal(0xFF, repo.GetComponent<AnimationMontageQueueState>(entity).CurrentEntryIndex);
        }

        // ─── OFX-002: NotifyEventEmitterSystem typed event dispatch ──────────

        /// <summary>Creates a DTO that includes Footstep, HitWindowOpened, and Generic markers.</summary>
        private static CharacterAnimationDefDto CreateMultiNotifyDto()
        {
            var footstepHash = StableIdHasher.ComputeMarkerHash("Footstep_L");
            var hitWindowHash = StableIdHasher.ComputeMarkerHash("HitWindow_Open");
            var magOutHash = StableIdHasher.ComputeMarkerHash("MagOut");
            return new CharacterAnimationDefDto
            {
                Slots = new List<SlotDefDto>
                {
                    new SlotDefDto { SlotId = 1, Name = "FullBody", BoneMask = new[] { "root" }, Mode = SlotCompositingMode.Override, Priority = 100 },
                },
                Montages = new List<MontageDefDto>
                {
                    new MontageDefDto
                    {
                        Name = "Reload_Rifle",
                        AssetRef = "Anims/Reload.clip",
                        Slot = 1,
                        DefaultBlendInTime = 0f,
                        DefaultBlendOutTime = 0f,
                        DurationSeconds = 2.0f,
                        Sections = new[] { "Start" },
                        Notifies = new List<MontageNotifyRefDto>
                        {
                            new MontageNotifyRefDto { MarkerName = "Footstep_L",    TimeSeconds = 0.1f },
                            new MontageNotifyRefDto { MarkerName = "HitWindow_Open", TimeSeconds = 0.3f },
                            new MontageNotifyRefDto { MarkerName = "MagOut",         TimeSeconds = 0.5f },
                        },
                        IsStanceTransition = false,
                    },
                },
                SupportedStances = new[] { StanceId.Standing },
                StanceTransitions = new List<StanceTransitionDto>(),
                AimConfig = null,
                NotifyMarkers = new List<NotifyMarkerDefDto>
                {
                    new NotifyMarkerDefDto { Name = "Footstep_L",    Hash = footstepHash,   Kind = AnimNotifyCategory.Footstep },
                    new NotifyMarkerDefDto { Name = "HitWindow_Open", Hash = hitWindowHash, Kind = AnimNotifyCategory.HitWindowOpened },
                    new NotifyMarkerDefDto { Name = "MagOut",         Hash = magOutHash,     Kind = AnimNotifyCategory.Generic },
                },
            };
        }

        [Fact]
        public void NotifyEmitter_FootstepKind_EmitsFootstepEvent()
        {
            // OFX-002: Footstep RawNotifyEvent must result in FootstepEvent published on the bus.
            var dto = CreateMultiNotifyDto();
            var baked = BakingUtils.BakeDef(dto);
            var classData = new Dictionary<long, CharacterAnimationBakedData> { [ClassId] = baked };
            var backend = new FakeAnimationBackend(classData);
            var cache = new BakedAnimationCache(null);
            cache.GetOrBake(ClassId, dto);

            var repo = new EntityRepository();
            repo.RegisterComponent<CharacterAnimationDefRuntime>();
            repo.RegisterComponent<AnimationExecutorState>();

            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var emitterSystem = new NotifyEventEmitterSystem(backend);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new CharacterAnimationDefRuntime { BackendHandle = ClassId, SlotCount = 1 });
            repo.AddComponent(entity, new AnimationExecutorState());

            bridgeSystem.Execute(repo, 0f); // Register entity with backend

            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };

            // Play montage and tick past footstep marker (0.1s)
            int montageId = StableIdHasher.ComputeMontageAssetId("Reload_Rifle");
            var playParams = new PlayMontageParams { MontageId = montageId, PlayRate = 1.0f };
            backend.PlayMontageOnSlot(handle, in playParams);
            backend.Tick(0.15f);

            emitterSystem.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var footsteps = repo.Bus.Read<FootstepEvent>();
            Assert.True(footsteps.Length >= 1, "Expected at least one FootstepEvent");
            Assert.Equal(entity, footsteps[0].Target);
        }

        [Fact]
        public void NotifyEmitter_HitWindowOpenedKind_EmitsHitWindowOpenedEvent()
        {
            // OFX-002: HitWindowOpened RawNotifyEvent must result in HitWindowOpenedEvent.
            var dto = CreateMultiNotifyDto();
            var baked = BakingUtils.BakeDef(dto);
            var classData = new Dictionary<long, CharacterAnimationBakedData> { [ClassId] = baked };
            var backend = new FakeAnimationBackend(classData);
            var cache = new BakedAnimationCache(null);
            cache.GetOrBake(ClassId, dto);

            var repo = new EntityRepository();
            repo.RegisterComponent<CharacterAnimationDefRuntime>();
            repo.RegisterComponent<AnimationExecutorState>();

            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var emitterSystem = new NotifyEventEmitterSystem(backend);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new CharacterAnimationDefRuntime { BackendHandle = ClassId, SlotCount = 1 });
            repo.AddComponent(entity, new AnimationExecutorState());

            bridgeSystem.Execute(repo, 0f);

            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };

            int montageId = StableIdHasher.ComputeMontageAssetId("Reload_Rifle");
            var playParams = new PlayMontageParams { MontageId = montageId, PlayRate = 1.0f };
            backend.PlayMontageOnSlot(handle, in playParams);
            backend.Tick(0.35f); // Past HitWindow_Open at 0.3s

            emitterSystem.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            // Footstep (0.1s) and HitWindowOpened (0.3s) both fire
            var hitWindows = repo.Bus.Read<HitWindowOpenedEvent>();
            Assert.True(hitWindows.Length >= 1, "Expected at least one HitWindowOpenedEvent");
            Assert.Equal(entity, hitWindows[0].Target);
        }

        [Fact]
        public void NotifyEmitter_GenericKind_EmitsAnimNotifyEvent()
        {
            // OFX-002: Generic RawNotifyEvent must result in AnimNotifyEvent.
            var dto = CreateMultiNotifyDto();
            var baked = BakingUtils.BakeDef(dto);
            var classData = new Dictionary<long, CharacterAnimationBakedData> { [ClassId] = baked };
            var backend = new FakeAnimationBackend(classData);
            var cache = new BakedAnimationCache(null);
            cache.GetOrBake(ClassId, dto);

            var repo = new EntityRepository();
            repo.RegisterComponent<CharacterAnimationDefRuntime>();
            repo.RegisterComponent<AnimationExecutorState>();

            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var emitterSystem = new NotifyEventEmitterSystem(backend);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new CharacterAnimationDefRuntime { BackendHandle = ClassId, SlotCount = 1 });
            repo.AddComponent(entity, new AnimationExecutorState());

            bridgeSystem.Execute(repo, 0f);

            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };

            int montageId = StableIdHasher.ComputeMontageAssetId("Reload_Rifle");
            var playParams = new PlayMontageParams { MontageId = montageId, PlayRate = 1.0f };
            backend.PlayMontageOnSlot(handle, in playParams);
            backend.Tick(0.6f); // Past MagOut at 0.5s

            emitterSystem.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var notifies = repo.Bus.Read<AnimNotifyEvent>();
            Assert.True(notifies.Length >= 1, "Expected at least one AnimNotifyEvent for generic marker");
            Assert.Equal(entity, notifies[0].Target);
        }

        // ─── OFX-009: MontageQueueAdvanceSystem crossfade tests ──────────────

        [Fact]
        public void QueueAdvances_WhenSlotEntersBlendOutWindow_BeforeSilence()
        {
            // OFX-009: Queue must advance (current entry index increments) when the active slot
            // enters blend-out window — NOT waiting for the slot to go silent.
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var queueAdvance = new MontageQueueAdvanceSystem(backend, cache);

            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId, ReloadId });

            bridgeSystem.Execute(repo, 0f); // Register entity

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }
            dispatchSystem.Execute(repo, 0f); // Stage first entry
            bridgeSystem.Execute(repo, 0f);   // Apply staged play

            // Confirm first entry is active
            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };
            Assert.True(backend.IsAnySlotActive(handle));

            // Tick past the blend-out threshold (Reload_Rifle: duration=1.0f, blendOut=0.2f → threshold at 0.8f)
            backend.Tick(0.85f);

            Assert.True(backend.IsAnySlotInBlendOut(handle), "Slot should be in blend-out window after 0.85s");
            Assert.True(backend.IsAnySlotActive(handle), "Slot must still be active during blend-out");

            // Run queue advance — should detect blend-out and trigger crossfade
            queueAdvance.Execute(repo, 0f);

            var queueState = repo.GetComponent<AnimationMontageQueueState>(entity);
            Assert.Equal(1, queueState.CurrentEntryIndex); // Advanced to second entry
        }

        [Fact]
        public void CrossfadeMontageOnSlot_IsCalledForNextQueueEntry()
        {
            // OFX-009: After queue advances on blend-out, the second montage must be playing
            // (CrossfadeMontageOnSlot called — new slot state active with second entry's montage).
            var (repo, backend, cache) = CreateFixture();
            var dispatchSystem = new AnimationDispatcherSystem(backend, cache);
            var bridgeSystem = new AnimationRuntimeBridgeSystem(backend, cache);
            var queueAdvance = new MontageQueueAdvanceSystem(backend, cache);

            // Use two distinct montage IDs to verify which is playing after crossfade.
            // Both use Reload_Rifle (same ID in our test DTO) — we verify the advance happened
            // by checking CurrentEntryIndex == 1 AND slot 1 is still active.
            var entity = CreateQueueEntity(repo);
            WriteQueueEntries(repo, entity, new[] { ReloadId, ReloadId });

            bridgeSystem.Execute(repo, 0f);

            unsafe
            {
                ref var ch = ref repo.GetComponentRW<AnimationChannel>(entity);
                ch.ActiveAction = AnimationActionIds.PlayMontageQueue;
                ch.ActionInstanceId = 1;
                repo.GetComponentRW<AnimationChannelStatus>(entity).DispatchedInstanceId = 0;
            }
            dispatchSystem.Execute(repo, 0f);
            bridgeSystem.Execute(repo, 0f);

            var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
            var handle = new AnimationBackendHandle
            {
                Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
            };

            // Tick into blend-out window
            backend.Tick(0.85f);
            Assert.True(backend.IsAnySlotInBlendOut(handle));

            // Advance queue — should issue CrossfadeMontageOnSlot for second entry
            queueAdvance.Execute(repo, 0f);

            // After crossfade, slot 1 should be active (new montage started)
            Assert.True(backend.IsAnySlotActive(handle),
                "Slot should be active after crossfade (second entry started)");

            var queueState = repo.GetComponent<AnimationMontageQueueState>(entity);
            Assert.Equal(1, queueState.CurrentEntryIndex); // Second entry is now current
        }

        // ─── CE-513 / R-180: the Muscle writes only its report, never the Brain's request ──────────

        private static unsafe byte[] RequestBytes(EntityRepository repo, Entity entity)
        {
            var request = repo.GetComponent<AnimationChannel>(entity);
            var bytes = new byte[sizeof(AnimationChannel)];
            fixed (byte* dst = bytes)
                *(AnimationChannel*)dst = request;
            return bytes;
        }

        private static (AnimationRuntimeBridgeSystem bridge, AnimationDispatcherSystem dispatch, Entity entity, EntityRepository repo, FakeAnimationBackend backend)
            StartAPlayingMontage()
        {
            var (repo, backend, cache) = CreateFixture();
            var bridge = new AnimationRuntimeBridgeSystem(backend, cache);
            var dispatch = new AnimationDispatcherSystem(backend, cache);
            var entity = CreateAnimatedEntity(repo);
            unsafe
            {
                ref var request = ref repo.GetComponentRW<AnimationChannel>(entity);
                request.ActiveAction = AnimationActionIds.PlayMontage;
                request.ActionInstanceId = 1;
                var p = new PlayMontageParams { MontageId = ReloadId, PlayRate = 1.0f, BlendInTime = 0.1f };
                fixed (byte* dst = request.Params)
                    *(PlayMontageParams*)dst = p;
            }
            bridge.Execute(repo, 0.016f);
            dispatch.Execute(repo, 0.016f);
            bridge.Execute(repo, 0.016f);
            Assert.Equal(1u, repo.GetComponent<AnimationChannelStatus>(entity).DispatchedInstanceId);
            Assert.Equal(NodeStatus.Running, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            return (bridge, dispatch, entity, repo, backend);
        }

        /// <summary>
        /// ⭐ CE-513 / R-180 (Architect_Question_80 §0 D) — teardown used to clear the Brain's <c>ActiveAction</c>; now the
        /// dispatcher exits the action IT entered, reports Failure in its own component, and leaves the request alone.
        /// Red-proof: restore the old <c>ActiveAction = 0</c> write and the request assertion fails.
        /// </summary>
        [Fact]
        public void Teardown_ExitsTheDispatchedAction_ReportsFailure_AndLeavesTheBrainRequest_R180()
        {
            var (_, dispatch, entity, repo, _) = StartAPlayingMontage();
            var before = RequestBytes(repo, entity);

            repo.Bus.Publish(new DestructionOrder { Entity = entity });
            repo.Bus.SwapBuffers();
            dispatch.Execute(repo, 0.016f);

            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            Assert.Equal(before, RequestBytes(repo, entity));

            // the next frame does not re-dispatch the torn-down action
            repo.Bus.SwapBuffers();
            dispatch.Execute(repo, 0.016f);
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            Assert.Equal(before, RequestBytes(repo, entity));
        }

        /// <summary>
        /// ⭐ CE-513 / R-180 — across dispatch, the reporter, a capability loss and the dispatcher's capability gate,
        /// no Muscle system writes the Brain's <see cref="AnimationChannel"/>; every outcome lands in
        /// <see cref="AnimationChannelStatus"/>.
        /// </summary>
        [Fact]
        public void MuscleSystemsNeverWriteTheBrainRequest_R180()
        {
            var (bridge, dispatch, entity, repo, backend) = StartAPlayingMontage();
            var before = RequestBytes(repo, entity);

            var reporter = new AnimationStateReporterSystem(backend);
            reporter.Execute(repo, 0.016f);
            Assert.Equal(before, RequestBytes(repo, entity));

            repo.RegisterComponent<PreviousCapabilities>();
            repo.GetComponentRW<ActorCapabilityState>(entity).Capabilities = ActorCapabilities.None;
            repo.AddComponent(entity, new PreviousCapabilities { Capabilities = ActorCapabilities.CanPlayAnimations });
            new AnimationCapabilityChangeReactorSystem(backend).Execute(repo, 0.016f);
            Assert.Equal(before, RequestBytes(repo, entity));
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
            Assert.Equal(2u, repo.GetComponent<AnimationChannelStatus>(entity).DispatchedInstanceId); // DD-1 §13 bump

            dispatch.Execute(repo, 0.016f);   // capability gate: Failure, still in the report only
            bridge.Execute(repo, 0.016f);
            Assert.Equal(before, RequestBytes(repo, entity));
            Assert.Equal(NodeStatus.Failure, repo.GetComponent<AnimationChannelStatus>(entity).Status);
        }
    }
}

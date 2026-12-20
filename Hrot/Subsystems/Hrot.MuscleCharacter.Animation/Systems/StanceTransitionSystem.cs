using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using System.Numerics;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Contracts;

namespace Hrot.MuscleCharacter.Animation.Systems
{
    /// <summary>
    /// Watches StanceIntent.Version vs StanceStatus.AckVersion and drives stance transitions
    /// via the animation backend (ANC-P3-03, DD-1 §9).
    /// Runs in PreSimulation.
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class StanceTransitionSystem : IEcsModuleSystem
    {
        private readonly IAnimationBackend _backend;
        private EntityQuery _query = null!;
        private EntityRepository? _queryRepo;

        public StanceTransitionSystem(IAnimationBackend backend)
        {
            _backend = backend;
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(StanceTransitionSystem)} requires direct EntityRepository access.");

            // ⭐ CE-3568 (HOT PATH: it runs every frame) — the query is built once per world, not per frame
            if (!ReferenceEquals(_queryRepo, repo))
            {
                _query = repo.Query()
                    .With<StanceIntent>()
                    .With<StanceStatus>()
                    .With<CharacterAnimationDefRuntime>()
                    .With<ActorCapabilityState>()
                    .Build();
                _queryRepo = repo;
            }
            var q = _query;

            TerrainWorld? terrain = null; bool terrainRead = false;
            bool crossings = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>();
            foreach (var entity in q)
            {
                // ⭐ CE-3720 (DESIGN_Link_Traversal LT-3; V-trench VT-17) — a man CROSSING a link holds the crossing's posture (set by his step: low on a
                //   climb, upright on a ladder); his stance request was un-acknowledged at its start, so it is applied here once the crossing is over
                if (crossings && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity)) continue;
                ref var intent = ref repo.GetComponentRW<StanceIntent>(entity);
                ref var status = ref repo.GetComponentRW<StanceStatus>(entity);
                var caps = repo.GetComponent<ActorCapabilityState>(entity);

                if (intent.Version == status.AckVersion)
                    continue;

                // New version detected
                byte targetStance = (byte)intent.TargetStance;
                byte currentStance = (byte)status.CurrentStance;

                if (!caps.Capabilities.HasFlag(ActorCapabilities.CanChangeStance))
                {
                    // No capability: silently acknowledge without backend call
                    status.AckVersion = intent.Version;
                    continue;
                }

                // ⭐ CE-3568 (PC-8) — any request that is not Prone ends a lie and lifts a refusal
                if (targetStance != (byte)StanceId.Prone) ClearProne(repo, entity, ref status);

                if (targetStance == currentStance)
                {
                    // Same stance: immediately acknowledge
                    status.AckVersion = intent.Version;
                    status.Phase = StanceTransitionPhase.Locked;
                    continue;
                }

                // ⭐⭐ CE-3568 (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-1, PC-4) — a PRONE request is checked against the terrain here, the ONE place every
                //   caller passes: the lying body reaches ~1.2 m ahead and ~1 m behind the man, so at a wall it would lie through it. Fits ⇒ as before · pushed back / turned
                //   ⇒ a ProneLie the slide system plays out over the transition · blocked ⇒ he does not go prone (crouched, ProneBlocked). No terrain ⇒ as before.
                if (targetStance == (byte)StanceId.Prone && repo.IsComponentTypeRegistered<ProneLie>() && repo.HasComponent<SimTransform>(entity))
                {
                    if (!terrainRead) { terrain = EqsTerrainSight.World(repo); terrainRead = true; }
                    if (terrain != null && !ResolveProne(repo, entity, terrain, ref status, intent.BlendTime))
                    {
                        status.AckVersion = intent.Version;   // refused: acked, no transition
                        continue;
                    }
                }

                // Different stance: start transition via backend
                var def = repo.GetComponent<CharacterAnimationDefRuntime>(entity);
                var handle = new AnimationBackendHandle
                {
                    Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                    Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
                };

                // ⭐ CE-11014 — the duration the body applies (one rule, StanceTiming) and WHEN it starts: recorded and replicated with the status, so any
                //   reader computes the blend's progress at any instant
                float seconds = StanceTiming.Effective(status.CurrentStance, intent.TargetStance, intent.BlendTime);
                _backend.RequestStanceChange(handle, targetStance, seconds);

                status.AckVersion = intent.Version;
                status.Phase = StanceTransitionPhase.Transitioning;
                status.TransitionProgress = 0f;
                status.FromStance = status.CurrentStance;
                status.TransitionStartedAt = (SimInstant)Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);
                status.TransitionSeconds = new SimDuration(seconds);
            }
        }

        /// <summary>
        /// Resolves a prone request at <paramref name="entity"/>'s position against <paramref name="terrain"/> (PC-4/PC-5), writing its <see cref="ProneLie"/> (added WITH its
        /// final value) and <see cref="StanceStatus.ProneBlocked"/>. False when it is BLOCKED — the caller then performs no prone transition.
        /// </summary>
        private bool ResolveProne(EntityRepository repo, Entity entity, TerrainWorld terrain, ref StanceStatus status, float blendTime)
        {
            var tf = repo.GetComponentRO<SimTransform>(entity);
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);
            float yaw = ProneLieSupport.FacingYaw(repo, entity, tf.Position, tf.Rotation, out bool aiming);
            var p = ProneClearanceParams.Default;
            var fit = ProneClearance.Resolve(terrain, tf.Position, tf.Position.Z, yaw, aiming, PersonBody.IsArmed(repo, entity), in p);
            bool hadLie = repo.HasComponent<ProneLie>(entity);
            var lie = hadLie ? repo.GetComponentRO<ProneLie>(entity) : default;

            if (fit.Kind == ProneFitKind.Blocked)
            {
                // the position he was refused at — so a later move can re-try (PC-8); StanceStatus is written by Refuse
                lie.Yaw = new Angle(yaw); lie.ClearedYaw = new Angle(yaw);
                ProneLieSupport.Refuse(repo, _backend, entity, ref status, ref lie, tf.Position, now);
                Store(repo, entity, hadLie, lie);
                return false;
            }

            float seconds = StanceTiming.Effective(status.CurrentStance, StanceId.Prone, blendTime);
            status.ProneBlocked = 0;
            lie.ClearedYaw = new Angle(yaw);
            if (fit.Kind == ProneFitKind.Fits)
            {
                lie.Active = 0; lie.Seconds = default;
            }
            else
            {
                lie.Yaw = new Angle(fit.Yaw);
                lie.From = tf.Position; lie.To = fit.Position;
                lie.StartedAt = (SimInstant)now;
                lie.Seconds = new SimDuration(seconds);
                lie.Active = 1;
            }
            Store(repo, entity, hadLie, lie);
            return true;
        }

        private static void Store(EntityRepository repo, Entity entity, bool hadLie, in ProneLie lie)
        {
            if (hadLie) repo.GetComponentRW<ProneLie>(entity) = lie;
            else repo.AddComponent(entity, lie);   // WITH its final value (the parallel rule: never add, then write)
        }

        /// <summary>A request for any stance but Prone: the lie ends and a refusal stands no longer.</summary>
        private static void ClearProne(EntityRepository repo, Entity entity, ref StanceStatus status)
        {
            status.ProneBlocked = 0;
            if (repo.IsComponentTypeRegistered<ProneLie>() && repo.HasComponent<ProneLie>(entity))
            {
                ref var lie = ref repo.GetComponentRW<ProneLie>(entity);
                lie.Active = 0; lie.Seconds = default;
            }
        }
    }
}

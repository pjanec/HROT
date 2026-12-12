using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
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
    /// ⭐⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-7, PC-8, PC-9, PC-11) — the muscle's every-frame half of the prone clearance, registered
    /// right after <see cref="StanceTransitionSystem"/> (which resolves a prone request and writes <see cref="ProneLie"/>): ① SLIDES the man's real position from
    /// <see cref="ProneLie.From"/> to <see cref="ProneLie.To"/> over the transition's own seconds (no pop; on Stride the external <c>SimTransform</c> write is
    /// teleported into the body); ② while prone, an AIM that turns more than <c>ReAimDegrees</c> off the yaw the body was checked for re-resolves it (push back
    /// only — an aiming man is never turned away; none fits ⇒ he rises to crouch, <c>ProneBlocked</c>); ③ a refused prone is re-tried once the man has moved
    /// more than <c>MoveRetryMetres</c> from where it was refused. 🔒 Writes only its own entity's <c>SimTransform</c> / <c>ProneLie</c> / <c>StanceStatus</c>;
    /// terrain is read, never written. ⛔ No LINQ, no allocation in the steady state (the query is cached; nothing is created per frame).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class ProneClearanceSystem : IEcsModuleSystem
    {
        private readonly IAnimationBackend _backend;
        private EntityQuery _query = null!;
        private EntityRepository? _queryRepo;

        public ProneClearanceSystem(IAnimationBackend backend) { _backend = backend; }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // PC-10 — a replay plays the recorded lie / SimTransform
            if (view is not EntityRepository repo)
                throw new InvalidOperationException($"{nameof(ProneClearanceSystem)} requires direct EntityRepository access.");
            if (!repo.IsComponentTypeRegistered<ProneLie>()) return;
            if (!ReferenceEquals(_queryRepo, repo))
            {
                _query = repo.Query().With<ProneLie>().With<StanceStatus>().With<StanceIntent>().With<SimTransform>().Build();
                _queryRepo = repo;
            }

            TerrainWorld? world = null; bool worldRead = false;
            double now = Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo);
            var p = ProneClearanceParams.Default;

            foreach (var entity in _query)
            {
                ref var lie = ref repo.GetComponentRW<ProneLie>(entity);
                ref var status = ref repo.GetComponentRW<StanceStatus>(entity);
                var intent = repo.GetComponentRO<StanceIntent>(entity);
                ref var tf = ref repo.GetComponentRW<SimTransform>(entity);

                // ③ PC-8 — a refused prone is re-tried once he has moved: un-ack the version, StanceTransitionSystem resolves it again next tick
                if (status.ProneBlocked != 0)
                {
                    if (intent.TargetStance == StanceId.Prone && intent.Version != 0
                        && Vector2.DistanceSquared(new Vector2(tf.Position.X, tf.Position.Y), new Vector2(lie.BlockedAt.X, lie.BlockedAt.Y)) > p.MoveRetryMetres * p.MoveRetryMetres)
                        status.AckVersion = intent.Version - 1;
                    continue;
                }

                // ① PC-7 — the slide
                if (lie.Active != 0 && lie.Seconds.Seconds > 0f)
                {
                    float progress = (float)Math.Clamp((now - lie.StartedAt.Seconds) / lie.Seconds.Seconds, 0.0, 1.0);
                    var at = Vector3.Lerp(lie.From, lie.To, progress);
                    tf.Position = new Vector3(at.X, at.Y, tf.Position.Z);
                    if (progress >= 1f) lie.Seconds = default;   // finished: the final position is written once, never again
                }

                // ② PC-9 — an aim that turns away from the yaw the body was checked for
                bool prone = status.CurrentStance == StanceId.Prone || (status.Phase == StanceTransitionPhase.Transitioning && intent.TargetStance == StanceId.Prone);
                if (!prone) continue;
                if (!Fdp.Toolkit.Combat.WeaponPostureOf.TryAimPoint(repo, entity, out var aimAt)) continue;
                var toAim = new Vector2(aimAt.X - tf.Position.X, aimAt.Y - tf.Position.Y);
                if (toAim.LengthSquared() < 0.01f) continue;
                float aimYaw = MathF.Atan2(toAim.Y, toAim.X);
                if (YawDelta(aimYaw, lie.ClearedYaw.Radians) <= p.ReAimDegrees * (MathF.PI / 180f)) continue;

                if (!worldRead) { world = EqsTerrainSight.World(repo); worldRead = true; }
                if (world == null) continue;
                var fit = ProneClearance.Resolve(world, tf.Position, tf.Position.Z, aimYaw, aiming: true, PersonBody.IsArmed(repo, entity), in p);
                switch (fit.Kind)
                {
                    case ProneFitKind.Fits:
                        lie.ClearedYaw = new Angle(aimYaw);
                        break;
                    case ProneFitKind.Pushed:
                        lie.Yaw = new Angle(aimYaw); lie.ClearedYaw = new Angle(aimYaw);
                        lie.From = tf.Position; lie.To = fit.Position; lie.StartedAt = (SimInstant)now;
                        lie.Seconds = new SimDuration(StanceTiming.CrouchSeconds); lie.Active = 1;
                        break;
                    default:   // Blocked: he starts firing toward a wall he cannot lie before — he rises to crouch
                        ProneLieSupport.Refuse(repo, _backend, entity, ref status, ref lie, tf.Position, now);
                        break;
                }
            }
        }

        /// <summary>The absolute difference of two yaws (radians), wrapped to 0…π.</summary>
        internal static float YawDelta(float a, float b)
        {
            float d = MathF.Abs(MathF.IEEERemainder(a - b, 2f * MathF.PI));
            return d;
        }
    }

    /// <summary>The pieces the two prone-clearance systems share (one implementation).</summary>
    internal static class ProneLieSupport
    {
        /// <summary>
        /// PC-8 — the muscle does NOT perform prone (or no longer holds it): the man is CROUCHED (the backend is asked for it if he is not already), the report says
        /// <c>ProneBlocked</c> and where, and any lie is dropped. The brain's intent stays Prone (it is the brain's); nothing is re-tried until he has moved.
        /// ⚠ The stance is written at once (no <c>Transitioning</c> phase): the state reporter ends a transition only when the backend reaches the INTENT's stance, which
        /// a refusal never does.
        /// </summary>
        public static void Refuse(EntityRepository repo, IAnimationBackend backend, Entity entity, ref StanceStatus status, ref ProneLie lie, Vector3 at, double now)
        {
            if (status.CurrentStance != StanceId.Crouched)
            {
                float seconds = StanceTiming.SecondsBetween(status.CurrentStance, StanceId.Crouched);
                if (repo.HasComponent<CharacterAnimationDefRuntime>(entity))
                {
                    var def = repo.GetComponentRO<CharacterAnimationDefRuntime>(entity);
                    var handle = new AnimationBackendHandle
                    {
                        Index = (uint)(def.BackendHandle & 0xFFFFFFFF),
                        Generation = (uint)((def.BackendHandle >> 32) & 0xFFFFFFFF),
                    };
                    backend.RequestStanceChange(handle, (byte)StanceId.Crouched, seconds);
                }
                status.FromStance = status.CurrentStance;
                status.CurrentStance = StanceId.Crouched;
                status.TransitionStartedAt = (SimInstant)now;
                status.TransitionSeconds = new SimDuration(seconds);
            }
            status.Phase = StanceTransitionPhase.Locked;
            status.ProneBlocked = 1;
            lie.Active = 0;
            lie.Seconds = default;
            lie.BlockedAt = at;
        }

        /// <summary>The yaw (radians) a person at <paramref name="at"/> faces: toward his aim when he aims, else his body's.</summary>
        public static float FacingYaw(EntityRepository repo, Entity entity, Vector3 at, Quaternion rotation, out bool aiming)
        {
            if (Fdp.Toolkit.Combat.WeaponPostureOf.TryAimPoint(repo, entity, out var aimAt))
            {
                var toAim = new Vector2(aimAt.X - at.X, aimAt.Y - at.Y);
                if (toAim.LengthSquared() > 0.01f) { aiming = true; return MathF.Atan2(toAim.Y, toAim.X); }
            }
            aiming = false;
            return Fdp.Toolkit.Terrain.TerrainObstacles.Yaw(rotation);
        }
    }
}

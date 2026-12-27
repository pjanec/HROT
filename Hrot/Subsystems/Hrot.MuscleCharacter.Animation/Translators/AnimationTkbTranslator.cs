using System;
using System.Collections.Generic;
using Fbt;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Core.Tkb;
using Fdp.Toolkit.Behavior;
using Hrot.MuscleCharacter.Animation.Baking;
using Hrot.MuscleCharacter.Animation.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.MuscleCharacter.Animation.Translators
{
    /// <summary>
    /// TKB entity translator for animation descriptors (DD-4 §4, DD-1 §5.3).
    /// Projects CharacterAnimationDefDto into replicated and Muscle-internal components
    /// during ghost promotion. Manages per-class baked data cache and hot-reload invalidation.
    /// </summary>
    public sealed class AnimationTkbTranslator : ITkbEntityTranslator, IDisposable
    {
        /// <summary>
        /// Per-class baked animation cache, keyed by class ID.
        /// </summary>
        private readonly BakedAnimationCache _cache;

        /// <summary>
        /// Initialize the translator with hot-reload support.
        /// </summary>
        /// <param name="hotReloadEvents">Hot-reload event service (can be null if not available).</param>
        public AnimationTkbTranslator(ITkbHotReloadEvents? hotReloadEvents)
        {
            _cache = new BakedAnimationCache(hotReloadEvents);
        }

        /// <summary>
        /// Report the descriptor types consumed by this translator.
        /// </summary>
        public IEnumerable<Type> GetConsumedDescriptors()
        {
            yield return typeof(CharacterAnimationDefDto);
        }

        /// <summary>
        /// ⭐ <c>CE-3252</c> (LD-F): the look-at components are added to every character now, <c>AimConfig</c> or not. ⭐ None carries <c>[PerInstanceValue]</c>: animation
        /// channels and executor state legitimately start empty on tick 0.
        /// </summary>
        public IEnumerable<Type> GetProducedComponents()
        {
            yield return typeof(AnimationChannel);
            yield return typeof(LookAtChannel);
            yield return typeof(StanceIntent);
            yield return typeof(StanceStatus);
            yield return typeof(AnimationMontageQueue);
            yield return typeof(AnimationMontageQueueState);
            yield return typeof(CharacterAnimationDefRuntime);
            yield return typeof(AnimationExecutorState);
            yield return typeof(LookAtExecutorState);
            yield return typeof(Fdp.Toolkit.Perception.Look.LookState);
        }

        /// <summary>
        /// Project animation descriptor onto a promoted entity.
        /// Injects replicated channel components, stance components, queue components,
        /// and internal executor state components. All injections are guarded by
        /// IsComponentTypeRegistered checks per DD-4 §4.2.
        /// </summary>
        /// <param name="repo">Entity repository.</param>
        /// <param name="entity">Target entity being promoted.</param>
        /// <param name="template">TKB template carrying the descriptor.</param>
        public void Inject(EntityRepository repo, Entity entity, TkbTemplate template)
        {
            if (repo == null)
                throw new ArgumentNullException(nameof(repo));

            if (template == null)
                throw new ArgumentNullException(nameof(template));

            // Try to get the animation descriptor from the template
            var def = template.GetDescriptor<CharacterAnimationDefDto>();
            if (def == null)
                return;  // Template doesn't have animation data; non-humanoid or disabled

            // --- Replicated/contractual components (DD-1 §5.1) ---

            if (repo.IsComponentTypeRegistered<AnimationChannel>())
            {
                repo.AddComponent(entity, new AnimationChannel
                {
                    ActiveAction = 0,
                    BehaviorInstanceId = 0,
                    ActionInstanceId = 0,
                });
            }

            // ⭐ CE-513 / R-180 — the Muscle's report beside the Brain's request (DispatchedInstanceId 0, Failure = nothing picked up).
            if (repo.IsComponentTypeRegistered<AnimationChannelStatus>())
                repo.AddComponent(entity, new AnimationChannelStatus { DispatchedInstanceId = 0, Status = NodeStatus.Failure });

            // ⭐ CE-3252 (LD-F, G2) — every PERSON can be told where to look (a character def is a humanoid body); ⛔ it used to need an
            //   AimConfig, which the shipped mannequin has none of, so the look-at path was inert on every unit.
            if (repo.IsComponentTypeRegistered<LookAtChannel>())
            {
                repo.AddComponent(entity, new LookAtChannel
                {
                    ActiveAction = 0,
                    BehaviorInstanceId = 0,
                    ActionInstanceId = 0,
                });
            }

            // ⭐ CE-513 / R-180 — the Muscle's report beside the Brain's request (DispatchedInstanceId 0, Failure = nothing picked up).
            if (repo.IsComponentTypeRegistered<LookAtChannelStatus>())
                repo.AddComponent(entity, new LookAtChannelStatus { DispatchedInstanceId = 0, Status = NodeStatus.Failure });

            // Stance components — ⭐ CE-18086: only where he has none yet. The translators run TWICE for a spawned man (NetworkSpawningSystem, then BlueprintApplicationSystem at his
            //   ConstructionOrder): ⛔ the second pass overwrote the stance the scenario saved, so everybody loaded standing
            if (repo.IsComponentTypeRegistered<StanceIntent>() && !repo.HasComponent<StanceIntent>(entity))
            {
                repo.AddComponent(entity, new StanceIntent
                {
                    TargetStance = (StanceId)def.SupportedStances[0],  // Default to first declared stance
                    BlendTime = 0.3f,
                    Version = 0,
                });
            }

            if (repo.IsComponentTypeRegistered<StanceStatus>() && !repo.HasComponent<StanceStatus>(entity))
            {
                repo.AddComponent(entity, new StanceStatus
                {
                    CurrentStance = (StanceId)def.SupportedStances[0],
                    Phase = StanceTransitionPhase.Idle,
                    TransitionProgress = 0f,
                    AckVersion = 0,
                });
            }

            // Montage queue components
            if (repo.IsComponentTypeRegistered<AnimationMontageQueue>())
            {
                repo.AddComponent(entity, default(AnimationMontageQueue));
            }

            if (repo.IsComponentTypeRegistered<AnimationMontageQueueState>())
            {
                repo.AddComponent(entity, new AnimationMontageQueueState
                {
                    CurrentEntryIndex = 0xFF,
                    EntryElapsedSeconds = 0f,
                    InBlendOutWindow = false,
                    ObservedQueueVersion = 0,
                });
            }

            // --- Runtime-only components (DD-1 §5.2) ---

            if (repo.IsComponentTypeRegistered<CharacterAnimationDefRuntime>())
            {
                // Bake the DTO into runtime-friendly form using the cache
                var templateId = template.TkbType;  // Use TKB template ID as class key
                var bakedData = _cache.GetOrBake(templateId, def);

                // BackendHandle is used to identify which baked data to use
                // For now, use the templateId as the handle
                repo.AddComponent(entity, new CharacterAnimationDefRuntime
                {
                    BackendHandle = templateId,
                    StanceCount = (byte)def.SupportedStances.Count,
                    SlotCount = (byte)def.Slots.Count,
                });
            }

            if (repo.IsComponentTypeRegistered<AnimationExecutorState>())
            {
                repo.AddComponent(entity, default(AnimationExecutorState));
            }

            if (repo.IsComponentTypeRegistered<LookAtExecutorState>())
            {
                repo.AddComponent(entity, default(LookAtExecutorState));
            }

            // ⭐ CE-3252 (LD-E) — where he looks, written on the muscle and read everywhere.
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Look.LookState>())
                repo.AddComponent(entity, default(Fdp.Toolkit.Perception.Look.LookState));
        }

        /// <summary>
        /// Dispose the translator and release resources.
        /// </summary>
        public void Dispose()
        {
            _cache?.Dispose();
        }
    }
}

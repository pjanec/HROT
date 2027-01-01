using Fdp.Toolkit.Replication;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Threading;
using Fdp.Core;
using Fdp.Core.FlightRecorder;

namespace Fdp.Toolkit.ReplayBrowser.Search
{
    /// <summary>
    /// Headless recording search engine. Each public method opens its own
    /// PlaybackController and EntityRepository, completely isolated from the GUI context.
    /// </summary>
    public sealed class RecordingSearchService : IRecordingSearchService
    {
        private readonly IPredicateCompiler _predicateCompiler;
        private readonly IEventScannerCompiler _eventScannerCompiler;

        // Cached generic MethodInfo for RegisterComponent<T>(DataPolicy?).
        private static readonly MethodInfo _registerComponentMethod =
            typeof(EntityRepository).GetMethod(
                "RegisterComponent",
                new[] { typeof(DataPolicy?) })!;

        public RecordingSearchService(
            IPredicateCompiler predicateCompiler,
            IEventScannerCompiler eventScannerCompiler)
        {
            _predicateCompiler = predicateCompiler
                ?? throw new ArgumentNullException(nameof(predicateCompiler));
            _eventScannerCompiler = eventScannerCompiler
                ?? throw new ArgumentNullException(nameof(eventScannerCompiler));
        }

        // ── IRecordingSearchService ──────────────────────────────────────────

        /// <inheritdoc/>
        public IReadOnlyList<SearchResultDto> ExecuteSearch(string fdpPath, SearchPredicateDto root, TargetEntityFilter? entityFilter = null, CancellationToken ct = default)
        {
            if (fdpPath == null) throw new ArgumentNullException(nameof(fdpPath));
            if (root == null) throw new ArgumentNullException(nameof(root));

            // Dispatch to specialized loop by root predicate type.
            if (root is TransientEventPredicateDto eventPred)
                return RunEventScan(fdpPath, eventPred, entityFilter, ct);

            // ⭐ R-4077 extension (DESIGN_Director_Timeline_Editor.md §9c ③) — a ring's new entries, the same scanner the timeline indexes with.
            if (root is RingEntryPredicateDto ringPred)
                return RunRingScan(fdpPath, ringPred, entityFilter, ct);

            if (root is LifecyclePredicateDto lifecyclePred)
            {
                var ranges = ExecuteLifecycleSearch(fdpPath, lifecyclePred, entityFilter, ct);
                // Flatten lifecycle results into SearchResultDto for uniform output.
                var flat = new List<SearchResultDto>(ranges.Count);
                foreach (var lr in ranges)
                    flat.Add(new SearchResultDto(lr.StartFrame, 0L, lr.Entity, lr.MatchContext, NetworkId: lr.NetworkId));
                return flat;
            }

            // All other types (component, structural, spatial, compound) use the frame-step loop.
            return RunFrameStepScan(fdpPath, root, entityFilter, ct);
        }

        /// <summary>Does the condition (or any part of a compound) use <see cref="SearchOperator.Changed"/>?</summary>
        public static bool UsesChanged(SearchPredicateDto p) => p switch
        {
            PropertyMatchDto m => m.Operator == SearchOperator.Changed,
            BehaviorParamPredicateDto b => b.Operator == SearchOperator.Changed,   // ⭐ CE-3935 (G3) — a behaviour field's change needs the lag frame too
            CompoundPredicateDto c => c.Conditions.Exists(UsesChanged),
            _ => false,
        };

        /// <inheritdoc/>
        public IReadOnlyList<LifecycleSearchResultDto> ExecuteLifecycleSearch(
            string fdpPath,
            LifecyclePredicateDto criteria,
            TargetEntityFilter? entityFilter = null,
            CancellationToken ct = default)
        {
            if (fdpPath == null) throw new ArgumentNullException(nameof(fdpPath));
            if (criteria == null) throw new ArgumentNullException(nameof(criteria));

            return RunLifecycleScan(fdpPath, criteria, entityFilter, ct);
        }

        // ── Frame-step scan (component / structural / spatial / compound) ────

        private List<SearchResultDto> RunFrameStepScan(string fdpPath, SearchPredicateDto root, TargetEntityFilter? entityFilter, CancellationToken ct)
        {
            var results = new List<SearchResultDto>(64);

            using var playback = new PlaybackController(fdpPath);
            var repo = new EntityRepository();
            var bus = new FdpEventBus();

            RegisterAllComponents(repo, playback);
            playback.EventBus = bus;

            // Compile predicate and extract mandatory component types for early exit.
            var compiledFn = _predicateCompiler.CompileComponentPredicate(root);
            var mandatory = _predicateCompiler.ExtractMandatoryComponents(root);

            // Check if any mandatory component has a registered table in the replay repo.
            // If none do, no match is possible — skip the scan entirely.
            if (mandatory.Count > 0)
            {
                var registeredTables = repo.GetRegisteredComponentTypes();
                bool hasAnyMandatory = false;
                foreach (var t in mandatory)
                {
                    if (registeredTables.ContainsKey(t)) { hasAnyMandatory = true; break; }
                }
                if (!hasAnyMandatory)
                    return results; // Zero-allocation early exit for SR-T34 scenario.
            }

            // Specialized state for structural and spatial modes (allocated once before loop).
            // ⭐ CE-1302 — the ONE structural evaluation, shared with the timeline's Life lanes (StructuralScanner).
            var structuralScanner = root is StructuralPredicateDto structuralPred ? new StructuralScanner(structuralPred) : null;
            var spatialState = root is SpatialBoundingPredicateDto ? new HashSet<Entity>() : null;
            int stamped = 0; List<int>? gone = null;
            // ⭐ CE-4205: "is inside" is the one compiler's level arm (compiled after the replay's components are registered); the enter / exit edge stays here
            var spatialLevel = root is SpatialBoundingPredicateDto { PositionComponentType: not null } sp ? _predicateCompiler.CompileLevelPredicate(sp) : null;

            // Build EntityQuery for component and compound modes.
            EntityQuery? deltaQuery = BuildDeltaQuery(repo, root, mandatory);
            var frameCandidates = new List<Entity>(32);
            var previousMatches = new HashSet<int>();

            // ⭐ CE-1266 — "Changed" over a recording compares each frame with the ONE BEFORE: a second playback of the same file steps one
            //   frame behind and is the baseline (the breakpoint's pre-tick copy, live). ⛔ Without it Changed matched every frame the
            //   record was written — measured live `2026-10-23`: 8581 hits for a unit that changed its task nine times.
            using var lag = deltaQuery != null && UsesChanged(root) ? new PlaybackController(fdpPath) : null;
            EntityRepository? lagRepo = null;
            if (lag != null)
            {
                lagRepo = new EntityRepository();
                RegisterAllComponents(lagRepo, lag);
                lag.EventBus = new FdpEventBus();
            }

            while (playback.StepForward(repo))
            {
                if (ct.IsCancellationRequested) break;
                int frame = playback.CurrentFrame;
                long ticks = playback.GetFrameMetadata(frame).WallClockTicks;

                // ── Component / Compound property mode ───────────────────────
                if (deltaQuery != null)
                {
                    frameCandidates.Clear();
                    using (PredicateChangeBaseline.Use(lagRepo))
                    {
                        foreach (var entity in deltaQuery)
                        {
                            if (entityFilter != null && !entityFilter.Passes(repo, entity)) continue;
                            if (compiledFn(repo, entity))
                            {
                                frameCandidates.Add(entity);
                                results.Add(new SearchResultDto(frame, ticks, entity,
                                    BuildComponentContext(root, repo, entity)));
                            }
                        }
                    }
                    if (lag != null) lag.StepForward(lagRepo!);   // the baseline catches up: it now holds this frame

                    previousMatches.Clear();
                    for (int i = 0; i < frameCandidates.Count; i++)
                        previousMatches.Add(frameCandidates[i].Index);
                }

                // ── Spatial mode ─────────────────────────────────────────────
                if (root is SpatialBoundingPredicateDto spatial && spatialState != null && spatialLevel != null)
                {
                    RunSpatialFrame(repo, frame, ticks, spatial, spatialLevel, spatialState, results, entityFilter);
                }

                // ── Structural mode ──────────────────────────────────────────
                structuralScanner?.Scan(repo, frame, ticks, results, entityFilter);
                StampIds(repo, results, ref stamped, ref gone);

                // Per-frame cleanup: remove destroyed entities from state sets.
                var destroyed = repo.GetDestructionLog();
                if (destroyed.Count > 0)
                {
                    for (int i = 0; i < destroyed.Count; i++)
                    {
                        Entity dead = destroyed[i];
                        spatialState?.Remove(dead);
                    }
                }

                repo.ClearDestructionLog();
            }

            NameTheGone(fdpPath, results, gone);
            return results;
        }

        /// <summary>⭐ <c>CE-13440</c> — WHOSE a hit is, read from the world AT the hit's frame: the results added since <paramref name="from"/> get their
        /// unit's network id (0 = it has none). ⛔ The HTTP search looked the handles up in a reader standing at some other frame, where most
        /// units were not born yet or their slot was another's ⇒ <c>networkId: null</c>.</summary>
        private static void StampIds(EntityRepository repo, List<SearchResultDto> results, ref int from, ref List<int>? gone)
        {
            for (; from < results.Count; from++)
            {
                int id = IdOf(repo, results[from].Entity);
                if (id > 0) results[from] = results[from] with { NetworkId = id };
                else if (!results[from].Entity.IsNull && !repo.IsAlive(results[from].Entity)) (gone ??= new List<int>()).Add(from);
            }
        }

        private static int IdOf(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
                ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(repo, e) : 0;

        /// <summary>⭐ <c>CE-13440</c> — a hit ON the frame its unit went (a removal): the world at that frame no longer knows it, the frame before does.
        /// One look per unit; a unit still alive at its hit has no network id and is left at 0.</summary>
        private static void NameTheGone(string fdpPath, List<SearchResultDto> results, List<int>? gone)
        {
            if (gone == null) return;
            ReplayBrowserContext? reader = null;
            var seen = new Dictionary<Entity, int>();
            try
            {
                foreach (int i in gone)
                {
                    var h = results[i];
                    if (h.FrameIndex <= 0) continue;
                    if (!seen.TryGetValue(h.Entity, out int id))
                    {
                        if (reader == null) { reader = new ReplayBrowserContext(); reader.LoadRecording(fdpPath); }
                        reader.SeekToFrame(h.FrameIndex - 1, suppressHistory: true);
                        seen[h.Entity] = id = IdOf(reader.SandboxRepo, h.Entity);
                    }
                    if (id > 0) results[i] = h with { NetworkId = id };
                }
            }
            finally { reader?.Dispose(); }
        }

        // ── Event scan ───────────────────────────────────────────────────────

        private List<SearchResultDto> RunEventScan(string fdpPath, TransientEventPredicateDto predicate, TargetEntityFilter? entityFilter, CancellationToken ct)
        {
            EventScannerDelegate scanner = _eventScannerCompiler.CompileScanner(predicate);
            var results = new List<SearchResultDto>(64);

            using var playback = new PlaybackController(fdpPath);
            var repo = new EntityRepository();

            RegisterAllComponents(repo, playback);
            int stamped = 0; List<int>? gone = null;
            // CRITICAL: set EventBus BEFORE the loop so ApplyFrame injects events. ⭐ CE-3293 S3 — the repository's own bus, so
            //   the scanner reads them through the repository (rule 4).
            playback.EventBus = repo.Bus;

            // Per DESIGN.md §6.4 strict contract: step first, then scan, no ClearCurrentBuffers.
            while (playback.StepForward(repo))
            {
                if (ct.IsCancellationRequested) break;
                int frame = playback.CurrentFrame;
                long ticks = playback.GetFrameMetadata(frame).WallClockTicks;
                // Step 1 already happened (StepForward injected events into bus).
                // Step 2: scan immediately without clearing the bus.
                scanner(repo, frame, ticks, results, entityFilter);
                StampIds(repo, results, ref stamped, ref gone);
                // Deliberately NO bus.ClearCurrentBuffers() here — this is the SR-T38 invariant.
            }

            NameTheGone(fdpPath, results, gone);
            return results;
        }

        // ── Ring-entry scan (R-4077 extension) ───────────────────────────────

        private List<SearchResultDto> RunRingScan(string fdpPath, RingEntryPredicateDto predicate, TargetEntityFilter? entityFilter, CancellationToken ct)
        {
            var scanner = RingEntryScanner.Compile(predicate);
            var results = new List<SearchResultDto>(64);
            using var playback = new PlaybackController(fdpPath);
            var repo = new EntityRepository();
            RegisterAllComponents(repo, playback);
            int stamped = 0; List<int>? gone = null;
            while (playback.StepForward(repo))
            {
                if (ct.IsCancellationRequested) break;
                int frame = playback.CurrentFrame;
                scanner.Scan(repo, frame, playback.GetFrameMetadata(frame).WallClockTicks, results, entityFilter);
                StampIds(repo, results, ref stamped, ref gone);
            }
            NameTheGone(fdpPath, results, gone);
            return results;
        }

        // ── Lifecycle scan ───────────────────────────────────────────────────

        private List<LifecycleSearchResultDto> RunLifecycleScan(
            string fdpPath,
            LifecyclePredicateDto criteria,
            TargetEntityFilter? entityFilter,
            CancellationToken ct)
        {
            var activeRanges = new Dictionary<Entity, (int Start, int Id)>(); // entity -> startFrame, its network id (⭐ CE-13440: read while it lives)
            var results = new List<LifecycleSearchResultDto>(32);

            using var playback = new PlaybackController(fdpPath);
            var repo = new EntityRepository();

            RegisterAllComponents(repo, playback);
            var matches = _predicateCompiler.CompileLevelPredicate(criteria);   // ⭐ CE-4205: "matches the criteria" = the one compiler's level arm

            int eofFrame = 0;

            while (playback.StepForward(repo))
            {
                if (ct.IsCancellationRequested) break;
                int frame = playback.CurrentFrame;
                eofFrame = frame;

                // Detect births: check all alive entities for criteria match.
                int maxIdx = repo.MaxEntityIndex;
                for (int i = 0; i <= maxIdx; i++)
                {
                    Entity entity = repo.GetEntityByIndex(i);
                    if (entity.IsNull) continue;
                    if (entityFilter != null && !entityFilter.Passes(repo, entity)) continue;
                    if (activeRanges.TryGetValue(entity, out var open))
                    {
                        if (open.Id == 0 && IdOf(repo, entity) is > 0 and var late) activeRanges[entity] = (open.Start, late);
                        continue;
                    }

                    if (matches(repo, entity))
                        activeRanges[entity] = (frame, IdOf(repo, entity));
                }

                // Detect deaths via destruction log.
                var destroyed = repo.GetDestructionLog();
                for (int i = 0; i < destroyed.Count; i++)
                {
                    Entity dead = destroyed[i];
                    if (activeRanges.TryGetValue(dead, out var range))
                    {
                        results.Add(new LifecycleSearchResultDto(
                            dead, range.Start, frame,
                            BuildLifecycleContext(dead, criteria), range.Id));
                        activeRanges.Remove(dead);
                    }
                }

                repo.ClearDestructionLog();
            }

            // Flush remaining alive ranges at EOF.
            foreach (var kvp in activeRanges)
            {
                results.Add(new LifecycleSearchResultDto(
                    kvp.Key, kvp.Value.Start, eofFrame,
                    BuildLifecycleContext(kvp.Key, criteria), kvp.Value.Id));
            }

            return results;
        }

        // ── Spatial frame processing ─────────────────────────────────────────

        private static void RunSpatialFrame(
            EntityRepository repo,
            int frame,
            long ticks,
            SpatialBoundingPredicateDto predicate,
            Func<EntityRepository, Entity, bool> insideLevel,
            HashSet<Entity> insideZone,
            List<SearchResultDto> results,
            TargetEntityFilter? entityFilter)
        {
            if (predicate.PositionComponentType == null) return;

            int typeId = ComponentTypeRegistry.GetId(predicate.PositionComponentType);
            if (typeId < 0) return;

            // Build a query for entities with the position component.
            EntityQuery posQuery = repo.Query().WithComponentId(typeId).Build();
            BoundaryEvent trigger = predicate.TriggerEvent;

            repo.QueryDelta(posQuery, 0, entity =>
            {
                if (entityFilter != null && !entityFilter.Passes(repo, entity)) return;
                if (!repo.HasComponentByTypeId(entity, typeId)) return;

                bool nowInside = insideLevel(repo, entity);
                bool wasInside = insideZone.Contains(entity);

                if (nowInside && !wasInside)
                {
                    insideZone.Add(entity);
                    if (trigger != BoundaryEvent.Exit)
                        results.Add(new SearchResultDto(frame, ticks, entity, "Entered Area"));
                }
                else if (!nowInside && wasInside)
                {
                    insideZone.Remove(entity);
                    if (trigger != BoundaryEvent.Entry)
                        results.Add(new SearchResultDto(frame, ticks, entity, "Exited Area"));
                }
            });
        }

        // ── Structural frame processing ──────────────────────────────────────


        private static string BuildLifecycleContext(Entity entity, LifecyclePredicateDto criteria)
        {
            return criteria.IdentifierType switch
            {
                EntityIdentifierType.EcsHandle => "EcsHandle:" + entity.Index,
                EntityIdentifierType.NetworkId => "NetworkId:" + criteria.TargetValue,
                _ => "Name:" + criteria.TargetValue
            };
        }

        // ── Context message builders ─────────────────────────────────────────

        private static string BuildComponentContext(
            SearchPredicateDto root,
            EntityRepository repo,
            Entity entity)
        {
            if (root is PropertyMatchDto pm)
                return pm.ComponentType.Name + "." + pm.PropertyPath + " matched";
            return "Matched";
        }

        // ── EntityQuery builder ──────────────────────────────────────────────

        private static EntityQuery? BuildDeltaQuery(
            EntityRepository repo,
            SearchPredicateDto root,
            IReadOnlyList<Type> mandatory)
        {
            if (root is StructuralPredicateDto || root is SpatialBoundingPredicateDto)
                return null; // These modes handle iteration themselves.

            var qb = repo.Query();

            foreach (var t in mandatory)
            {
                int id = ComponentTypeRegistry.GetId(t);
                if (id >= 0)
                {
                    qb.WithComponentId(id);
                }
            }

            // If no mandatory components, query all entities (no type filter).
            return qb.Build();
        }

        // ── Component registration ───────────────────────────────────────────

        /// <summary>
        /// Registers all globally-known component types in <paramref name="repo"/> so that
        /// PlaybackSystem.ApplyChunkData can find the tables during frame restoration.
        /// </summary>
        internal static void RegisterAllComponents(EntityRepository repo, PlaybackController playback)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic) continue;
                string? fullName = assembly.FullName;
                if (!string.IsNullOrEmpty(fullName) &&
                    (fullName.StartsWith("System", StringComparison.Ordinal) ||
                     fullName.StartsWith("Microsoft", StringComparison.Ordinal)))
                {
                    continue;
                }

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = System.Array.FindAll(ex.Types, t => t != null)!;
                }
                catch
                {
                    continue;
                }

                foreach (Type type in types)
                {
                    if (type.GetCustomAttributes(typeof(ComponentIdAttribute), false).Length == 0) continue;
                    try
                    {
                        ComponentTypeRegistry.GetOrRegisterManaged(type);
                    }
                    catch
                    {
                        // Skip types that cannot be registered.
                    }
                }
            }

            // Prefer schema manifest (only registers types actually in the recording).
            var manifest = playback.Metadata?.SchemaManifest;
            if (manifest != null && manifest.Count > 0)
            {
                foreach (var kvp in manifest)
                {
                    int typeId = kvp.Key;
                    Type? type = ComponentTypeRegistry.GetType(typeId);
                    if (type == null) continue;
                    TryRegisterComponentByType(repo, type);
                }
                return;
            }

            // Fallback: register all globally-known component types.
            foreach (Type type in ComponentTypeRegistry.GetAllTypes())
                TryRegisterComponentByType(repo, type);
        }

        private static void TryRegisterComponentByType(EntityRepository repo, Type type)
        {
            if (_registerComponentMethod == null) return;
            try
            {
                var concrete = _registerComponentMethod.MakeGenericMethod(type);
                concrete.Invoke(repo, new object?[] { null });
            }
            catch
            {
                // Silently skip types that cannot be registered (e.g. abstract or pointer types).
            }
        }
    }
}

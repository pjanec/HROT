using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Fdp.Core;
using Fdp.Core.Serialization;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Scenario;

namespace Fdp.Toolkit.Diagnostics
{
    /// <summary>
    /// Default implementation of <see cref="IEntityStateExtractionService"/>.
    /// Walks the <see cref="EntityRepository"/> directly without touching any Presentation code.
    /// When a <see cref="ScenarioSerializer"/> is supplied, component data is produced via the
    /// unified serialization pipeline (translator chain + FdpAutoSerializer) so that custom
    /// translators such as <c>BrainDiagnosticsTranslator</c> (⚠ a historical NAME — the component it was named for is retired; it dumps the root params slot, §30.28)
    /// emit readable DTO output instead of raw fixed-buffer bytes.
    /// </summary>
    public sealed class EntityStateExtractionService : IEntityStateExtractionService
    {
        private readonly EntityRepository  _repo;
        private readonly NetworkEntityMap? _entityMap;
        private readonly ScenarioSerializer? _serializer;

        /// <param name="repo">The world repository to query.</param>
        /// <param name="entityMap">
        /// Optional map for NetworkId lookups.  When null the service still works but
        /// <see cref="EntityStateDumpDto.NetworkId"/> will be 0 for entities where the
        /// NetworkIdentity component is absent.
        /// </param>
        /// <param name="serializer">
        /// Optional scenario serializer.  When supplied, <see cref="ExtractEntities"/> routes
        /// component extraction through the translator pipeline so custom translators and
        /// FdpAutoSerializer produce the same output as the entity inspector clipboard path.
        /// When null, falls back to the direct reflection-based extraction.
        /// </param>
        public EntityStateExtractionService(EntityRepository repo, NetworkEntityMap? entityMap = null, ScenarioSerializer? serializer = null)
        {
            _repo       = repo ?? throw new ArgumentNullException(nameof(repo));
            _entityMap  = entityMap;
            _serializer = serializer;
        }

        /// <inheritdoc/>
        /// <summary>⭐ CE-4966 — the plain reflection read of every registered component an entity has (each read guarded), the fallback for an entity whose
        /// translator path threw.</summary>
        private Dictionary<string, object> ReflectedComponents(Entity entity, IReadOnlyDictionary<Type, IComponentTable> registeredTypes)
        {
            var components = new Dictionary<string, object>();
            foreach (var kvp in registeredTypes)
            {
                if (!_repo.HasComponentByTypeId(entity, kvp.Value.ComponentTypeId)) continue;
                object? raw = null;
                try { raw = kvp.Value.GetRawObject(entity.Index); } catch { /* not readable for this slot — skip */ }
                if (raw != null) components[kvp.Key.Name] = raw;
            }
            return components;
        }

        public IReadOnlyList<EntityStateDumpDto> ExtractEntities(IReadOnlyList<long>? networkIds = null)
        {
            // Build a fast lookup set when filtering is requested.
            HashSet<long>? filterSet = null;
            if (networkIds != null && networkIds.Count > 0)
            {
                filterSet = new HashSet<long>(networkIds);
            }

            var result = new List<EntityStateDumpDto>();

            // Pre-compute the snapshotable mask once when using the serializer path.
            var snapshotableMask = _serializer != null ? _repo.GetSnapshotableMask() : default;
            var resolver         = _serializer != null ? new DiagnosticGuidResolver()  : null;

            // ⭐⭐⭐ CE-171 follow-up — ALWAYS resolve the registered types, even on the serializer path.
            //    ⛔⛔ The serializer honours the SNAPSHOTABLE mask, which is correct for writing a scenario
            //    and WRONG for a diagnostic dump: a transient/NoScenario component simply vanishes. 📐 Measured
            //    on `--mode all` entity 1000 — adopting the serializer path alone took the dump from 34
            //    components to 29, silently losing `MissionPlanQueue`, `MissionAdapterState` and
            //    `ActiveMissionPlan`, i.e. exactly the mission state a behaviour investigation needs.
            //    ⇒ the dump is the UNION: translator-decoded where a translator exists, reflection for the
            //    rest. ⭐ Strictly additive — nothing the serializer emits is overwritten.
            var registeredTypes = _repo.GetRegisteredComponentTypes();

            for (int i = 0; i <= _repo.MaxEntityIndex; i++)
            {
                var entity = _repo.GetEntityByIndex(i);
                if (entity == Entity.Null || !_repo.IsAlive(entity)) continue;

                // Resolve network ID from NetworkIdentity component if available.
                int networkId = 0;
                if (_repo.HasComponent<NetworkIdentity>(entity))
                    networkId = _repo.GetComponent<NetworkIdentity>(entity).Value;

                // Apply filter.
                if (filterSet != null && !filterSet.Contains(networkId)) continue;

                Dictionary<string, object> components;
                string? error = null;

                // ⭐ CE-4966 (LC-40) — the translator path can THROW for one entity (a translator expecting a component it lacks); that entity is listed with
                //   its error and what reflection reads, ⛔ never the whole list failed (measured: GET /entities threw on every call for one broken entity)
                if (_serializer != null)
                    try
                {
                    // Unified path: route through the translator pipeline so custom
                    // translators (BrainDiagnosticsTranslator — a historical name, §30.28)
                    // and FdpAutoSerializer emit readable DTO output.
                    var componentsJson = _serializer.SerializeEntity(_repo, entity, resolver!, snapshotableMask);
                    components = JsonSerializer.Deserialize<Dictionary<string, object>>(
                        componentsJson.ToJsonString(), FdpJsonOptionsRegistry.DefaultRelaxed)
                        ?? new Dictionary<string, object>();

                    // ⭐ Fill the gaps the snapshotable mask left out. ⛔ Never overwrite a translator's
                    //   output — that projection is the richer one and is why this path is preferred.
                    foreach (var kvp in registeredTypes!)
                    {
                        var name = kvp.Key.Name;
                        if (components.ContainsKey(name)) continue;
                        if (!_repo.HasComponentByTypeId(entity, kvp.Value.ComponentTypeId)) continue;

                        object? raw = null;
                        try { raw = kvp.Value.GetRawObject(entity.Index); }
                        catch { /* unmanaged component not present for this slot — skip */ }

                        if (raw != null) components[name] = raw;
                    }
                }
                catch (Exception ex)
                {
                    error = $"{ex.GetType().Name}: {ex.Message}";
                    components = ReflectedComponents(entity, registeredTypes!);
                }
                else
                {
                    // Fallback: direct reflection-based extraction.
                    components = new Dictionary<string, object>();
                    foreach (var kvp in registeredTypes!)
                    {
                        var componentType  = kvp.Key;
                        var componentTable = kvp.Value;

                        int typeId = componentTable.ComponentTypeId;
                        if (!_repo.HasComponentByTypeId(entity, typeId)) continue;

                        object? rawObj = null;
                        try { rawObj = componentTable.GetRawObject(entity.Index); }
                        catch { /* unmanaged component not present for this slot — skip */ }

                        if (rawObj != null)
                            components[componentType.Name] = rawObj;
                    }
                }

                result.Add(new EntityStateDumpDto
                {
                    EntityId   = new[] { entity.Index, entity.Generation },
                    NetworkId  = networkId,
                    Components = components,
                    Error      = error,
                });
            }

            return result;
        }
    }
}

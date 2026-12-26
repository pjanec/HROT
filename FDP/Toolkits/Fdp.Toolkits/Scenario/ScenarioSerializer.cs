using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Core.Serialization.Migrations;
using Fdp.Toolkit.Replication.Extensions;

namespace Fdp.Toolkit.Scenario
{
    /// <summary>
    /// Serializes and deserializes an <see cref="EntityRepository"/> to/from an
    /// in-memory <see cref="JsonObject"/> DOM using the following schema (Phase 2):
    /// <code>
    /// {
    ///   "$meta": { "docType": "...", "schemaVersion": 1 },
    ///   "Header": { "TerrainName": "..." },
    ///   "Entities": {
    ///     "&lt;guid&gt;": { "ComponentName": { "field": "..." } }
    ///   }
    /// }
    /// </code>
    /// Legacy files that carry <c>Header.SubsystemType</c> instead of <c>$meta</c> are
    /// accepted on load for backward compatibility.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Build via <see cref="ScenarioSerializerBuilder"/>.  Do not construct directly.
    /// </para>
    /// <para>
    /// <b>Save pipeline per entity:</b>
    /// <list type="number">
    ///   <item>Obtain <c>remainingMask = globalSaveableMask &amp; entityComponentMask</c>.</item>
    ///   <item>For each registered <see cref="IEntityScenarioTranslator"/>: if
    ///     <c>CanTranslate</c> → <c>Extract</c> → add named entries → clear consumed bits.</item>
    ///   <item><see cref="FdpAutoSerializer"/> processes remaining set bits.</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Load pipeline:</b> Peek <c>Header.SubsystemType</c>; on mismatch return
    /// immediately.  Otherwise two-pass: create entities → resolve GUIDs → inject
    /// components.  Optionally stamps <see cref="Fdp.Core.EpisodeTag"/> when <c>asEpisode == true</c>.
    /// </para>
    /// </remarks>
    public sealed class ScenarioSerializer
    {
        /// <summary>
        /// Current scenario schema version written into the document <c>$meta</c> envelope.
        /// v2: entity DIS type is now persisted via the <c>DisEntityType</c> translator
        /// (added on top of the v1 component set). Load remains backward-compatible — v1
        /// files simply lack the <c>DisEntityType</c> entry.
        /// v3: <c>BrainBlackboard</c> is retired, so a document this serializer writes can no
        /// longer contain it — its output is v3-shaped by construction.
        /// </summary>
        /// <remarks>
        /// ⚠⚠ TWO PRODUCERS OF ONE FACT, and they must agree. This constant is what a SAVE
        /// stamps; <c>Hrot.Common.Scenario.Migrations.ScenarioMigrationModule.CurrentVersion</c>
        /// is the highest version the migration CHAIN understands. They live in different
        /// assemblies — Toolkits cannot reference Hrot.Common — so the duplication is structural
        /// and cannot be collapsed into one symbol.
        /// ⛔ If they drift, every freshly saved file claims a version the chain then tries to
        /// migrate, or worse is silently treated as older than it is.
        /// ⭐ Pinned by <c>ScenarioSchemaVersionAgreementTests</c> in <c>Hrot.Common.Tests</c>,
        /// which is the one place that can see both.
        /// </remarks>
        public const int CurrentSchemaVersion = 3;

        private readonly string _subsystemType;
        private readonly IEntityScenarioTranslator[] _translators;
        private readonly UnknownComponentPolicy _unknownComponentPolicy;

        /// <summary>Compiled 1:1 fallback serializer.</summary>
        public FdpAutoSerializer AutoSerializer { get; }

        internal ScenarioSerializer(
            string subsystemType,
            IEntityScenarioTranslator[] translators,
            FdpAutoSerializer autoSerializer,
            UnknownComponentPolicy unknownComponentPolicy = UnknownComponentPolicy.Throw)
        {
            _subsystemType          = subsystemType;
            _translators            = translators;
            AutoSerializer          = autoSerializer;
            _unknownComponentPolicy = unknownComponentPolicy;
        }

        /// <summary>
        /// What this serializer does with a component name the registry cannot resolve.
        /// See <see cref="UnknownComponentPolicy"/> for why this is per-host.
        /// </summary>
        public UnknownComponentPolicy UnknownComponentPolicy => _unknownComponentPolicy;

        /// <summary>
        /// Applies <see cref="UnknownComponentPolicy"/> to an unresolvable component key.
        /// Returns true when the caller should skip the key and carry on.
        /// </summary>
        private bool HandleUnknownComponent(string caller, string componentName)
        {
            if (_unknownComponentPolicy == UnknownComponentPolicy.WarnAndSkip)
            {
                Fdp.Core.Logging.FdpLog<ScenarioSerializer>.Warn(
                    "[ScenarioSerializer] {0}: skipping unknown component type name '{1}'. " +
                    "It is not registered in the current ComponentTypeRegistry — most likely a " +
                    "component retired without a migrator. The entity loads without it.",
                    caller, componentName);
                return true;
            }

            throw new InvalidOperationException(
                $"[ScenarioSerializer] {caller}: unknown component type name '{componentName}'. " +
                "The scenario file references a component that is not registered in the current " +
                "ComponentTypeRegistry. This may indicate a file version skew or a typo.");
        }

        /// <summary>
        /// The subsystem type string this serializer was built for.
        /// Used by application-layer handlers to determine if a scenario file belongs
        /// to this subsystem via <c>Hrot.Common.Scenario.HrotScenarioEnvelope.IsMatchingSubsystem</c>.
        /// </summary>
        public string SubsystemType => _subsystemType;

        /// <summary>
        /// The translators registered with this serializer.
        /// Consumed by <c>StagingEntityExtractor</c> to build the translator-component
        /// exclusion mask at extraction time.
        /// </summary>
        public IReadOnlyList<IEntityScenarioTranslator> Translators => _translators;

        /// <summary>
        /// Parses <paramref name="jsonText"/> and deserializes entities into <paramref name="repo"/>.
        /// Convenience overload that avoids exposing <see cref="JsonObject"/> to callers that
        /// do not otherwise depend on <c>System.Text.Json</c>.
        /// </summary>
        public void Deserialize(
            EntityRepository repo,
            string jsonText,
            bool asEpisode  = false,
            Guid? episodeId = null)
        {
            if (repo     == null) throw new ArgumentNullException(nameof(repo));
            if (jsonText == null) throw new ArgumentNullException(nameof(jsonText));

            var dom = JsonNode.Parse(jsonText)?.AsObject();
            if (dom == null)
                throw new InvalidOperationException(
                    "[ScenarioSerializer] Deserialize(string): failed to parse JSON text.");
            Deserialize(repo, dom, asEpisode, episodeId);
        }

        // ── Serialize ────────────────────────────────────────────────────────────

        /// <summary>
        /// Serializes all entities in <paramref name="repo"/> (excluding those bearing
        /// <see cref="ScenarioIgnoreTag"/>) into an in-memory <see cref="JsonObject"/>.
        /// </summary>
        /// <param name="repo">Repository to serialize.</param>
        /// <param name="header">Header metadata written to <c>dom["Header"]</c>.</param>
        /// <returns>The assembled scenario DOM.</returns>
        public JsonObject Serialize(EntityRepository repo, ScenarioHeader header)
            => Serialize(repo, header, onlyGuids: null);

        /// <summary>
        /// ⭐ CE-4210 MA-9 — as <see cref="Serialize(EntityRepository, ScenarioHeader)"/>, but when <paramref name="onlyGuids"/> is non-empty only the saveable entities whose <c>EntityGuid</c> is in the set are WRITTEN
        /// (Save selection as macro). The ownership gate still applies first (a node writes only what it owns), and the save resolver still knows EVERY saveable entity — so a reference from a selected entity to one outside the
        /// selection is written as that entity's key (the caller then rebinds it, <c>ScenarioSaveCore.RebindOutsideReferences</c>), never a throw. ⛔ The terrain-objects section is not part of a selection.
        /// </summary>
        public JsonObject Serialize(EntityRepository repo, ScenarioHeader header, IReadOnlySet<Guid>? onlyGuids)
        {
            if (repo == null)    throw new ArgumentNullException(nameof(repo));
            if (header == null)  throw new ArgumentNullException(nameof(header));

            // ── Pass 1: enumerate entities, build save-side IGuidResolver ────────
            var guidToEntity = new Dictionary<Guid, Entity>();
            var entityToGuid = new Dictionary<Entity, Guid>();
            var liveEntities = CollectSaveableEntities(repo);

            // ⭐ CE-4153 (S4) — the key is the entity's STABLE EntityGuid, never a fresh Guid per save. ⛔ No tolerant fallback: an entity that
            //   reaches save without one is a DEFECT of whatever created it (a scenario load stamps it from the file key; an authored
            //   entity gets one at creation), so it fails loudly naming the entity instead of minting a key that would not repeat.
            // ⭐ A repo that never REGISTERED EntityGuid does not track stable identity at all (a bare toolkit-level repo in a unit test):
            //   there the keys stay what they always were here, ephemeral per save. ⛔ Every Hrot host registers it (HrotSharedComponentRegistry),
            //   and on a registered repo an entity without one is a defect — never a quiet mint.
            bool tracksGuids = repo.IsComponentTypeRegistered<EntityGuid>();
            foreach (var entity in liveEntities)
            {
                Guid guid;
                if (!tracksGuids)
                    guid = Guid.NewGuid();
                else if (repo.HasComponent<EntityGuid>(entity))
                    guid = repo.GetComponent<EntityGuid>(entity).Value;
                else
                {
                    var msg = $"[ScenarioSerializer] Serialize: entity {entity} has no EntityGuid — it reached a scenario save without a stable identity. " +
                              "A scenario load stamps one from the file key and an authored entity gets one at creation (CreateEntityRequestSystem); " +
                              "this entity was created by a path that does neither. (CE-4153)";
                    Fdp.Core.Logging.FdpLog<ScenarioSerializer>.Error(msg);
                    throw new InvalidOperationException(msg);
                }
                if (guidToEntity.TryGetValue(guid, out var other))
                    throw new InvalidOperationException(
                        $"[ScenarioSerializer] Serialize: entities {other} and {entity} carry the same EntityGuid {guid} — saving would merge them into one key. (CE-4153 I2)");
                entityToGuid[entity] = guid;
                guidToEntity[guid]   = entity;
            }

            IGuidResolver saveResolver = new SaveResolver(entityToGuid);

            // ── Pass 2: serialize each entity ────────────────────────────────────
            var globalSaveable = repo.GetSaveableMask();
            var entitiesNode   = new JsonObject();

            bool selecting = onlyGuids is { Count: > 0 };   // ⭐ CE-4210 MA-9 — null or empty = everything, exactly as before
            foreach (var entity in liveEntities)
            {
                if (selecting && !onlyGuids!.Contains(entityToGuid[entity])) continue;
                var guidStr     = entityToGuid[entity].ToString();
                var entityNode  = new JsonObject();

                // Per-entity saveable mask = global saveable AND entity's own components.
                var entityComponents512 = repo.GetComponentMask(entity.Index);
                entityComponents512.BitwiseAnd(globalSaveable);
                var remainingMask = entityComponents512; // mutable copy

                // Run custom translators first.
                foreach (var translator in _translators)
                {
                    if (translator.IsDiagnosticOnly) continue;   // ⭐ CE-3207 — a dump is never a scenario's content (R-192)
                    if (!translator.CanTranslate(repo, entity)) continue;

                    var entries = translator.Extract(repo, entity, saveResolver);
                    foreach (var kv in entries)
                    {
                        var rawValue = kv.Value;
                        JsonNode? node = rawValue switch
                        {
                            JsonNode jn => jn,
                            string  s  => JsonValue.Create(s),
                            int     i  => JsonValue.Create(i),
                            float   f  => JsonValue.Create(f),
                            double  d  => JsonValue.Create(d),
                            bool    b  => JsonValue.Create(b),
                            null       => throw new InvalidOperationException(
                                $"[ScenarioSerializer] Translator '{translator.GetType().Name}' returned null for key '{kv.Key}'. " +
                                "Translator.Extract must return non-null values."),
                            _          => throw new InvalidOperationException(
                                $"[ScenarioSerializer] Translator '{translator.GetType().Name}' returned unsupported payload type " +
                                $"'{rawValue.GetType().Name}' for key '{kv.Key}'. " +
                                "Supported types: JsonNode, string, int, float, double, bool.")
                        };
                        entityNode.Add(kv.Key, node);
                    }

                    // Clear consumed bits from remaining mask.
                    ClearConsumed(ref remainingMask, translator.GetConsumedComponentsMask());
                }

                // Auto-serializer handles all remaining bits.
                for (int bit = 0; bit < FdpConfig.MAX_COMPONENT_TYPES; bit++)
                {
                    if (!remainingMask.IsSet(bit)) continue;

                    // ⭐ CE-4224 — name the component and the entity: "entity Entity.Null is not in the save map" alone cost a session to place
                    JsonNode? fieldObj;
                    try { fieldObj = AutoSerializer.TryExtract(repo, entity, bit, saveResolver); }
                    catch (InvalidOperationException ex)
                    { throw new InvalidOperationException($"[ScenarioSerializer] while saving component '{AutoSerializer.GetComponentName(bit)}' of {entity}: {ex.Message}", ex); }
                    if (fieldObj == null) continue;

                    var compName = AutoSerializer.GetComponentName(bit);
                    if (compName == null) continue;

                    entityNode.Add(compName, fieldObj);
                }

                // ⭐ CE-2511 (DESIGN_Scenario_Macros §17.2) — the authored ranges go back where the variant wrote them (the SAVE loop only — never the dump)
                if (repo.GetRegisteredComponentTypes().ContainsKey(typeof(VariantForms)) && repo.HasManagedComponent<VariantForms>(entity))
                    ((Fdp.ModuleHost.Abstractions.ISimulationView)repo).GetManagedComponentRO<VariantForms>(entity).RestoreBetweens(entityNode);
                entitiesNode.Add(guidStr, entityNode);
            }

            // ⭐ CE-4154 / SR-71 — the World Environment is saved in the HEADER, not as an entity (it stays an entity at runtime).
            var worldNode = ScenarioWorldSection.TakeFrom(entitiesNode);

            // ── Assemble root DOM ────────────────────────────────────────────────
            var root = new JsonObject { ["Entities"] = entitiesNode };

            // ⚠ The Header node is written only when it has something to say. ⛔⛔ R-4018: never a TKB name —
            //   a scenario does not name a TKB (one TKB per deployment).
            //   ⭐ CE-3288 — and the scenario's description, when it has one (§4d)
            if (header.TerrainName != null || !string.IsNullOrWhiteSpace(header.Description) || worldNode != null || ScenarioHeaderJson.HasAny(header))
            {
                var headerNode = new JsonObject();
                if (header.TerrainName != null) headerNode["TerrainName"] = JsonValue.Create(header.TerrainName);
                if (!string.IsNullOrWhiteSpace(header.Description)) headerNode["Description"] = JsonValue.Create(header.Description);
                if (worldNode != null) headerNode[ScenarioWorldSection.SectionName] = worldNode;   // ⭐ CE-4154
                ScenarioHeaderJson.Write(headerNode, header);   // ⭐ Macros S3a ② — kind · params · anchor · placement · relocatable (only what is set)
                root["Header"] = headerNode;
            }
            // ⭐ Buildings 5e — the terrain objects' state (its doors), keyed by terrain-object key; absent when nothing differs from
            //   what the terrain authored. Door ENTITIES are ScenarioIgnoreTag'd above; this is where their state lives (§3b K5).
            if (!selecting && Fdp.Toolkit.Terrain.TerrainObjectsSection.Write(repo) is { } terrainObjects)
                root[Fdp.Toolkit.Terrain.TerrainObjectsSection.Name] = terrainObjects;
            // ⭐ CE-4624 MS-T2 (KR-15) — what the sides learned of places + each field's struck mines and cleared lanes (records the deciding node owns; never saved as entities)
            if (!selecting && Fdp.Toolkit.Terrain.PlaceKnowledgeSection.Write(repo) is { } knowledge)
                root[Fdp.Toolkit.Terrain.PlaceKnowledgeSection.Name] = knowledge;
            JsonEnvelope.Write(root, new DocumentMeta(header.SubsystemType, CurrentSchemaVersion));
            return root;
        }

        // ── SerializeEntity (single entity, caller-supplied mask) ─────────────────

        /// <summary>
        /// Serializes a single entity's components into a <see cref="JsonObject"/> using
        /// the provided <paramref name="componentMask"/> to select which components to
        /// include.  Custom translators run first; <see cref="FdpAutoSerializer"/> handles
        /// the remaining bits.
        /// </summary>
        /// <remarks>
        /// Use this for clipboard / diagnostic dumps.  Pass
        /// <c>repo.GetSnapshotableMask()</c> to include <c>NoScenario</c> execution-state
        /// components (e.g. <see cref="Fdp.Toolkit.Behavior.Components.BrainBlackboard"/>),
        /// or <c>repo.GetSaveableMask()</c> to limit output to persistable components.
        /// </remarks>
        public JsonObject SerializeEntity(
            EntityRepository repo,
            Entity entity,
            IGuidResolver resolver,
            BitMask512 componentMask)
        {
            var entityNode    = new JsonObject();
            var remainingMask = componentMask; // mutable copy

            // Run custom translators first.
            foreach (var translator in _translators)
            {
                if (!translator.CanTranslate(repo, entity)) continue;

                // STRICT ARCHITECTURE BOUNDARY: Enforce the requested component mask.
                // If this translator consumes none of the requested components, skip it.
                // Exception: translators with an empty consumed mask are "header-native" —
                // they read from entity-header data (not ECS components) and must always run
                // (they self-gate via CanTranslate above).  Only apply the strict mask gate
                // to translators that actually declare component consumption.
                var consumed = translator.GetConsumedComponentsMask();
                if (!consumed.IsEmpty())
                {
                    var intersection = consumed;
                    intersection.BitwiseAnd(componentMask);
                    if (intersection.IsEmpty()) continue;
                }

                var entries = translator.Extract(repo, entity, resolver);
                foreach (var kv in entries)
                {
                    var rawValue = kv.Value;
                    JsonNode? node = rawValue switch
                    {
                        JsonNode jn => jn,
                        string  s  => JsonValue.Create(s),
                        int     i  => JsonValue.Create(i),
                        float   f  => JsonValue.Create(f),
                        double  d  => JsonValue.Create(d),
                        bool    b  => JsonValue.Create(b),
                        null       => throw new InvalidOperationException(
                            $"[ScenarioSerializer] Translator '{translator.GetType().Name}' returned null for key '{kv.Key}'."),
                        _          => throw new InvalidOperationException(
                            $"[ScenarioSerializer] Translator '{translator.GetType().Name}' returned unsupported payload type " +
                            $"'{rawValue.GetType().Name}' for key '{kv.Key}'.")
                    };
                    entityNode.Add(kv.Key, node);
                }

                ClearConsumed(ref remainingMask, translator.GetConsumedComponentsMask());
            }

            // Auto-serializer handles all remaining bits.
            for (int bit = 0; bit < FdpConfig.MAX_COMPONENT_TYPES; bit++)
            {
                if (!remainingMask.IsSet(bit)) continue;

                var fieldObj = AutoSerializer.TryExtract(repo, entity, bit, resolver);
                if (fieldObj == null) continue;

                var compName = AutoSerializer.GetComponentName(bit);
                if (compName == null) continue;

                // ⭐ CE-3225 — a translator's key wins over a component of the same name: with the snapshot mask (the debug dump)
                //   the brain snapshot's "Roe" (an ordered ROE) met the Roe component itself, and the duplicate key threw — the
                //   whole entity, and GET /entities with it, failed. The translator's projection is the richer one (as in
                //   EntityStateExtractionService, which never overwrites it either).
                if (entityNode.ContainsKey(compName)) continue;

                entityNode.Add(compName, fieldObj);
            }

            return entityNode;
        }

        // ── Deserialize ──────────────────────────────────────────────────────────

        /// <summary>
        /// Deserializes entities from <paramref name="dom"/> into <paramref name="repo"/>.
        /// </summary>
        /// <param name="repo">Target repository.</param>
        /// <param name="dom">Scenario DOM previously produced by <see cref="Serialize"/>.</param>
        /// <param name="asEpisode">
        /// When <see langword="true"/>, stamps <see cref="Fdp.Core.EpisodeTag"/> on every created
        /// entity.  <paramref name="episodeId"/> must be a non-null, non-empty <see cref="Guid"/>;
        /// passing <see langword="null"/> or <see cref="Guid.Empty"/> throws
        /// <see cref="InvalidOperationException"/>.
        /// </param>
        /// <param name="episodeId">Episode identifier written to <see cref="Fdp.Core.EpisodeTag.EpisodeId"/>.</param>
        /// <remarks>
        /// Returns immediately (without creating any entities) if
        /// <c>Header.SubsystemType</c> does not match the type this serializer was
        /// configured with.
        /// </remarks>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the DOM is structurally invalid (missing or wrong-typed <c>Entities</c>
        /// node, invalid GUID keys, or unrecognised component type names).  Also thrown when
        /// <paramref name="asEpisode"/> is <see langword="true"/> but <paramref name="episodeId"/> is
        /// <see langword="null"/> or <see cref="Guid.Empty"/>.
        /// </exception>
        public void Deserialize(
            EntityRepository repo,
            JsonObject dom,
            bool asEpisode     = false,
            Guid? episodeId    = null)
        {
            if (repo == null) throw new ArgumentNullException(nameof(repo));
            if (dom  == null) throw new ArgumentNullException(nameof(dom));

            // Validate episode arguments before touching the DOM.
            if (asEpisode && (episodeId == null || episodeId == Guid.Empty))
                throw new InvalidOperationException(
                    "[ScenarioSerializer] Deserialize called with asEpisode=true but episodeId is null or Guid.Empty. " +
                    "A non-empty Guid is required to stamp Fdp.Core.EpisodeTag on loaded entities.");

            // Peek header for subsystem-type filter.
            // Phase 2 format: $meta.docType carries the subsystem type.
            // Legacy format:  Header.SubsystemType (Pascal or camelCase).
            if (JsonEnvelope.HasEnvelope(dom))
            {
                var meta = JsonEnvelope.Read(dom);
                if (!string.Equals(meta.DocType, _subsystemType, StringComparison.Ordinal))
                    return; // Graceful subsystem mismatch — no entities created.
            }
            else
            {
                var headerNode = (dom["Header"] ?? dom["header"]) as JsonObject;
                var savedType  = headerNode?["SubsystemType"]?.GetValue<string>()
                              ?? headerNode?["subsystemType"]?.GetValue<string>();
                if (!string.Equals(savedType, _subsystemType, StringComparison.Ordinal))
                    return; // Graceful subsystem mismatch — no entities created.
            }

            BeginDrops();   // ⭐ CE-3887
            var entitiesNode = (dom["Entities"] ?? dom["entities"]) as JsonObject;
            if (entitiesNode == null)
                throw new InvalidOperationException(
                    "[ScenarioSerializer] Deserialize: scenario DOM is missing or has a non-object 'Entities' node. " +
                    "The file may be corrupt or written by an incompatible version.");
            if (entitiesNode.GetType() != typeof(JsonObject))
                throw new InvalidOperationException(
                    "[ScenarioSerializer] Deserialize: 'Entities' node is not a JsonObject. " +
                    "The file may be corrupt or written by an incompatible version.");

            // ── Pass 1: create entities, build load-side IGuidResolver ───────────
            var guidToEntity = new Dictionary<Guid, Entity>(entitiesNode.Count);

            foreach (var kvp in entitiesNode)
            {
                if (!Guid.TryParse(kvp.Key, out var guid))
                    throw new InvalidOperationException(
                        $"[ScenarioSerializer] Deserialize: entity key '{kvp.Key}' is not a valid Guid. " +
                        "The scenario file is invalid or corrupt.");
                var entity = repo.CreateEntity();
                guidToEntity[guid] = entity;
                // ⭐ CE-4153 (S2) — the file key IS the entity's identity from now on: stamped here, carried through the creation request
                //   (StagingEntityExtractor keeps every staging component), and written back as the key on the next save.
                if (repo.IsComponentTypeRegistered<EntityGuid>()) repo.AddComponent(entity, new EntityGuid(guid));
            }

            IGuidResolver loadResolver = new LoadResolver(guidToEntity);


            // ── Pass 2: inject components ────────────────────────────────────────
            foreach (var kvp in entitiesNode)
            {
                if (!Guid.TryParse(kvp.Key, out var guid))
                    throw new InvalidOperationException(
                        $"[ScenarioSerializer] Deserialize (pass 2): entity key '{kvp.Key}' is not a valid Guid.");
                if (!guidToEntity.TryGetValue(guid, out var entity)) continue;

                var entityNode = kvp.Value as JsonObject;
                if (entityNode == null) continue;

                // Build a set of component names handled by custom translators.
                var translatorHandled = new HashSet<string>(StringComparer.Ordinal);

                // Build a full data map from all entity node entries so N:M translators
                // can use their own custom DOM keys (not just consumed-component-type names).
                var scenarioData = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (var kv in entityNode)
                {
                    if (kv.Value != null) scenarioData[kv.Key] = kv.Value;
                }

                foreach (var translator in _translators)
                {
                    // Each translator self-filters: its Inject method checks for its own keys.
                    translator.Inject(repo, entity, scenarioData, loadResolver);

                    // Mark the consumed *component type* names so the auto-serializer
                    // does not try to re-process them as plain auto-serialize entries.
                    foreach (var name in BuildConsumedNames(translator.GetConsumedComponentsMask()))
                        translatorHandled.Add(name);

                    // Also mark the custom DOM keys the translator produces in Extract
                    // (e.g. "OrdnanceDef") so the fail-fast unknown-key check skips them.
                    foreach (var key in translator.GetOutputDomKeys())
                        translatorHandled.Add(key);
                }

                // Auto-serializer handles the rest.
                foreach (var compKvp in entityNode)
                {
                    if (translatorHandled.Contains(compKvp.Key)) continue;

                    // Find type ID by component name.
                    int typeId = FindTypeIdByName(compKvp.Key);
                    if (typeId < 0 && HandleUnknownComponent("Deserialize", compKvp.Key))
                        continue;
                    if (NotScenarioState(typeId)) { Dropped(compKvp.Key); continue; }   // ⭐ CE-168 — an old file's derived / runtime block is ignored; ⭐ CE-3887 — and NAMED

                    AutoSerializer.TryInject(repo, entity, typeId, compKvp.Value, loadResolver);
                }

                // Stamp Fdp.Core.EpisodeTag if requested.
                if (asEpisode)
                {
                    repo.SetComponent(entity, new Fdp.Core.EpisodeTag { EpisodeId = (Fdp.Core.EpisodeId)episodeId!.Value });
                }
            }
            EndDrops("Deserialize");   // ⭐ CE-3887
        }

        // ── DeserializeWith ──────────────────────────────────────────────────────

        /// <summary>
        /// Deserializes components from <paramref name="dom"/> into <paramref name="repo"/>
        /// using caller-supplied entity mappings and a caller-supplied GUID resolver.
        /// Unlike <see cref="Deserialize(EntityRepository,JsonObject,bool,Guid?)"/>, this overload:
        /// <list type="bullet">
        ///   <item>Skips the subsystem-type header check (the DOM may carry mixed-subsystem data).</item>
        ///   <item>Skips entity creation (pass 1). All entity keys in the DOM must be present in
        ///     <paramref name="preAllocated"/>; a missing key throws.</item>
        ///   <item>Passes <paramref name="loadResolver"/> into every translator and auto-serializer
        ///     call so callers control cross-entity reference resolution.</item>
        /// </list>
        /// </summary>
        /// <param name="repo">Target repository.</param>
        /// <param name="dom">Scenario DOM containing an <c>Entities</c> node.</param>
        /// <param name="loadResolver">Resolver forwarded to translators and auto-serializer for
        ///   Entity-typed fields during injection.</param>
        /// <param name="preAllocated">Maps DOM entity-key strings to pre-created Entity handles.</param>
        /// <exception cref="ArgumentNullException">When any argument is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the DOM is missing the <c>Entities</c> node, an entity key is absent from
        /// <paramref name="preAllocated"/>, or an unknown component type name is encountered.
        /// </exception>
        public void DeserializeWith(
            EntityRepository repo,
            JsonObject dom,
            IGuidResolver loadResolver,
            Dictionary<string, Entity> preAllocated)
        {
            BeginDrops();   // ⭐ CE-3887
            if (repo         == null) throw new ArgumentNullException(nameof(repo));
            if (dom          == null) throw new ArgumentNullException(nameof(dom));
            if (loadResolver == null) throw new ArgumentNullException(nameof(loadResolver));
            if (preAllocated == null) throw new ArgumentNullException(nameof(preAllocated));

            var entitiesNode = (dom["Entities"] ?? dom["entities"]) as JsonObject;
            if (entitiesNode == null)
                throw new InvalidOperationException(
                    "[ScenarioSerializer] DeserializeWith: scenario DOM is missing or has a non-object 'Entities' node.");

            // No pass-1: entities must already exist in preAllocated.
            // ── Pass 2: inject components using the caller-supplied resolver ────
            foreach (var kvp in entitiesNode)
            {
                if (!preAllocated.TryGetValue(kvp.Key, out var entity))
                    continue; // Entity not in preAllocated: caller did not request it, skip.

                var entityNode = kvp.Value as JsonObject;
                if (entityNode == null) continue;

                // Build a set of component names handled by custom translators.
                var translatorHandled = new HashSet<string>(StringComparer.Ordinal);

                // Build a full data map so N:M translators can use their own custom DOM keys.
                var scenarioData = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (var kv in entityNode)
                {
                    if (kv.Value != null) scenarioData[kv.Key] = kv.Value;
                }

                foreach (var translator in _translators)
                {
                    translator.Inject(repo, entity, scenarioData, loadResolver);

                    foreach (var name in BuildConsumedNames(translator.GetConsumedComponentsMask()))
                        translatorHandled.Add(name);

                    foreach (var key in translator.GetOutputDomKeys())
                        translatorHandled.Add(key);
                }

                // Auto-serializer handles the rest, forwarding the caller-supplied resolver.
                foreach (var compKvp in entityNode)
                {
                    if (translatorHandled.Contains(compKvp.Key)) continue;

                    int typeId = FindTypeIdByName(compKvp.Key);
                    if (typeId < 0 && HandleUnknownComponent("DeserializeWith", compKvp.Key))
                        continue;
                    if (NotScenarioState(typeId)) { Dropped(compKvp.Key); continue; }   // ⭐ CE-168 · ⭐ CE-3887 — named

                    AutoSerializer.TryInject(repo, entity, typeId, compKvp.Value, loadResolver);
                }
            }
            EndDrops("DeserializeWith");   // ⭐ CE-3887
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Collects the entities this host must write to a scenario save: those that do NOT carry
        /// <see cref="ScenarioIgnoreTag"/> AND that this host is the network-agnostic PRIMARY OWNER of.
        /// </summary>
        /// <remarks>
        /// ⭐⭐⭐ <b><c>CE-275</c> ② — the unified ownership save gate.</b> A distributed scenario save is
        /// one cluster-orchestrated operation in which every host runs the SAME gate and writes only the
        /// slice it owns; the brain file is the canonical scenario, each node contributing its own entities.
        /// <para>The owner test is <c>ISimulationView.HasAuthority(entity)</c> — the entity-level
        /// <see cref="Replication.Components.NetworkAuthority.PrimaryOwnerId"/> <c>== LocalNodeId</c>, with
        /// <b>absent NetworkAuthority ⇒ owned</b>. That single rule makes:
        /// <list type="bullet">
        ///   <item>the <b>editor / AllInOne</b> single-node cluster save EVERYTHING (no NetworkAuthority, or
        ///     all locally owned) — the R-A load model then re-owns to the loading brain;</item>
        ///   <item>a <b>peer</b> skip an entity it merely replicates but does not own (e.g. an IG-authored
        ///     persistable sketch), closing the gap that <c>ScenarioIgnoreTag</c>-only filtering left open;</item>
        ///   <item><b>child parts</b> follow their parent's ownership — <c>HasAuthority</c> resolves a
        ///     <c>PartMetadata</c> child to its root entity before reading authority.</item>
        /// </list></para>
        /// ⚠ This is the SCENARIO save only. Checkpoint save/load is a different path: every host writes and
        /// reloads EVERYTHING regardless of ownership, and does not pass through this gate.
        /// 📄 <c>docs/DESIGN_Distributed_Scenario_Persistence.md</c> §6.
        /// </remarks>
        private static List<Entity> CollectSaveableEntities(EntityRepository repo)
        {
            int ignoreTagId = ComponentTypeRegistry.GetId(typeof(ScenarioIgnoreTag));
            var result = new List<Entity>(repo.EntityCount);

            for (int i = 0; i <= repo.MaxEntityIndex; i++)
            {
                var entity = new Entity(i, repo.GetMetadata(i).Generation);
                if (!repo.IsAlive(entity)) continue;

                // Skip entities tagged ScenarioIgnoreTag (transient / throwaway).
                if (ignoreTagId >= 0 && repo.GetComponentMask(i).IsSet(ignoreTagId))
                    continue;

                // The ownership gate: save only what this host is the primary owner of.
                // Absent NetworkAuthority ⇒ owned, so editor / AllInOne saves everything.
                if (!repo.HasAuthority(entity))
                    continue;

                result.Add(entity);
            }

            return result;
        }

        private static void ClearConsumed(ref BitMask512 remaining, BitMask512 consumed)
        {
            for (int bit = 0; bit < FdpConfig.MAX_COMPONENT_TYPES; bit++)
            {
                if (consumed.IsSet(bit))
                    remaining.ClearBit(bit);
            }
        }

        /// <summary>⭐⭐ <c>CE-168</c> (user 2026-12-21; R-136; DESIGN_Entity_State_Sourcing §3) — a component marked <c>NoScenario</c> (type-derived
        /// or runtime state) found in a FILE saved before it was marked is IGNORED on load: the type (its translators) or the run derives it. ⛔ Applying
        /// it let a fossil override the type — 📐 CE-2596's men frozen upright, CE-167's MaxSpeedRev 8 vs 12, hill-attack's 100 m vision.</summary>
        private static bool NotScenarioState(int typeId) => typeId >= 0 && !ComponentTypeRegistry.IsSaveable(typeId);

        // ── ⭐ CE-3887 (CE-15005; coordinator's K-4) — the load NAMES what CE-168 drops ─────────────────────────────────────────────────
        private readonly Dictionary<string, int> _dropped = new(StringComparer.Ordinal);
        private Dictionary<string, int> _lastDropped = new(StringComparer.Ordinal);

        /// <summary>
        /// ⭐ <c>CE-3887</c> (CE-15005) — what the LAST load ignored under CE-168: component name → how many entities carried it in the file. 📐 Two kinds cost red
        /// scenarios silently: <c>NavigationIntent</c> (seven lost their order) and <c>PerceptionReceptor</c> (two lost their authored sight, CE-3884). Empty when
        /// nothing was dropped. ⭐ The verify run reports it as warnings (<c>VerifyResult.LoadWarnings</c>); the load logs one warning per type.
        /// </summary>
        public IReadOnlyDictionary<string, int> LastDropped => _lastDropped;

        private void Dropped(string component) => _dropped[component] = _dropped.TryGetValue(component, out int n) ? n + 1 : 1;

        private void BeginDrops() => _dropped.Clear();

        /// <summary>One warning per dropped type, then <see cref="LastDropped"/> is this load's.</summary>
        private void EndDrops(string how)
        {
            _lastDropped = new Dictionary<string, int>(_dropped, StringComparer.Ordinal);
            foreach (var (name, n) in _lastDropped)
                Fdp.Core.Logging.FdpLog<ScenarioSerializer>.Warn(DropText(name, n) + " [{0}]", how);
        }

        /// <summary>The one sentence a dropped type is named by (the log and the verify report say the same).</summary>
        public static string DropText(string component, int entities) => FormattableString.Invariant(
            $"the scenario file authors {component} on {entities} entit{(entities == 1 ? "y" : "ies")} — ignored on load (CE-168: a scenario does not keep it); the value comes from the entity's TKB type or its order instead (or, for run-time state, from the running node), so a value written there on purpose is lost — author it as a type or an order (DESIGN_Entity_State_Sourcing §3.0)");

        private static int FindTypeIdByName(string componentName)
        {
            foreach (int id in ComponentTypeRegistry.GetAllTypeIds())
            {
                var t = ComponentTypeRegistry.GetType(id);
                if (t?.Name == componentName) return id;
            }
            return -1;
        }

        private static List<string> BuildConsumedNames(BitMask512 consumedMask)
        {
            var names = new List<string>();
            for (int bit = 0; bit < FdpConfig.MAX_COMPONENT_TYPES; bit++)
            {
                if (!consumedMask.IsSet(bit)) continue;
                var t = ComponentTypeRegistry.GetType(bit);
                if (t != null) names.Add(t.Name);
            }
            return names;
        }

        // ── GuidResolver implementations ─────────────────────────────────────────

        /// <summary>
        /// ⭐ CE-4326 (Presets §9a.2) — a resolver over a LIVE world, both ways: an entity ↔ its <see cref="EntityGuid"/> (the file key, CE-4153). For a
        /// round trip of ONE entity in place (serialize → bind → inject the changed keys back), where a save map and a load map are the same world.
        /// </summary>
        public static IGuidResolver ResolverFor(EntityRepository repo)
        {
            if (repo == null) throw new ArgumentNullException(nameof(repo));
            var toGuid = new Dictionary<Entity, Guid>();
            var toEntity = new Dictionary<Guid, Entity>();
            if (repo.IsComponentTypeRegistered<EntityGuid>())
                foreach (var e in repo.Query().With<EntityGuid>().Build())
                {
                    var g = repo.GetComponentRO<EntityGuid>(e).Value;
                    toGuid[e] = g;
                    toEntity[g] = e;
                }
            return new WorldResolver(new SaveResolver(toGuid), new LoadResolver(toEntity));
        }

        private sealed class WorldResolver : IGuidResolver
        {
            private readonly SaveResolver _save;
            private readonly LoadResolver _load;
            public WorldResolver(SaveResolver save, LoadResolver load) { _save = save; _load = load; }
            public string Resolve(Entity entity) => _save.Resolve(entity);
            public Entity Resolve(string guidStr) => _load.Resolve(guidStr);
            public bool TryResolve(Entity entity, out string guid) => _save.TryResolve(entity, out guid);
        }


        private sealed class SaveResolver : IGuidResolver
        {
            private readonly Dictionary<Entity, Guid> _entityToGuid;

            public SaveResolver(Dictionary<Entity, Guid> entityToGuid)
                => _entityToGuid = entityToGuid;

            public string Resolve(Entity entity)
            {
                if (entity.IsNull) return Guid.Empty.ToString();   // ⭐ CE-4224 — "no entity" is a valid reference (an AmmoLoadout's unused rows): saved as the empty GUID, read back as Entity.Null — it used to throw and kill the editor on every save of showcase-bridgehead
                if (_entityToGuid.TryGetValue(entity, out var guid))
                    return guid.ToString();
                throw new InvalidOperationException(
                    $"[ScenarioSerializer] SaveResolver: entity {entity} is not in the save map. " +
                    "This is a programmer error — ensure all cross-referenced entities are included " +
                    "in the saveable entity set (not tagged with ScenarioIgnoreTag or DataPolicy.NoScenario).");
            }

            public Entity Resolve(string guidStr)
                => throw new InvalidOperationException(
                    "SaveResolver.Resolve(string) must not be called during save.");

            /// <summary>⭐ CE-4250 — declines an entity the save map does not hold (the null entity still resolves to the empty GUID, CE-4224).</summary>
            public bool TryResolve(Entity entity, out string guid)
            {
                if (entity.IsNull) { guid = Guid.Empty.ToString(); return true; }
                if (_entityToGuid.TryGetValue(entity, out var g)) { guid = g.ToString(); return true; }
                guid = "";
                return false;
            }
        }

        private sealed class LoadResolver : IGuidResolver
        {
            private readonly Dictionary<Guid, Entity> _guidToEntity;

            public LoadResolver(Dictionary<Guid, Entity> guidToEntity)
                => _guidToEntity = guidToEntity;

            public string Resolve(Entity entity)
                => throw new InvalidOperationException(
                    "LoadResolver.Resolve(Entity) must not be called during load.");

            public Entity Resolve(string guidStr)
            {
                if (!Guid.TryParse(guidStr, out var guid))
                    throw new InvalidOperationException(
                        $"[ScenarioSerializer] LoadResolver: reference GUID string '{guidStr}' is not a valid Guid. " +
                        "The scenario file is corrupt.");
                if (guid == Guid.Empty) return Entity.Null;   // ⭐ CE-4224 — the other half of the null reference
                if (!_guidToEntity.TryGetValue(guid, out var entity))
                    throw new InvalidOperationException(
                        $"[ScenarioSerializer] LoadResolver: GUID {guid} does not resolve to any loaded entity. " +
                        "This may indicate a forward reference or a corrupt scenario file.");
                return entity;
            }
        }
    }
}

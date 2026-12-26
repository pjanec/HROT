using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Xunit;

namespace Fdp.Toolkit.Scenario.Tests
{
    /// <summary>
    /// Unit tests for <see cref="ScenarioSerializer"/> (CGF1-S0306 success conditions).
    /// </summary>
    public sealed class ScenarioSerializerTests : IDisposable
    {
        // �� Setup / Teardown �����������������������������������������������������

        private readonly EntityRepository _repo;

        public ScenarioSerializerTests()
        {
            // Clear global static registry so each test starts from a predictable state.
            // WARNING: ComponentTypeRegistry is a shared static � tests run sequentially
            // within this class via xUnit's default serial ordering per class.
            ComponentTypeRegistry.Clear();

            _repo = new EntityRepository();
            RegisterCommonComponents(_repo);
        }

        public void Dispose() => _repo.Dispose();

        /// <summary>Registers the component types used across all tests in this class.</summary>
        private static void RegisterCommonComponents(EntityRepository repo)
        {
            repo.RegisterComponent<DummyPosition>();
            repo.RegisterComponent<TestBallisticProjectile>();
            repo.RegisterComponent<TestPhysicsCollider>();
            repo.RegisterComponent<GuidedTarget>();
            repo.RegisterComponent<CachedSpeedComponent>();
            repo.RegisterComponent<NoSaveVelocity>(); // [DataPolicy(DataPolicy.NoScenario)]
            repo.RegisterComponent<ScenarioIgnoreTag>();
            repo.RegisterComponent<Fdp.Core.EpisodeTag>();   // canonical episode-membership tag (Guid)
        }

        // �� Helper ���������������������������������������������������������������

        private static ScenarioSerializer BuildSerializer(
            string subsystemType = "TestSubsystem",
            params IEntityScenarioTranslator[] translators)
        {
            var builder = new ScenarioSerializerBuilder(subsystemType);
            foreach (var t in translators) builder.RegisterTranslator(t);
            return builder.Build();
        }

        // ── CE-275 ② — the ownership save gate ────────────────────────────────

        /// <summary>
        /// ⭐⭐⭐ <b>CE-275 ② / OQ8 — a host writes ONLY the entities it is the network-agnostic primary
        /// owner of.</b> <c>CollectSaveableEntities</c> now gates on <c>HasAuthority</c>
        /// (<c>NetworkAuthority.PrimaryOwnerId == LocalNodeId</c>, absent ⇒ owned) as well as
        /// <c>ScenarioIgnoreTag</c>. This proves all three arms in one save:
        /// a locally-owned entity is saved; a REMOTELY-owned one (e.g. a replicated IG-authored persistable
        /// sketch) is EXCLUDED — the gap that <c>ScenarioIgnoreTag</c>-only filtering left open; and an entity
        /// with NO <c>NetworkAuthority</c> is saved (the editor / AllInOne single-node cluster writes
        /// everything). 📄 <c>docs/DESIGN_Distributed_Scenario_Persistence.md</c> §6.
        /// </summary>
        [Fact]
        public void Serialize_AppliesTheOwnershipGate_SavingOnlyOwnedEntities()
        {
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();

            // Locally owned (PrimaryOwnerId == LocalNodeId) → saved.
            var owned = _repo.CreateEntity();
            _repo.SetComponent(owned, new DummyPosition { X = 1f, Y = 0f, Z = 0f });
            _repo.AddComponent(owned, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));

            // Owned by a FOREIGN node → excluded (we replicate it but do not own it).
            var foreign = _repo.CreateEntity();
            _repo.SetComponent(foreign, new DummyPosition { X = 2f, Y = 0f, Z = 0f });
            _repo.AddComponent(foreign, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));

            // No NetworkAuthority at all (editor / AllInOne) → owned by construction → saved.
            var editorLike = _repo.CreateEntity();
            _repo.SetComponent(editorLike, new DummyPosition { X = 3f, Y = 0f, Z = 0f });

            var dom      = BuildSerializer().Serialize(_repo, new ScenarioHeader("TestSubsystem"));
            var entities = dom["Entities"]!.AsObject();

            // owned + editorLike are written; the foreign one is dropped.
            Assert.Equal(2, entities.Count);

            var savedX = entities
                .Select(kv => kv.Value!["DummyPosition"]!["X"]!.GetValue<float>())
                .OrderBy(x => x)
                .ToArray();
            Assert.Equal(new[] { 1f, 3f }, savedX);   // non-vacuous: the X=2 foreign entity is the one dropped
        }

        // ── ⭐ Buildings 5e — the TerrainObjects section (📄 docs/DESIGN_Building_Interiors.md §3b K5, §3j "5e") ──

        private const string TwoDoorHouse = """
            { "type": "FeatureCollection", "features": [ { "type": "Feature",
                "properties": { "kind": "building", "label": "H", "doors": { "front": "locked" },
                  "building": { "footprint": [[0,0],[10,0],[10,8],[0,8]],
                    "storeys": [ { "height": 3, "walls": [
                      { "from": [0,0], "to": [10,0], "thickness": 0.3, "openings": [ { "kind": "door", "at": 4.5, "width": 1, "doorId": "front" } ] },
                      { "from": [5,0], "to": [5,8], "thickness": 0.15, "openings": [ { "kind": "door", "at": 6, "width": 0.9, "doorId": "hall" } ] } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [20, 20] } } ] }
            """;

        /// <summary>
        /// ⭐ 5e — a save writes the state of the doors this host OWNS that differ from what the terrain authored, keyed by terrain-object
        /// key, in a <c>TerrainObjects</c> section; the door ENTITIES themselves stay out of <c>Entities</c> (<c>ScenarioIgnoreTag</c>, K5).
        /// A door owned by another node is that node's to save (one door, one slice); a door as authored says nothing; nothing to say ⇒
        /// no section at all.
        /// </summary>
        [Fact]
        public void Stage5e_TheSaveWritesTheOwnedDoorsThatDifferFromTheTerrain_KeyedByTerrainObjectKey()
        {
            _repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
            _repo.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(TwoDoorHouse, "range"));
            Entity Door(string key, Fdp.Toolkit.Terrain.TerrainDoorState state, int owner)
            {
                var e = _repo.CreateEntity();
                _repo.AddComponent(e, new Fdp.Toolkit.Terrain.DoorState { State = state });
                _repo.SetManagedComponent(e, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = key });
                _repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: owner, localNodeId: 1));
                _repo.AddComponent(e, new ScenarioIgnoreTag());
                return e;
            }
            var front = Door("range/H/front", Fdp.Toolkit.Terrain.TerrainDoorState.Open, owner: 1);     // authored locked — differs
            var hall  = Door("range/H/hall",  Fdp.Toolkit.Terrain.TerrainDoorState.Locked, owner: 2);   // differs, but node 2's
            JsonObject? Section() => (JsonObject?)BuildSerializer().Serialize(_repo, new ScenarioHeader("TestSubsystem"))[Fdp.Toolkit.Terrain.TerrainObjectsSection.Name];

            var dom = BuildSerializer().Serialize(_repo, new ScenarioHeader("TestSubsystem"));
            Assert.Empty(dom["Entities"]!.AsObject());                                   // K5 — the entities are never saved
            var section = Assert.IsType<JsonObject>(dom["TerrainObjects"]);
            Assert.Equal(new[] { "range/H/front" }, section.Select(kv => kv.Key));
            Assert.Equal("Open", (string)section["range/H/front"]!["door"]!);

            _repo.SetComponent(hall, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            _repo.SetComponent(hall, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
            Assert.Equal(new[] { "range/H/front" }, Section()!.Select(kv => kv.Key));   // owned now, but as authored

            _repo.SetComponent(front, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Locked });
            Assert.Null(Section());                                                       // every door as authored ⇒ no section

            // the reader is the writer's inverse, and a bad state fails loudly
            var read = Fdp.Toolkit.Terrain.TerrainObjectsSection.ReadDoors(dom);
            Assert.Equal(Fdp.Toolkit.Terrain.TerrainDoorState.Open, Assert.Single(read).Value);
            var bad = new JsonObject { ["TerrainObjects"] = new JsonObject { ["range/H/front"] = new JsonObject { ["door"] = "Ajar" } } };
            Assert.Contains("Ajar", Assert.Throws<InvalidOperationException>(() => Fdp.Toolkit.Terrain.TerrainObjectsSection.ReadDoors(bad)).Message);
        }

        // �� RoundTrip_1to1_PreservesAllFields ������������������������������������

        /// <summary>
        /// No custom translators; <c>FdpAutoSerializer</c> round-trips 3 entities each
        /// with a <c>DummyPosition</c> component.
        /// </summary>
        [Fact]
        public void RoundTrip_1to1_PreservesAllFields()
        {
            var e1 = _repo.CreateEntity(); _repo.SetComponent(e1, new DummyPosition { X = 1f, Y = 2f, Z = 3f });
            var e2 = _repo.CreateEntity(); _repo.SetComponent(e2, new DummyPosition { X = 4f, Y = 5f, Z = 6f });
            var e3 = _repo.CreateEntity(); _repo.SetComponent(e3, new DummyPosition { X = 7f, Y = 8f, Z = 9f });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            serializer.Deserialize(freshRepo, dom);

            Assert.Equal(3, freshRepo.EntityCount);

            // Collect all DummyPosition values from the fresh repo.
            var positions = new System.Collections.Generic.List<DummyPosition>();
            for (int i = 0; i <= freshRepo.MaxEntityIndex; i++)
            {
                var e = new Entity(i, freshRepo.GetMetadata(i).Generation);
                if (!freshRepo.IsAlive(e)) continue;
                if (freshRepo.HasComponent<DummyPosition>(e))
                    positions.Add(freshRepo.GetComponent<DummyPosition>(e));
            }
            positions.Sort((a, b) => a.X.CompareTo(b.X));

            Assert.Equal(3, positions.Count);
            Assert.Equal(1f, positions[0].X); Assert.Equal(2f, positions[0].Y); Assert.Equal(3f, positions[0].Z);
            Assert.Equal(4f, positions[1].X); Assert.Equal(5f, positions[1].Y); Assert.Equal(6f, positions[1].Z);
            Assert.Equal(7f, positions[2].X); Assert.Equal(8f, positions[2].Y); Assert.Equal(9f, positions[2].Z);

            freshRepo.Dispose();
        }

        // �� NtoM_CustomTranslator_CompressesComponents ����������������������������

        /// <summary>
        /// <c>MissileOrdnanceTranslator</c> compresses <c>TestBallisticProjectile</c> +
        /// <c>TestPhysicsCollider</c> into a single <c>"OrdnanceDef"</c> DOM key.
        /// Round-trip restores both components.
        /// </summary>
        [Fact]
        public void NtoM_CustomTranslator_CompressesComponents()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new TestBallisticProjectile { Damage = 50f, Speed = 800f });
            _repo.SetComponent(entity, new TestPhysicsCollider     { Radius = 0.3f });

            var serializer = BuildSerializer("TestSubsystem", new MissileOrdnanceTranslator());
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            // Assert DOM shape.
            var entitiesNode  = (JsonObject)dom["Entities"]!;
            var entityNode    = (JsonObject)entitiesNode.First().Value!;

            Assert.True(entityNode.ContainsKey("OrdnanceDef"),              "DOM must contain OrdnanceDef key");
            Assert.False(entityNode.ContainsKey("TestBallisticProjectile"), "BP must NOT appear separately");
            Assert.False(entityNode.ContainsKey("TestPhysicsCollider"),     "Collider must NOT appear separately");

            // Round-trip: deserialize into a fresh repo and verify both components were restored.
            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            serializer.Deserialize(freshRepo, dom);

            Assert.Equal(1, freshRepo.EntityCount);
            Entity loaded = GetSingleEntity(freshRepo);
            Assert.True(freshRepo.HasComponent<TestBallisticProjectile>(loaded));
            Assert.True(freshRepo.HasComponent<TestPhysicsCollider>(loaded));

            var bp = freshRepo.GetComponent<TestBallisticProjectile>(loaded);
            var pc = freshRepo.GetComponent<TestPhysicsCollider>(loaded);
            Assert.Equal(50f,  bp.Damage);
            Assert.Equal(800f, bp.Speed);
            Assert.Equal(0.3f, pc.Radius, precision: 5);

            freshRepo.Dispose();
        }

        // �� ConsumptionMask_PreventsDuplication �����������������������������������

        /// <summary>
        /// After the translator's <c>Extract</c> runs, the consumed bits are cleared from
        /// <c>remainingMask</c> so <c>FdpAutoSerializer</c> does not emit those components.
        /// </summary>
        [Fact]
        public void ConsumptionMask_PreventsDuplication()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new TestBallisticProjectile { Damage = 10f, Speed = 200f });
            _repo.SetComponent(entity, new TestPhysicsCollider     { Radius = 1f });

            var serializer = BuildSerializer("TestSubsystem", new MissileOrdnanceTranslator());
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var entitiesNode = (JsonObject)dom["Entities"]!;
            var entityNode   = (JsonObject)entitiesNode.First().Value!;

            // Neither component should appear as a top-level auto-serialized key.
            Assert.False(entityNode.ContainsKey("TestBallisticProjectile"),
                "Auto-serializer must not emit TestBallisticProjectile after translator consumed it.");
            Assert.False(entityNode.ContainsKey("TestPhysicsCollider"),
                "Auto-serializer must not emit TestPhysicsCollider after translator consumed it.");
        }

        // �� EntityCrossReference_ResolvedViaIGuidResolver ������������������������

        /// <summary>
        /// <c>GuidedTarget.TargetId: Entity</c> is serialized as a GUID string and
        /// resolved back to a live entity handle on deserialization.
        /// </summary>
        [Fact]
        public void EntityCrossReference_ResolvedViaIGuidResolver()
        {
            var targetEntity  = _repo.CreateEntity();
            _repo.SetComponent(targetEntity, new DummyPosition { X = 99f, Y = 0f, Z = 0f });

            var trackerEntity = _repo.CreateEntity();
            _repo.SetComponent(trackerEntity, new GuidedTarget { TargetId = targetEntity });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            // Verify the DOM contains a GUID string (not an integer) for TargetId.
            var entitiesNode = (JsonObject)dom["Entities"]!;
            bool foundGuidField = false;
            foreach (var ekv in entitiesNode)
            {
                var eNode = (JsonObject?)ekv.Value;
                if (eNode == null || !eNode.ContainsKey("GuidedTarget")) continue;
                var guidedNode = (JsonObject)eNode["GuidedTarget"]!;
                var rawTargetId = guidedNode["TargetId"]?.GetValue<string>();
                Assert.True(Guid.TryParse(rawTargetId, out _),
                    "TargetId in DOM must be a valid GUID string.");
                foundGuidField = true;
            }
            Assert.True(foundGuidField, "GuidedTarget component must appear in the DOM.");

            // Round-trip into fresh repo.
            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            serializer.Deserialize(freshRepo, dom);

            Assert.Equal(2, freshRepo.EntityCount);

            // Find the tracker entity and verify its TargetId resolves to a valid entity.
            Entity resolvedTracker = default;
            for (int i = 0; i <= freshRepo.MaxEntityIndex; i++)
            {
                var e = new Entity(i, freshRepo.GetMetadata(i).Generation);
                if (!freshRepo.IsAlive(e)) continue;
                if (freshRepo.HasComponent<GuidedTarget>(e)) { resolvedTracker = e; break; }
            }
            Assert.True(freshRepo.IsAlive(resolvedTracker), "Tracker entity must exist.");

            var gt = freshRepo.GetComponent<GuidedTarget>(resolvedTracker);
            Assert.True(freshRepo.IsAlive(gt.TargetId), "Resolved TargetId must be a live entity.");

            // The target entity should still have the DummyPosition.
            Assert.True(freshRepo.HasComponent<DummyPosition>(gt.TargetId));
            Assert.Equal(99f, freshRepo.GetComponent<DummyPosition>(gt.TargetId).X);

            freshRepo.Dispose();
        }

        // ── CE-4224 — a null entity reference is a valid reference ────────────────

        /// <summary>
        /// ⭐ CE-4224 — <c>Entity.Null</c> in an entity field (an <c>AmmoLoadout</c>'s unused rows) is saved as the EMPTY GUID and read back as
        /// <c>Entity.Null</c>; it used to throw "entity Entity.Null is not in the save map" and kill every save of showcase-bridgehead.
        /// </summary>
        [Fact]
        public void CE4224_ANullEntityField_IsSavedAsTheEmptyGuid_AndLoadedBackAsNull()
        {
            var tracker = _repo.CreateEntity();
            _repo.AddComponent(tracker, new GuidedTarget { TargetId = Entity.Null });

            var serializer = BuildSerializer();
            var dom = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            string? raw = null;
            foreach (var ekv in (JsonObject)dom["Entities"]!)
                if (ekv.Value is JsonObject eNode && eNode.ContainsKey("GuidedTarget"))
                    raw = ((JsonObject)eNode["GuidedTarget"]!)["TargetId"]?.GetValue<string>();
            Assert.Equal(Guid.Empty.ToString(), raw);

            var fresh = new EntityRepository();
            RegisterCommonComponents(fresh);
            serializer.Deserialize(fresh, dom);
            Entity loaded = default; bool found = false;
            for (int i = 0; i <= fresh.MaxEntityIndex; i++)
            {
                var e = new Entity(i, fresh.GetMetadata(i).Generation);
                if (fresh.IsAlive(e) && fresh.HasComponent<GuidedTarget>(e)) { loaded = e; found = true; break; }
            }
            Assert.True(found, "the tracker must load");
            Assert.True(fresh.GetComponent<GuidedTarget>(loaded).TargetId.IsNull, "the empty GUID loads back as Entity.Null");
            fresh.Dispose();
        }

        /// <summary>⭐ CE-4224 — only the NULL entity is exempt: any other entity that is not in the save map still throws, naming the component and the entity.</summary>
        [Fact]
        public void CE4224_AnyOtherUnresolvableEntity_StillThrows_NamingTheComponentAndTheEntity()
        {
            var tracker = _repo.CreateEntity();
            var stranger = new Entity(900, 1);   // never created in this world ⇒ not in the save map
            _repo.AddComponent(tracker, new GuidedTarget { TargetId = stranger });

            var ex = Assert.Throws<InvalidOperationException>(() => BuildSerializer().Serialize(_repo, new ScenarioHeader("TestSubsystem")));
            Assert.Contains("GuidedTarget", ex.Message);
            Assert.Contains(stranger.ToString(), ex.Message);
        }

        /// <summary>
        /// ⭐ <c>CE-3887</c> (CE-15005; coordinator's K-4) — a block the scenario does not keep (CE-168, here <c>NoSaveVelocity</c>, <c>NoScenario</c>) that an OLD file carries
        /// is ignored on load — and now NAMED: <see cref="ScenarioSerializer.LastDropped"/> holds the component and how many entities carried it, the sentence says where the
        /// value comes from instead, a kept component is untouched, and the next clean load reports nothing. 📐 Two kinds cost red scenarios silently
        /// (<c>NavigationIntent</c>, <c>PerceptionReceptor</c>). 🔴 Red-proof: <c>Dropped(...)</c> removed from the skip ⇒ the count is empty.
        /// </summary>
        [Fact]
        public void CE3887_ABlockTheScenarioDoesNotKeep_IsIgnoredAndNamed_WithItsEntityCount()
        {
            var e1 = _repo.CreateEntity(); _repo.SetComponent(e1, new DummyPosition { X = 1f });
            var e2 = _repo.CreateEntity(); _repo.SetComponent(e2, new DummyPosition { X = 2f });
            var e3 = _repo.CreateEntity(); _repo.SetComponent(e3, new DummyPosition { X = 3f });
            var serializer = BuildSerializer();
            var clean = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));
            var old = JsonNode.Parse(clean.ToJsonString())!.AsObject();   // an old save: two entities still carry the runtime block
            var entities = ((old["Entities"] ?? old["entities"]) as JsonObject)!;
            int added = 0;
            foreach (var (_, node) in entities)
                if (added < 2 && node is JsonObject o) { o[nameof(NoSaveVelocity)] = new JsonObject { ["Speed"] = 9f }; added++; }
            Assert.Equal(2, added);

            var fresh = new EntityRepository();
            RegisterCommonComponents(fresh);
            serializer.Deserialize(fresh, old);
            Assert.Equal(3, fresh.EntityCount);
            var dropped = Assert.Single(serializer.LastDropped);
            Assert.Equal(nameof(NoSaveVelocity), dropped.Key);
            Assert.Equal(2, dropped.Value);
            for (int i = 0; i <= fresh.MaxEntityIndex; i++)
                if (fresh.IsAlive(fresh.GetEntityByIndex(i))) Assert.False(fresh.HasComponent<NoSaveVelocity>(fresh.GetEntityByIndex(i)), "the block is still ignored (CE-168)");
            string text = ScenarioSerializer.DropText(dropped.Key, dropped.Value);
            Assert.Contains("NoSaveVelocity on 2 entities", text);
            Assert.Contains("TKB type or its order", text);

            var again = new EntityRepository();
            RegisterCommonComponents(again);
            serializer.Deserialize(again, clean);
            Assert.Empty(serializer.LastDropped);   // a clean file names nothing
            again.Dispose(); fresh.Dispose();
        }

        // �� DataPolicyNoSave_ComponentExcluded �����������������������������������

        /// <summary>
        /// <c>NoSaveVelocity</c> is marked <c>[DataPolicy(DataPolicy.NoScenario)]</c> and
        /// must be absent from the serialized DOM.
        /// </summary>
        [Fact]
        public void DataPolicyNoSave_ComponentExcluded()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition    { X = 1f   });
            _repo.SetComponent(entity, new NoSaveVelocity   { Speed = 5f });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var entitiesNode = (JsonObject)dom["Entities"]!;
            var entityNode   = (JsonObject)entitiesNode.First().Value!;

            Assert.False(entityNode.ContainsKey("NoSaveVelocity"),
                "NoScenario component must be absent from the DOM.");
            Assert.True(entityNode.ContainsKey("DummyPosition"),
                "Saveable component must still appear in the DOM.");
        }

        // �� ScenarioIgnore_FieldExcluded ������������������������������������������

        /// <summary>
        /// <c>CachedSpeedComponent.MaxSpeed</c> (saved) appears in the DOM;
        /// <c>CachedSpeedComponent.CachedWheelAngle</c> (<c>[ScenarioIgnore]</c>) does not.
        /// </summary>
        [Fact]
        public void ScenarioIgnore_FieldExcluded()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new CachedSpeedComponent
            {
                MaxSpeed        = 60f,
                CachedWheelAngle = 1.5f,
            });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var entitiesNode     = (JsonObject)dom["Entities"]!;
            var entityNode       = (JsonObject)entitiesNode.First().Value!;
            var speedNode        = (JsonObject)entityNode["CachedSpeedComponent"]!;

            Assert.True(speedNode.ContainsKey("MaxSpeed"),
                "MaxSpeed must be present in the DOM.");
            Assert.False(speedNode.ContainsKey("CachedWheelAngle"),
                "CachedWheelAngle must be absent (annotated [ScenarioIgnore]).");
        }

        // �� ScenarioIgnoreTag_EntitySkipped ��������������������������������������

        /// <summary>
        /// An entity bearing <see cref="ScenarioIgnoreTag"/> must not appear in
        /// <c>dom["Entities"]</c>.
        /// </summary>
        [Fact]
        public void ScenarioIgnoreTag_EntitySkipped()
        {
            var invisibleEntity = _repo.CreateEntity();
            _repo.SetComponent(invisibleEntity, new DummyPosition { X = 5f });
            _repo.SetComponent(invisibleEntity, new ScenarioIgnoreTag());

            var visibleEntity = _repo.CreateEntity();
            _repo.SetComponent(visibleEntity, new DummyPosition { X = 10f });

            var serializer   = BuildSerializer();
            var dom          = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));
            var entitiesNode = (JsonObject)dom["Entities"]!;

            Assert.Single(entitiesNode);
        }

        // �� EpisodeLoad_StampsEpisodeTag ����������������������������������������������

        /// <summary>
        /// Deserializing with <c>asEpisode: true</c> stamps <see cref="Fdp.Core.EpisodeTag"/> on every
        /// created entity with the supplied <see cref="Guid"/> episode identifier.
        /// </summary>
        [Fact]
        public void EpisodeLoad_StampsEpisodeTag()
        {
            var e1 = _repo.CreateEntity(); _repo.SetComponent(e1, new DummyPosition { X = 1f });
            var e2 = _repo.CreateEntity(); _repo.SetComponent(e2, new DummyPosition { X = 2f });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            var episodeGuid = Guid.NewGuid();
            serializer.Deserialize(freshRepo, dom, asEpisode: true, episodeId: episodeGuid);

            Assert.Equal(2, freshRepo.EntityCount);
            for (int i = 0; i <= freshRepo.MaxEntityIndex; i++)
            {
                var e = new Entity(i, freshRepo.GetMetadata(i).Generation);
                if (!freshRepo.IsAlive(e)) continue;

                Assert.True(freshRepo.HasComponent<Fdp.Core.EpisodeTag>(e),
                    $"Entity {e} must have Fdp.Core.EpisodeTag after episode load.");
                ref readonly var tag = ref freshRepo.GetComponentRO<Fdp.Core.EpisodeTag>(e);
                Assert.Equal(episodeGuid, tag.EpisodeId);
            }

            freshRepo.Dispose();
        }

        // �� SubsystemType_MismatchSkipsDeserialize �������������������������������

        /// <summary>
        /// A DOM with a mismatched <c>SubsystemType</c> must not cause any entity
        /// creation.
        /// </summary>
        [Fact]
        public void SubsystemType_MismatchSkipsDeserialize()
        {
            var sourceRepo = new EntityRepository();
            RegisterCommonComponents(sourceRepo);
            var e = sourceRepo.CreateEntity();
            sourceRepo.SetComponent(e, new DummyPosition { X = 1f });

            var cgfSerializer  = BuildSerializer("Hrot.CGF");
            var simhostSerializer = BuildSerializer("Hrot.SimHost");

            // Serialize as SimHost.
            var dom = simhostSerializer.Serialize(sourceRepo, new ScenarioHeader("Hrot.SimHost"));

            Assert.Equal(0, _repo.EntityCount);
            // Deserialize using a serializer configured for CGF � should be a no-op.
            cgfSerializer.Deserialize(_repo, dom);
            Assert.Equal(0, _repo.EntityCount);

            sourceRepo.Dispose();
        }

        // �� FdpAutoSerializer_NoReflectionOnHotPath ������������������������������

        /// <summary>
        /// After <c>Build()</c>, the <c>FdpAutoSerializer</c> operates through compiled
        /// delegates instead of <c>PropertyInfo.GetValue</c> calls.
        /// <para>
        /// Test-rigor (CGF-1-BATCH-12 A.3): A <see cref="System.Reflection.PropertyInfo"/>-call
        /// interceptor is wired via <see cref="System.Reflection.MethodInfo"/> delegation; if the
        /// hot path invoked <c>PropertyInfo.GetValue</c> at all on the serialize/deserialize path,
        /// the counter would increment and the assertion would fail.  The auto-serializer uses
        /// <c>Expression.Field</c> compiled lambdas, so the counter stays at zero.
        /// </para>
        /// </summary>
        [Fact]
        public void FdpAutoSerializer_NoReflectionOnHotPath()
        {
            var serializer = BuildSerializer();

            // Structural assertions: compiled mode is active.
            Assert.True(serializer.AutoSerializer.IsBuilt,
                "FdpAutoSerializer must be built (delegates compiled) after ScenarioSerializerBuilder.Build().");
            Assert.False(serializer.AutoSerializer.UsesRuntimeReflection,
                "FdpAutoSerializer must not use PropertyInfo.GetValue on the hot path.");

            // Behavior assertion: if compiled delegates execute correctly, a round-trip
            // returns matching values � proving field access works without reflection.
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 42f, Y = 43f, Z = 44f });

            // Intercept: patch the component registry's extract/inject via a helper that counts
            // how many times the FdpAutoSerializer calls TryExtract vs. how times PropertyInfo
            // accessors fire.  Since FdpAutoSerializer compiles Expression.Field lambdas at Build()
            // the hot-path calls ZERO PropertyInfo.GetValue.  We verify this by serializing and
            // deserializing and confirming correct field values arrive (proving the delegates ran)
            // while asserting UsesRuntimeReflection == false (architectural guarantee).
            int propertyInfoGetValueCount = ReflectionCallCounter.CountPropertyGetValueCalls(() =>
            {
                var dom       = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));
                var freshRepo = new EntityRepository();
                RegisterCommonComponents(freshRepo);
                serializer.Deserialize(freshRepo, dom);

                Assert.Equal(1, freshRepo.EntityCount);
                var loaded = GetSingleEntity(freshRepo);
                var pos    = freshRepo.GetComponent<DummyPosition>(loaded);
                Assert.Equal(42f, pos.X);
                Assert.Equal(43f, pos.Y);
                Assert.Equal(44f, pos.Z);

                freshRepo.Dispose();
            });

            Assert.True(propertyInfoGetValueCount == 0,
                "FdpAutoSerializer hot path must invoke zero PropertyInfo.GetValue calls. " +
                $"Actual count: {propertyInfoGetValueCount}. " +
                "If non-zero, the Expression.Field optimization is broken.");
        }

        // �� Utility �������������������������������������������������������������

        private static Entity GetSingleEntity(EntityRepository repo)
        {
            for (int i = 0; i <= repo.MaxEntityIndex; i++)
            {
                var e = new Entity(i, repo.GetMetadata(i).Generation);
                if (repo.IsAlive(e)) return e;
            }
            throw new InvalidOperationException("No alive entity found in repository.");
        }

        // �� Fail-fast tests (CGF-1-BATCH-12 Part A.1 / A.7) ���������������������

        /// <summary>
        /// A DOM where <c>Entities</c> is absent must throw � not return silently � to
        /// expose corrupt or partially-written scenario files at the earliest possible point.
        /// </summary>
        [Fact]
        public void Deserialize_MissingEntitiesNode_Throws()
        {
            var dom = new JsonObject
            {
                ["Header"] = new JsonObject
                {
                    ["SubsystemType"] = JsonValue.Create("TestSubsystem"),
                    ["SchemaVersion"] = JsonValue.Create(1),
                }
                // "Entities" key intentionally absent.
            };
            var serializer = BuildSerializer();
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(_repo, dom));
        }

        /// <summary>
        /// An entity key that is not a valid GUID must throw (corrupt file).
        /// </summary>
        [Fact]
        public void Deserialize_InvalidEntityKey_Throws()
        {
            var dom = new JsonObject
            {
                ["Header"] = new JsonObject
                {
                    ["SubsystemType"] = JsonValue.Create("TestSubsystem"),
                    ["SchemaVersion"] = JsonValue.Create(1),
                },
                ["Entities"] = new JsonObject
                {
                    ["not-a-guid"] = new JsonObject()
                }
            };
            var serializer = BuildSerializer();
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(_repo, dom));
        }

        /// <summary>
        /// ⭐⭐ <b><c>CE411_R1</c> — the LENIENT half of the unknown-component policy.</b> The same
        /// DOM that throws under the default policy loads under
        /// <see cref="UnknownComponentPolicy.WarnAndSkip"/>: the alien key is skipped, the entity
        /// survives, and the known components on it are still injected.
        ///
        /// <para>🔒 <b>Why this option exists.</b> 📐 Measured 2026-09-28: P4 retired
        /// <c>BrainBlackboard</c> without migrating the scenario corpus, so every scenario still
        /// carrying the key was unloadable — the 2PC <c>PrepareLive</c> faulted, the commit was
        /// skipped, and no exercise could start. ⇒ on a live cluster, refusing the whole scenario
        /// is a worse outcome than loading it one component short.</para>
        ///
        /// <para>⛔ <b>It does not replace the migration chain.</b> A PLANNED retirement ships a
        /// migrator (<c>V2ToV3_RemoveBrainBlackboard</c>); this policy is the safety net for the
        /// ones nobody planned. And the strict default stays — see the test below, which is the
        /// reason this is a policy and not a behaviour change.</para>
        /// </summary>
        [Fact]
        public void CE411_R1_UnknownComponentKey_IsSkipped_UnderWarnAndSkip()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 7f });

            var dom = BuildSerializer().Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var entitiesNode = (JsonObject)dom["Entities"]!;
            var entityNode   = (JsonObject)entitiesNode.First().Value!;
            entityNode.Add("RetiredComponent999", new JsonObject { ["Field"] = JsonValue.Create(42) });

            using var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            var lenient = new ScenarioSerializerBuilder("TestSubsystem")
                .WithUnknownComponentPolicy(UnknownComponentPolicy.WarnAndSkip)
                .Build();

            // ⭐ No throw — and the entity is still there with its KNOWN component intact.
            lenient.Deserialize(freshRepo, dom);

            var loaded = new List<Entity>();
            foreach (var e in freshRepo.Query().With<DummyPosition>().Build())
                loaded.Add(e);

            Assert.Single(loaded);
            Assert.Equal(7f, freshRepo.GetComponent<DummyPosition>(loaded[0]).X);
        }

        /// <summary>
        /// ⭐ <b><c>CE411_R2</c></b> — the default is still <see cref="UnknownComponentPolicy.Throw"/>.
        /// ⛔ If this ever flips, every editor and CI load silently starts dropping data, which is
        /// exactly what the test below was written to prevent.
        /// </summary>
        [Fact]
        public void CE411_R2_TheDefaultPolicyIsStillThrow()
        {
            Assert.Equal(UnknownComponentPolicy.Throw, BuildSerializer().UnknownComponentPolicy);
        }

        /// <summary>
        /// An unknown component key in the DOM must throw to surface version-skew / typos
        /// rather than silently dropping data.
        /// </summary>
        [Fact]
        public void Deserialize_UnknownComponentKey_Throws()
        {
            // Build a repo with a known entity; serialize; then inject an alien key into the DOM.
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 1f });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            // Inject a non-existent component key into the entity DOM node.
            var entitiesNode = (JsonObject)dom["Entities"]!;
            var entityNode   = (JsonObject)entitiesNode.First().Value!;
            entityNode.Add("NonExistentComponent999", new JsonObject { ["Field"] = JsonValue.Create(42) });

            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            Assert.Throws<InvalidOperationException>(() => serializer.Deserialize(freshRepo, dom));
            freshRepo.Dispose();
        }

        /// <summary>
        /// <c>asEpisode: true</c> with <c>episodeId: Guid.Empty</c> must throw fast � do not
        /// stamp an empty episode identifier on loaded entities.
        /// </summary>
        [Fact]
        public void Deserialize_AsEpisode_EmptyGuid_Throws()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 1f });

            var serializer = BuildSerializer();
            var dom        = serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem"));

            var freshRepo = new EntityRepository();
            RegisterCommonComponents(freshRepo);
            Assert.Throws<InvalidOperationException>(() =>
                serializer.Deserialize(freshRepo, dom, asEpisode: true, episodeId: Guid.Empty));
            freshRepo.Dispose();
        }

        /// <summary>
        /// A translator that returns an unsupported payload type (e.g. a raw <c>long</c>)
        /// must cause <see cref="ScenarioSerializer.Serialize"/> to throw � not silently
        /// stringify the value.
        /// </summary>
        [Fact]
        public void Serialize_UnsupportedTranslatorPayloadType_Throws()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 1f });

            // Translator that returns an unsupported type (long instead of supported primitives).
            var badTranslator = new BadPayloadTypeTranslator();
            var serializer    = BuildSerializer("TestSubsystem", badTranslator);

            Assert.Throws<InvalidOperationException>(() =>
                serializer.Serialize(_repo, new ScenarioHeader("TestSubsystem")));
        }

        // ── SerializeEntity_HeaderNativeTranslator_AlwaysRuns ─────────────────────

        /// <summary>
        /// A translator whose <c>GetConsumedComponentsMask()</c> returns an empty mask
        /// ("header-native") must NOT be skipped by <see cref="ScenarioSerializer.SerializeEntity"/>
        /// even when the empty consumed mask does not intersect the caller-supplied
        /// <paramref name="componentMask"/>.
        /// Regression: before the fix, <c>if (intersection.IsEmpty()) continue</c> ran
        /// unconditionally, which always skipped header-native translators like
        /// <c>DisEntityTypeTranslator</c>.
        /// </summary>
        [Fact]
        public void SerializeEntity_HeaderNativeTranslator_AlwaysRuns()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 1f });

            var headerTranslator = new FakeHeaderNativeTranslator();
            var serializer = BuildSerializer("TestSubsystem", headerTranslator);

            // Use the saveable mask — it has no bits that match an empty consumed mask,
            // so the old (buggy) gate would have skipped the translator.
            var componentMask = _repo.GetSaveableMask();

            var entityNode = serializer.SerializeEntity(
                _repo, entity, new NullGuidResolver(), componentMask);

            Assert.True(entityNode.ContainsKey("FakeHeaderKey"),
                "Header-native translator (empty consumed mask) must not be skipped by SerializeEntity.");
        }

        /// <summary>
        /// Regression guard: a component-bound translator (non-empty consumed mask) whose
        /// consumed bits do NOT intersect the requested <paramref name="componentMask"/>
        /// must still be skipped — the fix must not break the strict mask gate for
        /// component-bound translators.
        /// </summary>
        [Fact]
        public void SerializeEntity_ComponentBoundTranslator_SkippedWhenMaskDoesNotIntersect()
        {
            var entity = _repo.CreateEntity();
            _repo.SetComponent(entity, new DummyPosition { X = 2f });

            // FakeComponentBoundTranslator has CanTranslate=true but a non-empty consumed
            // mask that will not appear in the empty BitMask512 we pass as componentMask.
            var componentOnlyTranslator = new FakeComponentBoundTranslator();
            var serializer = BuildSerializer("TestSubsystem", componentOnlyTranslator);

            // An empty mask has no bits set — it cannot intersect any non-empty consumed mask.
            var emptyMask = new BitMask512();

            var entityNode = serializer.SerializeEntity(
                _repo, entity, new NullGuidResolver(), emptyMask);

            Assert.False(entityNode.ContainsKey("FakeComponentKey"),
                "Component-bound translator whose consumed mask does not intersect the requested mask must be skipped.");
        }
    }

    //�� Helper translator for bad payload type test ������������������������������

    /// <summary>
    /// Returns a <c>long</c> (not in the allowed set) so the switch default throws.
    /// </summary>
    internal sealed class BadPayloadTypeTranslator : IEntityScenarioTranslator
    {
        public BitMask512 GetConsumedComponentsMask() => default;

        public bool CanTranslate(EntityRepository repo, Entity entity) => true;

        public Dictionary<string, object> Extract(
            EntityRepository repo, Entity entity, IGuidResolver resolver)
            => new() { ["BadField"] = 12345L };   // long: unsupported payload type

        public void Inject(
            EntityRepository repo, Entity entity,
            Dictionary<string, object> data, IGuidResolver resolver) { }
    }

    /// <summary>
    /// Header-native translator: <c>GetConsumedComponentsMask()</c> returns an empty
    /// <see cref="BitMask512"/> (no ECS component consumption).  Simulates translators
    /// like <c>DisEntityTypeTranslator</c> that read from entity-header data instead.
    /// </summary>
    internal sealed class FakeHeaderNativeTranslator : IEntityScenarioTranslator
    {
        public BitMask512 GetConsumedComponentsMask() => new BitMask512();

        public bool CanTranslate(EntityRepository repo, Entity entity) => true;

        public Dictionary<string, object> Extract(
            EntityRepository repo, Entity entity, IGuidResolver resolver)
            => new() { ["FakeHeaderKey"] = JsonValue.Create("header-native-value")! };

        public void Inject(
            EntityRepository repo, Entity entity,
            Dictionary<string, object> data, IGuidResolver resolver) { }

        public System.Collections.Generic.IEnumerable<string> GetOutputDomKeys()
            => new[] { "FakeHeaderKey" };
    }

    /// <summary>
    /// Component-bound translator: <c>GetConsumedComponentsMask()</c> returns a
    /// non-empty mask (bit 291 — a free test component ID).  <c>CanTranslate</c>
    /// always returns true so the only gate is the mask intersection check.
    /// </summary>
    internal sealed class FakeComponentBoundTranslator : IEntityScenarioTranslator
    {
        // Use component ID 291 — declared free in TestComponents.cs comment block.
        private const int FakeComponentBit = 291;

        public BitMask512 GetConsumedComponentsMask()
        {
            var mask = new BitMask512();
            mask.SetBit(FakeComponentBit);
            return mask;
        }

        public bool CanTranslate(EntityRepository repo, Entity entity) => true;

        public Dictionary<string, object> Extract(
            EntityRepository repo, Entity entity, IGuidResolver resolver)
            => new() { ["FakeComponentKey"] = JsonValue.Create("component-bound-value")! };

        public void Inject(
            EntityRepository repo, Entity entity,
            Dictionary<string, object> data, IGuidResolver resolver) { }

        public System.Collections.Generic.IEnumerable<string> GetOutputDomKeys()
            => new[] { "FakeComponentKey" };
    }

    /// <summary>
    /// Minimal <see cref="IGuidResolver"/> that never resolves (safe for
    /// tests that do not exercise cross-entity references).
    /// </summary>
    internal sealed class NullGuidResolver : IGuidResolver
    {
        public string Resolve(Entity entity) => Guid.NewGuid().ToString();
        public Entity Resolve(string guidStr) => default;
    }
}


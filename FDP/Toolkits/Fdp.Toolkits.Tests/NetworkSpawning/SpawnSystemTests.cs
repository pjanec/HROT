using System.Collections.Generic;
using Fdp.Core;
using System.Numerics;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Lifecycle;
using Fdp.Toolkit.Lifecycle.Events;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.NetworkSpawning.Systems;
using Fdp.Toolkit.NetworkSpawning.Tests.Helpers;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication;
using Xunit;

namespace Fdp.Toolkit.NetworkSpawning.Tests
{
    /// <summary>
    /// Unit tests for <see cref="NetworkSpawningSystem"/> spawn path (NS1.4).
    /// </summary>
    public class SpawnSystemTests
    {
        // ─────────────────────────────────────────────────────────────────────
        //  Test fixture helpers
        // ─────────────────────────────────────────────────────────────────────

        private const long DefaultTkbType = 42L;
        private const int  LocalNodeId    = 1;

        /// <summary>Unmanaged component used to verify InitialComponents overrides.</summary>
        // ⭐ CE-16024 — the PRODUCTION SimTransform, not a fixture. X/Y → Position.X/Y.

        private static EntityRepository CreateWorld()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<NetworkIdentity>();
            repo.RegisterComponent<NetworkAuthority>();
            repo.RegisterComponent<TkbIdentity>();
            repo.RegisterComponent<GhostStateTracker>();
            repo.RegisterComponent<PendingNetworkAck>();
            repo.RegisterComponent<SimTransform>();
            // ELM commands publish these events — register so command buffer playback works
            repo.RegisterEvent<ConstructionOrder>();
            repo.RegisterEvent<DestructionOrder>();
            return repo;
        }

        /// <summary>⭐ R-1068 — the test type's ONE DIS (the spawn stamps it on every entity of the type).</summary>
        private const ulong TemplateDis = 123UL;

        private static TkbDatabase CreateTkb(long tkbType = DefaultTkbType)
        {
            var db = new TkbDatabase();
            var template = new TkbTemplate("TestTemplate", tkbType) { DisType = new DISEntityType { Value = TemplateDis } };
            db.Register(template);
            return db;
        }

        private static EntityLifecycleModule CreateElm(ITkbDatabase tkb) =>
            new EntityLifecycleModule(tkb, participatingModuleIds: System.Array.Empty<int>());

        /// <summary>
        /// Publishes <paramref name="cmd"/>, swaps the bus so it is visible, runs Execute,
        /// and plays back the command buffer so any lifecycle commands apply immediately.
        /// Returns the entity in <paramref name="networkMap"/> if exactly one was registered.
        /// </summary>
        private static void RunSpawn(
            EntityRepository repo,
            NetworkSpawningSystem system,
            SpawnEntityCommand cmd)
        {
            repo.Bus.PublishManaged(cmd);
            repo.Bus.SwapBuffers();

            system.Execute(repo, 0f);

            var cb = (EntityCommandBuffer)((ISimulationView)repo).GetCommandBuffer();
            cb.Playback(repo);
        }

        private static NetworkSpawningSystem CreateSystem(
            EntityRepository repo,
            NetworkEntityMap networkMap,
            StubIdAllocator idAllocator,
            ITkbDatabase tkb,
            EntityLifecycleModule elm)
        {
            return new NetworkSpawningSystem(tkb, elm, networkMap, idAllocator, LocalNodeId);
        }

        // ─────────────────────────────────────────────────────────────────────
        //  Tests
        // ─────────────────────────────────────────────────────────────────────

        [Fact]
        public void Spawn_WithNetworkIdZero_AllocatesNewIdFromAllocator()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator(startId: 100);
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId = 0,
                TkbType   = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(2)
            });

            // Allocator was called → LastAllocatedId is 100
            Assert.Equal(100L, idAllocator.LastAllocatedId);

            // Entity is registered under the allocated ID
            Assert.True(networkMap.TryGetEntity(100, out var entity));

            // NetworkIdentity carries the allocated ID
            var identity = repo.GetComponent<NetworkIdentity>(entity);
            Assert.Equal(100L, identity.Value);
        }

        /// <summary>⭐ <c>CE-13445</c> — an id whose entity is DEAD (torn down, its map entry not pruned yet) is free again: the spawn goes on under it (a car switched to SUMO comes back under its
        /// own id). A LIVE one still blocks a duplicate. 🔴 Red-proof (compiling): the liveness test dropped ⇒ the respawn is silently lost (📐 pl-house-garage).</summary>
        [Fact]
        public void CE13445_AnIdWhoseEntityIsDead_IsSpawnedAgain_ALiveOneIsNot()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var system      = CreateSystem(repo, networkMap, new StubIdAllocator(startId: 100), tkb, elm);
            var cmd = new SpawnEntityCommand { NetworkId = 1001, TkbType = (Fdp.Core.TkbTypeId)(DefaultTkbType), OwnerNodeId = (Fdp.Core.NodeId)(2) };
            RunSpawn(repo, system, cmd);
            Assert.True(networkMap.TryGetEntity(1001, out var first));
            RunSpawn(repo, system, cmd);   // live: not again
            Assert.True(networkMap.TryGetEntity(1001, out var still));
            Assert.Equal(first, still);
            repo.DestroyEntity(first);     // dead, its entry not pruned yet
            RunSpawn(repo, system, cmd);
            Assert.True(networkMap.TryGetEntity(1001, out var again));
            Assert.NotEqual(first, again);
            Assert.True(repo.IsAlive(again));
        }

        [Fact]
        public void Spawn_WithExplicitNetworkId_UsesProvidedIdWithoutAllocating()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator(startId: 100);
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 999,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(2)
            });

            // No ID was allocated (LastAllocatedId stays at default 0)
            Assert.Equal(0L, idAllocator.LastAllocatedId);

            // Entity is registered under the explicitly provided ID
            Assert.True(networkMap.TryGetEntity(999, out var entity));

            var identity = repo.GetComponent<NetworkIdentity>(entity);
            Assert.Equal(999L, identity.Value);
        }

        [Fact]
        public void Spawn_RegistersEntityInNetworkMap()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator(startId: 1);
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 7,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(2)
            });

            Assert.True(networkMap.TryGetEntity(7, out _));
        }

        [Fact]
        public void Spawn_SetsNetworkAuthority_LocalNodeIdMatchesSystemConfig()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 10,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(3)
            });

            Assert.True(networkMap.TryGetEntity(10, out var entity));

            var authority = repo.GetComponent<NetworkAuthority>(entity);
            Assert.Equal(LocalNodeId, authority.LocalNodeId);
            Assert.Equal(3, authority.PrimaryOwnerId);
            Assert.False(repo.HasAuthority<NetworkIdentity>(entity));
        }

        [Fact]
        public void Spawn_LocalOwner_InitializesAuthorityMaskForPresentComponents()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 11,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(LocalNodeId),
                InitialComponents = new List<object>
                {
                    new SimTransform { Position = new WorldPoint(1f, 2f, 0f) }
                }
            });

            Assert.True(networkMap.TryGetEntity(11, out var entity));
            Assert.True(repo.HasAuthority<NetworkIdentity>(entity));
            Assert.True(repo.HasAuthority<NetworkAuthority>(entity));
            Assert.True(repo.HasAuthority<TkbIdentity>(entity));
            Assert.True(repo.HasAuthority<SimTransform>(entity));
        }

        /// <summary>⭐ B-4 (Details forms D2, Q7): a SAVED stance. The scenario's StanceIntent overrides the type's default and the body starts IN it: the status (the template's default, Standing, ack 0)
        /// is seeded from the intent and acknowledged — no stand-up-then-drop transition. ✅ Red-proof: the seed removed from NetworkSpawningSystem ⇒ status Standing, Ack 0 ⇒ red.</summary>
        [Fact]
        public void Spawn_WithASavedStance_StartsTheBodyInIt()
        {
            var repo        = CreateWorld();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 21,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1),
                InitialComponents = new List<object>
                {
                    new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing, AckVersion = 0 },   // what the type's translator leaves
                    new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone, BlendTime = 0.3f, Version = 4 },   // what the scenario saved
                }
            });

            Assert.True(networkMap.TryGetEntity(21, out var entity));
            var intent = repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(entity);
            var status = repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(entity);
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.StanceId.Prone, 4u), (intent.TargetStance, intent.Version));
            Assert.Equal((Fdp.Toolkit.Tkb.Domain.StanceId.Prone, 4u, Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Idle), (status.CurrentStance, status.AckVersion, status.Phase));
        }

        /// <summary>⭐ B-4: StanceIntent is SAVED (the scenario keeps a Prone unit prone) and StanceStatus is not (derived from it at load). ✅ Red-proof: StanceIntent back to NoScenario ⇒ not serialised ⇒ red.</summary>
        [Fact]
        public void AStanceIntent_RoundTripsThroughTheScenario_AndTheStatusDoesNot()
        {
            using var src = new EntityRepository();
            src.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            src.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            var e = src.CreateEntity();
            src.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone, BlendTime = 0.3f, Version = 4 });
            src.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone, AckVersion = 4 });
            var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Fdp.Toolkits.Tests").Build();
            var dom = serializer.Serialize(src, new Fdp.Toolkit.Scenario.ScenarioHeader("Fdp.Toolkits.Tests"));

            using var fresh = new EntityRepository();
            fresh.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            fresh.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            serializer.Deserialize(fresh, dom);
            Entity back = default; bool found = false;
            for (int i = 0; i <= fresh.MaxEntityIndex && !found; i++)
            {
                var c = new Entity(i, fresh.GetEntityIndex().GetMetadata(i).Generation);
                if (fresh.IsAlive(c) && fresh.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(c)) { back = c; found = true; }
            }
            Assert.True(found);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, fresh.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(back).TargetStance);
            Assert.False(fresh.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(back));   // NoScenario: not saved
        }

        [Fact]
        public void Spawn_WithInitialComponents_AppliesOverridesOnTopOfTemplate()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 20,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1),
                InitialComponents = new List<object>
                {
                    new SimTransform { Position = new WorldPoint(3.5f, 7.0f, 0f) }
                }
            });

            Assert.True(networkMap.TryGetEntity(20, out var entity));

            var pos = repo.GetComponent<SimTransform>(entity);
            Assert.Equal(3.5f, pos.Position.X);
            Assert.Equal(7.0f, pos.Position.Y);
        }

        [Fact]
        public void Spawn_WithDuplicateNetworkId_SecondSpawnIsIgnored()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            // First spawn
            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 50,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1)
            });

            Assert.True(networkMap.TryGetEntity(50, out var firstEntity));

            // Second spawn with same ID — should be silently dropped
            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 50,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1)
            });

            // Map must still resolve to the SAME original entity
            Assert.True(networkMap.TryGetEntity(50, out var sameEntity));
            Assert.Equal(firstEntity, sameEntity);
        }

        [Fact]
        public void Spawn_WithUnknownTkbType_DoesNotCreateEntityAndDoesNotRegisterInMap()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb(DefaultTkbType); // only type 42 registered
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 60,
                TkbType     = (Fdp.Core.TkbTypeId)(999L), // unknown type
                OwnerNodeId = (Fdp.Core.NodeId)(1)
            });

            Assert.False(networkMap.TryGetEntity(60, out _));
        }

        [Fact]
        public void Spawn_WithInitTypeNone_PendingNetworkAckIsNotAdded()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 70,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1),
                InitType    = ReliableInitType.None
            });

            Assert.True(networkMap.TryGetEntity(70, out var entity));
            Assert.False(repo.HasComponent<PendingNetworkAck>(entity),
                "PendingNetworkAck must NOT be present when InitType is None");
        }

        [Fact]
        public void Spawn_WithInitTypeAllPeers_PendingNetworkAckIsAdded()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 80,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1),
                InitType    = ReliableInitType.AllPeers
            });

            Assert.True(networkMap.TryGetEntity(80, out var entity));
            Assert.True(repo.HasComponent<PendingNetworkAck>(entity),
                "PendingNetworkAck MUST be present when InitType is AllPeers");
        }

        [Fact]
        public void Spawn_SetsTkbIdentity_WithCorrectTkbTypeAndDisType()
        {
            // Arrange
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            // Act: spawn entity with OwnerNodeId = 5
            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 90,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                DisType     = 123UL,
                OwnerNodeId = (Fdp.Core.NodeId)(5)
            });

            // Assert: TkbIdentity is permanently attached
            Assert.True(networkMap.TryGetEntity(90, out var entity));
            Assert.True(repo.HasComponent<TkbIdentity>(entity),
                "TkbIdentity must be present on every spawned entity.");

            var tkbId = repo.GetComponent<TkbIdentity>(entity);
            Assert.Equal(DefaultTkbType, tkbId.TkbType);

            // DisType is now stored natively in EntityHeader — verify via GetHeader.
            var disType = repo.GetMetadata(entity.Index).DisType.Value;
            Assert.Equal(TemplateDis, disType);
            Assert.Equal(0, system.DisMismatches);   // the command's DIS equals the type's: not a mismatch
        }

        /// <summary>
        /// ⭐⭐ R-1068 (CE-6557; user 2026-12-16: "give one TKB type exactly one DIS … make it a rule that is checked") — a spawn command that asks
        /// for a DIS OTHER than its TKB type's gets the TYPE's DIS, and the mismatch is counted (and logged): one TKB type can never show two DIS types.
        /// 🔴 Red-proof: the old <c>cmd.DisType != 0 ? cmd.DisType : template.DisType</c> ⇒ the entity carries 999 ⇒ red.
        /// </summary>
        [Fact]
        public void R1068_ASpawnAskingForAnotherDis_GetsItsTypesDis_AndIsCounted()
        {
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var system      = CreateSystem(repo, networkMap, new StubIdAllocator(), tkb, elm);

            RunSpawn(repo, system, new SpawnEntityCommand { NetworkId = 91, TkbType = (Fdp.Core.TkbTypeId)(DefaultTkbType), DisType = 999UL, OwnerNodeId = (Fdp.Core.NodeId)(5) });
            RunSpawn(repo, system, new SpawnEntityCommand { NetworkId = 92, TkbType = (Fdp.Core.TkbTypeId)(DefaultTkbType), OwnerNodeId = (Fdp.Core.NodeId)(5) });   // no DIS asked: the type's

            Assert.True(networkMap.TryGetEntity(91, out var asked));
            Assert.True(networkMap.TryGetEntity(92, out var plain));
            Assert.Equal(TemplateDis, repo.GetMetadata(asked.Index).DisType.Value);
            Assert.Equal(TemplateDis, repo.GetMetadata(plain.Index).DisType.Value);
            Assert.Equal(1, system.DisMismatches);
        }

        [Fact]
        public void Spawn_EntityHasConstructingLifecycle()
        {
            // Arrange
            var repo        = CreateWorld();
            var tkb         = CreateTkb();
            var elm         = CreateElm(tkb);
            var networkMap  = new NetworkEntityMap();
            var idAllocator = new StubIdAllocator();
            var system      = CreateSystem(repo, networkMap, idAllocator, tkb, elm);

            // Act: spawn entity
            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId   = 95,
                TkbType     = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId = (Fdp.Core.NodeId)(1)
            });

            // Assert: immediately after spawn the entity is in Constructing state
            Assert.True(networkMap.TryGetEntity(95, out var entity));
            Assert.Equal(EntityLifecycle.Constructing, repo.GetLifecycleState(entity));
        }

        // ─────────────────────────────────────────────────────────────────────
        //  ⭐ CE-1017 S2 — the birth-height request (docs/DESIGN_Add_Entity_Picker.md §2e)
        // ─────────────────────────────────────────────────────────────────────

        // A 12 m building at (40..90, 40..90) on flat ground at Z 0.
        private const string LevelWorld = """
        {
          "type": "FeatureCollection",
          "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 },
          "features": [
            { "type": "Feature", "properties": { "kind": "building", "height": 12, "floors": 3 },
              "geometry": { "type": "Polygon", "coordinates": [[[40,40],[90,40],[90,90],[40,90],[40,40]]] } }
          ]
        }
        """;

        /// <summary>Spawns one entity at (x, y, sentZ) with <paramref name="height"/> and returns its born Z — through the CE-3271 path:
        /// the spawn ASKS (<see cref="Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest"/>) and <see cref="SpawnLevelSystem"/> applies it on
        /// this node, which owns the position.</summary>
        private static float BornZ(float x, float y, float sentZ, Fdp.Toolkit.NetworkSpawning.SpawnHeight? height, bool withTerrain = true)
        {
            using var repo = SpawnWithLevel(x, y, sentZ, height, withTerrain, out var e);
            new SpawnLevelSystem().Execute(repo, 0f);
            return repo.GetComponent<SimTransform>(e).Position.Z;
        }

        private static EntityRepository SpawnWithLevel(float x, float y, float sentZ, Fdp.Toolkit.NetworkSpawning.SpawnHeight? height,
                                                       bool withTerrain, out Entity e)
        {
            var repo = CreateWorld();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>();
            if (withTerrain) repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(LevelWorld));
            var tkb = CreateTkb();
            var map = new NetworkEntityMap();
            var system = CreateSystem(repo, map, new StubIdAllocator(), tkb, CreateElm(tkb));
            RunSpawn(repo, system, new SpawnEntityCommand
            {
                NetworkId        = 7001,
                TkbType          = (Fdp.Core.TkbTypeId)(DefaultTkbType),
                OwnerNodeId      = (Fdp.Core.NodeId)(LocalNodeId),
                InitialTransform = new SimTransform { Position = new System.Numerics.Vector3(x, y, sentZ), Rotation = System.Numerics.Quaternion.Identity },
                SpawnHeight      = height,
            });
            Assert.True(map.TryGetEntity(7001, out e));
            return repo;
        }

        /// <summary>
        /// ⭐ <c>CE-3271</c> (Q94 D, R-3018) — the spawn only ASKS; the level is applied by the node that owns the POSITION. A creator whose
        /// <c>SimTransform</c> authority was yielded (the brain granting the Muscle group away) leaves the sent Z and the request waiting; the
        /// node given the authority applies it once, and a resolved request never re-snaps a man who has since moved.
        /// ✅ Red-proof: drop the authority check in <c>SpawnLevels.TryResolve</c> ⇒ the yielded creator resolves (Z 12 at once).
        /// </summary>
        [Fact]
        public void CE3271_TheSpawnAsks_TheNodeOwningThePositionResolves_Once()
        {
            using var repo = SpawnWithLevel(60, 60, 50f, new Fdp.Toolkit.NetworkSpawning.SpawnHeight(Fdp.Toolkit.NetworkSpawning.SpawnHeightMode.OnLevel, 1),
                                            withTerrain: true, out var e);
            Assert.Equal(50f, repo.GetComponent<SimTransform>(e).Position.Z);                       // 8b read no terrain
            Assert.Equal(0, repo.GetComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>(e).Resolved);

            var levels = new SpawnLevelSystem();
            repo.SetAuthority<SimTransform>(e, false);                                                // the yield: the position is granted away
            levels.Execute(repo, 0f);
            Assert.Equal(50f, repo.GetComponent<SimTransform>(e).Position.Z);
            Assert.Equal(0, repo.GetComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>(e).Resolved);

            repo.SetAuthority<SimTransform>(e, true);                                                 // the grantee claims it
            levels.Execute(repo, 0f);
            Assert.Equal(12f, repo.GetComponent<SimTransform>(e).Position.Z);                       // the roof, level 1
            Assert.Equal(1, repo.GetComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>(e).Resolved);

            var moved = repo.GetComponent<SimTransform>(e);
            moved.Position = new System.Numerics.Vector3(60, 60, 5f);                                  // he went down the stairs, half way
            repo.SetComponent(e, moved);
            levels.Execute(repo, 0f);
            Assert.Equal(5f, repo.GetComponent<SimTransform>(e).Position.Z);                        // never re-snapped to the roof
        }

        [Fact]
        public void CE1017_SpawnHeight_OnLevel_ReplacesTheSentZ_Level0IsTheGroundEvenInsideABuilding()
        {
            Assert.Equal(0f,  BornZ(60, 60, 50f, new SpawnHeight(SpawnHeightMode.OnLevel, 0)));   // 🔒 rev 5: ground, not the roof
            Assert.Equal(12f, BornZ(60, 60, 50f, new SpawnHeight(SpawnHeightMode.OnLevel, 1)));   // the roof is an explicit +1
            Assert.Equal(12f, BornZ(60, 60, 50f, new SpawnHeight(SpawnHeightMode.OnLevel, 9)));   // past the top ⇒ the highest
            Assert.Equal(0f,  BornZ(10, 10, 50f, new SpawnHeight(SpawnHeightMode.OnLevel, -1)));  // past the bottom ⇒ the lowest
        }

        /// <summary>⭐ <c>CE-6629</c> (found walking tutorial T19) — "on the ground" over WATER is the water's surface, not its bed: a ship placed on the sea was born 25 m down on the
        /// sea bed. Dry land is unchanged, and an explicit level keeps the level rule; a height ABOVE level 0 (an aircraft placed airborne, a submarine below) is measured from what it rests on. And over a carrier's
        /// flight deck (a framed building afloat) it is ON her deck, 19.54 m.
        /// 🔴 Red-proofs (compile): the water ignored ⇒ −25; the frame loop skipped ⇒ 0 — each red.</summary>
        [Fact]
        public void CE6629_OnTheGround_OverWater_IsBornOnTheWatersSurface_AndOverADeck_OnTheDeck()
        {
            const string Sea = """
            {
              "type": "FeatureCollection",
              "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": -25 },
              "features": [
                { "type": "Feature", "properties": { "kind": "surface", "surface": "water", "level": 0 },
                  "geometry": { "type": "Polygon", "coordinates": [[[0,0],[100,0],[100,200],[0,200],[0,0]]] } }
              ]
            }
            """;
            float Born(float x, SpawnHeight h, bool carrier = false, float sentZ = -25f)
            {
                var repo = CreateWorld();
                repo.RegisterComponent<SimTransform>();
                repo.RegisterComponent<Fdp.Toolkit.NetworkSpawning.SpawnLevelRequest>();
                repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(Sea));
                if (carrier)   // ⭐ the CVN-65's flight deck (a FramedBuilding) afloat at (50, 100, 0), facing east: her deck is at +19.54
                {
                    repo.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
                    var ship = repo.CreateEntity();
                    repo.AddComponent(ship, new SimTransform { Position = new System.Numerics.Vector3(50f, 100f, 0f), Rotation = System.Numerics.Quaternion.Identity });
                    repo.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
                }
                var tkb = CreateTkb(); var map = new NetworkEntityMap();
                var system = CreateSystem(repo, map, new StubIdAllocator(), tkb, CreateElm(tkb));
                RunSpawn(repo, system, new SpawnEntityCommand
                {
                    NetworkId = 7002, TkbType = (Fdp.Core.TkbTypeId)(DefaultTkbType), OwnerNodeId = (Fdp.Core.NodeId)(LocalNodeId),
                    InitialTransform = new SimTransform { Position = new System.Numerics.Vector3(x, 100f, sentZ), Rotation = System.Numerics.Quaternion.Identity },
                    SpawnHeight = h,
                });
                Assert.True(map.TryGetEntity(7002, out var e));
                new SpawnLevelSystem().Execute(repo, 0f);
                float z = repo.GetComponent<SimTransform>(e).Position.Z;
                repo.Dispose();
                return z;
            }
            Assert.Equal(0f,   Born(50f,  new SpawnHeight(SpawnHeightMode.OnLevel, 0)));      // over the sea: the surface
            Assert.Equal(-25f, Born(150f, new SpawnHeight(SpawnHeightMode.OnLevel, 0)));      // dry land: the ground, as before
            Assert.Equal(-25f, Born(50f,  new SpawnHeight(SpawnHeightMode.AboveLevel, 0)));   // a height ABOVE what it rests on: the water 0 + the sent −25 (a submarine 25 m down — not under the bed)
            Assert.Equal(49.54f, Born(50f, new SpawnHeight(SpawnHeightMode.AboveLevel, 0), carrier: true, sentZ: 30f), 2);   // a helicopter placed airborne over her deck: 30 m above the DECK
            // ⭐ over her flight deck ⇒ ON her deck (an aircraft placed there was born on the sea bed under her and never boarded)
            Assert.Equal(19.54f, Born(50f, new SpawnHeight(SpawnHeightMode.OnLevel, 0), carrier: true), 2);
        }

        [Fact]
        public void CE1017_SpawnHeight_AboveLevel_AddsTheSentZ_ParachutistAndSubmarine()
        {
            Assert.Equal(800f, BornZ(10, 10, 800f, new SpawnHeight(SpawnHeightMode.AboveLevel, 0)));
            Assert.Equal(-50f, BornZ(10, 10, -50f, new SpawnHeight(SpawnHeightMode.AboveLevel, 0)));
            Assert.Equal(15f,  BornZ(60, 60, 3f,   new SpawnHeight(SpawnHeightMode.AboveLevel, 1)));   // 3 m above the roof
        }

        [Fact]
        public void CE1017_SpawnHeight_AbsentAbsoluteOrNoTerrain_KeepsTheSentZ()
        {
            Assert.Equal(50f, BornZ(60, 60, 50f, null));                                                   // every caller before CE-1017
            Assert.Equal(50f, BornZ(60, 60, 50f, new SpawnHeight(SpawnHeightMode.Absolute, 1)));
            Assert.Equal(50f, BornZ(60, 60, 50f, SpawnHeight.OnGround, withTerrain: false));               // no terrain resident
        }
    }
}
